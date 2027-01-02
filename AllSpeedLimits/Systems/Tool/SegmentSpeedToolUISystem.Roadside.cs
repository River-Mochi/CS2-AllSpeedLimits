// <copyright file="SegmentSpeedToolUISystem.Roadside.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Bindings for the Roadside tab's Manual mode. Choices last for the session only;
// the overrides themselves are saved with the city.

using RoadRailSpeeds.Extensions; // ValueBindingHelper

namespace RoadRailSpeeds.Systems
{
    public partial class SegmentSpeedToolUISystem
    {
        private RoadPropToolSystem m_RoadPropTool = null!;
        private ValueBindingHelper<bool> m_RoadsideManualBinding = null!;
        private ValueBindingHelper<int> m_RoadsideCategoryBinding = null!;
        private ValueBindingHelper<bool> m_RoadsideResetBinding = null!;
        private ValueBindingHelper<bool> m_RoadsideToolActiveBinding = null!;

        private void CreateRoadsideToolBindings()
        {
            m_RoadPropTool = World.GetOrCreateSystemManaged<RoadPropToolSystem>();
            m_RoadsideManualBinding = CreateBinding("ROADSIDE_MANUAL", false);
            m_RoadsideCategoryBinding = CreateBinding("ROADSIDE_CATEGORY", 0);
            m_RoadsideResetBinding = CreateBinding("ROADSIDE_RESET", false);
            m_RoadsideToolActiveBinding = CreateBinding("ROADSIDE_TOOL_ACTIVE", false);
            CreateTrigger<bool>("SET_ROADSIDE_MANUAL", HandleSetRoadsideManual);
            CreateTrigger<int>("SET_ROADSIDE_CATEGORY", HandleSetRoadsideCategory);
            CreateTrigger<bool>("SET_ROADSIDE_RESET", HandleSetRoadsideReset);
            CreateTrigger<bool>("RELEASE_ROADSIDE_TOOL", _ => m_RoadPropTool.Release());
        }

        private void HandleSetRoadsideManual(bool manual)
        {
            m_RoadsideManualBinding.Value = manual;
            if (manual)
            {
                UseRoadPropTool();
            }
            else
            {
                m_RoadPropTool.Release();
            }
        }

        private void HandleSetRoadsideCategory(int category)
        {
            if (category < 0 || category > 2)
            {
                return;
            }

            m_RoadsideCategoryBinding.Value = category;
            m_RoadsideResetBinding.Value = false;
            UseRoadPropTool();
        }

        private void HandleSetRoadsideReset(bool reset)
        {
            m_RoadsideResetBinding.Value = reset;
            UseRoadPropTool();
        }

        // Only a click in the panel takes the tool; a vanilla tool is never reclaimed otherwise.
        private void UseRoadPropTool()
        {
            if (!m_MainPanelOpenBinding.Value || !m_RoadsideManualBinding.Value)
            {
                return;
            }

            m_RoadPropTool.SetMode((PropCategory)(m_RoadsideCategoryBinding.Value + (int)PropCategory.Hydrant),
                m_RoadsideResetBinding.Value);
            m_RoadPropTool.Activate();
        }

        private void UpdateRoadsideToolBinding()
        {
            bool active = m_RoadPropTool.IsActive;
            bool reset = active && m_RoadPropTool.ResetMode;
            if (m_RoadsideResetBinding.Value != reset)
            {
                m_RoadsideResetBinding.Value = reset;
            }
            if (m_RoadsideToolActiveBinding.Value != active)
            {
                m_RoadsideToolActiveBinding.Value = active;
            }
        }
    }
}

