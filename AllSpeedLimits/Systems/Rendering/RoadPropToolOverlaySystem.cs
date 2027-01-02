// <copyright file="RoadPropToolOverlaySystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: State-colored road-edge bands and short junction approach bars.
// Both curbs are drawn because the current saved override affects the entire owner.

using System.Collections.Generic;
using Colossal.Mathematics;
using Game;
using Game.Common;
using Game.Net;
using Game.Rendering;
using Game.Tools;
using RoadRailSpeeds.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    [Preserve]
    public partial class RoadPropToolOverlaySystem : GameSystemBase
    {
        private OverlayRenderSystem m_Overlay = null!;
        private RenderingSystem m_Rendering = null!;
        private RoadPropToolSystem m_Tool = null!;

        private struct Band
        {
            public Bezier4x3 Curve;
            public float3 Center;
            public float Width;
            public byte Style; // 0 visible, 1 hidden, 2 unavailable
            public bool Circle;
        }

        private struct DrawJob : IJob
        {
            [ReadOnly] public NativeArray<Band> Bands;
            public OverlayRenderSystem.Buffer Buffer;

            public void Execute()
            {
                for (int i = 0; i < Bands.Length; i++)
                {
                    Band band = Bands[i];
                    Color outline = band.Style == 1 ? new Color(0.95f, 0.33f, 0.33f, 0.95f) :
                        band.Style == 0 ? new Color(0.30f, 0.76f, 1f, 0.95f) :
                        new Color(0.85f, 0.79f, 0.55f, 0.85f);
                    Color fill = outline;
                    fill.a = 0.12f;
                    if (band.Circle)
                    {
                        Buffer.DrawCircle(outline, fill, 0.18f, (OverlayRenderSystem.StyleFlags)0,
                            new float2(0f, 1f), band.Center, band.Width);
                    }
                    else
                    {
                        Buffer.DrawCurve(outline, fill, 0.18f, (OverlayRenderSystem.StyleFlags)0,
                            band.Curve, band.Width, new float2(0.1f, 0.1f));
                    }
                }
            }
        }

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Overlay = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_Rendering = World.GetOrCreateSystemManaged<RenderingSystem>();
            m_Tool = World.GetOrCreateSystemManaged<RoadPropToolSystem>();
        }

        [Preserve]
        protected override void OnUpdate()
        {
            if (!m_Tool.IsActive || m_Rendering.hideOverlay ||
                (m_Tool.Hover == Entity.Null && m_Tool.Picked.Count == 0))
            {
                return;
            }

            // One native storage allocation, disposed after the draw job; no Temp-to-TempJob copy.
            NativeList<Band> bands = new NativeList<Band>(math.max(8, (m_Tool.Picked.Count + 1) * 4),
                Allocator.TempJob);
            JobHandle handle = default;
            bool scheduled = false;
            try
            {
                foreach (KeyValuePair<Entity, RoadPropTargetPreview> item in m_Tool.Picked)
                {
                    AppendTarget(item.Key, Style(item.Value, m_Tool.PendingAction), ref bands);
                }

                Entity hover = m_Tool.Hover;
                if (hover != Entity.Null && !m_Tool.Picked.ContainsKey(hover))
                {
                    RoadPropTargetPreview preview = m_Tool.HoverPreview;
                    PropVisibility action = m_Tool.IsDragging && preview.CanApply(m_Tool.PendingAction)
                        ? m_Tool.PendingAction : preview.Override;
                    AppendTarget(hover, Style(preview, action), ref bands);
                }

                if (bands.Length == 0)
                {
                    return;
                }

                OverlayRenderSystem.Buffer buffer = m_Overlay.GetBuffer(out JobHandle dependencies);
                handle = new DrawJob
                {
                    Bands = bands.AsArray(),
                    Buffer = buffer,
                }.Schedule(JobHandle.CombineDependencies(Dependency, dependencies));
                scheduled = true;
                m_Overlay.AddBufferWriter(handle);
            }
            finally
            {
                if (scheduled)
                {
                    Dependency = bands.Dispose(handle);
                }
                else
                {
                    bands.Dispose();
                }
            }
        }

        private static byte Style(RoadPropTargetPreview preview, PropVisibility action)
        {
            if (!preview.Eligible || preview.Count == 0)
            {
                return 2;
            }

            return preview.IsHidden(action) ? (byte)1 : (byte)0;
        }

        private void AppendTarget(Entity entity, byte style, ref NativeList<Band> bands)
        {
            if (!EntityManager.Exists(entity) || EntityManager.HasComponent<Deleted>(entity) ||
                EntityManager.HasComponent<Game.Tools.Temp>(entity))
            {
                return;
            }

            if (EntityManager.HasComponent<EdgeGeometry>(entity) && EntityManager.HasComponent<Edge>(entity))
            {
                EdgeGeometry geometry = EntityManager.GetComponentData<EdgeGeometry>(entity);
                AddCurve(geometry.m_Start.m_Left, style, 0.9f, ref bands);
                AddCurve(geometry.m_Start.m_Right, style, 0.9f, ref bands);
                AddCurve(geometry.m_End.m_Left, style, 0.9f, ref bands);
                AddCurve(geometry.m_End.m_Right, style, 0.9f, ref bands);
                return;
            }

            if (EntityManager.HasComponent<Edge>(entity) && EntityManager.HasComponent<Curve>(entity))
            {
                AddCurve(EntityManager.GetComponentData<Curve>(entity).m_Bezier, style, 1.2f, ref bands);
                return;
            }

            if (!EntityManager.HasComponent<Node>(entity) || !EntityManager.HasBuffer<ConnectedEdge>(entity))
            {
                return;
            }

            float3 center = EntityManager.GetComponentData<Node>(entity).m_Position;
            int before = bands.Length;
            DynamicBuffer<ConnectedEdge> edges = EntityManager.GetBuffer<ConnectedEdge>(entity, true);
            for (int i = 0; i < edges.Length; i++)
            {
                Entity road = edges[i].m_Edge;
                if (!EntityManager.HasComponent<Road>(road) || !EntityManager.HasComponent<Edge>(road) ||
                    !EntityManager.HasComponent<EdgeGeometry>(road) || EntityManager.HasComponent<Deleted>(road) ||
                    EntityManager.HasComponent<Game.Tools.Temp>(road))
                {
                    continue;
                }

                Edge edge = EntityManager.GetComponentData<Edge>(road);
                // A connected edge can pass through this node without ending here.
                if (edge.m_Start != entity && edge.m_End != entity)
                {
                    continue;
                }

                EdgeGeometry geometry = EntityManager.GetComponentData<EdgeGeometry>(road);
                Game.Net.Segment end = edge.m_Start == entity ? geometry.m_Start : geometry.m_End;
                // Use the cross-section nearest the node, robust to the curve orientation.
                float3 midA = (end.m_Left.a + end.m_Right.a) * 0.5f;
                float3 midD = (end.m_Left.d + end.m_Right.d) * 0.5f;
                bool nearA = math.distancesq(midA, center) <= math.distancesq(midD, center);
                float3 a = nearA ? end.m_Left.a : end.m_Left.d;
                float3 b = nearA ? end.m_Right.a : end.m_Right.d;
                if (math.distancesq(a, b) > 0.25f)
                {
                    Bezier4x3 line = new Bezier4x3
                    {
                        a = a, b = math.lerp(a, b, 1f / 3f),
                        c = math.lerp(a, b, 2f / 3f), d = b,
                    };
                    AddCurve(line, style, 1.1f, ref bands);
                }
            }

            if (bands.Length == before)
            {
                // Geometry may not exist yet; a small hollow ring is only a fallback.
                bands.Add(new Band { Center = center, Width = 3f, Style = style, Circle = true });
            }
        }

        private static void AddCurve(Bezier4x3 curve, byte style, float width, ref NativeList<Band> bands)
        {
            if (math.distancesq(curve.a, curve.d) > 0.01f)
            {
                bands.Add(new Band { Curve = curve, Width = width, Style = style });
            }
        }
    }
}
