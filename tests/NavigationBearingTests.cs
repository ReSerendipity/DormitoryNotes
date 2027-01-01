using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.UI;
using DormitoryNotes.World;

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
        public void Bearing_FromSpawnToDormDoor_IsNorthNorthwest()
        {
            // P1-4 重钉（冻结表 §3.4/§3.1）：出生点 (46.98,31) 东门内龙门路 →
            // 光明院南缘门口 (39.11,-32.69)：dx=-7.87、dz=-63.69 → 北偏西约 7.0°（≈352.96°）。
            // 旧布局 (0,4)→(16,-78.5) 为北偏东约 11° 的断言作废。
            float doorX = CampusLayout.GuangMing.CenterX;
            float doorZ = CampusLayout.GuangMing.MaxZ + 0.5f;
            Assert.Equal(39.11f, doorX, 3);
            Assert.Equal(-32.69f, doorZ, 3);
            float bearing = NavigationRules.BearingDegrees(CampusLayout.SpawnX, CampusLayout.SpawnZ, doorX, doorZ);
            Assert.InRange(bearing, 350f, 356f);
        }

        [Fact]
        public void Bearing_FromDormDoorToTrack_IsSouthwest()
        {
            // P1-4 重钉：光明院门口 (39.11,-32.69) → 田径场中心 (0,20)：dx=-39.11、dz=+52.69
            // → 西南约 216.6°（旧 (16,-78.5)→(-36,-28) 约 225.8° 作废）。
            float doorX = CampusLayout.GuangMing.CenterX;
            float doorZ = CampusLayout.GuangMing.MaxZ + 0.5f;
            float bearing = NavigationRules.BearingDegrees(doorX, doorZ,
                CampusLayout.Track.CenterX, CampusLayout.Track.CenterZ);
            Assert.InRange(bearing, 212f, 222f);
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
