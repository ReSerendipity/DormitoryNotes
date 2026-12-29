using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 跑腿任务板（F-0011）。一趟跑腿 = 「某 NPC 请你在时段窗口内取到指定物品并交还」，
    /// 完成换信任度与理智（GDD §6.3 帮助行为、§5.2 社交恢复理智）。
    ///
    /// 为什么住在 Core 而不是 Quest：发单方是对话（NPC 程序集），§12.1 禁止业务模块互相引用，
    /// 而 NPC → Core 是允许的方向。放 Core 后 DialogueSystem 直接问「现在能不能接/能不能交」，
    /// 不必为一趟任务发明三个来回事件。与 ViolationManager / PunishmentSystem 同一层，
    /// 它们同样是"规则裁决 + 状态落盘"的 Core 业务管理器。
    /// 背包则经 IItemCarrier 接口被认识（Core 绝不引用 Player）。
    ///
    /// 时钟读数自行缓存（TimePeriodChangedEvent / DayChangedEvent）而不是每帧问 GameManager：
    /// 事件里已带着新读数，缓存一份既避免 GameManager 缺席时全线退化，也让过期判定能在测试里确定性复现。
    ///
    /// Godot 迁移注记（P2 场景接线·块 3，第 30 批）：MonoBehaviour→Node（P1a 先例：
    /// Awake/OnDestroy→_Ready Instance 守卫、OnEnable/OnDisable→_EnterTree/_ExitTree、
    /// Start→_Ready 尾段）；[SerializeField] _catalog→BindCatalog 接线（同 InventorySystem）；
    /// TimeManager.GetPeriod 静态已在 P1a 归并 TimeRules.GetPeriod；Unity SceneSetupProbe.HasErrand
    /// 为 Unity 侧审计探针，Godot 自检走 P1aSelfTest 断言，不设镜像位。判定逻辑逐字直迁。
    /// </summary>
    public partial class ErrandManager : Node
    {
        public static ErrandManager? Instance { get; private set; }

        /// <summary>跑腿定义表。由场景装配接线；缺席时本系统只报一次警告，不派发任何任务。</summary>
        private ErrandCatalog? _catalog;

        /// <summary>一趟已接未交的跑腿。</summary>
        private class Runtime
        {
            public ErrandDef? Def;
            public int AcceptedDay;
        }

        private readonly Dictionary<string, Runtime> _accepted = new();

        /// <summary>已完成的跑腿 id。用 List 而非 HashSet：存档 JSON 的顺序要稳定。</summary>
        private readonly List<string> _completed = new();

        private readonly List<Runtime> _scratch = new();

        private int _currentDay = 1;
        private TimePeriod _currentPeriod = TimePeriod.Dawn;
        private string? _displayedId;

        /// <summary>当前挂着的跑腿数（框架限制：HUD 任务槽只有一个，故最多 1）。</summary>
        public int ActiveCount => _accepted.Count;

        /// <summary>当前挂着的跑腿 id，没有则空串（调试面板与测试用）。</summary>
        public string ActiveErrandId
        {
            get
            {
                if (_accepted.Count == 0)
                    return string.Empty;

                foreach (Runtime run in _accepted.Values)
                    return run.Def != null ? run.Def.Id ?? string.Empty : string.Empty;

                return string.Empty;
            }
        }

        /// <summary>供测试与将来热载工具绑定清单（同 InventorySystem.BindCatalog）。</summary>
        public void BindCatalog(ErrandCatalog catalog)
        {
            _catalog = catalog;
        }

        public bool IsCompleted(string errandId)
        {
            return !string.IsNullOrEmpty(errandId) && _completed.Contains(errandId);
        }

        // ──────────────────────────────────────────────
        // 生命周期
        // ──────────────────────────────────────────────

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;

            SyncClockFromScene();
            ValidateDefinitions();
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);

            if (Instance == this)
                Instance = null;
        }

        private void SyncClockFromScene()
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null)
                return;

            _currentDay = gm.CurrentDay;

            if (gm.Time != null)
                _currentPeriod = gm.Time.CurrentPeriod;
        }

        /// <summary>
        /// 定义写坏不会有任何编译错误，只会表现为「刚接下的跑腿下一秒就作废」，
        /// 所以启动时逐条体检并吵出来（源仓 SceneSetupProbe 同思路——Godot 侧自检断言兜）。
        /// </summary>
        private void ValidateDefinitions()
        {
            if (_catalog == null)
            {
                GD.PushWarning("[Errand] 未接线 ErrandCatalog，跑腿任务不会派发。" +
                               "请重跑场景搭建。");
                return;
            }

            if (_catalog.Errands == null)
                return;

            for (int i = 0; i < _catalog.Errands.Count; i++)
            {
                string? problem = ErrandRules.DescribeProblem(_catalog.Errands[i]);
                if (problem != null)
                    GD.PrintErr("[Errand] 跑腿定义不可用：" + problem);
            }
        }

        // ──────────────────────────────────────────────
        // 查询（DialogueSystem 用来决定选项显不显示）
        // ──────────────────────────────────────────────

        /// <summary>
        /// 该 NPC 此刻能否把这趟跑腿派给玩家。
        /// 一次只挂一趟：HUD 任务槽只有一个，两趟并排会让"当前目标"说不清。
        /// </summary>
        public bool IsRequestable(string errandId, string npcId)
        {
            ErrandDef? def = Resolve(errandId);

            if (def == null || _accepted.Count > 0 || IsCompleted(errandId))
                return false;

            if (string.IsNullOrEmpty(npcId) || def.RequesterNpcId != npcId)
                return false;

            return ErrandRules.CanAccept(def, _currentPeriod);
        }

        /// <summary>
        /// 该 NPC 是否有待你交付的跑腿。不查手上物品——
        /// 「还没拿到」是交付那一刻才给反馈的事，选项要一直看得见，否则玩家不知道任务还挂着。
        /// </summary>
        public bool IsAwaitingDelivery(string errandId, string npcId)
        {
            if (!_accepted.TryGetValue(errandId ?? string.Empty, out Runtime? run))
                return false;

            if (run.Def == null || IsWrongRequester(run.Def, npcId))
                return false;

            return !IsRunExpired(run.Def, run.AcceptedDay);
        }

        /// <summary>已接且手上物品齐了吗（面板/调试用，不是交付入口）。</summary>
        public bool IsItemInHand(string errandId)
        {
            if (!_accepted.TryGetValue(errandId ?? string.Empty, out Runtime? run) || run.Def == null)
                return false;

            return ItemCarrier.Count(run.Def.ItemId ?? string.Empty) >= run.Def.ItemCount;
        }

        private static bool IsWrongRequester(ErrandDef def, string npcId)
        {
            return !string.IsNullOrEmpty(npcId) && def.RequesterNpcId != npcId;
        }

        // ──────────────────────────────────────────────
        // 命令（DialogueSystem 的跑腿选项调用）
        // ──────────────────────────────────────────────

        /// <summary>接下跑腿。条件不成立时给一条提示并返回 false，对话停在原句。</summary>
        public bool Accept(string errandId, string npcId)
        {
            ErrandDef? def = Resolve(errandId);

            if (!IsRequestable(errandId, npcId))
            {
                EventBus.Publish(new NoticeEvent(RejectReason(def)));
                return false;
            }

            _accepted[def!.Id!] = new Runtime { Def = def, AcceptedDay = _currentDay };
            PublishDisplay(def);
            EventBus.Publish(new NoticeEvent($"跑腿记下了：{def.Description}"));
            return true;
        }

        /// <summary>
        /// 交付跑腿。物品不足或已过期时返回 false（对话不跳转，提示说明原因）。
        /// </summary>
        public bool TryDeliver(string errandId, string npcId)
        {
            if (!_accepted.TryGetValue(errandId ?? string.Empty, out Runtime? run) || run.Def == null)
            {
                EventBus.Publish(new NoticeEvent("你手上没有要交给他的东西。"));
                return false;
            }

            ErrandDef def = run.Def;

            if (IsWrongRequester(def, npcId))
            {
                EventBus.Publish(new NoticeEvent("这件事不是托给你的，别拿去给别人。"));
                return false;
            }

            if (IsRunExpired(def, run.AcceptedDay))
            {
                DropExpired(run);
                RefreshDisplay();
                return false;
            }

            if (ItemCarrier.Count(def.ItemId ?? string.Empty) < def.ItemCount)
            {
                EventBus.Publish(new NoticeEvent("东西还没到手，先按任务说明去取。"));
                return false;
            }

            if (!ItemCarrier.TryConsume(def.ItemId ?? string.Empty, def.ItemCount))
            {
                EventBus.Publish(new NoticeEvent("交接没成：物品没能从他手里要回来，请再试一次。"));
                return false;
            }

            _accepted.Remove(def.Id!);
            if (!_completed.Contains(def.Id!))
                _completed.Add(def.Id!);

            // 理智奖励（GDD §5.2）：Core 内部直调，不经事件
            GameManager.Instance?.Sanity?.Restore(def.SanityReward, def.Title ?? def.Id!);

            EventBus.Publish(new ErrandCompletedEvent(def.Id!, def.RequesterNpcId!, def.TrustReward));
            EventBus.Publish(new NoticeEvent(
                $"跑腿办妥：{def.Title} 信任 +{def.TrustReward} 理智 +{def.SanityReward:F0}"));
            RefreshDisplay();
            return true;
        }

        private string RejectReason(ErrandDef? def)
        {
            if (def == null)
                return "他没有再交代别的事。";

            if (IsCompleted(def.Id ?? string.Empty))
                return $"{def.Title}：他已经自己解决了。";

            if (_accepted.Count > 0)
                return "手里那趟跑腿还没办完，先别应第二件。";

            return "现在不是办这件事的时候。";
        }

        // ──────────────────────────────────────────────
        // 时段与过期
        // ──────────────────────────────────────────────

        /// <summary>
        /// 过期复检统一入口：读实时时钟（时段切换事件不携带分钟数，缓存只在接单/读档时更新，
        /// 不足以判定早餐跑腿的尾巴）。早餐截止与取物窗同口径（+MealTailMinutes 尾巴），
        /// 其余跑腿严格按时段判；时钟缺席（最小测试夹具）退化为按时段判。
        /// </summary>
        private bool IsRunExpired(ErrandDef def, int acceptedDay)
        {
            TimeManager? clock = GameManager.Instance?.Time;
            return ErrandRules.IsExpired(def, acceptedDay, _currentDay,
                clock != null ? clock.CurrentPeriod : _currentPeriod,
                clock != null ? clock.CurrentTime : -1);
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            _currentPeriod = e.NewPeriod;
            ExpireDueNow();
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            _currentDay = e.NewDay;
            ExpireDueNow();
            ResetRepeatableCompletions();
        }

        private void OnInventoryChanged(InventoryChangedEvent e)
        {
            // 拿到物品后目标要从「取物点」翻成「交付对象」，距离提示才不骗人
            if (_accepted.Count == 0)
                return;

            RefreshDisplay();
        }

        /// <summary>
        /// 逐个复检并作废过期跑腿。快照后删：直接在 _accepted 上枚举时 Remove 会让迭代器失效。
        /// </summary>
        private void ExpireDueNow()
        {
            if (_accepted.Count == 0)
                return;

            _scratch.Clear();
            foreach (Runtime run in _accepted.Values)
            {
                if (run.Def != null &&
                    IsRunExpired(run.Def, run.AcceptedDay))
                    _scratch.Add(run);
            }

            if (_scratch.Count == 0)
                return;

            for (int i = 0; i < _scratch.Count; i++)
                DropExpired(_scratch[i]);

            _scratch.Clear();
            RefreshDisplay();
        }

        private void DropExpired(Runtime run)
        {
            _accepted.Remove(run.Def!.Id!);

            string notice = string.IsNullOrEmpty(run.Def.ExpireNotice)
                ? $"跑腿「{run.Def.Title}」过了时候，作废了。"
                : run.Def.ExpireNotice!;

            EventBus.Publish(new NoticeEvent(notice));
            GD.Print($"[Errand] {run.Def.Id} 过期作废（第{run.AcceptedDay}天接单，" +
                     $"现在第{_currentDay}天 {_currentPeriod}）");
        }

        /// <summary>
        /// 跨天冷却：可重复派发的跑腿（如每日带饭）在过了一夜后清掉完成态，
        /// 次日窗口重开即可再接；一次性跑腿的完成态永久保留（一次一抛）。
        /// 迭代倒序删：直接在 _completed 上正向删会让索引错位。
        /// </summary>
        private void ResetRepeatableCompletions()
        {
            if (_completed.Count == 0)
                return;

            for (int i = _completed.Count - 1; i >= 0; i--)
            {
                string id = _completed[i];
                if (_catalog != null && _catalog.TryResolve(id, out ErrandDef? def) && def!.Repeatable)
                    _completed.RemoveAt(i);
            }
        }

        // ──────────────────────────────────────────────
        // HUD 任务槽（经事件交给 QuestManager 显示）
        // ──────────────────────────────────────────────

        private void RefreshDisplay()
        {
            if (_accepted.Count == 0)
            {
                if (!string.IsNullOrEmpty(_displayedId))
                {
                    string cleared = _displayedId;
                    _displayedId = null;
                    // 清单事件的 Title/Description 无人读（QuestManager 只看 Active=false）
                    EventBus.Publish(new ErrandChangedEvent(cleared, false, string.Empty, string.Empty, null));
                }

                return;
            }

            foreach (Runtime run in _accepted.Values)
            {
                if (run.Def != null)
                    PublishDisplay(run.Def);
            }
        }

        private void PublishDisplay(ErrandDef def)
        {
            bool carrying = ItemCarrier.Count(def.ItemId ?? string.Empty) >= def.ItemCount;

            string key = carrying
                ? ErrandAnchors.NpcKey(def.RequesterNpcId ?? string.Empty)
                : ErrandAnchors.ItemKey(def.Id ?? string.Empty);

            if (!ErrandAnchors.TryGet(key, out Node3D? target))
            {
                string fallback = carrying
                    ? ErrandAnchors.ItemKey(def.Id ?? string.Empty)
                    : ErrandAnchors.NpcKey(def.RequesterNpcId ?? string.Empty);

                ErrandAnchors.TryGet(fallback, out target);
            }

            // 导航审查（2026-12-29）：目标名给"地点/人"而不是任务标题——
            // 未取到 → 取物地点（ItemPlaceName）；已取到 → 交付地点·委托人（DeliverPlaceName）。
            string? placeName = carrying ? def.DeliverPlaceName : def.ItemPlaceName;
            if (string.IsNullOrEmpty(placeName))
                placeName = def.Title ?? string.Empty;

            _displayedId = def.Id;
            EventBus.Publish(new ErrandChangedEvent(def.Id!, true, def.Title!, def.Description!, target, placeName ?? string.Empty));
        }

        // ──────────────────────────────────────────────
        // 存档（ADR-0004：四处同步之一，字段见 SaveData / Migrate / 下面的往返测试）
        // ──────────────────────────────────────────────

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.ActiveQuests.Clear();
            foreach (Runtime run in _accepted.Values)
            {
                if (run.Def == null)
                    continue;

                e.Data.ActiveQuests.Add(new QuestSaveData
                {
                    QuestId = run.Def.Id!,
                    State = (int)ErrandState.Accepted,
                    AcceptedDay = run.AcceptedDay,
                    ObjectiveProgress = new List<int>()
                });
            }

            e.Data.CompletedQuests.Clear();
            for (int i = 0; i < _completed.Count; i++)
                e.Data.CompletedQuests.Add(_completed[i]);
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            // 先收掉上一份显示：不清的话，读一份"没接跑腿"的档会让 HUD 留着旧任务，
            // 而 _accepted 已经空了——再没有别的路径会把它撤下来
            if (!string.IsNullOrEmpty(_displayedId))
            {
                string cleared = _displayedId;
                _displayedId = null;
                EventBus.Publish(new ErrandChangedEvent(cleared, false, string.Empty, string.Empty, null));
            }

            _accepted.Clear();
            _completed.Clear();
            _currentDay = 1;
            _currentPeriod = TimePeriod.Dawn;

            if (e.Data != null)
            {
                _currentDay = Mathf.Max(1, e.Data.CurrentDay);

                Weekday weekday = (Weekday)((_currentDay - 1) % GameConstants.DaysPerWeek);
                _currentPeriod = TimeRules.GetPeriod(e.Data.CurrentTime, weekday);

                if (e.Data.CompletedQuests != null)
                {
                    for (int i = 0; i < e.Data.CompletedQuests.Count; i++)
                    {
                        string id = e.Data.CompletedQuests[i];
                        if (!string.IsNullOrEmpty(id) && !_completed.Contains(id))
                            _completed.Add(id);
                    }
                }

                if (e.Data.ActiveQuests != null)
                {
                    for (int i = 0; i < e.Data.ActiveQuests.Count; i++)
                    {
                        QuestSaveData saved = e.Data.ActiveQuests[i];

                        if (saved.State != (int)ErrandState.Accepted)
                            continue;

                        ErrandDef? def = Resolve(saved.QuestId);
                        if (def == null)
                        {
                            GD.PushWarning($"[Errand] 存档里的跑腿「{saved.QuestId}」已不在清单中，忽略。");
                            continue;
                        }

                        // 过期档不复活：读档后第一件事就是把它摘掉，
                        // 否则玩家会看见一个永远交不掉的任务
                        if (IsRunExpired(def, saved.AcceptedDay))
                            continue;

                        if (_accepted.ContainsKey(def.Id!))
                            continue;

                        _accepted[def.Id!] = new Runtime { Def = def, AcceptedDay = saved.AcceptedDay };
                    }
                }
            }

            // 载入的跑腿若仍有效，在这里重新占用 HUD 任务槽
            RefreshDisplay();
        }

        // ──────────────────────────────────────────────
        // 工具
        // ──────────────────────────────────────────────

        private ErrandDef? Resolve(string errandId)
        {
            if (_catalog == null || string.IsNullOrEmpty(errandId))
                return null;

            _catalog.TryResolve(errandId, out ErrandDef? def);
            return def;
        }

        /// <summary>调试面板读数：当前挂着的跑腿（无则「未接」）。</summary>
        public string DescribeActive()
        {
            if (_accepted.Count == 0)
                return _completed.Count > 0 ? $"未接 已完成{_completed.Count}" : "未接";

            foreach (Runtime run in _accepted.Values)
            {
                if (run.Def == null)
                    continue;

                string carry = ItemCarrier.Count(run.Def.ItemId ?? string.Empty) >= run.Def.ItemCount
                    ? "已取到"
                    : "未取到";

                return $"{run.Def.Title} {carry} 截止{run.Def.DeadlinePeriod} D{run.AcceptedDay}/{_currentDay}";
            }

            return "未接";
        }
    }
}
