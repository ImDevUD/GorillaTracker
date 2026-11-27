# GorillaTracker

Let your friends follow you in Gorilla Tag.

A BepInEx mod + Discord bot: your room code, map, mode and player count show up **live in Discord**, and friends get a DM when you join a new room.

➕ **Add the bot to your server:** https://discord.com/oauth2/authorize?client_id=1575185523222253629&scope=bot+applications.commands&permissions=84992

👤 **Add it to your account (commands in DMs):** https://discord.com/oauth2/authorize?client_id=1575185523222253629&integration_type=1&scope=applications.commands

⬇️ **Download the mod:** https://github.com/ImDevUD/GorillaTracker/releases

> **Only download GorillaTracker from [this repository's Releases](https://github.com/ImDevUD/GorillaTracker/releases).**
> Copies on other websites or mod managers are reuploads made without permission and may be modified.

## Features
- **Live tracker:** one Discord message that updates itself with your room code, map, mode, players and region.
- **🔔 Notify:** friends get a DM with your room code every time you join a new room (no spam).
- **Link from the game:** press **T**, click **Paste**, then **Link**. No config files.
- **One settings panel:** `/tracker-settings` for colors, emoji, layout, shown info, banner and the DM text.
- **Works in DMs too:** in DMs and group chats friends can press **🔄 Refresh** or **📡 Live in my DMs** for a tracker that updates by itself.
- **Only you:** the mod only sends your own room. Nothing about other players, no gameplay advantage.

## Install
1. Put `GorillaTracker.dll` into your plugins folder
2. Add the bot to your server
3. In Discord type `/link` and copy your token
4. In game press **T** → **Paste** → **Link**
5. Type `/tracker` in a channel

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
