using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Spike;

namespace DormitoryNotes.NPC
{
    /// <summary>
    /// 对话系统（框架）。数据驱动自 DialogueData：
    /// 线性推进（E/Enter/Space），带选项的行等数字键 1-4 选择，选项可带信任度增减。
    /// 信任度与「已看完的对话」随存档落盘（ADR-0004，跨程序集走 Collect/ApplySaveEvent）。
    /// 跑腿选项（F-0011）只转交给 ErrandManager 裁决：本类不判时段、不碰背包，
    /// 条件不成立时该选项直接不显示（详见 IsChoiceAvailable）。
    ///
    /// Godot 迁移注记（P1d 第 10 批）：MonoBehaviour→Node；Instance 单例先例同
    /// DutySystem；Update→_Process（键盘沿检测同 PlayerController 先例）。
    /// P2 场景接线·块 3（第 30 批）：ErrandManager 已直迁接入——IsChoiceAvailable/
    /// RunChoiceAction 恢复源仓裁决真源（见两方法体），类结构零改动。
    /// headless 自检直驱口：DebugAdvance / DebugSelectChoice（与 _Process 共用同一真源）。
    /// </summary>
    public partial class DialogueSystem : Node
    {
        public static DialogueSystem? Instance { get; private set; }

        /// <summary>面板预建 6 行选项，超出部分截断。
        /// 从 3 提到 4（跑腿选项要与闲聊并存），再提到 6（P0-10：注释与常量对不上）。</summary>
        private const int MaxDisplayedChoices = 6;

        /// <summary>考前夜那段独白只属于上铺（周晚，NpcId=roommate_a）——P0-05。</summary>
        private const string ExamEveNpcId = "roommate_a";

        [Export] private int _defaultTrust = GameConstants.NpcTrustStart;

    /// <summary>最近一次对话的 id（钩子/深交段结算登记用，P7 批 3a）。</summary>
    public string LastDialogueId { get; private set; } = "";

    private Core.Data.ContentLibrary? _contentLibrary;

    /// <summary>由场景搭建注入内容库（照 ErrandManager.BindCatalog 注入先例）。</summary>
    public void BindLibrary(Core.Data.ContentLibrary library) => _contentLibrary = library;

        private readonly Dictionary<string, int> _trust = new();

        /// <summary>已完整看完的对话脚本（NpcId → DialogueId 列表），供落盘。</summary>
        private readonly Dictionary<string, List<string>> _seenDialogues = new();

        /// <summary>当前这句实际可见的选项（过滤掉条件不成立的跑腿选项）。</summary>
        private readonly List<DialogueChoiceData> _visibleChoices = new();

        private NPCData? _npc;

        /// <summary>
        /// DLG-03：本次对话的说话人节点（真实交互入口传入）。自动化夹具直接
        /// StartDialogue(NPCData) 时为空，对话相机不应接管 P1A/P1e 的取证机位。
        /// </summary>
        public Node3D? FocusNode { get; private set; }

        /// <summary>FocusNode 原点到脚底的偏移：NpcDialogueInteractable 根在胶囊中心，默认 0.85m。</summary>
        public float FocusFeetOffset { get; private set; } = 0.85f;
        private DialogueData? _script;
        private DialogueLineData? _currentLine;
        private bool _awaitingChoice;

        // DLG-04：自动推进 / 已读跳过 / 历史去重
        private bool _auto;
        private float _autoTimer;
        private DialogueLineData? _lastHistoryLine;
        private bool _replay;

        public bool IsActive => _script != null;
        public bool IsAwaitingChoice => _awaitingChoice;
        public string CurrentNpcId => _npc != null ? _npc.NpcId : string.Empty;

        /// <summary>自动推进是否开启（跨对话保留，玩家可在对话条上随时切）。</summary>
        public bool AutoEnabled => _auto;

        /// <summary>历史面板打开时暂停自动推进，避免玩家回看时台词自己往前走。</summary>
        public bool AutoPaused { get; set; }

        /// <summary>只有整段看过一遍的对话才允许跳过（未读不给跳）。</summary>
        public bool CanSkip => IsActive && _replay;

        /// <summary>本次对话是否为「已读重播」（跳过按钮的可用条件）。</summary>
        public bool IsReplay => _replay;

        public void ToggleAuto()
        {
            _auto = !_auto;
            _autoTimer = 0f;
        }

        /// <summary>
        /// 已读跳过：快进到下一个选项/结尾。未读对话直接拒绝（返回 false），
        /// 不让玩家靠连点跳过第一遍剧情。
        /// </summary>
        public bool SkipToChoice()
        {
            if (!CanSkip)
                return false;

            // 上限防脚本自环；正常脚本 3–12 句就撞到选项/结尾。
            for (int guard = 0; guard < 200 && IsActive && !_awaitingChoice; guard++)
            {
                string nextId = _currentLine?.NextLineId ?? "";
                if (string.IsNullOrEmpty(nextId))
                {
                    EndDialogue(completed: true);
                    return true;
                }

                DialogueLineData? next = FindLine(nextId);
                if (next == null)
                {
                    EndDialogue(completed: true);
                    return true;
                }

                RenderLine(next);
            }

            return true;
        }

        /// <summary>鼠标/触屏点击对话框推进（DLG-02）：选项句不推进，避免点空白误跳分支。</summary>
        public void RequestAdvance()
        {
            if (!IsActive || _awaitingChoice)
                return;

            AdvanceLine();
        }

        // 键盘沿检测（自检直驱口旁路）
        private bool _advanceKeyWasPressed;
        private readonly bool[] _choiceKeyWasPressed = new bool[MaxDisplayedChoices];

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
            EventBus.Subscribe<ErrandCompletedEvent>(OnErrandCompleted);
            EventBus.Subscribe<DirtyClothesPenaltyEvent>(OnDirtyClothesPenalty);
            EventBus.Subscribe<DutyInspectionEvent>(OnDutyInspection);
            EventBus.Subscribe<ExamRankedEvent>(OnExamRanked);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);
            EventBus.Unsubscribe<ErrandCompletedEvent>(OnErrandCompleted);
            EventBus.Unsubscribe<DirtyClothesPenaltyEvent>(OnDirtyClothesPenalty);
            EventBus.Unsubscribe<DutyInspectionEvent>(OnDutyInspection);
            EventBus.Unsubscribe<ExamRankedEvent>(OnExamRanked);

            if (Instance == this)
                Instance = null;
        }

        /// <summary>
        /// 脏衣社交罚（F-0013-B2）→ 扣信任度。判定在 DirtSystem（Core），
        /// 账本在本类——与 ErrandCompletedEvent 同一结构，Core 不反向引用 NPC。
        /// </summary>
        private void OnDirtyClothesPenalty(DirtyClothesPenaltyEvent e)
        {
            AddTrust(e.NpcId, e.TrustDelta);
        }

        /// <summary>
        /// 卫生检查评分（B3）→ 信任增减。评分与增减由 DutySystem 用 DutyRules 纯函数算好后广播，
        /// 账本仍在本类——与 OnDirtyClothesPenalty 同结构。
        /// </summary>
        private void OnDutyInspection(DutyInspectionEvent e)
        {
            AddTrust(e.NpcId, e.TrustDelta);
        }

        /// <summary>
        /// 跑腿交付成功 → 加信任度。奖励由 ErrandManager 结算并广播，
        /// 因为信任度账本在本类手里（Core 不能反向引用 NPC 程序集）。
        /// </summary>
        private void OnErrandCompleted(ErrandCompletedEvent e)
        {
            AddTrust(e.NpcId, e.TrustReward);
        }

        /// <summary>
        /// 排名公布（A2）→ 信任增减（被夸奖/被嘲笑）。档位增量由 AcademicSystem 用 RankRules
        /// 纯函数算好后广播，账本仍在本类。
        /// 反应对象先选室友周晚（同 B3 口径）；"全班反应"等 D 块社交玩法再扩。
        /// </summary>
        private void OnExamRanked(ExamRankedEvent e)
        {
            AddTrust("roommate_a", e.TrustDelta);
        }

        // ──────────────────────────────────────────────
        // 存档（ADR-0004）：信任度以 NpcId 为键，无需解析资产引用
        // ──────────────────────────────────────────────

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.NPCRelations.Clear();

            foreach (var pair in _trust)
            {
                e.Data.NPCRelations.Add(new NPCRelationSaveData
                {
                    NpcId = pair.Key,
                    Trust = pair.Value,
                    Suspicion = 0,
                    CompletedDialogues = SnapshotSeenDialogues(pair.Key)
                });
            }
        }

        /// <summary>把某 NPC 已看完的对话脚本 id 抄一份进存档（不暴露内部列表）。</summary>
        private List<string> SnapshotSeenDialogues(string npcId)
        {
            var copy = new List<string>();

            if (!string.IsNullOrEmpty(npcId) &&
                _seenDialogues.TryGetValue(npcId, out List<string>? seen))
                copy.AddRange(seen);

            return copy;
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            _trust.Clear();
            _seenDialogues.Clear();

            if (e.Data == null || e.Data.NPCRelations == null)
                return;

            for (int i = 0; i < e.Data.NPCRelations.Count; i++)
            {
                NPCRelationSaveData relation = e.Data.NPCRelations[i];
                if (string.IsNullOrEmpty(relation.NpcId))
                    continue;

                _trust[relation.NpcId] = Mathf.Clamp(relation.Trust, 0, 100);

                if (relation.CompletedDialogues == null)
                    continue;

                for (int j = 0; j < relation.CompletedDialogues.Count; j++)
                    RecordSeenDialogue(relation.NpcId, relation.CompletedDialogues[j]);
            }
        }

        /// <summary>这段对话是否已经整段看完过（DLG-04 已读跳过的唯一判据）。</summary>
        private bool HasSeenDialogue(string npcId, string dialogueId)
        {
            return !string.IsNullOrEmpty(npcId) && !string.IsNullOrEmpty(dialogueId)
                && _seenDialogues.TryGetValue(npcId, out List<string>? seen)
                && seen.Contains(dialogueId);
        }

        /// <summary>记录「这段对话已经整段看完过」。空 id 与重复项直接忽略。</summary>
        private void RecordSeenDialogue(string npcId, string dialogueId)
        {
            if (string.IsNullOrEmpty(npcId) || string.IsNullOrEmpty(dialogueId))
                return;

            if (!_seenDialogues.TryGetValue(npcId, out List<string>? seen))
            {
                seen = new List<string>();
                _seenDialogues[npcId] = seen;
            }

            if (!seen.Contains(dialogueId))
                seen.Add(dialogueId);
        }

        public int GetTrust(string npcId)
        {
            if (string.IsNullOrEmpty(npcId))
                return 0;

            if (!_trust.TryGetValue(npcId, out int value))
            {
                value = _defaultTrust;
                _trust[npcId] = value;
            }

            return value;
        }

        public void AddTrust(string npcId, int delta)
        {
            if (string.IsNullOrEmpty(npcId) || delta == 0)
                return;

            _trust[npcId] = Mathf.Clamp(GetTrust(npcId) + delta, 0, 100);
        }

        /// <summary>
        /// 开始对话。非 Playing 状态或对话进行中调用无效。
        /// </summary>
        public void StartDialogue(NPCData npc, Node3D? focusNode = null, float focusFeetOffset = 0.85f)
        {
            var gm = GameManager.Instance;

            if (gm == null || gm.CurrentState != GameState.Playing || IsActive)
                return;

            if (npc.DefaultDialogue == null ||
                npc.DefaultDialogue.Lines == null || npc.DefaultDialogue.Lines.Count == 0)
                return;

            _npc = npc;
            FocusNode = focusNode;
            FocusFeetOffset = focusFeetOffset;
            InputActions.EnsureRegistered();
            _script = SelectDialogueFor(npc);
            LastDialogueId = _script.DialogueId;
            _replay = HasSeenDialogue(npc.NpcId, _script.DialogueId);
            _autoTimer = 0f;
            _lastHistoryLine = null;
            AutoPaused = false;
            GetTrust(npc.NpcId); // 建立默认信任度条目

            // E 按下触发交互后仍处于按住状态；不清掉沿状态，对话的下一帧会把
            // 同一次 E 当成“继续”，第一句甚至选项句会被瞬间跳过。
            _advanceKeyWasPressed = Input.IsActionPressed(InputActions.DialogueAdvance);
            for (int i = 0; i < _choiceKeyWasPressed.Length; i++)
                _choiceKeyWasPressed[i] = false;

            gm.ChangeState(GameState.Dialogue);
            EventBus.Publish(new DialogueStartedEvent(npc.DisplayName));

            RenderLine(_script.Lines[0]);
        }

        /// <summary>
        /// 对话选择器（P7 批 3a）：日常钩子段（一次性，dlg_&lt;id&gt;_hook）优先于
        /// 深交段（信任 ≥51 解锁，dlg_&lt;id&gt;_deep）优先于默认对话；对应段不存在或
        /// 已完成则回落。段真源 = ContentDrafts 注册表（ContentLibrary.DialogueById）。
        /// </summary>
        private DialogueData SelectDialogueFor(NPCData npc)
        {
            Core.RelationshipSystem? rel = Core.RelationshipSystem.Instance;
            string trustNow = npc.DefaultDialogue?.DialogueId ?? "";

            string hookId = "dlg_" + npc.NpcId + "_hook";
            string deepId = "dlg_" + npc.NpcId + "_deep";
            bool hookPending = rel != null && !rel.IsHookDone(hookId);
            bool deepUnlocked = DeepUnlockedTrustBy(npc.NpcId);

            // 3e-2：考前夜事件（day7 熄灯后、一次性）——优先级最高（GDD §12.1 考前关键选择）
            // 只属于上铺那个人：这段文本写的是"（上铺探出头来）"，对班主任/科任播放会把
            // 周晚的动作安到别人身上（P0-05）。别的 NPC 在考前夜照常走默认对话。
            bool examEveNow = npc.NpcId == ExamEveNpcId
                && GameManager.Instance != null
                && GameManager.Instance.CurrentDay == 7
                && GameManager.Instance.Time != null
                && GameManager.Instance.Time.CurrentPeriod == TimePeriod.LightsOut;
            if (examEveNow && rel != null && !rel.IsHookDone("dlg_exam_eve")
                && TryPick(_contentLibrary, "dlg_exam_eve") is DialogueData examEve)
                return examEve;

            // v0.2：开学头三天，班主任先讲"这学期五次大考 + 三条规矩"（一次性）。
            // 放在考前夜之后、跑腿门控之前——第一面比任何跑腿都优先，讲完就回落常线。
            bool firstHomeroom = npc.NpcId == "homeroom"
                && GameManager.Instance != null
                && GameManager.Instance.CurrentDay <= 3
                && rel != null && !rel.IsHookDone("dlg_homeroom_first");
            if (firstHomeroom && TryPick(_contentLibrary, "dlg_homeroom_first") is DialogueData firstDay)
                return firstDay;

            // 跑腿接/交选项由 EnsureErrandChoices 挂在 DefaultDialogue 的枢纽行。
            // 若一次性的日常钩子或高信任深交段整体替换脚本，玩家就再也接不到/交不了
            // 这些任务。只要当前确有可接或待交的跑腿，就保留默认枢纽对话。
            if (HasAvailableErrandAction(npc))
                return npc.DefaultDialogue!;

            if (hookPending && TryPick(_contentLibrary, hookId) is DialogueData hook)
                return hook;
            if (deepUnlocked && TryPick(_contentLibrary, deepId) is DialogueData deep)
                return deep;
            return npc.DefaultDialogue!;
        }

        private static bool DeepUnlockedTrustBy(string npcId)
            => Core.RelationshipSystem.DeepUnlocked(Instance?.GetTrust(npcId) ?? 0);

        private static DialogueData? TryPick(Core.Data.ContentLibrary? library, string dialogueId)
        {
            return library != null ? library.DialogueById(dialogueId) : null;
        }

        /// <summary>默认枢纽脚本里是否存在当前可执行的跑腿接取/交付。</summary>
        private static bool HasAvailableErrandAction(NPCData npc)
        {
            ErrandManager? board = ErrandManager.Instance;
            if (board == null || npc.DefaultDialogue?.Lines == null)
                return false;

            foreach (DialogueLineData line in npc.DefaultDialogue.Lines)
            {
                if (line.Choices == null)
                    continue;

                foreach (DialogueChoiceData choice in line.Choices)
                {
                    if (choice == null || string.IsNullOrEmpty(choice.ErrandId))
                        continue;

                    if (choice.Action == ErrandChoiceAction.Accept
                        && board.IsRequestable(choice.ErrandId, npc.NpcId))
                        return true;
                    if (choice.Action == ErrandChoiceAction.Deliver
                        && board.IsAwaitingDelivery(choice.ErrandId, npc.NpcId))
                        return true;
                }
            }

            return false;
        }

        public override void _Process(double delta)
        {
            if (!IsActive)
                return;

            if (_awaitingChoice)
            {
                int count = Mathf.Min(_visibleChoices.Count, MaxDisplayedChoices);
                for (int i = 0; i < count; i++)
                {
                    bool pressed = Input.IsActionPressed(ChoiceAction(i));
                    if (pressed && !_choiceKeyWasPressed[i])
                        SelectChoice(i);
                    _choiceKeyWasPressed[i] = pressed;
                }
                return;
            }

            bool advancePressed = Input.IsActionPressed(InputActions.DialogueAdvance);
            if (advancePressed && !_advanceKeyWasPressed)
                AdvanceLine();
            _advanceKeyWasPressed = advancePressed;

            // DLG-04 自动推进：只在线性句上计时；选项句/历史面板打开时停表。
            if (_auto && !AutoPaused && _currentLine != null)
            {
                _autoTimer += (float)delta;
                if (_autoTimer >= DialoguePresentation.AutoDelaySeconds(_currentLine.Text))
                {
                    _autoTimer = 0f;
                    AdvanceLine();
                }
            }
        }

        private static string ChoiceAction(int index) => index switch
        {
            0 => InputActions.DialogueChoice1,
            1 => InputActions.DialogueChoice2,
            2 => InputActions.DialogueChoice3,
            3 => InputActions.DialogueChoice4,
            4 => InputActions.DialogueChoice5,
            _ => InputActions.DialogueChoice6,
        };

        /// <summary>自检直驱：线性推进一句（与 _Process 的 E 键共用真源）。</summary>
        public void DebugAdvance() => AdvanceLine();

        /// <summary>自检直驱：选择第 index 个可见选项（沿语义一次生效）。</summary>
        public void DebugSelectChoice(int index)
        {
            if (!_awaitingChoice)
                return;
            if (index < 0 || index >= Mathf.Min(_visibleChoices.Count, MaxDisplayedChoices))
                return;
            SelectChoice(index);
        }

        private void SelectChoice(int index)
        {
            DialogueChoiceData choice = _visibleChoices[index];

            // 跑腿动作先裁决再记账：裁决失败时留在本句重画选项，
            // 此时若已加过信任度，玩家白得一次好感（重试还能再拿一次）
            if (!RunChoiceAction(choice))
            {
                RenderLine(_currentLine!);
                return;
            }

            if (_npc != null)
                AddTrust(_npc.NpcId, choice.TrustDelta);

            JumpTo(choice.NextLineId);
        }

        /// <summary>
        /// 把跑腿动作转交给 ErrandManager。返回 false = 条件不成立（ErrandManager 已给出原因提示），
        /// 对话保持原句。普通选项恒返回 true。
        /// Godot 注记（P2 场景接线·块 3，第 30 批）：ErrandManager 已直迁接入，本方法
        /// 恢复源仓裁决真源；此前的"候任务批次"警告路径保留为 ErrandManager 缺席兜底。
        /// </summary>
        private bool RunChoiceAction(DialogueChoiceData choice)
        {
            if (choice.Action == ErrandChoiceAction.None)
                return true;

            var board = ErrandManager.Instance;

            if (board == null)
            {
                GD.PushWarning("[Dialogue] 场景缺少 ErrandManager，跑腿选项不可用。请重跑场景搭建。");
                return false;
            }

            switch (choice.Action)
            {
                case ErrandChoiceAction.Accept:
                    return board.Accept(choice.ErrandId, CurrentNpcId);

                case ErrandChoiceAction.Deliver:
                    return board.TryDeliver(choice.ErrandId, CurrentNpcId);

                default:
                    return false;
            }
        }

        /// <summary>
        /// 选项可见性。跑腿选项只在条件成立时出现：
        /// 没到接单窗口就看不见「答应他」，没接任务就看不见「把东西给他」——
        /// 让玩家从选项本身读出「这件事现在办不了」，而不是点下去吃一个拒绝。
        /// </summary>
        private bool IsChoiceAvailable(DialogueChoiceData choice)
        {
            if (choice.Action == ErrandChoiceAction.None)
                return true;

            var board = ErrandManager.Instance;

            if (board == null || string.IsNullOrEmpty(choice.ErrandId))
                return false;

            switch (choice.Action)
            {
                case ErrandChoiceAction.Accept:
                    return board.IsRequestable(choice.ErrandId, CurrentNpcId);

                case ErrandChoiceAction.Deliver:
                    return board.IsAwaitingDelivery(choice.ErrandId, CurrentNpcId);

                default:
                    return false;
            }
        }

        private void AdvanceLine()
        {
            JumpTo(_currentLine!.NextLineId);
        }

        private void JumpTo(string lineId)
        {
            if (string.IsNullOrEmpty(lineId))
            {
                // 走到脚本末尾 = 这段对话看完了，才允许一次性结算
                EndDialogue(completed: true);
                return;
            }

            DialogueLineData? next = FindLine(lineId);

            if (next == null)
            {
                // 断链是数据错误，不是"看完"，不结算奖励也不算已读
                GD.PushWarning($"[Dialogue] {_script!.DialogueId} 找不到 LineId={lineId}，提前结束");
                EndDialogue(completed: false);
                return;
            }

            RenderLine(next);
        }

        private void RenderLine(DialogueLineData line)
        {
            _currentLine = line;
            _autoTimer = 0f;

            // DLG-04：空 speaker = 旁白，不再回落成 NPC 名（旧口径把「他不说话了」念成周晚说话）。
            string speaker = line.Speaker;

            _visibleChoices.Clear();

            for (int i = 0; i < line.Choices.Count; i++)
            {
                DialogueChoiceData choice = line.Choices[i];
                if (choice != null && IsChoiceAvailable(choice))
                    _visibleChoices.Add(choice);
            }

            // 全部跑腿选项都被过滤掉时，这一句按线性句处理（E 走 NextLineId），玩家不会被卡住
            bool hasChoices = _visibleChoices.Count > 0;
            _awaitingChoice = false;

            // 历史：同一行因跑腿条件失败重画时不重复记；绕过行时按实际展示顺序记。
            if (!ReferenceEquals(_lastHistoryLine, line))
            {
                if (!string.IsNullOrEmpty(line.Narration))
                    DialogueHistory.Add("", line.Narration);
                DialogueHistory.Add(speaker, line.Text);
                _lastHistoryLine = line;
            }

            EventBus.Publish(new DialogueLineEvent(speaker, line.Text, hasChoices, line.Narration));

            if (hasChoices)
            {
                if (_visibleChoices.Count > MaxDisplayedChoices)
                    GD.PushWarning($"[Dialogue] {_script!.DialogueId} 的 {line.LineId} 可见选项 " +
                                   $"{_visibleChoices.Count} 个，超出面板预建 {MaxDisplayedChoices} 行，多余被忽略");

                int count = Mathf.Min(_visibleChoices.Count, MaxDisplayedChoices);
                var labels = new string[count];

                for (int i = 0; i < count; i++)
                    labels[i] = _visibleChoices[i].Label;

                EventBus.Publish(new DialogueChoiceOfferEvent(labels));
                _awaitingChoice = true;
            }
        }

        private DialogueLineData? FindLine(string lineId)
        {
            foreach (DialogueLineData line in _script!.Lines)
            {
                if (line.LineId == lineId)
                    return line;
            }

            return null;
        }

        /// <summary>对话中主动告辞：与脚本走完/选项结束同一收尾出口，但**不结算**一次性奖励。</summary>
        public void RequestFarewell()
        {
            if (!IsActive)
                return;

            EndDialogue(completed: false);
        }

        /// <param name="completed">true = 真的走到了脚本末尾（或已读快进到末尾）。
        /// 只有这一种收尾才登记钩子/深交奖励、才算"看过"；开口即告辞不给任何东西。</param>
        private void EndDialogue(bool completed)
        {
            // P7 批 3a：钩子/深交段一次性结算登记（RelationshipSystem 内存账，不入档）
            // P0-03：只有真的走到脚本末尾才结算——开口即告辞不给奖励、不算已读。
            // P0-09：结算表里的 Trust 以前从未落地，这里把它记进既有信任账本。
            if (completed)
            {
                int trustDelta = Core.RelationshipSystem.Instance?
                    .ReportDialogueFinished(LastDialogueId, _npc?.NpcId ?? "") ?? 0;
                if (trustDelta != 0 && _npc != null)
                    AddTrust(_npc.NpcId, trustDelta);
            }
            string npcId = CurrentNpcId;
            string dialogueId = _script != null ? _script.DialogueId : string.Empty;

            // 走到这里 = 这段对话整段看完过（AC5：已完成对话随存档落盘）
            if (completed)
                RecordSeenDialogue(npcId, dialogueId);

            _currentLine = null;
            _script = null;
            _npc = null;
            FocusNode = null;
            _visibleChoices.Clear();
            _awaitingChoice = false;
            _autoTimer = 0f;
            _lastHistoryLine = null;
            AutoPaused = false;
            _replay = false;

            EventBus.Publish(new DialogueEndedEvent(npcId));
            GameManager.Instance?.ChangeState(GameState.Playing);
        }
    }
}
