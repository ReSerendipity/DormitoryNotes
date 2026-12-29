using Xunit;
using DormitoryNotes.UI;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 导航审查 2026-12-29（P0）：左上罗盘指针左右镜像的回归钉子。
    ///
    /// 约定：世界 +X=东（地图右）、-Z=北（地图上）；屏幕坐标 x 向右、y 向下。
    /// 玩家节点 yaw 走 Godot 右手系：FirstPersonController 鼠标右移时 yaw 变负
    /// （`AddLookRadians(-mm.Relative.X * sens, ...)`），前向 = (-sin yaw, 0, -cos yaw)；
    /// 朝向 +X（东）的 yaw 是 -90°（FaceDirection 的 atan2(-dir.X, -dir.Z)）。
    /// 旧实现 `(sin, -cos)` 把面东画成指西——本组用例钉住负号，防止再次镜像。
    /// </summary>
    public class CompassDirectionTests
    {
        private const float Tolerance = 1e-4f;

        [Fact]
        public void ZeroHeading_PointsUp_North()
        {
            (float x, float y) = MapRules.CompassPointer(0f);
            Assert.Equal(0f, x, 4);
            Assert.Equal(-1f, y, 4);
        }

        [Fact]
        public void TurnedRight_FacingEast_PointerPointsRight()
        {
            // 鼠标右转 = yaw -90° = 面向 +X（东）→ 指针必须指屏幕右侧
            (float x, float y) = MapRules.CompassPointer(-90f);
            Assert.Equal(1f, x, 4);
            Assert.Equal(0f, y, 4);
        }

        [Fact]
        public void TurnedLeft_FacingWest_PointerPointsLeft()
        {
            // 左转 = yaw +90° = 面向 -X（西）→ 指针必须指屏幕左侧
            (float x, float y) = MapRules.CompassPointer(90f);
            Assert.Equal(-1f, x, 4);
            Assert.Equal(0f, y, 4);
        }

        [Fact]
        public void HalfTurn_PointsDown_South()
        {
            (float x, float y) = MapRules.CompassPointer(180f);
            Assert.Equal(0f, x, 4);
            Assert.Equal(1f, y, 4);
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(-45f)]
        [InlineData(-90f)]
        [InlineData(-135f)]
        [InlineData(180f)]
        [InlineData(90f)]
        [InlineData(37f)]
        public void PointerMatchesPlayerForwardConvention_NotMirrored(float yawDegrees)
        {
            // FirstPersonController 前向：(-sin yaw, 0, -cos yaw)；俯视屏幕 x=世界X，y=世界Z
            double rad = yawDegrees * System.Math.PI / 180.0;
            float forwardX = -(float)System.Math.Sin(rad);
            float forwardZ = -(float)System.Math.Cos(rad);

            (float x, float y) = MapRules.CompassPointer(yawDegrees);

            Assert.Equal(forwardX, x, 3);
            Assert.Equal(forwardZ, y, 3);
            Assert.True(float.IsFinite(x) && float.IsFinite(y));
            // 单位向量
            Assert.InRange(x * x + y * y, 1f - Tolerance, 1f + Tolerance);
        }

        [Fact]
        public void PointerIsUnitLength_AtAllCardinals()
        {
            foreach (float heading in new[] { 0f, 90f, 180f, 270f, -90f, 45f })
            {
                (float x, float y) = MapRules.CompassPointer(heading);
                Assert.InRange(x * x + y * y, 1f - Tolerance, 1f + Tolerance);
            }
        }
    }
}
