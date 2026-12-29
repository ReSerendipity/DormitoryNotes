using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.UI;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 导航审查 2026-12-29（P1 阶段 3）：目标方位角纯逻辑（罗盘目标刻度用）。
    /// 约定：世界 +X=东、-Z=北；方位角北=0°、顺时针为正（东 90°/南 180°/西 270°）。
    /// </summary>
    public class NavigationBearingTests
    {
        [Theory]
        [InlineData(0f, 0f, 0f, -10f, 0f)]      // 北
        [InlineData(0f, 0f, 10f, 0f, 90f)]      // 东
        [InlineData(0f, 0f, 0f, 10f, 180f)]     // 南
        [InlineData(0f, 0f, -10f, 0f, 270f)]    // 西
        [InlineData(0f, 0f, 10f, -10f, 45f)]    // 东北
        [InlineData(0f, 0f, 10f, 10f, 135f)]    // 东南
        [InlineData(0f, 0f, -10f, 10f, 225f)]   // 西南
        [InlineData(0f, 0f, -10f, -10f, 315f)]  // 西北
        public void Bearing_CardinalAndDiagonalDirections(
            float fromX, float fromZ, float toX, float toZ, float expected)
        {
            float bearing = NavigationRules.BearingDegrees(fromX, fromZ, toX, toZ);
            Assert.InRange(bearing, 0f, 360f - 1e-3f);
            Assert.Equal(expected, bearing, 3);
        }

        [Fact]
        public void Bearing_FromSpawnToDormDoor_IsNorthNortheast()
        {
            // 出生点 (0,4) → 宿舍门口 (16,-78.5)：北偏东约 11°
            float bearing = NavigationRules.BearingDegrees(0f, 4f, 16f, -78.5f);
            Assert.InRange(bearing, 9f, 13f);
        }

        [Fact]
        public void Bearing_FromDormDoorToTrack_IsSouthwest()
        {
            // 宿舍门口 (16,-78.5) → 操场跑道 (-36,-28)：西南约 225.8°
            float bearing = NavigationRules.BearingDegrees(16f, -78.5f, -36f, -28f);
            Assert.InRange(bearing, 220f, 232f);
        }

        [Fact]
        public void Bearing_SamePoint_IsFiniteZero()
        {
            float bearing = NavigationRules.BearingDegrees(5f, 5f, 5f, 5f);
            Assert.False(float.IsNaN(bearing));
            Assert.InRange(bearing, 0f, 360f);
        }

        [Theory]
        [InlineData(0f, 0f, -1f)]
        [InlineData(90f, 1f, 0f)]
        [InlineData(180f, 0f, 1f)]
        [InlineData(270f, -1f, 0f)]
        public void BearingPointer_MatchesNorthUpDial(float bearing, float expectedX, float expectedY)
        {
            (float x, float y) = NavigationRules.BearingPointer(bearing);
            Assert.Equal(expectedX, x, 3);
            Assert.Equal(expectedY, y, 3);
        }

        [Fact]
        public void BearingPointer_IsUnitLength()
        {
            foreach (float bearing in new[] { 0f, 45f, 90f, 123f, 180f, 270f, 359f })
            {
                (float x, float y) = NavigationRules.BearingPointer(bearing);
                Assert.InRange(x * x + y * y, 0.9999f, 1.0001f);
            }
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(30f)]
        [InlineData(90f)]
        [InlineData(180f)]
        [InlineData(270f)]
        [InlineData(333f)]
        public void BearingPointer_MatchesPlayerCompassPointer_ForOppositeHeading(float bearing)
        {
            // 面向 bearing 的 yaw = -bearing（Godot 右手系）；目标方位表盘与玩家指针同一坐标系
            (float bx, float by) = NavigationRules.BearingPointer(bearing);
            (float cx, float cy) = NavigationRules.CompassPointer(-bearing);
            Assert.Equal(bx, cx, 3);
            Assert.Equal(by, cy, 3);
        }

        [Fact]
        public void MapRulesCompassPointer_DelegatesToNavigationRules()
        {
            foreach (float heading in new[] { 0f, -90f, 90f, 137f })
            {
                Assert.Equal(NavigationRules.CompassPointer(heading), MapRules.CompassPointer(heading));
            }
        }
    }
}
