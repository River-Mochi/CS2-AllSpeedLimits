// <copyright file="MainSpeedSection.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/panel/components/MainSpeedSection.tsx
// Purpose: Custom speed slider and stepper above adjacent Apply / Reset actions.
// Presets auto-apply; the custom slider and stepper require Apply.

import { useState } from "react";
import type { ReactNode } from "react";
import { Button } from "../../shared/Button";
import { Slider } from "../../slider/slider";
import { SPEED_STEPPER_WIDTH_REM, SPEED_STEPPER_BUTTON_WIDTH_REM, SPEED_ACTION_GAP_REM, SPEED_APPLY_WIDTH_REM } from "../constants";
// Game's own reset-arrow icon. Its arrow curls clockwise as-shipped; mirrored horizontally below
// (scaleX(-1)) so it reads as counter-clockwise, the more common "revert/reset" convention.
import resetIcon from "../../images/asl-reset-brass.svg";

type MainSpeedSectionProps = {
    focusKey: unknown;
    resetTitle?: string;
    applyButtonText: string;
    sliderMin: number;
    sliderMax: number;
    sliderStep: number;
    sliderValue: number;
    unitLabel: string;
    hasSelection: boolean;
    isApplying: boolean;
    isResetting: boolean;
    stepper: ReactNode;
    onApplyMouseEnter?: () => void;
    onResetMouseEnter?: () => void;
    onControlMouseLeave?: () => void;
    onSliderChange: (value: number) => void;
    onApply: () => void;
    onReset: () => void;
};

export const MainSpeedSection = (props: MainSpeedSectionProps) => {
    const {
        focusKey,
        resetTitle,
        applyButtonText,
        sliderMin,
        sliderMax,
        sliderStep,
        sliderValue,
        unitLabel,
        hasSelection,
        isApplying,
        isResetting,
        stepper,
        onApplyMouseEnter,
        onResetMouseEnter,
        onControlMouseLeave,
        onSliderChange,
        onApply,
        onReset
    } = props;

    const [resetHovered, setResetHovered] = useState(false);
    const controlHeight = "26rem";
    const resetWidthRem = SPEED_STEPPER_BUTTON_WIDTH_REM;
    const controlGapRem = SPEED_ACTION_GAP_REM;
    const applyWidthRem = SPEED_APPLY_WIDTH_REM;

    return (
        <div style={{ marginBottom: "8rem" }}>
            {/* Row 1: slider with min/max labels and precise stepper. */}
            <div style={{ display: "flex", alignItems: "center", width: "100%", marginBottom: "8rem" }}>
                <div style={{ flex: 1, minWidth: "0", marginRight: "8rem" }}>
                    <Slider
                        start={sliderMin}
                        end={sliderMax}
                        step={sliderStep}
                        value={sliderValue}
                        onChange={onSliderChange}
                    />
                    <div style={{
                        display: "flex",
                        justifyContent: "space-between",
                        fontSize: "11rem",
                        color: "rgba(255, 255, 255, 0.78)",
                        marginTop: "3rem"
                    }}>
                        <span>{sliderMin} {unitLabel}</span>
                        <span>{sliderMax} {unitLabel}</span>
                    </div>
                </div>
                <div style={{ display: "flex", alignItems: "center", width: `${SPEED_STEPPER_WIDTH_REM}rem`, minWidth: `${SPEED_STEPPER_WIDTH_REM}rem`, maxWidth: `${SPEED_STEPPER_WIDTH_REM}rem`, flexShrink: 0 }}>
                    {stepper}

                </div>
            </div>
            {/* Row 2: Apply and Reset are adjacent, away from the stepper. */}
            <div style={{ display: "flex", justifyContent: "flex-end", width: "100%" }}>
                <div style={{ display: "flex", width: `${SPEED_STEPPER_WIDTH_REM}rem`, minWidth: `${SPEED_STEPPER_WIDTH_REM}rem`, maxWidth: `${SPEED_STEPPER_WIDTH_REM}rem`, flexShrink: 0 }}>
                    <Button
                        focusKey={focusKey}
                        variant="apply"
                        selected={isApplying}
                        disabled={!hasSelection || isApplying}
                        onSelect={onApply}
                        onMouseEnter={onApplyMouseEnter}
                        onMouseLeave={onControlMouseLeave}
                        style={{
                            width: `${applyWidthRem}rem`,
                            minWidth: `${applyWidthRem}rem`,
                            maxWidth: `${applyWidthRem}rem`,
                            flexShrink: 0,
                            minHeight: controlHeight,
                            height: controlHeight,
                            boxSizing: "border-box",
                            paddingTop: "0",
                            paddingRight: "0",
                            paddingBottom: "0",
                            paddingLeft: "0",
                            fontSize: "15rem",
                            fontWeight: 800
                        }}
                    >
                        {applyButtonText}
                    </Button>
                    <Button
                        focusKey={focusKey}
                        selected={isResetting}
                        disabled={!hasSelection || isResetting}
                        onSelect={onReset}
                        variant="metalReset"
                        title={resetTitle}
                        onMouseEnter={() => { setResetHovered(true); onResetMouseEnter?.(); }}
                        onMouseLeave={() => { setResetHovered(false); onControlMouseLeave?.(); }}
                        style={{
                            width: `${resetWidthRem}rem`,
                            minWidth: `${resetWidthRem}rem`,
                            maxWidth: `${resetWidthRem}rem`,
                            flexShrink: 0,
                            minHeight: controlHeight,
                            height: controlHeight,
                            marginLeft: `${controlGapRem}rem`,
                            boxSizing: "border-box",
                            paddingTop: "0",
                            paddingRight: "0",
                            paddingBottom: "0",
                            paddingLeft: "0",
                            overflow: "visible"
                        }}
                    >
                        {isResetting ? (
                            <span style={{ fontSize: "15rem", fontWeight: "bold", color: "#FFF0CF" }}>✓</span>
                        ) : (
                            <img
                                src={resetIcon}
                                alt=""
                                style={{
                                    width: "18rem",
                                    height: "18rem",
                                    transform: resetHovered ? "scaleX(-1) scale(1.14)" : "scaleX(-1) scale(1)",
                                    transformOrigin: "50% 50%",
                                    transitionProperty: "transform",
                                    transitionDuration: "120ms",
                                    transitionTimingFunction: "ease-out",
                                    pointerEvents: "none"
                                }}
                            />
                        )}
                    </Button>
                </div>
            </div>
        </div>
    );
};
