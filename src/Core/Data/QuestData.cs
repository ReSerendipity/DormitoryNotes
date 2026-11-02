namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// 任务配置。数据驱动，不硬编码任务。
    /// Godot 迁移注记（P1a 第 5 批）：源仓为 ScriptableObject（Unity 资产基类）——
    /// 按「直接依赖 Unity 引擎 API 时做最小适配并记录取舍」口径改为纯 POCO 类；
    /// Unity Attribute（CreateAssetMenu/TextArea/Tooltip）不迁移。
    /// .tres Resource 化与 ContentPipeline 对接归 P2（内容管线批次，计划 §3 拍板项 7），
    /// 届时本类结构与字段语义不变，仅由生成管线产出。
    /// </summary>
    public class QuestData
    {
        public string? QuestId;
        public string? Title;
        public string? Description;
        public QuestType Type;
        /// <summary>完成后压抑值变化</summary>
        public float PressureRewardOnComplete;
        /// <summary>完成后理智值变化</summary>
        public float SanityRewardOnComplete;
        public System.Collections.Generic.List<QuestObjectiveData> Objectives = new();
        /// <summary>触发条件</summary>
        public System.Collections.Generic.List<string> Prerequisites = new();
    }

    public enum QuestType
    {
        ReachLocation,  // 到达指定地点
        FollowTarget,   // 跟随目标
        CollectItem,    // 收集物品
        SurviveTimer,   // 坚持N时间
        Interact,       // 与NPC交互
        Stealth         // 潜行通过区域
    }

    public struct QuestObjectiveData
    {
        public string ObjectiveId;
        public string Description;
        public int RequiredCount;
        public string TargetLocation;
    }
}
