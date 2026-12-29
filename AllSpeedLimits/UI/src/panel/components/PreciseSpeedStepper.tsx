// <copyright file="PreciseSpeedStepper.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/panel/components/PreciseSpeedStepper.tsx
// Purpose: Compact up/down stepper beside the slider for precise speed changes.

import { Button } from "cs2/ui";
import { memo, useState } from "react";
import { raisedStepperSurface } from "../../shared/mechanicalTheme";
import { SPEED_STEPPER_WIDTH_REM, SPEED_STEPPER_BUTTON_WIDTH_REM, SPEED_STEPPER_NUMBER_WIDTH_REM } from "../constants";
import { VanillaComponentResolver } from "../../utils/vanilla/VanillaComponentResolver";

type PreciseSpeedStepperProps = {
    displaySpeed: number;
    valueSuffix?: string;
    locked?: boolean;
    sliderMin: number;
    sliderMax: number;
    decreaseTitle?: string;
    increaseTitle?: string;
    groupTitle?: string;
    onStep: (direction: number) => void;
    onStepHoldStart: (direction: number) => void;
    onStepHoldStop: () => void;
    onStepClickFallback: (direction: number, disabled: boolean) => void;
    preciseStepMouseDownRef: { current: boolean };
};

export const PreciseSpeedStepper = memo((props: PreciseSpeedStepperProps) => {
    const {
        displaySpeed,
        valueSuffix = "",
        locked = false,
        sliderMin,
        sliderMax,
        decreaseTitle,
        increaseTitle,
        groupTitle,
        onStep,
        onStepHoldStart,
        onStepHoldStop,
        onStepClickFallback,
        preciseStepMouseDownRef
    } = props;

    const controlHeight = "26rem";
    const [hoveredDirection, setHoveredDirection] = useState<number | null>(null);
    const focusDisabled = VanillaComponentResolver.instance.FOCUS_DISABLED;

    const renderSpeedStepButton = (direction: number, label: string | undefined) => {
        const icon = direction < 0 ? "ThickStrokeArrowDown.svg" : "ThickStrokeArrowUp.svg";
        const disabled = locked || (direction < 0
            ? displaySpeed <= sliderMin + 0.01
            : displaySpeed >= sliderMax - 0.01);
        const hovered = !disabled && hoveredDirection === direction;

        return (
            <Button
                as="button"
                focusKey={focusDisabled}
                theme={{ button: "" }}
                onMouseEnter={() => {
                    if (!disabled) {
                        setHoveredDirection(direction);
                    }
                }}
                onMouseDown={event => {
                    if (disabled) {
                        return;
                    }

                    preciseStepMouseDownRef.current = true;
                    event.preventDefault();
                    onStepHoldStart(direction);
                }}
                onMouseUp={onStepHoldStop}
                onMouseLeave={() => {
                    setHoveredDirection(null);
                    preciseStepMouseDownRef.current = false;
                    onStepHoldStop();
                }}
                onSelect={() => onStepClickFallback(direction, disabled)}
                onKeyDown={event => {
                    if (!disabled && (event.key === "Enter" || event.key === " ")) {
                        event.preventDefault();
                        onStep(direction);
                    }
                }}
                title={label}
                disabled={disabled}
                style={{
                    width: `${SPEED_STEPPER_BUTTON_WIDTH_REM}rem`,
                    minWidth: `${SPEED_STEPPER_BUTTON_WIDTH_REM}rem`,
                    maxWidth: `${SPEED_STEPPER_BUTTON_WIDTH_REM}rem`,
                    flexGrow: 0,
                    flexShrink: 0,
                    boxSizing: "border-box",
                    height: controlHeight,
                    minHeight: controlHeight,
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    ...raisedStepperSurface(disabled, hovered),
                    borderRadius: "4rem",
                    cursor: disabled ? "default" : "pointer",
                    paddingTop: "0",
                    paddingRight: "0",
                    paddingBottom: "0",
                    paddingLeft: "0",
                    opacity: 1
                }}
            >
                <img
                    src={`Media/Glyphs/${icon}`}
                    alt=""
                    style={{
                        width: "16rem",
                        height: "16rem",
                        filter: "brightness(0) invert(1)",
                        opacity: disabled ? 0.40 : hovered ? 0.96 : 0.76
                    }}
                />
            </Button>
        );
    };

    return (
        <div
            title={groupTitle}
            style={{
                width: `${SPEED_STEPPER_WIDTH_REM}rem`,
                minWidth: `${SPEED_STEPPER_WIDTH_REM}rem`,
                maxWidth: `${SPEED_STEPPER_WIDTH_REM}rem`,
                flexGrow: 0,
                flexShrink: 0,
                boxSizing: "border-box",
                backgroundColor: "rgba(38,55,65,0.55)",
                borderRadius: "4rem",
                marginLeft: "0",
                display: "flex",
                flexDirection: "row",
                alignItems: "center",
                justifyContent: "flex-start"
            }}
        >
            {renderSpeedStepButton(-1, decreaseTitle)}
            <div
                style={{
                    // Cohtml can resolve a flexible value field to its minimum width.
                    // Pin all three segments to the same dimensions as the action row.
                    width: `${SPEED_STEPPER_NUMBER_WIDTH_REM}rem`,
                    minWidth: `${SPEED_STEPPER_NUMBER_WIDTH_REM}rem`,
                    maxWidth: `${SPEED_STEPPER_NUMBER_WIDTH_REM}rem`,
                    flexGrow: 0,
                    flexShrink: 0,
                    boxSizing: "border-box",
                    height: controlHeight,
                    minHeight: controlHeight,
                    backgroundColor: "transparent",
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    whiteSpace: "nowrap",
                    color: "#fff",
                    fontSize: "13rem",
                    fontWeight: "bold",
                    lineHeight: "1",
                    textAlign: "center"
                }}
            >
                {`${Math.round(displaySpeed)}${valueSuffix}`}
            </div>
            {renderSpeedStepButton(1, increaseTitle)}
        </div>
    );
});
