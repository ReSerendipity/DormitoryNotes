namespace DormitoryNotes.Core
{
    /// <summary>设置项标识。最小集只放已实证可用的项，其余显式灰置（SYS-02b）。</summary>
    public enum SettingsItem
    {
        Mute,
        Fullscreen,
        Volume,
        Quality
    }

    /// <summary>
    /// 存读档与设置面板的纯逻辑判据（SYS-02b）。抽出来是为了让「主菜单只读 / 暂停可存 /
    /// 覆盖要二次确认 / 哪些设置项当前可用」能在 xUnit 直接断言，而不是只能靠 Play 观察。
    ///
    /// 红线：本类不新增任何系统，也不改存档结构——手动存档的「仅宿舍」语义仍由
    /// SaveSystem.CanManualSave() 裁决，这里只决定 UI 是否放行与如何显示。
    /// （P1e 第 11 批直迁；xUnit 见 tests/SaveSettingsRulesTests.cs。）
    /// </summary>
    public static class SaveSettingsRules
    {
        /// <summary>
        /// 手动槽写入口是否放行：主菜单打开时只读（panelAllowsSave=false），
        /// 暂停面板打开时还要过 SaveSystem.CanManualSave()（仅宿舍）。
        /// </summary>
        public static bool ManualSaveAllowed(bool panelAllowsSave, bool canManualSave)
        {
            return panelAllowsSave && canManualSave;
        }

        /// <summary>目标槽已有存档时必须先二次确认，禁止一键静默覆盖。</summary>
        public static bool NeedsOverwriteConfirm(bool slotHasSave)
        {
            return slotHasSave;
        }

        /// <summary>自动槽只读展示：无档显示「空」，有档显示概要（含游戏内时间戳）。</summary>
        public static string AutoSlotLabel(bool hasAutoSave, string? summary)
        {
            return hasAutoSave && !string.IsNullOrEmpty(summary) ? summary : "空";
        }

        /// <summary>手动槽展示：槽号固定可见，空槽也要让玩家知道这里能存。</summary>
        public static string ManualSlotLabel(int slotIndex, bool hasSave, string? summary)
        {
            string detail = hasSave && !string.IsNullOrEmpty(summary) ? summary : "空";
            return $"手动 {slotIndex}：{detail}";
        }

        /// <summary>
        /// 设置项是否可用。HQ-10 起画质档由 VisualQualitySettings + 设置面板落地，
        /// 与静音/全屏一并放行；音量总线仍未公开，继续灰置。
        /// </summary>
        public static bool IsSettingSupported(SettingsItem item)
        {
            return item == SettingsItem.Mute || item == SettingsItem.Fullscreen
                || item == SettingsItem.Quality;
        }

        /// <summary>未实证项的灰置文案；画质已支持，只保留音量。</summary>
        public static string UnsupportedSettingLabel(SettingsItem item)
        {
            return item == SettingsItem.Volume ? "音量调节：后续版本" : string.Empty;
        }
    }
}
