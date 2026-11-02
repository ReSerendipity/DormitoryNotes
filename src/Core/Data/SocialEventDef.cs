namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// 冲突与和解短事件的分类（D3 / F-0013-D3，GDD §2.5 社交类事件池）。
    /// 冲突类伤关系、和解类补关系——排期原则要求"负向与喘息大体均衡"，
    /// 取样时两类的此消彼长由 <see cref="SocialEventRules"/> 按信任档/压抑档加权决定。
    /// </summary>
    public enum SocialEventKind
    {
        /// <summary>冲突（口角 / 被孤立 / 借钱误会）：信任与理智受损，但为后续和解留口。</summary>
        Conflict = 0,
        /// <summary>和解（递台阶 / 借笔记破冰 / 分享）：信任回升，顺带缓解压抑。</summary>
        Reconcile = 1
    }

    /// <summary>
    /// 一条社交短事件的定义（纯数据，D3）。零引擎依赖——结算逻辑在
    /// <see cref="SocialEventRules"/>（纯函数）与 NPC 侧的触发器，本结构只是配置。
    ///
    /// 落盘口径：本 def 是 catalog 的静态配置，**不进存档**；
    /// 事件的"本日是否已触发/冷却"是运行时状态，跨天自重置（与 MealState/WashState 同口径）。
    /// Godot 迁移注记（P1a 第 5 批）：源仓为 [Serializable] 普通类（非 ScriptableObject），
    /// Unity Attribute（Tooltip/TextArea）语义并入 XML 注释，逐字直迁。
    /// </summary>
    public class SocialEventDef
    {
        /// <summary>稳定 id，用于审计与调试（如 conflict_money）。可空注记：未填由体检函数捕获。</summary>
        public string? Id;

        /// <summary>冲突 / 和解——决定取样时进哪个加权子池。</summary>
        public SocialEventKind Kind = SocialEventKind.Conflict;

        /// <summary>事件归属的室友 NPC（NpcData.NpcId），信任增减记在他名下。</summary>
        public string NpcId = "roommate_a";

        /// <summary>通知文案（占位基调，GDD §1.2 不碰超自然，只写日常摩擦/善意）。可空注记：同上。</summary>
        public string? Notice;

        /// <summary>信任增减（经 NPC 侧 AddTrust 结算，可为负）。</summary>
        public int TrustDelta = 0;

        /// <summary>理智增减（可为负；冲突掉理智、和解回一点）。</summary>
        public float SanityDelta = 0f;

        /// <summary>压抑增减（正=加压抑，负=缓解；和解类通常给一点喘息）。</summary>
        public float PressureDelta = 0f;

        /// <summary>取样权重种子：与当日号做 hash 决定本事件当天是否入选，改它即改节奏分布。</summary>
        public int Seed = 0;
    }
}
