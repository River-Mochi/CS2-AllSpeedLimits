// <copyright file="bindings.ts" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/shared/bindings.ts
// Purpose: React value bindings and triggers for the in-game speed panel.

import { bindValue, trigger } from "cs2/api";
import mod from "mod.json";

export const MOD_ID = mod.id;
export const PANEL_BUTTON_LOCATION = bindValue<number>(MOD_ID, "BINDING:PANEL_BUTTON_LOCATION", 1);

// Global pathway speed setting, independent from individual selected edge speeds.
export const MAIN_PANEL_OPEN = bindValue<boolean>(MOD_ID, "BINDING:MAIN_PANEL_OPEN");
export const OPEN_ALL_PATHS = bindValue<boolean>(MOD_ID, "BINDING:OPEN_ALL_PATHS");
export function OpenAllPaths() {
  trigger(MOD_ID, "TRIGGER:OPEN_ALL_PATHS");
}
export function CloseAllPaths() {
  trigger(MOD_ID, "TRIGGER:CLOSE_ALL_PATHS");
}
export const BICYCLE_TUNING_ENABLED = bindValue<boolean>(MOD_ID, "BINDING:BICYCLE_TUNING_ENABLED");
export const BICYCLE_SPEED_PERCENT = bindValue<number>(MOD_ID, "BINDING:BICYCLE_SPEED_PERCENT");

export function SetBicycleTuningEnabled(enabled: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_BICYCLE_TUNING_ENABLED", enabled);
}

export function ApplyBicycleSpeed(percent: number) {
  trigger(MOD_ID, "TRIGGER:APPLY_BICYCLE_SPEED", Math.round(percent));
}

export function ResetBicycleSpeed() {
  trigger(MOD_ID, "TRIGGER:RESET_BICYCLE_SPEED");
}

export const GLOBAL_PATH_PERCENT = bindValue<number>(MOD_ID, "BINDING:GLOBAL_PATH_PERCENT");
export const GLOBAL_PATH_BUSY = bindValue<boolean>(MOD_ID, "BINDING:GLOBAL_PATH_BUSY");
export const GLOBAL_PATH_PROCESSED = bindValue<number>(MOD_ID, "BINDING:GLOBAL_PATH_PROCESSED");
export const GLOBAL_PATH_TOTAL = bindValue<number>(MOD_ID, "BINDING:GLOBAL_PATH_TOTAL");

export function ApplyGlobalPathPercent(percent: number) {
  trigger(MOD_ID, "TRIGGER:APPLY_GLOBAL_PATH_PERCENT", Math.round(percent));
}

export const INITIAL_SPEED = bindValue<number>(
  MOD_ID,
  "BINDING:INFOPANEL_ROAD_SPEED"
);
export const CURRENT_SPEED_MIXED = bindValue<boolean>(
  MOD_ID,
  "BINDING:CURRENT_SPEED_MIXED"
);
export const VANILLA_SPEED = bindValue<number>(
  MOD_ID,
  "BINDING:VANILLA_SPEED"
);
export const VANILLA_SPEED_MIXED = bindValue<boolean>(
  MOD_ID,
  "BINDING:VANILLA_SPEED_MIXED"
);
export const TOOL_ACTIVE = bindValue<boolean>(
  MOD_ID,
  "BINDING:TOOL_ACTIVE"
);
export const SELECTION_COUNTER = bindValue<number>(
  MOD_ID,
  "BINDING:SELECTION_COUNTER"
);
export const SHOW_METRIC = bindValue<boolean>(
  MOD_ID,
  "BINDING:SHOW_METRIC"
);
export const IS_TRACK_TYPE = bindValue<boolean>(
  MOD_ID,
  "BINDING:IS_TRACK_TYPE"
);
export const IS_WATERWAY_TYPE = bindValue<boolean>(
  MOD_ID,
  "BINDING:IS_WATERWAY_TYPE"
);
export const UNIT_MODE = bindValue<number>(
  MOD_ID,
  "BINDING:UNIT_MODE"
);
export const DOUBLE_SPEED_DISPLAY = bindValue<boolean>(
  MOD_ID,
  "BINDING:DOUBLE_SPEED_DISPLAY"
);
export const SYNC_SLIDER_WITH_SELECTION = bindValue<boolean>(
  MOD_ID,
  "BINDING:SYNC_SLIDER_WITH_SELECTION"
);
export const PANEL_SLIDER_INCREMENT = bindValue<number>(
  MOD_ID,
  "BINDING:PANEL_SLIDER_INCREMENT"
);
export const TOOLTIP_FONT_SCALE = bindValue<number>(
  MOD_ID,
  "BINDING:TOOLTIP_FONT_SCALE"
);
export const HIDE_SPEED_MARKERS = bindValue<boolean>(
  MOD_ID,
  "BINDING:HIDE_SPEED_MARKERS"
);
export const CITY_CAR_TOTAL = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_CAR_TOTAL"
);
export const CITY_CAR_ACTIVE = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_CAR_ACTIVE"
);
export const CITY_CAR_PARKED = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_CAR_PARKED"
);
export const CITY_BIKE_TOTAL = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_BIKE_TOTAL"
);
export const CITY_BIKE_ACTIVE = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_BIKE_ACTIVE"
);
export const CITY_BIKE_PARKED = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_BIKE_PARKED"
);
export const CITY_INDUSTRY_TOTAL = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_INDUSTRY_TOTAL"
);
export const CITY_INDUSTRY_ACTIVE = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_INDUSTRY_ACTIVE"
);
export const CITY_INDUSTRY_PARKED = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_INDUSTRY_PARKED"
);
export const CITY_BUS_TOTAL = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_BUS_TOTAL"
);
export const CITY_BUS_ACTIVE = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_BUS_ACTIVE"
);
export const CITY_BUS_PARKED = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_BUS_PARKED"
);
export const CITY_TAXI_TOTAL = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_TAXI_TOTAL"
);
export const CITY_TAXI_ACTIVE = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_TAXI_ACTIVE"
);
export const CITY_TAXI_PARKED = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_TAXI_PARKED"
);
export const CITY_RESET_IN_PROGRESS = bindValue<boolean>(
  MOD_ID,
  "BINDING:CITY_RESET_IN_PROGRESS"
);
export const CITY_RESET_CLEARED = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_RESET_CLEARED"
);
export const CITY_RESET_TOTAL = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_RESET_TOTAL"
);
export const CITY_APPLY_IN_PROGRESS = bindValue<boolean>(
  MOD_ID,
  "BINDING:CITY_APPLY_IN_PROGRESS"
);
export const CITY_APPLY_APPLIED = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_APPLY_APPLIED"
);
export const CITY_APPLY_TOTAL = bindValue<number>(
  MOD_ID,
  "BINDING:CITY_APPLY_TOTAL"
);
export const MARKER_TOOLTIP_TEXT = bindValue<string>(
  MOD_ID,
  "BINDING:MARKER_TOOLTIP_TEXT"
);
export const MARKER_TOOLTIP_X = bindValue<number>(
  MOD_ID,
  "BINDING:MARKER_TOOLTIP_X"
);
export const MARKER_TOOLTIP_Y = bindValue<number>(
  MOD_ID,
  "BINDING:MARKER_TOOLTIP_Y"
);
export const TOOL_PANEL_X = bindValue<number>(
  MOD_ID,
  "BINDING:TOOL_PANEL_X"
);
export const TOOL_PANEL_Y = bindValue<number>(
  MOD_ID,
  "BINDING:TOOL_PANEL_Y"
);
export const LAST_PANEL_TAB = bindValue<number>(MOD_ID, "BINDING:LAST_PANEL_TAB");
export const SELECTION_INFO_EXPANDED = bindValue<boolean>(
  MOD_ID,
  "BINDING:SELECTION_INFO_EXPANDED"
);
export const SLIDER_EXPANDED = bindValue<boolean>(
  MOD_ID,
  "BINDING:SLIDER_EXPANDED"
);
export const WHOLE_CITY_EXPANDED = bindValue<boolean>(
  MOD_ID,
  "BINDING:WHOLE_CITY_EXPANDED"
);
export const STATS_EXPANDED = bindValue<boolean>(
  MOD_ID,
  "BINDING:STATS_EXPANDED"
);

export function ApplySpeed(speed: number) {
  trigger(MOD_ID, "TRIGGER:APPLY_SPEED", speed);
}

export function ApplySelectionMultiplier(multiplier: number) {
  trigger(MOD_ID, "TRIGGER:APPLY_SELECTION_MULTIPLIER", multiplier);
}

export function ApplyCityRoadGroupSpeed(group: number, speed: number) {
  trigger(MOD_ID, "TRIGGER:APPLY_CITY_ROAD_GROUP_SPEED", group, speed);
}

export function ApplyCityTrainSpeed(speed: number) {
  trigger(MOD_ID, "TRIGGER:APPLY_CITY_TRAIN_SPEED", speed);
}

export function ApplyCitySubwaySpeed(speed: number) {
  trigger(MOD_ID, "TRIGGER:APPLY_CITY_SUBWAY_SPEED", speed);
}

export function ResetSpeed() {
  trigger(MOD_ID, "TRIGGER:RESET_SPEED");
}

export function ResetCityRoadDefaults() {
  trigger(MOD_ID, "TRIGGER:RESET_CITY_ROADS");
}

export function ResetCityRailDefaults() {
  trigger(MOD_ID, "TRIGGER:RESET_CITY_RAILS");
}

export function ResetCityWaterwayDefaults() {
  trigger(MOD_ID, "TRIGGER:RESET_CITY_WATERWAYS");
}

export function ResetCityAllDefaults() {
  trigger(MOD_ID, "TRIGGER:RESET_CITY_ALL");
}

export function ToggleUnit() {
  trigger(MOD_ID, "TRIGGER:TOGGLE_UNIT");
}

export function SetPanelSpeedUnit(showMetric: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_PANEL_SPEED_UNIT", showMetric);
}

export const ROADSIDE_INITIAL_AFFECTED = bindValue<number>(MOD_ID, "BINDING:ROADSIDE_INITIAL_AFFECTED", 0);
export const HIDE_SPEED_PAINT = bindValue<boolean>(MOD_ID, "BINDING:HIDE_SPEED_PAINT");
export function SetHideSpeedPaint(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_SPEED_PAINT", hidden);
}

export const HIDE_STREET_NAME_SIGNS = bindValue<boolean>(MOD_ID, "BINDING:HIDE_STREET_NAME_SIGNS");
export function SetHideStreetNameSigns(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_STREET_NAME_SIGNS", hidden);
}

export const HIDE_ROADSIDE_SPEED_SIGNS = bindValue<boolean>(MOD_ID, "BINDING:HIDE_ROADSIDE_SPEED_SIGNS");
export function SetHideRoadsideSpeedSigns(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_ROADSIDE_SPEED_SIGNS", hidden);
}

export const HIDE_ROAD_HYDRANTS = bindValue<boolean>(MOD_ID, "BINDING:HIDE_ROAD_HYDRANTS", false);
export function SetHideRoadHydrants(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_ROAD_HYDRANTS", hidden);
}

export const HIDE_ROAD_ELECTRICAL_BOXES = bindValue<boolean>(MOD_ID, "BINDING:HIDE_ROAD_ELECTRICAL_BOXES", false);
export function SetHideRoadElectricalBoxes(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_ROAD_ELECTRICAL_BOXES", hidden);
}

export const HIDE_STREET_LAMPS = bindValue<boolean>(MOD_ID, "BINDING:HIDE_STREET_LAMPS", false);
export function SetHideStreetLamps(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_STREET_LAMPS", hidden);
}

export const HIDE_LAMPS_ALL_STREETS = bindValue<boolean>(MOD_ID, "BINDING:HIDE_LAMPS_ALL_STREETS", true);
export function SetHideLampsAllStreets(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_LAMPS_ALL_STREETS", hidden);
}

export const HIDE_LAMPS_ALLEYS = bindValue<boolean>(MOD_ID, "BINDING:HIDE_LAMPS_ALLEYS", false);
export function SetHideLampsAlleys(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_LAMPS_ALLEYS", hidden);
}

export const HIDE_LAMPS_SMALL_ROADS = bindValue<boolean>(MOD_ID, "BINDING:HIDE_LAMPS_SMALL_ROADS", false);
export function SetHideLampsSmallRoads(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_LAMPS_SMALL_ROADS", hidden);
}

export const HIDE_LANE_ARROWS = bindValue<boolean>(MOD_ID, "BINDING:HIDE_LANE_ARROWS");
export function SetHideLaneArrows(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_LANE_ARROWS", hidden);
}

export function SetHideSpeedMarkers(hidden: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_HIDE_SPEED_MARKERS", hidden);
}

export function SetStatsExpanded(expanded: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_STATS_EXPANDED", expanded);
}

export function SaveToolPanelPosition(x: number, y: number) {
  trigger(MOD_ID, "TRIGGER:SET_TOOL_PANEL_POSITION", Math.round(x), Math.round(y));
}

export function SetPanelOpen(open: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_PANEL_OPEN", open);
}

export const ROADSIDE_COLLAPSED = bindValue<number>(MOD_ID, "BINDING:ROADSIDE_COLLAPSED", 0);

export function SetRoadsideCollapsed(collapsed: number) {
  trigger(MOD_ID, "TRIGGER:SET_ROADSIDE_COLLAPSED", collapsed);
}

export function SetLastPanelTab(tab: number) {
  trigger(MOD_ID, "TRIGGER:SET_LAST_PANEL_TAB", tab);
}

export function SetSelectionInfoExpanded(expanded: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_SELECTION_INFO_EXPANDED", expanded);
}

export function SetSliderExpanded(expanded: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_SLIDER_EXPANDED", expanded);
}

export function SetWholeCityExpanded(expanded: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_WHOLE_CITY_EXPANDED", expanded);
}

export function ActivateTool() {
  SetToolActive(true);
}

export function SetToolActive(active: boolean) {
  trigger(MOD_ID, "TRIGGER:ACTIVATE_TOOL", active);
}

// Selection type filter (roads / rails / water). Default all on = current behavior.
export const SELECT_ROADS = bindValue<boolean>(MOD_ID, "BINDING:SELECT_ROADS");
export const SELECT_RAILS = bindValue<boolean>(MOD_ID, "BINDING:SELECT_RAILS");
export const SELECT_WATER = bindValue<boolean>(MOD_ID, "BINDING:SELECT_WATER");

export function SetSelectRoads(enabled: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_SELECT_ROADS", enabled);
}

export function SetSelectRails(enabled: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_SELECT_RAILS", enabled);
}

export function SetSelectWater(enabled: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_SELECT_WATER", enabled);
}

// Remember the hint and tool positions separately. Keep their top-left corner reachable immediately
// after a resolution change; the panel hook makes the final adjustment after it knows the real size.
const PANEL_LEFT_MARGIN_PX = 10;
const PANEL_TOP_MARGIN_PX = 0;
const PANEL_EDGE_MARGIN_PX = 10;

function clampToViewport(position: { x: number; y: number }) {
  const maxX = Math.max(PANEL_LEFT_MARGIN_PX, window.innerWidth - PANEL_EDGE_MARGIN_PX);
  const maxY = Math.max(PANEL_TOP_MARGIN_PX, window.innerHeight - PANEL_EDGE_MARGIN_PX);
  return {
    x: Math.min(Math.max(PANEL_LEFT_MARGIN_PX, position.x), maxX),
    y: Math.min(Math.max(PANEL_TOP_MARGIN_PX, position.y), maxY)
  };
}

function defaultPanelPosition() {
  return { x: window.innerWidth - 600, y: 100 };
}

let toolPanelPosition = clampToViewport(defaultPanelPosition());

export function getToolPanelPosition() {
  toolPanelPosition = clampToViewport(toolPanelPosition);
  return { ...toolPanelPosition };
}

export function setToolPanelPosition(position: { x: number; y: number }) {
  toolPanelPosition = clampToViewport(position);
}

export const SELECT_PATHS = bindValue<boolean>(MOD_ID, "BINDING:SELECT_PATHS");
export const SHOW_INVISIBLE = bindValue<boolean>(MOD_ID, "BINDING:SHOW_INVISIBLE");

export function SetSelectPaths(enabled: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_SELECT_PATHS", enabled);
}

export function SetShowInvisible(enabled: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_SHOW_INVISIBLE", enabled);
}

export function ResetCityPathDefaults() {
  trigger(MOD_ID, "TRIGGER:RESET_CITY_PATHS");
}


export const ROADSIDE_MANUAL = bindValue<boolean>(MOD_ID, "BINDING:ROADSIDE_MANUAL", false);
export const ROADSIDE_CATEGORY = bindValue<number>(MOD_ID, "BINDING:ROADSIDE_CATEGORY", 0);
export const ROADSIDE_ACTION = bindValue<number>(MOD_ID, "BINDING:ROADSIDE_ACTION", 1);
export const ROADSIDE_JUNCTIONS = bindValue<boolean>(MOD_ID, "BINDING:ROADSIDE_JUNCTIONS", true);
export const ROADSIDE_TOOL_ACTIVE = bindValue<boolean>(MOD_ID, "BINDING:ROADSIDE_TOOL_ACTIVE", false);

export function SetRoadsideManual(manual: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_ROADSIDE_MANUAL", manual);
}

export function SetRoadsideCategory(category: number) {
  trigger(MOD_ID, "TRIGGER:SET_ROADSIDE_CATEGORY", category);
}

export function SetRoadsideAction(action: number) {
  trigger(MOD_ID, "TRIGGER:SET_ROADSIDE_ACTION", action);
}

export function SetRoadsideJunctions(include: boolean) {
  trigger(MOD_ID, "TRIGGER:SET_ROADSIDE_JUNCTIONS", include);
}

export function ReleaseRoadsideTool() {
  trigger(MOD_ID, "TRIGGER:RELEASE_ROADSIDE_TOOL", true);
}
