# Development

## What you need

- The .NET SDK 8 or later.
- Windows, to run the app and the UI tests. The code compiles and the logic tests run on Linux and macOS too.

The app is a Windows Forms program for .NET Framework 4.7.2. That is a deliberate choice: this version is part of every
supported Windows, so the whole app is one exe of about 300 KB, without an installer or a runtime to download.

## Commands

| Command | What it does |
| --- | --- |
| `./build.ps1` | Builds `artifacts/Sleeplipse.exe` |
| `./build.ps1 -Msix` | Also builds the package for the Microsoft Store |
| `./build.ps1 -Register` | Installs the package on this PC for a test, see [STORE.md](STORE.md) |
| `dotnet run --project src/Sleeplipse` | Builds and starts the app |
| `dotnet test tests/Sleeplipse.Tests` | The logic: timer, media, sunset, themes, languages |
| `dotnet test tests/Sleeplipse.UiTests` | Drives the real app on the screen. Takes a few minutes, needs the mouse |

## Where things are

```
src/Sleeplipse/
  Program.cs       start, single running copy
  App/             AppController ties everything together; tray icon, sunset, formats
  Core/            pure logic without Windows: timer, media timer, time choice, sunset plan
  Platform/        everything that talks to Windows: power, volume, media, settings, native calls
  Drawing/         themes, icons and the eclipse
  Controls/        buttons, sliders and the clock
  Forms/           windows; Forms/Pages has the pages of the main window
  Localization/    texts, one JSON file per language
  Testing/         only compiled into the test build
packaging/         manifest and images of the Store package
tests/             Sleeplipse.Tests (logic) and Sleeplipse.UiTests (the running app)
```

A few rules keep it simple:

- `Core` knows nothing about windows, the registry or the real clock. The time is always a parameter, so the tests can
  play a two-hour film in a millisecond.
- All native functions are declared in `Platform/NativeMethods.cs`.
- Windows and pages only show the state of `AppController` and call its methods. They do not talk to each other.
- Everything on the screen is measured in pixels at 100 % and goes through `Px()`.

## The test build

`dotnet build src/Sleeplipse -p:TestHooks=true` makes an exe that **never turns the PC off**: it writes the action to the file
named in `SLEEPLIPSE_ACTION_LOG` instead. It keeps its settings apart from the real app, under
`HKEY_CURRENT_USER\Software\Sleeplipse.Test`. The UI tests build and use it by themselves. None of that code is in the
normal exe.

To see every window in every language, set `SLEEPLIPSE_FIT` to a folder and start the test build. It saves pictures
there and lists the texts that did not fit in `fit.txt`.

## Adding a language

1. Copy `src/Sleeplipse/Localization/Languages/en.json` to the two-letter code of the language and translate it. Keep
   the placeholders such as `{0}` and the order of the lines.
2. Run both test projects. They find missing texts and texts that are too long.

Nothing else has to be changed: the app and the package find the file by themselves.

## Adding a theme

Add an entry to `Drawing/Palettes.cs` and its name, `theme.<id>`, to every language file. The tests check that the
colours are readable.

## Releasing a version

1. Change `Version` in `Directory.Build.props` and add the changes to `CHANGELOG.md`.
2. Commit, then push a tag with the same version:

   ```bash
   git tag v1.0.1
   ```

   ```bash
   git push origin v1.0.1
   ```

3. The *Release* workflow tests and builds that version and prepares a draft on the *Releases* page with the exe and its
   checksum. Look at it and press **Publish**.
4. The package for the Store is in the artifacts of the same workflow run, see [STORE.md](STORE.md).
