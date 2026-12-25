using System;
using Microsoft.Xna.Framework;
using Xunit;

namespace GameProject.Tests {
    public class HueRingTests {
        [Fact]
        public void HuesComeBackTheSame() {
            for (int i = 0; i < 3600; i++) {
                double h = i / 3600.0;
                double error = HueRing.Hue(HueRing.Turn(h)) - h;
                error -= Math.Round(error);
                Assert.True(Math.Abs(error) < 1e-6, $"{h} is off by {error}");
            }
        }

        [Fact]
        public void BluesGetTheirShareAndOrangeStaysPut() {
            Assert.Equal(0.125, HueRing.Turn(0.125), 6);
            double blues = Turn(new Color(0, 0, 255)) - Turn(new Color(0, 128, 255));
            Assert.InRange(blues * 360.0, 28.0, 36.0);
        }

        [Fact]
        public void NeighboursLookAlike() {
            for (int i = 0; i < 720; i++) {
                double apart = Difference(Vivid(i / 720.0), Vivid((i + 1) / 720.0));
                Assert.True(apart < 0.01, $"{i / 2.0} degrees: {Vivid(i / 720.0)} to {Vivid((i + 1) / 720.0)}");
            }
        }

        private static Color Vivid(double turn) => new Okhsv(HueRing.Hue(turn), 1.0, 1.0).ToColor();
        private static double Difference(Color x, Color y) {
            (double l, double a, double b) = Okhsv.ToOklab(x);
            (double l2, double a2, double b2) = Okhsv.ToOklab(y);
            return Math.Sqrt((l - l2) * (l - l2) + (a - a2) * (a - a2) + (b - b2) * (b - b2));
        }
        private static double Turn(Color c) => HueRing.Turn(Okhsv.FromColor(c, default).H);
    }
}
