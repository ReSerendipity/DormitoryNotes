namespace DormitoryNotes.Core.Data
{
    /// <summary>情报类别（D2 / F-0013-D2，已拍板日常化方向：不碰超自然）。</summary>
    public enum InfoKind
    {
        SchoolHistory = 0, // 校史档案
        Rumor = 1,         // 校园传闻
        Gossip = 2,        // 同学八卦
    }

    /// <summary>
    /// 一条情报的定义（纯数据，D2 最小情报载体）。Unity 侧零 MonoBehaviour——目录在
    /// <see cref="Core.InfoCatalog"/>（静态表），"是否听过"的账本在 InfoSystem（存档）。
    /// 内容基调：校史档案/校园传闻/同学八卦，全部日常化（GDD §1.2 不碰超自然；§3.6-D
    /// "线索的来源改为同学间口耳相传"）。
    ///
    /// Godot 迁移注记（情报批，第 38 批）：[Serializable]/[Tooltip]/[TextArea] 为
    /// Unity 编辑器元数据，纯数据直迁时省略（同 ItemData/NPCData 先例）。
    /// </summary>
    public class InfoDef
    {
        /// <summary>稳定 id（存档与审计用）。</summary>
        public string Id = string.Empty;

        /// <summary>情报类别。</summary>
        public InfoKind Kind;

        /// <summary>正文（学到的瞬间以通知展示）。</summary>
        public string Text = string.Empty;
    }
}
