/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { sendBotMessage } from "@api/Commands";
import { isPluginEnabled, plugins } from "@api/PluginManager";
import { BRQ_INVITE_URL } from "@brq/links";
import { BRQDevs } from "@utils/constants";
import definePlugin from "@utils/types";

export default definePlugin({
    name: "BRQInfo",
    description: "Adds a /brq command that shows how many plugins are loaded and enabled.",
    authors: [BRQDevs.BRQ],
    dependencies: ["CommandsAPI"],
    commands: [
        {
            name: "brq",
            description: "Show BRQCord info",
            execute: (_, ctx) => {
                const names = Object.keys(plugins);
                const enabled = names.filter(isPluginEnabled).length;
                sendBotMessage(ctx.channel.id, {
                    content: `**BRQCord** is running. ${names.length} plugins loaded, ${enabled} enabled.
Support server: ${BRQ_INVITE_URL}`
                });
            }
        }
    ]
});
