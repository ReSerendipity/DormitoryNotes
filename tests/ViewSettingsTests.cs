using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    public class ViewSettingsTests
    {
        [Fact]
        public void SanitizeSensitivity_SnapsToNearestTier()
        {
            Assert.Equal(1.25f, ViewSettings.SanitizeSensitivity(1.3f), 4);
            Assert.Equal(1f, ViewSettings.SanitizeSensitivity(double.NaN), 4);
            Assert.Equal(2f, ViewSettings.SanitizeSensitivity(9f), 4);
        }

        [Fact]
        public void SanitizeFov_SnapsToNearestTier()
        {
            Assert.Equal(72f, ViewSettings.SanitizeFov(71f), 4);
            Assert.Equal(68f, ViewSettings.SanitizeFov(double.PositiveInfinity), 4);
            Assert.Equal(60f, ViewSettings.SanitizeFov(10f), 4);
        }

        [Fact]
        public void NextIndex_WrapsForBothTiers()
        {
            Assert.Equal(1, ViewSettings.NextIndex(0, 6));
            Assert.Equal(0, ViewSettings.NextIndex(5, 6));
            Assert.Equal(0, ViewSettings.NextIndex(0, 0));
        }

        [Fact]
        public void Labels_ReflectSanitizedValues()
        {
            Assert.Equal("灵敏度：1.25x", ViewSettings.SensitivityLabel(1.3f));
            Assert.Equal("FOV：72°", ViewSettings.FovLabel(71f));
            Assert.Equal("反转：开", ViewSettings.InvertLabel(true));
        }
    }
}
