/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import "./styles.css";

import { isPluginEnabled, pluginRequiresRestart, startDependenciesRecursive, startPlugin, stopPlugin } from "@api/PluginManager";
import { definePluginSettings, Settings, useSettings } from "@api/Settings";
import { t } from "@brq/i18n";
import { BRQ_INVITE, BRQ_INVITE_URL } from "@brq/links";
import { BRQ_LOGO } from "@brq/logo";
import { isDesignModeOn, setDesignMode } from "@brqplugins/designMode";
import { runQuestTasks } from "@brqplugins/questTasks";
import ErrorBoundary from "@components/ErrorBoundary";
import { Switch } from "@components/Switch";
import { BRQDevs } from "@utils/constants";
import { openInviteModal } from "@utils/discord";
import { promptToRestart } from "@utils/promptToRestart";
import definePlugin, { OptionType, Plugin } from "@utils/types";
import { createRoot, React, showToast, useEffect, useRef, useState } from "@webpack/common";
import type { Root } from "react-dom/client";

import Plugins from "~plugins";

const settings = definePluginSettings({
    pinned: {
        type: OptionType.CUSTOM,
        description: "Plugins pinned to the BRQ panel.",
        default: [] as string[]
    }
});

function togglePlugin(p: Plugin) {
    const pluginSettings = Settings.plugins[p.name];
    const wasEnabled = isPluginEnabled(p.name);

    if (!wasEnabled) {
        const { restartNeeded, failures } = startDependenciesRecursive(p);
        if (failures.length) {
            showToast({ text: `${t("Could not start:")} ${failures.join(", ")}`, variant: "critical" });
            return;
        }
        if (restartNeeded) {
            pluginSettings.enabled = true;
            promptToRestart("reload");
            return;
        }
    }

    if (pluginRequiresRestart(p)) {
        pluginSettings.enabled = !wasEnabled;
        promptToRestart("reload");
        return;
    }

    if (wasEnabled && !p.started) {
        pluginSettings.enabled = false;
        return;
    }

    if (!(wasEnabled ? stopPlugin(p) : startPlugin(p))) {
        showToast({ text: `${t("Could not change")} ${p.name}`, variant: "critical" });
        return;
    }
    pluginSettings.enabled = !wasEnabled;
}

function Panel({ onClose }: { onClose(): void; }) {
    useSettings(["plugins.*"]);
    const { pinned } = settings.use(["pinned"]);
    const [search, setSearch] = useState("");
    const [designOn, setDesignOn] = useState(isDesignModeOn);
    const query = search.trim().toLowerCase();

    const results = query
        ? Object.values(Plugins)
            .filter(p => !p.hidden && !p.required && !pinned.includes(p.name) && p.name.toLowerCase().includes(query))
            .slice(0, 8)
        : [];

    return (
        <div className="vc-brq-panel">
            <div className="vc-brq-panel-header">
                <img src={BRQ_LOGO} alt="" width={26} height={26} />
                <span>BRQCord</span>
                <button
                    className="vc-brq-panel-pin vc-brq-panel-support"
                    onClick={() => openInviteModal(BRQ_INVITE).catch(() => VencordNative.native.openExternal(BRQ_INVITE_URL))}
                >{t("Support server")}</button>
                <button className="vc-brq-panel-x" onClick={onClose}>✕</button>
            </div>

            {isPluginEnabled("QuestTasks") && (
                <button className="vc-brq-panel-task" onClick={runQuestTasks}>{t("Task Shortcut")}</button>
            )}

            {isPluginEnabled("DesignMode") && (
                <div className="vc-brq-panel-row vc-brq-panel-design">
                    <span className="vc-brq-panel-name">{t("Edit Mode")}</span>
                    <Switch
                        checked={designOn}
                        onChange={on => {
                            setDesignMode(on);
                            setDesignOn(on);
                        }}
                    />
                </div>
            )}

            <div className="vc-brq-panel-label">{t("Pinned plugins")}</div>
            {pinned.length === 0 && <div className="vc-brq-panel-empty">{t("Search below to pin a plugin.")}</div>}
            {pinned.filter(name => Plugins[name]).map(name => (
                <div key={name} className="vc-brq-panel-row">
                    <span className="vc-brq-panel-name">{name}</span>
                    <Switch checked={isPluginEnabled(name)} onChange={() => togglePlugin(Plugins[name])} />
                    <button
                        className="vc-brq-panel-x"
                        title={t("Unpin")}
                        onClick={() => settings.store.pinned = pinned.filter(n => n !== name)}
                    >✕</button>
                </div>
            ))}

            <input
                className="vc-brq-panel-search"
                placeholder={t("Search for a plugin to pin...")}
                value={search}
                onChange={e => setSearch(e.currentTarget.value)}
            />
            {results.map(p => (
                <div key={p.name} className="vc-brq-panel-row">
                    <span className="vc-brq-panel-name">{p.name}</span>
                    <button
                        className="vc-brq-panel-pin"
                        onClick={() => {
                            settings.store.pinned = [...pinned, p.name];
                            setSearch("");
                        }}
                    >{t("Pin")}</button>
                </div>
            ))}
        </div>
    );
}

function PanelButton() {
    const [open, setOpen] = useState(false);
    const ref = useRef<HTMLDivElement>(null);

    useEffect(() => {
        if (!open) return;
        const onDown = (e: MouseEvent) => {
            if (!ref.current?.contains(e.target as Node)) setOpen(false);
        };
        document.addEventListener("mousedown", onDown);
        return () => document.removeEventListener("mousedown", onDown);
    }, [open]);

    return (
        <div ref={ref} className="vc-brq-panel-anchor">
            <button className="vc-brq-panel-button" title="BRQCord" onClick={() => setOpen(o => !o)}>
                <img src={BRQ_LOGO} alt="BRQ" width={20} height={20} />
            </button>
            {open && <Panel onClose={() => setOpen(false)} />}
        </div>
    );
}

let root: Root | null = null;
let container: HTMLDivElement | null = null;

export default definePlugin({
    name: "BRQPanel",
    description: "Adds a BRQ button in the top right corner where you can pin plugins and turn them on or off quickly.",
    authors: [BRQDevs.BRQ],
    tags: ["Utility", "Shortcuts"],
    enabledByDefault: true,
    settings,

    start() {
        container = document.createElement("div");
        container.id = "vc-brq-panel-root";
        document.body.appendChild(container);
        root = createRoot(container);
        root.render(<ErrorBoundary noop><PanelButton /></ErrorBoundary>);
    },

    stop() {
        root?.unmount();
        container?.remove();
        root = container = null;
    }
});
