# Talking to Windows

Windows functions are declared only in `NativeMethods.cs`, and only the neighboring classes call
them. Coordinates here are in real screen pixels, not in WPF units.

- `KeyWatcher` listens to the keyboard via Raw Input. It polls the mouse wheel on a timer and only
  when the wheel is the chosen key: Raw Input would also send every mouse movement.
- `SingleInstance`: Explorer launches a copy of the app per file, the extra ones hand it to the first.
- `FileClipboard`: the finished file goes to the clipboard, files and screenshots come from it. Tests
  don't touch the real clipboard: it holds what the user copied.
- `Registration` and `ContextMenu`: the only things left outside the app folder. Add a new entry
  together with its removal.
- The right-click menu is drawn by the `explorer/` library inside Explorer. `MenuText` prepares its
  items and sizes, `MenuServer` sends them, `MenuProtocol` describes the reply format. If the app is
  closed, the menu comes from `data\menu`, without sizes.
- A menu item launches a copy of the app with the action as an argument (`Operation.ToArgument`), and
  the job starts at once. "Open in the app" passes only the files.
- Keep the library thin: its errors and delays land on Explorer. Explorer picks up a new version only
  after it restarts.

## Intentionally absent

- Keyboard hooks (`SetWindowsHookEx`) and injection into other processes: security software flags
  them. Explorer loads the menu library itself, from a registry entry.
- Entries for all users: they need administrator rights.
