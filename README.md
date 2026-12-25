# Mitten
Infinite canvas drawing application.

## Showcase

![Showcase](./Images/showcase.gif)

## Builds

Grab the builds <https://apos.itch.io/mitten>. It also runs in the browser there.

## Controls

Press H in the app to show or hide the list of controls. An empty canvas shows the basics until you draw on it.

### Draw

* Left click to draw.
* Shift + Left click to draw lines.
* Control + Shift + Left click to change the brush size. Drag left to shrink the size and right to increase it.
* R to unlink the pen and eraser sizes so each tool remembers its own. Press R again to relink them; the current tool's size wins. While unlinked, the eraser cursor shows a second inner ring.
* Save the current tool's size with Control + Shift + 1, all the way to Control + Shift + 9. Load a saved size by pressing Shift + 1, ... Shift + 9.
* Alt + Hover to select a different color.
* Control + Alt + Hover to select a different background color.
* C to show or hide the color panel. It stays open while you draw.
* Hold I to pick the color under the cursor.
* E to toggle the eraser.
* T to toggle the temporary mode. Strokes aren't saved and erase themselves from their starting point shortly after pen-down, retracing the stroke at the speed it was drawn — the oldest ink disappears first. Useful for pointing at things during a presentation. The delay and decay speed can be tuned in Settings.json (`tempDelaySeconds`, `tempDecaySpeed`).

### Color panel

* The circle and the square at the top are the ink and the background. Click one to edit it.
* The ring picks the hue. The triangle goes between black, white and the pure color.
* The strips shift the hue, the saturation and the lightness. The color you started from stays in the middle until you pick a new one some other way. Right click a strip to put it back in the middle.
* The grid button hides the palette. It's still there under Alt.
* The bottom row is for your own swatches. The + adds the current color. Drag a swatch to move it, or off the panel to remove it. They come first in the palette under Alt too.
* The eyedropper takes the color of the next spot you press on the canvas.
* Drag an empty part of the panel to move it to another corner. You can also throw it there.

The hues come from Okhsv, so a color keeps its hue when you make it darker or lighter.
They're spaced around the ring by how different they look.

### Touch

* One finger to draw.
* Two fingers to zoom and pan at the same time. Pinch to zoom, and drag either finger to move the canvas. Whatever sits between your fingers stays between them.

A touch screen has no keyboard and nothing to hover with, so a bar of buttons shows up on
the first contact and covers what the shortcuts do. In a phone's browser it's there from the
start. It runs along the bottom in portrait and
up the left edge in landscape, and it goes away again as soon as a mouse moves. A row too
long for the screen scrolls: drag along it to reach the rest.

Every button does one thing on a tap, and holding one does its second thing where it has one.

* **Undo** and **redo** repeat while you hold them.
* **Eraser** toggles it.
* **Size** opens a slider for the brush. The brush is drawn at its real size in the middle of
  the canvas while you drag.
* **Camera** opens the ten camera slots plus a save button. Tapping a slot goes to it. To
  store the current view instead, either hold the slot, or tap save first, which lights up the
  slots that can take it, and then tap the slot you want. Slot 0 is the one that fills itself
  on every jump, so it takes you back where you came from.
* **Color** opens the color panel. Holding the button opens the whole palette instead. Drag
  around it and the color under your finger is previewed away from it, then lift to pick. It
  sets the ink or the background, whichever is selected in the panel. The palette turns its families down the
  screen's long side, so on a phone held upright they are rows rather than 17 px ribbons.

The size and camera panels open above the bar, and tapping the same button again closes them.

### Camera

* Right click or middle click to drag the camera. You can also hold X and move the mouse, which works well on a trackpad.
* Scroll wheel to zoom.
* Control + Middle click to zoom. Drag up to zoom in and down to zoom out.
* Dot and Comma to rotate.
* Hold Space use the hyper zoom. Release to go back to the previous position.
* Save the current camera position with Control + 1, Control + 2, all the way to Control + 9.
* Load a saved camera position by pressing 1, 2, ... 9.
* Slot 0 is reserved for toggling back and forth between the current and previous position. You can also toggle using your mouse's extra buttons if you have them.

### Misc

* Control + Z to undo.
* Control + Shift + Z to redo.
* Control + Backspace to undo everything.
* Control + Shift + Backspace to redo everything.
* F11 for the borderless fullscreen mode.
* Alt + Enter for the fullscreen mode.
* M to show or hide the mouse cursor.
* B to box select and edit strokes.
* H to show or hide the controls.

In the browser, F11 and Alt + Enter do nothing and Escape doesn't quit. Use itch.io's own
fullscreen button instead.

## Saved files

Saved next to the application's executable. On macOS they go to
`~/Library/Application Support/Mitten` instead, since the executable lives inside
`Mitten.app` and updating the app would take the bundle's contents with it.

* Drawing.json - Your whole canvas is saved there including undo redo and camera position.
* Settings.json - Window settings are saved here. Includes if the app should start in fullscreen, vsync and fixed timestep. On Windows, `tabletApi` picks where pen pressure comes from: `Auto`, `Wintab`, or `WindowsInk`. You can try `WindowsInk` if your tablet draws without pressure.

In the browser there is no directory to write to, so the same files go to the browser's own
storage under a `mitten/` prefix. The drawing goes to IndexedDB and the rest to
localStorage, which caps out around 5 MB and is shared with every other html5 game on
itch.io. Clearing site data for the page clears the drawing with it.

The drawing is saved every 30 seconds while there are changes to save, and again on the way
out. Nothing in a browser corresponds to quitting, so there it's saved whenever the page is
hidden instead.

## Restore

```
dotnet restore Platforms/DesktopGL
dotnet restore Platforms/WindowsDX
dotnet restore Platforms/WebGL2
```

## Run

```
dotnet run --project Platforms/DesktopGL
dotnet run --project Platforms/WindowsDX
```

The browser build runs on MonoGame's WebGL2 platform. It needs the .NET 10 SDK and the WebAssembly build tools:

```
dotnet workload install wasm-tools
```

It has to be tested against published output rather than `dotnet run`. The font is linked in as a static web asset, which only lands in `wwwroot` on publish, so `dotnet run` serves it empty and the game dies while loading. Publish it and serve `artifacts/web/wwwroot`:

```
dotnet publish Platforms/WebGL2 -c Release --output artifacts/web
```

## Debug

In vscode, you can debug by pressing F5.

## Publish

```
dotnet publish Platforms/DesktopGL -c Release -r win-x64 --output artifacts/windows
dotnet publish Platforms/DesktopGL -c Release -r linux-x64 --output artifacts/linux
```

```
dotnet publish Platforms/WindowsDX -c Release -r win-x64 --output artifacts/windowsdx
```

The browser build goes up to itch.io's `html5` channel, which serves the contents of
`artifacts/web/wwwroot`:

```
dotnet publish Platforms/WebGL2 -c Release --output artifacts/web
```

macOS goes through a script, since the build has to end up inside a `.app` bundle:

```
./Platforms/DesktopGL/package-osx.sh 3.1.2 artifacts/osx
```

It publishes `osx-arm64` and `osx-x64`, puts both in `Mitten.app` next to a launcher that
picks one at startup, and ad-hoc signs every binary. You need a Mac to run it. `codesign`
only exists there, and Apple Silicon kills unsigned binaries the moment they launch.

The app isn't notarized. Downloaded from a browser, macOS calls it damaged the first time.
You can open System Settings > Privacy & Security and click "Open Anyway". Through the itch
app it just runs.
