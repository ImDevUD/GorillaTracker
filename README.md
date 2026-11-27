# GorillaTracker

A BepInEx mod + Discord bot that lets your friends follow **you** in Gorilla Tag.
Your room code, map, mode and player count show up live in Discord, and followers get a DM
when you join a new room.

> **Only download GorillaTracker from [this repository's Releases](https://github.com/ImDevUD/GorillaTracker/releases).**
> Copies on other websites or mod managers are reuploads made without permission and may be modified.

## Features

- **Live tracker:** One Discord message that updates itself: room code, map, mode, players, region,
  how long you've been in the room and when you were last seen.
- **🔔 Notify:** Friends press Notify and get a DM with your room code when you join a new room.
  No spam: you must stay 10 seconds, and there are at least 60 seconds between DMs.
- **One settings panel:** `/tracker-settings` for colors, status emoji, compact or detailed layout,
  which info is shown, title, description, banner, thumbnail and the follower DM text.
- **Link from the game:** Press **T**, click **Paste**, then **Link**. No config files.
  The bot DMs you when you link or unlink.
- **Works in DMs too:** Add the bot to your account and use every command in DMs and group chats.
- **📡 Live in my DMs:** On a tracker posted in a DM or group DM, friends press this button once and the bot
  sends them a tracker in their own DM with GorillaTracker that stays live.
- **Only you:** The mod only sends your own room. It never reads or sends anything about other players
  and gives no gameplay advantage.

## Where is the tracker live?

Discord only lets a bot keep a message live in places **the bot is a member of**.
Everywhere else a bot can only answer the command, and that answer can't be kept up to date.

| Where you type `/tracker` | What you get |
|---|---|
| A server **with** the bot | ✅ Live forever, everyone in the channel sees it |
| Your DM with GorillaTracker | ✅ Live forever |
| A server **without** the bot | ➕ An **Add GorillaTracker to this server** button. Add it once, then `/tracker` is live forever |
| A DM or group DM with friends | 📸 Your room right now. Anyone can press **🔄 Refresh** to update it, **📡 Live in my DMs** for one that updates by itself, or **🔔 Notify** for a DM on every new room |

So for a tracker everyone sees live: **add the bot to your server** and post it there.

## Install

1. Install **BepInEx 5** for Gorilla Tag.
2. Download the latest zip from [Releases](../../releases).
3. Put `GorillaTracker.dll` into `Gorilla Tag\BepInEx\plugins`.
4. Add the bot to your Discord server:
   [**Add to Server**](https://discord.com/oauth2/authorize?client_id=1575185523222253629&scope=bot+applications.commands&permissions=84992)
   · optional: [**Add to My Apps**](https://discord.com/oauth2/authorize?client_id=1575185523222253629&integration_type=1&scope=applications.commands)
   (commands in DMs and group chats)
5. In Discord type `/link`, triple-click the token and copy it.
6. Start the game, press **T** on your keyboard, click **Paste**, then **Link**.
7. Type `/tracker` in a channel of a server that has the bot (see [Where is the tracker live?](#where-is-the-tracker-live)).

## T window (PC screen)

| Input | Action |
|---|---|
| **T** | Open / close the window |
| **Paste** → **Link** | Paste your `/link` token and link |
| **Unlink** | Disconnect (your tracker shows "Link not found" and the bot DMs you) |
| Drag the title bar | Move the window (the position is remembered) |

The key can be changed in `BepInEx\config\com.imdevud.gorillatracker.cfg` (`[Menu] Key`).

## Discord commands

| Command | What it does |
|---|---|
| `/tracker` | Post your tracker here (again = move it to the bottom). Live in servers with the bot and in your DM with the bot |
| `/tracker-settings` | One panel for every setting |
| `/tracker-delete [everywhere]` | Delete your tracker (followers are kept) |
| `/status [user]` | Where is someone right now (only you see it) |
| `/notify [user]` | Get a DM when they join a new room; again = off; no user = who you follow |
| `/followers` | Who gets your room DMs |
| `/link` · `/link-reset` | Get your token · make a new one (the old one stops working) |
| `/help` | All commands |

`/tracker`, `/tracker-settings` and `/tracker-delete` need **Manage Messages** by default
(server admins can change this under Server Settings → Integrations).

## What the mod sends

Every second the mod reads **your own** room from Photon and, when something changes or every 30 seconds,
sends this to the bot: room code, your in-game name, player count, max players, game mode, map,
region and whether the room is public. When you close the game it sends "offline".
Nothing about other players is read or sent.

## Building

Open `GorillaTracker/GorillaTracker.csproj` and set `GamePath` to your Gorilla Tag folder, or run
`dotnet build -c Release -p:GamePath="...\Gorilla Tag"`. A Release build copies the DLL into
`BepInEx\plugins\GorillaTracker`.

## License

All rights reserved. You may use the mod for free and show it in videos and streams with credit.
You may not reupload or redistribute it. See [LICENSE](LICENSE).

Not affiliated with Another Axiom.
