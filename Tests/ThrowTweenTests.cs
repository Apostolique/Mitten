using Microsoft.Xna.Framework;
using Xunit;

namespace GameProject.Tests {
    public class ThrowTweenTests {
        [Fact]
        public void KeepsTheSpeedItWasLetGoAt() {
            ThrowTween t = new(new Vector2(-300f, 100f), new Vector2(-2000f, 500f), new Vector2(-1f, 1f));
            Assert.Equal(new Vector2(-300f, 100f), t.ValueAt(0.0));
            Vector2 speed = (t.ValueAt(0.1) - t.ValueAt(0.0)) / 0.0001f;
            Assert.InRange(speed.X, -2050f, -1900f);
            Assert.InRange(speed.Y, 450f, 550f);
        }

        [Theory]
        [InlineData(-900f, 0f)]
        [InlineData(-900f, 5000f)]
        [InlineData(0f, 8000f)]
        [InlineData(-900f, -3000f)]
        public void StaysInsideAndComesToRest(float from, float velocity) {
            ThrowTween t = new(new Vector2(from, 0f), new Vector2(velocity, 0f), new Vector2(-1f, 1f));
            for (int ms = 0; ms <= 1000; ms++) Assert.True(t.ValueAt(ms).X <= 0f, $"{ms}: {t.ValueAt(ms)}");
            Assert.InRange(t.ValueAt(999.0).X, -0.5f, 0f);
        }

        [Fact]
        public void ASlightlySlantedThrowOnlyGoesSideways() {
            Assert.Equal(new Vector2(-2000f, 0f), ThrowTween.Landing(Vector2.Zero, new Vector2(-4000f, 600f)));
            Assert.Equal(new Vector2(-2000f, 1000f), ThrowTween.Landing(Vector2.Zero, new Vector2(-4000f, 2000f)));
        }
    }
}
