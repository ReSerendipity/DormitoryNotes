using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 区域注册表。全局单例，回答"玩家当前在哪栋楼第几层、是什么语义区"。
    ///
    /// 设计动机（docs/BuildingInteriors.md §4.1）：
    /// - 旧系统只靠 DormitoryZone 一个触发盒判断"在不在宿舍"，
    ///   一旦宿舍楼可进入且有楼层，判定口径要升级为"在不当层宿舍区内"。
    /// - 本类只维护状态、不做触发：区域体积自行在进入/离开时注册，
    ///   本类汇总出"当前最内层区域"并广播 AreaChangedEvent。
    /// - 存档、禁足、夜巡都订阅 AreaChangedEvent（或经 DormitoryZone 转发），
    ///   不再各持一份"我认为玩家在哪"的私有判断——避免 F-0008 那种
    ///   "半径 12m 盖不住长椅"的两处口径对不上问题。
    ///
    /// 依赖方向：只认 Core 侧的 IArea 抽象，不认 World 的实现类（§12.2）。
    /// 进出顺序、去重等规则在纯类 AreaStack 里，xUnit 穷举覆盖
    /// （tests/AreaStackTests.cs；Unity 侧 EditMode 同语义已对齐）。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：MonoBehaviour→Node；Awake/OnDestroy 的
    /// Instance 置位先例同 DutySystem/AcademicSystem（_Ready/_ExitTree）；
    /// SceneSetupProbe.HasAreaRegistry 场景探针不迁移（P1a 第 2 批注记先例）。
    /// </summary>
    public partial class AreaRegistry : Node
    {
        public static AreaRegistry? Instance { get; private set; }

        private readonly AreaStack _stack = new AreaStack();

        /// <summary>当前活动区域；玩家在楼外时栈为空，CurrentKind 返回 Outside。</summary>
        public IArea? Current => _stack.Top;

        public AreaKind CurrentKind => _stack.Top != null ? _stack.Top.Kind : AreaKind.Outside;

        /// <summary>当前楼层（0 起，0 = 1 层）；楼外为 -1。</summary>
        public int CurrentFloor => _stack.Top != null ? _stack.Top.FloorIndex : -1;

        /// <summary>当前所在建筑的可读名；楼外为「楼外」。</summary>
        public string CurrentBuildingName => _stack.Top != null ? _stack.Top.BuildingName : "楼外";

        /// <summary>当前区域数量，调试与测试用。</summary>
        public int ActiveAreaCount => _stack.Count;

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;
        }

        public override void _ExitTree()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>
        /// 区域进入回调。压顶后广播；栈顶没换人时不重复发事件。
        /// </summary>
        public void Activate(IArea area)
        {
            if (area == null)
                return;

            IArea? before = _stack.Top;
            _stack.Push(area);

            if (!ReferenceEquals(before, _stack.Top))
                PublishChanged();
        }

        /// <summary>
        /// 区域离开回调。移除后广播；若离开的本就不是当前区域且栈顶未变，不发噪声事件。
        /// </summary>
        public void Deactivate(IArea area)
        {
            if (area == null)
                return;

            IArea? before = _stack.Top;

            if (!_stack.Remove(area))
                return;

            if (!ReferenceEquals(before, _stack.Top))
                PublishChanged();
        }

        /// <summary>
        /// 当前是否在宿舍区域内（门厅/走廊/寝室/楼梯间/水房都算）。
        /// </summary>
        public bool IsInsideDormitory()
        {
            AreaKind kind = CurrentKind;

            return kind == AreaKind.DormitoryHall
                || kind == AreaKind.DormitoryCorridor
                || kind == AreaKind.DormitoryRoom
                || kind == AreaKind.DormitoryStairwell
                || kind == AreaKind.DormitoryShared;
        }

        /// <summary>
        /// 是否处于"可手动存档"的宿舍区域。存档点语义是"在自己生活的地方"，
        /// 楼内任意层都算——否则上了二楼存不了档就成了新的"回宿舍却存不了"。
        /// 若后续要把存档限定到寝室（GDD §3.6 日记/床位），改这里而非各调用点。
        /// </summary>
        public bool IsInDormitorySaveZone()
        {
            return IsInsideDormitory();
        }

        /// <summary>
        /// 当前是否在教学楼区域内（门厅/走廊/教室/楼梯间都算）。
        /// C 期教学楼 1~2F 已可步入，夜巡/禁足等系统可用此判定"玩家在不在教学楼内"。
        /// 与 IsInsideDormitory 并列：教学楼在白天是正常上课区域，仅夜间归属夜巡惩罚口径。
        /// </summary>
        public bool IsInsideTeachingBuilding()
        {
            AreaKind kind = CurrentKind;

            return kind == AreaKind.TeachingBuildingHall
                || kind == AreaKind.TeachingBuildingCorridor
                || kind == AreaKind.TeachingBuildingClassroom
                || kind == AreaKind.TeachingBuildingStairwell;
        }

        private void PublishChanged()
        {
            IArea? current = _stack.Top;
            AreaKind kind = current != null ? current.Kind : AreaKind.Outside;
            int floor = current != null ? current.FloorIndex : -1;
            string? building = current != null ? current.BuildingName : null;

            EventBus.Publish(new AreaChangedEvent(kind, floor, building));
        }
    }
}
