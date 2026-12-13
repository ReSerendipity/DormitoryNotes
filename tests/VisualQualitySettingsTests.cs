using Xunit;
using DormitoryNotes.World;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>HQ-10 画质档纯逻辑：循环顺序、配置解析与按钮文案。</summary>
    public class VisualQualitySettingsTests
    {
        [Fact]
        public void Next_CyclesLowMediumHigh()
        {
            Assert.Equal(VisualQuality.Medium, VisualQualitySettings.Next(VisualQuality.Low));
            Assert.Equal(VisualQuality.High, VisualQualitySettings.Next(VisualQuality.Medium));
            Assert.Equal(VisualQuality.Low, VisualQualitySettings.Next(VisualQuality.High));
        }

        [Theory]
        [InlineData("Low", VisualQuality.Low)]
        [InlineData("medium", VisualQuality.Medium)]
        [InlineData("HIGH", VisualQuality.High)]
        [InlineData("", VisualQuality.Medium)]
        [InlineData("broken", VisualQuality.Medium)]
        [InlineData(null, VisualQuality.Medium)]
        public void Parse_KnownNamesOrFallbackMedium(string? value, VisualQuality expected)
        {
            Assert.Equal(expected, VisualQualitySettings.Parse(value));
        }

        [Fact]
        public void ButtonLabel_UsesChineseTier()
        {
            Assert.Equal("画质：低", VisualQualitySettings.ButtonLabel(VisualQuality.Low));
            Assert.Equal("画质：中", VisualQualitySettings.ButtonLabel(VisualQuality.Medium));
            Assert.Equal("画质：高", VisualQualitySettings.ButtonLabel(VisualQuality.High));
        }

        [Theory]
        [InlineData(VisualQuality.High, true)]
        [InlineData(VisualQuality.Medium, true)]
        [InlineData(VisualQuality.Low, false)]
        public void PostGradeEnabled_MediumAndHighOnly(VisualQuality quality, bool expected)
        {
            VisualQuality before = VisualQualitySettings.Current;
            try
            {
                VisualQualitySettings.Current = quality;
                Assert.Equal(expected, VisualQualitySettings.PostGradeEnabled);
            }
            finally
            {
                VisualQualitySettings.Current = before;
            }
        }

        [Theory]
        [InlineData(VisualQuality.High, false, 4)]
        [InlineData(VisualQuality.Medium, false, 2)]
        [InlineData(VisualQuality.Low, false, 2)]
        [InlineData(VisualQuality.High, true, 2)]
        public void ShadowSplitCount_HighKeepsFourOthersTwo(
            VisualQuality quality, bool mobile, int expected)
        {
            Assert.Equal(expected, VisualQualitySettings.ShadowSplitCountFor(quality, mobile));
        }

        [Theory]
        [InlineData(VisualQuality.High, false, true)]
        [InlineData(VisualQuality.Medium, false, true)]
        [InlineData(VisualQuality.Low, false, false)]
        [InlineData(VisualQuality.High, true, false)]
        [InlineData(VisualQuality.Medium, true, false)]
        public void SsaoEnabledFor_MobileAlwaysOff(VisualQuality quality, bool mobile, bool expected)
        {
            Assert.Equal(expected, VisualQualitySettings.SsaoEnabledFor(quality, mobile));
        }
    }
}
