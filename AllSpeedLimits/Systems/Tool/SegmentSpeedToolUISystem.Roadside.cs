// <copyright file="SegmentSpeedToolUISystem.Roadside.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Purpose: Bindings for the Roadside tab's Manual mode. Choices last for the session only;
// the overrides themselves are saved with the city.

using RoadRailSpeeds.Components;
using RoadRailSpeeds.Extensions; // ValueBindingHelper

namespace RoadRailSpeeds.Systems
{
    public partial class SegmentSpeedToolUISystem
    {
        private RoadPropToolSystem m_RoadPropTool = null!;
        private ValueBindingHelper<bool> m_RoadsideManualBinding = null!;
        private ValueBindingHelper<int> m_RoadsideCategoryBinding = null!;
        private ValueBindingHelper<int> m_RoadsideActionBinding = null!;
        private ValueBindingHelper<bool> m_RoadsideJunctionsBinding = null!;
        private ValueBindingHelper<bool> m_RoadsideToolActiveBinding = null!;

        private void CreateRoadsideToolBindings()
        {
            m_RoadPropTool = World.GetOrCreateSystemManaged<RoadPropToolSystem>();
            m_RoadsideManualBinding = CreateBinding("ROADSIDE_MANUAL", false);
            m_RoadsideCategoryBinding = CreateBinding("ROADSIDE_CATEGORY", 0);
            m_RoadsideActionBinding = CreateBinding("ROADSIDE_ACTION", (int)PropVisibility.Hide);
            m_RoadsideJunctionsBinding = CreateBinding("ROADSIDE_JUNCTIONS", true);
            m_RoadsideToolActiveBinding = CreateBinding("ROADSIDE_TOOL_ACTIVE", false);
            CreateTrigger<bool>("SET_ROADSIDE_MANUAL", HandleSetRoadsideManual);
            CreateTrigger<int>("SET_ROADSIDE_CATEGORY", HandleSetRoadsideCategory);
            CreateTrigger<int>("SET_ROADSIDE_ACTION", HandleSetRoadsideAction);
            CreateTrigger<bool>("SET_ROADSIDE_JUNCTIONS", HandleSetRoadsideJunctions);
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
            UseRoadPropTool();
        }

        private void HandleSetRoadsideAction(int action)
        {
            if (action < (int)PropVisibility.Default || action > (int)PropVisibility.Show)
            {
                return;
            }

            m_RoadsideActionBinding.Value = action;
            UseRoadPropTool();
        }

        private void HandleSetRoadsideJunctions(bool include)
        {
            m_RoadsideJunctionsBinding.Value = include;
            m_RoadPropTool.IncludeJunctions = include;
        }

        // Only a click in the panel takes the tool; a vanilla tool is never reclaimed otherwise.
        private void UseRoadPropTool()
        {
            if (!m_MainPanelOpenBinding.Value || !m_RoadsideManualBinding.Value)
            {
                return;
            }

            m_RoadPropTool.Category = (PropCategory)(m_RoadsideCategoryBinding.Value + (int)PropCategory.Hydrant);
            m_RoadPropTool.Action = (PropVisibility)m_RoadsideActionBinding.Value;
            m_RoadPropTool.IncludeJunctions = m_RoadsideJunctionsBinding.Value;
            m_RoadPropTool.Activate();
        }

        private void UpdateRoadsideToolBinding()
        {
            bool active = m_RoadPropTool.IsActive;
            if (m_RoadsideToolActiveBinding.Value != active)
            {
                m_RoadsideToolActiveBinding.Value = active;
            }
        }
    }
}
