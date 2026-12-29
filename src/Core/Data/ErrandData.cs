namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// 对话选项的跑腿动作。由 ErrandManager（Core）裁决，DialogueSystem 只负责发起与跳转。
    /// 非 None 的选项必须同时填 ErrandId，且只在条件成立时显示。
    /// Godot 迁移注记（P1a 第 5 批）：纯枚举直迁。
    /// </summary>
    public enum ErrandChoiceAction
    {
        /// <summary>普通选项，与跑腿无关</summary>
        None = 0,
        /// <summary>接下这趟跑腿（需当前时段在接单窗口内）</summary>
        Accept = 1,
        /// <summary>把手上的物品交付给该 NPC（需已接单且未过期）</summary>
        Deliver = 2
    }

    /// <summary>
    /// 跑腿运行时状态。落盘时以整数写入 <see cref="QuestSaveData.State"/>。
    /// 作废（过期）不设持久状态：过期即从 ActiveQuests 摘掉，第二天窗口重开可再接；
    /// 「已完成」对一次性跑腿是永久记录（进 CompletedQuests，一次一抛），
    /// 但对 <see cref="ErrandDef.Repeatable"/> 的可重复跑腿，完成态会在跨天冷却时清掉、次日可再派（TD-0010）。
    /// </summary>
    public enum ErrandState
    {
        None = 0,
        Accepted = 1,
        Completed = 2
    }

    /// <summary>
    /// 一趟跑腿的定义（纯数据）。时段窗口按「一天之内的先后」比较——
    /// TimePeriod 的枚举顺序即校历作息顺序（Dawn 05:30 起，LightsOut 收尾），
    /// 因此可以直接用区间包含判断，不需要第二张时刻表。
    /// Godot 迁移注记（P1a 第 5 批）：源仓为 [Serializable] 普通类，
    /// Unity Attribute（Tooltip/TextArea）语义并入 XML 注释，逐字直迁。
    /// </summary>
    public class ErrandDef
    {
        /// <summary>存档与对话选项引用的稳定 id，如 errand_breakfast（可空注记：未填由体检函数捕获）</summary>
        public string? Id;

        /// <summary>发布请求的 NPC（NpcData.NpcId）。交付对象默认也是他</summary>
        public string? RequesterNpcId;

        /// <summary>HUD 任务区标题</summary>
        public string? Title;

        /// <summary>HUD 任务区描述：要写清楚去哪儿取、交给谁</summary>
        public string? Description;

        /// <summary>取物阶段的地点显示名（导航审查 2026-12-29）：HUD 距离行 / J 本子「去哪儿」/
        /// 地图红菱形标签用；空则回退到 Title。</summary>
        public string? ItemPlaceName;

        /// <summary>交付阶段的地点显示名（通常是委托人所在处）：取到物品后目标切到 NPC 时显示。</summary>
        public string? DeliverPlaceName;

        /// <summary>要去取的物品稳定 id（与 ItemData.ItemId 同源）</summary>
        public string? ItemId;

        /// <summary>要取几件</summary>
        public int ItemCount = 1;

        /// <summary>可接单的最早时段（含）</summary>
        public TimePeriod AcceptFrom = TimePeriod.Dawn;

        /// <summary>可接单的最晚时段（含）</summary>
        public TimePeriod AcceptTo = TimePeriod.MorningStudy;

        /// <summary>最后一个可交付的时段（含）。进入其后的第一个时段即作废</summary>
        public TimePeriod DeadlinePeriod = TimePeriod.Breakfast;

        /// <summary>交付成功的信任度奖励（DialogueSystem 记账）</summary>
        public int TrustReward = 10;

        /// <summary>交付成功的理智奖励（GDD §5.2 社交恢复理智）</summary>
        public float SanityReward = 3f;

        /// <summary>过期作废时的提示文案（可空注记：同 Id）</summary>
        public string? ExpireNotice;

        /// <summary>是否可重复派发：true=每日冷却后窗口重开即可再接（如每日带饭）；false=一次一抛，办妥后永久不再派发</summary>
        public bool Repeatable = false;
    }
}
