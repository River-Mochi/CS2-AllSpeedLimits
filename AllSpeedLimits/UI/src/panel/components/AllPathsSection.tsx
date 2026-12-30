// <copyright file="AllPathsSection.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/panel/components/AllPathsSection.tsx
// Citywide bicycle limits for bike-only and mixed paths.

import { useCallback, useEffect, useRef, useState } from "react";
import { Button } from "../../shared/Button";
import { PreciseSpeedStepper } from "./PreciseSpeedStepper";
import { PRECISE_STEP_HOLD_DELAY_MS, PRECISE_STEP_REPEAT_MS, SPEED_STEPPER_WIDTH_REM, SPEED_STEPPER_BUTTON_WIDTH_REM, SPEED_ACTION_GAP_REM, SPEED_APPLY_WIDTH_REM } from "../constants";
import resetIcon from "../../images/asl-reset-brass.svg";
import { Slider } from "../../slider/slider";
import type { PanelTooltipKind } from "../types";

type Props = {
    percent: number;
    savedPercent: number;
    savedEnabled?: boolean;
    appliedLabel: string;
    busy: boolean;
    processed: number;
    total: number;
    focusKey: unknown;
    text: {
        heading?: string;
        description: string;
        apply: string;
        reset: string;
        working: string;
    };
    wholeCityLabel?: string;
    min?: number;
    max?: number;
    disabled?: boolean;
    canApply?: boolean;
    canReset?: boolean;
    tooltipKinds?: { slider: PanelTooltipKind; apply: PanelTooltipKind; reset: PanelTooltipKind };
    onChange: (percent: number) => void;
    onApply: () => void;
    onReset: () => void;
    onShowTip: (kind: PanelTooltipKind) => void;
    onHideTip: () => void;
};

export const AllPathsSection = (props: Props) => {
    const { percent, savedPercent, savedEnabled, appliedLabel, busy, processed, total, focusKey, text,
        wholeCityLabel, min = 30, max = 300, disabled = false,
        canApply = percent !== savedPercent, canReset = percent !== 100 || savedPercent !== 100,
        tooltipKinds = { slider: "pathSlider", apply: "pathApply", reset: "pathReset" },
        onChange, onApply, onReset, onShowTip, onHideTip } = props;
    const locked = busy || disabled;
    const valueRef = useRef(percent);
    valueRef.current = percent;
    const mouseDownRef = useRef(false);
    const holdDelayRef = useRef<number | null>(null);
    const repeatRef = useRef<number | null>(null);

    const stopHold = useCallback(() => {
        if (holdDelayRef.current !== null) {
            window.clearTimeout(holdDelayRef.current);
            holdDelayRef.current = null;
        }
        if (repeatRef.current !== null) {
            window.clearInterval(repeatRef.current);
            repeatRef.current = null;
        }
    }, []);

    const stepPercent = (direction: number): boolean => {
        if (locked) return false;
        const next = Math.max(min, Math.min(max, valueRef.current + direction * 10));
        if (next !== valueRef.current) {
            valueRef.current = next;
            onChange(next);
        }
        return direction < 0 ? next > min : next < max;
    };

    const startHold = (direction: number) => {
        stopHold();
        if (!stepPercent(direction)) return;
        holdDelayRef.current = window.setTimeout(() => {
            holdDelayRef.current = null;
            repeatRef.current = window.setInterval(() => {
                if (!stepPercent(direction)) stopHold();
            }, PRECISE_STEP_REPEAT_MS);
        }, PRECISE_STEP_HOLD_DELAY_MS);
    };

    const clickFallback = (direction: number, stepDisabled: boolean) => {
        if (mouseDownRef.current) {
            mouseDownRef.current = false;
            return;
        }
        if (!stepDisabled) stepPercent(direction);
    };

    useEffect(() => {
        const onRelease = () => stopHold();
        const onBlur = () => { mouseDownRef.current = false; stopHold(); };
        document.addEventListener("mouseup", onRelease);
        window.addEventListener("blur", onBlur);
        return () => {
            stopHold();
            document.removeEventListener("mouseup", onRelease);
            window.removeEventListener("blur", onBlur);
        };
    }, [stopHold]);

    useEffect(() => {
        if (locked) {
            mouseDownRef.current = false;
            stopHold();
        }
    }, [locked, stopHold]);

    // Confirm a saved setting (and completed citywide refresh), not just the UI click.
    const [feedback, setFeedback] = useState<{ kind: "apply" | "reset"; percent: number; enabled?: boolean } | null>(null);
    const confirmed = feedback !== null && !busy && feedback.percent === savedPercent &&
        (feedback.enabled === undefined || feedback.enabled === savedEnabled);
    const applied = !disabled && confirmed && feedback?.kind === "apply";
    const reset = confirmed && feedback?.kind === "reset";
    useEffect(() => {
        if (disabled && feedback?.kind === "apply") {
            setFeedback(null);
            return;
        }
        if (feedback === null || busy) return;
        // Drop unacknowledged requests rather than showing stale feedback later.
        const timeout = window.setTimeout(() => setFeedback(null), confirmed ? 500 : 2000);
        return () => window.clearTimeout(timeout);
    }, [confirmed, feedback, busy, disabled]);

    const handleApply = () => {
        if (locked || !canApply || applied) return;
        stopHold();
        setFeedback({ kind: "apply", percent, enabled: savedEnabled });
        onApply();
    };

    const handleReset = () => {
        stopHold();
        setFeedback({ kind: "reset", percent: 100, enabled: savedEnabled });
        onReset();
    };

    return (
        <div style={{
            paddingTop: "3rem",
            paddingBottom: "6rem",
            color: "rgba(235, 244, 250, 0.94)",
            fontSize: "12rem"
        }}>
            {wholeCityLabel && <div style={{ fontSize: "14rem", color: "rgba(226,236,241,0.74)", marginBottom: "10rem" }}>{wholeCityLabel}</div>}
            {text.heading && <div style={{
                display: "flex", alignItems: "center", justifyContent: "space-between",
                fontWeight: 700, fontSize: "14rem", marginBottom: "6rem"
            }}>
                <span onMouseEnter={() => onShowTip(tooltipKinds.slider)} onMouseLeave={onHideTip}
                    style={{ flex: 1, minWidth: "0" }}>{text.heading}</span>
            </div>}
            <div style={{ display: "flex", alignItems: "center", width: "100%", marginBottom: "8rem" }}>
                <div style={{ flex: 1, minWidth: "0", marginRight: "8rem" }}
                    onMouseEnter={() => onShowTip(tooltipKinds.slider)} onMouseLeave={onHideTip}>
                    <Slider start={min} end={max} step={10} value={percent} disabled={locked}
                        onChange={(value: number) => { if (!locked) onChange(value); }} />
                    <div style={{ display: "flex", justifyContent: "space-between", fontSize: "11rem",
                        color: "rgba(255,255,255,0.78)", marginTop: "3rem" }}>
                        <span>{min}%</span><span>{max}%</span>
                    </div>
                </div>
                <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between",
                    width: `${SPEED_STEPPER_WIDTH_REM}rem`, minWidth: `${SPEED_STEPPER_WIDTH_REM}rem`, maxWidth: `${SPEED_STEPPER_WIDTH_REM}rem`, flexShrink: 0, position: "relative", top: "-4rem" }}
                    onMouseEnter={() => onShowTip(tooltipKinds.slider)} onMouseLeave={onHideTip}>
                    <PreciseSpeedStepper
                        displaySpeed={percent}
                        valueSuffix="%"
                        sliderMin={min}
                        sliderMax={max}
                        locked={locked}
                        onStep={stepPercent}
                        onStepHoldStart={startHold}
                        onStepHoldStop={stopHold}
                        onStepClickFallback={clickFallback}
                        preciseStepMouseDownRef={mouseDownRef}
                    />
                </div>
            </div>
            <div style={{ display: "flex", justifyContent: "flex-end", width: "100%" }}>
                <div style={{ display: "flex", alignItems: "center", width: `${SPEED_STEPPER_WIDTH_REM}rem`, minWidth: `${SPEED_STEPPER_WIDTH_REM}rem`, maxWidth: `${SPEED_STEPPER_WIDTH_REM}rem`, flexShrink: 0 }}>
                    <div onMouseEnter={() => onShowTip(tooltipKinds.apply)} onMouseLeave={onHideTip} style={{ width: `${SPEED_APPLY_WIDTH_REM}rem`, minWidth: `${SPEED_APPLY_WIDTH_REM}rem`, flexShrink: 0, marginRight: `${SPEED_ACTION_GAP_REM}rem` }}>
                        <Button focusKey={focusKey} variant="apply" selected={applied} disabled={locked || !canApply || applied}
                            onSelect={handleApply} style={{ boxSizing: "border-box", width: `${SPEED_APPLY_WIDTH_REM}rem`, minWidth: `${SPEED_APPLY_WIDTH_REM}rem`, maxWidth: `${SPEED_APPLY_WIDTH_REM}rem`, flexShrink: 0, height: "26rem", minHeight: "26rem", paddingLeft: "2rem", paddingRight: "2rem", fontSize: applied ? "12rem" : "14rem", ...(applied ? { opacity: 1 } : {}) }}>
                            {applied ? appliedLabel : text.apply}
                        </Button>
                    </div>
                    <div onMouseEnter={() => onShowTip(tooltipKinds.reset)} onMouseLeave={onHideTip} style={{ width: `${SPEED_STEPPER_BUTTON_WIDTH_REM}rem`, minWidth: `${SPEED_STEPPER_BUTTON_WIDTH_REM}rem`, flexShrink: 0 }}>
                        <Button focusKey={focusKey} variant="metalReset" title={text.reset} selected={reset} disabled={busy || !canReset || reset}
                            onSelect={handleReset} style={{ boxSizing: "border-box", width: `${SPEED_STEPPER_BUTTON_WIDTH_REM}rem`, minWidth: `${SPEED_STEPPER_BUTTON_WIDTH_REM}rem`, maxWidth: `${SPEED_STEPPER_BUTTON_WIDTH_REM}rem`, flexShrink: 0, height: "26rem", minHeight: "26rem", paddingLeft: "3rem", paddingRight: "3rem", ...(reset ? { opacity: 1 } : {}) }}>
                            {reset ? <span style={{ fontSize: "15rem", color: "#FFF0CF" }}>✓</span> : <img src={resetIcon} alt={text.reset} style={{ width: "18rem", height: "18rem", transform: "scaleX(-1)", pointerEvents: "none" }} />}
                        </Button>
                    </div>
                </div>
            </div>
            <div style={{ marginTop: "6rem", fontSize: "12rem", lineHeight: "1.3",
                color: "rgba(226,236,241,0.78)" }}>
                {text.description}
            </div>
            {busy && (
                <div style={{ fontSize: "11rem", marginTop: "9rem", opacity: 0.84 }}>
                    {text.working} {total > 0 ? `${processed}/${total}` : ""}
                </div>
            )}
        </div>
    );
};
