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
        ? (hovered ? "rgba(235,245,250,0.30)" : "rgba(235,245,250,0.16)")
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

// Match HC's directional bevel: top/left catch light, bottom/right are in shadow.
export const raisedStepperSurface = (disabled: boolean, hovered: boolean, shallow = false): CSSProperties => ({
    backgroundColor: disabled ? "rgba(25,39,48,0.55)" : hovered ? "#455E69" : "#2C404A",
    borderTopWidth: "1rem",
    borderRightWidth: "1rem",
    borderBottomWidth: "1rem",
    borderLeftWidth: "1rem",
    borderTopStyle: "solid",
    borderRightStyle: "solid",
    borderBottomStyle: "solid",
    borderLeftStyle: "solid",
    borderTopColor: disabled ? "#41535D" : hovered ? "#879CA5" : shallow ? "#536771" : "#60727A",
    borderLeftColor: disabled ? "#354852" : hovered ? "#718790" : "#4E626C",
    borderBottomColor: "#182830",
    borderRightColor: "#182830",
    boxShadow: disabled ? "none" : "inset 0 1rem 0 rgba(255,255,255,0.06)"
});

export const numericFieldBorder = "#8E9388";
