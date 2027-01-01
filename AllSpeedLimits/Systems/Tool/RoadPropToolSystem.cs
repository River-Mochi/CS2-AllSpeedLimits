// <copyright file="RoadPropToolSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Manual Roadside tool. Click or drag over road segments and junctions to set one prop
// category to Hide, Show or Default. Separate from the speed tool, so it cannot change speeds.

using System.Collections.Generic;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using RoadRailSpeeds.Components;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.InputSystem;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    public partial class RoadPropToolSystem : ToolBaseSystem
    {
        public const string kToolID = "AllSpeedLimitsRoadProps";

        private RoadPropVisibilitySystem m_Visibility = null!;
        private readonly HashSet<Entity> m_Picked = new(); // collected while the button is held
        private readonly HashSet<Entity> m_Preview = new(); // exactly what a release would change
        private readonly HashSet<Entity> m_Targets = new(); // what is highlighted now
        private readonly HashSet<Entity> m_Highlighted = new(); // Highlighted tags this tool added
        private bool m_Dragging;

        internal PropCategory Category { get; set; } = PropCategory.Hydrant;

        internal PropVisibility Action { get; set; } = PropVisibility.Hide;

        internal bool IncludeJunctions { get; set; } = true;

        internal IReadOnlyCollection<Entity> Targets => m_Targets;

        public override string toolID => kToolID;

        public bool IsActive => m_ToolSystem?.activeTool == this;

        internal void Activate()
        {
            if (!IsActive)
            {
                m_ToolSystem.selected = Entity.Null;
                m_ToolSystem.activeTool = this;
            }
        }

        // Never takes the tool away from anything else.
        internal void Release()
        {
            if (IsActive)
            {
                m_ToolSystem.activeTool = m_DefaultToolSystem;
            }
        }

        [Preserve]
        protected override void OnCreate()
        {
            Enabled = false;
            base.OnCreate();
            m_Visibility = World.GetOrCreateSystemManaged<RoadPropVisibilitySystem>();
        }

        [Preserve]
        protected override void OnStartRunning()
        {
            base.OnStartRunning();
            ClearTargets();
            requireNet = Layer.Road | Layer.PublicTransportRoad;
            requireUnderground = false;
            applyAction.shouldBeEnabled = true;
            secondaryApplyAction.shouldBeEnabled = true;
        }

        [Preserve]
        protected override void OnStopRunning()
        {
            applyAction.shouldBeEnabled = false;
            secondaryApplyAction.shouldBeEnabled = false;
            requireNet = Layer.None;
            ClearTargets();
            base.OnStopRunning();
        }

        protected override JobHandle OnUpdate(JobHandle inputDeps)
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                Release();
                return inputDeps;
            }

            Entity hit = GetRaycastResult(out Entity owner, out Game.Common.RaycastHit _) ? owner : Entity.Null;

            if (applyAction.WasPressedThisFrame())
            {
                m_Dragging = true;
                m_Picked.Clear();
            }

            if (secondaryApplyAction.WasPressedThisFrame())
            {
                m_Dragging = false; // right click cancels a drag before anything is applied
                m_Picked.Clear();
            }

            if (m_Dragging && (applyAction.IsPressed() || applyAction.WasReleasedThisFrame()))
            {
                AddTargets(hit, m_Picked);
            }

            if (m_Dragging && applyAction.WasReleasedThisFrame())
            {
                Apply();
                m_Dragging = false;
                m_Picked.Clear();
            }

            // A release that never reached the tool (over UI, lost focus) applies nothing.
            if (m_Dragging && !applyAction.IsPressed())
            {
                m_Dragging = false;
                m_Picked.Clear();
            }

            m_Preview.Clear();
            m_Preview.UnionWith(m_Picked);
            AddTargets(hit, m_Preview);
            ShowPreview();
            return inputDeps;
        }

        // The cursor over a junction reports its node; elsewhere it reports the segment.
        private void AddTargets(Entity hit, HashSet<Entity> into)
        {
            if (hit == Entity.Null || !m_Visibility.IsOverrideTarget(hit))
            {
                return;
            }

            into.Add(hit);
            if (!IncludeJunctions || !EntityManager.HasComponent<Edge>(hit))
            {
                return;
            }

            Edge ends = EntityManager.GetComponentData<Edge>(hit);
            if (m_Visibility.IsOverrideTarget(ends.m_Start))
            {
                into.Add(ends.m_Start);
            }

            if (m_Visibility.IsOverrideTarget(ends.m_End))
            {
                into.Add(ends.m_End);
            }
        }

        private void Apply()
        {
            m_Visibility.SetOverrides(m_Picked,
                Category == PropCategory.Hydrant ? Action : (PropVisibility?)null,
                Category == PropCategory.ElectricalBox ? Action : (PropVisibility?)null,
                Category == PropCategory.StreetLamp ? Action : (PropVisibility?)null);
        }

        // Segments use the vanilla outline; junctions get a circle from the overlay system.
        private void ShowPreview()
        {
            if (m_Targets.SetEquals(m_Preview))
            {
                return;
            }

            RemoveHighlights();
            m_Targets.Clear();
            m_Targets.UnionWith(m_Preview);
            foreach (Entity entity in m_Targets)
            {
                if (EntityManager.HasComponent<Edge>(entity) && !EntityManager.HasComponent<Highlighted>(entity))
                {
                    EntityManager.AddComponent<Highlighted>(entity);
                    Redraw(entity);
                    m_Highlighted.Add(entity);
                }
            }
        }

        private void ClearTargets()
        {
            RemoveHighlights();
            m_Targets.Clear();
            m_Preview.Clear();
            m_Picked.Clear();
            m_Dragging = false;
        }

        private void RemoveHighlights()
        {
            foreach (Entity entity in m_Highlighted)
            {
                if (EntityManager.Exists(entity) && EntityManager.HasComponent<Highlighted>(entity))
                {
                    EntityManager.RemoveComponent<Highlighted>(entity);
                    Redraw(entity);
                }
            }

            m_Highlighted.Clear();
        }

        private void Redraw(Entity entity)
        {
            if (!EntityManager.HasComponent<BatchesUpdated>(entity))
            {
                EntityManager.AddComponent<BatchesUpdated>(entity);
            }
        }

        public override PrefabBase GetPrefab() => null!;

        public override bool TrySetPrefab(PrefabBase prefab) => false;

        public override void InitializeRaycast()
        {
            base.InitializeRaycast();
            m_ToolRaycastSystem.typeMask = TypeMask.Net;
            m_ToolRaycastSystem.netLayerMask = Layer.Road | Layer.PublicTransportRoad;
            m_ToolRaycastSystem.collisionMask = requireUnderground
                ? CollisionMask.Underground
                : (CollisionMask.OnGround | CollisionMask.Overground);
        }

        public override bool allowUnderground => true;

        public override void SetUnderground(bool underground) => requireUnderground = underground;
    }
}
