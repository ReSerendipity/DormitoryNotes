using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// P9-D3 可访问性纯逻辑回归（2026-11-18）：字号档 100/125/150% 的归一、循环、
    /// 文案，以及高对比文案与持久化键名。只测规则，不启动引擎。
    /// </summary>
    public class UiAccessibilityRulesTests
    {
        [Fact]
        public void FontScales_AreThreeAuthorizedSteps()
        {
            Assert.Equal(new[] { 1f, 1.25f, 1.5f }, UiAccessibilityRules.FontScales);
        }

        [Theory]
        [InlineData(1.0, 1.0)]
        [InlineData(1.24, 1.25)]
        [InlineData(1.26, 1.25)]
        [InlineData(1.4, 1.5)]
        [InlineData(0.5, 1.0)]
        [InlineData(2.0, 1.5)]
        [InlineData(double.NaN, 1.0)]
        [InlineData(double.PositiveInfinity, 1.0)]
        public void SanitizeScale_ClampsToNearestStep(double input, double expected)
        {
            Assert.Equal((float)expected, UiAccessibilityRules.SanitizeScale(input));
        }

        [Theory]
        [InlineData(1.0f, 0)]
        [InlineData(1.25f, 1)]
        [InlineData(1.5f, 2)]
        [InlineData(1.26f, 1)] // 先归一到 1.25 再查索引
        public void IndexOfScale_MapsSanitizedScale(float scale, int expected)
        {
            Assert.Equal(expected, UiAccessibilityRules.IndexOfScale(scale));
        }

        [Theory]
        [InlineData(0, 1)]  // 100% → 125%
        [InlineData(1, 2)]  // 125% → 150%
        [InlineData(2, 0)]  // 150% → 100%
        [InlineData(-1, 1)] // 负索引按 0 处理
        [InlineData(4, 2)]  // 4%3=1 → 下一档 2
        public void NextIndex_CyclesThroughThreeSteps(int index, int expected)
        {
            Assert.Equal(expected, UiAccessibilityRules.NextIndex(index));
        }

        [Theory]
        [InlineData(-1, 1.0f)]
        [InlineData(0, 1.0f)]
        [InlineData(1, 1.25f)]
        [InlineData(2, 1.5f)]
        [InlineData(9, 1.5f)]
        public void ScaleAt_ClampsIndex(int index, float expected)
        {
            Assert.Equal(expected, UiAccessibilityRules.ScaleAt(index));
        }

        [Theory]
        [InlineData(1.0f, "字号：100%")]
        [InlineData(1.25f, "字号：125%")]
        [InlineData(1.5f, "字号：150%")]
        [InlineData(1.49f, "字号：150%")] // 归一后取最近档
        public void FontScaleLabel_UsesNearestStep(float scale, string expected)
        {
            Assert.Equal(expected, UiAccessibilityRules.FontScaleLabel(scale));
        }

        [Theory]
        [InlineData(false, "对比：标准")]
        [InlineData(true, "对比：高")]
        public void ContrastLabel_TwoStates(bool highContrast, string expected)
        {
            Assert.Equal(expected, UiAccessibilityRules.ContrastLabel(highContrast));
        }

        [Theory]
        [InlineData(true, "动效：开")]
        [InlineData(false, "动效：关")]
        public void MotionLabel_TwoStates(bool motionEnabled, string expected)
        {
            Assert.Equal(expected, UiAccessibilityRules.MotionLabel(motionEnabled));
        }

        [Fact]
        public void SettingsKeys_AreStable()
        {
            Assert.Equal("user://ui_settings.cfg", UiAccessibilityRules.SettingsPath);
            Assert.Equal("accessibility", UiAccessibilityRules.SectionName);
            Assert.Equal("font_scale", UiAccessibilityRules.FontScaleKey);
            Assert.Equal("high_contrast", UiAccessibilityRules.HighContrastKey);
            Assert.Equal("motion", UiAccessibilityRules.MotionKey);
        }
    }
}
