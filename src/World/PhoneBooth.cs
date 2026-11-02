using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 公共电话（E1 / F-0013-E1，GDD §3.6-E：打电话回家，报喜报忧双走向）。
    /// 每日一次（按天判重，运行时状态不落档——读档可再打，同 MealState 口径）。
    ///
    /// 走向（确定性，无随机）：最近一次考试的档位决定——良好/优秀=报喜（短暂安心，理智+3）、
    /// 及格/不及格=报忧（"考得怎么样"，压抑+4）、尚无考试=平常关心（理智+1）。
    /// 双走向即 GDD 的"父母关心=短暂安心，但也可能加压"。
    ///
    /// 与 CanteenWindow 同口径：可交互但拒绝并说明（今天打过了），不走 SetEnabled(false)。
    /// 最近一次考试的档位从 AcademicSystem 的 ExamHistory 重算（历史末条），零存档改动。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：AcademicSystem.Instance/LastExamScore、
    /// ExamRules.GradeBandOf 均为 P1a 已迁接口，直用。
    /// </summary>
    public partial class PhoneBooth : InteractableObject
    {
        public override void Interact(Node interactor)
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null)
                return;

            int day = gm.CurrentDay;
            if (PhoneRules.AlreadyCalled(LastCallDay, day))
            {
                EventBus.Publish(new NoticeEvent("今天已经给家里打过了，妈说长途贵。"));
                return;
            }

            LastCallDay = day;

            GradeBand? lastBand = LastExamBand();
            PhoneCallKind kind = PhoneRules.OutcomeFor(lastBand);
            string text;
            switch (kind)
            {
                case PhoneCallKind.Praise:
                    gm.Sanity?.Restore(PhoneRules.SanityForPraise(), "打电话回家");
                    text = $"给家里报了喜。妈在电话那头笑出声，爸嘴上说着\"别骄傲\"，语气却轻快——" +
                           $"心里松快了不少（理智 +{PhoneRules.SanityForPraise():0}）。";
                    break;
                case PhoneCallKind.Worry:
                    gm.Pressure?.AddPressure(PhoneRules.PressureForWorry(), "打电话回家");
                    text = $"电话里妈照例问\"考得怎么样\"。你含糊其辞，她却什么都听出来了——" +
                           $"末了那句\"别有压力\"反而压得更沉（压抑 +{PhoneRules.PressureForWorry():0}）。";
                    break;
                default:
                    gm.Sanity?.Restore(PhoneRules.SanityForNeutral(), "打电话回家");
                    text = $"刚开学没多久，家里没什么大事，妈絮絮叨叨问了吃饭睡觉——" +
                           $"挂了电话心里踏实了一点（理智 +{PhoneRules.SanityForNeutral():0}）。";
                    break;
            }

            EventBus.Publish(new NoticeEvent(text));
        }

        /// <summary>最近一次考试的档位（从 ExamHistory 末条重算；无历史返回 null）。</summary>
        private static GradeBand? LastExamBand()
        {
            AcademicSystem? academic = AcademicSystem.Instance;
            if (academic == null || academic.HistoryCount == 0)
                return null;

            int lastScore = academic.LastExamScore;
            return ExamRules.GradeBandOf(lastScore);
        }

        /// <summary>最近一次打电话的游戏日（运行时状态，不落档；可写供测试重置，同 MealState 口径）。</summary>
        public static int LastCallDay { get; set; } = -1;
    }
}
