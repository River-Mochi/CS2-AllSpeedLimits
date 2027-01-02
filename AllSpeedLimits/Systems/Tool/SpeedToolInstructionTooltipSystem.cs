// <copyright file="SpeedToolInstructionTooltipSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Systems/Tool/SpeedToolInstructionTooltipSystem.cs
// Purpose: Vanilla cursor instruction while the speed selection tool has nothing selected.

namespace RoadRailSpeeds.Systems
{
    using Game.UI.Localization;
    using RoadRailSpeeds.Components;
    using Unity.Entities;
    using Game.UI.Tooltip;

    public partial class SpeedToolInstructionTooltipSystem : TooltipSystemBase
    {
        private SegmentSpeedToolSystem m_Tool = null!;
        private StringTooltip m_Instruction = null!;
        private RoadPropToolSystem m_RoadPropTool = null!;
        private StringTooltip m_RoadsideInstruction = null!;
        private StringTooltip m_RoadsideTarget = null!;
        private string m_LastHint = string.Empty;
        private string m_LastTargetHint = string.Empty;
        private int m_LastTargetCount = -1;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_Tool = World.GetOrCreateSystemManaged<SegmentSpeedToolSystem>();
            m_RoadPropTool = World.GetOrCreateSystemManaged<RoadPropToolSystem>();
            m_RoadsideInstruction = new StringTooltip
            {
                path = "allSpeedLimitsRoadside",
                value = LocalizedString.Id($"{Mod.ModId}.UI.hint.roadsideInstruction"),
            };
            m_RoadsideTarget = new StringTooltip { path = "allSpeedLimitsRoadsideTarget" };
            m_Instruction = new StringTooltip
            {
                path = "allSpeedLimitsSelect",
                value = LocalizedString.Id($"{Mod.ModId}.UI.hint.instruction"),
            };
        }

        protected override void OnUpdate()
        {
            if (m_RoadPropTool.IsActive)
            {
                ShowRoadsideHint();
                return;
            }

            if (m_Tool.IsActive && m_Tool.SelectedEdges.Count == 0 && !m_Tool.IsDraggingSelection)
            {
                AddMouseTooltip(m_Instruction);
            }
        }

        private void ShowRoadsideHint()
        {
            Entity hover = m_RoadPropTool.Hover;
            string hint = m_RoadPropTool.ResetMode ? "hint.roadsideReset" : "hint.roadsideInstruction";
            if (hover != Entity.Null && EntityManager.Exists(hover))
            {
                RoadPropTargetPreview preview = m_RoadPropTool.HoverPreview;
                if (m_RoadPropTool.IsDragging && m_RoadPropTool.Picked.ContainsKey(hover))
                {
                    hint = m_RoadPropTool.PendingAction == PropVisibility.Hide ? "hint.roadsidePendingHide" :
                        m_RoadPropTool.PendingAction == PropVisibility.Show ? "hint.roadsidePendingShow" : "hint.roadsidePendingReset";
                }
                else if (!preview.Eligible)
                {
                    hint = "hint.roadsideProtected";
                }
                else if (preview.Count == 0 && preview.Override == PropVisibility.Default)
                {
                    hint = "hint.roadsideNoProps";
                }
                else if (preview.Override == PropVisibility.Default)
                {
                    hint = preview.DefaultHidden ? "hint.roadsideDefaultHidden" : "hint.roadsideDefaultVisible";
                }
                else
                {
                    hint = preview.Override == PropVisibility.Hide ? "hint.roadsideManualHidden" : "hint.roadsideManualVisible";
                }

                string targetHint = EntityManager.HasComponent<Game.Net.Node>(hover)
                    ? "hint.roadsideTargetNode" : "hint.roadsideTargetSegment";
                if (targetHint != m_LastTargetHint || preview.Count != m_LastTargetCount)
                {
                    m_LastTargetHint = targetHint;
                    m_LastTargetCount = preview.Count;
                    m_RoadsideTarget.value = LocalizedString.Id($"{Mod.ModId}.UI.{targetHint}",
                        ("COUNT", LocalizedString.Value(preview.Count.ToString())));
                }

                AddMouseTooltip(m_RoadsideTarget);
            }

            if (hint != m_LastHint)
            {
                m_LastHint = hint;
                m_RoadsideInstruction.value = LocalizedString.Id($"{Mod.ModId}.UI.{hint}");
            }

            AddMouseTooltip(m_RoadsideInstruction);
        }
    }
}

