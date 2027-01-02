// <copyright file="RoadPropToolSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Manual Roadside tool. Left/right drag hides/shows a road or junction;
// reset mode removes the override. No render tags or simulation changes are made by preview.

using System.Collections.Generic;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using RoadRailSpeeds.Components;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.Scripting;

namespace RoadRailSpeeds.Systems
{
    public partial class RoadPropToolSystem : ToolBaseSystem
    {
        public const string kToolID = "AllSpeedLimitsRoadProps";

        private RoadPropVisibilitySystem m_Visibility = null!;
        private readonly Dictionary<Entity, RoadPropTargetPreview> m_Picked = new();
        private Entity m_Hover;
        private RoadPropTargetPreview m_HoverPreview;
        private RoadPropConfig m_PreviewConfig;
        private float m_HoverRefreshAt;
        private int m_DragButton; // 0 = none, 1 = left, 2 = right
        private PropVisibility m_PendingAction;

        internal PropCategory Category { get; private set; } = PropCategory.Hydrant;
        internal bool ResetMode { get; private set; }
        internal Entity Hover => m_Hover;
        internal RoadPropTargetPreview HoverPreview => m_HoverPreview;
        internal IReadOnlyDictionary<Entity, RoadPropTargetPreview> Picked => m_Picked;
        internal bool IsDragging => m_DragButton != 0;
        internal PropVisibility PendingAction => m_PendingAction;

        public override string toolID => kToolID;
        public bool IsActive => m_ToolSystem?.activeTool == this;

        internal void SetMode(PropCategory category, bool reset)
        {
            if (Category != category || ResetMode != reset)
            {
                ClearTargets();
                Category = category;
                ResetMode = reset;
            }
        }

        internal void Activate()
        {
            if (!IsActive)
            {
                m_ToolSystem.selected = Entity.Null;
                m_ToolSystem.activeTool = this;
            }
        }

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
            cancelAction.shouldBeEnabled = true;
        }

        [Preserve]
        protected override void OnStopRunning()
        {
            ClearTargets();
            ResetMode = false;
            applyAction.shouldBeEnabled = false;
            secondaryApplyAction.shouldBeEnabled = false;
            cancelAction.shouldBeEnabled = false;
            requireNet = Layer.None;
            base.OnStopRunning();
        }

        protected override JobHandle OnUpdate(JobHandle inputDeps)
        {
            // Right mouse is bound to both Cancel and Secondary Apply in vanilla.
            // Preserve Escape even if the secondary button is held.
            bool rightPressed = secondaryApplyAction.WasPressedThisFrame();
            bool rightHeld = secondaryApplyAction.IsPressed();
            bool escapePressed = UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true;
            if (escapePressed || (cancelAction.WasPressedThisFrame() && !rightPressed && !rightHeld))
            {
                ClearTargets();
                Release();
                return inputDeps;
            }

            // UI/focus loss must not commit a partial drag.
            if (!m_HasFocus || Game.Input.InputManager.instance.mouseOverUI)
            {
                ClearTargets();
                return inputDeps;
            }

            Entity hit = GetRaycastResult(out Entity owner, out Game.Common.RaycastHit _) &&
                m_Visibility.IsOverrideTarget(owner) ? owner : Entity.Null;
            UpdateHover(hit);

            bool leftPressed = applyAction.WasPressedThisFrame();
            if (IsDragging && ((m_DragButton == 1 && rightPressed) ||
                (m_DragButton == 2 && leftPressed)))
            {
                ClearGesture(); // opposing button cancels; no accidental second action
                return inputDeps;
            }

            if (!IsDragging && (leftPressed || rightPressed))
            {
                if (leftPressed && rightPressed)
                {
                    return inputDeps;
                }

                if (hit == Entity.Null)
                {
                    Release(); // click away from roads to exit
                    return inputDeps;
                }

                if (ResetMode && rightPressed)
                {
                    SetMode(Category, false);
                    return inputDeps;
                }

                m_DragButton = leftPressed ? 1 : 2;
                m_PendingAction = ResetMode ? PropVisibility.Default :
                    (leftPressed ? PropVisibility.Hide : PropVisibility.Show);
                AddHover();
            }

            if (IsDragging)
            {
                bool held = m_DragButton == 1 ? applyAction.IsPressed() : secondaryApplyAction.IsPressed();
                bool released = m_DragButton == 1 ? applyAction.WasReleasedThisFrame() :
                    secondaryApplyAction.WasReleasedThisFrame();
                if (held || released)
                {
                    AddHover();
                }

                if (released)
                {
                    if (m_Picked.Count != 0)
                    {
                        m_Visibility.SetOverrides(m_Picked.Keys,
                            Category == PropCategory.Hydrant ? m_PendingAction : (PropVisibility?)null,
                            Category == PropCategory.ElectricalBox ? m_PendingAction : (PropVisibility?)null,
                            Category == PropCategory.StreetLamp ? m_PendingAction : (PropVisibility?)null);
                    }

                    ClearGesture();
                    // Re-read the component immediately to reflect the committed state.
                    m_Hover = Entity.Null;
                    m_HoverRefreshAt = 0f;
                    UpdateHover(hit);
                }
                else if (!held)
                {
                    ClearGesture();
                }
            }

            return inputDeps;
        }

        private void UpdateHover(Entity hit)
        {
            RoadPropConfig config = m_Visibility.AppliedConfig;
            float now = UnityEngine.Time.unscaledTime;
            if (hit == m_Hover && config.Equals(m_PreviewConfig) && now < m_HoverRefreshAt)
            {
                return;
            }

            m_Hover = hit;
            m_PreviewConfig = config;
            m_HoverRefreshAt = now + 0.25f;
            m_HoverPreview = hit == Entity.Null ? default : m_Visibility.GetTargetPreview(hit, Category);
        }

        private void AddHover()
        {
            if (m_Hover != Entity.Null && m_HoverPreview.CanApply(m_PendingAction) &&
                !m_Picked.ContainsKey(m_Hover))
            {
                m_Picked.Add(m_Hover, m_HoverPreview);
            }
        }

        private void ClearGesture()
        {
            m_Picked.Clear();
            m_DragButton = 0;
        }

        private void ClearTargets()
        {
            ClearGesture();
            m_Hover = Entity.Null;
            m_HoverPreview = default;
            m_HoverRefreshAt = 0f;
        }

        public override PrefabBase GetPrefab() => null!;
        public override bool TrySetPrefab(PrefabBase prefab) => false;

        public override void InitializeRaycast()
        {
            base.InitializeRaycast();
            m_ToolRaycastSystem.typeMask = TypeMask.Net;
            m_ToolRaycastSystem.netLayerMask = Layer.Road | Layer.PublicTransportRoad;
            m_ToolRaycastSystem.collisionMask = requireUnderground ?
                CollisionMask.Underground : (CollisionMask.OnGround | CollisionMask.Overground);
        }

        public override bool allowUnderground => true;
        public override void SetUnderground(bool underground) => requireUnderground = underground;
    }
}
