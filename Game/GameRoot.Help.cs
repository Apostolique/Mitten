using Apos.Input;
using Apos.Tablet;
using Apos.Tweens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;

namespace GameProject {
    /// <summary>
    /// The hint on a canvas nobody has drawn on yet, and the list of controls behind H.
    /// </summary>
    public partial class GameRoot {
        private readonly record struct Control(string Input, string Action);
        private readonly record struct ControlGroup(string Title, Control[] Rows);

        /// <summary>Shows the hint when the drawing has no ink and no history.</summary>
        private void SetupHint() {
            _hintShown = IsUntouched;
        }

        private bool IsUntouched => _drawing.LineCount == 0 && !_drawing.CanUndo && !_drawing.CanRedo;

        private void UpdateHint() {
            if (!_hintShown) return;
            _hintTouch = _touchUi;
            if (_isMouseDrawing || _isTabletDrawing || !IsUntouched) {
                _hintShown = false;
                _hintFade = new FloatTween(1f, 0f, HintFadeMs, Easing.QuadOut).Play();
            }
        }

        /// <summary>A press closes the controls, and is held back until it lifts so that it
        /// doesn't draw.</summary>
        private void UpdateHelp() {
            bool contact = (_draw.Held() && _touchOwned < 0) || PenDown();
            if (_showHelp && contact) {
                _showHelp = false;
                _helpContact = true;
            } else if (!contact) {
                _helpContact = false;
            }
        }

        private bool PenDown() {
            if (!_tabletIsValid) return false;
            // A quick tap can land and lift between two frames.
            foreach (TabletPacket packet in _tablet!.Packets) {
                if (packet.Pressure > 0f) return true;
            }
            return _tablet.State.Pressure > 0f;
        }

        private void DrawHint(Vector2 view) {
            float alpha = _hintShown ? 1f : _hintFade?.Value ?? 0f;
            if (alpha <= 0f || _showHelp) return;

            string title = _hintTouch ? "Draw with one finger" : "Draw anywhere";
            Control[] rows = _hintTouch ? TouchHint : MouseHint;

            Vector2 titleSize = _font.MeasureString(title, HintTitleSize);
            (float inputWidth, float actionWidth) = MeasureRows(rows, TextSize);
            float rowsWidth = inputWidth + ColumnGap + actionWidth;
            float rowsHeight = rows.Length * RowHeight;
            Vector2 size = new(MathF.Max(titleSize.X, rowsWidth), titleSize.Y + HintTitleGap + rowsHeight);
            float scale = FitScale(size, view);
            Vector2 at = (view - size * scale) / 2f;

            // The background can be picked before anything is drawn.
            Color ink = _bgColor.R * 0.299f + _bgColor.G * 0.587f + _bgColor.B * 0.114f > 128f
                ? TWColor.Black : TWColor.White;

            _sb.Begin(UiMatrix);
            _sb.DrawString(_font, title, at + new Vector2((size.X - titleSize.X) / 2f, 0f) * scale,
                HintTitleSize * scale, ink.SetAlpha(0.8f * alpha));
            DrawRows(rows, at + new Vector2((size.X - rowsWidth) / 2f, titleSize.Y + HintTitleGap) * scale,
                inputWidth, scale, ink.SetAlpha(0.7f * alpha), ink.SetAlpha(0.5f * alpha));
            _sb.End();
        }

        private void DrawHelp(Vector2 view) {
            if (!_showHelp) return;

            // Whichever layout leaves the text the biggest, and the narrowest one when tied.
            int[][] layout = HelpLayouts[0];
            Vector2 size = Vector2.Zero;
            float scale = 0f;
            foreach (int[][] candidate in HelpLayouts) {
                Vector2 s = MeasureHelp(candidate);
                float fit = FitScale(s, view);
                if (fit > scale) (layout, size, scale) = (candidate, s, fit);
            }

            Vector2 at = (view - size * scale) / 2f;
            _sb.Begin(UiMatrix);
            _sb.FillRectangle(at, size * scale, HelpFill, 16f * scale);
            _sb.End();

            _sb.Begin(UiMatrix);
            float x = HelpPad;
            foreach (int[] column in layout) {
                (float inputWidth, float actionWidth) = MeasureColumn(column);
                float y = HelpPad;
                foreach (int i in column) {
                    ControlGroup group = HelpGroups[i];
                    _sb.DrawString(_font, group.Title, at + new Vector2(x, y) * scale, TextSize * scale, SelectAccent);
                    y += RowHeight;
                    DrawRows(group.Rows, at + new Vector2(x, y) * scale, inputWidth, scale, TWColor.Gray100, TWColor.Gray400);
                    y += group.Rows.Length * RowHeight + GroupGap;
                }
                x += inputWidth + ColumnGap + actionWidth + HelpColumnGap;
            }
            _sb.End();
        }

        private void DrawRows(Control[] rows, Vector2 at, float inputWidth, float scale, Color input, Color action) {
            for (int i = 0; i < rows.Length; i++) {
                Vector2 row = at + new Vector2(0f, i * RowHeight) * scale;
                _sb.DrawString(_font, rows[i].Input, row, TextSize * scale, input);
                _sb.DrawString(_font, rows[i].Action, row + new Vector2(inputWidth + ColumnGap, 0f) * scale, TextSize * scale, action);
            }
        }

        private (float Input, float Action) MeasureRows(Control[] rows, float size) {
            float input = 0f;
            float action = 0f;
            foreach (Control c in rows) {
                input = MathF.Max(input, _font.MeasureString(c.Input, size).X);
                action = MathF.Max(action, _font.MeasureString(c.Action, size).X);
            }
            return (input, action);
        }
        private (float Input, float Action) MeasureColumn(int[] column) {
            float input = 0f;
            float action = 0f;
            foreach (int i in column) {
                (float a, float b) = MeasureRows(HelpGroups[i].Rows, TextSize);
                input = MathF.Max(input, a);
                action = MathF.Max(action, b);
            }
            return (input, action);
        }
        private Vector2 MeasureHelp(int[][] layout) {
            float width = 2f * HelpPad + (layout.Length - 1) * HelpColumnGap;
            float height = 0f;
            foreach (int[] column in layout) {
                (float input, float action) = MeasureColumn(column);
                width += input + ColumnGap + action;
                float h = (column.Length - 1) * GroupGap;
                foreach (int i in column) h += (HelpGroups[i].Rows.Length + 1) * RowHeight;
                height = MathF.Max(height, h);
            }
            return new Vector2(width, height + 2f * HelpPad);
        }

        private static float FitScale(Vector2 size, Vector2 view) {
            float fit = MathF.Min((view.X - 2f * ScreenGap) / size.X, (view.Y - 2f * ScreenGap) / size.Y);
            return MathHelper.Clamp(fit, 0.1f, 1f);
        }

        bool _hintShown = false;
        bool _hintTouch = false;
        TweenPlayer<float>? _hintFade;

        bool _showHelp = false;
        /// <summary>Whether the press that closed the controls is still down.</summary>
        bool _helpContact = false;

        ICondition _toggleHelp = new KeyboardCondition(Keys.H);

        const double HintFadeMs = 500.0;
        const float HintTitleSize = 28f;
        const float HintTitleGap = 16f;
        const float TextSize = 18f;
        const float RowHeight = 28f;
        const float ColumnGap = 24f;
        const float GroupGap = 20f;
        const float HelpColumnGap = 48f;
        const float HelpPad = 28f;
        const float ScreenGap = 16f;

        static readonly Color HelpFill = TWColor.Gray900.SetAlpha(0.95f);

        static readonly Control[] MouseHint = [
            new("Scroll", "zoom"),
            new("Right drag or hold X", "move"),
            new("Alt", "color"),
            new("Ctrl + Z", "undo"),
            new("H", "all controls"),
        ];
        static readonly Control[] TouchHint = [
            new("Pinch", "zoom"),
            new("Two fingers", "move"),
        ];

        static readonly ControlGroup[] HelpGroups = [
            new("Draw", [
                new("Left click", "draw"),
                new("Shift + Left click", "straight line"),
                new("Ctrl + Shift + Left drag", "brush size"),
                new("Shift + 1-9", "load a brush size"),
                new("Ctrl + Shift + 1-9", "save the brush size"),
                new("Alt", "pick a color"),
                new("Ctrl + Alt", "pick the background"),
                new("C", "color panel"),
                new("Hold I", "color under the cursor"),
                new("E", "eraser"),
                new("R", "link pen and eraser sizes"),
                new("T", "temporary strokes"),
            ]),
            new("Camera", [
                new("Right drag or hold X", "move"),
                new("Scroll", "zoom"),
                new("Ctrl + Middle drag", "zoom"),
                new("Hold Space", "zoom out for a moment"),
                new(", and .", "rotate"),
                new("1-9", "go to a saved view"),
                new("Ctrl + 1-9", "save the view"),
                new("0", "previous view"),
            ]),
            new("Edit", [
                new("Ctrl + Z", "undo"),
                new("Ctrl + Shift + Z", "redo"),
                new("Ctrl + Backspace", "undo everything"),
                new("Ctrl + Shift + Backspace", "redo everything"),
                new("B", "select strokes"),
            ]),
            new("Window", [
                #if !BROWSER
                new("F11", "borderless fullscreen"),
                new("Alt + Enter", "fullscreen"),
                #endif
                new("M", "show or hide the cursor"),
                new("H", "show or hide this"),
                #if !BROWSER
                new("Escape", "quit"),
                #endif
            ]),
        ];

        /// <summary>The groups in each column, by index.</summary>
        static readonly int[][][] HelpLayouts = [
            [[0, 1, 2, 3]],
            [[0, 3], [1, 2]],
            [[0], [1], [2, 3]],
        ];
    }
}
