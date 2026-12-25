using System;
using Apos.Tweens;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>
    /// Something let go at a speed and pulled to the origin by a spring. The origin is a corner
    /// it can't go past, so it bounces off its walls.
    /// </summary>
    /// <param name="from">Where it was let go.</param>
    /// <param name="velocity">How fast it was going, in units per second.</param>
    /// <param name="inside">Which way the inside of the corner is, as 1 or -1 on each axis.</param>
    public class ThrowTween(Vector2 from, Vector2 velocity, Vector2 inside) : ITween<Vector2> {
        public double Duration => 1000.0;

        public Vector2 ValueAt(double ms) {
            if (ms >= Duration) return Vector2.Zero;
            float t = MathF.Max(0f, (float)ms / 1000f);
            return new Vector2(
                Axis(from.X, velocity.X, inside.X, t),
                Axis(from.Y, velocity.Y, inside.Y, t));
        }

        /// <summary>Where a throw is headed, to tell which corner it's meant for.</summary>
        public static Vector2 Landing(Vector2 at, Vector2 velocity) {
            // A throw to the side is never perfectly level, and shouldn't switch between the top
            // and the bottom because of it.
            Vector2 speed = new(MathF.Abs(velocity.X), MathF.Abs(velocity.Y));
            if (speed.X < speed.Y * Slant) velocity.X = 0f;
            if (speed.Y < speed.X * Slant) velocity.Y = 0f;
            return at + velocity * Reach;
        }

        // Critically damped, so without a throw it comes to rest without passing the origin.
        private static float Axis(float from, float velocity, float inside, float t) {
            float p = (from + (velocity + Stiffness * from) * t) * MathF.Exp(-Stiffness * t);
            return p * inside < 0f ? -p * Bounce : p;
        }

        private const float Stiffness = 14f;
        private const float Bounce = 0.35f;
        private const float Slant = 0.35f;
        private const float Reach = 0.5f;
    }
}
