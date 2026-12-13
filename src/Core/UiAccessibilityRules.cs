using System;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// P9-D3 可访问性纯逻辑（2026-11-18）：字号 100/125/150% 档位、档位循环、
    /// 高对比标签与持久化键名。抽成纯 C# 是为了让 xUnit 不依赖引擎即可断言；
    /// UI 层的实际字体/底板落地在 <c>UI.HudTheme</c>，持久化在 <c>UI.UiSettings</c>。
    ///
    /// 红线：只服务显示层，不改玩法数值/存档结构；headless 审计与自检默认 100%，
    /// 只有 GUI 启动读 <c>user://ui_settings.cfg</c>。
    /// </summary>
    public static class UiAccessibilityRules
    {
        public const string SettingsPath = "user://ui_settings.cfg";
        public const string SectionName = "accessibility";
        public const string FontScaleKey = "font_scale";
        public const string HighContrastKey = "high_contrast";
        public const string MotionKey = "motion";
        /// <summary>HQ-10：画质档与可访问性共用 ui_settings.cfg 的 accessibility 段。</summary>
        public const string QualityKey = "quality";
        /// <summary>CTL-04：视角设置共用 ui_settings.cfg。</summary>
        public const string SensitivityKey = "look_sensitivity";
        public const string FirstPersonFovKey = "first_person_fov";
        public const string InvertYKey = "invert_y";
        /// <summary>AUD-02：主/音乐/音效三档音量共用 ui_settings.cfg。</summary>
        public const string MasterVolumeKey = "volume_master";
        public const string MusicVolumeKey = "volume_music";
        public const string SfxVolumeKey = "volume_sfx";
        /// <summary>CTL-04：改键表独立段，键名即 InputMap 动作名。</summary>
        public const string KeyBindSectionName = "keybindings";

        /// <summary>三档字号（比例，不是像素）。</summary>
        public static readonly float[] FontScales = { 1f, 1.25f, 1.5f };

        /// <summary>任意数值归一到最近档位；NaN/∞ 回 100%。</summary>
        public static float SanitizeScale(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return FontScales[0];

            float best = FontScales[0];
            double bestDelta = Math.Abs(value - best);
            for (int i = 1; i < FontScales.Length; i++)
            {
                double delta = Math.Abs(value - FontScales[i]);
                if (delta < bestDelta)
                {
                    best = FontScales[i];
                    bestDelta = delta;
                }
            }
            return best;
        }

        /// <summary>档位索引（按归一后的比例查）。</summary>
        public static int IndexOfScale(float scale)
        {
            float sanitized = SanitizeScale(scale);
            for (int i = 0; i < FontScales.Length; i++)
            {
                if (FontScales[i] == sanitized)
                    return i;
            }
            return 0;
        }

        /// <summary>点击「字号」循环到下一档：100%→125%→150%→100%。</summary>
        public static int NextIndex(int index)
        {
            if (index < 0)
                index = 0;
            int length = FontScales.Length;
            int normalized = index % length;
            return (normalized + 1) % length;
        }

        /// <summary>索引取档位；越界收敛到两端。</summary>
        public static float ScaleAt(int index)
        {
            if (index < 0)
                index = 0;
            if (index >= FontScales.Length)
                index = FontScales.Length - 1;
            return FontScales[index];
        }

        /// <summary>按钮文案：字号：100% / 125% / 150%。</summary>
        public static string FontScaleLabel(float scale)
        {
            return $"字号：{(int)Math.Round(SanitizeScale(scale) * 100)}%";
        }

        /// <summary>按钮文案：对比：标准 / 对比：高。</summary>
        public static string ContrastLabel(bool highContrast)
        {
            return highContrast ? "对比：高" : "对比：标准";
        }

        /// <summary>按钮文案：动效：开 / 动效：关（关 = 跳过淡入淡出/按钮补间）。</summary>
        public static string MotionLabel(bool motionEnabled)
        {
            return motionEnabled ? "动效：开" : "动效：关";
        }
    }
}
