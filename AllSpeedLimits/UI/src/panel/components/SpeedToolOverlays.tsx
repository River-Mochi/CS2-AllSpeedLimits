// <copyright file="SpeedToolOverlays.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/panel/components/SpeedToolOverlays.tsx
// Purpose: Floating side/help tooltips for the speed tool panel.

import type { CSSProperties, ReactNode } from "react";
import { RIGHT_TOOLTIP_TOP_OFFSETS } from "../constants";
import type { PanelTooltipKind } from "../types";
import { PanelSideTooltip } from "./PanelSideTooltip";

type PanelBounds = {
    left: number;
    right: number;
    top: number;
    bottom?: number;
};

type RoadGroupTooltip = {
    title: string;
    lines: string[];
};

type SpeedToolOverlaysProps = {
    text: any;
    panelTooltip: PanelTooltipKind | null;
    panelBounds: PanelBounds | null;
    tooltipBaseStyle: CSSProperties;
    tooltipFontSize: string;
    tooltipFontScale: number;
    markersTooltipText: string;
    expandAllTooltipText: string;
    speedMarkersHidden: boolean;
    roadsideHidden: Record<"hideSpeedPaint" | "hideStreetNameSigns" | "hideRoadsideSpeedSigns" | "hideLaneArrows" | "hideRoadHydrants" | "hideRoadElectricalBoxes", boolean>;
    isGuideHovered: boolean;
    isMarkersHovered: boolean;
    getRoadGroupTooltip: (kind: PanelTooltipKind) => RoadGroupTooltip | null;
};

export const SpeedToolOverlays = (props: SpeedToolOverlaysProps) => {
    const {
        text,
        panelTooltip,
        panelBounds,
        tooltipBaseStyle,
        tooltipFontSize,
        tooltipFontScale,
        markersTooltipText,
        expandAllTooltipText,
        speedMarkersHidden,
        roadsideHidden,
        isGuideHovered,
        isMarkersHovered,
        getRoadGroupTooltip
    } = props;

    const renderTooltipBlock = (title: string, lines: string[]) => (
        <>
            {title.length > 0 && (
                <div style={{ fontWeight: "bold", marginBottom: "4rem" }}>{title}</div>
            )}
            {lines.map((line, index) => (
                <div
                    key={`${title}-${index}`}
                    style={index === 0 ? undefined : { marginTop: "5rem" }}
                >
                    {line}
                </div>
            ))}
        </>
    );

    const renderSideTooltip = () => {
        if (panelTooltip === null) {
            return null;
        }

        let topOffset = RIGHT_TOOLTIP_TOP_OFFSETS[panelTooltip];
        let maxWidth = "196rem";
        let fontSize = tooltipFontSize;
        let content: ReactNode = null;
        const roadGroupTooltip = getRoadGroupTooltip(panelTooltip);

        if (roadGroupTooltip !== null) {
            maxWidth = "220rem";
            content = renderTooltipBlock(roadGroupTooltip.title, roadGroupTooltip.lines);
        } else if (panelTooltip === "currentSpeed") {
            maxWidth = "210rem";
            fontSize = `${12 * tooltipFontScale / 100}rem`;
            content = renderTooltipBlock(text.panel.currentSpeed, text.tooltips.currentSpeed.split("\n"));
        } else if (panelTooltip === "panelTitle") {
            maxWidth = "170rem";
            content = renderTooltipBlock("", [text.tooltips.panelTitle]);
        } else if (panelTooltip === "presets") {
            maxWidth = "190rem";
            content = renderTooltipBlock(text.panel.presets, [text.tooltips.presets]);
        } else if (panelTooltip === "gameDefault") {
            maxWidth = "210rem";
            fontSize = `${12 * tooltipFontScale / 100}rem`;
            content = renderTooltipBlock(text.tooltips.gameDefault.title, text.tooltips.gameDefault.lines);
        } else if (panelTooltip === "presetUnlimited") {
            maxWidth = "220rem";
            content = renderTooltipBlock(text.tooltips.presetUnlimited.title, text.tooltips.presetUnlimited.lines);
        } else if (panelTooltip === "resetAll") {
            maxWidth = "210rem";
            content = renderTooltipBlock(text.tooltips.resetAll.title, text.tooltips.resetAll.lines);
        } else if (panelTooltip === "resetSelected") {
            maxWidth = "184rem";
            content = renderTooltipBlock(text.buttons.reset, [text.tooltips.reset]);
        } else if (panelTooltip === "roadGroupApply") {
            maxWidth = "210rem";
            content = renderTooltipBlock(text.tooltips.roadGroupApply.title, text.tooltips.roadGroupApply.lines);
        } else if (panelTooltip === "stats") {
            maxWidth = "190rem";
            content = renderTooltipBlock(text.tooltips.stats.title, text.tooltips.stats.lines);
        } else if (panelTooltip === "statsBikes") {
            maxWidth = "220rem";
            content = renderTooltipBlock(text.stats.bikes, text.tooltips.statsRows.bikes.split("\n"));
        } else if (panelTooltip === "statsCars") {
            maxWidth = "220rem";
            content = renderTooltipBlock(text.stats.cars, text.tooltips.statsRows.cars.split("\n"));
        } else if (panelTooltip === "statsIndustry") {
            maxWidth = "238rem";
            content = renderTooltipBlock(text.stats.industry, text.tooltips.statsRows.industry.split("\n"));
        } else if (panelTooltip === "statsBuses") {
            maxWidth = "160rem";
            content = renderTooltipBlock(text.stats.buses, text.tooltips.statsRows.buses.split("\n"));
        } else if (panelTooltip === "statsTaxis") {
            maxWidth = "160rem";
            content = renderTooltipBlock(text.stats.taxis, text.tooltips.statsRows.taxis.split("\n"));
        } else if (panelTooltip === "wholeCity") {
            maxWidth = "210rem";
            content = renderTooltipBlock(text.tooltips.wholeCity.title, text.tooltips.wholeCity.lines);
        } else if (panelTooltip === "filterPaths") {
            content = renderTooltipBlock(text.panel.filterPaths, [text.tooltips.filterPaths]);
        } else if (panelTooltip === "showInvisible") {
            content = renderTooltipBlock(text.panel.showInvisible, [text.tooltips.showInvisible]);
        } else if (panelTooltip === "filterRoads") {
            maxWidth = "184rem";
            content = renderTooltipBlock(text.panel.filterRoads, [text.tooltips.filterRoads]);
        } else if (panelTooltip === "filterRails") {
            maxWidth = "184rem";
            content = renderTooltipBlock(text.panel.filterRails, [text.tooltips.filterRails]);
        } else if (panelTooltip === "filterWater") {
            maxWidth = "184rem";
            content = renderTooltipBlock(text.panel.filterWater, [text.tooltips.filterWater]);
        } else if (panelTooltip === "dragGrip") {
            if (panelBounds?.bottom !== undefined) {
                topOffset = Math.max(0, panelBounds.bottom - panelBounds.top - 24);
            }
            content = renderTooltipBlock("", [text.tooltips.draggable]);
        } else if (panelTooltip === "hideSpeedPaint" || panelTooltip === "hideStreetNameSigns" || panelTooltip === "hideRoadsideSpeedSigns" || panelTooltip === "hideLaneArrows" || panelTooltip === "hideRoadHydrants" || panelTooltip === "hideRoadElectricalBoxes") {
            maxWidth = "237rem";
            content = renderTooltipBlock(text.panel[panelTooltip], [roadsideHidden[panelTooltip] ? text.panel.roadsideHidden : text.panel.roadsideShown, text.tooltips[panelTooltip]]);
        } else if (panelTooltip === "hideStreetLamps") {
            maxWidth = "237rem";
            content = renderTooltipBlock(text.panel.hideStreetLamps, [text.tooltips.hideStreetLamps]);
        } else if (panelTooltip === "roadsideWholeCity" || panelTooltip === "roadsideManual" || panelTooltip === "manualHide" ||
            panelTooltip === "manualShow" || panelTooltip === "manualDefault" || panelTooltip === "manualJunctions") {
            maxWidth = "237rem";
            content = renderTooltipBlock("", [text.panel.manualRoadside.tips[panelTooltip]]);
        } else if (panelTooltip === "roadsideCount") {
            maxWidth = "237rem";
            if (panelBounds?.bottom !== undefined) {
                topOffset = Math.max(0, panelBounds.bottom - panelBounds.top - 52);
            }
            content = renderTooltipBlock(text.panel.roadsideInitialAffected, [text.panel.roadsideCountTip]);
        } else if (panelTooltip === "bikesTab") {
            content = renderTooltipBlock(text.panel.allPathsTab, []);
        } else if (panelTooltip === "bicycleTuning") {
            maxWidth = "240rem";
            content = renderTooltipBlock("", text.panel.bicycle.tuningTooltip.split("\n"));
        } else if (panelTooltip === "bicycleSlider") {
            maxWidth = "240rem";
            content = renderTooltipBlock("", text.panel.bicycle.sliderTooltip.split("\n"));
        } else if (panelTooltip === "bicycleReset") {
            maxWidth = "240rem";
            content = renderTooltipBlock("", text.panel.bicycle.resetTooltip.split("\n"));
        } else if (panelTooltip === "pathSlider") {
            maxWidth = "240rem";
            content = renderTooltipBlock("", text.panel.allPaths.sliderTooltip.split("\n"));
        } else if (panelTooltip === "pathApply") {
            maxWidth = "215rem";
            content = renderTooltipBlock("", [text.panel.allPaths.applyTooltip]);
        } else if (panelTooltip === "pathReset") {
            maxWidth = "240rem";
            content = renderTooltipBlock("", [text.panel.allPaths.resetTooltip]);
        } else if (panelTooltip === "apply") {
            maxWidth = "190rem";
            content = renderTooltipBlock(text.buttons.apply, [text.tooltips.apply]);
        } else if (panelTooltip === "applyTrain") {
            maxWidth = "200rem";
            content = renderTooltipBlock(text.buttons.applyTrain, [text.tooltips.applyTrain]);
        } else if (panelTooltip === "applySubway") {
            maxWidth = "200rem";
            content = renderTooltipBlock(text.buttons.applySubway, [text.tooltips.applySubway]);
        } else if (panelTooltip === "expandAll") {
            maxWidth = "184rem";
            content = renderTooltipBlock("", [expandAllTooltipText]);
        } else if (panelTooltip === "markers") {
            maxWidth = "210rem";
            content = renderTooltipBlock("", [markersTooltipText]);
        } else if (panelTooltip === "selectedSegment") {
            maxWidth = "210rem";
            content = renderTooltipBlock(text.panel.selectedSegment, [text.tooltips.selectedSegment]);
        } else if (panelTooltip === "newSpeedUnit") {
            maxWidth = "160rem";
            content = renderTooltipBlock("", [text.tooltips.newSpeedUnit]);
        } else {
            maxWidth = "120rem";
            content = renderTooltipBlock(text.tooltips.unit.title, text.tooltips.unit.lines);
        }

        return (
            <PanelSideTooltip
                visible={true}
                panelBounds={panelBounds}
                topOffsetPx={topOffset}
                maxWidth={maxWidth}
                fontSize={fontSize}
                tooltipBaseStyle={tooltipBaseStyle}
                content={content}
            />
        );
    };

    return (
        <>
            {isGuideHovered && (
                <PanelSideTooltip
                    visible={true}
                    panelBounds={panelBounds}
                    topOffsetPx={20}
                    maxWidth="200rem"
                    fontSize={tooltipFontSize}
                    tooltipBaseStyle={tooltipBaseStyle}
                    content={renderTooltipBlock("", text.help.directions)}
                />
            )}
            {isMarkersHovered && (
                <PanelSideTooltip
                    visible={true}
                    panelBounds={panelBounds}
                    topOffsetPx={28}
                    maxWidth="210rem"
                    fontSize={tooltipFontSize}
                    tooltipBaseStyle={tooltipBaseStyle}
                    content={speedMarkersHidden ? (
                        <div style={{
                            color: "rgba(111, 218, 255, 0.98)",
                            fontWeight: "bold"
                        }}>
                            {markersTooltipText}
                        </div>
                    ) : renderTooltipBlock("", [markersTooltipText])}
                />
            )}
            {renderSideTooltip()}
        </>
    );
};
