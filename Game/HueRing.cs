using System;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>
    /// Spaces the hues around a ring by how different they look. In equal steps of hue, most of
    /// the blues would share a few degrees, since they differ in lightness more than in hue.
    /// </summary>
    public static class HueRing {
        /// <summary>Where a hue is on the ring. Both go from 0 to 1.</summary>
        public static double Turn(double hue) => Wrap(Locate(hue) + Offset);

        /// <summary>The hue at a point on the ring, which can be any number of turns.</summary>
        public static double Hue(double turn) {
            double at = Wrap(turn - Offset);
            int i = Below(Lengths, at);
            double t = (at - Lengths[i]) / (Lengths[i + 1] - Lengths[i]);
            return Wrap(Hues[i] + (Hues[i + 1] - Hues[i]) * t);
        }

        /// <summary>The most vivid color the screen has at a hue, in Oklab.</summary>
        public static (double L, double A, double B) Vivid(double hue) {
            (int i, double t) = Find(hue);
            (double l, double a, double b) = Colors[i];
            (double l2, double a2, double b2) = Colors[i + 1];
            return (l + (l2 - l) * t, a + (a2 - a) * t, b + (b2 - b) * t);
        }

        private static double Locate(double hue) {
            (int i, double t) = Find(hue);
            return Lengths[i] + (Lengths[i + 1] - Lengths[i]) * t;
        }

        private static (int Segment, double T) Find(double hue) {
            double h = Wrap(hue);
            if (h < Hues[0]) h += 1.0;
            int i = Below(Hues, h);
            return (i, (h - Hues[i]) / (Hues[i + 1] - Hues[i]));
        }

        /// <summary>The last segment that starts at or before a value.</summary>
        private static int Below(double[] values, double x) {
            int low = 0;
            int high = values.Length - 2;
            while (low < high) {
                int mid = (low + high + 1) / 2;
                if (values[mid] <= x) {
                    low = mid;
                } else {
                    high = mid - 1;
                }
            }
            return low;
        }

        private static double Wrap(double x) => x - Math.Floor(x);

        /// <summary>The edge of what the screen can show, from red through yellow and back.</summary>
        private static Color Edge(int i) {
            int up = i % 255;
            int down = 255 - up;
            return (i / 255 % 6) switch {
                0 => new Color(255, up, 0),
                1 => new Color(down, 255, 0),
                2 => new Color(0, 255, up),
                3 => new Color(0, down, 255),
                4 => new Color(up, 0, 255),
                _ => new Color(255, 0, down)
            };
        }

        // The edge's colors, with the hue of each and how far along the edge it is.
        private const int Count = 6 * 255 + 1;
        private static readonly (double L, double A, double B)[] Colors = new (double, double, double)[Count];
        private static readonly double[] Hues = new double[Count];
        private static readonly double[] Lengths = new double[Count];
        private static readonly double Offset;

        static HueRing() {
            for (int i = 0; i < Count; i++) {
                (double l, double a, double b) = Colors[i] = Okhsv.ToOklab(Edge(i));
                double hue = Math.Atan2(b, a) / Math.Tau;
                if (i == 0) {
                    Hues[0] = Wrap(hue);
                    continue;
                }
                Hues[i] = hue - Math.Round(hue - Hues[i - 1]);
                (double l0, double a0, double b0) = Colors[i - 1];
                Lengths[i] = Lengths[i - 1] + Math.Sqrt((l - l0) * (l - l0) + (a - a0) * (a - a0) + (b - b0) * (b - b0));
            }
            double total = Lengths[^1];
            for (int i = 0; i < Count; i++) Lengths[i] /= total;

            // The hue overshoots by a hair on the way to pure blue and comes back. Those blues get
            // squeezed in right before it, so that every hue has a single color.
            for (int i = Count - 2; i >= 0; i--) Hues[i] = Math.Min(Hues[i], Hues[i + 1] - 1e-7);

            // Orange sits where it would with the hues evenly spaced.
            const double orange = 0.125;
            Offset = orange - Locate(orange);
        }
    }
}
