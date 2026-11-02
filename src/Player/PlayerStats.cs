using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// 玩家属性管理。体力消耗与恢复，驱动 StaminaChangedEvent。
    ///
    /// Godot 迁移注记（P1b 第 8 批）：MonoBehaviour→Node；结算状态机在 StaminaCalculator
    /// （纯逻辑层，xUnit 直测），本类保留输入采样/事件接线/存档通路；
    /// OnEnable/OnDisable→_EnterTree/_ExitTree；Update→_Process（每帧结算语义一致）。
    /// 挂载约定：PlayerStats 是 PlayerController（CharacterBody3D 根）的子节点，
    /// 对应 Unity「同物体多组件」——GetComponent<PlayerController>() 等价为
    /// GetParent() as PlayerController；拿不到（挂错位置）时按静止处理
    /// （Unity 下 PlayerStats 从不脱离 PlayerController 单独存在，两侧行为可比）。
    /// 每帧结算收敛为公开的 TickOnce（_Process 调用同一真源），
    /// headless 自检可同步驱动而不依赖引擎帧时序（spike SelfTestDrive 同思路）。
    /// </summary>
    public partial class PlayerStats : Node
    {
        public float Stamina => _calc.Stamina;
        public float StaminaRatio => _calc.Stamina / GameConstants.MaxStamina;

        /// <summary>是否因体力耗尽而无法奔跑/跳跃。</summary>
        public bool IsExhausted => _calc.IsExhausted;

        [Export] private float _stamina = 100f;

        private StaminaCalculator _calc = null!;
        private PlayerController? _controller;

        public override void _Ready()
        {
            _calc = new StaminaCalculator(_stamina);
            _controller = GetParent() as PlayerController;
        }

        public override void _EnterTree()
        {
            // 环境区域（冰湖等）通过事件请求扣体力，避免跨程序集直接引用
            EventBus.Subscribe<ExternalStaminaDrainEvent>(OnExternalDrain);
            EventBus.Subscribe<InfiniteStaminaToggledEvent>(OnInfiniteToggled);
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<ExternalStaminaDrainEvent>(OnExternalDrain);
            EventBus.Unsubscribe<InfiniteStaminaToggledEvent>(OnInfiniteToggled);
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _Process(double delta)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
                return;

            TickOnce((float)delta);
        }

        /// <summary>
        /// 单帧体力结算（源仓 UpdateStamina 的唯一真源）。
        /// isRunning/isMoving 由 PlayerController 传入（Unity 同物体组件直读的参数化等价）。
        /// </summary>
        public void TickOnce(float deltaTime)
        {
            bool isRunning = _controller != null && _controller.IsRunning;
            bool isMoving = _controller != null && _controller.IsMoving;
            _calc.Tick(deltaTime, isRunning, isMoving);
        }

        private void OnExternalDrain(ExternalStaminaDrainEvent e)
        {
            _calc.QueueExternalDrain(e.Amount);
        }

        /// <summary>
        /// 打开时立刻补满并清掉力竭标记：否则 HUD 与 PlayerController 的
        /// “力竭不许跑”判定会停在旧状态，开关看着像没生效。
        /// </summary>
        private void OnInfiniteToggled(InfiniteStaminaToggledEvent e)
        {
            _calc.SetInfinite(e.Enabled);
        }

        // ──────────────────────────────────────────────
        // 存档（ADR-0004）
        // ──────────────────────────────────────────────

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data != null)
                e.Data.StaminaValue = _calc.Stamina;
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data != null)
                ApplySave(e.Data.StaminaValue);
        }

        /// <summary>
        /// 读档用：设定体力并复位力竭标记，走正常事件通路让 HUD 刷新。
        /// </summary>
        public void ApplySave(float stamina)
        {
            _calc.ApplySave(stamina);
        }

        /// <summary>
        /// 立即消耗体力（跳跃等爆发性动作）。体力不足时返回 false，不扣除。
        /// </summary>
        public bool TryConsumeStamina(float amount)
        {
            return _calc.TryConsume(amount);
        }

        /// <summary>
        /// 立即恢复体力（食物类道具）。封顶到上限，力竭随恢复解除。
        /// </summary>
        public void RestoreStamina(float amount)
        {
            _calc.Restore(amount);
        }
    }
}
