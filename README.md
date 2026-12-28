<p align="center">
  <img src="src/Sleeplipse/Assets/logo.svg" width="96" alt="">
</p>

<h1 align="center">Sleeplipse</h1>

<p align="center">
  A sleep timer for Windows. Pick a time, start a film and fall asleep: the PC turns itself off.
</p>

<p align="center">
  <img src="docs/images/sleeplipse.png" alt="The main window, a running timer and the small moon popup" width="100%">
</p>

## What it does

- **Turn off at a time you pick.** Turn the hands of the clock with the mouse or its wheel, press 15, 30, 60 or 90,
  or type minutes (`45`) or a time (`23:30`).
- **Turn off when the media ends.** Sleeplipse sees what your browser or player tells Windows. A pause postpones the
  end, and closing the media stops the timer.
- **Turn off after several videos**, up to eight, when the next one starts by itself.
- **Shut down, sleep or hibernate.** A warning appears one minute before, over all windows, with "+10 min" and
  "Cancel".
- **Sunset.** Over the last minutes the sound gets quieter and the screen darker. Both come back afterwards.
- **A small popup** that stays on top: a moon on its way to an eclipse, or a classic bar. OLED protection leaves only
  a faint sun.
- **Nine themes**, light and dark, and **18 languages**.

It is one small file. It needs no account and no administrator rights, and it does not use the network.

> **"Shut down" does not save your work.** It closes programs without asking, because a "Save changes?" question would
> keep the PC on all night. Save first, or choose "Sleep" or "Hibernate": then your programs stay as they are.

## Install

Windows 10 (1809 or later) or Windows 11.

1. Download `Sleeplipse.exe` from the [latest release](../../releases/latest).
2. Put it wherever you like and start it. Nothing is installed.

The exe has no paid signature, so Windows may warn about an unknown publisher: choose **More info**, then
**Run anyway**. You can compare the file with the published `Sleeplipse.exe.sha256`:

```powershell
Get-FileHash Sleeplipse.exe
```

To remove it, exit the app and delete the file. The settings are in the registry under `HKEY_CURRENT_USER\Software\Sleeplipse`.

## Build it yourself

With the [.NET SDK](https://dotnet.microsoft.com/download) 8 or later on Windows:

```powershell
./build.ps1
```

The result is `artifacts/Sleeplipse.exe`. If Windows does not allow scripts, use
`powershell -ExecutionPolicy Bypass -File build.ps1`.

More: [how the code is organised, tests, languages and themes](docs/DEVELOPMENT.md) ·
[publishing in the Microsoft Store](docs/STORE.md) · [plans](docs/ROADMAP.md)

## Good to know

- Media works with programs that report to Windows what they play. If the title is in the volume flyout of Windows,
  Sleeplipse can see it. Live streams have no end to wait for.
- If the PC was asleep when the time came, the timer is cancelled. It never turns off by surprise after waking up.
- After a pause of 30 minutes the timer gives up, because you are probably awake.

## Privacy

Sleeplipse collects nothing and sends nothing: [privacy policy](PRIVACY.md).
Found a security problem? See [SECURITY.md](SECURITY.md).
