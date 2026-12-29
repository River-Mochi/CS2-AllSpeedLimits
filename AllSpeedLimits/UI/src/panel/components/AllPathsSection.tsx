// <copyright file="AllPathsSection.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/panel/components/AllPathsSection.tsx
// Citywide bicycle limits for bike-only and mixed paths.

import { Button } from "../../shared/Button";
import resetIcon from "../../images/asl-reset-brass.svg";
import { numericFieldBorder } from "../../shared/mechanicalTheme";
import { Slider } from "../../slider/slider";
import type { PanelTooltipKind } from "../types";

type Props = {
    percent: number;
    savedPercent: number;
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
    const { percent, savedPercent, busy, processed, total, focusKey, text,
        wholeCityLabel, min = 30, max = 300, disabled = false,
        canApply = percent !== savedPercent, canReset = percent !== 100 || savedPercent !== 100,
        tooltipKinds = { slider: "pathSlider", apply: "pathApply", reset: "pathReset" },
        onChange, onApply, onReset, onShowTip, onHideTip } = props;
    const locked = busy || disabled;

    return (
        <div style={{
            paddingTop: "3rem",
            paddingBottom: "6rem",
            color: "rgba(235, 244, 250, 0.94)",
            fontSize: "12rem"
        }}>
            {wholeCityLabel && <div style={{ fontSize: "13rem", color: "rgba(226,236,241,0.74)", marginBottom: "10rem" }}>{wholeCityLabel}</div>}
            {text.heading && <div style={{
                display: "flex", alignItems: "center", justifyContent: "space-between",
                fontWeight: 700, fontSize: "13rem", marginBottom: "6rem"
            }}>
                <span onMouseEnter={() => onShowTip(tooltipKinds.slider)} onMouseLeave={onHideTip}
                    style={{ flex: 1, minWidth: "0" }}>{text.heading}</span>
            </div>}
            <div style={{ display: "flex", alignItems: "center", marginBottom: "8rem" }}>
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
                    width: "112rem", minWidth: "112rem", flexShrink: 0, position: "relative", top: "-4rem" }}
                    onMouseEnter={() => onShowTip(tooltipKinds.slider)} onMouseLeave={onHideTip}>
                    <Button focusKey={focusKey} variant="stepper" disabled={locked || percent <= min}
                        onSelect={() => onChange(Math.max(min, percent - 10))}
                        style={{ width: "28rem", minWidth: "28rem", height: "26rem", minHeight: "26rem", paddingLeft: "0", paddingRight: "0" }}>
                        <img src="Media/Glyphs/ThickStrokeArrowDown.svg" alt="−" style={{ width: "16rem", height: "16rem", filter: "brightness(0) invert(1)", pointerEvents: "none" }} />
                    </Button>
                    <div style={{ width: "46rem", height: "26rem", boxSizing: "border-box", display: "flex",
                        alignItems: "center", justifyContent: "center", fontWeight: 700, fontSize: "14rem",
                        backgroundColor: "rgba(5,10,14,0.42)", borderWidth: "1rem", borderStyle: "solid",
                        borderColor: numericFieldBorder, borderRadius: "3rem" }}>
                        <span>{percent}%</span>
                    </div>
                    <Button focusKey={focusKey} variant="stepper" disabled={locked || percent >= max}
                        onSelect={() => onChange(Math.min(max, percent + 10))}
                        style={{ width: "28rem", minWidth: "28rem", height: "26rem", minHeight: "26rem", paddingLeft: "0", paddingRight: "0" }}>
                        <img src="Media/Glyphs/ThickStrokeArrowUp.svg" alt="+" style={{ width: "16rem", height: "16rem", filter: "brightness(0) invert(1)", pointerEvents: "none" }} />
                    </Button>
                </div>
            </div>
            <div style={{ display: "flex", justifyContent: "flex-end" }}>
                <div style={{ display: "flex", alignItems: "center", minWidth: "112rem", justifyContent: "flex-end" }}>
                    <div onMouseEnter={() => onShowTip(tooltipKinds.apply)} onMouseLeave={onHideTip} style={{ marginRight: "6rem" }}>
                        <Button focusKey={focusKey} variant="apply" disabled={busy || !canApply}
                            onSelect={onApply} style={{ minWidth: "53rem", height: "26rem", minHeight: "26rem", paddingLeft: "5rem", paddingRight: "5rem" }}>
                            {text.apply}
                        </Button>
                    </div>
                    <div onMouseEnter={() => onShowTip(tooltipKinds.reset)} onMouseLeave={onHideTip}>
                        <Button focusKey={focusKey} variant="metalReset" title={text.reset} disabled={busy || !canReset}
                            onSelect={onReset} style={{ width: "28rem", minWidth: "28rem", height: "26rem", minHeight: "26rem", paddingLeft: "5rem", paddingRight: "5rem" }}>
                            <img src={resetIcon} alt={text.reset} style={{ width: "18rem", height: "18rem", transform: "scaleX(-1)", pointerEvents: "none" }} />
                        </Button>
                    </div>
                </div>
            </div>
            <div style={{ marginTop: "6rem", fontSize: "11rem", lineHeight: "1.3",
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
