/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import "./styles.css";

import { Settings, useSettings } from "@api/Settings";

import plugins from "./translations/plugins";
import settings1 from "./translations/settings1";
import settings2 from "./translations/settings2";
import settings3 from "./translations/settings3";
import settings4 from "./translations/settings4";
import ui from "./translations/ui";

const ar: Record<string, string> = { ...settings1, ...settings2, ...settings3, ...settings4, ...plugins, ...ui };

export const isArabic = () => Settings.brqLanguage !== "en";

export function t(text: string) {
    return isArabic() ? ar[text] ?? text : text;
}

export function useBrqLanguage() {
    useSettings(["brqLanguage"]);
    return isArabic();
}
