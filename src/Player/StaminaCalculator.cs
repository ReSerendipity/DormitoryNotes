using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// 体力结算状态机（P1b 第 8 批，自 Unity PlayerStats 抽出的纯逻辑层，
    /// 对应 P1a 的 PressureCalculator 先例）。数值口径 GameConstants，
    /// 事件发布条件与结算时点逐字对齐源仓 UpdateStamina/TryConsumeStamina/
    /// RestoreStamina/ApplySave/OnInfiniteToggled——发布条件与结算深度耦合
    /// （如无限开关硬编码 old=0 的补满广播），拆给 Node 判定反而有失真风险，
    /// 故与 PressureCalculator 的「算/发分离」不同：本类直接发布 StaminaChangedEvent。
    /// EventBus 为纯 C# 实现，xUnit 直测可订阅断言事件流（tests/StaminaCalculatorTests.cs）。
    /// Mathf.Approximately→Mathf.IsEqualApprox（P1a 适配先例）。
    /// 注：源仓无限体力开着时 TryConsumeStamina（跳跃）仍会扣——下一帧 Tick 钉回上限，
    /// 直迁保留此语义，不做「优化」。
    /// </summary>
    public class StaminaCalculator
    {
        public float Stamina => _stamina;
        public bool IsExhausted => _isExhausted;

        private float _stamina;
        private bool _isExhausted;
        private float _pendingExternalDrain;
        private bool _infiniteStamina;

        public StaminaCalculator(float initialStamina)
        {
            _stamina = initialStamina;
        }

        /// <summary>
        /// 每帧结算（对应源仓 UpdateStamina）。isRunning/isMoving 由 Node 层从
        /// PlayerController 取值传入（源仓同物体组件直读的参数化等价）。
        /// </summary>
        public void Tick(float deltaTime, bool isRunning, bool isMoving)
        {
            float oldValue = _stamina;

            // 无限体力：所有消耗与恢复一律不结算（跑步/跳跃/冰湖失温都算消耗），
            // 体力钉在上限。放在最前面，避免“跳过恢复但没跳过消耗”这类半生效。
            if (_infiniteStamina)
            {
                _pendingExternalDrain = 0f;

                if (_stamina < GameConstants.MaxStamina)
                {
                    _stamina = GameConstants.MaxStamina;
                    EventBus.Publish(new StaminaChangedEvent(oldValue, _stamina));
                }

                return;
            }

            // 外部消耗优先结算，并跳过本帧恢复，
            // 否则站在水里会因“静止恢复”倒赚体力
            if (_pendingExternalDrain > 0f)
            {
                _stamina = Mathf.Max(0f, _stamina - _pendingExternalDrain);
                _pendingExternalDrain = 0f;

                if (_stamina <= 0f)
                    _isExhausted = true;

                PublishIfChanged(oldValue);
                return;
            }

            if (isRunning && isMoving)
            {
                // 奔跑消耗
                float drainRate = _stamina < 60f
                    ? GameConstants.StaminaRunDrainLow
                    : GameConstants.StaminaRunDrain;
                _stamina -= drainRate * deltaTime;

                if (_stamina <= 0f)
                {
                    _stamina = 0f;
                    _isExhausted = true;
                }
            }
            else
            {
                // 恢复
                float recoverRate = isMoving
                    ? GameConstants.StaminaRecoverWalk
                    : GameConstants.StaminaRecoverIdle;

                // 力竭状态下恢复速度减半
                if (_isExhausted)
                    recoverRate *= 0.5f;

                _stamina += recoverRate * deltaTime;

                if (_stamina >= 15f)
                    _isExhausted = false;

                if (_stamina > GameConstants.MaxStamina)
                    _stamina = GameConstants.MaxStamina;
            }

            if (!Mathf.IsEqualApprox(oldValue, _stamina))
            {
                EventBus.Publish(new StaminaChangedEvent(oldValue, _stamina));
            }
        }

        /// <summary>
        /// 无限体力开关（对应源仓 OnInfiniteToggled）。
        /// 打开时立刻补满并清掉力竭标记：否则 HUD 与 PlayerController 的
        /// “力竭不许跑”判定会停在旧状态，开关看着像没生效。
        /// </summary>
        public void SetInfinite(bool enabled)
        {
            _infiniteStamina = enabled;

            if (!enabled)
                return;

            _pendingExternalDrain = 0f;
            _isExhausted = false;
            _stamina = GameConstants.MaxStamina;
            EventBus.Publish(new StaminaChangedEvent(0f, _stamina));
        }

        /// <summary>外部扣减请求累计（对应源仓 OnExternalDrain，环境区域走事件避免跨程序集引用）。</summary>
        public void QueueExternalDrain(float amount)
        {
            _pendingExternalDrain += amount;
        }

        /// <summary>
        /// 立即消耗体力（跳跃等爆发性动作）。体力不足时返回 false，不扣除。
        /// </summary>
        public bool TryConsume(float amount)
        {
            if (_stamina < amount)
                return false;

            float oldValue = _stamina;
            _stamina -= amount;
            EventBus.Publish(new StaminaChangedEvent(oldValue, _stamina));
            return true;
        }

        /// <summary>
        /// 立即恢复体力（食物类道具）。封顶到上限，力竭随恢复解除。
        /// </summary>
        public void Restore(float amount)
        {
            if (amount <= 0f)
                return;

            float oldValue = _stamina;
            _stamina = Mathf.Min(GameConstants.MaxStamina, _stamina + amount);

            if (_stamina >= 15f)
                _isExhausted = false;

            PublishIfChanged(oldValue);
        }

        /// <summary>
        /// 读档用：设定体力并复位力竭标记，走正常事件通路让 HUD 刷新。
        /// </summary>
        public void ApplySave(float stamina)
        {
            float oldValue = _stamina;
            _stamina = Mathf.Clamp(stamina, 0f, GameConstants.MaxStamina);
            _isExhausted = _stamina < 15f;
            _pendingExternalDrain = 0f;

            if (!Mathf.IsEqualApprox(oldValue, _stamina))
                EventBus.Publish(new StaminaChangedEvent(oldValue, _stamina));
        }

        private void PublishIfChanged(float oldValue)
        {
            if (!Mathf.IsEqualApprox(oldValue, _stamina))
                EventBus.Publish(new StaminaChangedEvent(oldValue, _stamina));
        }
    }
}
