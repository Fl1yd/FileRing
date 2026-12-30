# Installer

One project, two programs. With the archive inside it is `FileRing-setup.exe`, without it
`uninstall.exe`, which goes into the app folder. `build.ps1 setup` builds both.

| File | What it does |
|---|---|
| `SetupWindow` | the window and the order of steps: install, update, remove |
| `SetupRing.cs` | a ring instead of a progress bar |
| `AppFolder.cs` | the app's files: unpack, update, delete |
| `AppProcess.cs` | close and start the app |
| `SystemRecords.cs` | the Windows app list, shortcuts, cleanup after removal |

Colors, button style, icons and key shapes come from `src`, we don't make our own.

## Rules

- Written on .NET Framework 4.8: every Windows has it, and the installer starts right away without
  unpacking anything. That is why tests include `AppFolder.cs` as a file, not as a project.
- Delete only the files from `data\files.txt` and `data` itself. The user's files may be next to them.
- The ring key and autostart are written to `data\settings.json` only on the first install. On update
  we don't touch the settings and don't ask for the key.
- The app itself turns on the right-click menu and autostart when it starts, and removes them on
  `--remove`.
- Explorer holds the menu library: on update we rename it, on removal it is deleted at the next
  Windows sign-in.
- ⚠️ `uninstall.exe` deletes itself only after the window is closed.

## What is intentionally absent

- Administrator rights and `Program Files`: the app keeps its settings next to itself.
- A signature: without a paid certificate Windows warns about an unknown publisher.
