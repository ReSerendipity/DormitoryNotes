using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 设置面板（SYS-02b 最小集）：只接已存在的系统，不为设置项新建任何系统。
    /// 已实证可用＝静音（AudioMuteToggledEvent → AudioManager 现成总线）与全屏
    /// （Screen.fullScreen）。音量总线未公开、画质档需新系统，均灰置「后续版本」。
    ///
    /// Godot 迁移注记（P1e 第 14 批）：MonoBehaviour→Control；Awake 置 Instance →
    /// _Ready；Update 的 Esc 沿 → _Process+物理键上帧状态；Time.frameCount →
    /// Engine.GetProcessFrames()；Screen.fullScreen → DisplayServer.WindowGet/SetMode；
    /// Cursor → Input.MouseMode（headless 下跳过，P1b 先例）。
    /// 布局直译（源仓 CreateSettingsPanel 段）：Box 760×620 黑 96%；标题 40pt (0,240)；
    /// 静音/全屏按钮 320×50 (0,130)/(0,60)；音量/画质 18pt (0,-10)/(0,-60)；提示 14pt (0,-120)。
    /// </summary>
    public partial class SettingsPanel : Control
    {
        private Control? _panelRoot;
        private Button? _closeButton;
        private Button? _muteButton;
        private Button? _fullscreenButton;
        private Button? _fontScaleButton;
        private Button? _contrastButton;
        private Button? _motionButton;
        private Label? _volumeLabel;
        private Label? _qualityLabel;

        private bool _isOpen;
        private bool _muted;
        private bool _escapeWasPressed;

        /// <summary>供暂停面板判定「Esc 是否已被本面板消费」，避免同一帧把玩家放回运行态。</summary>
        public static int LastEscapeFrame { get; private set; } = -1;

        public static SettingsPanel? Instance { get; private set; }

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
        }

        public override void _ExitTree()
        {
            if (Instance == this)
                Instance = null;
        }

        public override void _Process(double delta)
        {
            if (!_isOpen)
                return;

            bool pressed = Input.IsPhysicalKeyPressed(Key.Escape);
            if (pressed && !_escapeWasPressed)
            {
                LastEscapeFrame = (int)Engine.GetProcessFrames();
                Close();
            }
            _escapeWasPressed = pressed;
        }

        /// <summary>建造器接线；源仓「Button 子物体 Label」在 Godot 的等价是按钮自身 Text
        /// （Refresh 直写 mute/fullscreen 按钮的 Text，视觉同构）。</summary>
        public void Bind(Control panelRoot, Button close, Button mute,
            Button fullscreen, Button fontScale, Button contrast, Button motion,
            Label volume, Label quality)
        {
            _panelRoot = panelRoot;
            _closeButton = close;
            _muteButton = mute;
            _fullscreenButton = fullscreen;
            _fontScaleButton = fontScale;
            _contrastButton = contrast;
            _motionButton = motion;
            _volumeLabel = volume;
            _qualityLabel = quality;

            // 信号订阅在 Bind 尾：Godot _Ready 早于 Bind（DialoguePanel 同款时序坑），
            // Awake 里的订阅直译搬到这里才能拿到非空按钮
            if (_closeButton != null)
                _closeButton.Pressed += Close;
            if (_muteButton != null)
                _muteButton.Pressed += OnMuteClicked;
            if (_fullscreenButton != null)
                _fullscreenButton.Pressed += OnFullscreenClicked;
            if (_fontScaleButton != null)
                _fontScaleButton.Pressed += OnFontScaleClicked;
            if (_contrastButton != null)
                _contrastButton.Pressed += OnContrastClicked;
            if (_motionButton != null)
                _motionButton.Pressed += OnMotionClicked;

            // 未实证项灰置：文案与判据同源，避免搭建与运行时口径漂移。
            if (_volumeLabel != null)
                _volumeLabel.Text = SaveSettingsRules.UnsupportedSettingLabel(SettingsItem.Volume);
            if (_qualityLabel != null)
                _qualityLabel.Text = SaveSettingsRules.UnsupportedSettingLabel(SettingsItem.Quality);

            Refresh();
        }

        public void Open()
        {
            if (_panelRoot == null)
                return;

            _isOpen = true;
            _panelRoot.Visible = true;
            Refresh();

            if (DisplayServer.GetName() != "headless")
                Input.MouseMode = Input.MouseModeEnum.Visible;
        }

        public void Close()
        {
            if (!_isOpen)
                return;

            _isOpen = false;
            if (_panelRoot != null)
                _panelRoot.Visible = false;

            if (GameManager.Instance != null &&
                GameFlowRules.PlayerInputEnabled(GameManager.Instance.CurrentState) &&
                DisplayServer.GetName() != "headless")
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }

        private void OnMuteClicked()
        {
            _muted = !_muted;
            EventBus.Publish(new AudioMuteToggledEvent(_muted));
            Refresh();
        }

        /// <summary>
        /// P9-D3：字号循环 100%→125%→150%→100%。立即刷新已建树文本（含 HUD 与面板），
        /// 并写 user://ui_settings.cfg，下次 GUI 启动在建造前生效。
        /// </summary>
        private void OnFontScaleClicked()
        {
            int next = Core.UiAccessibilityRules.NextIndex(
                Core.UiAccessibilityRules.IndexOfScale(HudTheme.FontScale));
            HudTheme.SetFontScale(GetTree().Root,
                Core.UiAccessibilityRules.ScaleAt(next));
            UiSettings.Save(HudTheme.FontScale, HudTheme.HighContrast, HudTheme.MotionEnabled);
            Refresh();
        }

        /// <summary>P9-D3：高对比开关——提高玻璃/窗口底 α 与边线亮度，并持久化。</summary>
        private void OnContrastClicked()
        {
            HudTheme.SetHighContrast(GetTree().Root, !HudTheme.HighContrast);
            UiSettings.Save(HudTheme.FontScale, HudTheme.HighContrast, HudTheme.MotionEnabled);
            Refresh();
        }

        /// <summary>P9-D3：动效开关——通知条/任务面板淡变与按钮补间直接落终值，并持久化。</summary>
        private void OnMotionClicked()
        {
            HudTheme.SetMotionEnabled(!HudTheme.MotionEnabled);
            UiSettings.Save(HudTheme.FontScale, HudTheme.HighContrast, HudTheme.MotionEnabled);
            Refresh();
        }

        private async void OnFullscreenClicked()
        {
            // Screen.fullScreen 是引擎自带 API，不新建设置系统（DisplayServer 等价）
            bool toFullscreen = DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Fullscreen;
            DisplayServer.WindowSetMode(toFullscreen
                ? DisplayServer.WindowMode.Fullscreen
                : DisplayServer.WindowMode.Windowed);
            Refresh();

            // 交付前验收缺陷 2：首次切全屏时 WindowSetMode 与 Viewport 尺寸同步跨帧，
            // 引擎窗口已放大而画面仍按旧尺寸（1280×720）画在左上角，再切一次才恢复。
            // 等一帧后把引擎实际窗口尺寸回写，强制 Viewport/content scale 重算；
            // 两次切换走同一路径（切回窗口同样同步），不再依赖“再切一次”的副作用。
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            SyncWindowSizeToEngine(GetWindow(), DisplayServer.WindowGetSize());
            Refresh();
        }

        /// <summary>
        /// 窗口模式切换后的尺寸同步（缺陷 2）。WindowSetMode 后引擎窗口可能已放大，
        /// 而 Window.Size（进而 Viewport/content scale）仍停在旧尺寸；只在引擎给出
        /// 有效尺寸且与当前 Window.Size 不一致时回写。headless 的 (0,0) 不回写，
        /// 避免把窗口压成非法尺寸；尺寸已一致时不重复改动（连续两次切换幂等）。
        /// </summary>
        public static bool SyncWindowSizeToEngine(Window win, Vector2I engineSize)
        {
            if (win == null || !GodotObject.IsInstanceValid(win))
                return false;
            if (engineSize.X <= 0 || engineSize.Y <= 0)
                return false;
            if (win.Size == engineSize)
                return false;
            win.Size = engineSize;
            return true;
        }

        private void Refresh()
        {
            if (_muteButton != null)
            {
                _muteButton.Text = _muted ? "静音：开" : "静音：关";
                PanelFactory.SetSelected(_muteButton, _muted);
            }

            if (_fullscreenButton != null)
            {
                bool fullscreen = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
                _fullscreenButton.Text = fullscreen ? "全屏：开" : "全屏：关（窗口）";
                // D2：每次打开/刷新都按当前设置值重算，不依赖按钮实例记住的状态。
                PanelFactory.SetSelected(_fullscreenButton, fullscreen);
            }

            if (_fontScaleButton != null)
            {
                _fontScaleButton.Text = Core.UiAccessibilityRules.FontScaleLabel(HudTheme.FontScale);
                PanelFactory.SetSelected(_fontScaleButton, HudTheme.FontScale > 1f);
            }

            if (_contrastButton != null)
            {
                _contrastButton.Text = Core.UiAccessibilityRules.ContrastLabel(HudTheme.HighContrast);
                PanelFactory.SetSelected(_contrastButton, HudTheme.HighContrast);
            }

            if (_motionButton != null)
            {
                _motionButton.Text = Core.UiAccessibilityRules.MotionLabel(HudTheme.MotionEnabled);
                PanelFactory.SetSelected(_motionButton, !HudTheme.MotionEnabled);
            }

            if (_volumeLabel != null)
                _volumeLabel.AddThemeColorOverride("font_color", new Color(1f, 1f, 1f, 0.35f));
            if (_qualityLabel != null)
                _qualityLabel.AddThemeColorOverride("font_color", new Color(1f, 1f, 1f, 0.35f));
        }
    }
}
