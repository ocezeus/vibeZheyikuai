using System.Drawing;

namespace WorkCountdown
{
    // 与 design/gemini-easing.html 的 gemini-B 共用四次缓出。导出的点仅是舍入后的采样。
    internal static class CardExpansion
    {
        internal const int DurationMs = 780;

        internal static bool Enabled(UiSettings ui)
        {
            return !ui.reducedMotion && !System.Windows.Forms.SystemInformation.HighContrast;
        }

        internal static double Progress(int elapsedMs)
        {
            if (elapsedMs <= 0) return 0;
            if (elapsedMs >= DurationMs) return 1;
            double rest = 1 - elapsedMs / (double)DurationMs;
            return 1 - rest * rest * rest * rest;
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
