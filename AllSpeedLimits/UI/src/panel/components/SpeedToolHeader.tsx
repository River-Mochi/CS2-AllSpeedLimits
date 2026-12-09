// <copyright file="SpeedToolHeader.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/panel/components/SpeedToolHeader.tsx
// Purpose: Title-bar UI for the speed tool panel.

import { Button, Tooltip } from "cs2/ui";
import { useState, type Dispatch, type MouseEvent, type SetStateAction } from "react";
import { VanillaComponentResolver } from "../../utils/vanilla/VanillaComponentResolver";
import speedLimitIcon from "../../images/icon-speedlimit30-classic1.svg";
import bicycleTabIcon from "../../images/asl-bicycle-tab.svg";
import advisorInfoIcon from "../../images/AdvisorInfoViewWhite.svg";

type SpeedToolHeaderProps = {
    title: string;
    speedLimitsTab: string;
    markingsTab: string;
    allPathsTab: string;
    activeView: "limits" | "paths" | "markings";
    onViewChange: (view: "limits" | "paths" | "markings") => void;
    closeTooltip: string;
    draggableTooltip: string;
    markersTooltip: string;
    speedMarkersHidden: boolean;
    isDragging: boolean;
    isCloseHovered: boolean;
    isGuideHovered: boolean;
    isHelpHovered: boolean;
    isMarkersHovered: boolean;
    setIsCloseHovered: Dispatch<SetStateAction<boolean>>;
    setIsGuideHovered: Dispatch<SetStateAction<boolean>>;
    setIsHelpHovered: Dispatch<SetStateAction<boolean>>;
    setIsMarkersHovered: Dispatch<SetStateAction<boolean>>;
    onMouseDown: (event: MouseEvent, onTap?: () => void) => void;
    onClose: () => void;
    onToggleMarkers: () => void;
    hidePanelTooltip: () => void;
    showBikesTooltip: () => void;
};

export const SpeedToolHeader = (props: SpeedToolHeaderProps) => {
    const {
        title,
        speedLimitsTab,
        allPathsTab,
        activeView,
        onViewChange,
        closeTooltip,
        draggableTooltip,
        markersTooltip,
        speedMarkersHidden,
        isDragging,
        isCloseHovered,
        isGuideHovered,
        isHelpHovered,
        isMarkersHovered,
        setIsCloseHovered,
        setIsGuideHovered,
        setIsHelpHovered,
        setIsMarkersHovered,
        onMouseDown,
        onClose,
        onToggleMarkers,
        hidePanelTooltip,
        showBikesTooltip
    } = props;

    const [hoveredTab, setHoveredTab] = useState<"limits" | "paths" | "markings" | null>(null);
    const focusDisabled = VanillaComponentResolver.instance.FOCUS_DISABLED;
    const disabledIconColor = "#FFD264";

    return (
        <div
            onMouseDown={event => onMouseDown(event)}
            style={{
                display: "flex",
                justifyContent: "space-between",
                alignItems: "center",
                width: "100%",
                minHeight: "24rem",
                cursor: isDragging ? "grabbing" : "grab"
            }}
        >
            <div style={{ display: "flex", alignItems: "center", paddingLeft: "4rem", flex: 1, minWidth: "0", overflow: "hidden" }}>
                <img
                    src={speedLimitIcon}
                    alt=""
                    onMouseEnter={() => {
                        hidePanelTooltip();
                        setIsGuideHovered(true);
                    }}
                    onMouseLeave={() => {
                        setIsGuideHovered(false);
                    }}
                    style={{
                        width: isGuideHovered ? "25rem" : "23rem",
                        height: isGuideHovered ? "25rem" : "23rem",
                        marginRight: "5rem",
                        flexShrink: 0,
                        marginLeft: "-2rem",
                        opacity: isGuideHovered ? 1 : 0.92
                    }}
                />
                <div style={{ display: "flex", alignItems: "center", flex: 1, minWidth: "0", overflow: "hidden" }} title={title} role="tablist">
                    {([
                        ["limits", speedLimitsTab],
                        ["markings", props.markingsTab],
                        ["paths", allPathsTab]
                    ] as const).map(([view, label]) => (
                        <button
                            key={view}
                            type="button"
                            role="tab"
                            aria-selected={activeView === view}
                            title={label}
                            aria-label={label}
                            onMouseDown={(event: MouseEvent) => onMouseDown(event, () => { hidePanelTooltip(); onViewChange(view); })}
                            onKeyDown={event => {
                                if (event.key === "Enter" || event.key === " ") {
                                    event.preventDefault();
                                    if (!event.repeat) { hidePanelTooltip(); onViewChange(view); }
                                }
                            }}
                            onMouseEnter={() => {
                                setHoveredTab(view);
                                if (view === "paths") showBikesTooltip();
                            }}
                            onMouseLeave={() => {
                                setHoveredTab(null);
                                if (view === "paths") hidePanelTooltip();
                            }}
                            style={{
                                color: hoveredTab === view ? "#FFFFFF" : activeView === view ? "#EFFAFF" : "#D5E7F0",
                                display: "flex",
                                alignItems: "center",
                                justifyContent: "center",
                                fontSize: hoveredTab === view ? "12.5rem" : "12rem",
                                fontWeight: activeView === view ? 700 : 550,
                                backgroundColor: hoveredTab === view ? "rgba(110, 193, 225, 0.33)" : activeView === view
                                    ? "rgba(92, 161, 192, 0.30)" : "rgba(92, 161, 192, 0.17)",
                                borderWidth: "0",
                                borderStyle: "solid",
                                position: "relative",
                                borderTopLeftRadius: "5rem",
                                borderTopRightRadius: "5rem",
                                borderBottomLeftRadius: "0",
                                borderBottomRightRadius: "0",
                                minHeight: "25rem",
                                paddingTop: "3rem",
                                paddingBottom: "4rem",
                                paddingLeft: "4rem",
                                paddingRight: "4rem",
                                marginRight: view === "paths" ? "0" : "4rem",
                                flexShrink: 1,
                                minWidth: "0",
                                maxWidth: "135rem",
                                overflow: "hidden",
                                textOverflow: "ellipsis",
                                whiteSpace: "nowrap",
                                cursor: isDragging ? "grabbing" : "pointer"
                            }}
                        >
                            {view === "paths" ? <img src={bicycleTabIcon} alt="" style={{ width: hoveredTab === view ? "24rem" : "23rem", height: hoveredTab === view ? "20rem" : "19rem", opacity: hoveredTab === view || activeView === view ? 1 : 0.82, flexShrink: 0, pointerEvents: "none" }} /> : label}
                            {activeView === view && (
                                <span style={{
                                    position: "absolute",
                                    left: "0",
                                    right: "0",
                                    bottom: "0",
                                    height: "2rem",
                                    backgroundColor: "rgba(255, 255, 255, 0.48)",
                                    pointerEvents: "none"
                                }} />
                            )}
                        </button>
                    ))}
                </div>
            </div>

            <div style={{ display: "flex", alignItems: "center", flexShrink: 0, minWidth: "80rem" }}>
                <Button
                    as="button"
                    focusKey={focusDisabled}
                    theme={{ button: "" }}
                    aria-label={markersTooltip}
                    onSelect={onToggleMarkers}
                    onMouseEnter={() => {
                        hidePanelTooltip();
                        setIsMarkersHovered(true);
                    }}
                    onMouseLeave={() => setIsMarkersHovered(false)}
                    style={{
                        position: "relative",
                        backgroundColor: speedMarkersHidden && isMarkersHovered ? "rgba(245, 188, 64, 0.18)" : isMarkersHovered ? "rgba(120, 190, 220, 0.14)" : "transparent",
                        borderWidth: "0",
                        borderStyle: "solid",
                        borderColor: "rgba(255, 255, 255, 0)",
                        borderRadius: "50%",
                        width: "26rem",
                        height: "26rem",
                        minHeight: "26rem",
                        boxSizing: "border-box",
                        display: "flex",
                        alignItems: "center",
                        justifyContent: "center",
                        cursor: "pointer",
                        paddingTop: "0",
                        paddingRight: "0",
                        paddingBottom: "0",
                        paddingLeft: "0",
                        marginRight: "1rem"
                    }}
                >
                    <span style={{
                        fontSize: isMarkersHovered ? "19rem" : "17rem",
                        fontWeight: 700,
                        lineHeight: "1",
                        color: speedMarkersHidden ? disabledIconColor : "#FFFFFF",
                        opacity: speedMarkersHidden ? 1 : isMarkersHovered ? 0.96 : 0.64,
                        pointerEvents: "none"
                    }}>№</span>
                </Button>

                <div
                    onMouseEnter={() => {
                        hidePanelTooltip();
                        setIsHelpHovered(true);
                    }}
                    onMouseLeave={() => setIsHelpHovered(false)}
                    style={{
                        backgroundColor: isHelpHovered ? "rgba(120, 190, 220, 0.14)" : "transparent",
                        borderWidth: "0",
                        borderStyle: "solid",
                        borderColor: "rgba(255, 255, 255, 0)",
                        borderRadius: "50%",
                        width: "28rem",
                        height: "28rem",
                        minHeight: "28rem",
                        boxSizing: "border-box",
                        display: "flex",
                        alignItems: "center",
                        justifyContent: "center",
                        cursor: isDragging ? "grabbing" : "grab",
                        paddingTop: "0",
                        paddingRight: "0",
                        paddingBottom: "0",
                        paddingLeft: "0",
                        marginRight: "1rem"
                    }}
                >
                    <img
                        src={advisorInfoIcon}
                        alt=""
                        style={{
                            width: isHelpHovered ? "26rem" : "24.5rem",
                            height: isHelpHovered ? "26rem" : "24.5rem",
                            opacity: isHelpHovered ? 0.96 : 0.64,
                            pointerEvents: "none"
                        }}
                    />
                </div>

                <Tooltip tooltip={closeTooltip} direction="up">
                    <Button
                        as="button"
                        focusKey={focusDisabled}
                        theme={{ button: "" }}
                        onSelect={onClose}
                        onMouseEnter={() => setIsCloseHovered(true)}
                        onMouseLeave={() => setIsCloseHovered(false)}
                        style={{
                            backgroundColor: isCloseHovered ? "rgba(255, 255, 255, 0.12)" : "transparent",
                            borderWidth: "0",
                            borderStyle: "solid",
                            width: "24rem",
                            height: "24rem",
                            minHeight: "24rem",
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "center",
                            cursor: "pointer",
                            paddingTop: "0",
                            paddingRight: "0",
                            paddingBottom: "0",
                            paddingLeft: "0",
                            lineHeight: "1",
                            borderRadius: "50%"
                        }}
                    >
                        <img
                            src="Media/Glyphs/Close.svg"
                            alt=""
                            style={{
                                width: isCloseHovered ? "14rem" : "13rem",
                                height: isCloseHovered ? "14rem" : "13rem",
                                filter: "brightness(0) invert(1)",
                                opacity: isCloseHovered ? 1 : 0.45
                            }}
                        />
                    </Button>
                </Tooltip>
            </div>
        </div>
    );
};
