// <copyright file="SegmentSpeedToolUISystem.Settings.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Systems/Tool/SegmentSpeedToolUISystem.Settings.cs
// Purpose: Settings, unit preference, panel layout, selection-filter, and activation handlers.

using CS2Shared.RiverMochi;            // LogUtils
using Game.Prefabs;                    // PrefabSystem, ThemePrefab
using Unity.Entities;                  // Entity

namespace RoadRailSpeeds.Systems
{

    public partial class SegmentSpeedToolUISystem
    {
        private void HandleSetHideSpeedMarkers(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideSpeedMarkers == hidden)
            {
                return;
            }

            m_Settings.HideSpeedMarkers = hidden;
            m_Settings.ApplyAndSave();
            m_HideSpeedMarkersBinding.Value = hidden;
            RequestUpdate();
        }

        private void HandleSetHideRoadHydrants(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideRoadHydrants == hidden)
            {
                return;
            }

            m_Settings.HideRoadHydrants = hidden;
            m_Settings.ApplyAndSave();
            m_HideRoadHydrantsBinding.Value = m_Settings.HideRoadHydrants;
            RequestUpdate();
        }

        private void HandleSetHideRoadElectricalBoxes(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideRoadElectricalBoxes == hidden)
            {
                return;
            }

            m_Settings.HideRoadElectricalBoxes = hidden;
            m_Settings.ApplyAndSave();
            m_HideRoadElectricalBoxesBinding.Value = m_Settings.HideRoadElectricalBoxes;
            RequestUpdate();
        }

        private void HandleSetHideStreetLamps(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideStreetLamps == hidden)
            {
                return;
            }

            m_Settings.HideStreetLamps = hidden;
            m_Settings.ApplyAndSave();
            m_HideStreetLampsBinding.Value = m_Settings.HideStreetLamps;
            RequestUpdate();
        }

        private void HandleSetHideLampsAllStreets(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideLampsAllStreets == hidden)
            {
                return;
            }

            m_Settings.HideLampsAllStreets = hidden;
            m_Settings.ApplyAndSave();
            m_HideLampsAllStreetsBinding.Value = m_Settings.HideLampsAllStreets;
            RequestUpdate();
        }

        private void HandleSetHideLampsAlleys(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideLampsAlleys == hidden)
            {
                return;
            }

            m_Settings.HideLampsAlleys = hidden;
            m_Settings.ApplyAndSave();
            m_HideLampsAlleysBinding.Value = m_Settings.HideLampsAlleys;
            RequestUpdate();
        }

        private void HandleSetHideLampsSmallRoads(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideLampsSmallRoads == hidden)
            {
                return;
            }

            m_Settings.HideLampsSmallRoads = hidden;
            m_Settings.ApplyAndSave();
            m_HideLampsSmallRoadsBinding.Value = m_Settings.HideLampsSmallRoads;
            RequestUpdate();
        }

        private void HandleSetHideSpeedPaint(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideSpeedPaint == hidden)
            {
                return;
            }

            m_Settings.HideSpeedPaint = hidden;
            m_Settings.ApplyAndSave();
            m_HideSpeedPaintBinding.Value = hidden;
            RequestUpdate();
        }

        private void HandleSetHideStreetNameSigns(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideStreetNameSigns == hidden)
            {
                return;
            }

            m_Settings.HideStreetNameSigns = hidden;
            m_Settings.ApplyAndSave();
            m_HideStreetNameSignsBinding.Value = hidden;
            RequestUpdate();
        }

        private void HandleSetHideRoadsideSpeedSigns(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideRoadsideSpeedSigns == hidden)
            {
                return;
            }

            m_Settings.HideRoadsideSpeedSigns = hidden;
            m_Settings.ApplyAndSave();
            m_HideRoadsideSpeedSignsBinding.Value = hidden;
            RequestUpdate();
        }

        private void HandleSetHideLaneArrows(bool hidden)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.HideLaneArrows == hidden)
            {
                return;
            }

            m_Settings.HideLaneArrows = hidden;
            m_Settings.ApplyAndSave();
            m_HideLaneArrowsBinding.Value = hidden;
            RequestUpdate();
        }

        private void HandleSetToolPanelPosition(int x, int y)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null)
            {
                return;
            }

            x = ClampPanelPosition(x);
            y = ClampPanelPosition(y);
            if (m_Settings.ToolPanelPositionX == x && m_Settings.ToolPanelPositionY == y)
            {
                return;
            }

            m_Settings.ToolPanelPositionX = x;
            m_Settings.ToolPanelPositionY = y;
            m_Settings.ApplyAndSave();
            m_ToolPanelXBinding.Value = x;
            m_ToolPanelYBinding.Value = y;
            RequestUpdate();
        }

        private void HandleSetLastPanelTab(int tab)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || tab < 0 || tab > 2 || m_Settings.LastPanelTab == tab)
            {
                return;
            }

            m_Settings.LastPanelTab = tab;
            m_Settings.ApplyAndSave();
            m_LastPanelTabBinding.Value = tab;
            RequestUpdate();
        }

        private void HandleSetSelectionInfoExpanded(bool expanded)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.SelectionInfoExpanded == expanded)
            {
                return;
            }

            m_Settings.SelectionInfoExpanded = expanded;
            m_Settings.ApplyAndSave();
            m_SelectionInfoExpandedBinding.Value = expanded;
            RequestUpdate();
        }

        private void HandleSetSliderExpanded(bool expanded)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.SliderExpanded == expanded)
            {
                return;
            }

            m_Settings.SliderExpanded = expanded;
            m_Settings.ApplyAndSave();
            m_SliderExpandedBinding.Value = expanded;
            RequestUpdate();
        }

        private void HandleSetWholeCityExpanded(bool expanded)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.WholeCityExpanded == expanded)
            {
                return;
            }

            m_Settings.WholeCityExpanded = expanded;
            m_Settings.ApplyAndSave();
            m_WholeCityExpandedBinding.Value = expanded;
            RequestUpdate();
        }

        private void HandleSetStatsExpanded(bool expanded)
        {
            m_Settings ??= Mod.Settings;
            if (m_Settings == null || m_Settings.StatsExpanded == expanded)
            {
                return;
            }

            m_Settings.StatsExpanded = expanded;
            m_Settings.ApplyAndSave();
            m_StatsExpandedBinding.Value = expanded;
            m_LastVehicleStatsRefreshTime = -1f;
            RequestUpdate();
        }

        // Selection type filter toggles. The tool reads these flags when it builds its raycast mask.
        private void HandleSetSelectPaths(bool enabled)
        {
            if (!enabled && !m_SegmentSpeedTool.IncludeRoads && !m_SegmentSpeedTool.IncludeRails && !m_SegmentSpeedTool.IncludeWater)
            {
                return;
            }

            m_SegmentSpeedTool.IncludePaths = enabled;
            m_SelectPathsBinding.Value = enabled;
            m_SegmentSpeedTool.RefreshSelectionFilters();
        }

        private void HandleSetShowInvisible(bool enabled)
        {
            m_SegmentSpeedTool.SetShowInvisible(enabled);
            m_ShowInvisibleBinding.Value = m_SegmentSpeedTool.ShowInvisible;
            if (m_SegmentSpeedTool.IsActive)
            {
                m_SegmentSpeedTool.RefreshSelectionFilters();
            }
        }

        private void HandleSetSelectRoads(bool enabled)
        {
            if (!enabled && !m_SegmentSpeedTool.IncludePaths && !m_SegmentSpeedTool.IncludeRails && !m_SegmentSpeedTool.IncludeWater)
            {
                return;
            }

            m_SegmentSpeedTool.IncludeRoads = enabled;
            m_SelectRoadsBinding.Value = enabled;
            m_SegmentSpeedTool.RefreshSelectionFilters();
        }

        private void HandleSetSelectRails(bool enabled)
        {
            if (!enabled && !m_SegmentSpeedTool.IncludePaths && !m_SegmentSpeedTool.IncludeRoads && !m_SegmentSpeedTool.IncludeWater)
            {
                return;
            }

            m_SegmentSpeedTool.IncludeRails = enabled;
            m_SelectRailsBinding.Value = enabled;
            m_SegmentSpeedTool.RefreshSelectionFilters();
        }

        private void HandleSetSelectWater(bool enabled)
        {
            if (!enabled && !m_SegmentSpeedTool.IncludePaths && !m_SegmentSpeedTool.IncludeRoads && !m_SegmentSpeedTool.IncludeRails)
            {
                return;
            }

            m_SegmentSpeedTool.IncludeWater = enabled;
            m_SelectWaterBinding.Value = enabled;
            m_SegmentSpeedTool.RefreshSelectionFilters();
        }

        private static int ClampPanelPosition(int value)
        {
            const int limit = 20000;
            if (value < 0)
            {
                return -1;
            }

            return value > limit ? limit : value;
        }

        private bool ShouldShowMetric()
        {
            try
            {
                bool isEUMap = true;

                if (m_CityConfigurationSystem.defaultTheme != Entity.Null)
                {
                    PrefabSystem prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
                    ThemePrefab theme = prefabSystem.GetPrefab<ThemePrefab>(m_CityConfigurationSystem.defaultTheme);
                    string themeName = theme?.name ?? string.Empty;

                    isEUMap = !themeName.Equals("North American", System.StringComparison.Ordinal);
                }

                return m_Settings?.ShouldShowMetric(isEUMap) ?? isEUMap;
            }
            catch (System.Exception ex)
            {
                LogUtils.Warn($"Failed to determine unit preference: {ex.GetType().Name}: {ex.Message}", ex);
                return true;
            }
        }

        private int GetPanelSliderIncrement()
        {
            int increment = m_Settings?.PanelSliderIncrement ?? 10;
            if (increment < 5)
            {
                return 5;
            }

            if (increment > 25)
            {
                return 25;
            }

            return increment;
        }

        private int GetTooltipFontScale()
        {
            int scale = m_Settings?.TooltipFontScale ?? 110;
            if (scale < 100)
            {
                return 100;
            }

            if (scale > 140)
            {
                return 140;
            }

            return scale;
        }

        private void HandleToggleUnit()
        {
            if (m_Settings == null)
            {
                return;
            }

            // Title-bar unit button cycles the same setting used by Options:
            // A -> km -> mi -> A. Keep this as a real three-state control.
            m_Settings.SpeedUnitPreference = m_Settings.SpeedUnitPreference switch
            {
                SpeedLimitsSetting.SpeedUnit.Auto => SpeedLimitsSetting.SpeedUnit.Metric,
                SpeedLimitsSetting.SpeedUnit.Metric => SpeedLimitsSetting.SpeedUnit.Imperial,
                _ => SpeedLimitsSetting.SpeedUnit.Auto
            };

            m_Settings.ApplyAndSave();

            m_ShowMetricBinding.Value = ShouldShowMetric();
            m_UnitModeBinding.Value = (int)m_Settings.SpeedUnitPreference;

            RequestUpdate();
        }

        private void HandleSetPanelSpeedUnit(bool showMetric)
        {
            if (m_Settings == null)
            {
                return;
            }

            SpeedLimitsSetting.SpeedUnit nextPreference = showMetric
                ? SpeedLimitsSetting.SpeedUnit.Metric
                : SpeedLimitsSetting.SpeedUnit.Imperial;

            if (m_Settings.SpeedUnitPreference != nextPreference)
            {
                m_Settings.SpeedUnitPreference = nextPreference;
                m_Settings.ApplyAndSave();
            }

            m_ShowMetricBinding.Value = ShouldShowMetric();
            m_UnitModeBinding.Value = (int)m_Settings.SpeedUnitPreference;

            RequestUpdate();
        }

        private void HandleSetPanelOpen(bool open)
        {
            m_MainPanelOpenBinding.Value = open;
            if (!open)
            {
                m_RoadPropTool.Release();
            }

            int tab = m_Settings?.LastPanelTab ?? 0;
            m_OpenAllPathsBinding.Value = open && tab == 2;
            // Only the Speed Limits tab needs the selection tool. Roadside and Bikes leave
            // whatever tool the player is using alone.
            if (!open || tab == 0)
            {
                HandleActivateTool(open);
            }

            visible = open;
            RequestUpdate();
        }

        private void HandleSetRoadsideCollapsed(int collapsed)
        {
            if (m_Settings == null || m_Settings.RoadsideCollapsed == collapsed)
            {
                return;
            }

            m_Settings.RoadsideCollapsed = collapsed;
            m_Settings.ApplyAndSave();
            m_RoadsideCollapsedBinding.Value = collapsed;
        }

        // Switches the selection tool only; panel visibility is separate.
        private void HandleActivateTool(bool enable)
        {
            if (enable && m_SegmentSpeedTool.IsActive)
            {
                return;
            }

            if (!enable)
            {
                m_SelectionCounterBinding.Value = 0;
                m_InitialSpeedBinding.Value = 50f;
                m_CurrentSpeedMixedBinding.Value = false;
                m_VanillaSpeedBinding.Value = -1f;
                m_VanillaSpeedMixedBinding.Value = false;
                m_IsTrackTypeBinding.Value = false;
                m_IsWaterwayTypeBinding.Value = false;
                ClearCityVehicleStatsBindings();
                ClearCityApplyBindings();
                ClearMarkerTooltipBindings();
                m_LastVehicleStatsRefreshTime = -1f;
                m_SelectedEdges.Clear();
                m_SelectedEntity = Entity.Null;
                m_LastCheckedEntity = Entity.Null;
            }
            else
            {
                // Opening the tool resets all network filters to on. Update the chips here as well
                // so the panel cannot show an old filter state that the tool is no longer using.
                m_SelectPathsBinding.Value = true;
                m_ShowInvisibleBinding.Value = m_SegmentSpeedTool.ShowInvisible;
                m_SelectRoadsBinding.Value = true;
                m_SelectRailsBinding.Value = true;
                m_SelectWaterBinding.Value = true;
            }

            m_SegmentSpeedTool.ToggleTool(enable);
            m_ToolActiveBinding.Value = m_SegmentSpeedTool.IsActive;

            RequestUpdate();
        }

    }
}
