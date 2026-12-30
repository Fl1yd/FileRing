# FileRing

A file helper for Windows. You drag a file, hold Shift, a ring of actions opens around the mouse, and you
drop the file on the one you need. The result lands next to the original. Its main job is compressing
video without uploading it to someone else's site. The code is open.

## Map

```
src/
  Program.cs, App.xaml.cs   entry point, puts the parts together
  Core/       texts, settings, log, the data folder, error codes
  Media/      what a file is, what is inside, what to do with it, how to name the result
  Encoding/   bitrates, ffmpeg arguments and runs            → has its own CLAUDE.md
  Pictures/   pictures, through Magick.NET
  Documents/  PDF, Office, books and text                    → has its own CLAUDE.md
  Jobs/       work on one file, and the queue
  Ring/       the ring: menu, geometry, drawing, showing     → has its own CLAUDE.md
  Shell/      ties to Windows: keys, mouse, registry, tray   → has its own CLAUDE.md
  Views/      window with keys, PDF pages, settings, cards, tray menu; the look is in Theme/
explorer/     library for Explorer: right-click menu with sizes, described in src/Shell
setup/        installer and uninstaller                      → has its own CLAUDE.md
tests/        same folders as in src
LICENSE       GPL-3.0, goes to dist as licenses\FileRing.txt
licenses/     licenses of third-party parts, shipped in dist with the app
.sdk/ .cache/ tools and cache, can be deleted and downloaded again
dist/         the finished app
release/      the same app as an archive and an installer
docs/         pictures for README.md, the Russian ones are in ru/
README.ru.md  README.md in Russian, change both together
TODO.md       what is planned but not there yet
```

## Commands

```
.\build.ps1                    the finished app in dist\
.\build.ps1 portable           an archive of it in release\, without the data folder
.\build.ps1 setup              both the archive and the installer in release\
.\build.ps1 test               all tests, about 40 seconds
.\build.ps1 test RingLayout    only tests with this word in the name
.\build.ps1 format             formatting by .editorconfig
```

Build only through `build.ps1`: it keeps the caches inside the folder. Bare `dotnet` litters your profile.
It downloads the .NET SDK and ffmpeg itself if they are missing. Versions and checksums are in the script.

## Rules

- The original never changes. We write to `data\tmp` and at the end move the result next to the original
  under a free name.
- A pasted screenshot has no original on disk: it sits in `data\tmp`, and the result goes to the Pictures
  folder. That is why the result name comes from `SourceFile.NamePath`, not from `Path`.
- The app writes nothing outside its folder except the registry entries in `Shell/Registration.cs`.
  The installer creates and removes the shortcuts and the entry in the list of apps.
- Every word the user sees is in `Core/Texts.cs` (the installer has `SetupTexts.cs`), in Russian and English
  at once. Markup uses `{views:Word Name}`, so labels change together with the language.
  An expected failure is a `JobException` with a code, and its words are in the same place.
- Everything else is in English: comments, docs, test names.
- Colors and sizes only in `Views/Theme/Tokens.xaml`.
- A megabyte is a million bytes, as on websites. Explorer shows slightly less.

## Style

- Names are whole words, in lambdas too. More than two parameters: each on its own line.
- A blank line between logical chunks and before the last `return`.
- A comment answers "why". `⚠️` is only for a trap that has already caught someone.
- Numbers live in constants, with a note on where they come from.
- A test name is a statement. The comment above it says what breaks for the user without the test.

## How to check

- Rules and real files: `build.ps1 test`.
- Looks: the `WindowTests` test draws the windows into
  `.cache\build\bin\FileRing.Tests\debug_win-x64\data\pictures`, nothing appears on screen.
- Dragging: by hand from Explorer. Before running from `dist`, set `Autostart` and `ContextMenu` to `false`
  in `dist\data\settings.json`, then the registry stays untouched.

## Intentionally absent

- A single exe instead of a folder: it would unpack itself into the Windows temp folder.
- Auto-update.
- H.265 and AV1 output: they do not open everywhere.
- An item in the top-level Windows 11 menu: it needs a signed package.
