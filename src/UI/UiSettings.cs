using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// P9-D3 UI 可访问性持久化（2026-11-18）：字号档与高对比写
    /// <c>user://ui_settings.cfg</c>（与结局标记同用 ConfigFile，不新建存档结构）。
    /// 读取只发生在 GUI 启动的 HUD 建造之前；headless 审计/自检不读，保持基线可复现。
    /// </summary>
    public static class UiSettings
    {
        public static bool TryLoad(out float fontScale, out bool highContrast, out bool motionEnabled,
            string path = UiAccessibilityRules.SettingsPath)
        {
            fontScale = 1f;
            highContrast = false;
            motionEnabled = true;

            var cfg = new ConfigFile();
            if (cfg.Load(path) != Error.Ok)
                return false;

            Variant scale = cfg.GetValue(UiAccessibilityRules.SectionName,
                UiAccessibilityRules.FontScaleKey, 1.0);
            Variant contrast = cfg.GetValue(UiAccessibilityRules.SectionName,
                UiAccessibilityRules.HighContrastKey, false);
            Variant motion = cfg.GetValue(UiAccessibilityRules.SectionName,
                UiAccessibilityRules.MotionKey, true);
            fontScale = UiAccessibilityRules.SanitizeScale(scale.AsDouble());
            highContrast = contrast.AsBool();
            motionEnabled = motion.AsBool();
            return true;
        }

        public static void Save(float fontScale, bool highContrast, bool motionEnabled,
            string path = UiAccessibilityRules.SettingsPath)
        {
            var cfg = new ConfigFile();
            cfg.Load(path); // 不存在/损坏都按空配置重写
            cfg.SetValue(UiAccessibilityRules.SectionName, UiAccessibilityRules.FontScaleKey,
                UiAccessibilityRules.SanitizeScale(fontScale));
            cfg.SetValue(UiAccessibilityRules.SectionName, UiAccessibilityRules.HighContrastKey,
                highContrast);
            cfg.SetValue(UiAccessibilityRules.SectionName, UiAccessibilityRules.MotionKey,
                motionEnabled);
            Error err = cfg.Save(path);
            if (err != Error.Ok)
                GD.PushWarning($"[P9] ui settings save failed: {err}");
        }
    }
}
