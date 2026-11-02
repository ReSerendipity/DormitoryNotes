using Xunit;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 巡查规则纯逻辑回归测试（P1d 第 10 批）。语义逐字对齐 Unity 仓 Core/PatrolRules.cs
    /// （源仓 EditMode 穷举口径：夜巡档位/周日缩放/蹲下视锥/贴身判定/禁足滞留分钟序列）。
    /// </summary>
    public class PatrolRulesTests
    {
        [Theory]
        [InlineData(TimePeriod.LightsOut, true)]    // 仅熄灯算夜巡
        [InlineData(TimePeriod.DormStudy, false)]   // 宿舍自习学生仍在楼内活动
        [InlineData(TimePeriod.Dawn, false)]
        [InlineData(TimePeriod.FreeTime, false)]
        [InlineData(TimePeriod.NoonBreak, false)]
        public void IsNightPatrol_OnlyLightsOut(TimePeriod period, bool expected)
        {
            Assert.Equal(expected, PatrolRules.IsNightPatrol(period));
        }

        [Fact]
        public void ProfileFor_DayBaseline()
        {
            PatrolProfile p = PatrolRules.ProfileFor(TimePeriod.MorningClass, Weekday.Monday);
            Assert.Equal(GameConstants.GuardActiveDay, p.ActiveGuards);       // 白天 2
            Assert.Equal(1f, p.SpeedMultiplier, 4);
            Assert.Equal(GameConstants.GuardHalfAngleDay, p.HalfAngleDegrees, 4);
            Assert.Equal(GameConstants.GuardDetectRangeDay, p.DetectRange, 4);
        }

        [Fact]
        public void ProfileFor_NightDensified()
        {
            PatrolProfile p = PatrolRules.ProfileFor(TimePeriod.LightsOut, Weekday.Tuesday);
            Assert.Equal(GameConstants.GuardActiveNight, p.ActiveGuards);     // 夜巡 4（AC1 加密）
            Assert.Equal(GameConstants.GuardNightSpeedMultiplier, p.SpeedMultiplier, 4);
            Assert.Equal(GameConstants.GuardHalfAngleNight, p.HalfAngleDegrees, 4);
            Assert.Equal(GameConstants.GuardDetectRangeNight, p.DetectRange, 4);
        }

        [Theory]
        [InlineData(Weekday.Sunday, 2)]     // 4 × 0.5 = 2（RoundToInt）
        [InlineData(Weekday.Saturday, 4)]   // 周六同工作日不缩放
        [InlineData(Weekday.Monday, 4)]
        public void SundayHalfDay_ReducesNightGuards(Weekday weekday, int expectedNightActive)
        {
            PatrolProfile p = PatrolRules.ProfileFor(TimePeriod.LightsOut, weekday);
            Assert.Equal(expectedNightActive, p.ActiveGuards);
        }

        [Fact]
        public void ProfileFor_NeverZeroGuards_FloorOne()
        {
            // 白天 2 × 周日 0.5 = 1：至少留一人，否则周日等于关掉整套校纪执行
            PatrolProfile p = PatrolRules.ProfileFor(TimePeriod.Breakfast, Weekday.Sunday);
            Assert.Equal(1, p.ActiveGuards);
        }

        [Theory]
        [InlineData(16f, false, 16f)]
        [InlineData(16f, true, 7.2f)] // 16 × 0.45：蹲下缩短被发现距离（AC4）
        [InlineData(12f, true, 5.4f)]
        public void DetectRange_CrouchingScalesDown(float baseRange, bool crouching, float expected)
        {
            Assert.Equal(expected, PatrolRules.DetectRange(baseRange, crouching), 4);
        }

        [Fact]
        public void IsInFrustum_InRangeAndAngle_True()
        {
            // 朝 +Z 看、目标在正前方 5m、半角 55°：命中
            Assert.True(PatrolRules.IsInFrustum(
                new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 0, 5),
                55f, 16f, 1.5f));
        }

        [Fact]
        public void IsInFrustum_BeyondRange_False()
        {
            Assert.False(PatrolRules.IsInFrustum(
                new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 0, 20),
                55f, 16f, 1.5f));
        }

        [Fact]
        public void IsInFrustum_OutsideHalfAngle_False()
        {
            // 侧后方 90°：超出任何档位半角
            Assert.False(PatrolRules.IsInFrustum(
                new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(5, 0, 0),
                55f, 16f, 1.5f));
        }

        [Fact]
        public void IsInFrustum_CloseRangeAlwaysDetected()
        {
            // 贴身（≤1.5m）正后方：不论朝向一律发现
            Assert.True(PatrolRules.IsInFrustum(
                new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1.2f),
                55f, 16f, 1.5f));
        }

        [Fact]
        public void IsInFrustum_HeightIgnored()
        {
            // 展平 y：高低差不影响水平视锥判定
            Assert.True(PatrolRules.IsInFrustum(
                new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 30, 5),
                55f, 16f, 1.5f));
        }

        [Fact]
        public void IsInFrustum_DegenerateForward_KeepsCloseRangeOnly()
        {
            // 朝向零长退化：只保留贴身判定
            Assert.True(PatrolRules.IsInFrustum(
                new Vector3(0, 0, 0), Vector3.Zero, new Vector3(0.5f, 0, 0.5f),
                55f, 16f, 1.5f));
            Assert.False(PatrolRules.IsInFrustum(
                new Vector3(0, 0, 0), Vector3.Zero, new Vector3(5, 0, 0),
                55f, 16f, 1.5f));
        }

        [Fact]
        public void IsInFrustum_BoundaryHalfAngle_Inclusive()
        {
            // 正好在半角边界（55°）上：≤ 判定命中
            float rad = Mathf.DegToRad(55f);
            var target = new Vector3(Mathf.Sin(rad) * 10f, 0, Mathf.Cos(rad) * 10f);
            Assert.True(PatrolRules.IsInFrustum(
                new Vector3(0, 0, 0), new Vector3(0, 0, 1), target,
                55f, 16f, 1.5f));
        }

        [Theory]
        [InlineData(TimePeriod.FreeTime, true)]   // 可能被封锁的两类自由时段
        [InlineData(TimePeriod.NoonBreak, true)]
        [InlineData(TimePeriod.LightsOut, false)] // 抓捕管熄灯后，与本判定不重叠
        [InlineData(TimePeriod.MorningClass, false)]
        public void IsConfinementWatchPeriod_OnlyFreeSlots(TimePeriod period, bool expected)
        {
            Assert.Equal(expected, PatrolRules.IsConfinementWatchPeriod(period));
        }
    }

    /// <summary>禁足滞留计时器（分钟序列语义：连续离区、回区即清零）。</summary>
    public class StrayMeterTests
    {
        [Fact]
        public void Tick_AccumulatesOnlyWhileCounting()
        {
            var meter = new StrayMeter();
            meter.Tick(true);
            meter.Tick(true);
            Assert.Equal(2, meter.Minutes);
            meter.Tick(false); // 回区一次即归零（"持续"口径）
            Assert.Equal(0, meter.Minutes);
        }

        [Fact]
        public void Tripped_AtLimitAndBeyond()
        {
            var meter = new StrayMeter();
            int limit = 3;
            for (int i = 0; i < limit - 1; i++)
            {
                meter.Tick(true);
                Assert.False(meter.Tripped(limit));
            }
            meter.Tick(true);
            Assert.True(meter.Tripped(limit));
            meter.Tick(true);
            Assert.True(meter.Tripped(limit)); // 超限仍为 true（调用方负责 Reset）
        }

        [Fact]
        public void Reset_ClearsMinutes()
        {
            var meter = new StrayMeter();
            meter.Tick(true);
            meter.Tick(true);
            meter.Reset();
            Assert.Equal(0, meter.Minutes);
        }
    }
}
