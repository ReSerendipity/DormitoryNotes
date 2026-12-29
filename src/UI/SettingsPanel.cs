using System;
using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using DormitoryNotes.World;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 设置面板（SYS-02b 最小集 + HQ-10 画质 + AUD-02 音量）：
    /// 静音、全屏、字号/对比/动效、视角、主/音乐/音效滑杆、画质循环。
    ///
    /// Godot 迁移注记（P1e 第 14 批）：MonoBehaviour→Control；Awake 置 Instance →
    /// _Ready；Update 的 Esc 沿 → _Process+物理键上帧状态；Time.frameCount →
    /// Engine.GetProcessFrames()；Screen.fullScreen → DisplayServer.WindowGet/SetMode；
    /// Cursor → Input.MouseMode（headless 下跳过，P1b 先例）。
    /// 布局直译（源仓 CreateSettingsPanel 段）：Box 760×700 黑 96%；标题 40pt (0,240)；
    /// 静音/全屏按钮 320×50 (0,150)/(0,90)；可访问性三键 (0,30)；视角三键 (0,-20)；
    /// AUD-02 三档音量滑杆 (0,-72/-108/-144)；画质 (0,-192)；提示 (0,-232)；关闭 (0,-300)。
    /// </summary>
    public partial class SettingsPanel : Control, IFontScaleAware
    {
        private Control? _panelRoot;
        private Control? _scrim;
        private Button? _closeButton;
        private Button? _muteButton;
        private Button? _fullscreenButton;
        private Button? _fontScaleButton;
        private Button? _contrastButton;
        private Button? _motionButton;
        private Button? _qualityButton;
        private Button? _keyBindButton;
        private KeyBindPanel? _keyBindPanel;
        private Button? _sensitivityButton;
        private Button? _fovButton;
        private Button? _invertButton;
        private HSlider? _masterSlider;
        private HSlider? _musicSlider;
        private HSlider? _sfxSlider;
        private Label? _masterLabel;
        private Label? _musicLabel;
        private Label? _sfxLabel;

        private bool _isOpen;
        private bool _muted;
        private bool _syncingAudio;
        private bool _escapeWasPressed;

        /// <summary>供暂停面板判定「Esc 是否已被本面板消费」，避免同一帧把玩家放回运行态。</summary>
        public static int LastEscapeFrame { get; private set; } = -1;

        public static SettingsPanel? Instance { get; private set; }

        public bool IsOpen => _isOpen;
        public bool HasPanelRoot => _panelRoot != null && GodotObject.IsInstanceValid(_panelRoot);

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

            // CTL-04：改键面板是设置页的二级模态。它开着时 Esc 归它（先取消捕获再关
            // 自己），不能让设置页先一步关掉、把改键面板留在屏上；沿状态照常更新，
            // 免得面板关掉的那一帧把同一次 Esc 再当成设置页的关闭沿。
            bool pressed = Input.IsPhysicalKeyPressed(Key.Escape);
            if (_keyBindPanel is { IsOpen: true })
            {
                _escapeWasPressed = pressed;
                return;
            }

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
            Button sensitivity, Button fov, Button invert,
            HSlider master, HSlider music, HSlider sfx,
            Label masterLabel, Label musicLabel, Label sfxLabel,
            Button quality, Button? keyBind = null, KeyBindPanel? keyBindPanel = null)
        {
            _panelRoot = panelRoot;
            _scrim = panelRoot.GetParent()?.GetNodeOrNull<Control>(HudCanvasBuilder.ScrimName);
            _closeButton = close;
            _muteButton = mute;
            _fullscreenButton = fullscreen;
            _fontScaleButton = fontScale;
            _contrastButton = contrast;
            _motionButton = motion;
            _sensitivityButton = sensitivity;
            _fovButton = fov;
            _invertButton = invert;
            _masterSlider = master;
            _musicSlider = music;
            _sfxSlider = sfx;
            _masterLabel = masterLabel;
            _musicLabel = musicLabel;
            _sfxLabel = sfxLabel;
            _qualityButton = quality;
            _keyBindButton = keyBind;
            _keyBindPanel = keyBindPanel;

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
            if (_sensitivityButton != null)
                _sensitivityButton.Pressed += OnSensitivityClicked;
            if (_fovButton != null)
                _fovButton.Pressed += OnFovClicked;
            if (_invertButton != null)
                _invertButton.Pressed += OnInvertClicked;
            if (_masterSlider != null)
                _masterSlider.ValueChanged += OnMasterVolumeChanged;
            if (_musicSlider != null)
                _musicSlider.ValueChanged += OnMusicVolumeChanged;
            if (_sfxSlider != null)
                _sfxSlider.ValueChanged += OnSfxVolumeChanged;
            if (_qualityButton != null)
                _qualityButton.Pressed += OnQualityClicked;
            if (_keyBindButton != null)
                _keyBindButton.Pressed += OnKeyBindClicked;

            Refresh();
            ApplyFontScaleLayout(HudTheme.FontScale);
        }

        public void Open()
        {
            if (_panelRoot == null)
                return;

            _isOpen = true;
            _panelRoot.Visible = true;
            if (_scrim != null)
                _scrim.Visible = true;
            Refresh();

            if (DisplayServer.GetName() != "headless")
                Input.MouseMode = Input.MouseModeEnum.Visible;
        }

        public void Close()
        {
            if (!_isOpen)
                return;

            _isOpen = false;
            _keyBindPanel?.Close();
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

        /// <summary>CTL-04：灵敏度档循环；鼠标/触屏共用 ViewSettings.SensitivityScale。</summary>
        private void OnSensitivityClicked()
        {
            int next = ViewSettings.NextIndex(
                ViewSettings.IndexOfSensitivity(ViewSettings.SensitivityScale),
                ViewSettings.SensitivityScales.Length);
            ViewSettings.SensitivityScale = ViewSettings.SensitivityAt(next);
            ApplyViewSettings();
        }

        /// <summary>CTL-04：第一人称 FOV 档循环；第三人称构图保持 50°。</summary>
        private void OnFovClicked()
        {
            int next = ViewSettings.NextIndex(
                ViewSettings.IndexOfFov(ViewSettings.FirstPersonFov),
                ViewSettings.FirstPersonFovs.Length);
            ViewSettings.FirstPersonFov = ViewSettings.FovAt(next);
            ApplyViewSettings();
        }

        private void OnInvertClicked()
        {
            ViewSettings.InvertY = !ViewSettings.InvertY;
            ApplyViewSettings();
        }

        private void ApplyViewSettings()
        {
            if (DisplayServer.GetName() != "headless")
                UiSettings.SaveView();

            var player = GetTree().GetFirstNodeInGroup("Player") as DormitoryNotes.Spike.FirstPersonController;
            player?.ApplyViewSettings();
            Refresh();
        }

        private void OnMasterVolumeChanged(double value)
        {
            if (_syncingAudio)
                return;
            AudioSettings.Master = AudioMix.Sanitize(value);
            ApplyAudioSettings();
        }

        private void OnMusicVolumeChanged(double value)
        {
            if (_syncingAudio)
                return;
            AudioSettings.Music = AudioMix.Sanitize(value);
            ApplyAudioSettings();
        }

        private void OnSfxVolumeChanged(double value)
        {
            if (_syncingAudio)
                return;
            AudioSettings.Sfx = AudioMix.Sanitize(value);
            ApplyAudioSettings();
        }

        private void ApplyAudioSettings()
        {
            AudioSettings.Apply();
            if (DisplayServer.GetName() != "headless")
                UiSettings.SaveAudio();
            UpdateAudioLabels();
        }

        private void UpdateAudioLabels()
        {
            if (_masterLabel != null)
                _masterLabel.Text = AudioMix.Label("主音量", AudioSettings.Master);
            if (_musicLabel != null)
                _musicLabel.Text = AudioMix.Label("音乐", AudioSettings.Music);
            if (_sfxLabel != null)
                _sfxLabel.Text = AudioMix.Label("音效", AudioSettings.Sfx);
        }

        /// <summary>
        /// HQ-10：循环 Low → Medium → High → Low，立即应用到环境/太阳/PC 渲染比例，
        /// 并只写 ui_settings.cfg 的 quality 键。headless 自检不落玩家配置。
        /// </summary>
        private void OnQualityClicked()
        {
            VisualQualitySettings.Current =
                VisualQualitySettings.Next(VisualQualitySettings.Current);
            VisualQualitySettings.ApplyRuntime(GetTree().Root);
            if (DisplayServer.GetName() != "headless")
                UiSettings.SaveQuality(VisualQualitySettings.Current);
            Refresh();
        }

        /// <summary>CTL-04：打开二级改键面板（改键成功后由其自己写 ui_settings.cfg）。</summary>
        private void OnKeyBindClicked()
        {
            _keyBindPanel?.Open();
        }

        private void OnFullscreenClicked()
        {
            // 2026-12-18 审查：事件回调不再用 async void（异常会逃逸成未观察任务/崩进程）；
            // 异步续段整体 try/catch，节点在等待期间被释放也不摸失效实例。
            _ = FinishFullscreenToggleAsync();
        }

        private async Task FinishFullscreenToggleAsync()
        {
            try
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
                SceneTree? tree = IsInsideTree() ? GetTree() : null;
                if (tree == null)
                    return;
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
                    return;
                Window? window = GetWindow();
                if (window != null)
                    SyncWindowSizeToEngine(window, DisplayServer.WindowGetSize());
                Refresh();
            }
            catch (Exception e)
            {
                GD.PushError("[SettingsPanel] 全屏切换后同步窗口尺寸失败：" + e.Message);
            }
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
                // 2026-12-29：去掉双重括号的「关（窗口）」——窗口态只写「全屏：关」。
                _fullscreenButton.Text = fullscreen ? "全屏：开" : "全屏：关";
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

            if (_qualityButton != null)
            {
                _qualityButton.Text = VisualQualitySettings.ButtonLabel(VisualQualitySettings.Current);
                // Medium 是默认档；Low/High 都是玩家显式选择，按钮呈选中态便于辨认。
                PanelFactory.SetSelected(_qualityButton,
                    VisualQualitySettings.Current != VisualQualitySettings.Default);
            }

            if (_sensitivityButton != null)
            {
                _sensitivityButton.Text = ViewSettings.SensitivityLabel(ViewSettings.SensitivityScale);
                PanelFactory.SetSelected(_sensitivityButton,
                    !Mathf.IsEqualApprox(ViewSettings.SensitivityScale, 1f));
            }

            if (_fovButton != null)
            {
                _fovButton.Text = ViewSettings.FovLabel(ViewSettings.FirstPersonFov);
                PanelFactory.SetSelected(_fovButton,
                    !Mathf.IsEqualApprox(ViewSettings.FirstPersonFov, 68f));
            }

            if (_invertButton != null)
            {
                _invertButton.Text = ViewSettings.InvertLabel(ViewSettings.InvertY);
                PanelFactory.SetSelected(_invertButton, ViewSettings.InvertY);
            }

            _syncingAudio = true;
            if (_masterSlider != null)
                _masterSlider.Value = AudioSettings.Master;
            if (_musicSlider != null)
                _musicSlider.Value = AudioSettings.Music;
            if (_sfxSlider != null)
                _sfxSlider.Value = AudioSettings.Sfx;
            _syncingAudio = false;
            UpdateAudioLabels();
        }

        /// <summary>
        /// 字号档布局（2026-12-29）：设置窗 760×700 按档位整体等比缩放（150% → 1140×1050，
        /// 16:9 1080 高内仍放得下），按钮/滑杆/文字不叠不越界；不改信号与选中态。
        /// </summary>
        public void ApplyFontScaleLayout(float scale)
        {
            if (_panelRoot != null)
                FontScaleLayout.ScaleSubtree(_panelRoot, scale);
        }
    }
}
