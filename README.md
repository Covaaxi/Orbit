<div align="center">

# Orbit

**Run, manage and launch many Roblox accounts at once — multi-instance, window layouts, performance tweaks and more.**

[![Download](https://img.shields.io/badge/Download-latest-5865F2?style=for-the-badge)](https://github.com/Covaaxi/Orbit/raw/main/download/Orbit.zip)
[![Discord](https://img.shields.io/badge/Discord-join-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/TCrVyjYhHr)
[![License](https://img.shields.io/badge/License-GPL--3.0-blue?style=for-the-badge)](LICENSE)

</div>

---

Orbit is a free, all-in-one Roblox account manager and multi-instance launcher for Windows. Add all your accounts once, launch as many as you want at the same time, and arrange their windows neatly over your screen — plus FPS/graphics tweaks, a RAM cleaner, presets, anti-AFK and a built-in macro recorder.

Useful for grinding, trading, holding items on alt accounts, or just keeping all your accounts in one place and launching them with one click.

> It is **100% free** — every feature, no paywalls, no ads. The full source is included, so you can read and check exactly what it does.

## ✨ Features

**👥 Accounts**
- Log in with a browser, add several with `username:password`, or paste / import / drag-drop cookies (bulk)
- Groups, aliases, notes, saved passwords, profile pictures
- A game per account, search, sorting, your own order
- Edit many accounts at once, view details of many at once (age, Robux, Premium)
- Live status: in game / online / offline
- List view and Cards view
- Startup check: tells you which accounts got signed out

**🚀 Launching**
- Join a game, a specific server (Job ID), a private server, or follow a player
- Search a game by name, pick a server by players / ping / FPS, or random
- Launches like Roblox Account Manager — no "human verification" on join
- Delay between accounts, max-windows limit, auto-close previous window
- Server browser: get many accounts into the **same** server
- Auto-relaunch watcher, Launch all / Stop all

**🪟 Multi-instance & window layout**
- Run many Roblox windows at once
- Automatic grid, custom rows/columns, or fixed size
- Scale, gaps, margins, borderless, always-on-top, multi-monitor
- Pin a window to an exact spot, rename windows to account names
- Live preview, auto-capture, global hotkeys

**⚡ Performance**
- FPS cap + graphics presets (quality, textures, anti-aliasing, grass, sky, API…)
- CPU priority + minimize all
- RAM cleaner (like Mem Reduct): clean now or auto-clean over a limit

**💾 Presets**
- Save your whole setup — accounts, games, window layout, settings
- One click restores everything, or run it automatically at startup

**🛠️ Extras**
- Anti-AFK (stops idle kicks, without interrupting auto-hatch / auto-farm)
- Macro recorder (record & replay mouse + keyboard, like TinyTask)
- Dark / light theme, start with Windows

**🔒 Open & safe**
- Open source — the full source code is included
- Your accounts are encrypted (Windows or your own password) and stored only on **your** PC
- Your data is never uploaded anywhere — the app only talks to Roblox itself
- Automatic backups

## ⬇️ Download & install

1. **[⬇️ Download Orbit.zip](https://github.com/Covaaxi/Orbit/raw/main/download/Orbit.zip)** (direct download).
2. Extract the whole folder somewhere (for example your Desktop).
   *Tip: if Windows shows a "protected your PC" warning, right-click the ZIP → Properties → tick "Unblock" → OK, then extract again.*
3. Double-click **`Install Orbit.bat`**. It installs the app into your user profile (no admin needed), puts a shortcut on your Desktop and in the Start menu, and adds an entry to *Add or remove programs*. If `Orbit.exe` isn't in the folder yet, it's built first with the C# compiler already in Windows 10/11 — nothing to download.
4. From then on, launch **Orbit** from the Start menu or the desktop shortcut.

> Prefer not to install? Just run **`START HERE - Build and Run.bat`** to build and start it in place, or run `Orbit.exe` directly.
> To remove it later: *Add or remove programs → Orbit → Uninstall* (your saved accounts are kept unless you choose to delete them).

The `Help` page inside the app explains every button and option.

## ⚠️ Warning — use at your own risk

Running multiple Roblox clients and automating input (multi-instance, anti-AFK, macros) is against Roblox's rules and **can get accounts moderated**. Roblox's anti-cheat team has said multiple clients may be treated as abusive, and Roblox can change the client at any time and break this.

- Use **your own accounts** and accept the risk.
- A cookie is a login — never share your cookies or your `accounts.dat` file.
- Add a **verified email + 2-step verification** to every account. Roblox can lock accounts used a lot from one PC, and with an email you can always recover them.

Not affiliated with Roblox Corporation, Roblox Account Manager or OpenMultiBoxing. No code from those projects is used.

## ❓ FAQ

**Is it free?**
Yes, 100% free. Every feature, no paywalls, no ads. Donations are welcome but never required.

**Is it open source?**
Yes — the full source code is in the download and this repo, so you can read and check exactly what it does.

**Will I get banned?**
Running multiple accounts and automating input is against Roblox's rules and is always at your own risk. Use your own accounts, and add a verified email + 2-step so you can recover a locked account.

**Are my accounts / passwords safe?**
Your accounts are encrypted and stored only on your own PC (optionally behind your own password). Nothing is ever uploaded to us or anyone — the app only talks to Roblox itself.

**Why does the RAM cleaner ask for admin?**
Clearing Windows' memory needs administrator rights — that's a Windows rule. Only a tiny helper runs as admin; say no and it still trims the Roblox windows.

**I used to get "human verification" when joining — is that fixed?**
Yes. The app launches like Roblox Account Manager, so accounts aren't asked to verify on join. Keep the launch method on "roblox-player link" (Settings).

**My antivirus flagged it?**
It automates windows and input, which some antivirus flags as a false positive. The source is included so you can verify it — add an exclusion if needed.

## 💬 Support & community

- 💖 Donate: **[buymeacoffee.com/rbxmultihub](https://buymeacoffee.com/rbxmultihub)** — keeps the project going, totally optional.
- 💬 Discord: **[discord.gg/TCrVyjYhHr](https://discord.gg/TCrVyjYhHr)** — announcements, update logs, help and support tickets.

## 🔏 Code signing

Free code signing for Windows builds is provided by [SignPath.io](https://signpath.io), with a certificate issued by the [SignPath Foundation](https://signpath.org). The signed executable is built in the open by the [GitHub Actions workflow](.github/workflows/build.yml), straight from the source in this repository.

## 📄 License

Released under the **GNU GPL-3.0** license. See [LICENSE](LICENSE).
