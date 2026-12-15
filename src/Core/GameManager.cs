using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 全局游戏管理器。单例，管理游戏状态和系统生命周期。
    /// 全局状态。SYS-02 决策：同场景覆盖式主菜单——启动即 MainMenu 覆盖在已搭建场景之上，
    /// 不做独立场景/LoadScene（避免场景加载与 Setup 重建语义纠缠）。
    ///
    /// Godot 迁移注记（P1a 第 2 批）：MonoBehaviour → Node，状态机/日历/事件语义逐字等价。
    /// 与源仓的三处差异均属 Unity 场景管理专属，候后续批次接入、非语义变更：
    /// ① 六个子系统引用（Time/Pressure/Sanity/Violation/Punishment/Save）随各系统落地批次补齐
    ///    （源仓 CacheSystemReferences 的 GetComponentInChildren/FindObjectOfType 接线届时按 Godot 节点树重接）；
    /// ② DontDestroyOnLoad 与 Start 的 SceneSetupProbe 组件校验为 Unity 场景生命周期专属，spike 单场景不适用；
    /// ③ Unity Time.timeScale 恒 1 的防御性同步在 Godot 无对应需求（Engine.TimeScale 未被任何语义使用）。
    /// </summary>
    public partial class GameManager : Node
    {
        public static GameManager? Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public int CurrentDay { get; private set; } = 1;
        public int CurrentWeek { get; private set; } = 1;
        public Weekday CurrentWeekday { get; private set; } = Weekday.Monday;

        private PressureManager? _pressure;
        private TimeManager? _time;
        private PunishmentSystem? _punishment;
        private ViolationManager? _violation;
        private SanityManager? _sanity;
        private SaveSystem? _save;

        /// <summary>
        /// 压抑值系统引用（源仓 CacheSystemReferences 的 FindObjectOfType 快照语义）。
        /// Godot 侧注记：_Ready 先于兄弟节点入树，一次性快照会漏配，故改为
        /// 懒解析 + 缓存（首次访问时从树根递归查找）；未入树时为 null。
        /// P1a 第 6 批起六子系统引用集齐（Time/Pressure/Sanity/Violation/Punishment/Save）。
        /// </summary>
        public PressureManager? Pressure => _pressure ??= FindSystem<PressureManager>();
        public TimeManager? Time => _time ??= FindSystem<TimeManager>();
        public PunishmentSystem? Punishment => _punishment ??= FindSystem<PunishmentSystem>();
        public ViolationManager? Violation => _violation ??= FindSystem<ViolationManager>();
        public SanityManager? Sanity => _sanity ??= FindSystem<SanityManager>();
        public SaveSystem? Save => _save ??= FindSystem<SaveSystem>();

        private T? FindSystem<T>() where T : Node
        {
            if (!IsInsideTree())
                return null;
            return FindDescendantByType<T>(GetTree().Root);
        }

        private static T? FindDescendantByType<T>(Node root) where T : Node
        {
            if (root is T match)
                return match;
            foreach (var child in root.GetChildren())
                if (child is Node n && FindDescendantByType<T>(n) is T found)
                    return found;
            return null;
        }

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;

            // 移动端动态 3D 分辨率（2026-12-02）：真机正立面夜景 34 fps 的 fill 兜底。
            // 桌面/headless 里该类 _Ready 直接 SetProcess(false)，PC 基线不受影响。
            if (OS.HasFeature("mobile") && GetNodeOrNull("DynamicResolution") == null)
                AddChild(new DynamicResolution { Name = "DynamicResolution" });
        }

        public void ChangeState(GameState newState)
        {
            if (CurrentState == newState)
                return;

            GameState oldState = CurrentState;
            CurrentState = newState;
            EventBus.Publish(new GameStateChangedEvent(oldState, newState));
        }

        /// <summary>
        /// 新开局/继续：关主菜单进入可玩状态。世界已由 Setup 重建，无需额外初始化；
        /// 读档路径由调用方先 LoadAutoSlot 再调本方法。
        ///
        /// P0-04：线索/钩子/社交计数自本版起随档落盘，读档时 ApplySaveEvent 已经把
        /// 它们恢复好了——这里若照旧无条件 ResetRuntime，会把刚读进来的进度当场清空
        /// （先读档、再 StartNewGame 是主菜单「继续」与读档面板的既有顺序）。
        /// 因此读档路径必须传 <c>resetSessionState: false</c>；
        /// 新周目走 SaveSystem.StartNewRun()（ApplySaveEvent 会把三本账清空）再调用本方法，
        /// 默认 true 的行为不变。
        /// </summary>
        public void StartNewGame(bool resetSessionState = true)
        {
            if (resetSessionState)
            {
                // P7 批 3a：亲密度/可疑度内存账随开局重置（Trust 既有存档账本不受影响）
                RelationshipSystem.Instance?.ResetRuntime();
                ClueSystem.Instance?.ResetRuntime();
                PressureMilestones.Instance?.ResetRuntime();
            }

            ChangeState(GameState.Playing);
        }

        /// <summary>
        /// 回主菜单覆盖层：刻意不重置世界（SYS-02 决策），不做场景重载。
        /// </summary>
        public void ReturnToMainMenu()
        {
            ChangeState(GameState.MainMenu);
        }

        /// <summary>
        /// Esc / 调试 P 共用的暂停开关。只在 Playing/Paused 之间切换，
        /// Dialogue/Cutscene/MainMenu 下不动状态机（避免抢走对话与主菜单控制权）。
        /// </summary>
        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
                ChangeState(GameState.Paused);
            else if (CurrentState == GameState.Paused)
                ChangeState(GameState.Playing);
        }

        /// <summary>
        /// 跨天推进。学期最后一天（day 8）后不再递增并返回 false——
        /// 防止日程越界（不会出现第 9 天/第 3 周，也不会把学期外的考试/任务排出来）。
        /// 正常流程下 day 8 17:30 期末结算后结局面板会切 Cutscene 锁住时钟，此处仅为兜底。
        /// </summary>
        public bool AdvanceDay()
        {
            if (CurrentDay >= GameConstants.SemesterDays)
                return false;

            CurrentDay++;
            RefreshCalendar();
            return true;
        }

        /// <summary>读档用天数钳制：旧档（第 9 天以后）钳到学期最后一天，不静默越界。</summary>
        public static int ClampDayToSemester(int day)
        {
            if (day < 1)
                return 1;
            return day > GameConstants.SemesterDays ? GameConstants.SemesterDays : day;
        }

        /// <summary>
        /// 读档用：按存档天数还原日/星期/周次。
        /// 刻意不发 DayChangedEvent——那会被 PressureManager 当成新的一天而再涨一次压抑值。
        /// 天数钳 1..SemesterDays：越界档由 SaveSystem 明确提示后落到学期最后一天。
        /// </summary>
        public void RestoreProgress(int day)
        {
            CurrentDay = ClampDayToSemester(day);
            RefreshCalendar();
        }

        private void RefreshCalendar()
        {
            CurrentWeekday = (Weekday)((CurrentDay - 1) % GameConstants.DaysPerWeek);
            CurrentWeek = ((CurrentDay - 1) / GameConstants.DaysPerWeek) + 1;
        }

        public override void _ExitTree()
        {
            if (Instance == this)
            {
                EventBus.ClearAll();
                // Godot 迁移注记：Unity OnDestroy 后引擎会把残留引用 null 化；
                // Godot 需显式置空，否则 Instance 悬挂指向已释放的 Node，后续访问会崩。
                Instance = null;
            }
        }
    }
}
