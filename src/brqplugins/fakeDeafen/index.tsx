/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { playAudio } from "@api/AudioPlayer";
import { sendBotMessage } from "@api/Commands";
import { definePluginSettings } from "@api/Settings";
import { UserAreaButton, UserAreaRenderProps } from "@api/UserArea";
import { BRQDevs } from "@utils/constants";
import definePlugin, { OptionType } from "@utils/types";
import { MediaEngineStore, React, UserStore, VoiceActions, VoiceStateStore } from "@webpack/common";

const settings = definePluginSettings({
    fakeDeafen: {
        type: OptionType.BOOLEAN,
        description: "Show you as deafened to others while you can still hear.",
        default: true
    },
    fakeMute: {
        type: OptionType.BOOLEAN,
        description: "Show you as muted to others while Fake Deafen is on.",
        default: true
    }
});

let active = false;
let voiceManager: { channelId: string | null; forceUpdate(): void; } | null = null;
const debug = { sent: 0, lastMute: false, lastDeaf: false, lastAt: 0, resend: "none" };

function resendVoiceState() {
    const id = UserStore.getCurrentUser()?.id;
    if (!id || !VoiceStateStore.getVoiceStateForUser(id)?.channelId) return;
    if (voiceManager?.channelId) {
        debug.resend = "forceUpdate";
        voiceManager.forceUpdate();
        return;
    }
    debug.resend = "toggleSelfMute";
    VoiceActions.toggleSelfMute();
    setTimeout(() => VoiceActions.toggleSelfMute(), 300);
}

function FakeDeafenIcon({ className }: { className?: string; }) {
    return (
        <svg className={className} width="20" height="20" viewBox="0 0 24 24">
            <path
                fill="currentColor"
                d="M12 3a9 9 0 0 0-9 9v7a2 2 0 0 0 2 2h1a2 2 0 0 0 2-2v-4a2 2 0 0 0-2-2H5v-1a7 7 0 0 1 14 0v1h-1a2 2 0 0 0-2 2v4a2 2 0 0 0 2 2h1a2 2 0 0 0 2-2v-7a9 9 0 0 0-9-9Z"
            />
            {active && <path fill="var(--status-danger)" d="M22.7 2.7a1 1 0 0 0-1.4-1.4l-20 20a1 1 0 1 0 1.4 1.4Z" />}
        </svg>
    );
}

function FakeDeafenButton({ iconForeground, hideTooltips, nameplate }: UserAreaRenderProps) {
    const [, forceUpdate] = React.useReducer(x => x + 1, 0);

    return (
        <UserAreaButton
            tooltipText={hideTooltips ? void 0 : active ? "Fake Deafen: On" : "Fake Deafen: Off"}
            icon={<FakeDeafenIcon className={iconForeground} />}
            role="switch"
            aria-checked={active}
            redGlow={active}
            plated={nameplate != null}
            onClick={() => {
                active = !active;
                playAudio(active ? "deafen" : "undeafen");
                resendVoiceState();
                MediaEngineStore.emitChange();
                forceUpdate();
            }}
        />
    );
}

export default definePlugin({
    name: "FakeDeafen",
    description: "Adds a button next to mute and deafen that makes you look deafened to others while you still hear everything.",
    authors: [BRQDevs.BRQ],
    tags: ["Voice"],
    dependencies: ["UserAreaAPI", "CommandsAPI", "AudioPlayerAPI"],
    settings,

    patches: [
        {
            find: ".PRESENCE_UPDATE,{status:",
            replacement: {
                match: /self_mute:(\i),self_deaf:(\i),self_video:/,
                replace: "self_mute:$self.mute($1),self_deaf:$self.deaf($2),self_video:"
            }
        },
        {
            find: "computeVoiceFlags(",
            replacement: {
                match: /computeVoiceFlags\((\i),(\i)\){/,
                replace: "$&$self.setVoiceManager(this);"
            }
        },
        {
            find: "isSelfMutedTemporarily(),selfDeaf:",
            replacement: {
                match: /selfMute:(\i\.\i\.isSelfMute\(\)\|\|\i\.\i\.isSelfMutedTemporarily\(\)),selfDeaf:(\i\.\i\.isSelfDeaf\(\))/,
                replace: "selfMute:$self.showMute($1),selfDeaf:$self.showDeaf($2)"
            }
        }
    ],

    showMute: (real: boolean) => real || active && settings.store.fakeMute,
    showDeaf: (real: boolean) => real || active && settings.store.fakeDeafen,

    mute(real: boolean) {
        debug.sent++;
        debug.lastAt = Date.now();
        return debug.lastMute = real || active && settings.store.fakeMute;
    },
    deaf(real: boolean) {
        return debug.lastDeaf = real || active && settings.store.fakeDeafen;
    },
    setVoiceManager(manager: typeof voiceManager) {
        voiceManager = manager;
    },

    commands: [
        {
            name: "fakedeafen-debug",
            description: "Show Fake Deafen debug info",
            execute: (_, ctx) => {
                const id = UserStore.getCurrentUser()?.id;
                const state = id ? VoiceStateStore.getVoiceStateForUser(id) : null;
                sendBotMessage(ctx.channel.id, {
                    content: [
                        `active: ${active}`,
                        `in voice: ${!!state?.channelId}`,
                        `voice manager hooked: ${!!voiceManager} (channel ${voiceManager?.channelId ?? "none"})`,
                        `voice updates sent through patch: ${debug.sent}`,
                        `last sent: mute=${debug.lastMute} deaf=${debug.lastDeaf} ${debug.lastAt ? `${Math.round((Date.now() - debug.lastAt) / 1000)}s ago` : ""}`,
                        `last resend method: ${debug.resend}`,
                        `server says: selfMute=${state?.selfMute} selfDeaf=${state?.selfDeaf}`
                    ].join("\n")
                });
            }
        }
    ],

    userAreaButton: {
        icon: FakeDeafenIcon,
        render: props => <FakeDeafenButton {...props} />
    },

    stop() {
        if (!active) return;
        active = false;
        resendVoiceState();
    }
});
