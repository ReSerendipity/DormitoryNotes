using DormitoryNotes.Core;
using Xunit;

namespace DormitoryNotes.Tests
{
    /// <summary>
    /// M7BL：亮窗错开起亮（`WindowLightRules.OnMinuteForPiece`）。
    /// 只钉三条属性：确定性、黄昏那 5 格零偏移、错开窗口不越界。
    /// </summary>
    public class WindowLightRulesTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(6)]
        [InlineData(9)]
        [InlineData(12)]
        public void TeachingDuskCellsLightAtOnMinute(int index)
        {
            Assert.Equal(
                GameConstants.WindowGlowOnMinute,
                WindowLightRules.OnMinuteForPiece(WindowLightGroup.Teaching, index, 18));
        }

        [Fact]
        public void TeachingStaggerStaysInsideWindowAndAfterOnMinute()
        {
            for (int i = 1; i < 23; i++)
            {
                if (i < 14 && i % 3 == 0)
                    continue;

                int on = WindowLightRules.OnMinuteForPiece(WindowLightGroup.Teaching, i, 18);
                Assert.True(on > GameConstants.WindowGlowOnMinute, $"index {i} 应与 On 点错开");
                Assert.True(on <= GameConstants.WindowGlowOnMinute + 18, $"index {i} 超出错开窗口");
            }
        }

        [Fact]
        public void StaggerIsDeterministic()
        {
            for (int i = 0; i < 23; i++)
            {
                Assert.Equal(
                    WindowLightRules.OnMinuteForPiece(WindowLightGroup.Teaching, i, 18),
                    WindowLightRules.OnMinuteForPiece(WindowLightGroup.Teaching, i, 18));
            }
        }

        [Fact]
        public void ZeroStaggerFallsBackToSingleBeat()
        {
            for (int i = 0; i < 23; i++)
            {
                Assert.Equal(
                    GameConstants.WindowGlowOnMinute,
                    WindowLightRules.OnMinuteForPiece(WindowLightGroup.Teaching, i, 0));
            }
        }

        [Fact]
        public void DormitorySecondPaneLightsTwoMinutesLater()
        {
            Assert.Equal(
                GameConstants.WindowGlowOnMinute,
                WindowLightRules.OnMinuteForPiece(WindowLightGroup.Dormitory, 0, 18));
            Assert.Equal(
                GameConstants.WindowGlowOnMinute + 2,
                WindowLightRules.OnMinuteForPiece(WindowLightGroup.Dormitory, 1, 18));
        }

        [Fact]
        public void GatehouseNeverStaggers()
        {
            Assert.Equal(
                GameConstants.WindowGlowOnMinute,
                WindowLightRules.OnMinuteForPiece(WindowLightGroup.Gatehouse, 0, 18));
        }
    }
}
