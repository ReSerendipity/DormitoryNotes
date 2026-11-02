namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// 命名 NPC 配置。只放身份与对话入口；
    /// 好感度/信任度/可疑度（GDD §6.2）是运行时数值，由 DialogueSystem 记账，不放数据。
    /// Godot 迁移注记（P1d 第 10 批）：ScriptableObject→纯 C# 类（P1a 数据先例 QuestData/
    /// SocialEventDef 同口径——.tres 资产生成属 P2 内容管线批次，本批纯代码直迁）。
    /// </summary>
    public class NPCData
    {
        /// <summary>存档与信任度记账用的稳定 id，如 roommate_a。</summary>
        public string NpcId = "";
        public string DisplayName = "";
        /// <summary>默认对话脚本。多对话树的条件选择待剧情系统接入。</summary>
        public DialogueData? DefaultDialogue;
    }
}
