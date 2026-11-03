using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 熄灯后查寝纯逻辑（B4 / F-0013-B4，TestingStrategy §4.1：可测的部分留纯逻辑）。
    /// 与 DutyRules / DirtRules 同族：确定性、零场景依赖、xUnit 直接断言。
    ///
    /// 判定刻意做成**确定性规则**而不是概率：宿舍长每晚点名（赵磊人设"关灯锁门管水房"，
    /// GDD §6.5 还有"查寝时互相掩护"），玩家能明确地知道"00:15 之前必须躺下"。比不透明的
    /// 随机抽样更容易规划，也天然可回归、不需要随机数源（省掉第二套 hash）。
    /// GDD §3.6-B 里的"玩手机"分支同样属于查寝风险，但当前没有手机交互件，留后续。
    ///
    /// 分工边界（backlog 已拍板）：**宿舍内部**纪律归 B4；熄灯后跑到公共空间归 F-0016 巡逻
    /// （F-0006 已收口勿动）。故点名前要判"人在宿舍内"，避免两套系统抢同一件事。
    /// Godot 迁移注记（P2 直迁批，第 34 批）：随 CurfewSystem 接入补迁（纯函数逐字直迁，
    /// Mathf.Clamp 同名直用）。
    /// </summary>
    public static class CurfewRules
    {
        /// <summary>是否熄灯时段（GDD §2.1：23:30-05:30 强制就寝）。</summary>
        public static bool IsCurfewPeriod(TimePeriod period)
        {
            return period == TimePeriod.LightsOut;
        }

        /// <summary>是否到了点名时刻（次日 00:15）。0-1439 分钟制。</summary>
        public static bool IsRollCallMinute(int minute)
        {
            return minute == GameConstants.RollCallMinute;
        }

        /// <summary>
        /// 今晚是否应记一次未就寝：今晚没睡过、且这一夜还没记过。
        /// 与 DirtRules.ShouldPenalizeToday 同一口径——只回答"该不该记"这层状态规则，
        /// 时段/时刻/是否在宿舍内由调用方在事件入口上挡（那些是事件门控，不是状态判定）。
        /// </summary>
        public static bool ShouldRecordAbsence(bool sleptTonight, bool recordedTonight)
        {
            return !sleptTonight && !recordedTonight;
        }

        /// <summary>记一次未就寝后的宿舍分（扣分量、钳 0-初始满分）。</summary>
        public static int NextDormScore(int current)
        {
            return Mathf.Clamp(current - GameConstants.DormScorePenalty, 0, GameConstants.DormScoreStart);
        }

        /// <summary>读档/迁移兜底：把读入值夹进合法区间（v5 旧档会读到 0，需由 Migrate 补初值）。</summary>
        public static int ClampScore(int value)
        {
            return Mathf.Clamp(value, 0, GameConstants.DormScoreStart);
        }
    }
}
