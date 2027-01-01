// <copyright file="SpeedToolToolbarButton.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/entry/SpeedToolToolbarButton.tsx
// Purpose: Native floating launcher for opening the road/rail speed tool.

import { Button, Tooltip } from "cs2/ui";
import { SetPanelOpen, MAIN_PANEL_OPEN } from "../shared/bindings";
import styles from "./SpeedToolToolbarButton.module.scss";
import iconSvg from "../images/icon-speedlimit-30Gray02.svg";
import { useText } from "../shared/localization";
import { useSafeBinding } from "../shared/useSafeBinding";

export const SpeedToolToolbarButton = ({ location }: { location: number }) => {
    const TEXT = useText().inCity;
    const panelOpen = useSafeBinding(MAIN_PANEL_OPEN, false);

    const handleClick = () => {
        // Send the explicit desired state instead of a blind toggle. Combined with the idempotent
        // handler in C#, this stays correct even if onSelect fires twice for one click.
        SetPanelOpen(!panelOpen);
    };

    return (
        <div className={styles.anchor} data-asl-toolbar-icon={location === 2 ? undefined : "true"}>
            <Tooltip tooltip={<div><div style={{ fontWeight: 700 }}>{TEXT.toolbar.title}</div><div>{TEXT.toolbar.tooltip}</div></div>}>
                <Button
                    variant="floating"
                    src={iconSvg}
                    onSelect={handleClick}
                />
            </Tooltip>
        </div>
    );
};
