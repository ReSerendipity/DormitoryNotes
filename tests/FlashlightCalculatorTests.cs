using System.Collections.Generic;
using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Player;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 手电筒电池/开关纯逻辑回归测试（P1b 第 8 批）。语义逐字对齐 Unity 仓
    /// Flashlight.Update/Toggle/ApplySave/AddBattery/UpdateFlicker 的 severity 段；
    /// 源仓默认值：电池 100 / 每游戏分钟耗 1.2 / 闪烁阈值 20 / 单格电池补 50。
    /// 与 StaminaCalculatorTests 同挂 "EventBus" Collection 串行防互踩。
    /// </summary>
    [Collection("EventBus")]
    public class FlashlightCalculatorTests
    {
        private const float Drain = 1.2f;
        private const float Threshold = 20f;

        private sealed class BatteryRecorder
        {
            public readonly List<BatteryChangedEvent> Events = new();
            public BatteryRecorder()
            {
                EventBus.ClearAll();
                EventBus.Subscribe<BatteryChangedEvent>(e => Events.Add(e));
            }
        }

        [Fact]
        public void Toggle_WithBattery_TurnsOnThenOff()
        {
            var rec = new BatteryRecorder();
            var c = new FlashlightCalculator(100f);
            c.Toggle();
            Assert.True(c.IsOn);
            c.Toggle();
            Assert.False(c.IsOn);
            Assert.Equal(2, rec.Events.Count);
            Assert.True(rec.Events[0].IsOn);
            Assert.False(rec.Events[1].IsOn);
        }

        [Fact]
        public void Toggle_WithEmptyBattery_RefusesToTurnOn()
        {
            var rec = new BatteryRecorder();
            var c = new FlashlightCalculator(0f);
            c.Toggle();
            Assert.False(c.IsOn);
            Assert.Empty(rec.Events); // 无电不开：连事件都不发
        }

        [Fact]
        public void Tick_WhileOn_DrainsAtConfiguredRate()
        {
            var rec = new BatteryRecorder();
            var c = new FlashlightCalculator(100f);
            c.Toggle();
            c.Tick(1f, Drain);
            Assert.Equal(98.8f, c.Battery, 4);
            Assert.True(c.IsOn);
            // rec 先于 Toggle 建立：开关 1 条 + 消耗 1 条
            Assert.Equal(2, rec.Events.Count);
        }

        [Fact]
        public void Tick_DrainsToEmpty_AutoOffWithDoubleEvents()
        {
            var c = new FlashlightCalculator(0.5f);
            c.Toggle();
            var rec = new BatteryRecorder();
            c.Tick(1f, Drain); // 0.5 - 1.2 → 0：耗尽自动关
            Assert.Equal(0f, c.Battery, 4);
            Assert.False(c.IsOn);
            // 源仓序列：耗尽先发 (old,0,true)，再经 Toggle 发 (0,0,false)
            Assert.Equal(2, rec.Events.Count);
            Assert.Equal(0.5f, rec.Events[0].OldValue, 4);
            Assert.Equal(0f, rec.Events[0].NewValue, 4);
            Assert.True(rec.Events[0].IsOn);
            Assert.Equal(0f, rec.Events[1].OldValue, 4);
            Assert.False(rec.Events[1].IsOn);
        }

        [Fact]
        public void AddBattery_CapsAt100()
        {
            var rec = new BatteryRecorder();
            var c = new FlashlightCalculator(80f);
            c.AddBattery(50f);
            Assert.Equal(100f, c.Battery, 4);
            Assert.Single(rec.Events);
        }

        [Fact]
        public void ApplySave_WantOnButEmpty_StaysOff()
        {
            var c = new FlashlightCalculator(100f);
            c.ApplySave(0f, wantOn: true);
            Assert.False(c.IsOn);
            Assert.Equal(0f, c.Battery, 4);
        }

        [Fact]
        public void ApplySave_WantOnWithBattery_TurnsOn()
        {
            var c = new FlashlightCalculator(0f);
            c.ApplySave(80f, wantOn: true);
            Assert.True(c.IsOn);
            Assert.Equal(80f, c.Battery, 4);
        }

        [Fact]
        public void ApplySave_ClampsBatteryRange()
        {
            var c = new FlashlightCalculator(50f);
            c.ApplySave(150f, wantOn: false);
            Assert.Equal(100f, c.Battery, 4);
            Assert.False(c.IsOn);
            c.ApplySave(-5f, wantOn: true);
            Assert.Equal(0f, c.Battery, 4);
            Assert.False(c.IsOn);
        }

        [Theory]
        [InlineData(21f, 0f)]   // 高于阈值：不闪
        [InlineData(20f, 0f)]  // 等于阈值：进入闪烁段但 severity=1-1=0（最轻）
        [InlineData(10f, 0.5f)]
        [InlineData(5f, 0.75f)]
        [InlineData(0f, 1f)]   // 濒临耗尽：最剧烈
        public void FlickerSeverity_LowBattery_MapsInversely(float battery, float expected)
        {
            Assert.Equal(expected, FlashlightCalculator.FlickerSeverity(battery, Threshold), 4);
        }
    }
}
