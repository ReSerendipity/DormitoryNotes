using System;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// AUD-02：主/音乐/音效三档音量的纯逻辑。值统一 0..1 线性，
    /// 0 走引擎静音下限 -60dB；标签用整数百分比，便于设置面板断言。
    /// </summary>
    public static class AudioMix
    {
        public const float MinLinear = 0f;
        public const float MaxLinear = 1f;

        public static float Sanitize(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return MaxLinear;
            return (float)Math.Clamp(value, MinLinear, MaxLinear);
        }

        public static float ToDb(float linear)
        {
            float value = Sanitize(linear);
            return value <= 0.0001f ? -60f : (float)(20.0 * Math.Log10(value));
        }

        public static string Label(string channel, float linear)
        {
            return $"{channel}：{(int)Math.Round(Sanitize(linear) * 100)}%";
        }
    }
}
