<div align="center">

<img src="docs/previews/icon.png" width="112" alt="Glasello icon">

# Glasello

A macOS look for Windows 10 and 11: menu bar, Dock, Launchpad, Genie animation and island notifications.

**[Download for Windows](https://github.com/nchavezs/glasello/releases/latest/download/Glasello-Setup.exe)** · [What's new](https://github.com/nchavezs/glasello/releases/latest) · [Report a problem](https://github.com/nchavezs/glasello/issues)

![Desktop with the menu bar and the Dock](docs/previews/desktop.jpg)

</div>

## What it does

- **Menu bar.** The active app and its menu, tray icons, media player, Wi‑Fi, sound, battery, a calendar and a control center.
- **Dock.** Icons grow under the pointer. It shows window previews, can hide by itself and lets you change any icon.
- **Launchpad.** All your apps in a grid instead of the Start menu. Type to search apps and files.
- **Genie.** Windows come out of their icon and go back to it when you open, minimize, restore or close them.
- **Notifications.** Windows notifications come out at the top, in an island.

Turn each part on or off on its own. Pick Liquid Glass, blur, semi-transparent or solid, in light or dark. Glasello is in English and Spanish, and follows the language of Windows.

| | |
|---|---|
| ![Dock with magnified icons](docs/previews/dock.jpg) | ![Genie animation](docs/previews/genie.webp) |
| ![Launchpad](docs/previews/launchpad.jpg) | ![Control center](docs/previews/control-center.jpg) |
| ![Calendar](docs/previews/calendar.jpg) | ![Settings window](docs/previews/settings.png) |

### Recommended apps

*Settings → Apps* installs two programs from other projects with one button:

- **[Arke](https://github.com/Koimsurai/Arke)**, a file explorer. It comes already set up and opens folders instead of File Explorer.
- **[HyperTask](https://github.com/duanjiangDJ/HyperTask)**, a light task manager. It opens instead of the one in Windows. Remove it, or uninstall Glasello, and the usual one comes back.

## Requirements

| | Windows 11 | Windows 10 (1809 or later) |
|---|---|---|
| Menu bar, Dock, Launchpad, notifications | Yes | Yes |
| Liquid Glass | Bends what is behind it | Blurs it, without bending |
| Genie | Yes | Yes, except in Firefox |

You need a 64-bit Intel or AMD PC. ARM isn't supported. You don't need [Windhawk](https://windhawk.net); if you have it, both work together.

## Install

1. Download [Glasello-Setup.exe](https://github.com/nchavezs/glasello/releases/latest/download/Glasello-Setup.exe) and open it. It asks for administrator permission.
2. Windows may say "Windows protected your PC", because the installer has no paid certificate. Choose *More info → Run anyway*.
3. Open the settings from the first menu of the bar, or from Start.

Turn off other programs that change the taskbar, the Start menu or notifications first, so they don't clash.

**Update:** *Settings → About → Check now*. It only installs files that carry this project's signature.

**Turn off:** *Settings → About → Turn everything off*. Windows goes back to its usual look and your settings are kept.

**Uninstall:** *Windows Settings → Apps → Glasello*.

## Privacy

Glasello has no account, no telemetry and no log. What it sees on your screen stays in memory: the pictures of your windows that the animations use are never saved or sent.

It goes online only for these things:

- **Updates**, when you press *Check now*.
- **Windows symbols.** Its engine, Windhawk's, downloads Microsoft's public symbol files for your version of Windows, to know where to connect.
- **Icons.** The first time, it downloads the Launchpad, Finder and Trash icons from public GitHub repositories. You can turn this off.
- **Recommended apps**, when you press *Download*. They come from their GitHub pages, and Glasello checks that each file is the expected one.
- **Icon search**, when you ask for it. It sends the app's name to public catalogs such as Steam, the Microsoft Store and Wikipedia. If you add your own AI key, the name also goes to that service.

It keeps on your PC, and only there, your settings, the icons you choose, and how many times you open each app from the Launchpad, for its list of frequent ones.

## Something wrong?

[Open an issue](https://github.com/nchavezs/glasello/issues) with your Windows version and what you were doing. Issues are public: check any picture before you attach it.

## Build

```
python app/build.py
```

You need Python 3, [Windhawk](https://windhawk.net) for its compiler, Visual Studio Build Tools with C++ and the .NET SDK. The installer ends up in `app/out/`.

| Folder | What's there |
|---|---|
| `mods/` | The menu bar, Dock, Launchpad, Genie and notifications, in C++ |
| `app/settings/` | The settings window, in C# |
| `app/installer/` | The installer, in C# |
| `app/service/` | The Windows service that starts everything, in C++ |
| `app/engine/` | The changes to the Windhawk engine |
| `update/` | The latest version and its signature, for *Check now* |

The comments in the code are in Spanish. On your PC, the program folder is still called `macOS Suite`, its old name.

## Credits

Made by [nchavezs](https://github.com/nchavezs). If you like it, [buy me a coffee](https://buymeacoffee.com/nchavezs).

It is built on the work of others:

- **Engine:** [Windhawk](https://github.com/ramensoftware/windhawk), by Michael Maltsev (GPL-3.0). The changes are in `app/engine/build_engine.py`.
- **Dock:** *MacOS Style Dock*, by Zach Vaughn (GPL-3.0), with code by m417z.
- **Genie:** *MacOS Minimize Animation*, by Abdullah Masood, with contributions by Potassiumuncher and MrCrustyToast (MIT).
- **Launchpad:** *Fullscreen Start*, by Rafael Mendes and Antigravity (MIT).
- **Menu bar:** follows the approach of *Mac Island & Dock*, by caliberda (GPL-3.0).
- **Notifications:** *Notify Enhanced*, by neel0012-r (GPL-3.0), with code from *Compact Notifications*, by Wheatlay, and *Notifications placement*, by m417z (GPL-3.0).

## License

Free software, under [GPL-3.0](LICENSE). Glasello is not a product of Windhawk, Microsoft or Apple.
