# Flux

A lightweight Roblox launcher for Windows with profiles, an FPS cap, allowlisted FFlags and cosmetic mods.

> Flux is not affiliated with or endorsed by Roblox. It edits Roblox files and settings, so use it at your own risk.

## Features

- **Profiles:** save separate FPS caps and FFlags, and Flux remembers the last one you used
- **FPS cap:** applied when you launch
- **FFlags:** pick from a list with short descriptions
- **Mods:** custom cursor, death sound and font, each with a reset button

## Install

1. Download `Flux.exe` from the [Releases](../../releases) page.
2. Run it. Windows SmartScreen may warn you because the app isn't signed.

You need Windows and the normal Roblox Player installed, run at least once. The Microsoft Store version isn't supported.

## Usage

1. Add a profile with a name and FPS cap.
2. Set any FFlags or mods you want.
3. Close Roblox completely, then click **Launch**.

## Good to know

- Launching replaces Roblox's `ClientAppSettings.json` with your profile's FFlags.
- Roblox ignores FFlags that aren't on its allowlist, and the list can change.
- Roblox updates can undo changes. Just launch from Flux again.
- To undo mods, click **Reset** for each, then launch once before deleting Flux.
- Flux stores its data in `%LocalAppData%\Flux`.

## Build from source

Install Visual Studio with the **.NET desktop development** workload, open the project and press **F5**.
