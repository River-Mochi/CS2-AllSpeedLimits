// <copyright file="useSharedPanelPosition.ts" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: UI/src/shared/useSharedPanelPosition.ts
// Purpose: Draggable screen position for a panel, backed by a pluggable get/set position store so
// the hint panel and the tool panel can each keep their own independent position.

import { useEffect, useRef, useState } from "react";
import {
    getHintPanelPosition,
    setHintPanelPosition,
    getToolPanelPosition,
    setToolPanelPosition
} from "./bindings";

type PanelPosition = {
    x: number;
    y: number;
};

type DragState = {
    startX: number;
    startY: number;
    initialX: number;
    initialY: number;
    originLeft: number;
    originTop: number;
    originWidth: number;
    originHeight: number;
};

const PANEL_LEFT_MARGIN_PX = 10;
const PANEL_TOP_MARGIN_PX = 0;
const PANEL_RIGHT_MARGIN_PX = 10;
const PANEL_BOTTOM_MARGIN_PX = 10;

export const shouldIgnorePanelDragTarget = (target: EventTarget | null): boolean => {
    let element = target as HTMLElement | null;

    while (element !== null) {
        if (element.tagName === "BUTTON" || element.tagName === "INPUT") {
            return true;
        }

        element = element.parentElement;
    }

    return false;
};

const nearlyEqual = (a: number, b: number) => Math.abs(a - b) < 0.5;

const clampToViewport = (position: PanelPosition): PanelPosition => {
    const maxX = Math.max(PANEL_LEFT_MARGIN_PX, window.innerWidth - PANEL_RIGHT_MARGIN_PX);
    const maxY = Math.max(PANEL_TOP_MARGIN_PX, window.innerHeight - PANEL_BOTTOM_MARGIN_PX);

    return {
        x: Math.min(Math.max(PANEL_LEFT_MARGIN_PX, position.x), maxX),
        y: Math.min(Math.max(PANEL_TOP_MARGIN_PX, position.y), maxY)
    };
};

const usePanelPosition = (
    getStoredPosition: () => PanelPosition,
    setStoredPosition: (position: PanelPosition) => void,
    savedPosition?: PanelPosition,
    saveStoredPosition?: (position: PanelPosition) => void
) => {
    const getInitialPosition = () => {
        if (savedPosition !== undefined && savedPosition.x >= 0 && savedPosition.y >= 0) {
            const clamped = clampToViewport(savedPosition);
            setStoredPosition(clamped);
            return clamped;
        }

        return getStoredPosition();
    };

    const [position, setPositionState] = useState<PanelPosition>(getInitialPosition);
    const [isDragging, setIsDragging] = useState(false);
    const panelRef = useRef<HTMLDivElement | null>(null);
    const positionRef = useRef<PanelPosition>(position);
    const dragCleanupRef = useRef<(() => void) | null>(null);

    const setPosition = (nextPosition: PanelPosition) => {
        positionRef.current = nextPosition;
        setStoredPosition(nextPosition);
        setPositionState(nextPosition);
    };

    const clampMountedPanel = () => {
        const rect = panelRef.current?.getBoundingClientRect();
        if (rect === undefined) {
            const storedPosition = getStoredPosition();
            positionRef.current = storedPosition;
            setPositionState(storedPosition);
            return;
        }

        let nextX = positionRef.current.x;
        let nextY = positionRef.current.y;
        const rightLimit = window.innerWidth - PANEL_RIGHT_MARGIN_PX;
        const bottomLimit = window.innerHeight - PANEL_BOTTOM_MARGIN_PX;

        if (rect.left < PANEL_LEFT_MARGIN_PX) {
            nextX += PANEL_LEFT_MARGIN_PX - rect.left;
        }
        if (rect.top < PANEL_TOP_MARGIN_PX) {
            nextY += PANEL_TOP_MARGIN_PX - rect.top;
        }
        if (rect.right > rightLimit) {
            nextX -= rect.right - rightLimit;
        }
        if (rect.bottom > bottomLimit) {
            nextY -= rect.bottom - bottomLimit;
        }

        if (nearlyEqual(nextX, positionRef.current.x) && nearlyEqual(nextY, positionRef.current.y)) {
            return;
        }

        const nextPosition = { x: nextX, y: nextY };
        setPosition(nextPosition);
    };

    useEffect(() => {
        clampMountedPanel();

        const handleResize = () => {
            const storedPosition = getStoredPosition();
            positionRef.current = storedPosition;
            setPositionState(storedPosition);
            window.requestAnimationFrame(clampMountedPanel);
        };

        window.addEventListener("resize", handleResize);
        return () => window.removeEventListener("resize", handleResize);
    }, []);

    useEffect(() => {
        if (savedPosition === undefined || savedPosition.x < 0 || savedPosition.y < 0) {
            return;
        }

        const nextPosition = clampToViewport(savedPosition);
        if (nearlyEqual(nextPosition.x, positionRef.current.x) && nearlyEqual(nextPosition.y, positionRef.current.y)) {
            return;
        }

        positionRef.current = nextPosition;
        setStoredPosition(nextPosition);
        setPositionState(nextPosition);
        window.requestAnimationFrame(clampMountedPanel);
    }, [savedPosition?.x, savedPosition?.y]);

    // Like City Watchdog: listen immediately on mouse-down, move only after five
    // pixels, and run a tab action only on a real click inside its starting bounds.
    const startDragging = (clientX: number, clientY: number, onTap?: () => void, tapBounds?: DOMRect) => {
        const rect = panelRef.current?.getBoundingClientRect();
        if (rect === undefined) {
            return;
        }

        dragCleanupRef.current?.();
        const dragState: DragState = {
            startX: clientX, startY: clientY,
            initialX: positionRef.current.x, initialY: positionRef.current.y,
            originLeft: rect.left, originTop: rect.top,
            originWidth: rect.width, originHeight: rect.height
        };
        let moved = false;
        let pendingPosition = positionRef.current;
        let frame: number | null = null;

        const handleMouseMove = (event: MouseEvent) => {
            const deltaX = event.clientX - dragState.startX;
            const deltaY = event.clientY - dragState.startY;
            if (!moved) {
                if (deltaX * deltaX + deltaY * deltaY < 25) return;
                moved = true;
                setIsDragging(true);
            }

            let nextX = dragState.initialX + deltaX;
            let nextY = dragState.initialY + deltaY;
            const nextLeft = dragState.originLeft + deltaX;
            const nextTop = dragState.originTop + deltaY;
            const nextRight = nextLeft + dragState.originWidth;
            const nextBottom = nextTop + dragState.originHeight;
            const rightLimit = window.innerWidth - PANEL_RIGHT_MARGIN_PX;
            const bottomLimit = window.innerHeight - PANEL_BOTTOM_MARGIN_PX;

            if (nextLeft < PANEL_LEFT_MARGIN_PX) nextX += PANEL_LEFT_MARGIN_PX - nextLeft;
            if (nextTop < PANEL_TOP_MARGIN_PX) nextY += PANEL_TOP_MARGIN_PX - nextTop;
            if (nextRight > rightLimit) nextX -= nextRight - rightLimit;
            if (nextBottom > bottomLimit) nextY -= nextBottom - bottomLimit;
            pendingPosition = { x: nextX, y: nextY };

            if (frame === null) {
                frame = window.requestAnimationFrame(() => {
                    frame = null;
                    setPosition(pendingPosition);
                });
            }
        };

        const cleanup = () => {
            window.removeEventListener("mousemove", handleMouseMove);
            window.removeEventListener("mouseup", handleMouseUp);
            window.removeEventListener("blur", handleBlur);
            if (frame !== null) window.cancelAnimationFrame(frame);
            dragCleanupRef.current = null;
        };

        const finish = (tap: boolean) => {
            cleanup();
            if (moved) {
                setIsDragging(false);
                setPosition(pendingPosition);
                saveStoredPosition?.(pendingPosition);
            } else if (tap) {
                onTap?.();
            }
        };

        const handleMouseUp = (event: MouseEvent) => {
            if (event.button !== 0) return;
            handleMouseMove(event);
            const inside = tapBounds !== undefined &&
                event.clientX >= tapBounds.left && event.clientX <= tapBounds.right &&
                event.clientY >= tapBounds.top && event.clientY <= tapBounds.bottom;
            finish(inside);
        };

        const handleBlur = () => finish(false);
        dragCleanupRef.current = cleanup;
        window.addEventListener("mousemove", handleMouseMove);
        window.addEventListener("mouseup", handleMouseUp);
        window.addEventListener("blur", handleBlur);
    };

    useEffect(() => () => dragCleanupRef.current?.(), []);

    // Programmatic jumps used to re-anchor the tool panel next to a fresh segment click. Keep this
    // as a no-op so the panel remembers where the player parked it during the current session.
    const snapTo = (nextPosition: PanelPosition) => {
        const storedPosition = getStoredPosition();
        positionRef.current = storedPosition;
        setPositionState(storedPosition);
        window.requestAnimationFrame(clampMountedPanel);
    };

    return {
        panelRef,
        position,
        isDragging,
        startDragging,
        moveTo: (nextPosition: PanelPosition) => setPosition(clampToViewport(nextPosition)),
        snapTo
    };
};

export const useHintPanelPosition = (
    savedPosition?: PanelPosition,
    saveStoredPosition?: (position: PanelPosition) => void
) => usePanelPosition(getHintPanelPosition, setHintPanelPosition, savedPosition, saveStoredPosition);

export const useToolPanelPosition = (
    savedPosition?: PanelPosition,
    saveStoredPosition?: (position: PanelPosition) => void
) => usePanelPosition(getToolPanelPosition, setToolPanelPosition, savedPosition, saveStoredPosition);
