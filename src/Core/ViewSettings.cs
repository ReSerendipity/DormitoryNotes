using System;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// CTL-04：视角设置纯逻辑 + 当前值。灵敏度和 FOV 都是档位循环，
    /// 反转 Y 是布尔；GUI 启动从 ui_settings.cfg 读，headless 自检保持默认。
    /// </summary>
    public static class ViewSettings
    {
        public static readonly float[] SensitivityScales = { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f };
        public static readonly float[] FirstPersonFovs = { 60f, 65f, 68f, 72f, 78f, 85f };

        public static float SensitivityScale { get; set; } = 1f;
        public static float FirstPersonFov { get; set; } = 68f;
        public static bool InvertY { get; set; }

        public static float SanitizeSensitivity(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return 1f;
            return Nearest(SensitivityScales, (float)value, 1f);
        }

        public static float SanitizeFov(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return 68f;
            return Nearest(FirstPersonFovs, (float)value, 68f);
        }

        public static int IndexOfSensitivity(float value)
        {
            float sanitized = SanitizeSensitivity(value);
            for (int i = 0; i < SensitivityScales.Length; i++)
                if (SensitivityScales[i] == sanitized)
                    return i;
            return 2;
        }

        public static int IndexOfFov(float value)
        {
            float sanitized = SanitizeFov(value);
            for (int i = 0; i < FirstPersonFovs.Length; i++)
                if (FirstPersonFovs[i] == sanitized)
                    return i;
            return 2;
        }

        public static int NextIndex(int index, int length)
        {
            if (length <= 0)
                return 0;
            return ((index % length) + 1) % length;
        }

        public static float SensitivityAt(int index)
        {
            if (index < 0)
                index = 0;
            if (index >= SensitivityScales.Length)
                index = SensitivityScales.Length - 1;
            return SensitivityScales[index];
        }

        public static float FovAt(int index)
        {
            if (index < 0)
                index = 0;
            if (index >= FirstPersonFovs.Length)
                index = FirstPersonFovs.Length - 1;
            return FirstPersonFovs[index];
        }

        public static string SensitivityLabel(float value) =>
            $"灵敏度：{SanitizeSensitivity(value):0.##}x";

        public static string FovLabel(float value) =>
            $"FOV：{SanitizeFov(value):0}°";

        public static string InvertLabel(bool invert) =>
            invert ? "反转：开" : "反转：关";

        private static float Nearest(float[] values, float value, float fallback)
        {
            if (values.Length == 0)
                return fallback;

            float best = values[0];
            float bestDelta = Math.Abs(value - best);
            for (int i = 1; i < values.Length; i++)
            {
                float delta = Math.Abs(value - values[i]);
                if (delta < bestDelta)
                {
                    best = values[i];
                    bestDelta = delta;
                }
            }
            return best;
        }
    }
}
