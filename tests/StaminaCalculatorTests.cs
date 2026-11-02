using System.Collections.Generic;
using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Player;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 体力结算纯逻辑回归测试（P1b 第 8 批）。语义逐字对齐 Unity 仓
    /// PlayerStats.UpdateStamina/TryConsumeStamina/RestoreStamina/ApplySave/OnInfiniteToggled；
    /// 数值口径 GameConstants（MaxStamina=100 / 跑耗 5、低体力 8 / 闲复 10、走复 3 / 跳耗 8）。
    /// 源仓 Player 无 EditMode 测试，本套为 P1b 按双轨定式自拟用例；
    /// headless 自检（P1aSelfTest.TestP1bPlayerStats）保留同语义断言兜底。
    /// EventBus 为进程级静态单例，凡订阅总线的测试类统一挂 "EventBus" Collection
    /// 强制串行，避免 xUnit 默认类级并行互踩事件流。
    /// </summary>
    [Collection("EventBus")]
    public class StaminaCalculatorTests
    {
        private sealed class StaminaRecorder
        {
            public readonly List<StaminaChangedEvent> Events = new();
            public StaminaRecorder()
            {
                EventBus.ClearAll(); // 清掉上个用例的订阅，避免跨用例事件残留
                EventBus.Subscribe<StaminaChangedEvent>(e => Events.Add(e));
            }
        }

        private static StaminaCalculator New(float stamina = 100f) => new(stamina);

        [Fact]
        public void Tick_RunAbove60_UsesNormalDrainRate()
        {
            var c = New(100f);
            c.Tick(1f, isRunning: true, isMoving: true);
            Assert.Equal(95f, c.Stamina, 4);
        }

        [Fact]
        public void Tick_RunAt60Boundary_UsesNormalDrainRate()
        {
            // 源仓判定 `_stamina < 60f ? Low : Normal`：60 本身走 Normal（5/s）
            var c = New(60f);
            c.Tick(1f, isRunning: true, isMoving: true);
            Assert.Equal(55f, c.Stamina, 4);
        }

        [Fact]
        public void Tick_RunBelow60_UsesLowDrainRate()
        {
            var c = New(59f);
            c.Tick(1f, isRunning: true, isMoving: true);
            Assert.Equal(51f, c.Stamina, 4);
        }

        [Fact]
        public void Tick_RunIntoZero_ClampsAndSetsExhausted()
        {
            var c = New(5f);
            c.Tick(1f, isRunning: true, isMoving: true);
            Assert.Equal(0f, c.Stamina, 4);
            Assert.True(c.IsExhausted);
        }

        [Fact]
        public void Tick_RunButNotMoving_RecoversInstead()
        {
            // 源仓恢复条件是 IsRunning && IsMoving 双与，只按住 Shift 站着不动不耗体力
            var c = New(50f);
            c.Tick(1f, isRunning: true, isMoving: false);
            Assert.Equal(60f, c.Stamina, 4); // 闲复 10/s
        }

        [Fact]
        public void Tick_RecoverIdle_UsesIdleRate()
        {
            var c = New(10f);
            c.Tick(1f, isRunning: false, isMoving: false);
            Assert.Equal(20f, c.Stamina, 4);
        }

        [Fact]
        public void Tick_RecoverWalk_UsesWalkRate()
        {
            var c = New(10f);
            c.Tick(1f, isRunning: false, isMoving: true);
            Assert.Equal(13f, c.Stamina, 4);
        }

        [Fact]
        public void Tick_RecoverWhileExhausted_HalvesRate()
        {
            var c = New(7f);
            c.Tick(1f, true, true); // 7-8 → 0 + 力竭
            Assert.Equal(0f, c.Stamina, 4);
            Assert.True(c.IsExhausted);
            c.Tick(1f, isRunning: false, isMoving: false);
            Assert.Equal(5f, c.Stamina, 4); // 0 + 10*0.5
        }

        [Fact]
        public void Tick_RecoverAcross15_ClearsExhausted()
        {
            var c = New(5f);
            c.Tick(1f, true, true); // 0 + 力竭
            c.Tick(1.2f, false, false); // 0 + 5*1.2 = 6 → 仍力竭
            Assert.True(c.IsExhausted);
            c.Tick(1f, false, false); // 6 + 5 = 11 → 仍力竭
            Assert.True(c.IsExhausted);
            c.Tick(1f, false, false); // 11 + 5 = 16 ≥ 15 → 解除
            Assert.False(c.IsExhausted);
        }

        [Fact]
        public void Tick_Recover_CapsAtMaxStamina()
        {
            var c = New(99f);
            c.Tick(1f, false, false);
            Assert.Equal(100f, c.Stamina, 4);
        }

        [Fact]
        public void Tick_RecoverAtMax_PublishesNoEvent()
        {
            var rec = new StaminaRecorder();
            var c = New(100f);
            c.Tick(1f, false, false);
            Assert.Empty(rec.Events);
        }

        [Fact]
        public void Tick_ExternalDrain_SettlesBeforeRecoveryAndSkipsIt()
        {
            var c = New(100f);
            c.QueueExternalDrain(30f);
            c.Tick(1f, false, false); // 闲复本应 +10，外部扣减优先且跳过恢复 → 70
            Assert.Equal(70f, c.Stamina, 4);
        }

        [Fact]
        public void Tick_ExternalDrain_ClampsAtZeroAndExhausts()
        {
            var c = New(3f);
            c.QueueExternalDrain(50f);
            c.Tick(0.1f, false, false);
            Assert.Equal(0f, c.Stamina, 4);
            Assert.True(c.IsExhausted);
        }

        [Fact]
        public void SetInfinite_RefillsClearsExhaustedAndPublishesFromZero()
        {
            var c = New(10f);
            c.Tick(1f, true, true); // 跑到 2，未力竭
            var rec = new StaminaRecorder();
            c.SetInfinite(true);
            Assert.Equal(100f, c.Stamina, 4);
            Assert.False(c.IsExhausted);
            Assert.Single(rec.Events);
            Assert.Equal(0f, rec.Events[0].OldValue, 4); // 源仓硬编码 old=0 的补满广播
            Assert.Equal(100f, rec.Events[0].NewValue, 4);
        }

        [Fact]
        public void Tick_WhileInfinite_PinsAtMaxWithoutEvents()
        {
            var c = New(40f);
            c.SetInfinite(true);
            Assert.Equal(100f, c.Stamina, 4); // 开启即补满（源仓 OnInfiniteToggled 硬语义）
            var rec = new StaminaRecorder();
            c.Tick(1f, true, true); // 无限：不耗不复，钉 100
            Assert.Equal(100f, c.Stamina, 4);
            Assert.Empty(rec.Events);
            c.QueueExternalDrain(20f);
            c.Tick(1f, false, false); // pending 被清，不动
            Assert.Equal(100f, c.Stamina, 4);
        }

        [Fact]
        public void SetInfinite_ThenDisable_ResumesNormalSettlement()
        {
            var c = New(40f);
            c.SetInfinite(true); // 补满到 100
            c.SetInfinite(false); // 关闭不回退数值
            c.Tick(1f, true, true); // 100 ≥ 60 → Normal 5/s
            Assert.Equal(95f, c.Stamina, 4);
        }

        [Fact]
        public void TryConsume_Insufficient_ReturnsFalseWithoutDeductionOrEvent()
        {
            var rec = new StaminaRecorder();
            var c = New(5f);
            Assert.False(c.TryConsume(GameConstants.StaminaJumpCost));
            Assert.Equal(5f, c.Stamina, 4);
            Assert.Empty(rec.Events);
        }

        [Fact]
        public void TryConsume_Sufficient_DeductsAndPublishes()
        {
            var rec = new StaminaRecorder();
            var c = New(100f);
            Assert.True(c.TryConsume(GameConstants.StaminaJumpCost));
            Assert.Equal(92f, c.Stamina, 4);
            Assert.Single(rec.Events);
            Assert.Equal(100f, rec.Events[0].OldValue, 4);
            Assert.Equal(92f, rec.Events[0].NewValue, 4);
        }

        [Fact]
        public void TryConsume_WhileInfinite_StillDeductsUntilNextTick()
        {
            // 源仓语义：无限体力不拦 TryConsumeStamina（跳跃照扣，下一帧 Tick 钉回上限）——逐字保真
            var c = New(100f);
            c.SetInfinite(true);
            Assert.True(c.TryConsume(GameConstants.StaminaJumpCost));
            Assert.Equal(92f, c.Stamina, 4);
            c.Tick(1f, false, false);
            Assert.Equal(100f, c.Stamina, 4);
        }

        [Fact]
        public void Restore_CapsAtMaxAndClearsExhausted()
        {
            var c = New(10f);
            c.Tick(1f, true, true); // 2
            c.Tick(1f, true, true); // 0 + 力竭
            c.Restore(95f); // 0+95=95 ≥ 15 → 解除
            Assert.Equal(95f, c.Stamina, 4);
            Assert.False(c.IsExhausted);
            c.Restore(50f); // 封顶 100
            Assert.Equal(100f, c.Stamina, 4);
        }

        [Fact]
        public void Restore_ZeroOrNegative_NoOp()
        {
            var c = New(50f);
            c.Restore(0f);
            c.Restore(-5f);
            Assert.Equal(50f, c.Stamina, 4);
        }

        [Fact]
        public void ApplySave_ClampsAndSetsExhaustionBelow15()
        {
            var c = New(100f);
            c.ApplySave(150f);
            Assert.Equal(100f, c.Stamina, 4);
            Assert.False(c.IsExhausted);
            c.ApplySave(10f);
            Assert.Equal(10f, c.Stamina, 4);
            Assert.True(c.IsExhausted);
            c.ApplySave(-5f);
            Assert.Equal(0f, c.Stamina, 4);
        }

        [Fact]
        public void ApplySave_ClearsPendingExternalDrain()
        {
            var c = New(100f);
            c.QueueExternalDrain(30f);
            c.ApplySave(80f);
            c.Tick(1f, false, false); // pending 已被 ApplySave 清零 → 正常恢复
            Assert.Equal(90f, c.Stamina, 4);
        }
    }
}
