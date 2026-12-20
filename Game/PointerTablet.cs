#if BROWSER
using System.Collections.Generic;
using System.Runtime.Versioning;

namespace GameProject {
    /// <summary>
    /// Browser counterpart to the Wintab and XInput2 paths. The page queues every pen point it
    /// sees and this drains the queue once a frame, in the same (x, y, pressure) packets the
    /// other two produce.
    /// </summary>
    /// <remarks>
    /// Pen only. A mouse and a finger both arrive as pointer events too, reporting 0.5 and
    /// somewhere around 1 while they are down, and routing those here would draw every mouse
    /// stroke at half thickness. They keep going through the mouse path, which is where they go
    /// on desktop.
    ///
    /// Positions are CSS pixels, which is already the unit the camera works in, so nothing has
    /// to be converted the way the bottom-up screen coordinates from Wintab do.
    /// </remarks>
    [SupportedOSPlatform("browser")]
    public sealed class PointerTablet {
        /// <summary>Whether a pen has been seen. False on a machine driven by a mouse, which is
        /// what sends the game down the mouse path instead.</summary>
        public bool IsValid => BrowserHost.PenSeen();

        /// <summary>Whether the brush should follow the pen rather than the mouse. A pen
        /// leaving proximity puts the system cursor back on the mouse, which the browser
        /// reports as a mouse move to a place the mouse has sat all along.</summary>
        public bool OwnsCursor => BrowserHost.PenOwnsCursor();

        /// <summary>Where the pen is and how hard it is pressed, without taking anything off
        /// the queue a stroke is built from.</summary>
        public (float X, float Y, float Pressure) State {
            get {
                double[] s = BrowserHost.PenState();
                return ((float)s[0], (float)s[1], (float)s[2]);
            }
        }

        /// <summary>Takes everything queued since the last call, as flat (x, y, pressure)
        /// triples.</summary>
        public IEnumerator<(float, float, float)> GetPackets() {
            double[] flat = BrowserHost.DrainPen();
            _packets.Clear();
            for (int i = 0; i + 2 < flat.Length; i += 3) {
                _packets.Add(((float)flat[i], (float)flat[i + 1], (float)flat[i + 2]));
            }
            return _packets.GetEnumerator();
        }

        readonly List<(float, float, float)> _packets = [];
    }
}
#endif
