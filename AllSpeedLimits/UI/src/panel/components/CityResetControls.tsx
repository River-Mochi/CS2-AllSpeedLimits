// <copyright file="CityResetControls.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/panel/components/CityResetControls.tsx
// Purpose: Whole-city reset buttons for roads, rails, waterways, and all custom speeds.

import { Button } from "../../shared/Button";

type ResetActionKind = "resetRoads" | "resetPaths" | "resetRails" | "resetWater" | "resetAll";

type CityResetControlsProps = {
    cityActionBusy: boolean;
    cityActionApplying: ResetActionKind | null | string;
    resettingLabel: string;
    resetAllLabel: string;
    resetPathsLabel: string;
    resetPathsTooltip: string;
    resetRoadsLabel: string;
    resetRailsLabel: string;
    resetWaterLabel: string;
    resetAllTypesLabel: string;
    focusKey: unknown;
    onOpenResetPaths: () => void;
    onOpenResetRoads: () => void;
    onOpenResetRails: () => void;
    onOpenResetWater: () => void;
    onOpenResetAll: () => void;
};

export const CityResetControls = (props: CityResetControlsProps) => {
    const {
        cityActionBusy,
        cityActionApplying,
        resettingLabel,
        resetAllLabel,
        resetPathsLabel,
        resetPathsTooltip,
        resetRoadsLabel,
        resetRailsLabel,
        resetWaterLabel,
        resetAllTypesLabel,
        focusKey,
        onOpenResetPaths,
        onOpenResetRoads,
        onOpenResetRails,
        onOpenResetWater,
        onOpenResetAll
    } = props;

    const renderResetButton = (
        action: ResetActionKind,
        label: string,
        onSelect: () => void,
        addRightMargin: boolean
    ) => (
        <div style={{
            flex: 1,
            minWidth: "0",
            marginRight: addRightMargin ? "3rem" : "0"
        }}
            title={action === "resetPaths" ? resetPathsTooltip : undefined}
        >
            <Button
                focusKey={focusKey}
                selected={cityActionApplying === action}
                disabled={cityActionBusy}
                onSelect={onSelect}
                variant="cityReset"
                style={{
                    width: "100%",
                    paddingTop: "4rem",
                    paddingRight: "0",
                    paddingBottom: "4rem",
                    paddingLeft: "0"
                }}
            >
                {cityActionApplying === action ? resettingLabel : label}
            </Button>
        </div>
    );

    return (
        <div>
            <div style={{
                fontSize: "10rem",
                color: "rgba(226, 236, 241, 0.70)",
                marginBottom: "4rem"
            }}>
                {resetAllLabel}
            </div>
            <div style={{
                display: "flex",
                justifyContent: "space-between"
            }}>
                {renderResetButton("resetRoads", resetRoadsLabel, onOpenResetRoads, true)}
                {renderResetButton("resetRails", resetRailsLabel, onOpenResetRails, true)}
                {renderResetButton("resetWater", resetWaterLabel, onOpenResetWater, true)}
                {renderResetButton("resetPaths", resetPathsLabel, onOpenResetPaths, true)}
                {renderResetButton("resetAll", resetAllTypesLabel, onOpenResetAll, false)}
            </div>
        </div>
    );
};
