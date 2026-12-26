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

        // ── V4b B3b：分波次熄灯（纯逻辑新增用例）──────────────────────────────

        [Theory]
        [InlineData(0, 1320)]
        [InlineData(1, 1335)]
        [InlineData(2, 1350)]
        [InlineData(3, 1320)]
        [InlineData(4, 1335)]
        [InlineData(5, 1350)]
        public void TeachingGoesDarkInThreeWaves(int pieceIndex, int expectedOff)
        {
            Assert.Equal(expectedOff,
                WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, pieceIndex));
        }

        [Fact]
        public void TeachingLastWaveEndsAtGroupOffMinute()
        {
            // 22:30 教学楼整组灭的既定信号保留，只是提前两波先黑。
            for (int i = 0; i < 23; i++)
            {
                int off = WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, i);
                Assert.True(off <= GameConstants.WindowGlowTeachingOffMinute, $"index {i} 晚于组灭点");
                Assert.True(off >= GameConstants.WindowGlowTeachingOffMinute - 30, $"index {i} 早于三波窗口");
            }
        }

        [Fact]
        public void DormitoryWholeBuildingDarkAtLightsOut()
        {
            // 第一片 23:25 先灭，第二片跟整栋 23:30 同刻黑。
            Assert.Equal(1405, WindowLightRules.OffMinuteForPiece(WindowLightGroup.Dormitory, 0));
            Assert.Equal(GameConstants.WindowGlowDormitoryOffMinute,
                WindowLightRules.OffMinuteForPiece(WindowLightGroup.Dormitory, 1));
            Assert.False(WindowLightRules.IsPieceLit(WindowLightGroup.Dormitory, 0, 1409, 18));
            Assert.True(WindowLightRules.IsPieceLit(WindowLightGroup.Dormitory, 1, 1409, 18));
            Assert.False(WindowLightRules.IsPieceLit(WindowLightGroup.Dormitory, 0, 1410, 18));
            Assert.False(WindowLightRules.IsPieceLit(WindowLightGroup.Dormitory, 1, 1410, 18));
        }

        [Fact]
        public void PieceLitFollowsStaggeredOnAndWaveOff()
        {
            // 教学楼第 1 格：起亮 18:06（错峰），熄灭 22:15（第一波后的第二波）。
            int on = WindowLightRules.OnMinuteForPiece(WindowLightGroup.Teaching, 1, 18);
            int off = WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, 1);
            Assert.True(on > GameConstants.WindowGlowOnMinute);
            Assert.False(WindowLightRules.IsPieceLit(WindowLightGroup.Teaching, 1, on - 1, 18));
            Assert.True(WindowLightRules.IsPieceLit(WindowLightGroup.Teaching, 1, on, 18));
            Assert.True(WindowLightRules.IsPieceLit(WindowLightGroup.Teaching, 1, off - 1, 18));
            Assert.False(WindowLightRules.IsPieceLit(WindowLightGroup.Teaching, 1, off, 18));
        }

        [Fact]
        public void EveryPieceDarkByGroupOffMinute()
        {
            foreach (WindowLightGroup group in new[]
                     { WindowLightGroup.Teaching, WindowLightGroup.Dormitory, WindowLightGroup.Gatehouse })
            {
                for (int i = 0; i < 23; i++)
                    Assert.False(WindowLightRules.IsPieceLit(group, i,
                        WindowLightRules.OffMinuteFor(group), 18));
            }
        }

        [Fact]
        public void NoneGroupPieceNeverLit()
        {
            Assert.Equal(-1, WindowLightRules.OffMinuteForPiece(WindowLightGroup.None, 0));
            for (int minute = 0; minute < GameConstants.MinutesPerDay; minute += 37)
                Assert.False(WindowLightRules.IsPieceLit(WindowLightGroup.None, 0, minute, 18));
        }

        [Fact]
        public void OffWavesAreDeterministic()
        {
            for (int i = 0; i < 23; i++)
            {
                Assert.Equal(
                    WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, i),
                    WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, i));
                Assert.Equal(
                    WindowLightRules.IsPieceLit(WindowLightGroup.Teaching, i, 1300, 18),
                    WindowLightRules.IsPieceLit(WindowLightGroup.Teaching, i, 1300, 18));
            }
        }
    }
}
