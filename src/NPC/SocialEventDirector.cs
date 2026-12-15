using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.NPC
{
    /// <summary>
    /// 社交短事件触发器（D3 / F-0013-D3，GDD §2.5 日常随机事件池·社交类）。
    /// 每天换日时按确定性取样（<see cref="SocialEventRules"/>）决定"今天室友之间
    /// 有没有插曲"：借钱、口角、被孤立（冲突），或递台阶、借笔记破冰（和解）。
    ///
    /// 为什么住 NPC 而不是 Core：结算要**读写信任账本**——账本在 DialogueSystem（NPC），
    /// Core 不能反向引用 NPC。理智/压抑走 GameManager（Core）、通知走事件总线，
    /// 于是"既要账本又要 Core 管理器"的组件只能落在两侧都够得着的 NPC。
    /// 与 CampusPopulationDirector / PatrolDirector 同族：NPC 程序集里的编排器。
    ///
    /// 设计口径（对照 ErrandManager）：
    /// - 取样是 Core 纯函数（xUnit 可测），本类只做"何时触发 + 结算到哪"；
    /// - 换日事件自带新天数，自行缓存读数，不每帧问 GameManager；
    /// - 只在 Playing 状态结算——主菜单/对话里不掷骰子；
    /// - 一天至多一条，多数日子无事（GDD"插曲不是主菜"）。
    ///
    /// Godot 迁移注记（P2 场景接线·块 4，第 31 批）：MonoBehaviour→Node（P1a 先例）；
    /// [SerializeField] _catalog→BindCatalog 接线（先绑再挂树，_Ready 体检要看到池子）；
    /// Unity 的 InfoSystem.Instance?.LearnNextUnlearned(...)（口耳相传附带学情报）为
    /// 空条件调用——情报批（第 38 批）已按同源补进 Settle 尾部，缺席即跳过。
    /// 判定逻辑逐字直迁。
    /// </summary>
    public partial class SocialEventDirector : Node
    {
        public static SocialEventDirector? Instance { get; private set; }

        /// <summary>
        /// 已结算事件数（自 P0-04 起随档落盘，字段 <see cref="SaveData.SocialEventCount"/>；
        /// 结局的"和人说过话"读它）。仅 <see cref="Settle"/> 累加——换日取样与强制触发最终都汇到这一处。
        /// </summary>
        public int TriggeredCount { get; private set; }

        private SocialEventCatalog? _catalog;

        /// <summary>供测试与将来热载工具绑定事件池（同 ErrandManager.BindCatalog）。</summary>
        public void BindCatalog(SocialEventCatalog catalog)
        {
            _catalog = catalog;
        }

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;

            if (_catalog == null)
            {
                GD.PushWarning("[SocialEvent] 未接线 SocialEventCatalog，日常插曲不会发生。" +
                               "请重跑场景搭建。");
                return;
            }

            string? problem = _catalog.DescribeFirstProblem();
            if (problem != null)
                GD.PrintErr("[SocialEvent] 事件定义不可用：" + problem);
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Subscribe<ForceSocialEventRequestedEvent>(OnForceSocialEvent);
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Unsubscribe<ForceSocialEventRequestedEvent>(OnForceSocialEvent);
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);

            if (Instance == this)
                Instance = null;
        }

        /// <summary>社交计数入档（P0-04）：不存则读档后归零，E2/E3 的社交门槛被洗掉。</summary>
        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.SocialEventCount = TriggeredCount;
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data == null)
                return;

            TriggeredCount = Mathf.Max(0, e.Data.SocialEventCount);
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing)
                return;

            if (_catalog == null || e.NewDay < 2)
                return; // 开局首日不塞事——先让玩家把宿舍楼认熟

            DialogueSystem? dialogue = DialogueSystem.Instance;
            if (dialogue == null)
                return;

            int trust = dialogue.GetTrust(NpcFocus);
            int stage = gm.Pressure != null ? (int)gm.Pressure.CurrentStage : 0;

            if (!SocialEventRules.TryPick(e.NewDay, _catalog.Events, trust, stage,
                    out SocialEventDef? def))
                return;

            Settle(gm, dialogue, def!);
        }

        /// <summary>事件归属的室友。原型期全挂周晚；多 NPC 化时改按 def.NpcId 分组（D3 后续）。</summary>
        private const string NpcFocus = "roommate_a";

        /// <summary>
        /// 结算一条事件：信任走本程序集的 DialogueSystem（账本主人），
        /// 理智/压抑走 Core 的 GameManager，通知走总线——三条链路都是既有公开 API，零新增通道。
        /// </summary>
        private void Settle(GameManager gm, DialogueSystem dialogue, SocialEventDef def)
        {
            TriggeredCount++;

            string npcId = string.IsNullOrEmpty(def.NpcId) ? NpcFocus : def.NpcId;

            if (def.TrustDelta != 0)
                dialogue.AddTrust(npcId, def.TrustDelta);

            if (def.SanityDelta > 0f)
                gm.Sanity?.Restore(def.SanityDelta, def.Id ?? string.Empty);
            else if (def.SanityDelta < 0f)
                gm.Sanity?.Drain(-def.SanityDelta, def.Id ?? string.Empty);

            if (def.PressureDelta > 0f)
                gm.Pressure?.AddPressure(def.PressureDelta, def.Id ?? string.Empty);
            else if (def.PressureDelta < 0f)
                gm.Pressure?.ReducePressure(-def.PressureDelta, def.Id ?? string.Empty);

            EventBus.Publish(new NoticeEvent(def.Notice!));
            GD.Print($"[SocialEvent] 第{gm.CurrentDay}天 {def.Kind} 「{def.Id}」" +
                     $" 信任{def.TrustDelta:+#;-#;0} 理智{def.SanityDelta:+0.0;-0.0;0} " +
                     $"压抑{def.PressureDelta:+0.0;-0.0;0}");

            // 口耳相传（D2 最小情报载体）：社交事件发生时附带学一条未听过的情报。
            // 情报批（第 38 批）接线：与 Unity 的 InfoSystem.Instance?.LearnNextUnlearned(...)
            // 逐字同源——空条件调用，InfoSystem 缺席即跳过（如最小夹具只挂 Director）。
            InfoSystem? info = InfoSystem.Instance;
            if (info != null)
                info.LearnNextUnlearned(gm.CurrentDay);
        }

        // ── M4·T6 实机走查：F10 强制触发（DebugTool 经事件发来；Core 不引用 NPC，
        //    与 H/T 键同族的事件化通道）。绕过 TryPick 阈值与"一天至多一条"锁，
        //    按池内顺序循环直接 Settle 一条——逐条验收事件不必等随机。
        //    正常换日取样路径零改动。──
        private int _debugCycle;

        private void OnForceSocialEvent(ForceSocialEventRequestedEvent e)
        {
            GameManager? gm = GameManager.Instance;
            DialogueSystem? dialogue = DialogueSystem.Instance;
            if (gm == null || dialogue == null || _catalog == null ||
                _catalog.Events == null || _catalog.Events.Count == 0)
            {
                GD.PushWarning("[SocialEvent] 强制触发缺依赖（gm/dialogue/catalog 任一为空），未执行。");
                return;
            }

            int count = _catalog.Events.Count;
            for (int i = 0; i < count; i++)
            {
                SocialEventDef def = _catalog.Events[(_debugCycle + i) % count];
                if (def == null || string.IsNullOrEmpty(def.Id))
                    continue;

                _debugCycle = (_debugCycle + i + 1) % count;
                Settle(gm, dialogue, def);
                return;
            }

            GD.PushWarning("[SocialEvent] 事件池里没有有效条目，强制触发无事可做。");
        }
    }
}
