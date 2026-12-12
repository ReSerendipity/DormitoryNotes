using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 存读档与设置面板纯逻辑判据回归测试（P1e 第 11 批）。
    /// 语义逐字对齐 Unity 仓 Core/SaveSettingsRules.cs（SYS-02b：主菜单只读/
    /// 覆盖二次确认/槽位文案/设置项灰置口径）。
    /// </summary>
    public class SaveSettingsRulesTests
    {
        [Theory]
        [InlineData(false, true, false)]   // 主菜单打开：只读
        [InlineData(true, false, false)]    // 暂停面板但不可手动存（不在宿舍）
        [InlineData(true, true, true)]     // 暂停面板且在宿舍：放行
        public void ManualSaveAllowed_BothGatesRequired(
            bool panelAllowsSave, bool canManualSave, bool expected)
        {
            Assert.Equal(expected,
                SaveSettingsRules.ManualSaveAllowed(panelAllowsSave, canManualSave));
        }

        [Theory]
        [InlineData(true, true)]   // 已有存档必须二次确认
        [InlineData(false, false)] // 空槽直存
        public void NeedsOverwriteConfirm_SlotWithSaveOnly(bool slotHasSave, bool expected)
        {
            Assert.Equal(expected, SaveSettingsRules.NeedsOverwriteConfirm(slotHasSave));
        }

        [Fact]
        public void AutoSlotLabel_EmptyVsSummary()
        {
            Assert.Equal("空", SaveSettingsRules.AutoSlotLabel(false, "任意文案"));
            Assert.Equal("空", SaveSettingsRules.AutoSlotLabel(true, ""));
            Assert.Equal("空", SaveSettingsRules.AutoSlotLabel(true, null));
            Assert.Equal("第7天 06:12 · 宿舍走廊", SaveSettingsRules.AutoSlotLabel(true, "第7天 06:12 · 宿舍走廊"));
        }

        [Fact]
        public void ManualSlotLabel_IndexVisibleAndEmptyMeansEmpty()
        {
            Assert.Equal("手动 1：空", SaveSettingsRules.ManualSlotLabel(1, false, ""));
            Assert.Equal("手动 2：空", SaveSettingsRules.ManualSlotLabel(2, true, null));
            Assert.Equal("手动 3：第3天 23:30 · 宿舍", SaveSettingsRules.ManualSlotLabel(3, true, "第3天 23:30 · 宿舍"));
        }

        [Theory]
        [InlineData(SettingsItem.Mute, true)]
        [InlineData(SettingsItem.Fullscreen, true)]
        [InlineData(SettingsItem.Volume, false)]   // 未实证项灰置
        [InlineData(SettingsItem.Quality, true)]   // HQ-10 画质可选
        public void IsSettingSupported_MuteFullscreenAndQuality(SettingsItem item, bool expected)
        {
            Assert.Equal(expected, SaveSettingsRules.IsSettingSupported(item));
        }

        [Fact]
        public void UnsupportedSettingLabel_OnlyVolumeKeepsPlaceholder()
        {
            Assert.Equal("音量调节：后续版本", SaveSettingsRules.UnsupportedSettingLabel(SettingsItem.Volume));
            Assert.Equal(string.Empty, SaveSettingsRules.UnsupportedSettingLabel(SettingsItem.Quality));
        }
    }
}
