using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Quest
{
    /// <summary>
    /// 任务管理器。按时段自动派发日程任务，追踪目标距离并判定完成。
    /// 通过 EventBus 通知 UI，不直接引用 UI 程序集。
    ///
    /// Godot 迁移注记（P1e 第 11 批）：MonoBehaviour→Node；[SerializeField] Transform
    /// 四目标点 → [Export] Node3D?（场景搭建批接线，未接线的任务按源仓语义跳过）；
    /// Update→_Process；Time.deltaTime→delta；Transform→Node3D（ErrandChangedEvent
    /// 已于 P1d 收口为 Node3D?）。目标点距离用 GlobalPosition（生产场景根级摆放）。
    /// </summary>
    public partial class QuestManager : Node
    {
        [ExportGroup("任务目标点（场景搭建批接线）")]
        [Export] private Node3D? _classroomDoor;
        [Export] private Node3D? _trackCenter;
        [Export] private Node3D? _dormitoryDoor;
        [Export] private Node3D? _canteenDoor;

        [ExportGroup("判定半径")]
        [Export] private float _reachRadius = 2.5f;
        [Export] private float _exerciseRadius = 8f;

        /// <summary>距离事件的发布间隔（秒），避免每帧刷新 UI 文本。</summary>
        [Export] private float _progressInterval = 0.25f;

        private sealed class QuestDef
        {
            public string Title = "";
            public string Description = "";
            public string TargetName = "";
            public Node3D? Target;
            public float Radius;
            // 周末覆写用：限定该任务只在指定星期+时段派发；通用表条目不使用这两个字段
            public TimePeriod Period;
            public Weekday? Weekday;
            /// <summary>
            /// 走到目标点即判完成。日程任务为 true；跑腿为 false——
            /// 跑腿要在人前把物品交出去（对话里的交付选项），走到跟前不算办事。
            /// </summary>
            public bool AutoCompleteOnReach = true;
            /// <summary>DormStudy/LightsOut：走到床边只完成引导，真正就寝由 SleptEvent 结算。</summary>
            public bool CompleteOnSlept;
        }

        private readonly Dictionary<TimePeriod, QuestDef> _questsByPeriod = new();
        // 周末专属任务（F-0005 周结构）：按（星期,时段）命中，优先于通用表
        private readonly List<QuestDef> _weekendQuests = new();
        private QuestDef? _active;

        /// <summary>
        /// 跑腿覆盖项（F-0011）。任务槽只有一个，跑腿在生效期间优先显示，
        /// 时段任务退到幕后照常计时；跑腿一撤就把它重新端出来。
        /// 由 ErrandManager 经 ErrandChangedEvent 驱动，本类仍是唯一的任务显示发布者。
        /// </summary>
        private QuestDef? _errand;

        /// <summary>
        /// 假任务（F-0009）：由 DelusionSystem（候后续批）请求、本类裁决显示——
        /// 优先级排跑腿之后、时段任务之前（任务槽一次只亮一条，臆想就是要骗过
        /// "看任务单"这个动作）。理智回升/到期/被时段任务顶下台都由本类收口，
        /// DelusionSystem 不留显示残骸。
        /// </summary>
        private QuestDef? _fake;

        private float _progressTimer;
        private Node3D? _player;

        public bool HasActiveQuest => _active != null;

        /// <summary>当前 HUD 显示槽的真实文本（跑腿 &gt; 假任务 &gt; 时段任务）。J 任务面板读取。</summary>
        public string DisplayedTitle => Displayed?.Title ?? "";
        public string DisplayedDescription => Displayed?.Description ?? "";
        public string DisplayedTargetName => Displayed?.TargetName ?? "";
        public bool HasDisplayedQuest => Displayed != null;

        /// <summary>
        /// 当前显示槽目标的世界坐标（QA-MAPMARKER，地图画目标点用）。
        /// 刻意做成只读查询而不是新事件：QuestStartedEvent 有 8 处发布点，逐个扩参会把
        /// 显示层需求渗进任务逻辑；面板按既有注入方式（同 QuestLogPanel.Build(panels, quest)）
        /// 拿引用即时读，任务切换/接跑腿/假任务覆盖后地图重开就是最新值。
        /// 假任务没有真目标（Target=null），返回 false——指不到地方的箭头比没有箭头更坏。
        /// </summary>
        public bool TryGetDisplayedTargetPosition(out Vector3 position, out string targetName)
        {
            position = Vector3.Zero;
            targetName = string.Empty;

            QuestDef? shown = Displayed;
            Node3D? target = shown?.Target;
            if (shown == null || target == null || !GodotObject.IsInstanceValid(target))
                return false;

            position = target.GlobalPosition;
            targetName = shown.TargetName;
            return true;
        }

        /// <summary>场景接线批：挂树前注入四个目标点（等价源仓 SceneSetupTool 写入
        /// QuestManager._classroomDoor/_trackCenter/_dormitoryDoor/_canteenDoor）。
        /// 未注入等价源仓「Transform 未接线」——对应任务在 _Ready 建表时跳过。</summary>
        public void ConfigureTargets(Node3D? classroomDoor, Node3D? trackCenter,
            Node3D? dormitoryDoor, Node3D? canteenDoor)
        {
            _classroomDoor = classroomDoor;
            _trackCenter = trackCenter;
            _dormitoryDoor = dormitoryDoor;
            _canteenDoor = canteenDoor;
        }

        /// <summary>四个目标点是否全部接线（场景接线体检用）。</summary>
        public bool TargetsConfigured =>
            _classroomDoor != null && _trackCenter != null &&
            _dormitoryDoor != null && _canteenDoor != null;

        /// <summary>当前 HUD 实际显示的那一条（跑腿 > 假任务 > 时段任务）。</summary>
        private QuestDef? Displayed
        {
            get
            {
                if (_errand != null)
                    return _errand;
                if (_fake != null)
                    return _fake;
                return _active;
            }
        }

        public override void _Ready()
        {
            BuildQuestTable();

            // 进入场景时可能已处于某个时段，立即派发对应任务
            if (GameManager.Instance != null && GameManager.Instance.Time != null)
            {
                TimePeriod current = GameManager.Instance.Time.CurrentPeriod;
                StartQuestForPeriod(current);
            }
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Subscribe<ErrandChangedEvent>(OnErrandChanged);
            EventBus.Subscribe<FakeQuestRequestedEvent>(OnFakeQuestRequested);
            EventBus.Subscribe<FakeQuestFinishedEvent>(OnFakeQuestFinished);
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<GameLoadedEvent>(OnGameLoaded);
            EventBus.Subscribe<SleptEvent>(OnSlept);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Unsubscribe<ErrandChangedEvent>(OnErrandChanged);
            EventBus.Unsubscribe<FakeQuestRequestedEvent>(OnFakeQuestRequested);
            EventBus.Unsubscribe<FakeQuestFinishedEvent>(OnFakeQuestFinished);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<GameLoadedEvent>(OnGameLoaded);
            EventBus.Unsubscribe<SleptEvent>(OnSlept);
        }

        /// <summary>
        /// 读档后按当前时段重算任务槽并重播（试玩缺陷 6）。
        /// 判定：源仓也只把跑腿写进 SaveData（ActiveQuests/CompletedQuests），日程任务本就由
        /// 时段推导、不入档——这是同构设计，不新增任务存档字段。真正的问题是读档不刷新面板：
        /// 若读档前的时段未变，TimePeriodChanged 不会触发，面板会残留「XX 已完成」提示或
        /// 读档前的旧目标。此处只做面板/文案层的重算重播，空时段则清面板。
        /// </summary>
        private void OnGameLoaded(GameLoadedEvent e)
        {
            _fake = null; // 臆想任务不入档，读档后不得残留

            TimeManager? clock = GameManager.Instance?.Time;
            if (clock == null)
            {
                PublishDisplayed();
                return;
            }

            // 跑腿由 ErrandManager 走 ApplySave→ErrandChangedEvent 还原（在 GameLoadedEvent 之前），
            // 已占槽时不抢显示，只重播它自己。
            if (_errand != null)
            {
                PublishDisplayed();
                return;
            }

            _active = null;
            StartQuestForPeriod(clock.CurrentPeriod);
            if (_active == null)
                EventBus.Publish(new QuestClearedEvent(completed: false));
        }

        /// <summary>
        /// 进入 Playing（新开局/继续）时补发当前任务槽。
        /// 场景搭建顺序上 QuestManager._Ready 先于 HUD 构建，首发 QuestStartedEvent 没有订阅者；
        /// 不补发的话新开局左上任务框要等下一个时段切换才出字（试玩缺陷 3）。
        /// </summary>
        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Playing)
                PublishDisplayed();
        }

        /// <summary>把任务槽当前那条重新广播一次；空槽发清除。</summary>
        private void PublishDisplayed()
        {
            if (_errand != null)
            {
                EventBus.Publish(new QuestStartedEvent(_errand.Title, _errand.Description,
                    _errand.TargetName, isFake: false));
                return;
            }

            if (_fake != null)
            {
                EventBus.Publish(new QuestStartedEvent(_fake.Title, _fake.Description,
                    _fake.TargetName, isFake: true));
                return;
            }

            if (_active != null)
            {
                _progressTimer = 0f;
                EventBus.Publish(new QuestStartedEvent(_active.Title, _active.Description,
                    _active.TargetName, isFake: false));
                return;
            }

            EventBus.Publish(new QuestClearedEvent(completed: false));
        }

        private void BuildQuestTable()
        {
            _questsByPeriod.Clear();
            _weekendQuests.Clear();

            // 文案口径：这是「今天该干什么」的一句提示，不是任务系统。
            // 不写「任务目标/抵达/结算/交互」这类词，也不写没有计数器的 (0/1)。
            // 导航审查 2026-12-29 阶段 6：描述的到达条件与真实判定对齐——日程任务完成在
            // 门口/入口 2.5m（教室门在一号楼 1F 室内，阶段 5 起还要求进楼同层），
            // 不再写「到教室坐下、把书翻开」这类到门口完成不了的动作。
            AddQuest(TimePeriod.Dawn, "起床", "洗漱后到楼下集合",
                "宿舍门口", _dormitoryDoor, _reachRadius);
            AddQuest(TimePeriod.MorningExercise, "早操", "去操场，跟班里的队伍站好",
                "操场跑道", _trackCenter, _exerciseRadius);
            AddQuest(TimePeriod.MorningStudy, "早自习", "进教学楼，到一楼教室门口",
                "教室门口", _classroomDoor, _reachRadius);
            // 这些时段提示的真实判据是走到入口，不声称已经吃过饭/洗完澡/上完课；
            // 具体生活操作由食堂、水房、洗衣与床铺各自的交互结算。
            AddQuest(TimePeriod.Breakfast, "早饭", "到食堂；要打饭就在窗口排队",
                "食堂门口", _canteenDoor, _reachRadius);
            AddQuest(TimePeriod.Lunch, "午饭", "到食堂；要打饭就在窗口排队",
                "食堂门口", _canteenDoor, _reachRadius);
            AddQuest(TimePeriod.NoonBreak, "午休", "回宿舍躺一会儿；要睡就上床",
                "宿舍门口", _dormitoryDoor, _reachRadius);
            AddQuest(TimePeriod.MorningClass, "上午的课", "进教学楼，到一楼教室门口",
                "教室门口", _classroomDoor, _reachRadius);
            AddQuest(TimePeriod.AfternoonClass, "下午的课", "进教学楼，到一楼教室门口",
                "教室门口", _classroomDoor, _reachRadius);
            AddQuest(TimePeriod.EveningStudy, "晚自习", "进教学楼，到一楼教室门口",
                "教室门口", _classroomDoor, _reachRadius);
            AddQuest(TimePeriod.DormitoryDuty, "晚自习以后", "回宿舍；洗澡、洗漱、洗衣各找各的地方",
                "宿舍门口", _dormitoryDoor, _reachRadius);

            Node3D? bed = SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? bedAnchor)
                ? bedAnchor : null;
            AddQuest(TimePeriod.DormStudy, "睡前", "回 203；23:30 熄灯后按 E 上床",
                "203 床位", bed, _reachRadius, autoCompleteOnReach: false, completeOnSlept: true);
            AddQuest(TimePeriod.LightsOut, "熄灯", "在 203 床边按 E 上床睡觉",
                "203 床位", bed, _reachRadius, autoCompleteOnReach: false, completeOnSlept: true);

            // 周六全天照常课程，下午课程时段的任务标注为周测（F-0005 AC：周六含周测类任务）。
            // 阶段 6：目标名从「教学楼门口」改为「教室门口」——节点一直是 1F 教室门（室内），
            // 旧名与真实目标点、与描述「去教室」都对不上。
            AddWeekendQuest(Weekday.Saturday, TimePeriod.AfternoonClass, "周测",
                "进教学楼，到一楼教室门口；周六下午的周测", "教室门口", _classroomDoor, _reachRadius);

            // 周日下午为半休日（时段映射为自由活动）：不派课程类任务，改派自由探索目标。
            // 阶段 6：描述只保留与目标点（操场跑道）一致的去向，不再提「或者回宿舍躺着」
            // 这个没有目标点、也和距离行/罗盘指向矛盾的备选项。
            AddWeekendQuest(Weekday.Sunday, TimePeriod.FreeTime, "周日下午",
                "半休；去操场走走、透透气", "操场跑道", _trackCenter, _exerciseRadius);
        }

        private void AddQuest(TimePeriod period, string title, string description,
            string targetName, Node3D? target, float radius,
            bool autoCompleteOnReach = true, bool completeOnSlept = false)
        {
            if (target == null && !completeOnSlept)
            {
                GD.Print($"[Quest] 时段 {period} 的任务未配置目标点，已跳过");
                return;
            }

            _questsByPeriod[period] = new QuestDef
            {
                Title = title,
                Description = description,
                TargetName = targetName,
                Target = target,
                Radius = radius,
                AutoCompleteOnReach = autoCompleteOnReach,
                CompleteOnSlept = completeOnSlept,
            };
        }

        private void AddWeekendQuest(Weekday weekday, TimePeriod period, string title,
            string description, string targetName, Node3D? target, float radius)
        {
            if (target == null)
            {
                GD.Print($"[Quest] 周末任务 {weekday} {period} 的目标点未配置，已跳过");
                return;
            }

            _weekendQuests.Add(new QuestDef
            {
                Title = title,
                Description = description,
                TargetName = targetName,
                Target = target,
                Radius = radius,
                Period = period,
                Weekday = weekday
            });
        }

        /// <summary>
        /// 假任务上台（F-0009）。跑腿占槽时直接无视——玩家正看着真目标，
        /// 此时塞一条假任务反而暴露系统；等下一轮触发就是。
        /// </summary>
        private void OnFakeQuestRequested(FakeQuestRequestedEvent e)
        {
            if (_errand != null)
                return;

            _fake = new QuestDef
            {
                Title = e.Title,
                Description = e.Description,
                TargetName = "???",
                Target = null,          // 假任务没有真目标：_Process 的 Target 空跳守卫已覆盖
                Radius = 0f,
                AutoCompleteOnReach = false,
            };
            EventBus.Publish(new QuestStartedEvent(e.Title, e.Description, "???", isFake: true));
        }

        private void OnFakeQuestFinished(FakeQuestFinishedEvent e)
        {
            if (_fake == null)
                return;

            _fake = null;

            if (_errand != null)
                return; // 显示权在跑腿手里，等跑腿自己归还

            if (_active != null)
            {
                _progressTimer = 0f;
                EventBus.Publish(new QuestStartedEvent(_active.Title, _active.Description,
                    _active.TargetName, isFake: false));
            }
            else
            {
                EventBus.Publish(new QuestClearedEvent(completed: false));
            }
        }

        public override void _Process(double delta)
        {
            QuestDef? shown = Displayed;

            if (shown == null || !IsPlaying())
                return;

            // 跑腿的锚点是运行期登记的，可能查不到（NPC 未生成/取物点没建）；
            // 这时只显示文字，不发距离——指不到地方的箭头比没有箭头更坏。
            // 床锚点由场景后段 DormBed 注册，允许在首帧之后补接。
            if (shown.Target == null && shown.CompleteOnSlept &&
                SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? lateBed))
                shown.Target = lateBed;
            if (shown.Target == null)
                return;

            Node3D? player = ResolvePlayer();
            if (player == null)
                return;

            _progressTimer += (float)delta;
            if (_progressTimer < _progressInterval)
                return;
            _progressTimer = 0f;

            // 导航审查 2026-12-29 阶段 5（2F/室内）：
            //  • 距离改水平（XZ）距离——同层差一个脚底高差（≤0.85m），跨层不再把垂直距离算成"很近"；
            //  • FloorDelta：目标在楼上/楼下（如 1F 床正下方看 2F 的 203 床位）——距离行带提示且不淡出；
            //  • BlockedByWall：目标是 1F 教室门这类楼内目标时，站楼外隔墙不算到达（旧 3D 距离 1.8m 会自动完成）；
            //  • 到达判定要求 同层 + 未隔墙 + 水平距离 ≤ 半径。
            Vector3 playerPos = player.GlobalPosition;
            Vector3 targetPos = shown.Target.GlobalPosition;
            float distance = NavigationRules.HorizontalDistance(
                playerPos.X, playerPos.Z, targetPos.X, targetPos.Z);
            int floorDelta = NavigationRules.FloorDelta(playerPos.Y, targetPos.Y);
            bool blockedByWall = NavigationRules.BlockedByIndoorWall(
                playerPos.X, playerPos.Z, targetPos.X, targetPos.Z);
            bool withinDisplay = distance <= GameConstants.QuestDisplayRange;
            // 导航审查（2026-12-29）：同包方位角，罗盘目标刻度常驻显示（50m 外也有方向）；
            // 距离行仍按 50m 显示范围收口，不受影响。
            float bearing = NavigationRules.BearingDegrees(
                playerPos.X, playerPos.Z, targetPos.X, targetPos.Z);
            EventBus.Publish(new QuestProgressedEvent(shown.TargetName, distance, withinDisplay,
                true, bearing, floorDelta, blockedByWall));

            if (shown.AutoCompleteOnReach && shown.Radius > 0f
                && floorDelta == 0 && !blockedByWall && distance <= shown.Radius)
                CompleteQuest();
        }

        private static bool IsPlaying()
        {
            return GameManager.Instance != null &&
                   GameManager.Instance.CurrentState == GameState.Playing;
        }

        private Node3D? ResolvePlayer()
        {
            _player ??= SpawnAnchors.ResolvePlayerTransform();
            return _player;
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            // 跑腿/假任务占着任务槽时，时段任务的切换只改内部状态、不抢显示，
            // 否则"当前目标"会在玩家眼皮底下被日程任务顶掉
            bool silent = _errand != null || _fake != null;

            ClearActiveQuest(completed: false, silent: silent);
            StartQuestForPeriod(e.NewPeriod, silent: silent);
        }

        /// <summary>
        /// 跑腿占用/归还任务槽（F-0011）。ErrandManager 只发意图，显示规则集中在这里。
        /// </summary>
        private void OnErrandChanged(ErrandChangedEvent e)
        {
            if (e.Active)
            {
                // 目标名用跑腿事件带来的地点名（取物点/交付处）；空串回退标题（旧行为兼容）。
                string targetName = string.IsNullOrEmpty(e.TargetName) ? e.Title : e.TargetName;
                _errand = new QuestDef
                {
                    Title = e.Title,
                    Description = e.Description,
                    TargetName = targetName,
                    Target = e.Target,
                    Radius = 0f,
                    AutoCompleteOnReach = false
                };
                _progressTimer = 0f;
                EventBus.Publish(new QuestStartedEvent(e.Title, e.Description, targetName, isFake: false));
                return;
            }

            _errand = null;

            if (_fake != null)
            {
                // 假任务还没到期就先端回去——玩家眼中的"当前目标"没变，一切如常
                EventBus.Publish(new QuestStartedEvent(_fake.Title, _fake.Description,
                    _fake.TargetName, isFake: true));
                return;
            }

            if (_active != null)
            {
                _progressTimer = 0f;
                EventBus.Publish(new QuestStartedEvent(_active.Title, _active.Description,
                    _active.TargetName, isFake: false));
            }
            else
            {
                EventBus.Publish(new QuestClearedEvent(completed: false));
            }
        }

        private void StartQuestForPeriod(TimePeriod period, bool silent = false)
        {
            QuestDef? def = FindQuestDef(period);
            if (def == null)
                return;

            _active = def;
            _progressTimer = 0f;

            if (!silent)
                EventBus.Publish(new QuestStartedEvent(def.Title, def.Description, def.TargetName, isFake: false));
        }

        /// <summary>
        /// 选取该时段应派发的任务：先按（星期,时段）查周末覆写表，未命中回退通用表。
        /// </summary>
        private QuestDef? FindQuestDef(TimePeriod period)
        {
            GameManager? gm = GameManager.Instance;
            Weekday weekday = gm != null ? gm.CurrentWeekday : Weekday.Monday;

            for (int i = 0; i < _weekendQuests.Count; i++)
            {
                QuestDef def = _weekendQuests[i];
                if (def.Weekday == weekday && def.Period == period)
                    return def;
            }

            return _questsByPeriod.TryGetValue(period, out QuestDef? baseDef) ? baseDef : null;
        }

        private void CompleteQuest()
        {
            if (_active == null)
                return;

            string title = _active.Title;
            bool anotherQuestShown = _errand != null || _fake != null;
            ClearActiveQuest(completed: true, silent: anotherQuestShown);

            // 日程在后台完成时，跑腿/假任务仍占着显示槽。不能发 QuestCompleted
            // 把它们顶掉并自动隐藏，否则玩家会丢失当前真正要办的事。
            if (anotherQuestShown)
                PublishDisplayed();
            else
                EventBus.Publish(new QuestCompletedEvent(title));

            GameManager.Instance?.Sanity?.Restore(5f, "完成任务");
        }

        private void OnSlept(SleptEvent e)
        {
            if (_active is { CompleteOnSlept: true })
                CompleteQuest();
        }

        private void ClearActiveQuest(bool completed, bool silent = false)
        {
            if (_active == null)
                return;

            _active = null;

            if (!silent)
                EventBus.Publish(new QuestClearedEvent(completed));
        }

        /// <summary>
        /// 由外部（如剧情脚本）强制派发任务。目标为空时按位置判定。
        /// </summary>
        public void ForceQuest(string title, string description, string targetName,
            Node3D? target, float radius)
        {
            if (target == null)
                return;

            ClearActiveQuest(completed: false);
            _active = new QuestDef
            {
                Title = title,
                Description = description,
                TargetName = targetName,
                Target = target,
                Radius = radius
            };
            EventBus.Publish(new QuestStartedEvent(title, description, targetName, isFake: false));
        }
    }
}
