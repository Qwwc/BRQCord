/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

// Turns scripts/brq/ar/*.txt ("index<TAB>arabic", indexes into scripts/brq/strings.json) into src/brq/translations/*.ts.
// Run extractStrings.mjs first only when adding new translations, since it can shift the indexes.

import { readFileSync, writeFileSync } from "fs";

const strings = JSON.parse(readFileSync("scripts/brq/strings.json", "utf-8"));
const header = "/*\n * Vencord, a Discord client mod\n * Copyright (c) 2026 Vendicated and contributors\n * SPDX-License-Identifier: GPL-3.0-or-later\n */\n\n";

function read(file) {
    const map = new Map();
    for (const line of readFileSync(`scripts/brq/ar/${file}.txt`, "utf-8").split(/\r?\n/)) {
        const tab = line.indexOf("\t");
        if (tab === -1) continue;
        map.set(Number(line.slice(0, tab)), line.slice(tab + 1).trim());
    }
    return map;
}

function write(name, list, files) {
    const ar = new Map(files.flatMap(f => [...read(f)]));
    const lines = [...ar].sort((a, b) => a[0] - b[0]).map(([i, text]) => {
        if (list[i] == null) throw new Error(`${name}: no English string at index ${i}`);
        return `    ${JSON.stringify(list[i])}: ${JSON.stringify(text)},`;
    });
    writeFileSync(`src/brq/translations/${name}.ts`, `${header}export default {\n${lines.join("\n").replace(/,$/, "")}\n} satisfies Record<string, string>;\n`);
    const missing = list.length - ar.size;
    console.log(`${name}: ${ar.size} translated${missing > 0 ? `, ${missing} missing` : ""}`);
}

write("plugins", strings.plugin, ["plugin_a", "plugin_b"]);
const parts = { settings1: "setting_a", settings2: "setting_b", settings3: "setting_c", settings4: "setting_d" };
const settingMaps = Object.entries(parts).map(([name, file]) => [name, read(file)]);
for (const [name, map] of settingMaps) {
    const list = strings.setting;
    const lines = [...map].sort((a, b) => a[0] - b[0]).map(([i, text]) => {
        if (list[i] == null) throw new Error(`${name}: no English string at index ${i}`);
        return `    ${JSON.stringify(list[i])}: ${JSON.stringify(text)},`;
    });
    writeFileSync(`src/brq/translations/${name}.ts`, `${header}export default {\n${lines.join("\n").replace(/,$/, "")}\n} satisfies Record<string, string>;\n`);
}
const total = settingMaps.reduce((n, [, m]) => n + m.size, 0);
console.log(`settings: ${total} translated${strings.setting.length - total > 0 ? `, ${strings.setting.length - total} missing` : ""}`);
