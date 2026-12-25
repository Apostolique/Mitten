using System;
using Microsoft.Xna.Framework;
using Xunit;

namespace GameProject.Tests {
    public class OkColorTests {
        [Fact]
        public void ColorsComeBackTheSame() {
            for (int r = 0; r <= 255; r += 5) {
                for (int g = 0; g <= 255; g += 5) {
                    for (int b = 0; b <= 255; b += 5) {
                        Color c = new(r, g, b);
                        Okhsv hsv = Okhsv.FromColor(c, default);
                        Color back = hsv.ToColor();
                        // The model cuts a sliver off the edge of the blues.
                        int slack = b > r && b > g ? 4 : 1;
                        Assert.True(
                            Math.Abs(back.R - r) <= slack && Math.Abs(back.G - g) <= slack && Math.Abs(back.B - b) <= slack,
                            $"{c} came back as {back} through {hsv}");
                    }
                }
            }
        }

        [Fact]
        public void CornersAreBlackWhiteAndAPureColor() {
            for (int i = 0; i < 360; i++) {
                double h = i / 360.0;
                Assert.Equal(Color.Black, new Okhsv(h, 1.0, 0.0).ToColor());
                Assert.Equal(Color.White, new Okhsv(h, 0.0, 1.0).ToColor());

                Color c = new Okhsv(h, 1.0, 1.0).ToColor();
                Assert.True(Math.Max(c.R, Math.Max(c.G, c.B)) >= 254, $"{h}: {c}");
                Assert.True(Math.Min(c.R, Math.Min(c.G, c.B)) <= 8, $"{h}: {c}");
            }
        }

        [Fact]
        public void GrayAndBlackKeepWhatTheyLost() {
            Okhsv keep = new(0.3, 0.7, 0.9);
            Assert.Equal(0.3, Okhsv.FromColor(Color.Gray, keep).H);
            Assert.Equal(keep with { V = 0.0 }, Okhsv.FromColor(Color.Black, keep));
        }
    }
}
