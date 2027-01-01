// <copyright file="SpeedToolWindow.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/panel/SpeedToolWindow.tsx
// Purpose: In-game panel for selecting and applying road/rail/waterway speed changes.

import { useState, useEffect, useRef } from "react";
import {
    INITIAL_SPEED,
    CURRENT_SPEED_MIXED,
    VANILLA_SPEED,
    VANILLA_SPEED_MIXED,
    TOOL_ACTIVE,
    SHOW_METRIC,
    SELECTION_COUNTER,
    IS_TRACK_TYPE,
    IS_WATERWAY_TYPE,
    DOUBLE_SPEED_DISPLAY,
    SYNC_SLIDER_WITH_SELECTION,
    PANEL_SLIDER_INCREMENT,
    TOOLTIP_FONT_SCALE,
    HIDE_SPEED_PAINT,
    ROADSIDE_INITIAL_AFFECTED,
    SetHideSpeedPaint,
    HIDE_STREET_NAME_SIGNS,
    SetHideStreetNameSigns,
    HIDE_ROADSIDE_SPEED_SIGNS,
    HIDE_LANE_ARROWS,
    SetHideRoadsideSpeedSigns,
    SetHideLaneArrows,
    HIDE_SPEED_MARKERS,
    UNIT_MODE,
    CITY_CAR_TOTAL,
    CITY_CAR_ACTIVE,
    CITY_CAR_PARKED,
    CITY_BIKE_TOTAL,
    CITY_BIKE_ACTIVE,
    CITY_BIKE_PARKED,
    CITY_INDUSTRY_TOTAL,
    CITY_INDUSTRY_ACTIVE,
    CITY_INDUSTRY_PARKED,
    CITY_BUS_TOTAL,
    CITY_BUS_ACTIVE,
    CITY_BUS_PARKED,
    CITY_TAXI_TOTAL,
    CITY_TAXI_ACTIVE,
    CITY_TAXI_PARKED,
    CITY_RESET_IN_PROGRESS,
    CITY_RESET_CLEARED,
    CITY_RESET_TOTAL,
    CITY_APPLY_IN_PROGRESS,
    CITY_APPLY_APPLIED,
    CITY_APPLY_TOTAL,
    LAST_PANEL_TAB,
    SELECTION_INFO_EXPANDED,
    SLIDER_EXPANDED,
    WHOLE_CITY_EXPANDED,
    STATS_EXPANDED,
    ApplySpeed,
    ApplyCityRoadGroupSpeed,
    ApplyCityTrainSpeed,
    ApplyCitySubwaySpeed,
    ResetSpeed,
    ResetCityPathDefaults,
    ResetCityRoadDefaults,
    ResetCityRailDefaults,
    ResetCityWaterwayDefaults,
    ResetCityAllDefaults,
    ToggleUnit,
    SetPanelSpeedUnit,
    SetHideSpeedMarkers,
    SetLastPanelTab,
    SetSelectionInfoExpanded,
    SetSliderExpanded,
    SetWholeCityExpanded,
    SetStatsExpanded,
    SetToolActive,
    SetPanelOpen,
    ROADSIDE_COLLAPSED,
    SetRoadsideCollapsed,
    ROADSIDE_MANUAL,
    ReleaseRoadsideTool,
    BICYCLE_TUNING_ENABLED,
    BICYCLE_SPEED_PERCENT,
    SetBicycleTuningEnabled,
    ApplyBicycleSpeed,
    ResetBicycleSpeed,
    GLOBAL_PATH_PERCENT,
    GLOBAL_PATH_BUSY,
    GLOBAL_PATH_PROCESSED,
    GLOBAL_PATH_TOTAL,
    ApplyGlobalPathPercent,
    OPEN_ALL_PATHS,
    HIDE_ROAD_HYDRANTS,
    SetHideRoadHydrants,
    HIDE_ROAD_ELECTRICAL_BOXES,
    SetHideRoadElectricalBoxes,
    HIDE_STREET_LAMPS,
    SetHideStreetLamps,
    HIDE_LAMPS_ALL_STREETS,
    SetHideLampsAllStreets,
    HIDE_LAMPS_ALLEYS,
    SetHideLampsAlleys,
    HIDE_LAMPS_SMALL_ROADS,
    SetHideLampsSmallRoads,
    MAIN_PANEL_OPEN,
    OpenAllPaths,
    CloseAllPaths
} from "../shared/bindings";
import { VanillaComponentResolver } from "../utils/vanilla/VanillaComponentResolver";
import { useText } from "../shared/localization";
import { Button } from "../shared/Button";
import expandCollapseAllIcon from "../images/icon-expandCollapseAll.svg";
import { DragGrip } from "../shared/DragGrip";
import markingIcon0 from "../images/marking-street-name.svg";
import markingIcon1 from "../images/marking-speed-paint.svg";
import markingIcon2 from "../images/marking-speed-sign.svg";
import arrowIcon from "../images/marking-arrow.svg";
import hydrantIcon from "../images/prop-hydrant.svg";
import electricalBoxIcon from "../images/prop-electrical-box.svg";
import streetLampIcon from "../images/prop-street-lamp.svg";
import { useSafeBinding } from "../shared/useSafeBinding";
import switchOn from "../images/asl-switch-on.svg";
import switchOff from "../images/asl-switch-off.svg";
import brassKnob from "../images/asl-brass-knob.svg";
import blueKnob from "../images/asl-blue-knob.svg";
import { brass } from "../shared/mechanicalTheme";
import { shouldIgnorePanelDragTarget, useToolPanelPosition } from "../shared/useSharedPanelPosition";
import { SaveToolPanelPosition, TOOL_PANEL_X, TOOL_PANEL_Y } from "../shared/bindings";
import { CollapsibleSectionHeader } from "./CollapsibleSectionHeader";
import { ManualRoadsidePanel, RoadsideModeSwitch } from "./components/ManualRoadsidePanel";
import { PANEL_WIDTH_REM, PRECISE_STEP_HOLD_DELAY_MS, PRECISE_STEP_REPEAT_MS, ROAD_GROUPS, METRIC_PRESET_SPEEDS, IMPERIAL_PRESET_SPEEDS, SPEED_STEPPER_WIDTH_REM } from "./constants";
import { CityActionModal } from "./components/CityActionModal";
import { PresetControls } from "./components/PresetControls";
import { MainSpeedSection } from "./components/MainSpeedSection";
import { AllPathsSection } from "./components/AllPathsSection";
import { PreciseSpeedStepper } from "./components/PreciseSpeedStepper";
import { SelectionSection } from "./components/SelectionSection";
import { SelectionFilterControls } from "./components/SelectionFilterControls";
import { SpeedToolHeader } from "./components/SpeedToolHeader";
import { TargetSpeedUnitToggleButton } from "./components/TargetSpeedUnitToggleButton";
import { SpeedToolOverlays } from "./components/SpeedToolOverlays";
import { WholeCityStatsSection } from "./components/WholeCityStatsSection";
import type { CityActionInfo, CityActionKind, PanelTooltipKind, RoadGroupKind } from "./types";

type SpeedToolView = "limits" | "paths" | "markings";

const viewFromTab = (tab: number): SpeedToolView => tab === 1 ? "markings" : tab === 2 ? "paths" : "limits";

export const SpeedToolWindow = () => {
    const TEXT = useText().inCity;
    const toolActive = useSafeBinding(TOOL_ACTIVE, false);
    const allPathsOpen = useSafeBinding(OPEN_ALL_PATHS, false);
    const mainPanelOpen = useSafeBinding(MAIN_PANEL_OPEN, false);
    const savedBicycleEnabled = useSafeBinding(BICYCLE_TUNING_ENABLED, false);
    const savedBicyclePercent = useSafeBinding(BICYCLE_SPEED_PERCENT, 100);
    const [pendingBicyclePercent, setPendingBicyclePercent] = useState(savedBicyclePercent);
    useEffect(() => {
        setPendingBicyclePercent(savedBicyclePercent);
    }, [savedBicycleEnabled, savedBicyclePercent, toolActive]);
    const savedPathPercent = useSafeBinding(GLOBAL_PATH_PERCENT, 100);
    const globalPathBusy = useSafeBinding(GLOBAL_PATH_BUSY, false);
    const globalPathProcessed = useSafeBinding(GLOBAL_PATH_PROCESSED, 0);
    const globalPathTotal = useSafeBinding(GLOBAL_PATH_TOTAL, 0);
    const savedPanelTab = useSafeBinding(LAST_PANEL_TAB, 0);
    const [activeView, setView] = useState<SpeedToolView>(() => viewFromTab(savedPanelTab));
    useEffect(() => {
        setView(viewFromTab(savedPanelTab));
    }, [savedPanelTab]);
    const setActiveView = (view: SpeedToolView): void => {
        setView(view);
        const tab = view === "markings" ? 1 : view === "paths" ? 2 : 0;
        // The C# handler saves only when the preference actually changes.
        SetLastPanelTab(tab);
    };
    const [pendingPathPercent, setPendingPathPercent] = useState(100);
    useEffect(() => {
        setPendingPathPercent(savedPathPercent);
    }, [savedPathPercent]);

    useEffect(() => {
        if (mainPanelOpen && allPathsOpen) {
            setActiveView("paths");
        }
    }, [mainPanelOpen, allPathsOpen]);
    const showMetric = useSafeBinding(SHOW_METRIC, true);
    const isTrackType = useSafeBinding(IS_TRACK_TYPE, false);
    const isWaterwayType = useSafeBinding(IS_WATERWAY_TYPE, false);
    const doubleSpeedDisplay = useSafeBinding(DOUBLE_SPEED_DISPLAY, false);
    const selectionCounter = useSafeBinding(SELECTION_COUNTER, 0);
    const hasSelection = selectionCounter > 0;
    const visible = mainPanelOpen;
    const selectedSpeedKmh = useSafeBinding(INITIAL_SPEED, 50);
    const currentSpeedMixed = useSafeBinding(CURRENT_SPEED_MIXED, false);
    const vanillaSpeedKmh = useSafeBinding(VANILLA_SPEED, -1);
    const vanillaSpeedMixed = useSafeBinding(VANILLA_SPEED_MIXED, false);
    const syncSliderWithSelection = useSafeBinding(SYNC_SLIDER_WITH_SELECTION, true);
    const panelSliderIncrement = Math.max(5, Math.min(25, useSafeBinding(PANEL_SLIDER_INCREMENT, 10)));
    const tooltipFontScale = Math.max(100, Math.min(140, useSafeBinding(TOOLTIP_FONT_SCALE, 115)));
    const hideSpeedPaint = useSafeBinding(HIDE_SPEED_PAINT, false);
    const roadsideInitialAffected = useSafeBinding<number>(ROADSIDE_INITIAL_AFFECTED, 0);
    const hideStreetNameSigns = useSafeBinding(HIDE_STREET_NAME_SIGNS, false);
    const hideRoadsideSpeedSigns = useSafeBinding(HIDE_ROADSIDE_SPEED_SIGNS, false);
    const hideLaneArrows = useSafeBinding(HIDE_LANE_ARROWS, false);
    const hideRoadHydrants = useSafeBinding(HIDE_ROAD_HYDRANTS, false);
    const hideRoadElectricalBoxes = useSafeBinding(HIDE_ROAD_ELECTRICAL_BOXES, false);
    const hideStreetLamps = useSafeBinding(HIDE_STREET_LAMPS, false);
    const hideLampsAllStreets = useSafeBinding(HIDE_LAMPS_ALL_STREETS, true);
    const hideLampsAlleys = useSafeBinding(HIDE_LAMPS_ALLEYS, false);
    const hideLampsSmallRoads = useSafeBinding(HIDE_LAMPS_SMALL_ROADS, false);
    // null follows the main switch; the +/- button overrides it.
    const [lampOptionsOpen, setLampOptionsOpen] = useState<boolean | null>(null);
    const showLampOptions = lampOptionsOpen ?? hideStreetLamps;
    const roadsideCollapsed = useSafeBinding(ROADSIDE_COLLAPSED, 0);
    const roadsideManual = useSafeBinding(ROADSIDE_MANUAL, false);
    const hideSpeedMarkers = useSafeBinding(HIDE_SPEED_MARKERS, false);
    const unitMode = useSafeBinding(UNIT_MODE, 0);
    const cityCarTotal = useSafeBinding(CITY_CAR_TOTAL, 0);
    const cityCarActive = useSafeBinding(CITY_CAR_ACTIVE, 0);
    const cityCarParked = useSafeBinding(CITY_CAR_PARKED, 0);
    const cityBikeTotal = useSafeBinding(CITY_BIKE_TOTAL, 0);
    const cityBikeActive = useSafeBinding(CITY_BIKE_ACTIVE, 0);
    const cityBikeParked = useSafeBinding(CITY_BIKE_PARKED, 0);
    const cityIndustryTotal = useSafeBinding(CITY_INDUSTRY_TOTAL, 0);
    const cityIndustryActive = useSafeBinding(CITY_INDUSTRY_ACTIVE, 0);
    const cityIndustryParked = useSafeBinding(CITY_INDUSTRY_PARKED, 0);
    const cityBusTotal = useSafeBinding(CITY_BUS_TOTAL, 0);
    const cityBusActive = useSafeBinding(CITY_BUS_ACTIVE, 0);
    const cityBusParked = useSafeBinding(CITY_BUS_PARKED, 0);
    const cityTaxiTotal = useSafeBinding(CITY_TAXI_TOTAL, 0);
    const cityTaxiActive = useSafeBinding(CITY_TAXI_ACTIVE, 0);
    const cityTaxiParked = useSafeBinding(CITY_TAXI_PARKED, 0);
    const cityResetInProgress = useSafeBinding(CITY_RESET_IN_PROGRESS, false);
    const cityResetCleared = useSafeBinding(CITY_RESET_CLEARED, 0);
    const cityResetTotal = useSafeBinding(CITY_RESET_TOTAL, 0);
    const cityApplyInProgress = useSafeBinding(CITY_APPLY_IN_PROGRESS, false);
    const cityApplyApplied = useSafeBinding(CITY_APPLY_APPLIED, 0);
    const cityApplyTotal = useSafeBinding(CITY_APPLY_TOTAL, 0);

    const savedSelectionInfoExpanded = useSafeBinding(SELECTION_INFO_EXPANDED, true);
    const savedSliderExpanded = useSafeBinding(SLIDER_EXPANDED, true);
    const savedWholeCityExpanded = useSafeBinding(WHOLE_CITY_EXPANDED, true);
    const savedStatsExpanded = useSafeBinding(STATS_EXPANDED, true);

    const [pendingSpeedKmh, setPendingSpeedKmh] = useState(5);
    const [isApplying, setIsApplying] = useState(false);
    const [isResetting, setIsResetting] = useState(false);
    const [pendingCityAction, setPendingCityAction] = useState<CityActionKind | null>(null);
    const [cityActionApplying, setCityActionApplying] = useState<CityActionKind | null>(null);
    // Shown after a citywide reset so the player remembers the change is only kept if they save.
    const [showSaveReminder, setShowSaveReminder] = useState(false);
    const [selectedRoadGroup, setSelectedRoadGroup] = useState<RoadGroupKind | null>(null);
    const lastSelectionCounter = useRef(0);
    const preciseStepHoldDelayRef = useRef<number | null>(null);
    const preciseStepRepeatRef = useRef<number | null>(null);
    const preciseStepMouseDownRef = useRef(false);

    const savedToolPanelX = useSafeBinding(TOOL_PANEL_X, -1);
    const savedToolPanelY = useSafeBinding(TOOL_PANEL_Y, -1);
    const { panelRef, position, isDragging, startDragging } = useToolPanelPosition(
        { x: savedToolPanelX, y: savedToolPanelY },
        nextPosition => SaveToolPanelPosition(nextPosition.x, nextPosition.y)
    );

    const [hoveredMarking, setHoveredMarking] = useState<string | null>(null);
    const [isCloseHovered, setIsCloseHovered] = useState(false);
    const [isGuideHovered, setIsGuideHovered] = useState(false);
    const [isMarkersHovered, setIsMarkersHovered] = useState(false);
    const [isDragGripHovered, setIsDragGripHovered] = useState(false);
    const [isExpandAllHovered, setIsExpandAllHovered] = useState(false);
    const [isTargetUnitHovered, setIsTargetUnitHovered] = useState(false);
    const [panelTooltip, setPanelTooltip] = useState<PanelTooltipKind | null>(null);
    // A filter can unmount while hovered when switching tabs. Always drop
    // that tooltip rather than leaving a stale Water/Bike tooltip onscreen.
    useEffect(() => {
        setPanelTooltip(null);
        setIsGuideHovered(false);
        setIsMarkersHovered(false);
    }, [activeView, toolActive, mainPanelOpen]);
    // Default OPEN on first install so the "First segment selected" summary is discoverable. These
    // states are persisted through hidden ModSetting values, not COHTML/browser localStorage.
    const [selectionInfoExpanded, setSelectionInfoExpanded] = useState(savedSelectionInfoExpanded);
    const [sliderExpanded, setSliderExpanded] = useState(savedSliderExpanded);
    const [wholeCityExpanded, setWholeCityExpanded] = useState(savedWholeCityExpanded);
    const [statsExpanded, setStatsExpanded] = useState(savedStatsExpanded);

    useEffect(() => {
        setSelectionInfoExpanded(savedSelectionInfoExpanded);
    }, [savedSelectionInfoExpanded]);

    useEffect(() => {
        setSliderExpanded(savedSliderExpanded);
    }, [savedSliderExpanded]);

    useEffect(() => {
        setWholeCityExpanded(savedWholeCityExpanded);
    }, [savedWholeCityExpanded]);

    useEffect(() => {
        setStatsExpanded(savedStatsExpanded);
    }, [savedStatsExpanded]);

    const resolver = VanillaComponentResolver.instance;
    const Panel = resolver.Panel;
    const PanelTheme = resolver.panelTheme;
    const FOCUS_DISABLED = resolver.FOCUS_DISABLED;

    const kmhToMph = (kmh: number): number => {
        return Math.round(kmh * 0.621371);
    };

    const mphToKmh = (mph: number): number => {
        return Math.round(mph / 0.621371);
    };

    const getDefaultSpeed = (): number => {
        return showMetric ? 5 : mphToKmh(5);
    };

    const getMaxSpeedKmh = (): number => {
        if (isWaterwayType) {
            return 240;
        }

        if (isTrackType) {
            return 400;
        }

        // CS2's Unlimited Highway policy uses 400 km/h on the doubled game scale.
        return 200;
    };

    const clampSpeedKmh = (speedKmh: number): number => {
        return Math.max(5, Math.min(getMaxSpeedKmh(), speedKmh));
    };

    const getDisplaySpeed = (speedKmh: number): number => {
        const multiplier = doubleSpeedDisplay ? 2 : 1;
        return showMetric ? speedKmh * multiplier : kmhToMph(speedKmh * multiplier);
    };

    const getDisplayMin = (): number => {
        return 5 * (doubleSpeedDisplay ? 2 : 1);
    };

    const getDisplayMax = (): number => {
        const multiplier = doubleSpeedDisplay ? 2 : 1;
        return showMetric
            ? getMaxSpeedKmh() * multiplier
            : kmhToMph(getMaxSpeedKmh() * multiplier);
    };

    const formatSpeed = (speedKmh: number): string => {
        return `${Math.round(getDisplaySpeed(speedKmh))} ${showMetric ? "kmh" : "mph"}`;
    };

    const formatCount = (value: number): string => {
        const safeValue = Math.max(0, Math.round(value));
        const fallback = safeValue.toString().replace(/\B(?=(\d{3})+(?!\d))/g, ",");

        try {
            if (typeof Intl !== "undefined") {
                const formatted = new Intl.NumberFormat(undefined, { maximumFractionDigits: 0 }).format(safeValue);
                return formatted === safeValue.toString() ? fallback : formatted;
            }
        } catch (e) {
            return fallback;
        }

        return fallback;
    };

    const formatSelectionSpeed = (
        speedKmh: number,
        isMixed: boolean,
        emptyLabel: string = TEXT.panel.notAvailable
    ): string => {
        if (isMixed) {
            return TEXT.panel.mixed;
        }

        return speedKmh > 0 ? formatSpeed(speedKmh) : emptyLabel;
    };

    const showPanelTooltip = (kind: PanelTooltipKind) => {
        if (!isDragging) {
            setPanelTooltip(kind);
        }
    };

    const hidePanelTooltip = () => {
        setPanelTooltip(null);
    };

    const panelTitle = (value: string): string | undefined => {
        return value;
    };

    const getRoadGroupLabel = (group: RoadGroupKind): string => {
        return TEXT.roadGroups[group];
    };

    const getRoadGroupShortLabel = (group: RoadGroupKind): string => {
        if (group === "small") {
            return TEXT.roadGroups.smallShort;
        }

        if (group === "medium") {
            return TEXT.roadGroups.mediumShort;
        }

        if (group === "large") {
            return TEXT.roadGroups.largeShort;
        }

        return TEXT.roadGroups.highwayShort;
    };

    const getRoadGroupConfirmTitle = (group: RoadGroupKind | null): string => {
        return TEXT.confirm.applyRoadGroup.title;
    };

    const getRoadGroupConfirmSentence = (group: RoadGroupKind | null): string => {
        if (group !== null) {
            return `${TEXT.confirm.applyRoadGroup.messageStart} ${getRoadGroupLabel(group)} ${TEXT.confirm.applyRoadGroup.messageMiddle}`;
        }

        return TEXT.buttons.chooseRoadGroup;
    };

    const getRoadGroupTooltip = (kind: PanelTooltipKind) => {
        if (kind === "roadGroupSmall") {
            return TEXT.tooltips.roadGroups.small;
        }

        if (kind === "roadGroupMedium") {
            return TEXT.tooltips.roadGroups.medium;
        }

        if (kind === "roadGroupLarge") {
            return TEXT.tooltips.roadGroups.large;
        }

        if (kind === "roadGroupHighway") {
            return TEXT.tooltips.roadGroups.highway;
        }

        return null;
    };

    const getCityActionInfo = (kind: CityActionKind): CityActionInfo => {
        if (kind === "applyRoadGroup") {
            return {
                title: getRoadGroupConfirmTitle(selectedRoadGroup),
                message: "",
                confirmLabel: TEXT.confirm.applyRoadGroup.confirmLabel
            };
        }

        if (kind === "applyTrain") {
            return {
                title: TEXT.confirm.applyTrain.title,
                message: "",
                confirmLabel: TEXT.confirm.applyTrain.confirmLabel
            };
        }

        if (kind === "applySubway") {
            return {
                title: TEXT.confirm.applySubway.title,
                message: "",
                confirmLabel: TEXT.confirm.applySubway.confirmLabel
            };
        }

        if (kind === "resetPaths") {
            return TEXT.confirm.resetPaths;
        }

        if (kind === "resetRoads") {
            return {
                title: TEXT.confirm.resetRoads.title,
                message: TEXT.confirm.resetRoads.message,
                confirmLabel: TEXT.confirm.resetRoads.confirmLabel
            };
        }

        if (kind === "resetRails") {
            return {
                title: TEXT.confirm.resetRails.title,
                message: TEXT.confirm.resetRails.message,
                confirmLabel: TEXT.confirm.resetRails.confirmLabel
            };
        }

        if (kind === "resetWater") {
            return {
                title: TEXT.confirm.resetWater.title,
                message: TEXT.confirm.resetWater.message,
                confirmLabel: TEXT.confirm.resetWater.confirmLabel
            };
        }

        return {
            title: TEXT.confirm.resetAll.title,
            message: TEXT.confirm.resetAll.message,
            confirmLabel: TEXT.confirm.resetAll.confirmLabel
        };
    };

    useEffect(() => {
        if (selectionCounter > 0 && selectionCounter !== lastSelectionCounter.current) {
            if (lastSelectionCounter.current === 0) {
                setActiveView("limits");
                if (allPathsOpen) {
                    CloseAllPaths();
                }
            }

            if (isTrackType || isWaterwayType) {
                setSelectedRoadGroup(null);
            }
            if (syncSliderWithSelection && selectedSpeedKmh > 0) {
                setPendingSpeedKmh(clampSpeedKmh(selectedSpeedKmh));
            }
        }
        lastSelectionCounter.current = selectionCounter;
        if (!mainPanelOpen) {
            setPendingCityAction(null);
        }
    }, [selectionCounter, mainPanelOpen, allPathsOpen, syncSliderWithSelection, currentSpeedMixed, selectedSpeedKmh, isTrackType, isWaterwayType]);

    const handleSliderChange = (value: number) => {
        setPendingSpeedKmh(displayValueToSpeedKmh(value));
    };

    const displayValueToSpeedKmh = (displayValue: number): number => {
        const boundedDisplayValue = Math.max(getDisplayMin(), Math.min(getDisplayMax(), displayValue));
        if (showMetric) {
            const actualKmh = doubleSpeedDisplay ? boundedDisplayValue / 2 : boundedDisplayValue;
            return clampSpeedKmh(actualKmh);
        }

        const displayedKmh = mphToKmh(boundedDisplayValue);
        const actualKmh = doubleSpeedDisplay ? displayedKmh / 2 : displayedKmh;
        return clampSpeedKmh(actualKmh);
    };

    const handlePresetSpeed = (displayValue: number) => {
        const speedKmh = displayValueToSpeedKmh(displayValue);
        setPendingSpeedKmh(speedKmh);

        if (selectionCounter > 0) {
            setIsApplying(true);
            ApplySpeed(speedKmh);
            setTimeout(() => setIsApplying(false), 500);
        }
    };

    const handlePreciseStep = (direction: number) => {
        setPendingSpeedKmh(currentSpeedKmh => {
            const currentDisplayValue = Math.round(getDisplaySpeed(currentSpeedKmh));
            return displayValueToSpeedKmh(currentDisplayValue + direction);
        });
    };

    const stopPreciseStepHold = () => {
        if (preciseStepHoldDelayRef.current !== null) {
            window.clearTimeout(preciseStepHoldDelayRef.current);
            preciseStepHoldDelayRef.current = null;
        }

        if (preciseStepRepeatRef.current !== null) {
            window.clearInterval(preciseStepRepeatRef.current);
            preciseStepRepeatRef.current = null;
        }
    };

    const handlePreciseStepClickFallback = (direction: number, disabled: boolean) => {
        if (disabled) {
            return;
        }

        if (preciseStepMouseDownRef.current) {
            preciseStepMouseDownRef.current = false;
            return;
        }

        handlePreciseStep(direction);
    };

    const startPreciseStepHold = (direction: number) => {
        stopPreciseStepHold();
        handlePreciseStep(direction);

        preciseStepHoldDelayRef.current = window.setTimeout(() => {
            preciseStepHoldDelayRef.current = null;
            preciseStepRepeatRef.current = window.setInterval(() => {
                handlePreciseStep(direction);
            }, PRECISE_STEP_REPEAT_MS);
        }, PRECISE_STEP_HOLD_DELAY_MS);
    };

    const handleApply = () => {
        if (!hasSelection) return;
        setIsApplying(true);
        ApplySpeed(pendingSpeedKmh);
        setTimeout(() => setIsApplying(false), 500);
    };

    const handleReset = () => {
        if (!hasSelection) return;
        setIsResetting(true);
        ResetSpeed();
        setTimeout(() => {
            setIsResetting(false);
            if (!vanillaSpeedMixed && vanillaSpeedKmh > 0) {
                setPendingSpeedKmh(clampSpeedKmh(vanillaSpeedKmh));
            } else {
                setPendingSpeedKmh(getDefaultSpeed());
            }
        }, 500);
    };

    const handleConfirmCityAction = () => {
        if (pendingCityAction === null) {
            return;
        }

        const action = pendingCityAction;
        setPendingCityAction(null);
        setCityActionApplying(action);
        if (action === "resetPaths" || action === "resetRoads" || action === "resetRails" || action === "resetWater" || action === "resetAll") {
            setSelectedRoadGroup(null);
        }

        if (action === "applyRoadGroup") {
            if (selectedRoadGroup === null) {
                setCityActionApplying(null);
                return;
            }

            const group = ROAD_GROUPS.find(item => item.key === selectedRoadGroup);
            ApplyCityRoadGroupSpeed(group?.value ?? 1, pendingSpeedKmh);
        } else if (action === "applyTrain") {
            ApplyCityTrainSpeed(pendingSpeedKmh);
        } else if (action === "applySubway") {
            ApplyCitySubwaySpeed(pendingSpeedKmh);
        } else if (action === "resetPaths") {
            ResetCityPathDefaults();
            setShowSaveReminder(true);
        } else if (action === "resetRoads") {
            ResetCityRoadDefaults();
            setShowSaveReminder(true);
        } else if (action === "resetRails") {
            ResetCityRailDefaults();
            setShowSaveReminder(true);
        } else if (action === "resetWater") {
            ResetCityWaterwayDefaults();
            setShowSaveReminder(true);
        } else {
            ResetCityAllDefaults();
            setShowSaveReminder(true);
        }

        setTimeout(() => setCityActionApplying(null), 900);
    };

    const handleClose = () => {
        setSelectedRoadGroup(null);
        SetPanelOpen(false);
    };

    const toggleWholeCityExpanded = () => {
        const nextValue = !wholeCityExpanded;
        setWholeCityExpanded(nextValue);
        SetWholeCityExpanded(nextValue);
        if (!nextValue) {
            setSelectedRoadGroup(null);
        }
    };

    const toggleSelectionInfoExpanded = () => {
        const nextValue = !selectionInfoExpanded;
        setSelectionInfoExpanded(nextValue);
        SetSelectionInfoExpanded(nextValue);
    };

    const toggleSliderExpanded = () => {
        const nextValue = !sliderExpanded;
        setSliderExpanded(nextValue);
        SetSliderExpanded(nextValue);
    };

    // Expand-or-collapse-all keeps the Selected/Presets tools open so the panel never collapses
    // into a state where the player has no useful speed buttons available.
    const collapseAllSections = () => {
        const nextValue = !(sliderExpanded || wholeCityExpanded || statsExpanded);
        setSelectionInfoExpanded(true);
        SetSelectionInfoExpanded(true);
        setSliderExpanded(nextValue);
        SetSliderExpanded(nextValue);
        setWholeCityExpanded(nextValue);
        SetWholeCityExpanded(nextValue);
        setStatsExpanded(nextValue);
        SetStatsExpanded(nextValue);
        if (!nextValue) {
            setSelectedRoadGroup(null);
        }
    };

    const toggleStatsExpanded = () => {
        const nextValue = !statsExpanded;
        setStatsExpanded(nextValue);
        SetStatsExpanded(nextValue);
    };

    const handleMouseDown = (event: React.MouseEvent, onTap?: () => void) => {
        if (event.button !== 0 || (!onTap && shouldIgnorePanelDragTarget(event.target))) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        hidePanelTooltip();
        startDragging(event.clientX, event.clientY, onTap, onTap ? event.currentTarget.getBoundingClientRect() : undefined);
    };

    useEffect(() => {
        const stopHold = () => stopPreciseStepHold();

        document.addEventListener("mouseup", stopHold);
        window.addEventListener("blur", stopHold);

        return () => {
            stopPreciseStepHold();
            document.removeEventListener("mouseup", stopHold);
            window.removeEventListener("blur", stopHold);
        };
    }, []);

    if (!visible) {
        return null;
    }

    const unitLabel = showMetric ? "kmh" : "mph";
    const targetSpeedUnitLabel = unitMode === 0 ? "a" : showMetric ? "km" : "mi";
    const displaySpeed = getDisplaySpeed(pendingSpeedKmh);
    const sliderValue = displaySpeed;
    const sliderMin = getDisplayMin();
    const sliderMax = getDisplayMax();
    const sliderStep = panelSliderIncrement;
    const currentSpeedLabel = hasSelection ? formatSelectionSpeed(selectedSpeedKmh, currentSpeedMixed) : TEXT.panel.notAvailable;
    const vanillaSpeedLabel = hasSelection ? formatSelectionSpeed(vanillaSpeedKmh, vanillaSpeedMixed) : TEXT.panel.notAvailable;
    const targetSpeedLabel = `${Math.round(displaySpeed)} ${unitLabel}`;
    // Put Unlimited after the numbered presets. Omit the 5 mph shortcut to keep the rows balanced;
    // players can still choose that value with the slider or stepper.
    const presetSpeeds = showMetric
        ? [...METRIC_PRESET_SPEEDS, -1]
        : [...IMPERIAL_PRESET_SPEEDS.filter(speed => speed !== 5), -1];
    const presetRows = [presetSpeeds.slice(0, 6), presetSpeeds.slice(6, 12), presetSpeeds.slice(12)];
    const cityActionInfo = pendingCityAction !== null ? getCityActionInfo(pendingCityAction) : null;
    const cityActionBusy = cityActionApplying !== null || cityResetInProgress || cityApplyInProgress;
    const anySectionExpanded = sliderExpanded || wholeCityExpanded || statsExpanded;
    const expandAllTooltipText = anySectionExpanded ? TEXT.buttons.collapseAll : TEXT.buttons.expandAll;
    const speedMarkersTooltipText = hideSpeedMarkers ? TEXT.tooltips.markersShow : TEXT.tooltips.markersHide;
    const panelWidth = PANEL_WIDTH_REM;
    const tooltipFontSize = `${12 * tooltipFontScale / 100}rem`;
    const tooltipLineHeight = "1.35";
    const confirmFontSize = `${10.5 * tooltipFontScale / 100}rem`;
    const confirmTitleFontSize = `${12.5 * tooltipFontScale / 100}rem`;

    const tooltipBaseStyle = {
        position: "fixed" as const,
        backgroundColor: "rgba(30, 33, 38, 0.97)",
        color: "#fff",
        paddingTop: "7rem",
        paddingRight: "12rem",
        paddingBottom: "7rem",
        paddingLeft: "12rem",
        borderRadius: "6rem",
        fontSize: tooltipFontSize,
        lineHeight: tooltipLineHeight,
        zIndex: 1000000,
        borderWidth: "1rem",
        borderStyle: "solid",
        borderColor: "#606872",
        pointerEvents: "none" as const
    };


    const renderCityActionMessage = () => {
        if (pendingCityAction === "applyRoadGroup" || pendingCityAction === "applyTrain" || pendingCityAction === "applySubway") {
            const sentence = pendingCityAction === "applyTrain"
                ? TEXT.confirm.applyTrain.message
                : pendingCityAction === "applySubway"
                    ? TEXT.confirm.applySubway.message
                    : getRoadGroupConfirmSentence(selectedRoadGroup);
            return (
                // Keep the speed and unit together, wrapping them as a pair so long translations
                // do not overflow the confirmation window.
                <div style={{
                    display: "flex",
                    flexWrap: "wrap",
                    alignItems: "center",
                    color: "rgba(255, 255, 255, 0.88)",
                    fontSize: confirmFontSize,
                    lineHeight: "1.6"
                }}>
                    <span style={{ marginRight: "6rem" }}>
                        {sentence}
                    </span>
                    <span style={{
                        display: "flex",
                        alignItems: "center",
                        flexShrink: 0
                    }}>
                        <span style={{
                            minWidth: "30rem",
                            paddingTop: "2rem",
                            paddingRight: "7rem",
                            paddingBottom: "2rem",
                            paddingLeft: "7rem",
                            marginRight: "4rem",
                            textAlign: "center",
                            fontWeight: "bold",
                            color: "#fff",
                            backgroundColor: "rgba(78, 195, 240, 0.22)",
                            borderWidth: "1rem",
                            borderStyle: "solid",
                            borderColor: "rgba(78, 195, 240, 0.78)",
                            borderRadius: "3rem",
                            flexShrink: 0
                        }}>
                            {Math.round(displaySpeed)}
                        </span>
                        <span>{unitLabel}</span>
                    </span>
                </div>
            );
        }

        return cityActionInfo?.message;
    };

    const targetSpeedUnitToggleButton = (
        <TargetSpeedUnitToggleButton
            targetSpeedUnitLabel={targetSpeedUnitLabel}
            isHovered={isTargetUnitHovered}
            setHovered={setIsTargetUnitHovered}
            onToggle={ToggleUnit}
            showUnitTooltip={() => showPanelTooltip("unit")}
            hideTooltip={hidePanelTooltip}
        />
    );
    return (
        <>
            <div
                ref={panelRef}
                // The world marker tooltip overlay is mounted outside this panel. This attribute
                // keeps marker tooltips from appearing over ASL controls when a road is behind them.
                data-asl-marker-tooltip-block="true"
                style={{
                    position: "absolute",
                    left: `${position.x}px`,
                    top: `${position.y}px`,
                    width: `${panelWidth}rem`,
                    pointerEvents: "auto"
                }}>

                <Panel
                    header={
                        <SpeedToolHeader
                            title={TEXT.panel.title}
                            speedLimitsTab={TEXT.panel.speedLimitsTab}
                            markingsTab={TEXT.panel.markingsTab}
                            allPathsTab={TEXT.panel.allPathsTab}
                            activeView={activeView}
                            onViewChange={nextView => {
                                hidePanelTooltip();
                                setActiveView(nextView);
                                // Only a tab click changes tools; vanilla tools are never reclaimed otherwise.
                                SetToolActive(nextView === "limits");
                                if (nextView !== "markings") {
                                    ReleaseRoadsideTool();
                                }
                                // The All Paths view remains available even if selection is cleared.
                                if (nextView === "paths") {
                                    OpenAllPaths();
                                } else if (allPathsOpen) {
                                    CloseAllPaths();
                                }
                            }}
                            closeTooltip={TEXT.buttons.close}
                            draggableTooltip={TEXT.tooltips.draggable}
                            markersTooltip={hideSpeedMarkers ? TEXT.tooltips.markersShow : TEXT.tooltips.markersHide}
                            speedMarkersHidden={hideSpeedMarkers}
                            isDragging={isDragging}
                            isCloseHovered={isCloseHovered}
                            isMarkersHovered={isMarkersHovered}
                            setIsCloseHovered={setIsCloseHovered}
                            setIsGuideHovered={setIsGuideHovered}
                            setIsMarkersHovered={setIsMarkersHovered}
                            onMouseDown={handleMouseDown}
                            onClose={handleClose}
                            onToggleMarkers={() => SetHideSpeedMarkers(!hideSpeedMarkers)}
                            hidePanelTooltip={hidePanelTooltip}
                            showBikesTooltip={() => showPanelTooltip("bikesTab")}
                        />
                    }
                    className={PanelTheme.panel}
                >
                    <div style={{
                        paddingTop: "7.5rem",
                        paddingRight: "9rem",
                        paddingBottom: "10rem",
                        paddingLeft: "9rem",
                        pointerEvents: "auto",
                        backgroundColor: "rgba(20, 24, 28, 0.18)",
                        borderTopWidth: "1rem",
                        borderTopStyle: "solid",
                        borderTopColor: "rgba(255, 255, 255, 0.08)"
                    }}>
                        {showSaveReminder && (
                            <div style={{
                                display: "flex",
                                alignItems: "center",
                                justifyContent: "space-between",
                                marginBottom: "8rem",
                                paddingTop: "6rem",
                                paddingRight: "8rem",
                                paddingBottom: "6rem",
                                paddingLeft: "10rem",
                                backgroundColor: "rgba(240, 176, 64, 0.10)",
                                borderWidth: "1rem",
                                borderStyle: "solid",
                                borderColor: "rgba(240, 176, 64, 0.75)",
                                borderRadius: "4rem"
                            }}>
                                <div style={{
                                    display: "flex",
                                    alignItems: "center",
                                    minWidth: "0",
                                    marginRight: "8rem"
                                }}>
                                    <img
                                        src="Media/Glyphs/Checkmark.svg"
                                        alt=""
                                        style={{
                                            width: "13rem",
                                            height: "13rem",
                                            flexShrink: 0,
                                            marginRight: "6rem",
                                            // Tint the black glyph to the banner's warm amber.
                                            filter: "brightness(0) invert(1) sepia(1) saturate(3) hue-rotate(2deg) brightness(1.05)",
                                            pointerEvents: "none"
                                        }}
                                    />
                                    <span style={{
                                        fontSize: "13rem",
                                        fontWeight: "bold",
                                        color: "rgba(255, 238, 184, 1)",
                                        lineHeight: "1.3"
                                    }}>
                                        {TEXT.reminder.saveAfterReset}
                                    </span>
                                </div>
                                <Button
                                    variant="neutral"
                                    focusKey={FOCUS_DISABLED}
                                    onSelect={() => setShowSaveReminder(false)}
                                    title={TEXT.reminder.dismiss}
                                    style={{
                                        flexShrink: 0,
                                        minHeight: "22rem",
                                        width: "22rem",
                                        paddingTop: "0",
                                        paddingRight: "0",
                                        paddingBottom: "0",
                                        paddingLeft: "0"
                                    }}
                                >
                                    <img
                                        src="Media/Glyphs/Close.svg"
                                        alt=""
                                        style={{
                                            width: "12rem",
                                            height: "12rem",
                                            filter: "brightness(0) invert(1)",
                                            opacity: 0.75,
                                            pointerEvents: "none"
                                        }}
                                    />
                                </Button>
                            </div>
                        )}
                        {activeView === "limits" ? (
                            <>
                        <div style={{
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "space-between",
                            marginBottom: "13rem"
                        }}>
                            <SelectionFilterControls
                                label={TEXT.panel.selectFilter}
                                pathsLabel={TEXT.panel.filterPaths}
                                invisibleLabel={TEXT.panel.showInvisible}
                                roadsLabel={TEXT.panel.filterRoads}
                                railsLabel={TEXT.panel.filterRails}
                                waterLabel={TEXT.panel.filterWater}
                                showTip={showPanelTooltip}
                                hideTip={hidePanelTooltip}
                            />
                            <Button
                                focusKey={FOCUS_DISABLED}
                                variant="neutral"
                                onSelect={collapseAllSections}
                                onMouseEnter={() => {
                                    setIsExpandAllHovered(true);
                                    showPanelTooltip("expandAll");
                                }}
                                onMouseLeave={() => {
                                    setIsExpandAllHovered(false);
                                    hidePanelTooltip();
                                }}
                                title={panelTitle(expandAllTooltipText)}
                                style={{
                                    flexShrink: 0,
                                    width: "30rem",
                                    height: "30rem",
                                    minHeight: "30rem",
                                    marginLeft: "6rem",
                                    marginRight: "-7rem",
                                    display: "flex",
                                    alignItems: "center",
                                    justifyContent: "center",
                                    backgroundColor: "transparent",
                                    borderWidth: "0",
                                    borderStyle: "solid",
                                    borderColor: "rgba(255, 255, 255, 0)",
                                    borderRadius: "50%",
                                    boxSizing: "border-box",
                                    cursor: "pointer",
                                    paddingTop: "0",
                                    paddingRight: "0",
                                    paddingBottom: "0",
                                    paddingLeft: "0"
                                }}
                            >
                                <img
                                    src={expandCollapseAllIcon}
                                    alt=""
                                    style={{
                                        width: "22rem",
                                        height: "22rem",
                                        filter: "brightness(0) invert(1)",
                                        opacity: isExpandAllHovered ? 1 : 0.68,
                                        transform: isExpandAllHovered ? "scale(1.22)" : "scale(1)",
                                        pointerEvents: "none"
                                    }}
                                />
                            </Button>
                        </div>

                        {!hasSelection && (
                            <div style={{ fontSize: "13rem", color: "rgba(226, 236, 241, 0.85)", textAlign: "center", marginBottom: "8rem" }}>
                                {TEXT.panel.noSelection}
                            </div>
                        )}
                        {/* Selected: New-speed column (left) + presets (right). */}
                        <CollapsibleSectionHeader
                            label={TEXT.panel.selectedSegment}
                            expanded={selectionInfoExpanded}
                            onToggle={toggleSelectionInfoExpanded}
                            focusKey={FOCUS_DISABLED}
                            labelTitle={panelTitle(TEXT.tooltips.selectedSegment)}
                            onLabelMouseEnter={() => showPanelTooltip("selectedSegment")}
                            onLabelMouseLeave={hidePanelTooltip}
                            trailing={selectionInfoExpanded ? (
                                <div
                                    onMouseEnter={() => showPanelTooltip("presets")}
                                    onMouseLeave={hidePanelTooltip}
                                    title={panelTitle(TEXT.tooltips.presets)}
                                    style={{
                                        width: "139rem",
                                        minWidth: "139rem",
                                        textAlign: "left",
                                        fontSize: "11rem",
                                        fontWeight: 500,
                                        color: "rgba(255, 255, 255, 0.58)",
                                        lineHeight: "1"
                                    }}
                                >
                                    {TEXT.panel.presets}
                                </div>
                            ) : undefined}
                        />
                        {selectionInfoExpanded && (
                            <div style={{ display: "flex", marginBottom: "8rem" }}>
                                <div style={{ width: "116rem", minWidth: "116rem", flexShrink: 0 }}>
                                    <SelectionSection
                                        focusKey={FOCUS_DISABLED}
                                        newSpeedLabel={TEXT.panel.newSpeedLimit}
                                        newSpeedNumber={`${Math.round(displaySpeed)}`}
                                        newSpeedUnit={unitLabel}
                                        unitToggleTitle={panelTitle(TEXT.tooltips.newSpeedUnit)}
                                        onToggleUnit={() => SetPanelSpeedUnit(!showMetric)}
                                        onUnitMouseEnter={() => showPanelTooltip("newSpeedUnit")}
                                        onUnitMouseLeave={hidePanelTooltip}
                                        currentSpeedTitle={panelTitle(TEXT.tooltips.currentSpeed)}
                                        gameDefaultTitle={panelTitle(TEXT.panel.gameDefault)}
                                        currentSpeedLabelText={TEXT.panel.currentSpeed}
                                        currentSpeedValueText={currentSpeedLabel}
                                        defaultSpeedLabelText={TEXT.panel.gameDefault}
                                        defaultSpeedValueText={vanillaSpeedLabel}
                                        onCurrentSpeedMouseEnter={() => showPanelTooltip("currentSpeed")}
                                        onCurrentSpeedMouseLeave={hidePanelTooltip}
                                        onGameDefaultMouseEnter={() => showPanelTooltip("gameDefault")}
                                        onGameDefaultMouseLeave={hidePanelTooltip}
                                    />
                                </div>
                                <div style={{ flex: 1, minWidth: "0", marginLeft: "8rem" }}>
                                    <PresetControls
                                        presetRows={presetRows}
                                        displayValue={Math.round(displaySpeed)}
                                        minDisplay={sliderMin}
                                        maxDisplay={sliderMax}
                                        unlimitedValue={Math.round(getDisplaySpeed(getMaxSpeedKmh()))}
                                        unitLabel={unitLabel}
                                        onPresetSelect={handlePresetSpeed}
                                        getPresetTitle={preset => panelTitle(`${preset} ${unitLabel}`)}
                                        unlimitedTitle={panelTitle(TEXT.tooltips.presetUnlimited.title)}
                                        onUnlimitedMouseEnter={() => showPanelTooltip("presetUnlimited")}
                                        onUnlimitedMouseLeave={hidePanelTooltip}
                                        focusKey={FOCUS_DISABLED}
                                    />
                                </div>
                            </div>
                        )}

                        {/* Custom: slider + stepper + reset on one row, Apply below. TODO(stage2): localize title. */}
                        <CollapsibleSectionHeader
                            label={TEXT.panel.custom}
                            expanded={sliderExpanded}
                            onToggle={toggleSliderExpanded}
                            focusKey={FOCUS_DISABLED}
                        />
                        {sliderExpanded && (
                            <MainSpeedSection
                                focusKey={FOCUS_DISABLED}
                                resetTitle={panelTitle(TEXT.tooltips.reset)}
                                applyButtonText={isApplying ? TEXT.buttons.applied : TEXT.buttons.apply}
                                sliderMin={sliderMin}
                                sliderMax={sliderMax}
                                sliderStep={sliderStep}
                                sliderValue={sliderValue}
                                unitLabel={unitLabel}
                                hasSelection={hasSelection}
                                isApplying={isApplying}
                                isResetting={isResetting}
                                stepper={
                                    <PreciseSpeedStepper
                                        displaySpeed={displaySpeed}
                                        sliderMin={sliderMin}
                                        sliderMax={sliderMax}
                                        decreaseTitle={panelTitle(TEXT.tooltips.decreaseTarget)}
                                        increaseTitle={panelTitle(TEXT.tooltips.increaseTarget)}
                                        groupTitle={panelTitle(TEXT.tooltips.preciseStepper)}
                                        onStep={handlePreciseStep}
                                        onStepHoldStart={startPreciseStepHold}
                                        onStepHoldStop={stopPreciseStepHold}
                                        onStepClickFallback={handlePreciseStepClickFallback}
                                        preciseStepMouseDownRef={preciseStepMouseDownRef}
                                    />
                                }
                                onApplyMouseEnter={() => showPanelTooltip("apply")}
                                onResetMouseEnter={() => showPanelTooltip("resetSelected")}
                                onControlMouseLeave={hidePanelTooltip}
                                onSliderChange={handleSliderChange}
                                onApply={handleApply}
                                onReset={handleReset}
                            />
                        )}
                        <WholeCityStatsSection
                            text={TEXT}
                            wholeCityExpanded={wholeCityExpanded}
                            statsExpanded={statsExpanded}
                            selectedRoadGroup={selectedRoadGroup}
                            cityActionBusy={cityActionBusy}
                            cityActionApplying={cityActionApplying}
                            cityApplyInProgress={cityApplyInProgress}
                            cityApplyApplied={cityApplyApplied}
                            cityApplyTotal={cityApplyTotal}
                            cityResetInProgress={cityResetInProgress}
                            cityResetCleared={cityResetCleared}
                            cityResetTotal={cityResetTotal}
                            cityCarActive={cityCarActive}
                            cityCarParked={cityCarParked}
                            cityCarTotal={cityCarTotal}
                            cityBikeActive={cityBikeActive}
                            cityBikeParked={cityBikeParked}
                            cityBikeTotal={cityBikeTotal}
                            cityIndustryActive={cityIndustryActive}
                            cityIndustryParked={cityIndustryParked}
                            cityIndustryTotal={cityIndustryTotal}
                            cityBusActive={cityBusActive}
                            cityBusParked={cityBusParked}
                            cityBusTotal={cityBusTotal}
                            cityTaxiActive={cityTaxiActive}
                            cityTaxiParked={cityTaxiParked}
                            cityTaxiTotal={cityTaxiTotal}
                            setSelectedRoadGroup={setSelectedRoadGroup}
                            setPendingCityAction={setPendingCityAction}
                            toggleWholeCityExpanded={toggleWholeCityExpanded}
                            toggleStatsExpanded={toggleStatsExpanded}
                            getRoadGroupLabel={getRoadGroupLabel}
                            getRoadGroupShortLabel={getRoadGroupShortLabel}
                            showPanelTooltip={showPanelTooltip}
                            hidePanelTooltip={hidePanelTooltip}
                            panelTitle={panelTitle}
                            formatCount={formatCount}
                            focusKey={FOCUS_DISABLED}
                        />
                            </>
                        ) : activeView === "markings" ? (
                            <div>
                                <RoadsideModeSwitch manual={roadsideManual} focusKey={FOCUS_DISABLED} onShowTip={showPanelTooltip} onHideTip={hidePanelTooltip} />
                                {roadsideManual ? (
                                    <ManualRoadsidePanel icons={[hydrantIcon, electricalBoxIcon, streetLampIcon]} focusKey={FOCUS_DISABLED} onShowTip={showPanelTooltip} onHideTip={hidePanelTooltip} />
                                ) : (
                                <>
                                <div style={{ marginBottom: "8rem", fontSize: "14.5rem", color: "rgba(226,236,241,0.82)", fontWeight: 400 }}>{TEXT.panel.hideWholeCity}</div>
                                {([
                                    [TEXT.panel.roadSignsHeading, [
                                        [TEXT.panel.hideStreetNameSigns, hideStreetNameSigns, SetHideStreetNameSigns, "hideStreetNameSigns", markingIcon0],
                                        [TEXT.panel.hideRoadsideSpeedSigns, hideRoadsideSpeedSigns, SetHideRoadsideSpeedSigns, "hideRoadsideSpeedSigns", markingIcon2],
                                    ]],
                                    [TEXT.panel.paintedMarkingsHeading, [
                                        [TEXT.panel.hideSpeedPaint, hideSpeedPaint, SetHideSpeedPaint, "hideSpeedPaint", markingIcon1],
                                        [TEXT.panel.hideLaneArrows, hideLaneArrows, SetHideLaneArrows, "hideLaneArrows", arrowIcon],
                                    ]],
                                    [TEXT.panel.roadPropsHeading, [
                                        [TEXT.panel.hideRoadHydrants, hideRoadHydrants, SetHideRoadHydrants, "hideRoadHydrants", hydrantIcon],
                                        [TEXT.panel.hideRoadElectricalBoxes, hideRoadElectricalBoxes, SetHideRoadElectricalBoxes, "hideRoadElectricalBoxes", electricalBoxIcon],
                                    ]],
                                ] as const).map(([heading, rows], section) => {
                                    const bit = 1 << section;
                                    const expanded = (roadsideCollapsed & bit) === 0;
                                    return (
                                    <div key={heading}>
                                        <div style={{ marginTop: "4rem", marginBottom: "3rem", borderBottomWidth: "1rem", borderBottomStyle: "solid", borderBottomColor: "rgba(170,144,96,0.33)" }}>
                                            <CollapsibleSectionHeader label={heading} expanded={expanded} focusKey={FOCUS_DISABLED}
                                                onToggle={() => SetRoadsideCollapsed(roadsideCollapsed ^ bit)} />
                                        </div>
                                        {expanded && rows.map(([label, hidden, setHidden, tip, icon]) => (
                                            <div key={tip} onMouseEnter={() => { showPanelTooltip(tip); setHoveredMarking(tip); }} onMouseLeave={() => { hidePanelTooltip(); setHoveredMarking(null); }} style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "5rem" }}>
                                                <img src={icon} alt="" style={{ width: "30rem", height: "30rem", marginRight: "6rem", flexShrink: 0, pointerEvents: "none" }} />
                                                <span style={{ flex: 1, minWidth: "0", marginRight: "6rem" }}>{label}</span>
                                                <Button focusKey={FOCUS_DISABLED} variant="neutral"
                                                    aria-label={label} aria-pressed={hidden} onSelect={() => setHidden(!hidden)}
                                                    style={{ width: "48rem", height: "24rem", flexShrink: 0, paddingLeft: "0", paddingRight: "0", paddingTop: "0", paddingBottom: "0", borderWidth: "0", backgroundColor: "transparent" }}>
                                                    <img src={hidden ? switchOn : switchOff} alt="" style={{ width: "48rem", height: "24rem", filter: hoveredMarking === tip ? "brightness(1.06)" : "none", pointerEvents: "none" }} />
                                                </Button>
                                            </div>
                                        ))}
                                        {/* Street lamps belong to the last section, Road props. */}
                                        {expanded && section === 2 && (
                                    <div onMouseEnter={() => { showPanelTooltip("hideStreetLamps"); setHoveredMarking("hideStreetLamps"); }} onMouseLeave={() => { hidePanelTooltip(); setHoveredMarking(null); }}>
                                        <div style={{ display: "flex", alignItems: "center", marginBottom: "5rem" }}>
                                            <img src={streetLampIcon} alt="" style={{ width: "30rem", height: "30rem", marginRight: "6rem", flexShrink: 0, pointerEvents: "none" }} />
                                            <span style={{ flex: 1, minWidth: "0", marginRight: "4rem" }}>{TEXT.panel.hideStreetLamps}</span>
                                            <Button focusKey={FOCUS_DISABLED} variant="neutral"
                                                aria-label={TEXT.panel.hideStreetLamps} aria-expanded={showLampOptions} onSelect={() => setLampOptionsOpen(!showLampOptions)}
                                                style={{ width: "22rem", height: "22rem", flexShrink: 0, marginRight: "5rem", paddingLeft: "0", paddingRight: "0", paddingTop: "0", paddingBottom: "0", fontSize: "16rem", color: brass.bright, borderWidth: "0", backgroundColor: "transparent" }}>
                                                {showLampOptions ? "-" : "+"}
                                            </Button>
                                            <Button focusKey={FOCUS_DISABLED} variant="neutral"
                                                aria-label={TEXT.panel.hideStreetLamps} aria-pressed={hideStreetLamps} onSelect={() => { setLampOptionsOpen(null); SetHideStreetLamps(!hideStreetLamps); }}
                                                style={{ width: "48rem", height: "24rem", flexShrink: 0, paddingLeft: "0", paddingRight: "0", paddingTop: "0", paddingBottom: "0", borderWidth: "0", backgroundColor: "transparent" }}>
                                                <img src={hideStreetLamps ? switchOn : switchOff} alt="" style={{ width: "48rem", height: "24rem", filter: hoveredMarking === "hideStreetLamps" ? "brightness(1.06)" : "none", pointerEvents: "none" }} />
                                            </Button>
                                        </div>
                                        {showLampOptions && ([
                                            [TEXT.panel.lampsAll, hideLampsAllStreets, SetHideLampsAllStreets, !hideStreetLamps],
                                            [TEXT.panel.lampsAlleys, hideLampsAlleys, SetHideLampsAlleys, !hideStreetLamps || hideLampsAllStreets],
                                            [TEXT.panel.lampsSmall, hideLampsSmallRoads, SetHideLampsSmallRoads, !hideStreetLamps || hideLampsAllStreets],
                                        ] as const).map(([label, checked, setChecked, disabled]) => (
                                            <Button key={label} focusKey={FOCUS_DISABLED} variant="neutral"
                                                aria-label={label} aria-pressed={checked} aria-disabled={disabled}
                                                onSelect={() => { if (!disabled) { setChecked(!checked); } }}
                                                style={{ width: "100%", display: "flex", alignItems: "center", justifyContent: "flex-start", marginBottom: "4rem", paddingLeft: "36rem", paddingRight: "0", paddingTop: "0", paddingBottom: "0", borderWidth: "0", backgroundColor: "transparent", opacity: disabled ? 0.4 : 1 }}>
                                                <span style={{ width: "16rem", height: "16rem", flexShrink: 0, marginRight: "7rem", display: "flex", alignItems: "center", justifyContent: "center", borderWidth: "1rem", borderStyle: "solid", borderColor: brass.bright }}>
                                                    {checked && <span style={{ width: "9rem", height: "9rem", backgroundColor: brass.bright }} />}
                                                </span>
                                                <span style={{ flex: 1, minWidth: "0", textAlign: "left", fontSize: "13.5rem" }}>{label}</span>
                                            </Button>
                                        ))}
                                    </div>
                                        )}
                                    </div>
                                    );
                                })}
                                {(hideStreetNameSigns || hideRoadsideSpeedSigns || hideSpeedPaint || hideLaneArrows || hideRoadHydrants || hideRoadElectricalBoxes || (hideStreetLamps && (hideLampsAllStreets || hideLampsAlleys || hideLampsSmallRoads))) && (
                                    <div onMouseEnter={() => showPanelTooltip("roadsideCount")} onMouseLeave={hidePanelTooltip} style={{ marginTop: "7rem", paddingTop: "6rem", borderTopWidth: "1rem", borderTopStyle: "solid", borderTopColor: "rgba(170,144,96,0.33)", display: "flex", alignItems: "center", justifyContent: "space-between" }}>
                                        <span style={{ fontSize: "13.5rem", color: "rgba(226,236,241,0.82)", flex: 1, minWidth: "0", marginRight: "6rem" }}>{TEXT.panel.roadsideInitialAffected}</span>
                                        <span style={{ fontSize: "15rem", fontWeight: 700, color: brass.bright, flexShrink: 0 }}>{formatCount(roadsideInitialAffected)}</span>
                                    </div>
                                )}
                                </>
                                )}
                            </div>
                        ) : (
                            <>
                                <AllPathsSection
                                    percent={pendingPathPercent}
                                    savedPercent={savedPathPercent}
                                    busy={globalPathBusy}
                                    processed={globalPathProcessed}
                                    total={globalPathTotal}
                                    focusKey={FOCUS_DISABLED}
                                    text={TEXT.panel.allPaths}
                                    appliedLabel={TEXT.buttons.applied}
                                    wholeCityLabel={TEXT.panel.wholeCity}
                                    onShowTip={showPanelTooltip}
                                    onHideTip={hidePanelTooltip}
                                    onChange={setPendingPathPercent}
                                    onApply={() => ApplyGlobalPathPercent(pendingPathPercent)}
                                    onReset={() => {
                                        setPendingPathPercent(100);
                                        if (savedPathPercent !== 100) {
                                            ApplyGlobalPathPercent(100);
                                        }
                                    }}
                                />
                                <div style={{ borderTopWidth: "1rem", borderTopStyle: "solid", borderTopColor: "rgba(226,236,241,0.22)", marginTop: "5rem", paddingTop: "8rem" }}>
                                    <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", marginBottom: "5rem" }}>
                                        <span style={{ fontSize: "14rem", fontWeight: 700, color: "rgba(235,244,250,0.94)", flex: 1, minWidth: "0" }}
                                            onMouseEnter={() => showPanelTooltip("bicycleTuning")} onMouseLeave={hidePanelTooltip}>
                                            {TEXT.panel.bicycle.heading}
                                        </span>
                                        <div style={{ width: `${SPEED_STEPPER_WIDTH_REM}rem`, minWidth: `${SPEED_STEPPER_WIDTH_REM}rem`, maxWidth: `${SPEED_STEPPER_WIDTH_REM}rem`, flexShrink: 0, marginLeft: "6rem", display: "flex", justifyContent: "center" }}>
                                            <Button focusKey={FOCUS_DISABLED} variant="neutral" selected={savedBicycleEnabled} aria-pressed={savedBicycleEnabled} aria-label={TEXT.panel.bicycle.heading}
                                                onSelect={() => {
                                                    setPendingBicyclePercent(savedBicyclePercent);
                                                    SetBicycleTuningEnabled(!savedBicycleEnabled);
                                                }}
                                                onMouseEnter={() => showPanelTooltip("bicycleTuning")} onMouseLeave={hidePanelTooltip}
                                                style={{ width: "64rem", minWidth: "64rem", minHeight: "24rem", boxSizing: "border-box", paddingTop: "2rem", paddingBottom: "2rem", paddingLeft: "4rem", paddingRight: "4rem", flexShrink: 0, justifyContent: "space-between", flexDirection: savedBicycleEnabled ? "row-reverse" : "row", backgroundColor: savedBicycleEnabled ? "rgba(40,69,79,0.90)" : "rgba(85,57,54,0.90)", color: savedBicycleEnabled ? "#CFEBEE" : "#E5D0A7", borderColor: brass.lightEdge, borderRadius: "12rem", boxShadow: "inset 0 1rem 2rem rgba(15,26,32,0.45)", fontSize: "12rem" }}>
                                                <span style={{ width: "16rem", height: "16rem", flexShrink: 0, borderRadius: "50%", backgroundColor: savedBicycleEnabled ? "#91C8CE" : "#B6A17A", borderWidth: "1rem", borderStyle: "solid", borderColor: savedBicycleEnabled ? "#C3E1E4" : "#D1BE98", boxShadow: "1rem 1rem 1rem rgba(10,20,25,0.42)", pointerEvents: "none" }}>
                                                    {<img src={savedBicycleEnabled ? blueKnob : brassKnob} alt="" style={{ display: "block", width: "100%", height: "100%", pointerEvents: "none" }} />}
                                                </span>
                                                <span style={{ flex: 1, textAlign: "center", marginLeft: "3rem", marginRight: "3rem", pointerEvents: "none" }}>{savedBicycleEnabled ? TEXT.panel.bicycle.on : TEXT.panel.bicycle.off}</span>
                                            </Button>
                                        </div>
                                    </div>
                                    <AllPathsSection
                                        percent={pendingBicyclePercent}
                                        savedPercent={savedBicyclePercent}
                                        savedEnabled={savedBicycleEnabled}
                                        appliedLabel={TEXT.buttons.applied}
                                        busy={false}
                                        processed={0}
                                        total={0}
                                        max={1000}
                                        disabled={!savedBicycleEnabled}
                                        canApply={savedBicycleEnabled && pendingBicyclePercent !== savedBicyclePercent}
                                        canReset={pendingBicyclePercent !== 100 || savedBicyclePercent !== 100}
                                        focusKey={FOCUS_DISABLED}
                                        text={{ description: TEXT.panel.bicycle.description, apply: TEXT.panel.allPaths.apply, reset: TEXT.panel.allPaths.reset, working: TEXT.panel.allPaths.working }}
                                        tooltipKinds={{ slider: "bicycleSlider", apply: "bicycleTuning", reset: "bicycleReset" }}
                                        onShowTip={showPanelTooltip}
                                        onHideTip={hidePanelTooltip}
                                        onChange={setPendingBicyclePercent}
                                        onApply={() => {
                                            if (savedBicycleEnabled && pendingBicyclePercent !== savedBicyclePercent) {
                                                ApplyBicycleSpeed(pendingBicyclePercent);
                                            }
                                        }}
                                        onReset={() => {
                                            setPendingBicyclePercent(100);
                                            if (savedBicyclePercent !== 100) {
                                                ResetBicycleSpeed();
                                            }
                                        }}
                                    />
                                </div>
                            </>
                        )}
                        <div onMouseDown={handleMouseDown}
                            onMouseEnter={() => {
                                setIsDragGripHovered(true);
                                showPanelTooltip("dragGrip");
                            }}
                            onMouseLeave={() => {
                                setIsDragGripHovered(false);
                                hidePanelTooltip();
                            }}
                            style={{ display: "flex", justifyContent: "flex-end", alignItems: "center",
                                height: "19rem", paddingTop: "6rem", boxSizing: "border-box",
                                cursor: isDragging ? "grabbing" : "grab" }}>
                            <DragGrip variant="panel" active={isDragging || isDragGripHovered} />
                        </div>
                    </div>
                </Panel>
            </div>

            <CityActionModal
                visible={cityActionInfo !== null}
                position={position}
                panelWidthRem={panelWidth}
                confirmFontSize={confirmFontSize}
                confirmTitleFontSize={confirmTitleFontSize}
                title={cityActionInfo?.title ?? ""}
                messageContent={renderCityActionMessage() ?? null}
                confirmLabel={cityActionInfo?.confirmLabel ?? ""}
                onCancel={() => setPendingCityAction(null)}
                onConfirm={handleConfirmCityAction}
                confirmVariant={pendingCityAction === "applyRoadGroup" || pendingCityAction === "applyTrain" || pendingCityAction === "applySubway" ? "city" : "danger"}
                cancelLabel={TEXT.buttons.cancel}
                focusKey={FOCUS_DISABLED}
            />

            <SpeedToolOverlays
                text={TEXT}
                panelTooltip={isDragging ? null : panelTooltip}
                panelBounds={panelRef.current?.getBoundingClientRect() ?? null}
                tooltipBaseStyle={tooltipBaseStyle}
                tooltipFontSize={tooltipFontSize}
                tooltipFontScale={tooltipFontScale}
                markersTooltipText={speedMarkersTooltipText}
                expandAllTooltipText={expandAllTooltipText}
                speedMarkersHidden={hideSpeedMarkers}
                roadsideHidden={{ hideSpeedPaint, hideStreetNameSigns, hideRoadsideSpeedSigns, hideLaneArrows, hideRoadHydrants, hideRoadElectricalBoxes }}
                isGuideHovered={isGuideHovered}
                isMarkersHovered={isMarkersHovered}
                getRoadGroupTooltip={getRoadGroupTooltip}
            />
        </>
    );
};
