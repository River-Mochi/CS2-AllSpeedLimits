// <copyright file="SegmentSpeedToolUISystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Systems/Tool/SegmentSpeedToolUISystem.cs
// Purpose: C# bridge between React bindings and the segment speed tool panel.

using System.Collections.Generic;      // List
using Colossal.UI.Binding;            // IJsonWriter
using Game.Common;                     // Deleted, Destroyed
using Game.Input;                      // InputManager
using Game.Net;                        // Edge, Curve, Road, tracks
using Game.Prefabs;                    // PrefabRef
using RoadRailSpeeds.Extensions;       // ExtendedInfoSectionBase, ValueBindingHelper
using Unity.Entities;                  // Entity, EntityQuery
using UnityEngine;                     // Screen, Vector3
using Temp = Game.Tools.Temp;          // Temp alias
using SubLane = Game.Net.SubLane;

namespace RoadRailSpeeds.Systems
{

    public partial class SegmentSpeedToolUISystem : ExtendedInfoSectionBase
    {
        private SegmentSpeedToolSystem m_SegmentSpeedTool = null!;
        private Game.UI.InGame.SelectedInfoUISystem m_SelectedInfoUISystem = null!;
        private Game.City.CityConfigurationSystem m_CityConfigurationSystem = null!;
        private SpeedLimitMarkerRenderSystem m_SpeedLimitMarkerRenderSystem = null!;
        private GlobalPathSpeedSystem m_GlobalPathSpeedSystem = null!;
        private RoadMarkingVisibilitySystem m_RoadMarkingVisibilitySystem = null!;
        private RoadPropVisibilitySystem m_RoadPropVisibilitySystem = null!;

        private Entity m_SelectedEntity;
        private Entity m_LastCheckedEntity;

        private readonly List<Entity> m_SelectedEdges = new();
#if DEBUG
        // Esc closes the tool before the Options-menu debug report can inspect its live selection.
        // Keep the last non-empty selection only in Debug builds; this never changes segment data.
        private readonly List<Entity> m_DebugLastSelectedEdges = new();
#endif
        private readonly List<float> m_Speeds = new();
        private EntityQuery m_AdjustableEdgeQuery;

        private ValueBindingHelper<float> m_InitialSpeedBinding = null!;
        private ValueBindingHelper<int> m_PanelButtonLocationBinding = null!;
        private ValueBindingHelper<bool> m_ToolActiveBinding = null!;
        private ValueBindingHelper<int> m_SelectionCounterBinding = null!;
        private ValueBindingHelper<bool> m_MainPanelOpenBinding = null!;
        private ValueBindingHelper<bool> m_ShowMetricBinding = null!;
        private ValueBindingHelper<bool> m_IsTrackTypeBinding = null!;
        private ValueBindingHelper<bool> m_IsWaterwayTypeBinding = null!;
        private ValueBindingHelper<bool> m_SelectPathsBinding = null!;
        private ValueBindingHelper<bool> m_ShowInvisibleBinding = null!;
        private ValueBindingHelper<bool> m_SelectRoadsBinding = null!;
        private ValueBindingHelper<bool> m_SelectRailsBinding = null!;
        private ValueBindingHelper<bool> m_SelectWaterBinding = null!;
        private ValueBindingHelper<bool> m_OpenAllPathsBinding = null!;
        private ValueBindingHelper<bool> m_BicycleTuningEnabledBinding = null!;
        private ValueBindingHelper<int> m_BicycleSpeedPercentBinding = null!;
        private ValueBindingHelper<int> m_GlobalPathPercentBinding = null!;
        private ValueBindingHelper<bool> m_GlobalPathBusyBinding = null!;
        private ValueBindingHelper<int> m_GlobalPathProcessedBinding = null!;
        private ValueBindingHelper<int> m_GlobalPathTotalBinding = null!;
        private ValueBindingHelper<int> m_UnitModeBinding = null!;
        private ValueBindingHelper<bool> m_DoubleSpeedDisplayBinding = null!;
        private ValueBindingHelper<bool> m_CurrentSpeedMixedBinding = null!;
        private ValueBindingHelper<float> m_VanillaSpeedBinding = null!;
        private ValueBindingHelper<bool> m_VanillaSpeedMixedBinding = null!;
        private ValueBindingHelper<bool> m_SyncSliderWithSelectionBinding = null!;
        private ValueBindingHelper<int> m_PanelSliderIncrementBinding = null!;
        private ValueBindingHelper<int> m_TooltipFontScaleBinding = null!;
        private ValueBindingHelper<int> m_RoadsideInitialAffectedBinding = null!;
        private ValueBindingHelper<bool> m_HideSpeedPaintBinding = null!;
        private ValueBindingHelper<bool> m_HideStreetNameSignsBinding = null!;
        private ValueBindingHelper<bool> m_HideRoadsideSpeedSignsBinding = null!;
        private ValueBindingHelper<bool> m_HideLaneArrowsBinding = null!;
        private ValueBindingHelper<bool> m_HideRoadHydrantsBinding = null!;
        private ValueBindingHelper<bool> m_HideRoadElectricalBoxesBinding = null!;
        private ValueBindingHelper<bool> m_HideStreetLampsBinding = null!;
        private ValueBindingHelper<bool> m_HideLampsAllStreetsBinding = null!;
        private ValueBindingHelper<bool> m_HideLampsAlleysBinding = null!;
        private ValueBindingHelper<bool> m_HideLampsSmallRoadsBinding = null!;
        private ValueBindingHelper<bool> m_HideSpeedMarkersBinding = null!;
        private ValueBindingHelper<int> m_CityCarTotalBinding = null!;
        private ValueBindingHelper<int> m_CityCarActiveBinding = null!;
        private ValueBindingHelper<int> m_CityCarParkedBinding = null!;
        private ValueBindingHelper<int> m_CityBikeTotalBinding = null!;
        private ValueBindingHelper<int> m_CityBikeActiveBinding = null!;
        private ValueBindingHelper<int> m_CityBikeParkedBinding = null!;
        private ValueBindingHelper<int> m_CityIndustryTotalBinding = null!;
        private ValueBindingHelper<int> m_CityIndustryActiveBinding = null!;
        private ValueBindingHelper<int> m_CityIndustryParkedBinding = null!;
        private ValueBindingHelper<int> m_CityBusTotalBinding = null!;
        private ValueBindingHelper<int> m_CityBusActiveBinding = null!;
        private ValueBindingHelper<int> m_CityBusParkedBinding = null!;
        private ValueBindingHelper<int> m_CityTaxiTotalBinding = null!;
        private ValueBindingHelper<int> m_CityTaxiActiveBinding = null!;
        private ValueBindingHelper<int> m_CityTaxiParkedBinding = null!;
        private ValueBindingHelper<bool> m_StatsExpandedBinding = null!;
        private ValueBindingHelper<bool> m_CityResetInProgressBinding = null!;
        private ValueBindingHelper<int> m_CityResetClearedBinding = null!;
        private ValueBindingHelper<int> m_CityResetTotalBinding = null!;
        private ValueBindingHelper<bool> m_CityApplyInProgressBinding = null!;
        private ValueBindingHelper<int> m_CityApplyAppliedBinding = null!;
        private ValueBindingHelper<int> m_CityApplyTotalBinding = null!;
        private ValueBindingHelper<string> m_MarkerTooltipTextBinding = null!;
        private ValueBindingHelper<float> m_MarkerTooltipXBinding = null!;
        private ValueBindingHelper<float> m_MarkerTooltipYBinding = null!;
        private ValueBindingHelper<float> m_SelectionClickXBinding = null!;
        private ValueBindingHelper<float> m_SelectionClickYBinding = null!;
        private ValueBindingHelper<int> m_ToolPanelXBinding = null!;
        private ValueBindingHelper<int> m_HintPanelXBinding = null!;
        private ValueBindingHelper<int> m_ToolPanelYBinding = null!;
        private ValueBindingHelper<int> m_HintPanelYBinding = null!;
        private ValueBindingHelper<int> m_LastPanelTabBinding = null!;
        private ValueBindingHelper<bool> m_SelectionInfoExpandedBinding = null!;
        private ValueBindingHelper<bool> m_SliderExpandedBinding = null!;
        private ValueBindingHelper<bool> m_WholeCityExpandedBinding = null!;

        private SpeedLimitsSetting? m_Settings;
        private ProxyAction? m_ToggleInvisibleAction;
        private float m_LastVehicleStatsRefreshTime = -1f;

        protected override string group => Mod.ModId + ".Systems.Tool." + nameof(SegmentSpeedToolUISystem);

        protected override bool displayForUnderConstruction => false;

        protected override void OnCreate()
        {
            base.OnCreate();

            m_InfoUISystem.AddMiddleSection(this);

            m_SelectedInfoUISystem = World.GetOrCreateSystemManaged<Game.UI.InGame.SelectedInfoUISystem>();
            m_SegmentSpeedTool = World.GetOrCreateSystemManaged<SegmentSpeedToolSystem>();
            m_CityConfigurationSystem = World.GetOrCreateSystemManaged<Game.City.CityConfigurationSystem>();
            m_SpeedLimitMarkerRenderSystem = World.GetOrCreateSystemManaged<SpeedLimitMarkerRenderSystem>();
            m_GlobalPathSpeedSystem = World.GetOrCreateSystemManaged<GlobalPathSpeedSystem>();
            m_RoadMarkingVisibilitySystem = World.GetOrCreateSystemManaged<RoadMarkingVisibilitySystem>();
            m_RoadPropVisibilitySystem = World.GetOrCreateSystemManaged<RoadPropVisibilitySystem>();
            m_Settings = Mod.Settings;

            m_AdjustableEdgeQuery = SystemAPI.QueryBuilder()
                .WithAll<Edge, Curve, PrefabRef, SubLane>()
                .WithNone<Deleted, Temp, Overridden>()
                .Build();

            // These keys are read by the React/COHTML UI.
            m_InitialSpeedBinding = CreateBinding("INFOPANEL_ROAD_SPEED", 50f);
            m_ToolActiveBinding = CreateBinding("TOOL_ACTIVE", false);
            m_PanelButtonLocationBinding = CreateBinding("PANEL_BUTTON_LOCATION", m_Settings?.PanelButtonLocation ?? (int)SpeedLimitsSetting.ButtonLocation.TopRight);
            m_SelectionCounterBinding = CreateBinding("SELECTION_COUNTER", 0);
            m_MainPanelOpenBinding = CreateBinding("MAIN_PANEL_OPEN", false);
            m_ShowMetricBinding = CreateBinding("SHOW_METRIC", true);
            m_IsTrackTypeBinding = CreateBinding("IS_TRACK_TYPE", false);
            m_IsWaterwayTypeBinding = CreateBinding("IS_WATERWAY_TYPE", false);
            m_UnitModeBinding = CreateBinding("UNIT_MODE", 0);
            m_DoubleSpeedDisplayBinding = CreateBinding("DOUBLE_SPEED_DISPLAY", false);
            m_CurrentSpeedMixedBinding = CreateBinding("CURRENT_SPEED_MIXED", false);
            m_VanillaSpeedBinding = CreateBinding("VANILLA_SPEED", -1f);
            m_VanillaSpeedMixedBinding = CreateBinding("VANILLA_SPEED_MIXED", false);
            m_SyncSliderWithSelectionBinding = CreateBinding("SYNC_SLIDER_WITH_SELECTION", true);
            m_PanelSliderIncrementBinding = CreateBinding("PANEL_SLIDER_INCREMENT", 10);
            m_TooltipFontScaleBinding = CreateBinding("TOOLTIP_FONT_SCALE", 110);
            m_RoadsideInitialAffectedBinding = CreateBinding("ROADSIDE_INITIAL_AFFECTED", 0);
            m_HideSpeedPaintBinding = CreateBinding("HIDE_SPEED_PAINT", false);
            m_HideStreetNameSignsBinding = CreateBinding("HIDE_STREET_NAME_SIGNS", false);
            m_HideRoadsideSpeedSignsBinding = CreateBinding("HIDE_ROADSIDE_SPEED_SIGNS", false);
            m_HideLaneArrowsBinding = CreateBinding("HIDE_LANE_ARROWS", false);
            m_HideRoadHydrantsBinding = CreateBinding("HIDE_ROAD_HYDRANTS", false);
            m_HideRoadElectricalBoxesBinding = CreateBinding("HIDE_ROAD_ELECTRICAL_BOXES", false);
            m_HideStreetLampsBinding = CreateBinding("HIDE_STREET_LAMPS", false);
            m_HideLampsAllStreetsBinding = CreateBinding("HIDE_LAMPS_ALL_STREETS", true);
            m_HideLampsAlleysBinding = CreateBinding("HIDE_LAMPS_ALLEYS", false);
            m_HideLampsSmallRoadsBinding = CreateBinding("HIDE_LAMPS_SMALL_ROADS", false);
            m_HideSpeedMarkersBinding = CreateBinding("HIDE_SPEED_MARKERS", false);
            m_CityCarTotalBinding = CreateBinding("CITY_CAR_TOTAL", 0);
            m_CityCarActiveBinding = CreateBinding("CITY_CAR_ACTIVE", 0);
            m_CityCarParkedBinding = CreateBinding("CITY_CAR_PARKED", 0);
            m_CityBikeTotalBinding = CreateBinding("CITY_BIKE_TOTAL", 0);
            m_CityBikeActiveBinding = CreateBinding("CITY_BIKE_ACTIVE", 0);
            m_CityBikeParkedBinding = CreateBinding("CITY_BIKE_PARKED", 0);
            m_CityIndustryTotalBinding = CreateBinding("CITY_INDUSTRY_TOTAL", 0);
            m_CityIndustryActiveBinding = CreateBinding("CITY_INDUSTRY_ACTIVE", 0);
            m_CityIndustryParkedBinding = CreateBinding("CITY_INDUSTRY_PARKED", 0);
            m_CityBusTotalBinding = CreateBinding("CITY_BUS_TOTAL", 0);
            m_CityBusActiveBinding = CreateBinding("CITY_BUS_ACTIVE", 0);
            m_CityBusParkedBinding = CreateBinding("CITY_BUS_PARKED", 0);
            m_CityTaxiTotalBinding = CreateBinding("CITY_TAXI_TOTAL", 0);
            m_CityTaxiActiveBinding = CreateBinding("CITY_TAXI_ACTIVE", 0);
            m_CityTaxiParkedBinding = CreateBinding("CITY_TAXI_PARKED", 0);
            m_StatsExpandedBinding = CreateBinding("STATS_EXPANDED", true);
            m_CityResetInProgressBinding = CreateBinding("CITY_RESET_IN_PROGRESS", false);
            m_CityResetClearedBinding = CreateBinding("CITY_RESET_CLEARED", 0);
            m_CityResetTotalBinding = CreateBinding("CITY_RESET_TOTAL", 0);
            m_CityApplyInProgressBinding = CreateBinding("CITY_APPLY_IN_PROGRESS", false);
            m_CityApplyAppliedBinding = CreateBinding("CITY_APPLY_APPLIED", 0);
            m_CityApplyTotalBinding = CreateBinding("CITY_APPLY_TOTAL", 0);
            m_MarkerTooltipTextBinding = CreateBinding("MARKER_TOOLTIP_TEXT", string.Empty);
            m_MarkerTooltipXBinding = CreateBinding("MARKER_TOOLTIP_X", 0f);
            m_MarkerTooltipYBinding = CreateBinding("MARKER_TOOLTIP_Y", 0f);
            m_SelectionClickXBinding = CreateBinding("SELECTION_CLICK_X", 0f);
            m_SelectionClickYBinding = CreateBinding("SELECTION_CLICK_Y", 0f);
            m_ToolPanelXBinding = CreateBinding("TOOL_PANEL_X", -1);
            m_HintPanelXBinding = CreateBinding("HINT_PANEL_X", -1);
            m_ToolPanelYBinding = CreateBinding("TOOL_PANEL_Y", -1);
            m_HintPanelYBinding = CreateBinding("HINT_PANEL_Y", -1);
            m_LastPanelTabBinding = CreateBinding("LAST_PANEL_TAB", m_Settings?.LastPanelTab ?? 0);
            m_SelectionInfoExpandedBinding = CreateBinding("SELECTION_INFO_EXPANDED", true);
            m_SliderExpandedBinding = CreateBinding("SLIDER_EXPANDED", true);
            m_WholeCityExpandedBinding = CreateBinding("WHOLE_CITY_EXPANDED", true);
            m_SelectPathsBinding = CreateBinding("SELECT_PATHS", true);
            m_ShowInvisibleBinding = CreateBinding("SHOW_INVISIBLE", false);
            m_SelectRoadsBinding = CreateBinding("SELECT_ROADS", true);
            m_SelectRailsBinding = CreateBinding("SELECT_RAILS", true);
            m_SelectWaterBinding = CreateBinding("SELECT_WATER", true);
            m_OpenAllPathsBinding = CreateBinding("OPEN_ALL_PATHS", false);
            m_BicycleTuningEnabledBinding = CreateBinding("BICYCLE_TUNING_ENABLED", m_Settings?.EnableBicycleSpeedTuning ?? false);
            m_BicycleSpeedPercentBinding = CreateBinding("BICYCLE_SPEED_PERCENT", m_Settings?.BicycleSpeedPercent ?? 100);
            m_GlobalPathPercentBinding = CreateBinding("GLOBAL_PATH_PERCENT", m_Settings?.GlobalPathSpeedPercent ?? 100);
            m_GlobalPathBusyBinding = CreateBinding("GLOBAL_PATH_BUSY", false);
            m_GlobalPathProcessedBinding = CreateBinding("GLOBAL_PATH_PROCESSED", 0);
            m_GlobalPathTotalBinding = CreateBinding("GLOBAL_PATH_TOTAL", 0);

            // These triggers are called from React.
            CreateTrigger<float>("APPLY_SPEED", HandleApplySpeed);
            CreateTrigger<float>("APPLY_SELECTION_MULTIPLIER", HandleApplySelectionMultiplier);
            CreateTrigger<int, float>("APPLY_CITY_ROAD_GROUP_SPEED", HandleApplyCityRoadGroupSpeed);
            CreateTrigger<float>("APPLY_CITY_TRAIN_SPEED", HandleApplyCityTrainSpeed);
            CreateTrigger<float>("APPLY_CITY_SUBWAY_SPEED", HandleApplyCitySubwaySpeed);
            CreateTrigger("RESET_SPEED", HandleResetSpeed);
            CreateTrigger("TOGGLE_UNIT", HandleToggleUnit);
            CreateTrigger<bool>("SET_PANEL_SPEED_UNIT", HandleSetPanelSpeedUnit);
            CreateTrigger<bool>("ACTIVATE_TOOL", HandleActivateTool);
            CreateTrigger<bool>("SET_HIDE_SPEED_PAINT", HandleSetHideSpeedPaint);
            CreateTrigger<bool>("SET_HIDE_STREET_NAME_SIGNS", HandleSetHideStreetNameSigns);
            CreateTrigger<bool>("SET_HIDE_ROADSIDE_SPEED_SIGNS", HandleSetHideRoadsideSpeedSigns);
            CreateTrigger<bool>("SET_HIDE_LANE_ARROWS", HandleSetHideLaneArrows);
            CreateTrigger<bool>("SET_HIDE_ROAD_HYDRANTS", HandleSetHideRoadHydrants);
            CreateTrigger<bool>("SET_HIDE_ROAD_ELECTRICAL_BOXES", HandleSetHideRoadElectricalBoxes);
            CreateTrigger<bool>("SET_HIDE_STREET_LAMPS", HandleSetHideStreetLamps);
            CreateTrigger<bool>("SET_HIDE_LAMPS_ALL_STREETS", HandleSetHideLampsAllStreets);
            CreateTrigger<bool>("SET_HIDE_LAMPS_ALLEYS", HandleSetHideLampsAlleys);
            CreateTrigger<bool>("SET_HIDE_LAMPS_SMALL_ROADS", HandleSetHideLampsSmallRoads);
            CreateTrigger<bool>("SET_HIDE_SPEED_MARKERS", HandleSetHideSpeedMarkers);
            CreateTrigger<int>("SET_LAST_PANEL_TAB", HandleSetLastPanelTab);
            CreateTrigger<bool>("SET_SELECTION_INFO_EXPANDED", HandleSetSelectionInfoExpanded);
            CreateTrigger<bool>("SET_SLIDER_EXPANDED", HandleSetSliderExpanded);
            CreateTrigger<bool>("SET_WHOLE_CITY_EXPANDED", HandleSetWholeCityExpanded);
            CreateTrigger<bool>("SET_STATS_EXPANDED", HandleSetStatsExpanded);
            CreateTrigger("RESET_CITY_ROADS", HandleResetCityRoads);
            CreateTrigger("RESET_CITY_RAILS", HandleResetCityRails);
            CreateTrigger("RESET_CITY_WATERWAYS", HandleResetCityWaterways);
            CreateTrigger("RESET_CITY_ALL", HandleResetCityAll);
            CreateTrigger<bool>("SET_SELECT_PATHS", HandleSetSelectPaths);
            CreateTrigger<bool>("SET_SHOW_INVISIBLE", HandleSetShowInvisible);
            CreateTrigger("RESET_CITY_PATHS", HandleResetCityPaths);
            CreateTrigger<bool>("SET_SELECT_ROADS", HandleSetSelectRoads);
            CreateTrigger<bool>("SET_SELECT_RAILS", HandleSetSelectRails);
            CreateTrigger<bool>("SET_SELECT_WATER", HandleSetSelectWater);
            CreateTrigger<int, int>("SET_TOOL_PANEL_POSITION", HandleSetToolPanelPosition);
            CreateTrigger<int, int>("SET_HINT_PANEL_POSITION", HandleSetHintPanelPosition);
            CreateTrigger<int>("APPLY_GLOBAL_PATH_PERCENT", HandleApplyGlobalPathPercent);
            CreateTrigger<bool>("SET_BICYCLE_TUNING_ENABLED", HandleSetBicycleTuningEnabled);
            CreateTrigger<int>("APPLY_BICYCLE_SPEED", HandleApplyBicycleSpeed);
            CreateTrigger("RESET_BICYCLE_SPEED", HandleResetBicycleSpeed);
            CreateTrigger("OPEN_ALL_PATHS", HandleOpenAllPaths);
            CreateTrigger("CLOSE_ALL_PATHS", HandleCloseAllPaths);

            m_InitialSpeedBinding.Value = 50f;
            m_ToolActiveBinding.Value = false;
            m_SelectionCounterBinding.Value = 0;
            m_ShowMetricBinding.Value = ShouldShowMetric();
            m_IsTrackTypeBinding.Value = false;
            m_IsWaterwayTypeBinding.Value = false;
            m_UnitModeBinding.Value = (int)(m_Settings?.SpeedUnitPreference ?? SpeedLimitsSetting.SpeedUnit.Auto);
            m_DoubleSpeedDisplayBinding.Value = m_Settings?.DoubleSpeedDisplay ?? false;
            m_CurrentSpeedMixedBinding.Value = false;
            m_VanillaSpeedBinding.Value = -1f;
            m_VanillaSpeedMixedBinding.Value = false;
            m_SyncSliderWithSelectionBinding.Value = m_Settings?.SyncSliderWithSelection ?? true;
            m_PanelSliderIncrementBinding.Value = GetPanelSliderIncrement();
            m_TooltipFontScaleBinding.Value = GetTooltipFontScale();
            m_HideSpeedPaintBinding.Value = m_Settings?.HideSpeedPaint ?? false;
            m_HideStreetNameSignsBinding.Value = m_Settings?.HideStreetNameSigns ?? false;
            m_HideRoadsideSpeedSignsBinding.Value = m_Settings?.HideRoadsideSpeedSigns ?? false;
            m_HideLaneArrowsBinding.Value = m_Settings?.HideLaneArrows ?? false;
            m_HideRoadHydrantsBinding.Value = m_Settings?.HideRoadHydrants ?? false;
            m_HideRoadElectricalBoxesBinding.Value = m_Settings?.HideRoadElectricalBoxes ?? false;
            m_HideStreetLampsBinding.Value = m_Settings?.HideStreetLamps ?? false;
            m_HideLampsAllStreetsBinding.Value = m_Settings?.HideLampsAllStreets ?? true;
            m_HideLampsAlleysBinding.Value = m_Settings?.HideLampsAlleys ?? false;
            m_HideLampsSmallRoadsBinding.Value = m_Settings?.HideLampsSmallRoads ?? false;
            m_HideSpeedMarkersBinding.Value = m_Settings?.HideSpeedMarkers ?? false;
            m_CityCarTotalBinding.Value = 0;
            m_CityCarActiveBinding.Value = 0;
            m_CityCarParkedBinding.Value = 0;
            m_CityBikeTotalBinding.Value = 0;
            m_CityBikeActiveBinding.Value = 0;
            m_CityBikeParkedBinding.Value = 0;
            m_CityIndustryTotalBinding.Value = 0;
            m_CityIndustryActiveBinding.Value = 0;
            m_CityIndustryParkedBinding.Value = 0;
            m_StatsExpandedBinding.Value = true;
            m_CityResetInProgressBinding.Value = false;
            m_CityResetClearedBinding.Value = 0;
            m_CityResetTotalBinding.Value = 0;
            m_CityApplyInProgressBinding.Value = false;
            m_CityApplyAppliedBinding.Value = 0;
            m_CityApplyTotalBinding.Value = 0;
            m_MarkerTooltipTextBinding.Value = string.Empty;
            m_MarkerTooltipXBinding.Value = 0f;
            m_MarkerTooltipYBinding.Value = 0f;
            m_SelectionClickXBinding.Value = 0f;
            m_SelectionClickYBinding.Value = 0f;
            m_ToolPanelXBinding.Value = m_Settings?.ToolPanelPositionX ?? -1;
            m_HintPanelXBinding.Value = m_Settings?.HintPanelPositionX ?? -1;
            m_ToolPanelYBinding.Value = m_Settings?.ToolPanelPositionY ?? -1;
            m_HintPanelYBinding.Value = m_Settings?.HintPanelPositionY ?? -1;
            m_LastPanelTabBinding.Value = m_Settings?.LastPanelTab ?? 0;
            m_SelectionInfoExpandedBinding.Value = m_Settings?.SelectionInfoExpanded ?? true;
            m_SliderExpandedBinding.Value = m_Settings?.SliderExpanded ?? true;
            m_WholeCityExpandedBinding.Value = m_Settings?.WholeCityExpanded ?? true;
            m_StatsExpandedBinding.Value = m_Settings?.StatsExpanded ?? true;
            m_OpenAllPathsBinding.Value = false;
            SyncBicycleSpeedBindings();
            m_GlobalPathPercentBinding.Value = m_Settings?.GlobalPathSpeedPercent ?? 100;
            m_GlobalPathBusyBinding.Value = m_GlobalPathSpeedSystem.IsApplying;
            m_GlobalPathProcessedBinding.Value = m_GlobalPathSpeedSystem.ProcessedEdges;
            m_GlobalPathTotalBinding.Value = m_GlobalPathSpeedSystem.TotalEdges;

            // Send the starting values now so the panel does not briefly show empty or stale data.
            RequestUpdate();
        }

        protected override void Reset()
        {
            m_SelectedEntity = Entity.Null;
            m_LastCheckedEntity = Entity.Null;
            m_SelectedEdges.Clear();
            m_MainPanelOpenBinding.Value = false;
            m_OpenAllPathsBinding.Value = false;

            m_InitialSpeedBinding.Value = 50f;
            m_ToolActiveBinding.Value = false;
            m_SelectionCounterBinding.Value = 0;
            m_CurrentSpeedMixedBinding.Value = false;
            m_VanillaSpeedBinding.Value = -1f;
            m_VanillaSpeedMixedBinding.Value = false;
            m_IsTrackTypeBinding.Value = false;
            m_IsWaterwayTypeBinding.Value = false;
            m_HideSpeedPaintBinding.Value = m_Settings?.HideSpeedPaint ?? false;
            m_HideStreetNameSignsBinding.Value = m_Settings?.HideStreetNameSigns ?? false;
            m_HideRoadsideSpeedSignsBinding.Value = m_Settings?.HideRoadsideSpeedSigns ?? false;
            m_HideLaneArrowsBinding.Value = m_Settings?.HideLaneArrows ?? false;
            m_HideRoadHydrantsBinding.Value = m_Settings?.HideRoadHydrants ?? false;
            m_HideRoadElectricalBoxesBinding.Value = m_Settings?.HideRoadElectricalBoxes ?? false;
            m_HideStreetLampsBinding.Value = m_Settings?.HideStreetLamps ?? false;
            m_HideLampsAllStreetsBinding.Value = m_Settings?.HideLampsAllStreets ?? true;
            m_HideLampsAlleysBinding.Value = m_Settings?.HideLampsAlleys ?? false;
            m_HideLampsSmallRoadsBinding.Value = m_Settings?.HideLampsSmallRoads ?? false;
            m_HideSpeedMarkersBinding.Value = m_Settings?.HideSpeedMarkers ?? false;
            m_LastPanelTabBinding.Value = m_Settings?.LastPanelTab ?? 0;
            m_SelectionInfoExpandedBinding.Value = m_Settings?.SelectionInfoExpanded ?? true;
            m_SliderExpandedBinding.Value = m_Settings?.SliderExpanded ?? true;
            m_WholeCityExpandedBinding.Value = m_Settings?.WholeCityExpanded ?? true;
            m_StatsExpandedBinding.Value = m_Settings?.StatsExpanded ?? true;
            ClearCityVehicleStatsBindings();
            ClearCityResetBindings();
            ClearCityApplyBindings();
            ClearMarkerTooltipBindings();
            ClearSelectionClickBindings();
            m_LastVehicleStatsRefreshTime = -1f;

            visible = false;
        }

        public void OnSegmentsSelectedByTool(Entity aggregate, IReadOnlyList<Entity> edges)
        {
            // aggregate is kept for future street-wide behavior; the current UI uses selected edges.
            _ = aggregate;

            m_SelectedEdges.Clear();
            m_SelectedEdges.AddRange(edges);

            if (edges.Count == 0)
            {
                m_SelectedEntity = Entity.Null;
                m_InitialSpeedBinding.Value = -1f;
                m_SelectionCounterBinding.Value = 0;
                m_IsTrackTypeBinding.Value = false;
                m_IsWaterwayTypeBinding.Value = false;
                m_CurrentSpeedMixedBinding.Value = false;
                m_VanillaSpeedBinding.Value = -1f;
                m_VanillaSpeedMixedBinding.Value = false;
                // Once opened, keep the controls available until the tool closes.
                visible = m_MainPanelOpenBinding.Value;
                RequestUpdate();
                return;
            }

#if DEBUG
            m_DebugLastSelectedEdges.Clear();
            m_DebugLastSelectedEdges.AddRange(edges);
#endif

            m_SelectedEntity = edges[0];

            SelectionSpeedInfo selectionSpeed = GetSelectionSpeedInfo(edges);
            if (!selectionSpeed.HasCurrentSpeed)
            {
                // No editable speed: do not leave the previous selection's values actionable.
                m_SegmentSpeedTool.ClearSelection();
                OnSegmentsSelectedByTool(Entity.Null, System.Array.Empty<Entity>());
                return;
            }

            // Record where to pop the panel up only when this click starts a brand-new selection
            // (counter is still 0, i.e. nothing was selected a moment ago). Extending or replacing
            // an existing selection must not move the panel out from under the player mid-edit.
            if (m_SelectionCounterBinding.Value == 0)
            {
                Vector3 mousePosition = InputManager.instance.mousePosition;
                m_SelectionClickXBinding.Value = mousePosition.x;
                m_SelectionClickYBinding.Value = Screen.height - mousePosition.y;
            }

            m_InitialSpeedBinding.Value = selectionSpeed.CurrentSpeed;
            m_CurrentSpeedMixedBinding.Value = selectionSpeed.CurrentSpeedMixed;
            m_VanillaSpeedBinding.Value = selectionSpeed.HasVanillaSpeed ? selectionSpeed.VanillaSpeed : -1f;
            m_VanillaSpeedMixedBinding.Value = selectionSpeed.VanillaSpeedMixed;
            m_IsTrackTypeBinding.Value = selectionSpeed.ContainsTrackType;
            m_IsWaterwayTypeBinding.Value = selectionSpeed.ContainsWaterwayType;
            visible = true;
            m_MainPanelOpenBinding.Value = true;

            // Force React to treat this as a new selection, even if the speed value did not change.
            m_SelectionCounterBinding.Value++;

            RequestUpdate();
        }

        protected override void OnProcess()
        {
            // This info-section system updates through OnUpdate and explicit RequestUpdate calls.
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();

            m_Settings ??= Mod.Settings;

            int buttonLocation = m_Settings?.PanelButtonLocation ?? (int)SpeedLimitsSetting.ButtonLocation.TopRight;
            if (m_PanelButtonLocationBinding.Value != buttonLocation)
            {
                m_PanelButtonLocationBinding.Value = buttonLocation;
            }

            SyncBicycleSpeedBindings();

            // Sync global pathway work progress only while the batch is active.
            bool pathBusy = m_GlobalPathSpeedSystem.IsApplying;
            if (m_GlobalPathBusyBinding.Value != pathBusy)
            {
                m_GlobalPathBusyBinding.Value = pathBusy;
            }

            if (pathBusy)
            {
                int pathProcessed = m_GlobalPathSpeedSystem.ProcessedEdges;
                int pathTotal = m_GlobalPathSpeedSystem.TotalEdges;
                if (m_GlobalPathProcessedBinding.Value != pathProcessed)
                {
                    m_GlobalPathProcessedBinding.Value = pathProcessed;
                }

                if (m_GlobalPathTotalBinding.Value != pathTotal)
                {
                    m_GlobalPathTotalBinding.Value = pathTotal;
                }
            }

            bool toolActive = m_SegmentSpeedTool.IsActive;
            // Read the cached one-shot total only while the tool is open. No entity scan.
            int roadsideInitial = m_RoadMarkingVisibilitySystem.InitialAffectedCount +
                m_RoadPropVisibilitySystem.InitialAffectedCount;
            if (toolActive && m_RoadsideInitialAffectedBinding.Value != roadsideInitial)
            {
                m_RoadsideInitialAffectedBinding.Value = roadsideInitial;
            }
            bool toolStateChanged = m_ToolActiveBinding.Value != toolActive;
            if (!toolActive)
            {
                if (m_OpenAllPathsBinding.Value)
                {
                    m_OpenAllPathsBinding.Value = false;
                }

                if (m_MainPanelOpenBinding.Value)
                {
                    m_MainPanelOpenBinding.Value = false;
                }
            }

            // Optional hotkey toggles the native marker flag, even when ASL is closed.
            // Default binding is empty, so it does not occupy any existing shortcut.
            m_ToggleInvisibleAction ??= m_Settings?.GetAction(Mod.kToggleInvisibleActionName);
            if (m_ToggleInvisibleAction != null)
            {
                if (!m_ToggleInvisibleAction.shouldBeEnabled)
                {
                    m_ToggleInvisibleAction.shouldBeEnabled = true;
                }

                if (m_ToggleInvisibleAction.WasReleasedThisFrame())
                {
                    HandleSetShowInvisible(!m_SegmentSpeedTool.ShowInvisible);
                }
            }

            // Synchronize the eye when another mod changes the shared vanilla flag.
            // This is just a boolean comparison per UI update; no network scan.
            bool actualMarkersVisible = m_SegmentSpeedTool.ShowInvisible;
            if (m_ShowInvisibleBinding.Value != actualMarkersVisible)
            {
                m_ShowInvisibleBinding.Value = actualMarkersVisible;
                if (toolActive)
                {
                    m_SegmentSpeedTool.RefreshSelectionFilters();
                }
            }

            m_ToolActiveBinding.Value = toolActive;

            bool showMetric = ShouldShowMetric();
            if (m_ShowMetricBinding.Value != showMetric)
            {
                m_ShowMetricBinding.Value = showMetric;
            }

            bool doubleSpeedDisplay = m_Settings?.DoubleSpeedDisplay ?? false;
            if (m_DoubleSpeedDisplayBinding.Value != doubleSpeedDisplay)
            {
                m_DoubleSpeedDisplayBinding.Value = doubleSpeedDisplay;
            }

            bool syncSliderWithSelection = m_Settings?.SyncSliderWithSelection ?? true;
            if (m_SyncSliderWithSelectionBinding.Value != syncSliderWithSelection)
            {
                m_SyncSliderWithSelectionBinding.Value = syncSliderWithSelection;
            }

            int panelSliderIncrement = GetPanelSliderIncrement();
            if (m_PanelSliderIncrementBinding.Value != panelSliderIncrement)
            {
                m_PanelSliderIncrementBinding.Value = panelSliderIncrement;
            }

            int tooltipFontScale = GetTooltipFontScale();
            if (m_TooltipFontScaleBinding.Value != tooltipFontScale)
            {
                m_TooltipFontScaleBinding.Value = tooltipFontScale;
            }

            bool hideSpeedMarkers = m_Settings?.HideSpeedMarkers ?? false;
            if (m_HideSpeedMarkersBinding.Value != hideSpeedMarkers)
            {
                m_HideSpeedMarkersBinding.Value = hideSpeedMarkers;
            }

            int toolPanelX = m_Settings?.ToolPanelPositionX ?? -1;
            if (m_ToolPanelXBinding.Value != toolPanelX)
            {
                m_ToolPanelXBinding.Value = toolPanelX;
            }

            int toolPanelY = m_Settings?.ToolPanelPositionY ?? -1;
            if (m_ToolPanelYBinding.Value != toolPanelY)
            {
                m_ToolPanelYBinding.Value = toolPanelY;
            }

            int hintPanelX = m_Settings?.HintPanelPositionX ?? -1;
            if (m_HintPanelXBinding.Value != hintPanelX)
            {
                m_HintPanelXBinding.Value = hintPanelX;
            }

            int hintPanelY = m_Settings?.HintPanelPositionY ?? -1;
            if (m_HintPanelYBinding.Value != hintPanelY)
            {
                m_HintPanelYBinding.Value = hintPanelY;
            }

            int lastPanelTab = m_Settings?.LastPanelTab ?? 0;
            if (m_LastPanelTabBinding.Value != lastPanelTab)
            {
                m_LastPanelTabBinding.Value = lastPanelTab;
            }

            bool selectionInfoExpanded = m_Settings?.SelectionInfoExpanded ?? true;
            if (m_SelectionInfoExpandedBinding.Value != selectionInfoExpanded)
            {
                m_SelectionInfoExpandedBinding.Value = selectionInfoExpanded;
            }

            bool sliderExpanded = m_Settings?.SliderExpanded ?? true;
            if (m_SliderExpandedBinding.Value != sliderExpanded)
            {
                m_SliderExpandedBinding.Value = sliderExpanded;
            }

            bool wholeCityExpanded = m_Settings?.WholeCityExpanded ?? true;
            if (m_WholeCityExpandedBinding.Value != wholeCityExpanded)
            {
                m_WholeCityExpandedBinding.Value = wholeCityExpanded;
            }

            bool statsExpanded = m_Settings?.StatsExpanded ?? true;
            if (m_StatsExpandedBinding.Value != statsExpanded)
            {
                m_StatsExpandedBinding.Value = statsExpanded;
            }

            UpdateCityResetBindings();
            UpdateCityApplyBindings();
            UpdateMarkerTooltipBindings(toolActive);

            if (!toolActive && toolStateChanged)
            {
                // Tool was closed, so clear the visible panel state.
                m_InitialSpeedBinding.Value = 50f;
                m_SelectionCounterBinding.Value = 0;
                m_CurrentSpeedMixedBinding.Value = false;
                m_VanillaSpeedBinding.Value = -1f;
                m_VanillaSpeedMixedBinding.Value = false;
                m_IsTrackTypeBinding.Value = false;
                m_IsWaterwayTypeBinding.Value = false;
                ClearCityVehicleStatsBindings();
                ClearCityApplyBindings();
                ClearMarkerTooltipBindings();
                ClearSelectionClickBindings();
                m_LastVehicleStatsRefreshTime = -1f;
                visible = false;
                m_SelectedEdges.Clear();
                m_SelectedEntity = Entity.Null;
                m_LastCheckedEntity = Entity.Null;

                RequestUpdate();
                return;
            }

            if (toolActive && toolStateChanged)
            {
                // The toolbar already clears the old selection immediately. Keep this backup for
                // any other activation route so a previous segment never reappears unexpectedly.
                m_SelectPathsBinding.Value = true;
                m_ShowInvisibleBinding.Value = m_SegmentSpeedTool.ShowInvisible;
                m_SelectRoadsBinding.Value = true;
                m_SelectRailsBinding.Value = true;
                m_SelectWaterBinding.Value = true;
            }

            if (toolActive && visible && m_StatsExpandedBinding.Value)
            {
                RefreshVehicleStatsIfNeeded(toolStateChanged);
            }

            if (toolStateChanged)
            {
                RequestUpdate();
            }
        }

        public override void OnWriteProperties(IJsonWriter writer)
        {
        }
    }
}
