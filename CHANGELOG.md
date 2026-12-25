# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

- Nothing yet!

## [3.8.0] - 2026-12-25

### Added

- An empty canvas shows the basic controls until the first stroke.
- H shows the list of controls.
- C opens a color panel with a hue ring, a triangle, three strips and the palette.
- The color panel has room for 32 swatches of your own. They also show up first in the palette under Alt.
- The palette can be hidden from the color panel.
- An eyedropper, in the color panel or by holding I.
- The ink color is saved with the drawing.

### Changed

- On phones, the browser version shows the button bar from the start.
- The touch color button opens the color panel. Holding it opens the palette.

### Fixed

- Holding a camera slot on a touch screen no longer crashes or triggers other buttons.

## [3.7.0] - 2026-12-24

### Added

- The drawing saves itself every 30 seconds while there are changes to save.
- Pen pressure works through Windows Ink, for tablets without a Wintab driver.
- The tablet API can be picked in Settings.json (`tabletApi`).
- Pen pressure works in the WindowsDX build.
- Pen pressure works on macOS.

### Changed

- The browser version draws about 4 times faster. The download is ~2 MB bigger.
- Mitten uses a lot less CPU while nothing on the canvas is changing.
- In the browser, the drawing is only saved when it changed.
- The desktop versions run on .NET 10.

### Fixed

- Slow pen strokes are smoother. Positions are no longer rounded to whole pixels.
- Pen strokes land in the right place when monitors have different heights.
- Undoing or redoing while a pen stroke is in progress no longer crashes.
- A save that gets interrupted no longer leaves a broken Drawing.json behind.
- Letting go of the mouse while holding Alt no longer leaves the stroke stuck to the cursor.
- In the browser, a save that fails is tried again.

## [3.6.0] - 2026-12-20

### Changed

- The browser version runs on MonoGame's web platform instead of KNI. Drawings saved in the browser carry over.
- Updated MonoGame to 3.8.6.1, Apos.Shapes to 0.11.1, Apos.Input to 3.2.2 and Apos.Tweens to 0.3.0.

## [3.5.4] - 2026-09-07

### Fixed

- In the browser, panning and zooming with a pen no longer jump. They follow the pen rather than the last place the mouse was.
- In the browser, the middle button no longer raises the autoscroll cursor or scrolls the page behind the game.
- Zooming into a stroke no longer shows a step bitten out of its edge where the stroke changes width.
- Zooming far past a stroke's width no longer steps its edge sideways where the stroke tapers.
- Zooming into a stroke no longer steps part of its edge sideways once the rest of the stroke has left the screen.

## [3.5.3] - 2026-09-06

### Fixed

- In the browser, pen strokes no longer come out at one width every so often, and no longer start from a point the pen was never at.
- In the browser, the brush no longer lags behind the pen or flickers between the pen and the mouse. It follows whichever of the two was last used.
- In the browser, the canvas now follows the window when only its height changes, so it covers the whole page and the pointer lands where the pen is.
- In the browser, Control + Shift + drag sizes the brush with a pen, where it only answered to a mouse before.

## [3.5.2] - 2026-09-06

### Fixed

- The frame rate no longer drops when a lot of ink is in view at once.

## [3.5.1] - 2026-09-06

### Fixed

- Long strokes no longer come out with wedges and slabs bitten out of them.

## [3.5.0] - 2026-08-10

### Added

- On screen buttons for touch screens, covering undo, redo, the eraser, the brush size, the camera slots and the colors. The bar sits along the bottom in portrait and up the left edge in landscape, and hides again when a mouse moves.

### Changed

- The color picker lays its families along the screen's long side, so the swatches stay wide enough to hit on a screen taller than it is wide.

### Fixed

- A pinch no longer runs away, zooming further and further on its own once it has zoomed past a certain point.
- In the browser, the bottom of the canvas no longer sits behind the browser's own bars on a phone that isn't in fullscreen.

## [3.4.0] - 2026-08-10

### Added

- Touch support. One finger draws, two fingers zoom and pan together.

### Fixed

- In the browser, the page no longer takes the shortcuts the game uses. Alt opens the color picker instead of jumping to the browser's own menu.
- The browser build no longer shows a black screen between the loading screen and the first frame.

## [3.3.0] - 2026-08-10

### Added

- A browser build, published to itch.io alongside the desktop ones.
- Pen pressure in the browser build.
- Browser drawings are saved as you go and persist between visits.

### Changed

- Text is now drawn by Apos.Shapes, dropping the FontStashSharp dependency.
- Updated to Apos.Input 3.0.0, Apos.Shapes 0.8.1 and Apos.Tweens 0.2.0.

## [3.2.0] - 2026-07-26

### Changed

- Strokes now render as one continuous path instead of a capsule per segment, so joints blend once instead of stacking. F3 toggles back to per-segment capsules.
- Pen pressure now varies a stroke's width smoothly between samples instead of stepping at every segment.
- Updated to Apos.Shapes 0.7.11.

### Fixed

- macOS builds now open on current macOS. They ship as a `Mitten.app` bundle, native on both Apple Silicon and Intel, and render at full resolution on Retina displays.
- On macOS, drawings and settings are saved to `~/Library/Application Support/Mitten` so updating the app can't take them along.

## [3.1.2] - 2026-07-18

### Fixed

- Drawing near a nested cell corner at high zoom (reached by zooming in place) no longer snaps strokes to a grid or collapses them onto the corner: strokes are now re-homed to their frame with exact integer cell arithmetic, and rendering and hit testing follow ink across the corner no matter how deep it is.
- Zooming deep inside existing ink no longer tanks the frame rate: strokes that cover the whole screen now join the occlusion cutoff, so everything underneath them skips its fill instead of stacking hundreds of full-screen quads.
- Strokes anchored across a deep cell corner no longer pop out a few zoom levels in: the tree-query height cap is gone, since past two levels every visible stroke reduces to a full cover or screen-local edge anyway, which is stable at any depth.

## [3.1.1] - 2026-07-12

### Added

- Brush sizes are now saved to a slot so they persist between sessions.

### Changed

- The eraser size is now desynced from the brush size, so each can be adjusted independently.

## [3.1.0] - 2026-07-12

### Added

- Added an edit mode for selecting, moving, and scaling existing strokes.
- Added a temporary mode.
- The mouse now wraps around the edges of the screen while dragging.

## [3.0.1] - 2026-07-11

### Added

- Added tablet support for Linux (pen pressure through XInput2).

## [3.0.0] - 2026-07-11

### Added

- Added true infinite zoom. The canvas is now backed by an infinite frame tree, so you can keep zooming in or out without losing precision.

## [2.3.0] - 2025-10-19

### Changed

- Updated Apos.Shapes.

## [2.2.4] - 2025-08-18

### Added

- Added a way to toggle the mouse.

## [2.2.3] - 2025-08-10

### Changed

- Updated to MonoGame 3.8.4.

## [2.2.2] - 2025-05-11

### Changed

- Updated to MonoGame 3.8.4-preview.2.

## [2.2.1] - 2025-05-11

### Changed

- Rolled back MonoGame to wait for the next release.

## [2.2.0] - 2025-05-11

### Changed

- Updated to MonoGame 3.8.3.

## [2.1.1] - 2024-12-27

### Changed

- Updated to MonoGame 3.8.2.1105.

## [2.1.0] - 2024-12-15

### Added

- Added `UndoAll` and `RedoAll`.
- Added color palette loading from a file.

### Changed

- Renamed `DrawWith` to `StrokeWith`.

## [2.0.7] - 2024-04-10

### Fixed

- Improved line drawing with a tablet.

## [2.0.6] - 2024-04-03

### Fixed

- Made sure the tablet is valid before drawing with it.

## [2.0.5] - 2024-03-06

### Changed

- Refactored the tablet code and enabled line drawing with it.
- Updated Apos.Shapes.

## [2.0.4] - 2024-03-05

### Fixed

- Only close the tablet context if it's set ([#11](https://github.com/Apostolique/Mitten/pull/11)).

## [2.0.3] - 2024-02-27

### Added

- Added the `X` key to drag the canvas.

## [2.0.2] - 2024-02-23

### Fixed

- Moved the device print into a try/catch.

## [2.0.1] - 2024-02-23

### Changed

- Allowed a console window for now.

## [2.0.0] - 2024-02-21

### Added

- Initial support for tablets on Windows (pen pressure through Wintab) ([#10](https://github.com/Apostolique/Mitten/pull/10)).

### Changed

- Updated to Apos.Spatial 0.4.1.

## [1.3.4] - 2023-12-11

### Changed

- Build pipeline caching tweaks (no functional changes).

## [1.3.3] - 2023-12-11

### Changed

- Build pipeline caching tweaks (no functional changes).

## [1.3.2] - 2023-12-11

### Changed

- Use the wine cache for the pipeline.

## [1.3.1] - 2023-11-21

### Added

- Added the version number to releases.

## [1.3.0] - 2023-11-21

### Changed

- Updated to .NET 8 and Apos.Shapes.

## [1.2.3] - 2023-08-22

### Changed

- Updated Apos.Shapes.

## [1.2.2] - 2023-08-12

### Fixed

- Slot 0 now saves the final camera destination.

## [1.2.1] - 2023-08-12

### Added

- Added another mouse button to toggle the camera.

### Changed

- Load the preserved camera zoom on startup.

## [1.2.0] - 2023-08-12

### Added

- Added camera marks ([#6](https://github.com/Apostolique/Mitten/issues/6)).

## [1.1.14] - 2023-07-07

### Changed

- Use a source generator for JSON serialization.

## [1.1.13] - 2023-04-03

### Changed

- Re-release of 1.1.12 (no functional changes).

## [1.1.12] - 2023-04-03

### Added

- Added new TW colors and show the color index.
- Added a background indicator in the color picker.

## [1.1.11] - 2023-03-17

### Added

- Added a showcase gif to the readme.

### Changed

- Updated to MonoGame 3.8.1.303.
- Switched to WindowsDX.

## [1.1.10] - 2022-01-31

### Changed

- Switched to the HiDef profile.

### Fixed

- Attempted to fix the icon build under Linux.

## [1.1.9] - 2021-12-14

### Fixed

- Fixed redoing eraser lines.

## [1.1.8] - 2021-12-14

### Changed

- Reworked hyper zoom.

### Fixed

- Fixed the eraser.
- Fixed eraser line save and load.

## [1.1.7] - 2021-12-13

### Added

- Added the eraser.

## [1.1.6] - 2021-12-13

### Added

- Added hyper zoom.

### Fixed

- Fixed cursor lag.

## [1.1.5] - 2021-12-12

### Added

- Added a zoom line.

### Changed

- Updated to .NET 6.

## [1.1.4] - 2021-12-12

### Added

- Added right mouse to drag the camera.

### Changed

- Changed drag zoom into a mouse control.

## [1.1.3] - 2021-12-11

### Added

- The camera is now saved with the drawing.

## [1.1.2] - 2021-12-11

### Changed

- New icon.

## [1.1.1] - 2021-12-10

### Fixed

- Put a cap on drag zoom.

## [1.1.0] - 2021-12-10

### Added

- Added the ability to pick a background color.
- Added zoom control for tablets.

### Changed

- New way to change the line thickness.

## [1.0.2] - 2021-12-10

### Added

- Added the color picker.

### Fixed

- Fixed colors.

## [1.0.1] - 2021-12-09

### Added

- Added fullscreen and window state saving.
- Set up color save and load.

### Fixed

- Fixed redo.

## [1.0.0] - 2021-12-09

### Added

- Initial release. A drawing app built on MonoGame.
- Adaptive line size and line thickness editing.
- Drawing of both lines and non-line strokes.
- Undo and redo (disabled while drawing).
- Saving drawings to disk.

[Unreleased]: https://github.com/Apostolique/Mitten/compare/v3.8.0...HEAD
[3.8.0]: https://github.com/Apostolique/Mitten/compare/v3.7.0...v3.8.0
[3.7.0]: https://github.com/Apostolique/Mitten/compare/v3.6.0...v3.7.0
[3.6.0]: https://github.com/Apostolique/Mitten/compare/v3.5.4...v3.6.0
[3.5.4]: https://github.com/Apostolique/Mitten/compare/v3.5.3...v3.5.4
[3.5.3]: https://github.com/Apostolique/Mitten/compare/v3.5.2...v3.5.3
[3.5.2]: https://github.com/Apostolique/Mitten/compare/v3.5.1...v3.5.2
[3.5.1]: https://github.com/Apostolique/Mitten/compare/v3.5.0...v3.5.1
[3.5.0]: https://github.com/Apostolique/Mitten/compare/v3.4.0...v3.5.0
[3.4.0]: https://github.com/Apostolique/Mitten/compare/v3.3.0...v3.4.0
[3.3.0]: https://github.com/Apostolique/Mitten/compare/v3.2.0...v3.3.0
[3.2.0]: https://github.com/Apostolique/Mitten/compare/v3.1.2...v3.2.0
[3.1.2]: https://github.com/Apostolique/Mitten/compare/v3.1.1...v3.1.2
[3.1.1]: https://github.com/Apostolique/Mitten/compare/v3.1.0...v3.1.1
[3.1.0]: https://github.com/Apostolique/Mitten/compare/v3.0.1...v3.1.0
[3.0.1]: https://github.com/Apostolique/Mitten/compare/v3.0.0...v3.0.1
[3.0.0]: https://github.com/Apostolique/Mitten/compare/v2.3.0...v3.0.0
[2.3.0]: https://github.com/Apostolique/Mitten/compare/v2.2.4...v2.3.0
[2.2.4]: https://github.com/Apostolique/Mitten/compare/v2.2.3...v2.2.4
[2.2.3]: https://github.com/Apostolique/Mitten/compare/v2.2.2...v2.2.3
[2.2.2]: https://github.com/Apostolique/Mitten/compare/v2.2.1...v2.2.2
[2.2.1]: https://github.com/Apostolique/Mitten/compare/v2.2.0...v2.2.1
[2.2.0]: https://github.com/Apostolique/Mitten/compare/v2.1.1...v2.2.0
[2.1.1]: https://github.com/Apostolique/Mitten/compare/v2.1.0...v2.1.1
[2.1.0]: https://github.com/Apostolique/Mitten/compare/v2.0.7...v2.1.0
[2.0.7]: https://github.com/Apostolique/Mitten/compare/v2.0.6...v2.0.7
[2.0.6]: https://github.com/Apostolique/Mitten/compare/v2.0.5...v2.0.6
[2.0.5]: https://github.com/Apostolique/Mitten/compare/v2.0.4...v2.0.5
[2.0.4]: https://github.com/Apostolique/Mitten/compare/v2.0.3...v2.0.4
[2.0.3]: https://github.com/Apostolique/Mitten/compare/v2.0.2...v2.0.3
[2.0.2]: https://github.com/Apostolique/Mitten/compare/v2.0.1...v2.0.2
[2.0.1]: https://github.com/Apostolique/Mitten/compare/v2.0.0...v2.0.1
[2.0.0]: https://github.com/Apostolique/Mitten/compare/v1.3.4...v2.0.0
[1.3.4]: https://github.com/Apostolique/Mitten/compare/v1.3.3...v1.3.4
[1.3.3]: https://github.com/Apostolique/Mitten/compare/v1.3.2...v1.3.3
[1.3.2]: https://github.com/Apostolique/Mitten/compare/v1.3.1...v1.3.2
[1.3.1]: https://github.com/Apostolique/Mitten/compare/v1.3.0...v1.3.1
[1.3.0]: https://github.com/Apostolique/Mitten/compare/v1.2.3...v1.3.0
[1.2.3]: https://github.com/Apostolique/Mitten/compare/v1.2.2...v1.2.3
[1.2.2]: https://github.com/Apostolique/Mitten/compare/v1.2.1...v1.2.2
[1.2.1]: https://github.com/Apostolique/Mitten/compare/v1.2.0...v1.2.1
[1.2.0]: https://github.com/Apostolique/Mitten/compare/v1.1.14...v1.2.0
[1.1.14]: https://github.com/Apostolique/Mitten/compare/v1.1.13...v1.1.14
[1.1.13]: https://github.com/Apostolique/Mitten/compare/v1.1.12...v1.1.13
[1.1.12]: https://github.com/Apostolique/Mitten/compare/v1.1.11...v1.1.12
[1.1.11]: https://github.com/Apostolique/Mitten/compare/v1.1.10...v1.1.11
[1.1.10]: https://github.com/Apostolique/Mitten/compare/v1.1.9...v1.1.10
[1.1.9]: https://github.com/Apostolique/Mitten/compare/v1.1.8...v1.1.9
[1.1.8]: https://github.com/Apostolique/Mitten/compare/v1.1.7...v1.1.8
[1.1.7]: https://github.com/Apostolique/Mitten/compare/v1.1.6...v1.1.7
[1.1.6]: https://github.com/Apostolique/Mitten/compare/v1.1.5...v1.1.6
[1.1.5]: https://github.com/Apostolique/Mitten/compare/v1.1.4...v1.1.5
[1.1.4]: https://github.com/Apostolique/Mitten/compare/v1.1.3...v1.1.4
[1.1.3]: https://github.com/Apostolique/Mitten/compare/v1.1.2...v1.1.3
[1.1.2]: https://github.com/Apostolique/Mitten/compare/v1.1.1...v1.1.2
[1.1.1]: https://github.com/Apostolique/Mitten/compare/v1.1.0...v1.1.1
[1.1.0]: https://github.com/Apostolique/Mitten/compare/v1.0.2...v1.1.0
[1.0.2]: https://github.com/Apostolique/Mitten/compare/v1.0.1...v1.0.2
[1.0.1]: https://github.com/Apostolique/Mitten/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/Apostolique/Mitten/releases/tag/v1.0.0
