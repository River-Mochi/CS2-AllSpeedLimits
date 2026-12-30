// <copyright file="DragGrip.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/shared/DragGrip.tsx
// Purpose: Shared passive drag-grip artwork for the main and starter panels.

type Props = {
    variant: "panel" | "hint";
    active: boolean;
};

const hintPath = "M3,15V13H5V15H3M3,11V9H5V11H3M7,15V13H9V15H7M7,11V9H9V11H7M11,15V13H13V15H11M11,11V9H13V11H11Z";
const panelPath = "M3,15V13H5V15H3M3,11V9H5V11H3M7,15V13H9V15H7M7,11V9H9V11H7M11,15V13H13V15H11M11,11V9H13V11H11M15,15V13H17V15H15M15,11V9H17V11H15Z";

export const DragGrip = ({ variant, active }: Props) => {
    const isHint = variant === "hint";
    const color = active ? (isHint ? "#75DBE7" : "#85D0E1") : "#B5C7D0";

    return (
        <svg viewBox={isHint ? "3 8 10 8" : "3 8 14 8"} aria-hidden="true"
            style={{
                width: isHint ? "18rem" : "26.5rem",
                height: isHint ? "10rem" : "11rem",
                ...(isHint ? {} : { marginRight: "4rem" }),
                opacity: active ? 1 : (isHint ? 0.7 : 0.65),
                pointerEvents: "none"
            }}>
            <path d={isHint ? hintPath : panelPath} fill={color} />
        </svg>
    );
};
