# Ring

| File | What it does |
|---|---|
| `RingMenu.cs` | which actions to show for these files |
| `RingLayout.cs` | where each segment is and which one is under the mouse |
| `RingLabel.cs` | a segment's label: a word, with an icon or a size above it |
| `LabelFit.cs` | where to shift a label so it doesn't stick out past the edge |
| `RingView.cs` | draws |
| `RingPalette.cs` | paints, fonts and icons, shared with the window keys |
| `RingController.cs` | opens, closes, starts what was chosen |

## How it opens during a drag

1. A key is pressed while a mouse button is held: the shield appears, an almost invisible window over
   all screens.
2. Windows tells the shield what is being dragged. Files: the ring opens. Not files, or silence for
   0.3 s: the shield goes away.
3. The file is dropped: we always answer the source "took nothing".

⚠️ The mouse wheel is different: the second button breaks off the drag, and the file never reaches
the shield. Then `Shell/ExplorerSelection` asks Explorer what is selected where the left button was
pressed, and the ring follows the mouse itself (`Mode.Held`). This doesn't work from other programs,
so for them there are keyboard keys.

There is no ring over the app window: there you drop the file onto the keys or onto the area above
them, and then press a key afterwards. `Views/KeyPad.cs` draws the keys. Their actions and
resolutions are the same, from `RingMenu`.

## Rules

- ⚠️ The ring window is new every time: a hidden one flashed its previous frame.
- An action has one color everywhere. Its options have the same color, the chosen one is white with
  a frame of that color.
- The answer "moved" would make Explorer delete the original.
- The outer band can only be reached through the inner one, so `Aim` needs the previous choice.

## Intentionally absent

- Transparency and blur under the keys: a key's color must be recognizable on any background.
