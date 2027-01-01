using System;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 主菜单覆盖层（SYS-02 决策①，P1e 第 17 批直迁）：不做独立场景/切场景，
    /// CurrentState=MainMenu 时本面板覆盖在场景之上；新开局/继续只是关菜单进 Playing。
    ///
    /// Godot 迁移注记：MonoBehaviour→Control；Awake 订阅 → Bind 尾（_Ready 早于 Bind
    /// 既证时序坑）；OnEnable/OnDisable → Bind 尾订阅 + _ExitTree 退订；Start 的
    /// 「启动即 MainMenu 补一次初始展示」→ Bind 尾等价（建造期即场景装配期）；
    /// #if UNITY_EDITOR → OS.HasFeature("editor")；Application.Quit → GetTree().Quit()；
    /// Cursor → Input.MouseMode（headless 跳过）。
    /// </summary>
    public partial class MainMenuPanel : Control, IFontScaleAware
    {
        private Control? _panelRoot;
        private Control? _host;
        private Button? _newGameButton;
        private Button? _continueButton;
        private Button? _loadButton;
        private Button? _settingsButton;
        private Button? _quitButton;

        // 覆盖层与结局面板（SYS-02b/SYS-01b，建造期接线——源仓 WireOverlayPanels 等价）
        private SavePanel? _savePanel;
        private SettingsPanel? _settingsPanel;
        private EndingPanel? _endingPanel;

        // 二次确认（PanelFactory.MakeConfirmCard 统一实现）
        private Control? _confirmRoot;
        private Label? _confirmText;
        private Button? _confirmYesButton;
        private Button? _confirmNoButton;

        private Action? _pendingConfirm;

        private Tween? _introTween;

        // 启动画面在位时，本菜单的封面推镜要等它淡出那一刻起算（见 ResolveBootIntro）。
        private bool _bootCheckPending;
        private bool _bootPending;

        public bool IsOpen => _panelRoot != null && _panelRoot.Visible;

        public void Bind(Control panelRoot, Button newGame, Button continueGame, Button load,
            Button settings, Button quit, SavePanel savePanel, SettingsPanel settingsPanel,
            EndingPanel endingPanel, Control confirmRoot, Label confirmText,
            Button confirmYes, Button confirmNo)
        {
            _panelRoot = panelRoot;
            _host = panelRoot.GetParent() as Control;
            _newGameButton = newGame;
            _continueButton = continueGame;
            _loadButton = load;
            _settingsButton = settings;
            _quitButton = quit;
            _savePanel = savePanel;
            _settingsPanel = settingsPanel;
            _endingPanel = endingPanel;
            _confirmRoot = confirmRoot;
            _confirmText = confirmText;
            _confirmYesButton = confirmYes;
            _confirmNoButton = confirmNo;

            // 订阅在 Bind 尾（_Ready 早于 Bind 的既证时序坑）
            if (_newGameButton != null)
                _newGameButton.Pressed += OnNewGameClicked;
            if (_continueButton != null)
                _continueButton.Pressed += OnContinueClicked;
            if (_loadButton != null)
                _loadButton.Pressed += OnLoadClicked;
            if (_settingsButton != null)
                _settingsButton.Pressed += OnSettingsClicked;
            if (_quitButton != null)
                _quitButton.Pressed += OnQuitClicked;
            if (_confirmYesButton != null)
                _confirmYesButton.Pressed += OnConfirmYes;
            if (_confirmNoButton != null)
                _confirmNoButton.Pressed += OnConfirmNo;
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<SaveCompletedEvent>(OnSaveCompleted);

            if (_panelRoot != null)
                _panelRoot.Visible = false;
            if (_host != null)
                _host.Visible = false;
            if (_confirmRoot != null)
                _confirmRoot.Visible = false;

            // 源仓 Start 的「启动即 MainMenu 时补一次初始展示」直译（建造期等价）
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.MainMenu)
                ShowPanel();
            else
                HidePanel();
            ApplyFontScaleLayout(HudTheme.FontScale);

            // 启动画面在 Bind 之后才装（CampusSpike 的建造序），此刻读不到它的在位状态；
            // 推到本帧末再判：启动画面还在位就等它的退场信号再播封面推镜。
            CallDeferred(nameof(ResolveBootIntro));
        }

        /// <summary>
        /// 判定启动画面是否在位：在位则本菜单的封面推镜等启动画面淡出那一刻起算
        /// （两处动画各自跑的话，主菜单推镜会被启动画面整段盖住）；
        /// 不在位（headless / 截图模式）则直接播，不留空窗。
        /// </summary>
        public void ResolveBootIntro()
        {
            _bootCheckPending = false;
            if (BootSplash.IsActive)
            {
                _bootPending = true;
                BootSplash.FadeOutStarted += OnBootFadeOutStarted;
                return;
            }
            if (IsOpen)
                PlayIntro();
        }

        private void OnBootFadeOutStarted()
        {
            _bootPending = false;
            if (IsOpen)
                PlayIntro();
        }

        /// <summary>
        /// 字号档布局（2026-12-31 重构）：标题块改为「金条 + 大标题 + 副标题」的容器构件，
        /// 内部绝对版式随字号档重排——标题行高按字号放大，副标题跟在标题下方（旧版副标题钉死在
        /// y=196，125% 起标题行高就会把副标题压穿）。
        /// </summary>
        public void ApplyFontScaleLayout(float scale)
        {
            float s = Mathf.Max(1f, scale);
            if (_panelRoot == null)
                return;

            Control? block = _panelRoot.GetNodeOrNull<Control>("TitleBlock");
            if (block == null)
                return;

            if (block.GetNodeOrNull<Label>("Title") is Label title)
            {
                title.AddThemeFontSizeOverride("font_size", HudTheme.ScaledFontSize(MenuSkin.TitleSize));
                float titleH = MenuSkin.TitleSize * s * 1.55f;
                HudTheme.PlaceTopLeft(title, 0f, 24f, 900f, titleH);
                if (block.GetNodeOrNull<Label>("Subtitle") is Label subtitle)
                {
                    subtitle.AddThemeFontSizeOverride("font_size", HudTheme.ScaledFontSize(MenuSkin.SubtitleSize));
                    HudTheme.PlaceTopLeft(subtitle, 6f, 24f + titleH + 8f, 900f, 30f * s);
                }
            }
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<SaveCompletedEvent>(OnSaveCompleted);
            BootSplash.FadeOutStarted -= OnBootFadeOutStarted;
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.MainMenu)
                ShowPanel();
            else
                HidePanel(closeOverlays: e.OldState == GameState.MainMenu);
        }

        private void OnSaveCompleted(SaveCompletedEvent e)
        {
            // 主菜单停留期间自动存档不会发生，但回到主菜单后「继续」的可用性要按磁盘真实状态刷新。
            if (IsOpen)
                RefreshContinue();
        }

        // 名字走 ShowPanel/HidePanel（QuestPanel.HidePanel 先例）：源仓 Show/Hide 与
        // Godot CanvasItem 内建重名（CS0108 遮蔽），改名保住显式控制
        private void ShowPanel()
        {
            if (_panelRoot == null)
                return;

            _panelRoot.Visible = true;
            if (_host != null)
                _host.Visible = true;
            HideConfirm();
            RefreshContinue();
            // 启动画面还在位（或尚未判定）时先不播：等退场信号，避免两段动画各跑各的。
            if (!_bootCheckPending && !_bootPending)
                PlayIntro();

            if (DisplayServer.GetName() != "headless")
                Input.MouseMode = Input.MouseModeEnum.Visible;
        }

        private void HidePanel(bool closeOverlays = true)
        {
            _introTween?.Kill();
            _introTween = null;
            if (_panelRoot != null)
                _panelRoot.Visible = false;
            if (_host != null)
                _host.Visible = false;
            HideConfirm();

            // 只在真正离开主菜单时清理它拉起的覆盖层。Playing→Paused（例如右上 O）
            // 也会广播状态变化；隐藏的主菜单若此时 Close，会误关游戏中打开的设置。
            if (closeOverlays)
            {
                _savePanel?.Close();
                _settingsPanel?.Close();
            }

            if (GameManager.Instance != null &&
                GameFlowRules.PlayerInputEnabled(GameManager.Instance.CurrentState) &&
                DisplayServer.GetName() != "headless")
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }

        /// <summary>
        /// 启动动画：封面缓慢推近，标题/副标题/按钮依次淡入。
        /// 这不是过场 CG，但至少让开机不是一帧静态黑底。
        /// </summary>
        private void PlayIntro()
        {
            if (_panelRoot == null)
                return;

            _introTween?.Kill();
            _introTween = null;

            var items = new Control?[]
            {
                _panelRoot.GetNodeOrNull<Control>("TitleBlock/Accent"),
                _panelRoot.GetNodeOrNull<Control>("TitleBlock/Title"),
                _panelRoot.GetNodeOrNull<Control>("TitleBlock/Subtitle"),
                _newGameButton,
                _continueButton,
                _loadButton,
                _settingsButton,
                _quitButton,
                _panelRoot.GetNodeOrNull<Control>("Hint"),
                _panelRoot.GetNodeOrNull<Control>("Version"),
            };

            foreach (Control? item in items)
            {
                if (item != null)
                {
                    item.Modulate = Colors.White;
                    item.Scale = Vector2.One;
                }
            }

            var cover = _panelRoot.GetNodeOrNull<TextureRect>("Cover");
            if (cover != null)
            {
                cover.PivotOffset = cover.Size / 2f;
                cover.Scale = Vector2.One;
            }

            if (!HudTheme.MotionEnabled)
                return;

            _introTween = CreateTween();
            _introTween.SetParallel(true);

            if (cover != null)
            {
                // 推镜 3.2s：启动画面淡出后接着推，7s 会让玩家对着静止画面发呆。
                cover.Scale = new Vector2(1.035f, 1.035f);
                _introTween.TweenProperty(cover, "scale", Vector2.One, 3.2f)
                    .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            }

            FadeItem(_panelRoot.GetNodeOrNull<Control>("Title"), 0.05f, 0.9f);
            FadeItem(_panelRoot.GetNodeOrNull<Control>("Subtitle"), 0.35f, 0.8f);

            Button?[] buttons = { _newGameButton, _continueButton, _loadButton, _settingsButton, _quitButton };
            for (int i = 0; i < buttons.Length; i++)
                FadeItem(buttons[i], 0.55f + i * 0.06f, 0.45f);

            FadeItem(_panelRoot.GetNodeOrNull<Control>("Hint"), 0.9f, 0.5f);

            Control? title = _panelRoot.GetNodeOrNull<Control>("Title");
            if (title != null)
            {
                title.PivotOffset = title.Size / 2f;
                title.Scale = new Vector2(0.96f, 0.96f);
                _introTween.TweenProperty(title, "scale", Vector2.One, 0.9f)
                    .SetDelay(0.05f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            }
        }

        private void FadeItem(Control? item, float delay, float duration)
        {
            if (item == null || _introTween == null)
                return;
            item.Modulate = new Color(1f, 1f, 1f, 0f);
            _introTween.TweenProperty(item, "modulate:a", 1f, duration).SetDelay(delay);
        }

        private void RefreshContinue()
        {
            if (_continueButton == null)
                return;

            SaveSystem? save = SaveSystem.Instance;
            bool hasEnding = _endingPanel != null && _endingPanel.HasReached;
            _continueButton.Disabled = !(hasEnding || (save != null && save.HasAutoSave));
        }

        private void OnNewGameClicked()
        {
            SaveSystem? save = SaveSystem.Instance;
            if (save != null && save.HasAutoSave)
            {
                AskConfirm("已有自动存档：新开局会在下次存档点覆盖它，确定重新开始吗？", StartNewGame);
                return;
            }

            StartNewGame();
        }

        private static void StartNewGame()
        {
            // 新周目清掉上一轮结局标记；「继续」的结局重演分支不走这里。
            EndingPanel.ClearEndingState();

            // QA-NEWRUN（八天人工通关补测第 4 节第 5 条）：旧实现只调
            // GameManager.StartNewGame()，而它仅清关系运行时/线索/里程碑并切 Playing，
            // 于是「回主菜单→新开局」会沿用上一周目的天数、时钟、学业、宿舍分、饭卡、
            // 理智、背包、NPC 信任与玩家位置。重置必须走这条「新开局专属」路径——
            // GameManager.StartNewGame() 同时被「继续」和读档面板复用，不能往里塞重置。
            // 顺序：先按开局档清账（QuestManager 靠 GameLoadedEvent 重派第 1 天日程），
            // 再切 Playing。
            SaveSystem.Instance?.StartNewRun();
            GameManager.Instance?.StartNewGame();
        }

        private void OnContinueClicked()
        {
            // 结局标记存在时「继续」= 重演只读展示（设计稿 §3），不重新开一局把玩家丢回考场。
            if (EndingFlowRules.ShouldReplay(_endingPanel != null && _endingPanel.HasReached))
            {
                SaveSystem? endedSave = SaveSystem.Instance;
                if (endedSave != null && endedSave.HasAutoSave)
                    endedSave.LoadAutoSlot();

                _endingPanel?.Replay();
                return;
            }

            SaveSystem? save = SaveSystem.Instance;
            if (save == null || !save.LoadAutoSlot())
                return;

            // 读档已完成还原，不能再清一次运行期账（P0-04：线索/钩子/社交计数会丢）
            GameManager.Instance?.StartNewGame(resetSessionState: false);
        }

        private void OnLoadClicked()
        {
            // 主菜单只能读档：存入口由 SavePanel.Open(allowSave:false) 置灰。
            _savePanel?.Open(allowSave: false);
        }

        private void OnSettingsClicked()
        {
            _settingsPanel?.Open();
        }

        private void OnQuitClicked()
        {
            if (OS.HasFeature("editor"))
            {
                // 编辑器内 Quit 不生效，如实告知玩家并回到主菜单（Unity 段直译；
                // Godot 等价：运行版走真退出，编辑器运行走本分支）
                AskConfirm("编辑器内不会真正退出游戏：确认后停留主菜单（构建版才会退出）。", StayInEditor);
            }
            else
            {
                AskConfirm("确定退出游戏吗？未保存的进度会丢失。", QuitApplication);
            }
        }

        private static void StayInEditor()
        {
            EventBus.Publish(new NoticeEvent("编辑器内退出已取消：仍停留在主菜单。"));
        }

        private void QuitApplication()
        {
            // 源仓 static + Application.Quit（全局 API）；Godot 的 Quit 走 SceneTree，
            // 故为实例方法（行为等价：确认后退出进程）
            GetTree().Quit();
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
            _pendingConfirm = null;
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
