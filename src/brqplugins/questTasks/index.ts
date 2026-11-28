/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { t } from "@brq/i18n";
import { openPluginModal } from "@components/settings/tabs/plugins/PluginModal";
import { getQueueableAutoCompleteQuests, hasEnabledAutoCompleteQuestTypes, processQuests } from "@equicordplugins/questify/utils/completion";
import { BRQDevs } from "@utils/constants";
import definePlugin from "@utils/types";
import { showToast } from "@webpack/common";

import Plugins from "~plugins";

export async function runQuestTasks() {
    if (!hasEnabledAutoCompleteQuestTypes()) {
        showToast({ text: t("Turn on the quest types you want in Questify settings first."), variant: "critical" });
        openPluginModal(Plugins.Questify);
        return;
    }

    const quests = getQueueableAutoCompleteQuests();
    if (!quests.length) {
        showToast({ text: t("No quests to complete right now."), variant: "default" });
        return;
    }

    showToast({ text: `${t("Started completing quests:")} ${quests.length}`, variant: "success" });
    await processQuests(quests, { autoComplete: true }).catch(e => showToast({ text: String(e), variant: "critical" }));
}

export default definePlugin({
    name: "QuestTasks",
    description: "Adds a Task Shortcut button to the BRQ panel that completes your available quests in one click using Questify.",
    authors: [BRQDevs.BRQ],
    tags: ["Utility"],
    dependencies: ["Questify"]
});
