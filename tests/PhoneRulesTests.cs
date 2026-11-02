using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 打电话回家纯逻辑回归测试（P1c 第 9 批）。语义逐字对齐 Unity 仓 Core/PhoneRules.cs
    /// （走向由最近一次考试档位决定、无随机；每日一次按天判重）。
    /// </summary>
    public class PhoneRulesTests
    {
        [Theory]
        [InlineData(GradeBand.Excellent, PhoneCallKind.Praise)]
        [InlineData(GradeBand.Good, PhoneCallKind.Praise)]
        [InlineData(GradeBand.Pass, PhoneCallKind.Worry)]
        [InlineData(GradeBand.Fail, PhoneCallKind.Worry)]
        public void OutcomeFor_ExamBandDecidesCallKind(GradeBand band, PhoneCallKind expected)
        {
            Assert.Equal(expected, PhoneRules.OutcomeFor(band));
        }

        [Fact]
        public void OutcomeFor_NoExamHistory_IsNeutralCare()
        {
            Assert.Equal(PhoneCallKind.Neutral, PhoneRules.OutcomeFor(null));
        }

        [Theory]
        [InlineData(3, 3, true)]   // 今天打过
        [InlineData(3, 4, false)] // 昨天打过、今天没打
        [InlineData(-1, 1, false)] // 从未打过
        public void AlreadyCalled_SameDayDedup(int lastCallDay, int day, bool expected)
        {
            Assert.Equal(expected, PhoneRules.AlreadyCalled(lastCallDay, day));
        }

        [Fact]
        public void EffectValues_LockedToConstants()
        {
            Assert.Equal(GameConstants.PhoneSanityPraise, PhoneRules.SanityForPraise(), 4);
            Assert.Equal(GameConstants.PhonePressureWorry, PhoneRules.PressureForWorry(), 4);
            Assert.Equal(GameConstants.PhoneSanityNeutral, PhoneRules.SanityForNeutral(), 4);
        }
    }

    /// <summary>
    /// 课外减压活动纯逻辑回归测试（P1c 第 9 批）。语义逐字对齐 Unity 仓
    /// Core/RecreationRules.cs（数值全锁 GameConstants、仅 Store 花钱、耗时统一 30 分钟）。
    /// </summary>
    public class RecreationRulesTests
    {
        [Theory]
        [InlineData(RecreationKind.Basketball)]
        [InlineData(RecreationKind.Running)]
        [InlineData(RecreationKind.Reading)]
        [InlineData(RecreationKind.Store)]
        public void SanityAndRelief_NonNegativeForAllKinds(RecreationKind kind)
        {
            Assert.True(RecreationRules.SanityFor(kind) >= 0f);
            Assert.True(RecreationRules.PressureReliefFor(kind) >= 0f);
        }

        [Fact]
        public void CostFor_OnlyStoreChargesMoney()
        {
            Assert.Equal(0, RecreationRules.CostFor(RecreationKind.Basketball));
            Assert.Equal(0, RecreationRules.CostFor(RecreationKind.Running));
            Assert.Equal(0, RecreationRules.CostFor(RecreationKind.Reading));
            Assert.Equal(GameConstants.StoreSnackCost, RecreationRules.CostFor(RecreationKind.Store));
        }

        [Fact]
        public void MinutesCost_UniformThirtyMinutes()
        {
            Assert.Equal(30, RecreationRules.MinutesCost());
        }
    }

    /// <summary>脏衣度纯逻辑回归测试（P1c 第 9 批），对齐 Unity 仓 Core/DirtRules.cs。</summary>
    public class DirtRulesTests
    {
        [Fact]
        public void NextDirt_AccumulatesDailyAndCapsAt100()
        {
            Assert.Equal(45f, DirtRules.NextDirt(10f), 4);       // 10 + 35
            Assert.Equal(100f, DirtRules.NextDirt(80f), 4);      // 80 + 35 → 封顶
            Assert.Equal(100f, DirtRules.NextDirt(100f), 4);     // 已到顶不再涨
        }

        [Theory]
        [InlineData(59.9f, false)]
        [InlineData(60f, true)]   // 达到即"该被侧目"（>=）
        [InlineData(100f, true)]
        public void IsDirty_ThresholdAtSixty(float dirt, bool expected)
        {
            Assert.Equal(expected, DirtRules.IsDirty(dirt));
        }

        [Fact]
        public void ShouldPenalizeToday_DirtyAndNotYetPenalized()
        {
            Assert.True(DirtRules.ShouldPenalizeToday(60f, 0, 5));   // 够脏且从未罚
            Assert.True(DirtRules.ShouldPenalizeToday(60f, 3, 5));   // 罚过别的天
            Assert.False(DirtRules.ShouldPenalizeToday(60f, 5, 5));  // 本日已罚
            Assert.False(DirtRules.ShouldPenalizeToday(59f, 0, 5));  // 不够脏
        }
    }

    /// <summary>夜景窗光纯逻辑回归测试（P1c 第 9 批），对齐 Unity 仓 Core/WindowLightRules.cs。</summary>
    public class WindowLightRulesTests
    {
        [Theory]
        [InlineData(WindowLightGroup.Dormitory, 1410)]  // 23:30 熄灯
        [InlineData(WindowLightGroup.Teaching, 1350)]   // 22:30 晚自习结束
        [InlineData(WindowLightGroup.Gatehouse, 1320)]  // 22:00 门卫收工
        public void OffMinuteFor_PerGroupOffTimes(WindowLightGroup group, int expected)
        {
            Assert.Equal(expected, WindowLightRules.OffMinuteFor(group));
        }

        [Fact]
        public void OffMinuteFor_None_ReturnsMinusOne()
        {
            Assert.Equal(-1, WindowLightRules.OffMinuteFor(WindowLightGroup.None));
        }

        [Theory]
        [InlineData(WindowLightGroup.Dormitory, 1079, false)] // 黄昏起亮前（18:00=1080 边界外）
        [InlineData(WindowLightGroup.Dormitory, 1080, true)]  // 18:00 起亮
        [InlineData(WindowLightGroup.Dormitory, 1409, true)]  // 灭灯前一分钟
        [InlineData(WindowLightGroup.Dormitory, 1410, false)] // 熄灯那刻整组灭
        [InlineData(WindowLightGroup.Dormitory, 300, false)]  // 深夜不回亮
        [InlineData(WindowLightGroup.Teaching, 1350, false)]
        [InlineData(WindowLightGroup.Gatehouse, 1320, false)]
        public void IsGroupLit_LitBetweenDuskAndGroupOff(
            WindowLightGroup group, int minute, bool expected)
        {
            Assert.Equal(expected, WindowLightRules.IsGroupLit(group, minute));
        }

        [Fact]
        public void IsCellLit_DeterministicPerSaltRowColumn()
        {
            // 确定性：同一 (salt,row,column) 恒得同一结论（两轮 Setup 集合必须一致）
            for (int row = 0; row < 6; row++)
            {
                for (int column = 0; column < 10; column++)
                {
                    bool first = WindowLightRules.IsCellLit(12, row, column);
                    for (int repeat = 0; repeat < 3; repeat++)
                        Assert.Equal(first, WindowLightRules.IsCellLit(12, row, column));
                }
            }
        }

        [Fact]
        public void IsCellLit_LitRatioNearConfiguredPercent()
        {
            // 抽亮比例≈20%：大样本下落在此比例附近（确定性 hash 的统计面）
            int lit = 0;
            const int total = 2000;
            for (int i = 0; i < total; i++)
            {
                if (WindowLightRules.IsCellLit(i % WindowLightRules.MaxSalt, i / 7 % 8, i % 12))
                    lit++;
            }
            double ratio = (double)lit / total;
            Assert.InRange(ratio, 0.12, 0.30);
        }
    }
}
