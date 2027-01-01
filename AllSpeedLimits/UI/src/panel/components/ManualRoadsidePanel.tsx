// <copyright file="ManualRoadsidePanel.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/panel/components/ManualRoadsidePanel.tsx
// Purpose: Roadside tab Whole city / Manual switch and the Manual mode controls.

import { Button } from "../../shared/Button";
import { brass } from "../../shared/mechanicalTheme";
import {
    ROADSIDE_ACTION,
    ROADSIDE_CATEGORY,
    ROADSIDE_JUNCTIONS,
    ROADSIDE_TOOL_ACTIVE,
    SetRoadsideAction,
    SetRoadsideCategory,
    SetRoadsideJunctions,
    SetRoadsideManual
} from "../../shared/bindings";
import { useSafeBinding } from "../../shared/useSafeBinding";
import { useText } from "../../shared/localization";
import type { PanelTooltipKind } from "../types";

type TipHandlers = {
    onShowTip: (kind: PanelTooltipKind) => void;
    onHideTip: () => void;
};

const segmentStyle = (selected: boolean) => ({
    flex: 1,
    minWidth: "0",
    minHeight: "26rem",
    marginLeft: "2rem",
    marginRight: "2rem",
    paddingTop: "3rem",
    paddingBottom: "3rem",
    paddingLeft: "3rem",
    paddingRight: "3rem",
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
    borderWidth: "1rem",
    borderStyle: "solid" as const,
    borderColor: selected ? brass.cyan : "rgba(193,168,121,0.28)",
    backgroundColor: selected ? "rgba(40,69,79,0.90)" : "rgba(55,77,87,0.55)",
    color: selected ? "#CFEBEE" : brass.text,
    fontSize: "13.5rem"
});

export const RoadsideModeSwitch = ({ manual, focusKey, onShowTip, onHideTip }: TipHandlers & { manual: boolean; focusKey: any }) => {
    const TEXT = useText().inCity.panel.manualRoadside;
    return (
        <div style={{ display: "flex", marginBottom: "8rem" }}>
            {([[false, TEXT.wholeCity], [true, TEXT.manual]] as const).map(([value, label]) => (
                <Button key={label} focusKey={focusKey} variant="neutral" aria-pressed={manual === value}
                    onSelect={() => SetRoadsideManual(value)}
                    onMouseEnter={() => onShowTip(value ? "roadsideManual" : "roadsideWholeCity")} onMouseLeave={onHideTip}
                    style={segmentStyle(manual === value)}>
                    {label}
                </Button>
            ))}
        </div>
    );
};

export const ManualRoadsidePanel = ({ icons, focusKey, onShowTip, onHideTip }: TipHandlers & { icons: string[]; focusKey: any }) => {
    const TEXT = useText().inCity.panel;
    const category = useSafeBinding(ROADSIDE_CATEGORY, 0);
    const action = useSafeBinding(ROADSIDE_ACTION, 1);
    const junctions = useSafeBinding(ROADSIDE_JUNCTIONS, true);
    const toolActive = useSafeBinding(ROADSIDE_TOOL_ACTIVE, false);
    const categories = [TEXT.hideRoadHydrants, TEXT.hideRoadElectricalBoxes, TEXT.hideStreetLamps];

    return (
        <div>
            {categories.map((label, index) => (
                <Button key={label} focusKey={focusKey} variant="neutral" aria-pressed={category === index}
                    onSelect={() => SetRoadsideCategory(index)}
                    style={{ ...segmentStyle(category === index), width: "100%", marginLeft: "0", marginRight: "0", marginBottom: "4rem", justifyContent: "flex-start" }}>
                    <img src={icons[index]} alt="" style={{ width: "26rem", height: "26rem", marginRight: "7rem", flexShrink: 0, pointerEvents: "none" }} />
                    <span style={{ flex: 1, minWidth: "0", textAlign: "left" }}>{label}</span>
                </Button>
            ))}

            <div style={{ display: "flex", marginTop: "6rem", marginBottom: "7rem" }}>
                {([
                    [1, TEXT.manualRoadside.hide, "manualHide"],
                    [2, TEXT.manualRoadside.show, "manualShow"],
                    [0, TEXT.manualRoadside.useDefault, "manualDefault"]
                ] as const).map(([value, label, tip]) => (
                    <Button key={tip} focusKey={focusKey} variant="neutral" aria-pressed={action === value}
                        onSelect={() => SetRoadsideAction(value)}
                        onMouseEnter={() => onShowTip(tip)} onMouseLeave={onHideTip}
                        style={segmentStyle(action === value)}>
                        {label}
                    </Button>
                ))}
            </div>

            <Button focusKey={focusKey} variant="neutral" aria-pressed={junctions}
                onSelect={() => SetRoadsideJunctions(!junctions)}
                onMouseEnter={() => onShowTip("manualJunctions")} onMouseLeave={onHideTip}
                style={{ width: "100%", display: "flex", alignItems: "center", justifyContent: "flex-start", paddingLeft: "2rem", paddingRight: "0", paddingTop: "2rem", paddingBottom: "2rem", borderWidth: "0", backgroundColor: "transparent" }}>
                <span style={{ width: "16rem", height: "16rem", flexShrink: 0, marginRight: "7rem", display: "flex", alignItems: "center", justifyContent: "center", borderWidth: "1rem", borderStyle: "solid", borderColor: brass.bright }}>
                    {junctions && <span style={{ width: "9rem", height: "9rem", backgroundColor: brass.bright }} />}
                </span>
                <span style={{ flex: 1, minWidth: "0", textAlign: "left", fontSize: "13.5rem" }}>{TEXT.manualRoadside.includeJunctions}</span>
            </Button>

            <div style={{ marginTop: "6rem", fontSize: "13rem", lineHeight: "1.3", color: toolActive ? brass.cyan : "rgba(226,236,241,0.72)" }}>
                {toolActive ? TEXT.manualRoadside.active : TEXT.manualRoadside.paused}
            </div>
        </div>
    );
};
