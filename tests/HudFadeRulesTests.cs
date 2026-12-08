using Xunit;
using DormitoryNotes.UI;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// QA-HUDFADE（八天人工通关补测 P1 缺陷）：HUD「按需显示」的划分口径。
    /// 本作是 8 天日程驱动、清晨与早操各只有 30 游戏分钟窗口，玩家站着决定要不要
    /// 赶路时最需要看时刻与天数，所以这三行必须常驻；理智/体力/手电是次级读数，
    /// 仍按空闲淡出。真实输入已复现旧口径把时间藏起来：静止 12s 后该区域 OCR 为空，
    /// 移动 2s 后同一区域可读出「15:12 第1周星期一 下午课程」。
    /// </summary>
    public class HudFadeRulesTests
    {
        [Theory]
        [InlineData(HudFadeSlot.Time)]
        [InlineData(HudFadeSlot.Day)]
        [InlineData(HudFadeSlot.Period)]
        public void ScheduleReadouts_StayReadableWhenIdle(HudFadeSlot slot)
        {
            Assert.True(HudFadeRules.IsAlwaysVisible(slot), $"{slot} 必须常驻可读");
            Assert.False(HudFadeRules.IsIdleFadable(slot), $"{slot} 不得参与空闲淡出");
        }

        [Theory]
        [InlineData(HudFadeSlot.Sanity)]
        [InlineData(HudFadeSlot.Stamina)]
        [InlineData(HudFadeSlot.Battery)]
        public void SecondaryStats_StillFadeOutWhenIdle(HudFadeSlot slot)
        {
            Assert.True(HudFadeRules.IsIdleFadable(slot), $"{slot} 仍应空闲淡出");
            Assert.False(HudFadeRules.IsAlwaysVisible(slot), $"{slot} 不属于常驻簇");
        }

        [Fact]
        public void EverySlot_FallsIntoExactlyOneBucket()
        {
            foreach (HudFadeSlot slot in System.Enum.GetValues<HudFadeSlot>())
            {
                Assert.NotEqual(
                    HudFadeRules.IsAlwaysVisible(slot),
                    HudFadeRules.IsIdleFadable(slot));
            }
        }
    }
}
