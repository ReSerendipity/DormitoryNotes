using System;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Player;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 背包面板（UX §4.2，P1e 第 16 批直迁）：Tab 打开并暂停游戏、鼠标解锁；
    /// 点击物品格选中，右侧显示描述与「使用/丢弃」；面板内 Q 使用选中物品；Tab 关闭恢复。
    /// 对 InventorySystem 仅调用公开命令 API，不触碰其内部状态（TechArch §12.2 ⚠️ 合规）。
    ///
    /// Godot 迁移注记：Input.GetKeyDown → _Process 物理键沿检测（SettingsPanel Esc 模式）；
    /// 源仓 RefreshSlots 里 RemoveAllListeners+AddListener 重建点击监听 → Godot 在 Bind 时
    /// 一次挂捕获索引的 Pressed（Disabled 态引擎自动挡输入，语义等价）；格位底色 →
    /// Button 的 StyleBoxFlat 四态覆写换色（源仓 Image.color 三态）；Cursor →
    /// Input.MouseMode（headless 跳过，P1b 先例）。
    /// </summary>
    public partial class InventoryPanel : Control, IFontScaleAware
    {
        private Control? _panelRoot;
        private Control? _scrim;
        private Button[] _slotButtons = Array.Empty<Button>();
        private Label[] _slotNameTexts = Array.Empty<Label>();
        private Label[] _slotCountTexts = Array.Empty<Label>();
        private TextureRect[] _slotIcons = Array.Empty<TextureRect>();
        private Label[] _slotFallbackTexts = Array.Empty<Label>();
        private TextureRect? _detailIcon;
        private Label? _descriptionText;
        private Button? _useButton;
        private Button? _dropButton;
        private Button? _closeButton;

        // 源仓 Serialized 颜色三态（[SerializeField] 默认值照搬）
        private static readonly Color SlotNormalColor = new(0.11f, 0.145f, 0.19f, 0.95f);
        private static readonly Color SlotSelectedColor = new(0.91f, 0.64f, 0.29f, 0.22f);
        private static readonly Color SlotEmptyColor = new(1f, 1f, 1f, 0.03f);

        private bool _isOpen;
        private bool _resumeOnClose;
        private int _selected = -1;
        private bool _tabWasPressed;
        private bool _qWasPressed;
        private bool _escapeWasPressed;
        private int _tabHandledFrame = -1;

        /// <summary>本帧 Esc 已由背包消费，防止暂停面板同帧恢复游戏。</summary>
        public static int LastEscapeFrame { get; private set; } = -1;

        /// <summary>供暂停面板判定「这次 Paused 是背包打开的」——两者共用同一状态值。</summary>
        public static InventoryPanel? Instance { get; private set; }

        public bool IsOpen => _isOpen;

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
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            if (Instance == this)
                Instance = null;
        }

        public void Bind(Control panelRoot, Button[] slotButtons, Label[] slotNameTexts,
            Label[] slotCountTexts, TextureRect[] slotIcons, Label[] slotFallbackTexts,
            TextureRect detailIcon, Label descriptionText, Button useButton, Button dropButton,
            Button closeButton)
        {
            _panelRoot = panelRoot;
            _scrim = panelRoot.GetParent()?.GetNodeOrNull<Control>(HudCanvasBuilder.ScrimName);
            _slotButtons = slotButtons;
            _slotNameTexts = slotNameTexts;
            _slotCountTexts = slotCountTexts;
            _slotIcons = slotIcons;
            _slotFallbackTexts = slotFallbackTexts;
            _detailIcon = detailIcon;
            _descriptionText = descriptionText;
            _useButton = useButton;
            _dropButton = dropButton;
            _closeButton = closeButton;

            // 订阅在 Bind 尾（_Ready 早于 Bind 的既证时序坑）；格位点击监听一次挂足
            // 捕获索引（源仓在 RefreshSlots 里每轮重挂的等价简化——Disabled 已挡输入）
            for (int i = 0; i < _slotButtons.Length; i++)
            {
                int captured = i;
                _slotButtons[i].Pressed += () => Select(captured);
            }
            if (_useButton != null)
                _useButton.Pressed += OnUseClicked;
            if (_dropButton != null)
                _dropButton.Pressed += OnDropClicked;
            if (_closeButton != null)
                _closeButton.Pressed += Close;
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);

            if (_panelRoot != null)
                _panelRoot.Visible = false;
            ApplyFontScaleLayout(HudTheme.FontScale);
        }

        /// <summary>字号档布局（2026-12-29）：背包窗 880×580 整体等比缩放（150% → 1320×870）。</summary>
        public void ApplyFontScaleLayout(float scale)
        {
            if (_panelRoot != null)
                FontScaleLayout.ScaleSubtree(_panelRoot, scale);
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (e is not InputEventKey key || !key.Pressed || key.Echo)
                return;

            if (key.Keycode == Key.Tab || key.PhysicalKeycode == Key.Tab)
            {
                _tabWasPressed = true;
                int frame = (int)Engine.GetProcessFrames();
                if (_tabHandledFrame != frame)
                {
                    _tabHandledFrame = frame;
                    if (_isOpen)
                        Close();
                    else if (GameManager.Instance?.CurrentState == GameState.Playing)
                        Open();
                }
                GetViewport().SetInputAsHandled();
                return;
            }

            if (_isOpen && e.IsActionPressed("ui_cancel"))
            {
                LastEscapeFrame = (int)Engine.GetProcessFrames();
                Close();
                GetViewport().SetInputAsHandled();
            }
        }

        public override void _Process(double delta)
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null || _panelRoot == null)
                return;

            bool tabPressed = Input.IsPhysicalKeyPressed(Key.Tab) || Input.IsKeyPressed(Key.Tab);
            if (tabPressed && !_tabWasPressed &&
                _tabHandledFrame != (int)Engine.GetProcessFrames())
            {
                _tabHandledFrame = (int)Engine.GetProcessFrames();
                if (_isOpen)
                    Close();
                else if (gm.CurrentState == GameState.Playing)
                    Open();
                // Dialogue/Cutscene 等状态下 Tab 无效，避免抢走状态机控制权
            }
            _tabWasPressed = tabPressed;

            // Q 限定在面板内使用；面板关闭时的 Q 留给 GDD 规划的"驱魔/交互工具"
            bool qPressed = Input.IsPhysicalKeyPressed(Key.Q);
            if (_isOpen && qPressed && !_qWasPressed && _selected >= 0)
            {
                InventorySystem.Instance?.Use(_selected);
                _selected = -1;
                RefreshSlots();
            }
            _qWasPressed = qPressed;

            bool escapePressed = Input.IsPhysicalKeyPressed(Key.Escape) || Input.IsKeyPressed(Key.Escape);
            if (_isOpen && escapePressed && !_escapeWasPressed)
            {
                LastEscapeFrame = (int)Engine.GetProcessFrames();
                Close();
            }
            _escapeWasPressed = escapePressed;
        }

        private void OnInventoryChanged(InventoryChangedEvent e)
        {
            if (_isOpen)
                RefreshSlots();
        }

        /// <summary>headless 自检入口（DialogueSystem.DebugAdvance 同款先例）：等价 Tab 开面板。</summary>
        public void DebugOpen() => Open();

        /// <summary>headless 自检入口：等价 Tab 关面板。</summary>
        public void DebugClose() => Close();

        private void Open()
        {
            GameManager? gm = GameManager.Instance;

            // 记录是否由运行态进入：调试 P 已暂停时开面板，关闭不应擅自恢复
            _resumeOnClose = gm?.CurrentState == GameState.Playing;

            // 先置 IsOpen 再切状态：状态事件是同步派发的，暂停面板要能据此让路。
            _isOpen = true;
            gm?.ChangeState(GameState.Paused);

            if (_panelRoot != null)
            {
                _panelRoot.Visible = true;
                if (_scrim != null)
                    _scrim.Visible = true;
            }
            if (DisplayServer.GetName() != "headless")
                Input.MouseMode = Input.MouseModeEnum.Visible;

            RefreshSlots();
        }

        private void Close()
        {
            _isOpen = false;
            _selected = -1;
            if (_panelRoot != null)
                _panelRoot.Visible = false;
            if (_scrim != null)
                _scrim.Visible = false;
            if (DisplayServer.GetName() != "headless")
                Input.MouseMode = Input.MouseModeEnum.Captured;

            if (_resumeOnClose && GameManager.Instance != null)
                GameManager.Instance.ChangeState(GameState.Playing);
        }

        private void RefreshSlots()
        {
            InventorySystem? inv = InventorySystem.Instance;
            int capacity = _slotButtons.Length;

            for (int i = 0; i < capacity; i++)
            {
                bool filled = inv != null && i < inv.Slots.Count && inv.Slots[i].Item != null;

                if (i < _slotButtons.Length)
                {
                    Color color = i == _selected
                        ? SlotSelectedColor
                        : filled ? SlotNormalColor : SlotEmptyColor;
                    ApplySlotStyle(_slotButtons[i], color, i == _selected);
                    _slotButtons[i].Disabled = !filled;
                }

                if (i < _slotNameTexts.Length && _slotNameTexts[i] != null)
                    _slotNameTexts[i].Text = filled ? inv!.Slots[i].Item!.DisplayName : string.Empty;

                // 图标层（F-0010 AC1/AC4）：有图显示图；有物无图回退物品名首字；空格两者都隐
                Texture2D? icon = filled ? inv!.Slots[i].Item!.Icon : null;

                if (i < _slotIcons.Length && _slotIcons[i] != null)
                {
                    _slotIcons[i].Texture = icon;
                    _slotIcons[i].Visible = icon != null;
                }

                if (i < _slotFallbackTexts.Length && _slotFallbackTexts[i] != null)
                {
                    bool fallback = filled && icon == null;
                    _slotFallbackTexts[i].Visible = fallback;
                    if (fallback)
                        _slotFallbackTexts[i].Text = FirstChar(inv!.Slots[i].Item!.DisplayName);
                }

                if (i < _slotCountTexts.Length && _slotCountTexts[i] != null)
                    _slotCountTexts[i].Text = filled && inv!.Slots[i].Count > 1
                        ? "×" + inv.Slots[i].Count
                        : string.Empty;
            }

            RefreshDetail();
        }

        /// <summary>格位三态底色 + 圆角描边（2026-12-19 UI 主题化：深海军蓝格 + 选中暖橙描边）。</summary>
        private static void ApplySlotStyle(Button slot, Color color, bool selected)
        {
            Color border = selected
                ? HudTheme.Accent
                : new Color(HudTheme.PanelBorder.R, HudTheme.PanelBorder.G, HudTheme.PanelBorder.B, 0.26f);
            var style = new StyleBoxFlat
            {
                BgColor = color,
                BorderColor = border,
                BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
                CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10,
                CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10,
                ContentMarginLeft = 0f, ContentMarginRight = 0f,
                ContentMarginTop = 0f, ContentMarginBottom = 0f,
            };
            slot.AddThemeStyleboxOverride("normal", style);
            slot.AddThemeStyleboxOverride("hover", style);
            slot.AddThemeStyleboxOverride("pressed", style);
            slot.AddThemeStyleboxOverride("disabled", style);
        }

        private void Select(int index)
        {
            _selected = index;
            RefreshSlots();
        }

        private void RefreshDetail()
        {
            InventorySystem? inv = InventorySystem.Instance;
            bool has = inv != null &&
                       _selected >= 0 &&
                       _selected < inv.Slots.Count &&
                       inv.Slots[_selected].Item != null;

            if (_descriptionText != null)
            {
                _descriptionText.Text = has
                    ? inv!.Slots[_selected].Item!.Description
                    : "点击左侧物品格查看说明\n\n物品分类\n· 消耗品：电池、食物，可使用或丢弃\n· 任务物品：推进剧情，不可丢弃\n· 证件/钥匙：开门或触发对话";
            }

            // 详情区同步图标（F-0010 AC1）；缺图留空即可（说明文本里有全名）
            if (_detailIcon != null)
            {
                Texture2D? detail = has ? inv!.Slots[_selected].Item!.Icon : null;
                _detailIcon.Texture = detail;
                _detailIcon.Visible = detail != null;
            }

            if (_useButton != null)
                _useButton.Disabled = !has;

            if (_dropButton != null)
                _dropButton.Disabled = !has;
        }

        private static string FirstChar(string name)
        {
            return string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1);
        }

        private void OnUseClicked()
        {
            if (_selected < 0)
                return;

            InventorySystem.Instance?.Use(_selected);

            // 消耗后格位可能整体前移，旧索引不可信
            _selected = -1;
            RefreshSlots();
        }

        private void OnDropClicked()
        {
            if (_selected < 0)
                return;

            InventorySystem.Instance?.Drop(_selected);
            _selected = -1;
            RefreshSlots();
        }
    }
}
