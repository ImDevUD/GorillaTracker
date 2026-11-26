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
- **Works in DMs too:** Add the bot to your account and use the commands in DMs and group chats.
- **Only you:** The mod only sends your own room. It never reads or sends anything about other players
  and gives no gameplay advantage.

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
7. Type `/tracker` in a channel.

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
| `/tracker` | Post your live tracker here (again = move it to the bottom) |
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
