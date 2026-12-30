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
import speedLimitIcon from "../../images/icon-speedlimit30-brass.svg";
import { brass } from "../../shared/mechanicalTheme";
import closeBrassIcon from "../../images/asl-close-brass.svg";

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
    isMarkersHovered: boolean;
    setIsCloseHovered: Dispatch<SetStateAction<boolean>>;
    setIsGuideHovered: Dispatch<SetStateAction<boolean>>;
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
        isMarkersHovered,
        setIsCloseHovered,
        setIsGuideHovered,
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
                minHeight: "32rem",
                cursor: isDragging ? "grabbing" : "grab"
            }}
        >
            <div style={{ display: "flex", alignItems: "center", paddingLeft: "4rem", flex: 1, minWidth: "0", overflow: "hidden" }}>
                <div
                    onMouseEnter={() => { hidePanelTooltip(); setIsGuideHovered(true); }}
                    onMouseLeave={() => setIsGuideHovered(false)}
                    style={{ width: "27rem", height: "27rem", marginRight: "5rem", flexShrink: 0,
                        display: "flex", alignItems: "center", justifyContent: "center" }}
                >
                    <img src={speedLimitIcon} alt="" style={{ width: "27rem", height: "27rem", opacity: 0.84, pointerEvents: "none" }} />
                </div>
                <div style={{ display: "flex", alignItems: "flex-end", height: "32rem", flex: 1, minWidth: "0", overflow: "hidden" }} title={title} role="tablist">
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
                                color: hoveredTab === view || activeView === view ? brass.bright : "rgba(216,195,151,0.74)",
                                display: "flex",
                                alignItems: "center",
                                justifyContent: "center",
                                fontSize: "12rem",
                                fontWeight: activeView === view ? 700 : 550,
                                backgroundColor: hoveredTab === view ? "rgba(162, 132, 78, 0.22)" : activeView === view
                                    ? "rgba(162, 132, 78, 0.15)" : "rgba(80, 98, 107, 0.15)",
                                borderTopWidth: "1rem",
                                borderTopStyle: "solid",
                                borderTopColor: activeView === view || hoveredTab === view ? brass.lightEdge : "rgba(193,168,121,0.36)",
                                position: "relative",
                                borderTopLeftRadius: "5rem",
                                borderTopRightRadius: "5rem",
                                borderBottomLeftRadius: "0",
                                borderBottomRightRadius: "0",
                                height: "28rem",
                                minHeight: "28rem",
                                boxSizing: "border-box",
                                paddingTop: "2rem",
                                paddingBottom: "2rem",
                                paddingLeft: "6rem",
                                paddingRight: "6rem",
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
                            {view === "paths" ? <svg viewBox="0 0 32 32" aria-hidden="true" style={{ width: "27rem", height: "23rem", opacity: hoveredTab === view || activeView === view ? 1 : 0.70, flexShrink: 0, pointerEvents: "none" }}>
                                <g fill="none" stroke={hoveredTab === view ? "#F0D9AB" : "#D8C397"} strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round">
                                    <circle cx="7.5" cy="21" r="5" />
                                    <circle cx="24.5" cy="21" r="5" />
                                    <path d="M7.5 21 12 12 21 12 15 21Z M15 21 10.5 8 M24.5 21 20 7H24 M8 8h5" />
                                </g>
                            </svg> : label}
                            {activeView === view && (
                                <span style={{
                                    position: "absolute",
                                    left: "0",
                                    right: "0",
                                    bottom: "0",
                                    height: "2rem",
                                    backgroundColor: "#64B9C6",
                                    pointerEvents: "none"
                                }} />
                            )}
                        </button>
                    ))}
                </div>
            </div>

            <div style={{ display: "flex", alignItems: "center", flexShrink: 0, minWidth: "58rem" }}>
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
                        backgroundColor: speedMarkersHidden ? "rgba(245, 188, 64, 0.18)" : isMarkersHovered ? "rgba(120, 190, 220, 0.14)" : "transparent",
                        borderWidth: "0",
                        borderStyle: "solid",
                        borderColor: "rgba(255, 255, 255, 0)",
                        borderRadius: "50%",
                        width: "30rem",
                        height: "30rem",
                        minHeight: "30rem",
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
                        fontSize: "17rem",
                        fontWeight: 700,
                        lineHeight: "1",
                        color: speedMarkersHidden ? disabledIconColor : brass.text,
                        opacity: speedMarkersHidden ? 1 : isMarkersHovered ? 0.96 : 0.64,
                        pointerEvents: "none"
                    }}>№</span>
                </Button>

                <Tooltip tooltip={closeTooltip} direction="up">
                    <Button
                        as="button"
                        focusKey={focusDisabled}
                        theme={{ button: "" }}
                        onSelect={onClose}
                        onMouseEnter={() => setIsCloseHovered(true)}
                        onMouseLeave={() => setIsCloseHovered(false)}
                        style={{
                            backgroundColor: isCloseHovered ? "rgba(216,195,151,0.22)" : "rgba(216,195,151,0.09)",
                            borderWidth: "0",
                            borderStyle: "solid",
                            width: "26rem",
                            height: "26rem",
                            minHeight: "26rem",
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
                            src={closeBrassIcon}
                            alt=""
                            style={{
                                width: "13rem",
                                height: "13rem",
                                opacity: isCloseHovered ? 0.96 : 0.64,
                                pointerEvents: "none"
                            }}
                        />
                    </Button>
                </Tooltip>
            </div>
        </div>
    );
};
