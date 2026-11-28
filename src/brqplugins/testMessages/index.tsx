/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import "./styles.css";

import { ApplicationCommandInputType, ApplicationCommandOptionType, findOption, sendBotMessage } from "@api/Commands";
import { BRQDevs } from "@utils/constants";
import definePlugin from "@utils/types";
import { Message } from "@vencord/discord-types";
import { findByCodeLazy } from "@webpack";
import { FluxDispatcher, MessageCache, MessageStore, SnowflakeUtils } from "@webpack/common";

const createMessageRecord = findByCodeLazy(".createFromServer(", ".isBlockedForMessage", "messageReference:");

const LABEL = "رسالة تجريبية - TEST MESSAGE";
const testIds = new Map<string, string>();

function parseTime(value: string) {
    const relative = value.trim().match(/^(\d+)\s*([mhd])$/i);
    if (relative) {
        const unit = { m: 60e3, h: 3600e3, d: 86400e3 }[relative[2].toLowerCase()] ?? 60e3;
        return Date.now() - Number(relative[1]) * unit;
    }
    return Date.parse(value.trim().replace(" ", "T"));
}

function addTestMessage(channelId: string, content: string, name: string, avatar: string, time: number) {
    const id = SnowflakeUtils.fromTimestamp(time);
    const record: Message = createMessageRecord({
        id,
        channel_id: channelId,
        type: 0,
        content: `⚠️ **${LABEL}**\n${content}`,
        timestamp: new Date(time).toISOString(),
        edited_timestamp: null,
        author: {
            id: SnowflakeUtils.fromTimestamp(Date.now()),
            username: `${name} [TEST]`,
            global_name: `${name} [تجريبية]`,
            discriminator: "0",
            avatar: null,
            bot: false
        },
        attachments: [],
        embeds: [],
        mentions: [],
        mention_roles: [],
        reactions: [],
        components: [],
        flags: 0,
        pinned: false,
        tts: false,
        mention_everyone: false
    });
    if (avatar) record.author.getAvatarURL = () => avatar;

    const cache = MessageCache.getOrCreate(channelId);
    MessageCache.commit(typeof cache.insertInOrder === "function" ? cache.insertInOrder(record) : cache.merge([record]));
    MessageStore.emitChange();
    testIds.set(id, channelId);
}

function clearTestMessages(channelId?: string) {
    for (const [id, channel] of testIds) {
        if (channelId && channel !== channelId) continue;
        FluxDispatcher.dispatch({ type: "MESSAGE_DELETE", channelId: channel, id, mlDeleted: true });
        testIds.delete(id);
    }
}

export default definePlugin({
    name: "TestMessages",
    description: "Adds /testmsg to show a local test message in chat with your own name, picture and time. It is always marked as a test message and only you can see it.",
    authors: [BRQDevs.BRQ],
    tags: ["Chat", "Developers"],
    dependencies: ["CommandsAPI", "MessageAccessoriesAPI", "MessageDecorationsAPI"],

    commands: [
        {
            name: "testmsg",
            description: "Show a local test message in this chat (only you see it)",
            inputType: ApplicationCommandInputType.BUILT_IN,
            options: [
                { name: "text", description: "Message text", type: ApplicationCommandOptionType.STRING, required: true },
                { name: "name", description: "Display name", type: ApplicationCommandOptionType.STRING, required: false },
                { name: "avatar", description: "Picture link (https://...)", type: ApplicationCommandOptionType.STRING, required: false },
                { name: "time", description: "Time like 2026-11-20 14:30, or 30m / 2h / 3d ago", type: ApplicationCommandOptionType.STRING, required: false }
            ],
            execute: (opts, ctx) => {
                const timeText = findOption<string>(opts, "time", "");
                const time = timeText ? parseTime(timeText) : Date.now();
                if (Number.isNaN(time)) {
                    sendBotMessage(ctx.channel.id, { content: "Invalid time. Use 2026-11-20 14:30, or 30m / 2h / 3d." });
                    return;
                }
                addTestMessage(
                    ctx.channel.id,
                    findOption<string>(opts, "text", ""),
                    findOption<string>(opts, "name", "") || "Test User",
                    findOption<string>(opts, "avatar", ""),
                    time
                );
            }
        },
        {
            name: "testmsg-clear",
            description: "Remove the test messages from this chat",
            inputType: ApplicationCommandInputType.BUILT_IN,
            execute: (_, ctx) => clearTestMessages(ctx.channel.id)
        }
    ],

    renderMessageDecoration: ({ message }) => testIds.has(message.id)
        ? <span className="vc-brq-test-badge">TEST</span>
        : null,

    renderMessageAccessory: ({ message }) => testIds.has(message.id)
        ? <div className="vc-brq-test-strip">⚠️ {LABEL} · محلية وتظهر عندك بس</div>
        : null,

    stop() {
        clearTestMessages();
    }
});
