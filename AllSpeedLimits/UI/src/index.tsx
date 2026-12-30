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
import "./images/icon-speedlimit30-brass.svg";
import { PANEL_BUTTON_LOCATION } from "./shared/bindings";
import { useSafeBinding } from "./shared/useSafeBinding";

const Launcher = ({ location }: { location: number }) => {
  const selected = useSafeBinding<number>(PANEL_BUTTON_LOCATION, 1);
  const corner = selected === 0 || selected === 2 ? selected : 1;
  return location === 2 || location === corner
    ? <SpeedToolToolbarButton location={location} />
    : null;
};

const TopLeftLauncher = () => <Launcher location={0} />;
const TopRightLauncher = () => <Launcher location={1} />;
const UniversalLauncher = () => <Launcher location={2} />;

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
  moduleRegistry.append("UniversalModMenu", UniversalLauncher);
};

export default register;
