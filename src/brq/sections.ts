/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { PluginTag } from "@utils/types";

import { PluginMeta } from "~plugins";

interface Section {
    id: string;
    en: string;
    ar: string;
    tags: PluginTag[];
}

export const Sections: Section[] = [
    { id: "brq", en: "BRQCord", ar: "BRQCord", tags: [] },
    { id: "voice", en: "Voice", ar: "الفويس", tags: ["Voice"] },
    { id: "media", en: "Media", ar: "الصور والفيديو والصوتيات", tags: ["Media"] },
    { id: "emotes", en: "Emojis & Reactions", ar: "الإيموجي والرياكشن", tags: ["Emotes", "Reactions"] },
    { id: "notifications", en: "Notifications", ar: "الإشعارات", tags: ["Notifications"] },
    { id: "privacy", en: "Privacy", ar: "الخصوصية", tags: ["Privacy"] },
    { id: "friends", en: "Friends", ar: "الأصدقاء", tags: ["Friends"] },
    { id: "servers", en: "Servers & Roles", ar: "السيرفرات والرتب", tags: ["Servers", "Roles", "Organisation"] },
    { id: "activity", en: "Activity & Games", ar: "الحالة والألعاب", tags: ["Activity"] },
    { id: "commands", en: "Commands & Shortcuts", ar: "الأوامر والاختصارات", tags: ["Commands", "Shortcuts"] },
    { id: "fun", en: "Fun", ar: "ترفيه", tags: ["Fun"] },
    { id: "chat", en: "Chat & Messages", ar: "الشات والرسائل", tags: ["Chat"] },
    { id: "appearance", en: "Appearance", ar: "الشكل والتخصيص", tags: ["Appearance", "Customisation", "Accessibility"] },
    { id: "utility", en: "Tools", ar: "أدوات", tags: ["Utility"] },
    { id: "developers", en: "Developers", ar: "للمطوّرين", tags: ["Developers", "Console"] },
    { id: "other", en: "Other", ar: "أخرى", tags: [] }
];

export function sectionOf(plugin: { name: string; tags?: PluginTag[]; }) {
    if (PluginMeta[plugin.name]?.folderName.startsWith("src/brqplugins/")) return "brq";
    const tags = plugin.tags ?? [];
    return Sections.find(s => s.tags.some(t => tags.includes(t)))?.id ?? "other";
}
