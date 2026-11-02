using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 压抑值管理器。心理层面属性，总体不可逆上升，驱动全局环境变化。
    ///
    /// Godot 迁移注记（P1a 第 4 批）：MonoBehaviour → Node；OnEnable/OnDisable（订阅/退订）
    /// → _EnterTree/_ExitTree（spike 无组件激活开关语义，树进出为最近似生命周期）；
    /// Mathf.Approximately → Mathf.IsEqualApprox；SerializeField → Export。
    /// </summary>
    public partial class PressureManager : Node
    {
        public float PressureValue => _pressureValue;
        public PressureStage CurrentStage => GetStage(_pressureValue);

        /// <summary>最近的压抑值变动记录（F-0008 AC5 验收用）。</summary>
        public PressureLog Changes => _changes;

        [Export] private float _pressureValue = 0f;
        [Export] private float _dailyBaseIncrease = GameConstants.PressureDailyBaseIncrease;

        private int _consecutiveLowSanityDays;

        // 字段初始化器即可用：不挂树直调 AddPressure 也能记账（与源仓 EditMode 直测口径一致）
        private readonly PressureLog _changes = new PressureLog();

        public override void _EnterTree()
        {
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
        }

        /// <summary>
        /// 增加压抑值。大部分情况只增不减。
        /// </summary>
        public void AddPressure(float amount, string reason)
        {
            float oldValue = _pressureValue;

            // 用 PressureCalculator 而非就地 Mathf.Clamp：范围口径只该有一处真源
            // （见 TD-0009——该计算器此前没有任何生产调用方）
            _pressureValue = PressureCalculator.ClampPressure(_pressureValue + amount);

            if (!Mathf.IsEqualApprox(oldValue, _pressureValue))
            {
                // 记实际生效增量：被上下限削掉的部分不计入，否则日志会与数值对不上账
                int day = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 0;
                _changes.Record(new PressureChange(_pressureValue - oldValue, _pressureValue,
                    reason, day));

                EventBus.Publish(new PressureValueChangedEvent(oldValue, _pressureValue));

                PressureStage oldStage = GetStage(oldValue);
                PressureStage newStage = GetStage(_pressureValue);
                if (oldStage != newStage)
                {
                    EventBus.Publish(new PressureStageChangedEvent(oldStage, newStage, _pressureValue));
                }
            }
        }

        /// <summary>
        /// 降低压抑值。仅在找到安宁之物等极少数情况下调用。
        /// </summary>
        public void ReducePressure(float amount, string reason)
        {
            AddPressure(-amount, reason);
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            // 每天自然增长
            AddPressure(_dailyBaseIncrease, "自然流逝");

            // 理智连续过低时额外增长
            if (_consecutiveLowSanityDays >= GameConstants.LowSanityConsecutiveDaysForPressurePenalty)
            {
                AddPressure(1f, "理智长期过低");
            }
        }

        /// <summary>
        /// 由 SanityManager 调用，通知理智状态以驱动恶性循环。
        /// </summary>
        public void NotifyLowSanityDay(bool isLow)
        {
            if (isLow)
                _consecutiveLowSanityDays++;
            else
                _consecutiveLowSanityDays = 0;
        }

        /// <summary>连续低理智天数（存档要记，否则读档后恶性循环从零重算）。</summary>
        public int ConsecutiveLowSanityDays => _consecutiveLowSanityDays;

        /// <summary>
        /// 读档用：把压抑值拨到存档值并恢复连续低理智计数。
        /// 走 AddPressure 差额而非直接赋值，是为了让阶段变化事件照常发出，
        /// 环境雾色、UI、理智上限压制才会随之复位。
        /// </summary>
        public void ApplySave(float value, int consecutiveLowSanityDays)
        {
            float clamped = PressureCalculator.ClampPressure(value);
            AddPressure(clamped - _pressureValue, "读档");
            _consecutiveLowSanityDays = Mathf.Max(0, consecutiveLowSanityDays);
        }

        // TD-0009 收敛：压抑分档 switch 只该有一处真源，转调 PressureCalculator.GetStage，
        // 删掉与计算器完全重复的副本（此前 CurrentStage / AddPressure 阶段判定走的是这份副本，
        // 而测试只测计算器那份 → 测试绿不代表生产路径对）。
        public static PressureStage GetStage(float value) => PressureCalculator.GetStage(value);

        /// <summary>
        /// 根据压抑值获取理智上限。
        /// </summary>
        public static float GetSanityCapForPressure(float pressureValue)
        {
            return pressureValue switch
            {
                < GameConstants.PressureNormalMax + 1   => 100f,
                < GameConstants.PressureUneaseMax + 1   => 95f,
                < GameConstants.PressureDistortionMax + 1 => 85f,
                < GameConstants.PressureCollapseMax + 1  => 70f,
                _                                    => 50f
            };
        }

        /// <summary>
        /// 根据压抑值获取理智恢复速度乘数。
        /// </summary>
        public static float GetSanityRecoveryMultiplier(float pressureValue)
        {
            return pressureValue switch
            {
                < GameConstants.PressureNormalMax + 1   => 1.0f,
                < GameConstants.PressureUneaseMax + 1   => 1.0f,
                < GameConstants.PressureDistortionMax + 1 => 0.8f,
                < GameConstants.PressureCollapseMax + 1  => 0.6f,
                _                                    => 0.4f
            };
        }
    }
}
