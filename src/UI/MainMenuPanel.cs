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
    public partial class MainMenuPanel : Control
    {
        private Control? _panelRoot;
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

        public bool IsOpen => _panelRoot != null && _panelRoot.Visible;

        public void Bind(Control panelRoot, Button newGame, Button continueGame, Button load,
            Button settings, Button quit, SavePanel savePanel, SettingsPanel settingsPanel,
            EndingPanel endingPanel, Control confirmRoot, Label confirmText,
            Button confirmYes, Button confirmNo)
        {
            _panelRoot = panelRoot;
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
            if (_confirmRoot != null)
                _confirmRoot.Visible = false;

            // 源仓 Start 的「启动即 MainMenu 时补一次初始展示」直译（建造期等价）
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.MainMenu)
                ShowPanel();
            else
                HidePanel();
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<SaveCompletedEvent>(OnSaveCompleted);
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.MainMenu)
                ShowPanel();
            else
                HidePanel();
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
            HideConfirm();
            RefreshContinue();

            if (DisplayServer.GetName() != "headless")
                Input.MouseMode = Input.MouseModeEnum.Visible;
        }

        private void HidePanel()
        {
            if (_panelRoot != null)
                _panelRoot.Visible = false;
            HideConfirm();

            // 主菜单收起时一并关掉它拉起的覆盖层，避免读档/设置面板悬空。
            _savePanel?.Close();
            _settingsPanel?.Close();

            if (GameManager.Instance != null &&
                GameFlowRules.PlayerInputEnabled(GameManager.Instance.CurrentState) &&
                DisplayServer.GetName() != "headless")
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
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

            GameManager.Instance?.StartNewGame();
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
