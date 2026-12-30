// <copyright file="SpeedToolHint.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/entry/SpeedToolHint.tsx
// Purpose: Simple start panel shown before a network segment is selected.

import { Tooltip } from "cs2/ui";
import type { MouseEvent } from "react";
import { useLayoutEffect, useState } from "react";
import { VanillaComponentResolver } from "../utils/vanilla/VanillaComponentResolver";
import { useText } from "../shared/localization";
import { SELECTION_COUNTER, SetToolActive, TOOL_ACTIVE, OPEN_ALL_PATHS, MAIN_PANEL_OPEN, HINT_PANEL_X, HINT_PANEL_Y, PANEL_BUTTON_LOCATION, SaveHintPanelPosition } from "../shared/bindings";
import { useSafeBinding } from "../shared/useSafeBinding";
import { CompactInvisibleNetworkButton } from "../panel/components/SelectionFilterControls";
import { shouldIgnorePanelDragTarget, useHintPanelPosition } from "../shared/useSharedPanelPosition";
import dragGripIcon from "../images/asl-hint-drag-grip.svg";
import dragGripActiveIcon from "../images/asl-hint-drag-grip-active.svg";

export const SpeedToolHint = () => {
    const TEXT = useText().inCity;
    const toolActive = useSafeBinding(TOOL_ACTIVE, false);
    const selectionCounter = useSafeBinding(SELECTION_COUNTER, 0);
    const allPathsOpen = useSafeBinding(OPEN_ALL_PATHS, false);
    const mainPanelOpen = useSafeBinding(MAIN_PANEL_OPEN, false);

    // Only show when tool is active but no selection has been made yet
    const shouldShow = toolActive && selectionCounter === 0 && !allPathsOpen && !mainPanelOpen;

    const launcherLocation = useSafeBinding<number>(PANEL_BUTTON_LOCATION, 1);
    const savedX = useSafeBinding(HINT_PANEL_X, -1);
    const savedY = useSafeBinding(HINT_PANEL_Y, -1);
    const { panelRef, position, isDragging, startDragging, moveTo } = useHintPanelPosition(
        { x: savedX, y: savedY }, next => SaveHintPanelPosition(next.x, next.y)
    );
    const [isCloseHovered, setIsCloseHovered] = useState(false);
    const [isGripHovered, setIsGripHovered] = useState(false);
    // Only automatically position a hint that the player has never dragged.
    // Measure the actual panel width so translated text and UI scale stay on-screen.
    useLayoutEffect(() => {
        if (!shouldShow) {
            setIsGripHovered(false);
            return;
        }
        const panel = panelRef.current?.getBoundingClientRect();
        if (panel === undefined) return;

        const margin = 10;
        const maxX = Math.max(margin, window.innerWidth - panel.width - margin);
        const maxY = Math.max(0, window.innerHeight - panel.height - margin);

        if (savedX >= 0 && savedY >= 0) {
            moveTo({
                x: Math.min(Math.max(margin, savedX), maxX),
                y: Math.min(Math.max(0, savedY), maxY)
            });
            return;
        }

        const toolbar = document.querySelector('[data-asl-toolbar-icon="true"]')?.getBoundingClientRect();
        const leftCorner = launcherLocation === 0;
        // UMM-only uses the upper right rather than covering the bottom-right menu.
        const x = leftCorner ? margin : (toolbar?.right ?? window.innerWidth - margin) - panel.width;
        const y = toolbar === undefined ? 100 : Math.max(100, toolbar.bottom + 12);
        moveTo({
            x: Math.min(Math.max(margin, x), maxX),
            y: Math.min(Math.max(0, y), maxY)
        });
    }, [shouldShow, launcherLocation, savedX, savedY]);

    const handleClose = () => {
        SetToolActive(false);
    };

    const handleMouseDown = (event: MouseEvent) => {
        if (event.button !== 0 || shouldIgnorePanelDragTarget(event.target)) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        startDragging(event.clientX, event.clientY);
    };

    if (!shouldShow) return null;

    const resolver = VanillaComponentResolver.instance;
    const Panel = resolver.Panel;
    const PanelTheme = resolver.panelTheme;

    const [firstGuideLine, ...otherGuideLines] = TEXT.hint.guide.split("\n");
    const guideLines = [firstGuideLine, TEXT.hint.drag, ...otherGuideLines];
    const instructions = (
        <div style={{
            paddingTop: "10rem",
            paddingRight: "8rem",
            paddingBottom: "9rem",
            paddingLeft: "8rem",
            textAlign: "center"
        }}>
            <div style={{
                paddingLeft: "0",
                paddingRight: "63rem",
                textAlign: "left",
                fontSize: "18rem",
                fontWeight: 700,
                color: "#BCE9FF",
                lineHeight: "1.2"
            }}>
                {TEXT.hint.instruction}
            </div>
            <div style={{
                marginTop: "4rem",
                paddingRight: "18rem",
                paddingLeft: "18rem",
                fontSize: "14rem",
                color: "rgba(226, 236, 241, 0.90)",
                lineHeight: "1.3"
            }}>
                {TEXT.hint.alternatives}
            </div>
        </div>
    );

    return (
        <div
            ref={panelRef}
            aria-label={TEXT.hint.title}
            data-asl-marker-tooltip-block="true"
            style={{
                position: "absolute",
                left: `${position.x}px`,
                top: `${position.y}px`,
                width: "auto",
                minWidth: "295rem",
                maxWidth: "365rem",
                pointerEvents: "auto"
            }}
        >
            <Panel className={PanelTheme.panel}>
                <div
                    onMouseDown={handleMouseDown}
                    style={{
                        position: "relative",
                        cursor: isDragging ? "grabbing" : "grab"
                    }}
                >
                    <Tooltip
                        disabled={isDragging}
                        direction="up"
                        tooltip={
                            <div>
                                {guideLines.map((line, index) => (
                                    <div key={index}>{`▪ ${line}`}</div>
                                ))}
                            </div>
                        }
                    >
                        {instructions}
                    </Tooltip>
                    <div style={{ position: "absolute", right: "32rem", top: "7rem" }}>
                        <CompactInvisibleNetworkButton
                            text={TEXT.panel.showInvisible}
                            tooltip={!isDragging ? TEXT.tooltips.showInvisible : undefined}
                        />
                    </div>
                    <div
                        onMouseEnter={() => setIsGripHovered(true)}
                        onMouseLeave={() => setIsGripHovered(false)}
                        style={{
                            position: "absolute",
                            right: "3rem",
                            bottom: "1rem",
                            width: "24rem",
                            height: "16rem",
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "center",
                            cursor: isDragging ? "grabbing" : "grab"
                        }}
                    >
                        <img
                            src={isDragging || isGripHovered ? dragGripActiveIcon : dragGripIcon}
                            alt=""
                            aria-hidden="true"
                            style={{
                                width: "18rem",
                                height: "10rem",
                                opacity: isDragging || isGripHovered ? 1 : 0.7,
                                pointerEvents: "none"
                            }}
                        />
                    </div>
                    <button
                        onClick={handleClose}
                        onMouseDown={event => event.stopPropagation()}
                        onMouseEnter={() => setIsCloseHovered(true)}
                        onMouseLeave={() => setIsCloseHovered(false)}
                        aria-label={TEXT.buttons.close}
                        title={TEXT.buttons.close}
                        style={{
                            position: "absolute",
                            top: "6rem",
                            right: "4rem",
                            backgroundColor: isCloseHovered ? "rgba(255, 255, 255, 0.12)" : "transparent",
                            borderWidth: "0",
                            borderStyle: "solid",
                            width: "24rem",
                            height: "24rem",
                            cursor: "pointer",
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "center",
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
                                width: isCloseHovered ? "14rem" : "12rem",
                                height: isCloseHovered ? "14rem" : "12rem",
                                filter: "brightness(0) invert(1)",
                                opacity: isCloseHovered ? 1 : 0.84,
                                pointerEvents: "none"
                            }}
                        />
                    </button>
                </div>
            </Panel>
        </div>
    );
};
