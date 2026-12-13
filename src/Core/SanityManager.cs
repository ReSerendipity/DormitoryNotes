using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 理智值管理器。角色层面属性，随事件波动，可恢复，受压抑值压制上限。
    ///
    /// Godot 迁移注记（P1a 第 4 批）：MonoBehaviour → Node；OnEnable/OnDisable → _EnterTree/_ExitTree；
    /// Mathf.Approximately → Mathf.IsEqualApprox；SerializeField → Export。
    /// </summary>
    public partial class SanityManager : Node
    {
        public float Sanity => _sanity;
        public float MaxSanity => _maxSanity;
        public float SanityRatio => _maxSanity > 0f ? _sanity / _maxSanity : 0f;
        public SanityTier CurrentTier => GetTier(_sanity);

        [Export] private float _sanity = 100f;
        [Export] private float _maxSanity = 100f;

        private bool _wasLowSanityToday;

        public override void _EnterTree()
        {
            EventBus.Subscribe<PressureStageChangedEvent>(OnPressureStageChanged);
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<PressureStageChangedEvent>(OnPressureStageChanged);
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
        }

        /// <summary>
        /// 消耗理智。首日有下限保护（QA-SANITYFLOOR，口径见 SanityRules）：
        /// 取不到 GameManager 时按「无下限」处理，保持既有夹具与独立实例语义不变。
        /// </summary>
        public void Drain(float amount, string reason)
        {
            float oldValue = _sanity;
            int day = GameManager.Instance?.CurrentDay ?? 0;
            _sanity = SanityRules.DrainTo(_sanity, amount, day, _maxSanity);
            OnSanityChanged(oldValue);
        }

        /// <summary>
        /// 恢复理智。
        /// </summary>
        public void Restore(float amount, string reason)
        {
            float oldValue = _sanity;
            _sanity = Mathf.Min(_maxSanity, _sanity + amount);
            OnSanityChanged(oldValue);
        }

        private void OnSanityChanged(float oldValue)
        {
            EventBus.Publish(new SanityChangedEvent(oldValue, _sanity, _maxSanity));

            SanityTier oldTier = GetTier(oldValue);
            SanityTier newTier = GetTier(_sanity);
            if (oldTier != newTier)
            {
                EventBus.Publish(new SanityTierChangedEvent(oldTier, newTier));
            }

            // 检查是否进入低理智状态
            bool isLow = _sanity < GameConstants.LowSanityThreshold;
            if (isLow != _wasLowSanityToday)
            {
                _wasLowSanityToday = isLow;
                GameManager.Instance?.Pressure?.NotifyLowSanityDay(isLow);
            }
        }

        private void OnPressureStageChanged(PressureStageChangedEvent e)
        {
            // 压抑值阶段变化时更新理智上限
            float newCap = PressureManager.GetSanityCapForPressure(e.Value);
            if (!Mathf.IsEqualApprox(newCap, _maxSanity))
            {
                float oldSanity = _sanity;
                _maxSanity = newCap;
                if (_sanity > _maxSanity)
                    _sanity = _maxSanity;
                OnSanityChanged(oldSanity);
            }
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            _wasLowSanityToday = false;
        }

        /// <summary>
        /// 读档用：先按压抑值重设理智上限，再写入存档理智并走正常事件通路
        /// （臆想系统按 SanityTierChangedEvent 复位，故必须发事件而非静默赋值）。
        /// </summary>
        public void ApplySave(float sanity, float pressureValue)
        {
            float oldValue = _sanity;

            _maxSanity = PressureManager.GetSanityCapForPressure(pressureValue);
            _sanity = Mathf.Clamp(sanity, 0f, _maxSanity);
            _wasLowSanityToday = _sanity < GameConstants.LowSanityThreshold;

            OnSanityChanged(oldValue);
        }

        public static SanityTier GetTier(float sanity)
        {
            return sanity switch
            {
                >= GameConstants.SanityStableMin    => SanityTier.Stable,
                >= GameConstants.SanityUneasyMin    => SanityTier.Uneasy,
                >= GameConstants.SanityDisturbedMin => SanityTier.Disturbed,
                >= GameConstants.SanityCriticalMin  => SanityTier.Critical,
                _                                   => SanityTier.Breaking
            };
        }
    }
}
