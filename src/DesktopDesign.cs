using System.Drawing;

namespace WorkCountdown
{
    // design/gemini-easing.html 导出的七点 PCHIP 曲线，所有卡片用同一条毫秒时间轴。
    internal static class CardExpansion
    {
        internal const int DurationMs = 780;
        private static readonly int[] Times = { 0, 65, 474, 514, 540, 582, DurationMs };
        private static readonly double[] Percent = { 0, 9.7, 26.2, 67.7, 83.2, 92.8, 100 };
        private static readonly double[] Slopes = BuildSlopes();

        // 时间间隔不均匀。内点用相邻割线斜率的加权调和平均，避免急加速时超调。
        private static double[] BuildSlopes()
        {
            int n = Times.Length - 1;
            var h = new double[n];
            var s = new double[n];
            var d = new double[n + 1];
            for (int i = 0; i < n; i++)
            {
                h[i] = Times[i + 1] - Times[i];
                s[i] = (Percent[i + 1] - Percent[i]) / h[i];
            }
            d[0] = Endpoint(h[0], h[1], s[0], s[1]);
            d[n] = Endpoint(h[n - 1], h[n - 2], s[n - 1], s[n - 2]);
            for (int i = 1; i < n; i++)
            {
                if (s[i - 1] * s[i] <= 0) continue;
                double a = 2 * h[i] + h[i - 1], b = h[i] + 2 * h[i - 1];
                d[i] = (a + b) / (a / s[i - 1] + b / s[i]);
            }
            return d;
        }

        private static double Endpoint(double a, double b, double u, double v)
        {
            double slope = ((2 * a + b) * u - a * v) / (a + b);
            if (slope * u <= 0) return 0;
            return u * v < 0 && System.Math.Abs(slope) > 3 * System.Math.Abs(u) ? 3 * u : slope;
        }

        internal static bool Enabled(UiSettings ui)
        {
            return !ui.reducedMotion && !System.Windows.Forms.SystemInformation.HighContrast;
        }

        internal static double Progress(int elapsedMs)
        {
            if (elapsedMs <= 0) return 0;
            if (elapsedMs >= DurationMs) return 1;
            int i = 0;
            while (elapsedMs > Times[i + 1]) i++;
            double h = Times[i + 1] - Times[i];
            double t = (elapsedMs - Times[i]) / h, v = 1 - t;
            return (Percent[i] * v * v * (1 + 2 * t) + Percent[i + 1] * t * t * (1 + 2 * v)
                + h * t * v * (Slopes[i] * v - Slopes[i + 1] * t)) / 100;
        }
    }

    internal static class DesktopDesign
    {
        public static readonly Color Action = Color.FromArgb(43, 87, 166);
        public static readonly Color Ink = Color.FromArgb(31, 44, 64);
        public static readonly Color Secondary = Color.FromArgb(78, 95, 118);
        public static readonly Color Canvas = Color.FromArgb(244, 247, 250);
        public static readonly Color Rail = Color.FromArgb(232, 238, 245);
        public static readonly Color Border = Color.FromArgb(215, 224, 234);
        public static readonly Color Selected = Color.FromArgb(231, 239, 253);
        public static readonly Color QuietInk = Color.FromArgb(91, 108, 128);
        public static readonly Color Warning = Color.FromArgb(245, 196, 0);
        public const float SecondaryMix = 0.23f;
        public const float QuietMix = 0.38f;
        public const int NavDurationMs = 180;
    }
}
