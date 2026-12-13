using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.World;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// P9-D3 / HQ-10 UI 设置持久化：字号档、高对比、动效与画质写
    /// <c>user://ui_settings.cfg</c>（与结局标记同用 ConfigFile，不新建存档结构）。
    /// 读取只发生在 GUI 启动的 HUD/场景建造之前；headless 审计/自检不读，保持基线可复现。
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

        /// <summary>HQ-10：读取玩家画质档；缺键/损坏回退 Medium，返回 false 仅表示没有可用配置。</summary>
        public static bool TryLoadQuality(out VisualQuality quality,
            string path = UiAccessibilityRules.SettingsPath)
        {
            quality = VisualQualitySettings.Default;
            var cfg = new ConfigFile();
            if (cfg.Load(path) != Error.Ok)
                return false;

            Variant value = cfg.GetValue(UiAccessibilityRules.SectionName,
                UiAccessibilityRules.QualityKey, VisualQualitySettings.Default.ToString());
            quality = VisualQualitySettings.Parse(value.AsString(), VisualQualitySettings.Default);
            return true;
        }

        /// <summary>HQ-10：只写 quality 键，保留同一 cfg 内的字号/对比/动效值。</summary>
        public static void SaveQuality(VisualQuality quality,
            string path = UiAccessibilityRules.SettingsPath)
        {
            var cfg = new ConfigFile();
            cfg.Load(path);
            cfg.SetValue(UiAccessibilityRules.SectionName, UiAccessibilityRules.QualityKey,
                quality.ToString());
            Error err = cfg.Save(path);
            if (err != Error.Ok)
                GD.PushWarning($"[P9] quality setting save failed: {err}");
        }

        /// <summary>CTL-04：读取灵敏度/FOV/反转；缺键回默认，损坏值走 Sanitize。</summary>
        public static void LoadView(string path = UiAccessibilityRules.SettingsPath)
        {
            var cfg = new ConfigFile();
            if (cfg.Load(path) != Error.Ok)
                return;

            Variant sensitivity = cfg.GetValue(UiAccessibilityRules.SectionName,
                UiAccessibilityRules.SensitivityKey, 1.0);
            Variant fov = cfg.GetValue(UiAccessibilityRules.SectionName,
                UiAccessibilityRules.FirstPersonFovKey, 68.0);
            Variant invert = cfg.GetValue(UiAccessibilityRules.SectionName,
                UiAccessibilityRules.InvertYKey, false);

            Core.ViewSettings.SensitivityScale =
                Core.ViewSettings.SanitizeSensitivity(sensitivity.AsDouble());
            Core.ViewSettings.FirstPersonFov =
                Core.ViewSettings.SanitizeFov(fov.AsDouble());
            Core.ViewSettings.InvertY = invert.AsBool();
        }

        /// <summary>CTL-04：只写视角三键，保留同一 cfg 内的其他设置。</summary>
        public static void SaveView(string path = UiAccessibilityRules.SettingsPath)
        {
            var cfg = new ConfigFile();
            cfg.Load(path);
            cfg.SetValue(UiAccessibilityRules.SectionName, UiAccessibilityRules.SensitivityKey,
                Core.ViewSettings.SensitivityScale);
            cfg.SetValue(UiAccessibilityRules.SectionName, UiAccessibilityRules.FirstPersonFovKey,
                Core.ViewSettings.FirstPersonFov);
            cfg.SetValue(UiAccessibilityRules.SectionName, UiAccessibilityRules.InvertYKey,
                Core.ViewSettings.InvertY);
            Error err = cfg.Save(path);
            if (err != Error.Ok)
                GD.PushWarning($"[CTL-04] view settings save failed: {err}");
        }

        /// <summary>
        /// CTL-04：读取改键表。键名用 InpMap 动作名（dn_move_forward…），
        /// 值用 Godot Key 枚举名；缺段/坏值回默认，冲突由 KeyBindingRules.Load 裁决。
        /// </summary>
        public static void LoadKeyBindings(string path = UiAccessibilityRules.SettingsPath)
        {
            var cfg = new ConfigFile();
            if (cfg.Load(path) != Error.Ok)
            {
                KeyBindingRules.ResetDefaults();
                return;
            }

            var saved = new Dictionary<string, Key>();

            foreach (KeyBindingDef def in KeyBindingRules.Definitions)
            {
                if (!cfg.HasSectionKey(UiAccessibilityRules.KeyBindSectionName, def.Action))
                    continue;

                Variant value = cfg.GetValue(UiAccessibilityRules.KeyBindSectionName, def.Action);
                saved[def.Action] = KeyBindingRules.Parse(value.AsString());
            }

            KeyBindingRules.Load(saved);
        }

        /// <summary>CTL-04：只写改键段，保留同一 cfg 内的其它设置。</summary>
        public static void SaveKeyBindings(string path = UiAccessibilityRules.SettingsPath)
        {
            var cfg = new ConfigFile();
            cfg.Load(path);

            foreach (KeyValuePair<string, Key> pair in KeyBindingRules.Snapshot())
            {
                cfg.SetValue(UiAccessibilityRules.KeyBindSectionName, pair.Key,
                    KeyBindingRules.Serialize(pair.Value));
            }

            Error err = cfg.Save(path);
            if (err != Error.Ok)
                GD.PushWarning($"[CTL-04] key bindings save failed: {err}");
        }

        /// <summary>AUD-02：读主/音乐/音效三档音量；缺键回 1，损坏值走 AudioMix.Sanitize。</summary>
        public static void LoadAudio(string path = UiAccessibilityRules.SettingsPath)
        {
            var cfg = new ConfigFile();
            if (cfg.Load(path) != Error.Ok)
                return;

            Variant master = cfg.GetValue(UiAccessibilityRules.SectionName,
                UiAccessibilityRules.MasterVolumeKey, 1.0);
            Variant music = cfg.GetValue(UiAccessibilityRules.SectionName,
                UiAccessibilityRules.MusicVolumeKey, 1.0);
            Variant sfx = cfg.GetValue(UiAccessibilityRules.SectionName,
                UiAccessibilityRules.SfxVolumeKey, 1.0);

            World.AudioSettings.Set(
                Core.AudioMix.Sanitize(master.AsDouble()),
                Core.AudioMix.Sanitize(music.AsDouble()),
                Core.AudioMix.Sanitize(sfx.AsDouble()));
        }

        /// <summary>AUD-02：只写三档音量，保留同一 cfg 内的其他设置。</summary>
        public static void SaveAudio(string path = UiAccessibilityRules.SettingsPath)
        {
            var cfg = new ConfigFile();
            cfg.Load(path);
            cfg.SetValue(UiAccessibilityRules.SectionName, UiAccessibilityRules.MasterVolumeKey,
                World.AudioSettings.Master);
            cfg.SetValue(UiAccessibilityRules.SectionName, UiAccessibilityRules.MusicVolumeKey,
                World.AudioSettings.Music);
            cfg.SetValue(UiAccessibilityRules.SectionName, UiAccessibilityRules.SfxVolumeKey,
                World.AudioSettings.Sfx);
            Error err = cfg.Save(path);
            if (err != Error.Ok)
                GD.PushWarning($"[AUD-02] audio settings save failed: {err}");
        }
    }
}
