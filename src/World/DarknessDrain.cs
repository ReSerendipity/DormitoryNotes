using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 黑暗环境持续消耗理智；手电筒点亮时免除该消耗。
    /// 通过事件获知手电状态，不直接引用 Player 程序集。
    ///
    /// Godot 迁移注记（P2 直迁批，第 35 批）：MonoBehaviour→Node；Unity 同物体
    /// GetComponent&lt;DayNightLighting&gt; → 挂 DayNightLighting 节点下、_Ready 经父节点
    /// 解析（同物体多组件的父子等价，P1b 挂载约定先例）；Update→_Process；
    /// Time.deltaTime→delta。结算节拍抽成 Tick(delta) 单一真源，
    /// DebugTick 为 headless 自检直驱口（P1d DebugAdvance 同款先例，不旁路判定）。
    /// 判定逻辑逐字直迁。
    /// </summary>
    public partial class DarknessDrain : Node
    {
        /// <summary>黑暗程度每秒理智消耗（夜间无照明约 2-3 分钟明显下降）。</summary>
        private float _drainPerSecond = 0.45f;

        /// <summary>
        /// 黑暗判定阈值。05:30 开局（清晨洗漱）时天尚未大亮，但不会开局就掉理智；
        /// 0.75 对应约 19:30 之后才真正入夜。
        /// </summary>
        private float _darknessThreshold = 0.75f;

        private DayNightLighting? _lighting;
        private bool _flashlightOn;
        private float _accumulated;

        public override void _Ready()
        {
            _lighting = GetParent() as DayNightLighting;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<BatteryChangedEvent>(OnBatteryChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<BatteryChangedEvent>(OnBatteryChanged);
        }

        private void OnBatteryChanged(BatteryChangedEvent e)
        {
            _flashlightOn = e.IsOn;
        }

        public override void _Process(double delta)
        {
            Tick((float)delta);
        }

        /// <summary>headless 自检直驱：与 _Process 共用同一真源（不旁路任何判定）。</summary>
        public void DebugTick(float delta)
        {
            Tick(delta);
        }

        private void Tick(float delta)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
                return;

            if (_lighting == null || _flashlightOn)
                return;

            float darkness = _lighting.GetDarknessFactor();
            if (darkness < _darknessThreshold)
                return;

            // 有顶有灯的室内不算"暴露在黑暗里"：惩罚的来源是无遮无拦，
            // 而不是钟表上的时间。楼能进之后若不判这条，玩家在自己宿舍走廊走路都在掉理智。
            if (IsShelteredInside())
            {
                _accumulated = 0f;   // 不攒进度，出楼后再从零开始
                return;
            }

            // 以 5 秒为节拍批量结算，避免每帧发布理智事件刷 UI
            _accumulated += delta;
            if (_accumulated < 5f)
                return;

            float drain = _drainPerSecond * _accumulated * darkness;
            _accumulated = 0f;

            GameManager.Instance.Sanity?.Drain(drain, "黑暗环境");
        }

        /// <summary>
        /// 是否处在任一建筑的室内区域（AreaRegistry 认定的非 Outside 语义区）。
        /// AreaRegistry 不在（旧场景未重跑搭建）时返回 false，保持改造前的旧行为。
        /// </summary>
        private static bool IsShelteredInside()
        {
            AreaRegistry? registry = AreaRegistry.Instance;
            return registry != null && registry.CurrentKind != AreaKind.Outside;
        }
    }
}
