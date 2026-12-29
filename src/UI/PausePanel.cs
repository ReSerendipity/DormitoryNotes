using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 暂停面板（SYS-02 决策②，P1e 第 18 批直迁）：Esc 打开 ⇔ CurrentState=Paused；
    /// 游戏内时间/玩家输入由现有系统各自响应 Paused 自行让路，本面板不碰时间缩放、
    /// 不改其它系统的处理顺序。回主菜单只切 MainMenu 覆盖层，不重置世界。
    ///
    /// Godot 迁移注记：Input.GetKeyDown(Escape) → 事件路径（_UnhandledInput 的 ui_cancel）
    /// 与 _Process 物理键沿检测并行（注入/转发输入可能只带 keycode，物理轮询会漏）；
    /// Time.frameCount → Engine.GetProcessFrames()；MonoBehaviour→Control；
    /// Awake/OnEnable 订阅 → Bind 尾 + _ExitTree 退订（既证时序坑）；
    /// Cursor → Input.MouseMode（headless 无法观测，另以 CursorReleased 暴露同一决策）。
    /// </summary>
    public partial class PausePanel : Control, IFontScaleAware
    {
        private Control? _panelRoot;
        private Button? _resumeButton;
        private Button? _saveButton;
        private Button? _loadButton;
        private Button? _settingsButton;
        private Button? _mainMenuButton;

        // 覆盖层（SYS-02b，建造期接线——源仓 WireOverlayPanels 等价）
        private SavePanel? _savePanel;
        private SettingsPanel? _settingsPanel;

        private bool _isOpen;
        private bool _escapeWasPressed;

        public bool IsOpen => _isOpen;

        /// <summary>
        /// 光标释放语义位：与 Input.MouseMode 的赋值同源（ShowPanel 置 true / HidePanel 重捕获置 false）。
        /// headless 的 DisplayServer 恒返回 VISIBLE 且忽略赋值（实测：set CAPTURED 后读回仍为 0），
        /// 故输入层断言只能观测本决策位；GUI 侧由 OS 输入探针实测 Input.MouseMode 佐证。
        /// </summary>
        public bool CursorReleased { get; private set; }

        public void Bind(Control panelRoot, Button resume, Button save, Button load,
            Button settings, Button mainMenu, SavePanel savePanel, SettingsPanel settingsPanel)
        {
            _panelRoot = panelRoot;
            _resumeButton = resume;
            _saveButton = save;
            _loadButton = load;
            _settingsButton = settings;
            _mainMenuButton = mainMenu;
            _savePanel = savePanel;
            _settingsPanel = settingsPanel;

            // 订阅在 Bind 尾（_Ready 早于 Bind 的既证时序坑）
            if (_resumeButton != null)
                _resumeButton.Pressed += OnResumeClicked;
            if (_saveButton != null)
                _saveButton.Pressed += OnSaveClicked;
            if (_loadButton != null)
                _loadButton.Pressed += OnLoadClicked;
            if (_settingsButton != null)
                _settingsButton.Pressed += OnSettingsClicked;
            if (_mainMenuButton != null)
                _mainMenuButton.Pressed += OnMainMenuClicked;
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);

            if (_panelRoot != null)
                _panelRoot.Visible = false;

            // 源仓 Start 的「启动即 Paused 时 Show」直译（建造期等价）
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
                ShowPanel();
            ApplyFontScaleLayout(HudTheme.FontScale);
        }

        /// <summary>
        /// 字号档布局（2026-12-29 UI 审查 P1）：暂停标题 46pt 在 125%/150% 下会压到第一颗按钮
        /// （「继续游戏」顶缘固定在偏移 130）——按档位把标题上移并同步放大其行框。
        /// 100% 档与原坐标一致。
        /// </summary>
        public void ApplyFontScaleLayout(float scale)
        {
            float s = Mathf.Max(1f, scale);
            if (_panelRoot == null)
                return;

            if (_panelRoot.GetNodeOrNull<Control>("Title") is Control title)
            {
                float offsetY = 180f + 80f * (s - 1f);
                float half = 32f * s;
                title.OffsetTop = -offsetY - half;
                title.OffsetBottom = -offsetY + half;
            }
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        public override void _Process(double delta)
        {
            bool pressed = Input.IsPhysicalKeyPressed(Key.Escape);
            if (pressed && !_escapeWasPressed)
                TryTogglePause();
            _escapeWasPressed = pressed;
        }

        /// <summary>
        /// 事件路径（与 _Process 物理键轮询并行、同帧去重）：注入/转发类输入可能只带
        /// keycode（如 PostMessage 无扫描码）而 physical_keycode 不可靠，物理轮询会漏掉；
        /// 源仓 Input.GetKeyDown 是事件语义，这里补上 action 事件路径。
        /// </summary>
        public override void _UnhandledInput(InputEvent e)
        {
            // Android 返回键不保证映射进 ui_cancel：Key.Back 也要走同一条暂停开关。
            // 只在这里处理一次，MobileControls 不再重复监听通知，避免一次返回被 toggle 两次。
            bool isBack = e is InputEventKey back && back.Pressed && !back.Echo &&
                          (back.Keycode == Key.Back || back.PhysicalKeycode == Key.Back);
            if (!e.IsActionPressed("ui_cancel") && !isBack)
                return;
            if (e is InputEventKey key && key.Echo)
                return;
            if (!TryTogglePause())
                return;
            _escapeWasPressed = true; // 同一帧的物理轮询不再重复触发
            GetViewport().SetInputAsHandled();
        }

        private bool TryTogglePause()
        {
            // 地图/任务/操作说明用自己的键开关；Esc 不越过它们开暂停。
            if (OtherModalOpen())
                return false;
            // 存读档/设置覆盖层打开时 Esc 归它们消费：同一帧不得再把玩家放回运行态。
            if (SavePanel.Instance != null && SavePanel.Instance.IsOpen)
                return false;
            if (SettingsPanel.Instance != null && SettingsPanel.Instance.IsOpen)
                return false;
            if (SavePanel.LastEscapeFrame == (int)Engine.GetProcessFrames() ||
                SettingsPanel.LastEscapeFrame == (int)Engine.GetProcessFrames() ||
                InfoOverlayPanel.LastEscapeFrame == (int)Engine.GetProcessFrames() ||
                InventoryPanel.LastEscapeFrame == (int)Engine.GetProcessFrames())
                return false;

            GameManager? gm = GameManager.Instance;
            if (gm == null)
                return false;

            if (gm.CurrentState == GameState.Playing)
            {
                gm.ChangeState(GameState.Paused);
                return true;
            }
            if (gm.CurrentState == GameState.Paused)
            {
                // 背包自己用 Tab 开关并复用 Paused；Esc 不能越过它把玩家放回运行态。
                if (InventoryPanel.Instance != null && InventoryPanel.Instance.IsOpen)
                    return false;
                gm.ChangeState(GameState.Playing);
                return true;
            }
            return false;
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (!GameFlowRules.PausePanelVisible(e.NewState))
            {
                HidePanel();
                return;
            }

            // 背包打开时同样处于 Paused，但它有自己的一套面板与光标逻辑，不叠暂停菜单。
            if (InventoryPanel.Instance != null && InventoryPanel.Instance.IsOpen)
                return;
            if (OtherModalOpen())
                return;

            ShowPanel();
        }

        private static bool OtherModalOpen() =>
            (SettingsPanel.Instance?.IsOpen ?? false) ||
            (MapPanel.Instance?.IsOpen ?? false) ||
            (QuestLogPanel.Instance?.IsOpen ?? false) ||
            (HelpPanel.Instance?.IsOpen ?? false);

        // 名字走 ShowPanel/HidePanel（QuestPanel.HidePanel 先例）：源仓 Show/Hide 与
        // Godot CanvasItem 内建重名（CS0108 遮蔽），改名保住显式控制
        private void ShowPanel()
        {
            if (_panelRoot == null)
                return;

            _isOpen = true;
            _panelRoot.Visible = true;
            // 暂停必须解除捕获：捕获态下指针事件落在窗口中心，按钮永远命中不到。
            // headless 下赋值无副作用（无显示服务器），保留可让输入层断言验证该语义。
            CursorReleased = true;
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }

        private void HidePanel()
        {
            if (!_isOpen)
                return;

            _isOpen = false;
            if (_panelRoot != null)
                _panelRoot.Visible = false;

            // 暂停收起时一并关掉它拉起的覆盖层（读档成功/状态切换路径）。
            _savePanel?.Close();
            _settingsPanel?.Close();

            if (GameManager.Instance != null &&
                GameFlowRules.PlayerInputEnabled(GameManager.Instance.CurrentState))
            {
                CursorReleased = false;
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }

        private void OnResumeClicked()
        {
            GameManager.Instance?.ChangeState(GameState.Playing);
        }

        private void OnSaveClicked()
        {
            // 暂停面板可存：真实可否写档仍由 SaveSystem.CanManualSave()（仅宿舍）裁决。
            _savePanel?.Open(allowSave: true);
        }

        private void OnLoadClicked()
        {
            // 暂停面板「读档」只读；要写档走上面的「保存」入口。
            _savePanel?.Open(allowSave: false);
        }

        private void OnSettingsClicked()
        {
            _settingsPanel?.Open();
        }

        private void OnMainMenuClicked()
        {
            GameManager.Instance?.ReturnToMainMenu();
        }
    }
}
