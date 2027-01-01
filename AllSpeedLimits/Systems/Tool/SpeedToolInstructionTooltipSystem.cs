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
    using Game.UI.Tooltip;

    public partial class SpeedToolInstructionTooltipSystem : TooltipSystemBase
    {
        private SegmentSpeedToolSystem m_Tool = null!;
        private StringTooltip m_Instruction = null!;
        private RoadPropToolSystem m_RoadPropTool = null!;
        private StringTooltip m_RoadsideInstruction = null!;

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
                AddMouseTooltip(m_RoadsideInstruction);
                return;
            }

            if (m_Tool.IsActive && m_Tool.SelectedEdges.Count == 0 && !m_Tool.IsDraggingSelection)
            {
                AddMouseTooltip(m_Instruction);
            }
        }
    }
}
