using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 体力条与理智值显示。底部中央体力条 + 右上角理智/体力数值。
    /// Godot 迁移注记（P1e 第 12 批）：Image.Type.Filled 横向 → Fill ColorRect 按比例宽度
    /// 裁切（水平填充语义等价，Progress 样式系统属视觉美化不做）；色值逐字直译。
    /// </summary>
    public partial class StatsBar : Control
    {
        private ColorRect? _staminaFill;
        private Label? _staminaValueText;
        private Label? _sanityValueText;
        private Label? _staminaValueTextTop;
        private Label? _batteryValueText;

        // 三色档（源仓 SerializeField 默认值直译）
        private static readonly Color StaminaNormal = new(0.29f, 0.62f, 1f);
        private static readonly Color StaminaWarning = new(1f, 0.84f, 0f);
        private static readonly Color StaminaDanger = new(1f, 0.27f, 0.27f);
        private static readonly Color SanityStable = new(0.29f, 1f, 0.53f);
        private static readonly Color SanityUneasy = new(1f, 0.84f, 0f);
        private static readonly Color SanityDanger = new(1f, 0.4f, 0.27f);
        private static readonly Color BatteryDim = new(1f, 1f, 1f, 0.85f);

        private float _fillWidth = 220f;

        public override void _EnterTree()
        {
            EventBus.Subscribe<StaminaChangedEvent>(OnStaminaChanged);
            EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged);
            EventBus.Subscribe<BatteryChangedEvent>(OnBatteryChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<StaminaChangedEvent>(OnStaminaChanged);
            EventBus.Unsubscribe<SanityChangedEvent>(OnSanityChanged);
            EventBus.Unsubscribe<BatteryChangedEvent>(OnBatteryChanged);
        }

        /// <summary>建造器接线；fillWidth 为体力条总宽（布局直译 220）。</summary>
        public void Bind(ColorRect fill, Label value, Label sanity, Label staminaTop,
            Label battery, float fillWidth)
        {
            _staminaFill = fill;
            _staminaValueText = value;
            _sanityValueText = sanity;
            _staminaValueTextTop = staminaTop;
            _batteryValueText = battery;
            _fillWidth = fillWidth;
        }

        private void OnStaminaChanged(StaminaChangedEvent e)
        {
            float ratio = e.NewValue / GameConstants.MaxStamina;

            if (_staminaFill != null)
            {
                _staminaFill.Size = new Vector2(_fillWidth * ratio, _staminaFill.Size.Y);
                _staminaFill.Color = ratio switch
                {
                    > 0.3f => StaminaNormal,
                    > 0.15f => StaminaWarning,
                    _ => StaminaDanger
                };
            }

            string valueText = $"{Mathf.RoundToInt(e.NewValue)}%";
            if (_staminaValueText != null)
                _staminaValueText.Text = valueText;
            if (_staminaValueTextTop != null)
                _staminaValueTextTop.Text = valueText;
        }

        private void OnSanityChanged(SanityChangedEvent e)
        {
            if (_sanityValueText == null)
                return;

            _sanityValueText.Text = $"理智: {Mathf.RoundToInt(e.NewValue)}%";

            SanityTier tier = SanityManager.GetTier(e.NewValue);
            _sanityValueText.AddThemeColorOverride("font_color", tier switch
            {
                SanityTier.Stable => SanityStable,
                SanityTier.Uneasy => SanityUneasy,
                _ => SanityDanger
            });
        }

        private void OnBatteryChanged(BatteryChangedEvent e)
        {
            if (_batteryValueText == null)
                return;

            _batteryValueText.Text = $"手电 {Mathf.RoundToInt(e.NewValue)}%{(e.IsOn ? "" : "（关）")}";
            _batteryValueText.AddThemeColorOverride("font_color",
                e.NewValue < 20f ? SanityDanger : BatteryDim);
        }
    }
}
