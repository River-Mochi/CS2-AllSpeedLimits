// <copyright file="RoadPropToolOverlaySystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Cyan circles on the junction nodes the manual Roadside tool is about to change.

using Game;
using Game.Net;
using Game.Prefabs;
using Game.Rendering;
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
        private const float kDefaultDiameter = 16f;

        private OverlayRenderSystem m_Overlay = null!;
        private RenderingSystem m_Rendering = null!;
        private RoadPropToolSystem m_Tool = null!;

        private struct DrawJob : IJob
        {
            [DeallocateOnJobCompletion] public NativeArray<float4> Circles; // position, diameter
            public OverlayRenderSystem.Buffer Buffer;

            public void Execute()
            {
                Color outline = new Color(0.46f, 0.86f, 0.91f, 0.95f);
                Color fill = new Color(0.46f, 0.86f, 0.91f, 0.22f);
                for (int i = 0; i < Circles.Length; i++)
                {
                    Buffer.DrawCircle(outline, fill, 1.2f, (OverlayRenderSystem.StyleFlags)0,
                        new float2(0f, 1f), Circles[i].xyz, Circles[i].w);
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
            if (!m_Tool.IsActive || m_Rendering.hideOverlay || m_Tool.Targets.Count == 0)
            {
                return;
            }

            NativeList<float4> circles = new NativeList<float4>(Allocator.Temp);
            foreach (Entity entity in m_Tool.Targets)
            {
                if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<Node>(entity))
                {
                    continue;
                }

                Entity prefab = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
                float diameter = EntityManager.HasComponent<NetGeometryData>(prefab)
                    ? math.max(kDefaultDiameter, EntityManager.GetComponentData<NetGeometryData>(prefab).m_DefaultWidth)
                    : kDefaultDiameter;
                circles.Add(new float4(EntityManager.GetComponentData<Node>(entity).m_Position, diameter));
            }

            if (circles.Length == 0)
            {
                return;
            }

            OverlayRenderSystem.Buffer buffer = m_Overlay.GetBuffer(out JobHandle dependencies);
            JobHandle handle = new DrawJob
            {
                Circles = circles.ToArray(Allocator.TempJob),
                Buffer = buffer,
            }.Schedule(JobHandle.CombineDependencies(Dependency, dependencies));
            m_Overlay.AddBufferWriter(handle);
            Dependency = handle;
        }
    }
}
