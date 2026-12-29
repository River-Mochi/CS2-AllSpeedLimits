// <copyright file="Button.tsx" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/shared/Button.tsx
// Purpose: Shared COHTML-safe button wrapper for the road/rail speed UI.
// Wraps the vanilla cs2/ui Button so every button gets CS2's native click sound,
// focus, and controller/gamepad activation, while our inline styling drives the look.

import React, { CSSProperties, useState } from "react";
import { Button as VanillaButton } from "cs2/ui";
import type { FocusKey } from "cs2/ui";
import { raisedStepperSurface } from "./mechanicalTheme";

type ButtonVariant = "default" | "neutral" | "city" | "danger" | "stepper" | "apply" | "metalReset" | "cityReset";

type ButtonProps = {
    selected?: boolean;
    "aria-label"?: string;
    "aria-pressed"?: boolean;
    disabled?: boolean;
    style?: CSSProperties;
    className?: string;
    onSelect?: () => void;
    onMouseEnter?: () => void;
    onMouseLeave?: () => void;
    variant?: ButtonVariant;
    children?: React.ReactNode;
    title?: string;
    focusKey?: unknown;
};

const getColors = (variant: ButtonVariant, selected: boolean, hovered: boolean) => {
    if (variant === "cityReset") {
        return { backgroundColor: selected ? "#795342" : hovered ? "#684940" : "#553936", borderColor: hovered || selected ? "#D2B579" : "rgba(170,144,96,0.64)" };
    }
    if (variant === "apply" || variant === "metalReset") {
        return {
            backgroundColor: variant === "apply" ? (selected ? "#367D91" : hovered ? "#31788A" : "rgba(42,166,203,0.52)") : (selected ? "#4B5B60" : hovered ? "#53636B" : "rgba(255,255,255,0.08)"),
            borderColor: hovered ? "#E8CCA0" : "#C1A879"
        };
    }
    if (variant === "danger") {
        return {
            backgroundColor: selected ? "rgba(183, 96, 96, 0.82)" : hovered ? "rgba(169, 90, 90, 0.82)" : "rgba(142, 71, 71, 0.72)",
            borderColor: selected ? "rgba(255, 255, 255, 0.38)" : hovered ? "rgba(255, 229, 229, 0.48)" : "rgba(255, 255, 255, 0)"
        };
    }

    if (variant === "city") {
        return {
            backgroundColor: selected ? "rgba(207, 148, 59, 0.86)" : hovered ? "rgba(200, 137, 47, 0.86)" : "rgba(168, 111, 34, 0.78)",
            borderColor: selected ? "rgba(255, 255, 255, 0.38)" : hovered ? "rgba(255, 241, 214, 0.48)" : "rgba(255, 255, 255, 0)"
        };
    }

    if (variant === "neutral") {
        return {
            backgroundColor: selected ? "rgba(120, 210, 245, 0.16)" : hovered ? "rgba(255, 255, 255, 0.13)" : "rgba(255, 255, 255, 0.08)",
            borderColor: selected ? "rgba(120, 210, 245, 0.38)" : hovered ? "rgba(240, 246, 255, 0.38)" : "rgba(255, 255, 255, 0)"
        };
    }

    return {
        backgroundColor: selected ? "rgba(67, 191, 227, 0.66)" : hovered ? "rgba(56, 181, 216, 0.64)" : "rgba(42, 166, 203, 0.52)",
        borderColor: selected ? "rgba(255, 255, 255, 0.36)" : hovered ? "rgba(243, 251, 255, 0.42)" : "rgba(255, 255, 255, 0)"
    };
};

export const Button = (props: ButtonProps) => {
    const {
        selected = false,
        disabled = false,
        style,
        className,
        onSelect,
        onMouseEnter,
        onMouseLeave,
        variant = "default",
        children,
        title,
        focusKey
    } = props;
    const [hovered, setHovered] = useState(false);
    const colors = getColors(variant, selected, hovered && !disabled);

    const handleSelect = () => {
        if (disabled) {
            return;
        }

        onSelect?.();
    };

    return (
        <VanillaButton
            as="button"
            focusKey={focusKey as FocusKey}
            selected={selected}
            aria-label={props["aria-label"]}
            aria-pressed={props["aria-pressed"]}
            disabled={disabled}
            className={className}
            // Empty theme class strips the default game button styling so our inline styles win;
            // we keep the vanilla Button purely for its native click sound / focus / activation.
            theme={{ button: "" }}
            onSelect={handleSelect}
            onMouseEnter={() => {
                setHovered(true);
                onMouseEnter?.();
            }}
            onMouseLeave={() => {
                setHovered(false);
                onMouseLeave?.();
            }}
            title={title}
            style={{
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                minHeight: "24rem",
                paddingTop: "4rem",
                paddingRight: "14rem",
                paddingBottom: "4rem",
                paddingLeft: "14rem",
                borderWidth: "1rem",
                borderStyle: "solid",
                borderColor: colors.borderColor,
                borderRadius: "4rem",
                backgroundColor: colors.backgroundColor,
                color: variant === "cityReset" ? (hovered && !disabled ? "#FFE1A4" : "#E5D0A7") : variant === "apply" || variant === "metalReset" ? "#FFF0CF" : "#fff",
                fontSize: "14rem",
                fontWeight: 700,
                cursor: disabled ? "default" : "pointer",
                whiteSpace: "nowrap",
                lineHeight: "1",
                opacity: disabled ? 0.5 : 1,
                ...(variant === "stepper" ? raisedStepperSurface(disabled, hovered && !disabled) : {}),
                ...style
            }}
        >
            {children}
        </VanillaButton>
    );
};
