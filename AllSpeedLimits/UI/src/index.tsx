// <copyright file="index.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/index.tsx
// Purpose: Registers the road/rail/waterway speed UI extensions with the CS2 module registry.

import { ModRegistrar, ModuleRegistry } from "cs2/modding";
import { VanillaComponentResolver } from "./utils/vanilla/VanillaComponentResolver";
import { SpeedToolHint } from "./entry/SpeedToolHint";
import { SpeedMarkerTooltipOverlay } from "./entry/SpeedMarkerTooltipOverlay";
import { SpeedToolToolbarButton } from "./entry/SpeedToolToolbarButton";
import { SpeedToolWindow } from "./panel/SpeedToolWindow";
import "./images/icon-speedlimit30-classic1.svg";
import "./images/icon-speedlimit30.svg";
import { PANEL_BUTTON_LOCATION } from "./shared/bindings";
import { useSafeBinding } from "./shared/useSafeBinding";

const TopLeftLauncher = () => {
    const location = useSafeBinding(PANEL_BUTTON_LOCATION, 0);
    return location !== 1 && location !== 2 ? <SpeedToolToolbarButton /> : null;
};
const TopRightLauncher = () => {
    const location = useSafeBinding(PANEL_BUTTON_LOCATION, 0);
    return location === 1 ? <SpeedToolToolbarButton /> : null;
};

const register: ModRegistrar = (moduleRegistry: ModuleRegistry) => {
    VanillaComponentResolver.setRegistry(moduleRegistry);

    // Append our hint message to the Game component (shows before any selection)
    moduleRegistry.append("Game", SpeedToolHint);

    // Append our custom window to the Game component (shows after selection)
    moduleRegistry.append("Game", SpeedToolWindow);

    // Always-mounted world marker tooltip layer. It must not depend on the selected-segment panel.
    moduleRegistry.append("Game", SpeedMarkerTooltipOverlay);

    moduleRegistry.append("GameTopLeft", TopLeftLauncher);
    moduleRegistry.append("GameTopRight", TopRightLauncher);
    moduleRegistry.append("UniversalModMenu", SpeedToolToolbarButton);
};

export default register;
