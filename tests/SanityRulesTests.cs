using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// QA-SANITYFLOOR（八天人工通关补测第 4 节第 10 条）：第 1 天理智下限。
    ///
    /// 实测：真实输入跑完第 1 天（多数日程错过、夜间在室外）后，第 2 天 05:55 右上读数为
    /// 理智 0%，并进入「连续低理智 → 额外加压」的恶性循环，等于把第一天的失误放大到整学期。
    /// 口径（用户拍板）：只在学期首日给理智一个下限，之后无下限；不改恢复速率与加压阈值。
    ///
    /// 下限只作用于「扣减」路径：读档必须原样还原存档理智（合法的第 8 天 0 理智不能被抬起来），
    /// 且已经低于下限的当前值不得被下限反向抬高。
    /// </summary>
    public class SanityRulesTests
    {
        [Fact]
        public void FloorAppliesOnlyOnFirstDay()
        {
            Assert.Equal(GameConstants.FirstDaySanityFloor, SanityRules.FloorForDay(1));
            for (int day = 2; day <= GameConstants.SemesterDays; day++)
                Assert.Equal(0f, SanityRules.FloorForDay(day));
        }

        [Fact]
        public void FirstDayDrainStopsAtFloor()
        {
            float after = SanityRules.DrainTo(current: 100f, amount: 200f, day: 1, maxSanity: 100f);
            Assert.Equal(GameConstants.FirstDaySanityFloor, after);
        }

        [Fact]
        public void LaterDayDrainStillReachesZero()
        {
            Assert.Equal(0f, SanityRules.DrainTo(100f, 200f, day: 2, maxSanity: 100f));
            Assert.Equal(0f, SanityRules.DrainTo(12f, 12f, day: 8, maxSanity: 100f));
        }

        [Fact]
        public void DrainAboveFloorIsUnchanged()
        {
            Assert.Equal(39f, SanityRules.DrainTo(100f, 61f, day: 1, maxSanity: 100f));
        }

        [Fact]
        public void FloorNeverRaisesAnAlreadyLowerValue()
        {
            // 第 1 天读档/异常路径把理智带到下限以下时，后续扣减不得把它抬回下限
            Assert.Equal(12f, SanityRules.DrainTo(12f, 5f, day: 1, maxSanity: 100f));
            Assert.Equal(12f, SanityRules.DrainTo(12f, 0f, day: 1, maxSanity: 100f));
        }

        [Fact]
        public void FloorIsCappedBySanityCeiling()
        {
            // 压抑把上限压到低于下限时，下限不能越过上限
            Assert.Equal(20f, SanityRules.DrainTo(25f, 100f, day: 1, maxSanity: 20f));
        }

        [Fact]
        public void NegativeAmountKeepsExistingRecoverySemantics()
        {
            // SocialEventDirector 用 Drain(-SanityDelta) 走回涨，下限不得改变这条既有语义
            Assert.Equal(130f, SanityRules.DrainTo(100f, -30f, day: 1, maxSanity: 100f));
            Assert.Equal(130f, SanityRules.DrainTo(100f, -30f, day: 5, maxSanity: 100f));
        }

        [Fact]
        public void FloorKeepsDayOneOutOfBreakingBand()
        {
            // Breaking 档覆盖 0-19；首日下限 30 意味着第 1 天不会进入该档（臆想/追击强度不炸场）
            float after = SanityRules.DrainTo(100f, 999f, day: 1, maxSanity: 100f);
            Assert.True(after >= GameConstants.SanityCriticalMin,
                $"首日扣到底仍应离开 Critical/Breaking 区间（实={after}）");
        }
    }
}
