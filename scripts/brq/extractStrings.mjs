/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

// Collects plugin and setting descriptions so they can be translated in src/brq/translations.
// Usage: node scripts/brq/extractStrings.mjs  ->  writes scripts/brq/strings.json (and lists the untranslated ones)

import { readdirSync, readFileSync, statSync, writeFileSync } from "fs";
import { join } from "path";
import ts from "typescript";

const roots = ["src/plugins", "src/equicordplugins", "src/brqplugins"];
const files = [];
const walk = dir => {
    for (const f of readdirSync(dir)) {
        const p = join(dir, f);
        if (statSync(p).isDirectory()) walk(p);
        else if (/\.tsx?$/.test(f) && !f.endsWith(".d.ts")) files.push(p);
    }
};
roots.forEach(walk);

const plugin = new Set();
const setting = new Set();
const text = n => n && (ts.isStringLiteral(n) || ts.isNoSubstitutionTemplateLiteral(n)) ? n.text : null;
const prop = (obj, name) => obj.properties.find(p => ts.isPropertyAssignment(p) && p.name.getText() === name)?.initializer;

for (const file of files) {
    const src = ts.createSourceFile(file, readFileSync(file, "utf-8"), ts.ScriptTarget.Latest, true);
    const visit = node => {
        if (ts.isCallExpression(node) && ts.isIdentifier(node.expression)) {
            const [arg] = node.arguments;
            if (arg && ts.isObjectLiteralExpression(arg)) {
                if (node.expression.text === "definePlugin") {
                    const d = text(prop(arg, "description"));
                    if (d) plugin.add(d);
                    const options = prop(arg, "options");
                    if (options && ts.isObjectLiteralExpression(options)) collectSettings(options);
                } else if (node.expression.text === "definePluginSettings") collectSettings(arg);
            }
        }
        ts.forEachChild(node, visit);
    };
    visit(src);
}

function collectSettings(obj) {
    for (const p of obj.properties) {
        if (!ts.isPropertyAssignment(p) || !ts.isObjectLiteralExpression(p.initializer)) continue;
        const d = text(prop(p.initializer, "description"));
        if (d) setting.add(d);
    }
}

const out = { plugin: [...plugin].sort(), setting: [...setting].filter(s => !plugin.has(s)).sort() };
writeFileSync("scripts/brq/strings.json", JSON.stringify(out, null, 2));
console.log(`plugin descriptions: ${out.plugin.length}, setting descriptions: ${out.setting.length}`);
