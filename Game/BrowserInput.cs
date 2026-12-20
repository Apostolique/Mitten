#if BROWSER
using System.Collections.Generic;
using Apos.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using MouseState = Microsoft.Xna.Framework.Input.MouseState;

namespace GameProject {
    /// <summary>
    /// The real devices, with positions in CSS pixels. MonoGame reports the mouse and touch in
    /// the canvas's own pixels, which the page sizes in device pixels, while the game lays out
    /// in CSS pixels and leaves the difference to <see cref="GameRoot.UiScale"/>.
    /// </summary>
    public sealed class BrowserInput : IInputSource {
        public BrowserInput(Game game) {
            _game = game;
        }

        public bool IsActive => _game.IsActive;
        public int WindowWidth => (int)(Back.BackBufferWidth / GameRoot.UiScale);
        public int WindowHeight => (int)(Back.BackBufferHeight / GameRoot.UiScale);

        public MouseState GetMouse() {
            MouseState m = Mouse.GetState();
            float s = GameRoot.UiScale;
            return new MouseState(
                (int)(m.X / s), (int)(m.Y / s), m.ScrollWheelValue,
                m.LeftButton, m.MiddleButton, m.RightButton, m.XButton1, m.XButton2,
                m.HorizontalScrollWheelValue);
        }

        public KeyboardState GetKeyboard() => Keyboard.GetState();

        public GamePadState GetGamePad(int index) => GamePad.GetState(index);

        public TouchCollection GetTouch() {
            // Touch positions come out scaled to this, so it has to follow the back buffer.
            TouchPanel.DisplayWidth = Back.BackBufferWidth;
            TouchPanel.DisplayHeight = Back.BackBufferHeight;

            TouchCollection touches = TouchPanel.GetState();
            float s = GameRoot.UiScale;
            _touches.Clear();
            foreach (TouchLocation t in touches) {
                t.TryGetPreviousLocation(out TouchLocation previous);
                _touches.Add(new TouchLocation(
                    t.Id, t.State, t.Position / s,
                    previous.State, previous.Position / s));
            }
            return new TouchCollection(_touches.ToArray());
        }

        public IEnumerable<TextInputEventArgs> TakeTextInput() => [];

        PresentationParameters Back => _game.GraphicsDevice.PresentationParameters;

        readonly Game _game;
        readonly List<TouchLocation> _touches = [];
    }
}
#endif
