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

export const mechanicalToggleSurface = (active: boolean, hovered: boolean): CSSProperties => ({
    backgroundColor: active ? "#25333A" : "#485861",
    borderTopWidth: "1rem",
    borderRightWidth: "1rem",
    borderBottomWidth: "1rem",
    borderLeftWidth: "1rem",
    borderTopStyle: "solid",
    borderRightStyle: "solid",
    borderBottomStyle: "solid",
    borderLeftStyle: "solid",
    borderTopColor: active ? brass.cyan : hovered ? brass.bright : brass.lightEdge,
    borderLeftColor: active ? brass.cyan : hovered ? brass.bright : brass.rim,
    borderRightColor: active ? brass.cyan : brass.darkEdge,
    borderBottomColor: active ? brass.cyan : brass.darkEdge,
    boxShadow: active
        ? "inset 0 1rem 2rem rgba(0,0,0,0.48)"
        : "1rem 2rem 2rem rgba(0,0,0,0.38), inset 0 1rem 0 rgba(255,255,255,0.14)"
});
