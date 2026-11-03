using Godot;

namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// 使用效果类型。数值走 EffectAmount，行为由 InventorySystem 分派。
    /// 新效果须同时扩 InventorySystem.ApplyEffect 的 switch，禁止在物品上挂 Node。
    /// </summary>
    public enum ItemUseEffect
    {
        None,           // 只能查看描述（文档/线索类）
        Battery,        // 手电 +EffectAmount 电量
        Stamina,        // 体力 +EffectAmount
        Sanity,         // 理智 +EffectAmount
        PressureReduce  // 压抑 -EffectAmount（安宁之物，F-0008；EffectAmount 填正数）
    }

    /// <summary>
    /// 物品配置。数据驱动（ADR-0003）。
    /// Godot 迁移注记（P1e 第 11 批）：ScriptableObject→纯 C# 类（P1a 数据先例），
    /// .tres 资产生成属 P2 内容管线批次；Icon 在源仓为 Sprite 资产引用（可空），
    /// 本批程序化占位用 Texture2D?（图标资产候 P2，未接时面板回退名称首字——
    /// 源仓 InventoryPanel 同语义）。
    /// </summary>
    public class ItemData
    {
        /// <summary>存档与事件用的稳定 id，如 battery。</summary>
        public string ItemId = "";
        public string DisplayName = "";
        public string Description = "";
        /// <summary>效果类型。</summary>
        public ItemUseEffect Effect = ItemUseEffect.None;
        /// <summary>效果数值（None 时忽略）。</summary>
        public float EffectAmount;
        /// <summary>单格最大堆叠。</summary>
        public int MaxStack = 5;

        /// <summary>背包格位图标（F-0010）。可空：占位阶段面板回退物品名首字。</summary>
        public Texture2D? Icon;
    }
}
