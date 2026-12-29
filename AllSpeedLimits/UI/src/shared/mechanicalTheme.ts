// <copyright file="mechanicalTheme.ts" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Shared, restrained brass trim and mechanical control states.
import type { CSSProperties } from "react";

export const brass = {
    text: "#D8C397",
    bright: "#F0D9AB",
    rim: "#AA9060",
    lightEdge: "#C1A879",
    darkEdge: "#59482E",
    cyan: "#75DBE7"
};

export const mechanicalToggleSurface = (active: boolean, hovered: boolean, compact = false): CSSProperties => {
    const rim = compact
        ? (active ? (hovered ? "rgba(189,232,246,0.72)" : "rgba(189,232,246,0.52)") : (hovered ? "rgba(235,245,250,0.30)" : "rgba(235,245,250,0.16)"))
        : hovered ? "#C0AF8F" : active ? "#9F9177" : "#82918F";
    return {
        backgroundColor: compact ? "rgba(60,82,98,0.42)" : active ? "#263B43" : "#3B4D55",
        borderTopWidth: "1rem",
        borderRightWidth: "1rem",
        borderBottomWidth: "1rem",
        borderLeftWidth: "1rem",
        borderTopStyle: "solid",
        borderRightStyle: "solid",
        borderBottomStyle: "solid",
        borderLeftStyle: "solid",
        borderTopColor: rim,
        borderLeftColor: rim,
        borderRightColor: rim,
        borderBottomColor: rim,
        boxShadow: "none"
    };
};

// A soft rim and a small diffuse shadow give the steel buttons shallow depth.
// Avoid contrasting horizontal borders: they form hard stripes across joined controls.
export const raisedStepperSurface = (disabled: boolean, hovered: boolean): CSSProperties => ({
    backgroundColor: disabled ? "rgba(55,77,87,0.52)" : hovered ? "rgba(73,97,108,0.85)" : "rgba(55,77,87,0.85)",
    borderWidth: "1rem",
    borderStyle: "solid",
    borderColor: disabled ? "rgba(193,168,121,0.06)" : hovered ? "rgba(193,168,121,0.30)" : "rgba(193,168,121,0.16)",
    boxShadow: disabled ? "none" : "1rem 1rem 2rem rgba(12,22,28,0.18)"
});

export const numericFieldBorder = "#8E9388";
