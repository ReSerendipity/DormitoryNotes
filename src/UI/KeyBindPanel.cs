using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// CTL-04 改键面板（2026-12-13）：动作行 + 当前键按钮 + 按键捕获 + 冲突提示 +
    /// 恢复默认。只改键盘主键（手柄路径保持默认），成功后立刻重写 InputMap 并写
    /// <c>user://ui_settings.cfg</c> 的 keybindings 段（headless 不落盘）。
    ///
    /// 与 SettingsPanel 的关系：作为设置页的二级模态由「改键」按钮打开；
    /// 打开期间 SettingsPanel 不响应 Esc，Esc 先取消捕获、再关本面板。
    /// </summary>
    public partial class KeyBindPanel : Control, IFontScaleAware
    {
        private Control? _root;
        private Control? _scrim;
        private Label? _status;
        private Button? _closeButton;
        private Button? _resetButton;
        private readonly Dictionary<string, Button> _rows = new();

        private string? _capturing;
        private bool _isOpen;

        public static KeyBindPanel? Instance { get; private set; }

        public bool IsOpen => _isOpen;
        public bool IsCapturing => _capturing != null;

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;

            if (_root != null)
                _root.Visible = false;
        }

        public override void _ExitTree()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>建造器接线（与 SettingsPanel.Bind 同款：信号在 Bind 尾订阅）。</summary>
        public void Bind(Control root, Button close, Button reset, Label status,
            IReadOnlyDictionary<string, Button> rows)
        {
            _root = root;
            _scrim = root.GetParent()?.GetNodeOrNull<Control>(HudCanvasBuilder.ScrimName);
            _closeButton = close;
            _resetButton = reset;
            _status = status;

            _rows.Clear();
            foreach (KeyValuePair<string, Button> pair in rows)
            {
                string action = pair.Key;
                Button button = pair.Value;
                _rows[action] = button;
                button.Pressed += () => BeginCapture(action);
            }

            if (_closeButton != null)
                _closeButton.Pressed += Close;
            if (_resetButton != null)
                _resetButton.Pressed += OnResetPressed;

            RefreshRows();
            ApplyFontScaleLayout(HudTheme.FontScale);
        }

        public void Open()
        {
            if (_root == null)
                return;

            _isOpen = true;
            _capturing = null;
            _root.Visible = true;
            if (_scrim != null)
                _scrim.Visible = true;
            SetStatus("点动作行后按新键；Esc 取消", new Color(0.78f, 0.80f, 0.84f));
            RefreshRows();
        }

        public void Close()
        {
            if (!_isOpen)
                return;

            _isOpen = false;
            _capturing = null;
            if (_root != null)
                _root.Visible = false;
            if (_scrim != null)
                _scrim.Visible = false;
        }

        /// <summary>字号档布局（2026-12-29）：未改键窗 760×640 整体等比缩放（150% → 1140×960），
        /// 10 行动作行距与按钮高度随字号放大，不再 40px 行距挤 30pt 文字。</summary>
        public void ApplyFontScaleLayout(float scale)
        {
            if (_root != null)
                FontScaleLayout.ScaleSubtree(_root, scale);
        }

        /// <summary>开始捕获某个动作的新键（面板按钮与自检共用）。</summary>
        public void BeginCapture(string action)
        {
            if (!KeyBindingRules.IsRebindable(action))
                return;

            _capturing = action;
            SetStatus($"「{KeyBindingRules.ActionLabel(action)}」：按下新键…（Esc 取消）",
                new Color(0.95f, 0.78f, 0.42f));
            RefreshRows();
        }

        /// <summary>自检直驱：等价于点行→按键的完整裁决/落盘路径（不含捕获态）。</summary>
        public bool DebugRebind(string action, Key key)
        {
            return ApplyKey(action, key);
        }

        public override void _Input(InputEvent e)
        {
            if (!_isOpen)
                return;

            if (e is not InputEventKey keyEvent || !keyEvent.Pressed || keyEvent.Echo)
                return;

            if (_capturing == null)
            {
                if (keyEvent.PhysicalKeycode == Key.Escape || keyEvent.Keycode == Key.Escape)
                {
                    Close();
                    GetViewport().SetInputAsHandled();
                }
                return;
            }

            Key pressed = keyEvent.PhysicalKeycode != Key.None
                ? keyEvent.PhysicalKeycode
                : keyEvent.Keycode;

            if (pressed == Key.Escape)
            {
                _capturing = null;
                SetStatus("已取消，键位未改", new Color(0.78f, 0.80f, 0.84f));
                RefreshRows();
                GetViewport().SetInputAsHandled();
                return;
            }

            ApplyKey(_capturing, pressed);
            GetViewport().SetInputAsHandled();
        }

        private bool ApplyKey(string action, Key key)
        {
            string label = KeyBindingRules.ActionLabel(action);

            if (!KeyBindingRules.TrySet(action, key, out string? conflict))
            {
                if (conflict != null)
                {
                    SetStatus($"冲突：「{KeyBindingRules.Describe(key)}」已被「" +
                              $"{KeyBindingRules.ActionLabel(conflict)}」使用，请换一个键",
                        new Color(0.95f, 0.45f, 0.42f));
                }
                else if (key == Key.Escape)
                {
                    SetStatus("Esc 保留给菜单，不能绑定", new Color(0.95f, 0.45f, 0.42f));
                }
                else
                {
                    SetStatus("这个键不能绑定，请换字母/数字/方向键", new Color(0.95f, 0.45f, 0.42f));
                }

                RefreshRows();
                return false;
            }

            InputActions.ApplyKeyBindings(KeyBindingRules.Snapshot());
            if (DisplayServer.GetName() != "headless")
                UiSettings.SaveKeyBindings();

            _capturing = null;
            SetStatus($"「{label}」→ {KeyBindingRules.Describe(key)}（已保存）",
                new Color(0.62f, 0.86f, 0.62f));
            RefreshRows();
            return true;
        }

        private void OnResetPressed()
        {
            KeyBindingRules.ResetDefaults();
            InputActions.ApplyKeyBindings(KeyBindingRules.Snapshot());
            if (DisplayServer.GetName() != "headless")
                UiSettings.SaveKeyBindings();

            _capturing = null;
            SetStatus("已恢复默认键位（已保存）", new Color(0.62f, 0.86f, 0.62f));
            RefreshRows();
        }

        private void RefreshRows()
        {
            foreach (KeyValuePair<string, Button> pair in _rows)
            {
                Key key = KeyBindingRules.Get(pair.Key);
                pair.Value.Text = _capturing == pair.Key
                    ? "按新键…"
                    : KeyBindingRules.Describe(key);
                PanelFactory.SetSelected(pair.Value, _capturing == pair.Key);
            }
        }

        private void SetStatus(string text, Color color)
        {
            if (_status == null)
                return;

            _status.Text = text;
            _status.AddThemeColorOverride("font_color", color);
        }
    }
}
