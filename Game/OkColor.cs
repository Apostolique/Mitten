using System;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>
    /// Okhsv, a hue, saturation and value model on top of Oklab. Every value from 0 to 1 is a
    /// color the screen can show, and the hue looks the same from dark to light. From Björn
    /// Ottosson's https://bottosson.github.io/posts/colorpicker/.
    /// </summary>
    public readonly record struct Okhsv(double H, double S, double V) {
        public Color ToColor() {
            double v = Math.Clamp(V, 0.0, 1.0);
            double s = Math.Clamp(S, 0.0, 1.0);
            if (v <= 0.0) return Color.Black;

            (double sMax, double tMax, double a, double b) = Limits(H);
            double k = 1.0 - S0 / sMax;

            // As if the gamut were a triangle, then corrected for its curved top.
            double d = S0 + tMax - tMax * k * s;
            double lv = 1.0 - s * S0 / d;
            double cv = s * tMax * S0 / d;
            double lvt = ToeInverse(lv);
            double cvt = cv * lvt / lv;
            double l = ToeInverse(v * lv);
            double c = v * cv * l / (v * lv);
            double scale = TopScale(lvt, a * cvt, b * cvt);

            (double r, double g, double bl) = ToLinear(l * scale, a * c * scale, b * c * scale);
            return new Color(Encode(r), Encode(g), Encode(bl));
        }

        /// <summary>A gray has no hue and black has no saturation either, so those come from
        /// <paramref name="keep"/>.</summary>
        public static Okhsv FromColor(Color color, Okhsv keep) {
            if (color.R == 0 && color.G == 0 && color.B == 0) return keep with { V = 0.0 };

            (double l, double a, double b) = ToOklab(color);
            if (color.R == color.G && color.G == color.B) return new Okhsv(keep.H, 0.0, Math.Clamp(Toe(l), 0.0, 1.0));

            double c = Math.Sqrt(a * a + b * b);
            a /= c;
            b /= c;
            double h = Math.Atan2(b, a) / Math.Tau;
            if (h < 0.0) h += 1.0;
            (double sMax, double tMax, _, _) = Limits(h);
            double k = 1.0 - S0 / sMax;

            double t = tMax / (c + l * tMax);
            double lv = t * l;
            double cv = t * c;
            double lvt = ToeInverse(lv);
            double cvt = cv * lvt / lv;
            l /= TopScale(lvt, a * cvt, b * cvt);

            return new Okhsv(
                h,
                Math.Clamp((S0 + tMax) * cv / (tMax * S0 + tMax * k * cv), 0.0, 1.0),
                Math.Clamp(Toe(l) / lv, 0.0, 1.0));
        }

        private static double TopScale(double l, double a, double b) {
            (double r, double g, double bl) = ToLinear(l, a, b);
            return Math.Cbrt(1.0 / Math.Max(Math.Max(r, g), Math.Max(bl, 1e-12)));
        }

        /// <summary>The slopes of the gamut's two sides at a hue, from black and from white to
        /// its most vivid color, and the direction that color is in.</summary>
        private static (double S, double T, double A, double B) Limits(double hue) {
            (double l, double a, double b) = HueRing.Vivid(hue);
            double c = Math.Sqrt(a * a + b * b);
            return (c / l, c / (1.0 - l), a / c, b / c);
        }

        private static (double R, double G, double B) ToLinear(double l, double a, double b) {
            double x = l + 0.3963377774 * a + 0.2158037573 * b;
            double y = l - 0.1055613458 * a - 0.0638541728 * b;
            double z = l - 0.0894841775 * a - 1.2914855480 * b;
            x = x * x * x;
            y = y * y * y;
            z = z * z * z;
            return (
                4.0767416621 * x - 3.3077115913 * y + 0.2309699292 * z,
                -1.2684380046 * x + 2.6097574011 * y - 0.3413193965 * z,
                -0.0041960863 * x - 0.7034186147 * y + 1.7076147010 * z);
        }
        public static (double L, double A, double B) ToOklab(Color color) {
            double r = Decode(color.R);
            double g = Decode(color.G);
            double b = Decode(color.B);
            double x = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
            double y = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
            double z = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
            return (
                0.2104542553 * x + 0.7936177850 * y - 0.0040720468 * z,
                1.9779984951 * x - 2.4285922050 * y + 0.4505937099 * z,
                0.0259040371 * x + 0.7827717662 * y - 0.8086757660 * z);
        }

        // Oklab's lightness runs dark, and the toe brings it in line with what middle gray
        // looks like.
        private static double Toe(double x) {
            double d = K3 * x - K1;
            return 0.5 * (d + Math.Sqrt(d * d + 4.0 * K2 * K3 * x));
        }
        private static double ToeInverse(double x) => (x * x + K1 * x) / (K3 * (x + K2));

        private static double Decode(byte c) {
            double x = c / 255.0;
            return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
        }
        private static byte Encode(double x) {
            x = Math.Clamp(x, 0.0, 1.0);
            x = x <= 0.0031308 ? x * 12.92 : 1.055 * Math.Pow(x, 1.0 / 2.4) - 0.055;
            return (byte)Math.Round(x * 255.0);
        }

        private const double S0 = 0.5;
        private const double K1 = 0.206;
        private const double K2 = 0.03;
        private const double K3 = (1.0 + K1) / (1.0 + K2);
    }
}
