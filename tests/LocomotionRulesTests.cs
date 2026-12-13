using Xunit;
using DormitoryNotes.Player;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 移动纯逻辑回归测试（P1b 第 8 批）。语义逐字对齐 Unity 仓 PlayerController：
    /// 跳跃初速度 v=sqrt(2*|g|*h) 与 GetCurrentSpeed 三档选择（蹲优先于跑）。
    /// 源仓默认值作入参：重力 -9.81 / 跳高 1.1 / 走 3 / 跑 6 / 蹲 1.5。
    /// </summary>
    public class LocomotionRulesTests
    {
        // 源仓默认参数
        private const float Gravity = -9.81f;
        private const float JumpHeight = 1.1f;
        private const float Walk = 3f;
        private const float Run = 6f;
        private const float Crouch = 1.5f;

        [Fact]
        public void JumpVelocityFor_SourceDefaults_MatchesSqrt2GH()
        {
            // sqrt(2*9.81*1.1) = sqrt(21.582) ≈ 4.64564
            Assert.Equal(4.6456f, LocomotionRules.JumpVelocityFor(Gravity, JumpHeight), 4);
        }

        [Theory]
        [InlineData(-9.81f)]
        [InlineData(9.81f)] // 取绝对值，正负重力等价（源仓 Mathf.Abs 语义）
        public void JumpVelocityFor_SignOfGravity_Irrelevant(float gravity)
        {
            Assert.Equal(
                LocomotionRules.JumpVelocityFor(-9.81f, JumpHeight),
                LocomotionRules.JumpVelocityFor(gravity, JumpHeight), 6);
        }

        [Theory]
        [InlineData(false, false, Walk)]   // 站立行走
        [InlineData(false, true, Run)]    // 奔跑
        [InlineData(true, false, Crouch)] // 蹲行
        [InlineData(true, true, Crouch)]  // 蹲优先于跑（源仓 IsRunning 属性本就含 !IsCrouching）
        public void SelectSpeed_ThreeTiers_CrouchTakesPrecedence(
            bool crouching, bool running, float expected)
        {
            Assert.Equal(expected,
                LocomotionRules.SelectSpeed(crouching, running, Walk, Run, Crouch), 4);
        }

        [Fact]
        public void MoveTowards_AcceleratesAndClampsToTarget()
        {
            // CTL-03：12 m/s²、0.1s → +1.2 m/s；1s 后不超过目标。
            Assert.Equal(1.2f, LocomotionRules.MoveTowards(0f, 3.2f, 12f, 0.1f), 4);
            Assert.Equal(3.2f, LocomotionRules.MoveTowards(0f, 3.2f, 12f, 1f), 4);
        }

        [Fact]
        public void MoveTowards_DeceleratesToZero()
        {
            Assert.Equal(1.4f, LocomotionRules.MoveTowards(3.2f, 0f, 18f, 0.1f), 4);
            Assert.Equal(0f, LocomotionRules.MoveTowards(3.2f, 0f, 18f, 1f), 4);
        }

        [Fact]
        public void MoveTowards_NegativeDelta_DoesNotMove()
        {
            Assert.Equal(3.2f, LocomotionRules.MoveTowards(3.2f, 0f, 18f, -0.1f), 4);
        }
    }
}
