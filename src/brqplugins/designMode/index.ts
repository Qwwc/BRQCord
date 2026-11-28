/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { BRQDevs } from "@utils/constants";
import definePlugin from "@utils/types";

export const isDesignModeOn = () => document.designMode === "on";

export function setDesignMode(on: boolean) {
    document.designMode = on ? "on" : "off";
}

export default definePlugin({
    name: "DesignMode",
    description: "Adds an Edit Mode switch to the BRQ panel that lets you edit any text on your screen locally, like channel names. Only you see the changes and they go away on reload.",
    authors: [BRQDevs.BRQ],
    tags: ["Fun", "Utility"],

    stop() {
        setDesignMode(false);
    }
});
