// <copyright file="ManualRoadsidePanel.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/panel/components/ManualRoadsidePanel.tsx
// Purpose: Native-themed Manual Roadside category selector and mouse instructions.

import { Button } from "cs2/ui";
import type { CSSProperties } from "react";
import {
    ROADSIDE_RESET,
    ROADSIDE_CATEGORY,
    ROADSIDE_TOOL_ACTIVE,
    SetRoadsideCategory,
    SetRoadsideReset,
    SetRoadsideManual
} from "../../shared/bindings";
import { useSafeBinding } from "../../shared/useSafeBinding";
import { useText } from "../../shared/localization";
import type { PanelTooltipKind } from "../types";

type TipHandlers = {
    onShowTip: (kind: PanelTooltipKind) => void;
    onHideTip: () => void;
};

// Let the vanilla Button theme supply colors and selected styling for EUT compatibility.
const segmentStyle: CSSProperties = {
    flex: 1,
    minWidth: "0",
    minHeight: "26rem",
    marginLeft: "2rem",
    marginRight: "2rem",
    paddingTop: "3rem",
    paddingBottom: "3rem",
    paddingLeft: "5rem",
    paddingRight: "5rem",
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
    fontSize: "13.5rem"
};

export const RoadsideModeSwitch = ({ manual, focusKey, onShowTip, onHideTip }: TipHandlers & { manual: boolean; focusKey: any }) => {
    const TEXT = useText().inCity.panel.manualRoadside;
    return (
        <div style={{ display: "flex", marginBottom: "8rem" }}>
            {([[false, TEXT.wholeCity], [true, TEXT.manual]] as const).map(([value, label]) => (
                <Button as="button" key={label} focusKey={focusKey} selected={manual === value} aria-pressed={manual === value}
                    onSelect={() => SetRoadsideManual(value)}
                    onMouseEnter={() => onShowTip(value ? "roadsideManual" : "roadsideWholeCity")} onMouseLeave={onHideTip}
                    style={segmentStyle}>
                    {label}
                </Button>
            ))}
        </div>
    );
};

export const ManualRoadsidePanel = ({ icons, focusKey, onShowTip, onHideTip }: TipHandlers & { icons: string[]; focusKey: any }) => {
    const TEXT = useText().inCity.panel;
    const category = useSafeBinding(ROADSIDE_CATEGORY, 0);
    const reset = useSafeBinding(ROADSIDE_RESET, false);
    const toolActive = useSafeBinding(ROADSIDE_TOOL_ACTIVE, false);
    const categories = [TEXT.hideRoadHydrants, TEXT.hideRoadElectricalBoxes, TEXT.hideStreetLamps];

    return (
        <div>
            {categories.map((label, index) => (
                <Button as="button" key={label} focusKey={focusKey} selected={category === index}
                    aria-pressed={category === index} onSelect={() => SetRoadsideCategory(index)}
                    style={{ ...segmentStyle, width: "100%", marginLeft: "0", marginRight: "0", marginBottom: "4rem", justifyContent: "flex-start" }}>
                    <img src={icons[index]} alt="" style={{ width: "26rem", height: "26rem", marginRight: "7rem", flexShrink: 0, pointerEvents: "none" }} />
                    <span style={{ flex: 1, minWidth: "0", textAlign: "left" }}>{label}</span>
                </Button>
            ))}

            {!reset && (
                <div style={{ marginTop: "6rem", marginBottom: "6rem", fontSize: "13.5rem" }}>
                    {([[TEXT.manualRoadside.hide, "#F25454"], [TEXT.manualRoadside.show, "#4DC2FF"]] as const).map(([label, color]) => (
                        <div key={label} style={{ display: "flex", alignItems: "center", marginBottom: "4rem" }}>
                            <div style={{ width: "10rem", height: "10rem", marginRight: "7rem", backgroundColor: color, flexShrink: 0 }} />
                            <span>{label}</span>
                        </div>
                    ))}
                </div>
            )}

            <Button as="button" focusKey={focusKey} selected={reset} aria-pressed={reset}
                onSelect={() => SetRoadsideReset(!reset)}
                onMouseEnter={() => onShowTip("manualDefault")} onMouseLeave={onHideTip}
                style={{ ...segmentStyle, width: "100%", marginLeft: "0", marginRight: "0" }}>
                {TEXT.manualRoadside.useDefault}
            </Button>

            <div style={{ marginTop: "6rem", fontSize: "13rem", lineHeight: "1.3" }}>
                {!toolActive ? TEXT.manualRoadside.paused :
                    reset ? TEXT.manualRoadside.resetActive : TEXT.manualRoadside.active}
            </div>
        </div>
    );
};
