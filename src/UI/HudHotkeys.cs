using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 玩家快捷键总入口（Tab 背包由 InventoryPanel 自己处理，这里不重复）：
    /// J 任务 / M 地图 / O 设置 / F1 操作说明。
    ///
    /// 只在 Playing 态开面板；面板自管 Paused 与恢复。F1 在主菜单也有效。
    /// 调试浮层默认关闭后，J/M/O 不再被 DebugTool 抢走。
    /// </summary>
    public partial class HudHotkeys : Node
    {
        public static HudHotkeys? Instance { get; private set; }

        public QuestLogPanel? QuestLog { get; set; }
        public MapPanel? Map { get; set; }
        public SettingsPanel? Settings { get; set; }
        public HelpPanel? Help { get; set; }

        private bool _jWasPressed;
        private bool _mWasPressed;
        private bool _oWasPressed;
        private bool _f1WasPressed;
        private bool _pausedForSettings;
        private int _f1HandledFrame = -1;
        private int _jHandledFrame = -1;
        private int _mHandledFrame = -1;
        private int _oHandledFrame = -1;

        public override void _EnterTree() => Instance = this;

        public override void _ExitTree()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>HUD 图标点击与键盘共用同一组开关，避免两套状态逻辑漂移。</summary>
        public void OpenInventoryFromHud()
        {
            if (GameManager.Instance?.CurrentState == GameState.Playing)
                InventoryPanel.Instance?.DebugOpen();
        }

        public void ToggleQuestFromHud() => QuestLog?.Toggle(resumeOnClose: true);
        public void ToggleMapFromHud() => Map?.Toggle(resumeOnClose: true);

        public void ToggleSettingsFromHud()
        {
            GameManager? gm = GameManager.Instance;
            if (Settings == null || gm == null)
                return;

            if (Settings.IsOpen)
            {
                Settings.Close();
                return;
            }

            if (gm.CurrentState != GameState.Playing)
                return;

            _pausedForSettings = true;
            Settings.Open();
            gm.ChangeState(GameState.Paused);
        }

        public override void _Process(double delta)
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null)
                return;

            // O 设置面板由自己按 Esc 关闭；这里只负责把它打开的 Paused 收回去。
            if (_pausedForSettings && (Settings == null || !Settings.HasPanelRoot || !Settings.IsOpen))
            {
                _pausedForSettings = false;
                if (gm.CurrentState == GameState.Paused)
                    gm.ChangeState(GameState.Playing);
                if (DisplayServer.GetName() != "headless")
                    Input.MouseMode = Input.MouseModeEnum.Captured;
            }

            int frame = (int)Engine.GetProcessFrames();
            if (Edge(Key.F1, ref _f1WasPressed) && MarkFrame(Key.F1, frame))
                HandleHotkey(Key.F1, gm);
            if (Edge(Key.J, ref _jWasPressed) && MarkFrame(Key.J, frame))
                HandleHotkey(Key.J, gm);
            if (Edge(Key.M, ref _mWasPressed) && MarkFrame(Key.M, frame))
                HandleHotkey(Key.M, gm);
            if (Edge(Key.O, ref _oWasPressed) && MarkFrame(Key.O, frame))
                HandleHotkey(Key.O, gm);
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (e is not InputEventKey key || !key.Pressed || key.Echo)
                return;

            GameManager? gm = GameManager.Instance;
            if (gm == null)
                return;

            Key hotkey = key.Keycode != Key.None ? key.Keycode : key.PhysicalKeycode;
            if (hotkey is not (Key.F1 or Key.J or Key.M or Key.O))
                hotkey = key.PhysicalKeycode;
            if (hotkey is not (Key.F1 or Key.J or Key.M or Key.O))
                return;

            // 标记已处理，避免同一帧的物理轮询再切换一次。
            if (hotkey == Key.F1) _f1WasPressed = true;
            if (hotkey == Key.J) _jWasPressed = true;
            if (hotkey == Key.M) _mWasPressed = true;
            if (hotkey == Key.O) _oWasPressed = true;
            if (MarkFrame(hotkey, (int)Engine.GetProcessFrames()))
                HandleHotkey(hotkey, gm);
            GetViewport().SetInputAsHandled();
        }

        private bool MarkFrame(Key key, int frame)
        {
            ref int last = ref _f1HandledFrame;
            if (key == Key.J) last = ref _jHandledFrame;
            else if (key == Key.M) last = ref _mHandledFrame;
            else if (key == Key.O) last = ref _oHandledFrame;
            if (last == frame)
                return false;
            last = frame;
            return true;
        }

        private void HandleHotkey(Key key, GameManager gm)
        {
            if (key == Key.F1)
            {
                // 同帧若有其他模态页刚用 Esc 关闭，F1 不追加打开帮助。
                if (InfoOverlayPanel.LastEscapeFrame != (int)Engine.GetProcessFrames())
                    Help?.Toggle(resumeOnClose: gm.CurrentState == GameState.Playing);
                return;
            }

            if (key == Key.J)
            {
                if (gm.CurrentState == GameState.Playing || QuestLog?.IsOpen == true)
                    QuestLog?.Toggle(resumeOnClose: true);
                return;
            }

            if (key == Key.M)
            {
                if (gm.CurrentState == GameState.Playing || Map?.IsOpen == true)
                    Map?.Toggle(resumeOnClose: true);
                return;
            }

            if (key == Key.O)
                ToggleSettingsFromHud();
        }

        private static bool Edge(Key key, ref bool wasPressed)
        {
            // IsKeyPressed 同时覆盖真实扫描码与引擎 InputEventKey 注入；
            // 仅读 PhysicalKeyPressed 会让 headless/远程注入的按键永远为 false。
            bool pressed = Input.IsPhysicalKeyPressed(key) || Input.IsKeyPressed(key);
            bool edge = pressed && !wasPressed;
            wasPressed = pressed;
            return edge;
        }
    }
}
