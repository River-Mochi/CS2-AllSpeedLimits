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
    const rim = active ? (compact ? "#BCE9FF" : "#D8C397") : hovered ? brass.bright : brass.lightEdge;
    return {
        backgroundColor: active ? "#263B43" : "#3B4D55",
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
        boxShadow: compact && !active ? "0 1rem 1rem rgba(0,0,0,0.24)" : "none"
    };
};

// Match HC's directional bevel: top/left catch light, bottom/right are in shadow.
export const raisedStepperSurface = (disabled: boolean, hovered: boolean, shallow = false): CSSProperties => ({
    backgroundColor: disabled ? "rgba(125,155,174,0.10)" : hovered ? "#4D6873" : "#374D57",
    borderTopWidth: "1rem",
    borderRightWidth: "1rem",
    borderBottomWidth: "1rem",
    borderLeftWidth: "1rem",
    borderTopStyle: "solid",
    borderRightStyle: "solid",
    borderBottomStyle: "solid",
    borderLeftStyle: "solid",
    borderTopColor: disabled ? "#52616A" : hovered ? "#D4BE94" : shallow ? "#8D8C7F" : "#9F977F",
    borderLeftColor: disabled ? "#48545C" : hovered ? "#BBA77F" : shallow ? "#727A76" : "#817B69",
    borderBottomColor: "#182830",
    borderRightColor: "#182830",
    boxShadow: disabled ? "none" : shallow ? "1rem 1rem 1rem rgba(0,0,0,0.32), inset 0 1rem 0 rgba(255,255,255,0.08)" : "1rem 2rem 2rem rgba(0,0,0,0.48), inset 0 1rem 0 rgba(255,255,255,0.14)"
});

export const numericFieldBorder = "#8E9388";
