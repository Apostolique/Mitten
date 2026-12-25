using Apos.Input;
using Apos.Tweens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;

namespace GameProject {
    /// <summary>
    /// The color panel, which stays open next to the drawing: the ink and the background, a hue
    /// ring around a triangle of its shades, three strips to nudge the color with, the palette and
    /// the user's own swatches. C toggles it.
    /// </summary>
    /// <remarks>
    /// Laid out in its own units with the origin at its top left corner, and scaled down as a
    /// whole when the window is too small for it.
    /// </remarks>
    public partial class GameRoot {
        enum PanelGrab { None, Panel, Ring, Triangle, Hue, Saturation, Lightness, Palette, Swatch, Dropper }

        /// <summary>First and Last are how far up and left, and down and right, it can go.</summary>
        private readonly record struct PanelLayout(
            Vector2 At, Vector2 First, Vector2 Last, Vector2 Size, float Scale, Vector2 Palette, Vector2 Swatches) {

            public Vector2 ToScreen(Vector2 p) => At + p * Scale;
            public Vector2 ToPanel(Vector2 p) => (p - At) / Scale;
            public bool Contains(Vector2 p) =>
                p.X >= At.X && p.Y >= At.Y && p.X <= At.X + Size.X * Scale && p.Y <= At.Y + Size.Y * Scale;
        }

        /// <summary>The palette goes under the picker, or beside it when that fits the screen
        /// better.</summary>
        private PanelLayout LayoutPanel(Vector2 view) {
            Vector2 pad = TouchUiPad(view);
            Vector2 a = new(pad.X + PanelGap, PanelGap);
            Vector2 b = new(view.X - PanelGap, view.Y - pad.Y - PanelGap);
            Vector2 room = Vector2.Max(b - a, Vector2.One);

            // The swatches go last, so a new row leaves the rest where it is.
            float above = _settings.ShowPalette ? PaletteHeight + SwatchGap : 0f;
            float colors = above + SwatchRows * SwatchCell;
            Vector2 tall = new(PanelWidth + 2f * PanelInset, PickerHeight + PanelGap + colors + 2f * PanelInset);
            Vector2 wide = new(2f * PanelWidth + PanelGap + 2f * PanelInset, MathF.Max(PickerHeight, colors) + 2f * PanelInset);
            float tallScale = MathF.Min(1f, MathF.Min(room.X / tall.X, room.Y / tall.Y));
            float wideScale = MathF.Min(1f, MathF.Min(room.X / wide.X, room.Y / wide.Y));
            bool isTall = tallScale >= wideScale;
            (Vector2 size, float scale) = isTall ? (tall, tallScale) : (wide, wideScale);
            Vector2 palette = new Vector2(PanelInset) + (isTall
                ? new Vector2(0f, PickerHeight + PanelGap)
                : new Vector2(PanelWidth + PanelGap, 0f));

            Vector2 last = Vector2.Max(a, b - size * scale);
            Vector2 corner = new(
                _settings.ColorPanelLeft ? a.X : last.X,
                _settings.ColorPanelBottom ?? pad.Y > 0f ? last.Y : a.Y);
            Vector2 at = Vector2.Clamp(corner + PanelOffset, a, last);
            return new PanelLayout(at, a, last, size, scale, palette, palette + new Vector2(0f, above));
        }

        /// <summary>How far the panel is from its corner, while it's dragged and while it slides
        /// back into one.</summary>
        private Vector2 PanelOffset => _panelThrow?.Value ?? _panelDrag;

        /// <summary>Sends the panel to the corner it was thrown at, or to the closest one when it
        /// was only let go.</summary>
        private void ThrowPanel() {
            PanelLayout panel = LayoutPanel(ViewSize);
            Vector2 velocity = PanelVelocity();
            Vector2 landing = ThrowTween.Landing(panel.At, velocity);
            Vector2 middle = (panel.First + panel.Last) / 2f;
            // A press that didn't go anywhere leaves the default alone.
            if (_panelDrag.X != 0f && landing.X != middle.X) _settings.ColorPanelLeft = landing.X < middle.X;
            if (_panelDrag.Y != 0f && landing.Y != middle.Y) _settings.ColorPanelBottom = landing.Y > middle.Y;

            _panelDrag = Vector2.Zero;
            Vector2 corner = LayoutPanel(ViewSize).At;
            Vector2 inside = new(corner.X < middle.X ? 1f : -1f, corner.Y < middle.Y ? 1f : -1f);
            _panelThrow = new ThrowTween(panel.At - corner, velocity, inside).Play();
        }

        /// <summary>How fast the panel is dragged, in units per second. It's measured over a few
        /// frames, so holding still before letting go isn't a throw.</summary>
        private Vector2 PanelVelocity() {
            if (_panelTrail.Count < 2) return Vector2.Zero;
            (double startMs, Vector2 start) = _panelTrail[0];
            (double endMs, Vector2 end) = _panelTrail[^1];
            if (endMs <= startMs) return Vector2.Zero;
            Vector2 velocity = (end - start) / (float)((endMs - startMs) / 1000.0);
            float speed = velocity.Length();
            return speed > MaxThrow ? velocity * (MaxThrow / speed) : velocity;
        }

        private void ToggleColorPanel() {
            _settings.ShowColorPanel = !_settings.ShowColorPanel;
            _dropperArmed = false;
            if (_panelGrab == PanelGrab.Swatch) _panelGrab = PanelGrab.None;
        }

        private bool PanelOpen => _settings.ShowColorPanel && _touchPick == TouchPick.None;

        private Color PanelColor {
            get => _panelBackground ? _bgColor : _color;
            set {
                if (_panelBackground) {
                    _bgColor = value;
                } else {
                    _color = value;
                }
            }
        }

        /// <summary>The mouse and the pen on the panel. A finger goes through the touch bar's
        /// input, which already keeps the contacts it owns from drawing.</summary>
        private void UpdatePanel() {
            _dropperHeld = false;
            bool pen = PenDown();
            bool pressed = _panelMouse.Pressed() || (pen && !_panelPenLast);
            bool held = _panelMouse.Held() || pen;
            _panelPenLast = pen;
            Vector2 p = pen ? new Vector2(_tablet!.State.X, _tablet.State.Y) : PointerScreen;

            _panelHover = PanelOpen && !_touchUi && LayoutPanel(ViewSize).Contains(PointerScreen);
            IsMouseVisible = _settings.ShowMouse || _panelHover;

            if (_panelReset.Pressed() && _panelHover && !_showHelp && !_pickColor.Held()) {
                _panelResetHeld = true;
                if (!_panelHeld) ResetStrip(PointerScreen);
            } else if (!_panelReset.Held()) {
                _panelResetHeld = false;
            }

            if (_panelHeld) {
                if (held) {
                    HoldPanel(p);
                } else {
                    ReleasePanel();
                    _panelHeld = false;
                }
                return;
            }
            if (!pressed || _touchOwned >= 0 || InputHelper.NewTouch.Count > 0) return;
            if (_isMouseDrawing || _isTabletDrawing || _selGesture != SelGesture.None) return;
            if (_showHelp || _helpContact || _pickColor.Held()) return;
            _panelHeld = PressPanel(p);
        }

        /// <summary>Whether the panel takes the press.</summary>
        private bool PressPanel(Vector2 p) {
            PanelLayout panel = LayoutPanel(ViewSize);
            if (!PanelOpen || !panel.Contains(p)) {
                if (!_dropperArmed) return false;
                _panelGrab = PanelGrab.Dropper;
                HoldPanel(p);
                return true;
            }

            SyncPicker();
            _panelGrab = PanelGrab.Panel;
            Vector2 at = panel.ToPanel(p);

            if (Vector2.Distance(at, InkAt) <= SwatchHit) {
                _panelBackground = false;
            } else if (Vector2.Distance(at, PaperAt) <= SwatchHit) {
                _panelBackground = true;
            } else if (Vector2.Distance(at, DropperAt) <= SwatchHit) {
                _dropperArmed = !_dropperArmed;
            } else if (Vector2.Distance(at, PaletteToggleAt) <= SwatchHit) {
                _settings.ShowPalette = !_settings.ShowPalette;
            } else if (_settings.ShowPalette && InBox(at, panel.Palette, new Vector2(PanelWidth, PaletteHeight))) {
                _panelGrab = PanelGrab.Palette;
            } else if (HitSwatch(panel, at) is int cell && cell >= 0) {
                if (cell < _cp.Swatches.Count) {
                    _panelGrab = PanelGrab.Swatch;
                    _swatch = cell;
                    _swatchFrom = p;
                    _swatchDragged = false;
                } else if (!_cp.Swatches.Contains(PanelColor)) {
                    _cp.Swatches.Add(PanelColor);
                    SwatchesChanged();
                }
            } else if (Vector2.Distance(at, WheelAt) is float d && d <= WheelRadius + 4f) {
                if (d >= WheelRadius - RingWidth - 3f) {
                    _panelGrab = PanelGrab.Ring;
                } else if (InTriangle(at - WheelAt, 8f)) {
                    _panelGrab = PanelGrab.Triangle;
                }
            } else if (HitPanelStrip(at) is int strip && strip >= 0) {
                _panelGrab = PanelGrab.Hue + strip;
            }
            if (_panelGrab == PanelGrab.Panel) {
                // Caught wherever it is, even on its way to a corner.
                _panelDrag = PanelOffset;
                _panelThrow = null;
                _panelTrail.Clear();
                _panelGrabAt = p - _panelDrag;
            }
            HoldPanel(p);
            return true;
        }

        /// <summary>Which strip a point on the panel is on, or -1.</summary>
        private static int HitPanelStrip(Vector2 at) {
            for (int i = 0; i < 3; i++) {
                // Half the gap on each side belongs to the strip next to it.
                if (InBox(at, StripAt(i) - new Vector2(4f, StripGap / 2f), new Vector2(PanelWidth + 8f, StripHeight + StripGap))) return i;
            }
            return -1;
        }

        /// <summary>Puts the marker of the strip under a point back in the middle.</summary>
        private void ResetStrip(Vector2 p) {
            int i = HitPanelStrip(LayoutPanel(ViewSize).ToPanel(p));
            if (i < 0) return;
            SyncPicker();
            if (_strips[i] == 0.5f) return;
            _strips = _strips.With(i, 0.5f);
            Pick(_strips.ToOkhsv());
        }

        private void HoldPanel(Vector2 p) {
            PanelLayout panel = LayoutPanel(ViewSize);
            Vector2 at = panel.ToPanel(p);
            switch (_panelGrab) {
                case PanelGrab.Panel:
                    _panelDrag = p - _panelGrabAt;
                    _panelTrail.Add((TweenHelper.TotalMS, p));
                    while (_panelTrail.Count > 2 && _panelTrail[^1].Ms - _panelTrail[1].Ms >= ThrowSampleMs) _panelTrail.RemoveAt(0);
                    break;
                case PanelGrab.Ring: {
                    Vector2 d = at - WheelAt;
                    Pick(_picked with { H = HueRing.Hue(RingTurn(d)) });
                    CenterStrips();
                    break;
                }
                case PanelGrab.Triangle: {
                    (float white, float pure) = TriangleWeights(ClosestInTriangle(at - WheelAt));
                    float v = Math.Clamp(white + pure, 0f, 1f);
                    // Every saturation meets in the black corner.
                    Pick(_picked with { S = v > 0.001f ? Math.Clamp(pure / v, 0f, 1f) : _picked.S, V = v });
                    CenterStrips();
                    break;
                }
                case PanelGrab.Hue:
                case PanelGrab.Saturation:
                case PanelGrab.Lightness:
                    _strips = _strips.With(_panelGrab - PanelGrab.Hue, MathHelper.Clamp((at.X - PanelInset) / PanelWidth, 0f, 1f));
                    Pick(_strips.ToOkhsv());
                    break;
                case PanelGrab.Palette:
                    PanelColor = _cp.GridColorAt(panel.Palette, new Vector2(PanelWidth, PaletteHeight), at);
                    break;
                case PanelGrab.Swatch:
                    _swatchAt = p;
                    if (Vector2.Distance(p, _swatchFrom) > SwatchSlop) _swatchDragged = true;
                    break;
                case PanelGrab.Dropper:
                    PanelColor = SampleCanvas(p);
                    break;
            }
        }

        private void ReleasePanel() {
            if (_panelGrab == PanelGrab.Panel) {
                ThrowPanel();
            } else if (_panelGrab == PanelGrab.Swatch) {
                DropSwatch();
            } else if (_panelGrab == PanelGrab.Dropper) {
                _dropperArmed = false;
            }
            _panelGrab = PanelGrab.None;
        }

        /// <summary>A click picks the swatch. A drag moves it, or removes it when it ends off the
        /// panel.</summary>
        private void DropSwatch() {
            Color c = _cp.Swatches[_swatch];
            if (!_swatchDragged) {
                PanelColor = c;
                return;
            }
            int target = SwatchTarget(LayoutPanel(ViewSize));
            if (target == _swatch) return;
            _cp.Swatches.RemoveAt(_swatch);
            if (target >= 0) _cp.Swatches.Insert(target, c);
            SwatchesChanged();
        }

        private void SwatchesChanged() {
            _cp.Refresh();
            SavePalette();
        }

        /// <summary>Where the dragged swatch would land, or -1 when it's off the panel.</summary>
        private int SwatchTarget(PanelLayout panel) {
            if (!panel.Contains(_swatchAt)) return -1;
            Vector2 at = (panel.ToPanel(_swatchAt) - panel.Swatches) / SwatchCell;
            int column = Math.Clamp((int)MathF.Floor(at.X), 0, SwatchColumns - 1);
            int row = Math.Clamp((int)MathF.Floor(at.Y), 0, SwatchRows - 1);
            return Math.Min(row * SwatchColumns + column, _cp.Swatches.Count - 1);
        }

        /// <summary>The swatch at a point on the panel, or the add button that comes after the
        /// last one, or -1.</summary>
        private int HitSwatch(PanelLayout panel, Vector2 at) {
            if (!InBox(at, panel.Swatches, new Vector2(PanelWidth, SwatchRows * SwatchCell))) return -1;
            Vector2 cell = (at - panel.Swatches) / SwatchCell;
            int i = Math.Min((int)cell.Y, SwatchRows - 1) * SwatchColumns + Math.Min((int)cell.X, SwatchColumns - 1);
            return i < SwatchCells ? i : -1;
        }

        /// <summary>The add button takes a cell until there's no room left.</summary>
        private int SwatchCells => Math.Min(_cp.Swatches.Count + 1, MaxSwatches);
        private int SwatchRows => (SwatchCells + SwatchColumns - 1) / SwatchColumns;

        /// <summary>I held down takes the color under the pointer.</summary>
        private void UpdateDropper() {
            _dropperHeld = _dropper.Held() && _touchOwned < 0 && !_panelHeld && !_panelHover
                && !_isMouseDrawing && !_isTabletDrawing && _selGesture == SelGesture.None;
            if (_dropperHeld) _color = SampleCanvas(PointerScreen);
        }

        /// <summary>The color on the canvas at a point, off the strokes the last frame
        /// drew.</summary>
        private Color SampleCanvas(Vector2 screen) {
            Vector2 p = _camera.WorldToView(_camera.ScreenToWorld(screen));
            for (int i = _drawables.Count - 1; i >= 0; i--) {
                Drawable d = _drawables[i];
                Vector2 ab = d.B - d.A;
                float length = ab.LengthSquared();
                float t = length > 0f ? MathHelper.Clamp(Vector2.Dot(p - d.A, ab) / length, 0f, 1f) : 1f;
                if (Vector2.Distance(p, d.A + ab * t) > MathHelper.Lerp(d.RadiusA, d.Radius, t)) continue;
                return d.Color == TWColor.Transparent ? _bgColor : d.Color;
            }
            return _bgColor;
        }

        private void Pick(Okhsv hsv) {
            _picked = hsv;
            _pickedColor = hsv.ToColor();
            PanelColor = _pickedColor;
        }

        /// <summary>Follows a color that was set somewhere other than the picker. The picker's
        /// own is left alone, since rounding it to a color loses some of where it was.</summary>
        private void SyncPicker() {
            Color c = PanelColor;
            if (c == _pickedColor) return;
            _picked = Okhsv.FromColor(c, _picked);
            _pickedColor = c;
            CenterStrips();
        }

        private void CenterStrips() => _strips = new Strips(_picked, 0.5f, 0.5f, 0.5f);

        /// <summary>
        /// Where the markers are on the three strips, from 0 to 1. The base color is the middle
        /// of every strip, and the ends are the hue 60 degrees either way, gray to vivid, and
        /// black to white.
        /// </summary>
        private readonly record struct Strips(Okhsv Base, float Hue, float Saturation, float Lightness) {
            public float this[int i] => i == 0 ? Hue : i == 1 ? Saturation : Lightness;
            public Strips With(int i, float t) => i switch {
                0 => this with { Hue = t },
                1 => this with { Saturation = t },
                _ => this with { Lightness = t }
            };

            public Okhsv ToOkhsv() {
                double h = Hue == 0.5f ? Base.H : HueRing.Hue(HueRing.Turn(Base.H) + (Hue * 2.0 - 1.0) / 6.0);
                double side = Saturation * 2.0 - 1.0;
                double s = side < 0.0 ? Base.S * (1.0 + side) : Base.S + (1.0 - Base.S) * side;
                side = Lightness * 2.0 - 1.0;
                return side < 0.0
                    ? new Okhsv(h, s, Base.V * (1.0 + side))
                    : new Okhsv(h, s * (1.0 - side), Base.V + (1.0 - Base.V) * side);
            }
        }

        /// <summary>How far around the ring a point is, from 0 to 1. It starts on the left, which
        /// puts the oranges at the top left.</summary>
        private static float RingTurn(Vector2 p) => MathF.Atan2(p.Y, p.X) / MathF.Tau + 0.5f;

        private static bool InBox(Vector2 p, Vector2 xy, Vector2 size) =>
            p.X >= xy.X && p.Y >= xy.Y && p.X <= xy.X + size.X && p.Y <= xy.Y + size.Y;

        private static Vector2 StripAt(int i) => new(PanelInset, StripsTop + i * (StripHeight + StripGap));

        // Black on top, white on the left and the pure hue on the right, around the origin.
        private static readonly Vector2 TriBlack = new(0f, -TriRadius);
        private static readonly Vector2 TriWhite = new(-TriRadius * 0.8660254f, TriRadius / 2f);
        private static readonly Vector2 TriPure = new(TriRadius * 0.8660254f, TriRadius / 2f);

        /// <summary>How much of the white and of the pure corner a point is made of. The rest is
        /// black.</summary>
        private static (float White, float Pure) TriangleWeights(Vector2 p) {
            float notBlack = (p.Y - TriBlack.Y) / (TriWhite.Y - TriBlack.Y);
            float across = p.X / (TriPure.X - TriWhite.X);
            return (notBlack / 2f - across, notBlack / 2f + across);
        }
        private static bool InTriangle(Vector2 p, float slack) =>
            Vector2.Distance(p, ClosestInTriangle(p)) <= slack;
        private static Vector2 ClosestInTriangle(Vector2 p) {
            (float white, float pure) = TriangleWeights(p);
            if (white >= 0f && pure >= 0f && white + pure <= 1f) return p;

            Vector2 best = TriBlack;
            Span<Vector2> corners = [TriBlack, TriWhite, TriPure, TriBlack];
            for (int i = 0; i < 3; i++) {
                Vector2 ab = corners[i + 1] - corners[i];
                float t = MathHelper.Clamp(Vector2.Dot(p - corners[i], ab) / ab.LengthSquared(), 0f, 1f);
                Vector2 q = corners[i] + ab * t;
                if (Vector2.DistanceSquared(p, q) < Vector2.DistanceSquared(p, best)) best = q;
            }
            return best;
        }

        private void DrawPanel(Vector2 view) {
            if (!PanelOpen) return;
            SyncPicker();
            PanelLayout panel = LayoutPanel(view);
            float s = panel.Scale;
            UpdatePanelTextures(s * UiScale);

            _sb.Begin(UiMatrix);
            _sb.FillRectangle(panel.At, panel.Size * s, PanelFill, 14f * s);
            _sb.BorderRectangle(panel.At, panel.Size * s, PanelEdge, 1f, 14f * s);
            _sb.End();

            _sb.Begin(UiMatrix);
            Vector2 wheel = new(WheelRadius);
            _sb.FillRectangle(panel.ToScreen(WheelAt - wheel), wheel * 2f * s, _ringTexture!);
            _sb.FillRectangle(panel.ToScreen(WheelAt - wheel), wheel * 2f * s, _triangleTexture!);
            Vector2 strip = new(PanelWidth, StripHeight);
            for (int i = 0; i < 3; i++) {
                _sb.FillRectangle(panel.ToScreen(StripAt(i)), strip * s, _stripTextures[i]!, 4f * s);
            }
            if (_settings.ShowPalette) _cp.DrawGrid(_sb, panel.ToScreen(panel.Palette), new Vector2(PanelWidth, PaletteHeight) * s, PanelColor);
            _sb.End();

            _sb.Begin(UiMatrix);
            DrawPanelSwatches(panel);
            DrawSwatches(panel);
            float turn = (float)(HueRing.Turn(_picked.H) * Math.Tau);
            Vector2 onRing = -new Vector2(MathF.Cos(turn), MathF.Sin(turn)) * (WheelRadius - RingWidth / 2f);
            Marker(panel.ToScreen(WheelAt + onRing), RingWidth / 2f, (_picked with { S = 1.0, V = 1.0 }).ToColor());
            float pure = (float)(_picked.S * _picked.V);
            float white = (float)_picked.V - pure;
            Vector2 inTriangle = TriBlack * (1f - white - pure) + TriWhite * white + TriPure * pure;
            Marker(panel.ToScreen(WheelAt + inTriangle), 8f, PanelColor);
            for (int i = 0; i < 3; i++) {
                // A tick for the color the strips started from.
                if (_strips[i] != 0.5f) {
                    Vector2 middle = StripAt(i) + new Vector2(PanelWidth / 2f, 0f);
                    _sb.FillLine(panel.ToScreen(middle), panel.ToScreen(middle + new Vector2(0f, StripHeight)), 2f * s, TWColor.Black);
                    _sb.FillLine(panel.ToScreen(middle), panel.ToScreen(middle + new Vector2(0f, StripHeight)), 1f * s, TWColor.White);
                }
                Vector2 at = panel.ToScreen(StripAt(i) + new Vector2(PanelWidth * _strips[i] - 5f, -2f));
                Vector2 size = new Vector2(10f, StripHeight + 4f) * s;
                _sb.BorderRectangle(at, size, TWColor.Black, 4f * s, 4f * s);
                _sb.BorderRectangle(at + new Vector2(s), size - new Vector2(2f * s), TWColor.White, 2f * s, 3f * s);
            }
            _sb.End();

            void Marker(Vector2 at, float radius, Color fill) {
                _sb.FillCircle(at, radius * s, fill);
                _sb.BorderCircle(at, radius * s, TWColor.Black, 4f * s);
                _sb.BorderCircle(at, (radius - 1f) * s, TWColor.White, 2f * s);
            }
        }

        private void DrawPanelSwatches(PanelLayout panel) {
            float s = panel.Scale;
            _sb.FillCircle(panel.ToScreen(InkAt), SwatchRadius * s, _color);
            _sb.BorderCircle(panel.ToScreen(InkAt), SwatchRadius * s, _panelBackground ? IconOff : SelectAccent, 2f * s);

            Vector2 half = new(SwatchRadius * 0.9f);
            _sb.FillRectangle(panel.ToScreen(PaperAt - half), half * 2f * s, _bgColor, 4f * s);
            _sb.BorderRectangle(panel.ToScreen(PaperAt - half), half * 2f * s, _panelBackground ? SelectAccent : IconOff, 2f * s, 4f * s);

            Vector2 c = panel.ToScreen(DropperAt);
            float r = SwatchRadius * s;
            _sb.FillCircle(c, r, _dropperArmed ? FaceOn : FaceIdle);
            DrawEyedropper(c - DropperAxis * r * 0.55f, r, IconTint, 0f);

            c = panel.ToScreen(PaletteToggleAt);
            _sb.FillCircle(c, r, FaceIdle);
            Vector2 cell = new(r * 0.28f);
            for (int i = 0; i < 9; i++) {
                Vector2 at = c + new Vector2(i % 3 - 1, i / 3 - 1) * r * 0.38f;
                _sb.FillRectangle(at - cell / 2f, cell, _settings.ShowPalette ? IconTint : IconOff, 1f * s);
            }
        }

        private void DrawSwatches(PanelLayout panel) {
            float s = panel.Scale;
            List<Color> colors = _cp.Swatches;
            bool dragged = _panelGrab == PanelGrab.Swatch && _swatchDragged;
            int target = dragged ? SwatchTarget(panel) : -1;
            float half = (SwatchCell / 2f - 2f) * s;

            int cell = 0;
            for (int i = 0; i < colors.Count; i++) {
                if (dragged && i == _swatch) continue;
                // The others make room for it.
                if (cell == target) cell++;
                Fill(Center(cell++), half, colors[i], colors[i] == PanelColor);
            }

            if (colors.Count < MaxSwatches) {
                Vector2 c = Center(colors.Count);
                Color tint = colors.Contains(PanelColor) ? IconOff : IconTint;
                Vector2 x = new(5f * s, 0f);
                Vector2 y = new(0f, 5f * s);
                _sb.FillRectangle(c - new Vector2(half), new Vector2(half * 2f), FaceIdle, 5f * s);
                _sb.FillLine(c - x, c + x, 1.2f * s, tint);
                _sb.FillLine(c - y, c + y, 1.2f * s, tint);
            }

            if (!dragged) return;
            // A finger would cover it.
            Vector2 at = _touchOwned >= 0 ? _swatchAt - new Vector2(0f, 40f) : _swatchAt;
            Fill(at, half * 1.4f, colors[_swatch], true);
            if (target < 0) {
                Vector2 a = new(4.5f * s, 4.5f * s);
                Vector2 b = new(4.5f * s, -4.5f * s);
                _sb.FillLine(at - a, at + a, 2f * s, TWColor.Black);
                _sb.FillLine(at - b, at + b, 2f * s, TWColor.Black);
                _sb.FillLine(at - a, at + a, 1f * s, TWColor.White);
                _sb.FillLine(at - b, at + b, 1f * s, TWColor.White);
            }

            Vector2 Center(int i) => panel.ToScreen(
                panel.Swatches + new Vector2(i % SwatchColumns + 0.5f, i / SwatchColumns + 0.5f) * SwatchCell);
            void Fill(Vector2 c, float radius, Color color, bool outlined) {
                Vector2 xy = c - new Vector2(radius);
                Vector2 size = new(radius * 2f);
                _sb.FillRectangle(xy, size, color, 5f * s);
                if (outlined) {
                    _sb.BorderRectangle(xy, size, TWColor.Black, 4f * s, 5f * s);
                    _sb.BorderRectangle(xy, size, TWColor.White, 2f * s, 5f * s);
                } else {
                    // Keeps the ones that match the panel visible.
                    _sb.BorderRectangle(xy, size, PanelEdge, 1f, 5f * s);
                }
            }
        }

        /// <summary>An eyedropper with its tip at a point, pointing down and to the left.</summary>
        private void DrawEyedropper(Vector2 tip, float r, Color color, float grow) {
            Vector2 d = DropperAxis * r;
            Vector2 across = new(-d.Y, d.X);
            _sb.FillLine(tip, tip + d * 0.65f, r * 0.12f + grow, color);
            _sb.FillLine(tip + d * 0.95f, tip + d, r * 0.22f + grow, color);
            _sb.FillLine(tip + d * 0.7f - across * 0.28f, tip + d * 0.7f + across * 0.28f, r * 0.09f + grow, color);
        }
        private static readonly Vector2 DropperAxis = new(0.7071f, -0.7071f);

        /// <summary>Whether the eyedropper is on and waiting for a press on the canvas. A finger
        /// has no hover, so there's nothing to show until it's down.</summary>
        private bool DropperHover => _dropperArmed && PanelOpen && !_touchUi && !_panelHeld && !_panelHover
            && !_showHelp && !_pickColor.Held();

        /// <summary>The cursor of the eyedropper, with the color under it all around.</summary>
        private void DrawDropper() {
            if (_panelGrab != PanelGrab.Dropper && !_dropperHeld && !DropperHover) return;
            Vector2 at = _touchOwned >= 0 ? _touchLastAt : PointerScreen;
            _sb.Begin(UiMatrix);
            _sb.BorderCircle(at, 36f, TWColor.Black, 14f);
            _sb.BorderCircle(at, 35f, TWColor.White, 12f);
            _sb.BorderCircle(at, 33f, SampleCanvas(at), 9f);
            DrawEyedropper(at, 14f, TWColor.Black, 1.5f);
            DrawEyedropper(at, 14f, TWColor.White, 0f);
            _sb.End();
        }

        /// <summary>Redraws whichever of the picker's textures the color or the size left out of
        /// date.</summary>
        private void UpdatePanelTextures(float pixelsPerUnit) {
            int size = Math.Clamp((int)MathF.Ceiling(WheelRadius * 2f * pixelsPerUnit), 16, 1024);
            bool resized = _ringTexture is null || _ringTexture.Width != size;
            if (resized) {
                _ringTexture?.Dispose();
                _triangleTexture?.Dispose();
                _ringTexture = new Texture2D(GraphicsDevice, size, size);
                _triangleTexture = new Texture2D(GraphicsDevice, size, size);
                _panelPixels = new Color[size * size];
                PaintRing(_panelPixels, size);
                _ringTexture.SetData(_panelPixels);
            }
            if (resized || _triangleHue != _picked.H) {
                _triangleHue = _picked.H;
                PaintTriangle(_panelPixels, size, _picked.H);
                _triangleTexture!.SetData(_panelPixels);
            }

            // A strip shows what moving its marker would give, so its own marker doesn't change it.
            for (int i = 0; i < 3; i++) {
                Strips painted = _strips.With(i, 0f);
                if (_stripTextures[i] is not null && _stripsPainted[i] == painted) continue;
                _stripsPainted[i] = painted;
                for (int x = 0; x < _stripPixels.Length; x++) {
                    _stripPixels[x] = _strips.With(i, x / (_stripPixels.Length - 1f)).ToOkhsv().ToColor();
                }
                _stripTextures[i] ??= new Texture2D(GraphicsDevice, _stripPixels.Length, 1);
                _stripTextures[i]!.SetData(_stripPixels);
            }
        }

        private static void PaintRing(Color[] pixels, int size) {
            Color[] hues = new Color[721];
            for (int i = 0; i < hues.Length; i++) hues[i] = new Okhsv(HueRing.Hue(i / 720.0), 1.0, 1.0).ToColor();

            float unit = WheelRadius * 2f / size;
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) * unit - new Vector2(WheelRadius);
                    float d = p.Length();
                    float inside = MathF.Min(WheelRadius - d, d - (WheelRadius - RingWidth)) / unit;
                    if (inside <= 0f) {
                        pixels[y * size + x] = Color.Transparent;
                        continue;
                    }
                    pixels[y * size + x] = hues[(int)(RingTurn(p) * 720f)] * MathF.Min(1f, inside);
                }
            }
        }

        private static void PaintTriangle(Color[] pixels, int size, double hue) {
            // The colors change slowly enough to work out a few and blend between them.
            const int n = 32;
            Span<Vector3> grid = stackalloc Vector3[(n + 1) * (n + 1)];
            for (int v = 0; v <= n; v++) {
                for (int s = 0; s <= n; s++) {
                    grid[v * (n + 1) + s] = new Okhsv(hue, s / (double)n, v / (double)n).ToColor().ToVector3();
                }
            }

            float unit = WheelRadius * 2f / size;
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) * unit - new Vector2(WheelRadius);
                    (float white, float pure) = TriangleWeights(p);
                    // A weight runs from 0 to 1 over the height of the triangle.
                    float inside = MathF.Min(MathF.Min(white, pure), 1f - white - pure) * TriRadius * 1.5f / unit + 0.5f;
                    if (inside <= 0f) {
                        pixels[y * size + x] = Color.Transparent;
                        continue;
                    }
                    float value = Math.Clamp(white + pure, 0f, 1f);
                    float fs = (value > 0f ? Math.Clamp(pure / value, 0f, 1f) : 0f) * n;
                    float fv = value * n;
                    int si = Math.Min((int)fs, n - 1);
                    int vi = Math.Min((int)fv, n - 1);
                    int at = vi * (n + 1) + si;
                    Vector3 c = Vector3.Lerp(
                        Vector3.Lerp(grid[at], grid[at + 1], fs - si),
                        Vector3.Lerp(grid[at + n + 1], grid[at + n + 2], fs - si), fv - vi);
                    pixels[y * size + x] = new Color(c) * MathF.Min(1f, inside);
                }
            }
        }

        PanelGrab _panelGrab = PanelGrab.None;
        /// <summary>Whether the mouse or the pen is what's holding the panel.</summary>
        bool _panelHeld = false;
        bool _panelHover = false;
        /// <summary>Whether a right click that started on the panel is still down. It doesn't drag
        /// the camera.</summary>
        bool _panelResetHeld = false;
        bool _panelPenLast = false;
        Vector2 _panelGrabAt;
        Vector2 _panelDrag;
        TweenPlayer<Vector2>? _panelThrow;
        /// <summary>Where the pointer was over the last few frames of a drag.</summary>
        readonly List<(double Ms, Vector2 At)> _panelTrail = [];
        /// <summary>Whether the panel edits the background instead of the ink.</summary>
        bool _panelBackground = false;
        /// <summary>The next press on the canvas takes its color instead of drawing.</summary>
        bool _dropperArmed = false;
        bool _dropperHeld = false;

        /// <summary>The swatch that's held, where it was pressed, and where it is now.</summary>
        int _swatch;
        Vector2 _swatchFrom;
        Vector2 _swatchAt;
        /// <summary>Whether it moved enough to not be a click.</summary>
        bool _swatchDragged = false;

        Okhsv _picked = new(0.0, 0.0, 1.0);
        Color _pickedColor = TWColor.White;
        /// <summary>Stays anchored to its base color until one is picked some other way, so the
        /// strips can be moved back and forth.</summary>
        Strips _strips = new(new Okhsv(0.0, 0.0, 1.0), 0.5f, 0.5f, 0.5f);

        Texture2D? _ringTexture;
        Texture2D? _triangleTexture;
        double _triangleHue;
        Color[] _panelPixels = [];
        readonly Texture2D?[] _stripTextures = new Texture2D?[3];
        readonly Strips[] _stripsPainted = new Strips[3];
        readonly Color[] _stripPixels = new Color[128];

        ICondition _toggleColorPanel = new KeyboardCondition(Keys.C);
        ICondition _dropper = new KeyboardCondition(Keys.I);
        readonly ICondition _panelMouse = new MouseCondition(MouseButton.LeftButton);
        readonly ICondition _panelReset = new MouseCondition(MouseButton.RightButton);

        const double ThrowSampleMs = 60.0;
        const float MaxThrow = 8000f;
        const float PanelGap = 16f;
        const float PanelInset = 14f;
        const float PanelWidth = 232f;
        const float SwatchRadius = 14f;
        const float SwatchHit = 18f;
        const float WheelRadius = 104f;
        const float RingWidth = 18f;
        const float TriRadius = 80f;
        const float StripHeight = 18f;
        const float StripGap = 10f;
        const float PaletteHeight = 150f;
        const int SwatchColumns = 8;
        const int MaxSwatches = 4 * SwatchColumns;
        const float SwatchCell = PanelWidth / SwatchColumns;
        const float SwatchGap = 12f;
        const float SwatchSlop = 6f;
        const float StripsTop = PanelInset + 2f * SwatchRadius + 14f + 2f * WheelRadius + 14f;
        const float PickerHeight = StripsTop - PanelInset + 3f * StripHeight + 2f * StripGap;

        static readonly Vector2 InkAt = new(PanelInset + SwatchRadius, PanelInset + SwatchRadius);
        static readonly Vector2 PaperAt = InkAt + new Vector2(2f * SwatchRadius + 10f, 0f);
        static readonly Vector2 DropperAt = new(PanelInset + PanelWidth - SwatchRadius, PanelInset + SwatchRadius);
        static readonly Vector2 PaletteToggleAt = DropperAt - new Vector2(2f * SwatchRadius + 10f, 0f);
        static readonly Vector2 WheelAt = new(PanelInset + PanelWidth / 2f, PanelInset + 2f * SwatchRadius + 14f + WheelRadius);
    }
}
