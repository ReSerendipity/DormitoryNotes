using System;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 存读档面板（SYS-02b）：自动槽只读展示 + 手动槽 3 格（存/读/覆盖二次确认）。
    /// 入口＝主菜单「读档」（只读）与暂停面板「保存/读档」；状态机不因本面板切换，
    /// 只有读档成功后由本面板显式 StartNewGame 进 Playing。
    /// 存档零改动：只调 SaveSystem 现有 public API（Has/Describe/SaveToManualSlot/LoadManualSlot），
    /// 「仅宿舍可手动存档」仍由 SaveSystem.CanManualSave() 裁决，失败走 NoticeEvent。
    ///
    /// Godot 迁移注记（P1e 第 14 批）：MonoBehaviour→Control；Update 的 Esc →
    /// _Process+沿检测；Time.frameCount → Engine.GetProcessFrames()；确认卡复用
    /// PanelFactory.MakeConfirmCard（源仓 MainMenu/SavePanel 两处同款统一）。
    /// 布局直译（源仓 CreateSavePanel 段）：Box 1200×760 黑 96%；标题 40pt (0,300)；
    /// 自动槽 20pt (0,225)；提示 14pt (0,185)；3 槽行 19pt (-50, 120-100i)+存入/读取
    /// 140×44 (360/520)；关闭 (0,-300)。
    /// </summary>
    public partial class SavePanel : Control, IFontScaleAware
    {
        private Control? _panelRoot;
        private Control? _scrim;
        private Label? _autoSlotText;
        private readonly Label?[] _slotTexts = new Label?[3];
        private readonly Button?[] _saveButtons = new Button?[3];
        private readonly Button?[] _loadButtons = new Button?[3];
        private Label? _hintText;
        private Button? _closeButton;

        private Control? _confirmRoot;
        private Label? _confirmText;
        private Button? _confirmYesButton;
        private Button? _confirmNoButton;

        private bool _isOpen;
        private bool _allowSave;
        private Action? _pendingConfirm;
        private bool _escapeWasPressed;

        /// <summary>供暂停面板判定「Esc 是否已被本面板消费」，避免同一帧把玩家放回运行态。</summary>
        public static int LastEscapeFrame { get; private set; } = -1;

        public static SavePanel? Instance { get; private set; }

        public bool IsOpen => _isOpen;

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;

            if (_panelRoot != null)
                _panelRoot.Visible = false;
            if (_confirmRoot != null)
                _confirmRoot.Visible = false;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<SaveCompletedEvent>(OnSaveCompleted);
            EventBus.Subscribe<GameLoadedEvent>(OnGameLoaded);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<SaveCompletedEvent>(OnSaveCompleted);
            EventBus.Unsubscribe<GameLoadedEvent>(OnGameLoaded);

            if (Instance == this)
                Instance = null;
        }

        public void Bind(Control panelRoot, Label autoSlot, Label?[] slotTexts,
            Button?[] saveButtons, Button?[] loadButtons, Label hint, Button close,
            Control confirmRoot, Label confirmText, Button confirmYes, Button confirmNo)
        {
            _panelRoot = panelRoot;
            _scrim = panelRoot.GetParent()?.GetNodeOrNull<Control>(HudCanvasBuilder.ScrimName);
            _autoSlotText = autoSlot;
            _hintText = hint;
            _closeButton = close;
            _confirmRoot = confirmRoot;
            _confirmText = confirmText;
            _confirmYesButton = confirmYes;
            _confirmNoButton = confirmNo;
            for (int i = 0; i < _slotTexts.Length; i++)
                _slotTexts[i] = i < slotTexts.Length ? slotTexts[i] : null;
            for (int i = 0; i < _saveButtons.Length; i++)
                _saveButtons[i] = i < saveButtons.Length ? saveButtons[i] : null;
            for (int i = 0; i < _loadButtons.Length; i++)
                _loadButtons[i] = i < loadButtons.Length ? loadButtons[i] : null;

            // 信号订阅在 Bind 尾：Godot _Ready 早于 Bind（SettingsPanel 同款时序坑）
            if (_closeButton != null)
                _closeButton.Pressed += Close;
            if (_confirmYesButton != null)
                _confirmYesButton.Pressed += OnConfirmYes;
            if (_confirmNoButton != null)
                _confirmNoButton.Pressed += OnConfirmNo;

            for (int i = 0; i < _saveButtons.Length; i++)
            {
                int slot = i + 1;
                if (_saveButtons[i] != null)
                    _saveButtons[i]!.Pressed += () => OnSaveClicked(slot);
            }

            for (int i = 0; i < _loadButtons.Length; i++)
            {
                int slot = i + 1;
                if (_loadButtons[i] != null)
                    _loadButtons[i]!.Pressed += () => OnLoadClicked(slot);
            }

            ApplyFontScaleLayout(HudTheme.FontScale);
        }

        public override void _Process(double delta)
        {
            if (!_isOpen)
                return;

            bool pressed = Input.IsPhysicalKeyPressed(Key.Escape);
            if (pressed && !_escapeWasPressed)
            {
                LastEscapeFrame = (int)Engine.GetProcessFrames();

                if (_confirmRoot != null && _confirmRoot.Visible)
                {
                    HideConfirm();
                    _escapeWasPressed = pressed;
                    return;
                }

                Close();
            }
            _escapeWasPressed = pressed;
        }

        /// <summary>
        /// 打开面板。allowSave=false 时只读（主菜单「读档」）；true 时显示存入口，
        /// 但仍由 SaveSystem.CanManualSave() 决定玩家此刻能不能真的写档。
        /// </summary>
        public void Open(bool allowSave)
        {
            if (_panelRoot == null)
                return;

            _isOpen = true;
            _allowSave = allowSave;
            _panelRoot.Visible = true;
            if (_scrim != null)
                _scrim.Visible = true;
            HideConfirm();
            Refresh();

            if (DisplayServer.GetName() != "headless")
                Input.MouseMode = Input.MouseModeEnum.Visible;
        }

        public void Close()
        {
            if (!_isOpen)
                return;

            _isOpen = false;
            HideConfirm();
            if (_panelRoot != null)
                _panelRoot.Visible = false;
            if (_scrim != null)
                _scrim.Visible = false;

            if (GameManager.Instance != null &&
                GameFlowRules.PlayerInputEnabled(GameManager.Instance.CurrentState) &&
                DisplayServer.GetName() != "headless")
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }

        private void Refresh()
        {
            SaveSystem? save = SaveSystem.Instance;
            bool canManualSave = save != null && save.CanManualSave();
            // 2026-12-29（UI 审查）：存入按钮改按 SaveSettingsRules.ManualSaveAllowed 判据置灰——
            // 不在宿舍范围时不再让玩家点完「存入」→（覆盖确认）→ 才被提示失败。
            bool saveAllowed = SaveSettingsRules.ManualSaveAllowed(_allowSave, canManualSave);

            if (_autoSlotText != null)
            {
                bool hasAuto = save != null && save.HasAutoSave;
                string? summary = hasAuto ? save!.AutoSlotSummary : null;
                _autoSlotText.Text = "自动存档：" + SaveSettingsRules.AutoSlotLabel(hasAuto, summary);
            }

            for (int i = 0; i < _slotTexts.Length; i++)
            {
                int slot = i + 1;
                bool hasSlot = save != null && save.HasManualSave(slot);
                string? summary = hasSlot ? save!.DescribeSlot(slot.ToString()) : null;

                if (_slotTexts[i] != null)
                    _slotTexts[i]!.Text = SaveSettingsRules.ManualSlotLabel(slot, hasSlot, summary);

                if (i < _saveButtons.Length && _saveButtons[i] != null)
                    _saveButtons[i]!.Disabled = !saveAllowed;

                if (i < _loadButtons.Length && _loadButtons[i] != null)
                    _loadButtons[i]!.Disabled = !hasSlot;
            }

            if (_hintText != null)
            {
                if (!_allowSave)
                    _hintText.Text = "读档模式：主菜单只能读取存档。";
                else if (canManualSave)
                    _hintText.Text = "仅宿舍可手动存档（当前在宿舍范围内）。";
                else
                    _hintText.Text = "仅宿舍可手动存档（当前不在宿舍范围，回到宿舍楼里或楼前广场再存）。";
            }
        }

        /// <summary>字号档布局（2026-12-29）：存档窗 1200×760 在 150% 下仍容得下全部文字，
        /// 只需把 60pt 大标题上移 6px，避免其行框压到下面的自动槽行。</summary>
        public void ApplyFontScaleLayout(float scale)
        {
            float s = Mathf.Max(1f, scale);
            if (_panelRoot == null)
                return;

            if (_panelRoot.GetNodeOrNull<Control>("Title") is Control title)
            {
                float shift = 12f * (s - 1f); // 150%: 6px
                title.OffsetTop = -330f - shift;
                title.OffsetBottom = -270f - shift;
            }
        }

        private void OnSaveClicked(int slot)
        {
            SaveSystem? save = SaveSystem.Instance;
            if (save == null || !_allowSave)
                return;
            if (!SaveSettingsRules.ManualSaveAllowed(_allowSave, save.CanManualSave()))
                return;

            if (SaveSettingsRules.NeedsOverwriteConfirm(save.HasManualSave(slot)))
            {
                AskConfirm($"手动 {slot} 号槽已有存档，确定覆盖吗？", () => TrySave(slot));
                return;
            }

            TrySave(slot);
        }

        private void TrySave(int slot)
        {
            SaveSystem? save = SaveSystem.Instance;
            if (save == null)
                return;

            // 失败（不在宿舍/写盘异常）由 SaveSystem 自行发 NoticeEvent，这里不重复提示。
            if (save.SaveToManualSlot(slot))
                Refresh();
        }

        private void OnLoadClicked(int slot)
        {
            SaveSystem? save = SaveSystem.Instance;
            if (save == null || !save.LoadManualSlot(slot))
                return;

            Close();
            // 读档已完成还原，不能再清一次运行期账（P0-04）
            GameManager.Instance?.StartNewGame(resetSessionState: false);
        }

        private void OnSaveCompleted(SaveCompletedEvent e)
        {
            if (_isOpen)
                Refresh();
        }

        private void OnGameLoaded(GameLoadedEvent e)
        {
            if (_isOpen)
                Refresh();
        }

        private void AskConfirm(string message, Action onYes)
        {
            _pendingConfirm = onYes;
            if (_confirmText != null)
                _confirmText.Text = message;
            if (_confirmRoot != null)
                _confirmRoot.Visible = true;
        }

        private void OnConfirmYes()
        {
            Action? action = _pendingConfirm;
            _pendingConfirm = null;
            HideConfirm();
            action?.Invoke();
        }

        private void OnConfirmNo()
        {
            HideConfirm();
        }

        private void HideConfirm()
        {
            _pendingConfirm = null;
            if (_confirmRoot != null)
                _confirmRoot.Visible = false;
        }
    }
}
