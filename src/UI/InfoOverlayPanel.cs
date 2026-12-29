using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 通用信息浮层（地图 / 任务 / 操作说明共用）。
    /// 全屏压暗 + 居中圆角面板 + 标题 + 正文容器 + 关闭按钮。
    ///
    /// 生命周期约定：
    /// - 从 Playing 打开时切 Paused（与背包同口径），关闭时若没有别的面板接管就回 Playing；
    /// - 从 MainMenu 打开（如操作说明）不切状态，关闭只收面板；
    /// - 关闭按钮与再次按同一个快捷键都能关。
    /// </summary>
    public partial class InfoOverlayPanel : Control
    {
        protected Control? PanelRoot;
        protected Label? TitleLabel;
        protected VBoxContainer? BodyBox;
        protected Label? HintLabel;

        private bool _isOpen;
        private bool _resumeOnClose;
        private bool _escapeWasPressed;

        /// <summary>本帧 Esc 已被信息浮层消费，供 PausePanel 的物理键轮询去重。</summary>
        public static int LastEscapeFrame { get; private set; } = -1;

        public bool IsOpen => _isOpen;

        public override void _Process(double delta)
        {
            bool escapeHeld = Input.IsPhysicalKeyPressed(Key.Escape) || Input.IsKeyPressed(Key.Escape);
            if (!_isOpen)
            {
                _escapeWasPressed = escapeHeld;
                return;
            }

            bool pressed = escapeHeld;
            if (pressed && !_escapeWasPressed &&
                LastEscapeFrame != (int)Engine.GetProcessFrames())
                CloseFromEscape();
            _escapeWasPressed = pressed;
        }

        public override void _UnhandledInput(InputEvent e)
        {
            // Android 返回键不保证映射进 ui_cancel（PausePanel 同口径）：Key.Back 也走同一条关闭。
            // 2026-12-29 真机复验发现：地图/任务本子提示已改「返回键 关闭/合上本子」，
            // 但此前只认 ui_cancel，真机按返回键面板不关。
            bool isBack = e is InputEventKey back && back.Pressed && !back.Echo &&
                          (back.Keycode == Key.Back || back.PhysicalKeycode == Key.Back);
            if (_isOpen && (e.IsActionPressed("ui_cancel") || isBack)
                && e is InputEventKey key && !key.Echo)
            {
                CloseFromEscape();
                GetViewport().SetInputAsHandled();
            }
        }

        private void CloseFromEscape()
        {
            LastEscapeFrame = (int)Engine.GetProcessFrames();
            _escapeWasPressed = true;
            Close();
        }

        protected void BuildShell(CanvasLayer panels, string name, string title, Vector2 panelSize)
        {
            Name = name;
            SetAnchorsPreset(LayoutPreset.FullRect);
            MouseFilter = MouseFilterEnum.Stop;
            Visible = false;
            panels.AddChild(this);

            var dim = new ColorRect
            {
                Name = "Dim",
                Color = new Color(0f, 0f, 0f, 0.72f),
                MouseFilter = MouseFilterEnum.Stop,
            };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);

            Panel panel = HudTheme.MakeGlassPanel("Panel", panelSize, 16, 0.96f);
            panel.AnchorLeft = 0.5f;
            panel.AnchorTop = 0.5f;
            panel.AnchorRight = 0.5f;
            panel.AnchorBottom = 0.5f;
            panel.OffsetLeft = -panelSize.X / 2f;
            panel.OffsetRight = panelSize.X / 2f;
            panel.OffsetTop = -panelSize.Y / 2f;
            panel.OffsetBottom = panelSize.Y / 2f;
            AddChild(panel);
            PanelRoot = panel;

            TitleLabel = HudTheme.MakeLabel("Title", 34, HorizontalAlignment.Center);
            HudTheme.PlaceTopCenter(TitleLabel, 24f, panelSize.X - 60f, 46f);
            TitleLabel.Text = title;
            panel.AddChild(TitleLabel);

            BodyBox = new VBoxContainer
            {
                Name = "Body",
                Position = new Vector2(38f, 88f),
                Size = new Vector2(panelSize.X - 76f, panelSize.Y - 190f),
            };
            BodyBox.AddThemeConstantOverride("separation", 8);
            panel.AddChild(BodyBox);

            HintLabel = HudTheme.MakeLabel("Hint", 14, HorizontalAlignment.Center);
            HudTheme.PlaceBottomCenter(HintLabel, 86f, panelSize.X - 80f, 22f);
            HintLabel.AddThemeColorOverride("font_color", new Color(1f, 1f, 1f, 0.62f));
            panel.AddChild(HintLabel);

            Button close = PanelFactory.MakeCenteredButton(panel, "CloseButton", "关闭",
                0f, -(panelSize.Y / 2f - 42f), 200f, 44f);
            close.Pressed += Close;
        }

        public virtual void Open(bool resumeOnClose = false)
        {
            if (_isOpen)
                return;

            _isOpen = true;
            _resumeOnClose = resumeOnClose;
            Visible = true;

            if (resumeOnClose && GameManager.Instance != null
                && GameManager.Instance.CurrentState == GameState.Playing)
            {
                GameManager.Instance.ChangeState(GameState.Paused);
            }

            if (DisplayServer.GetName() != "headless")
                Input.MouseMode = Input.MouseModeEnum.Visible;

            Modulate = new Color(1f, 1f, 1f, 0f);
            if (HudTheme.MotionEnabled)
                CreateTween().TweenProperty(this, "modulate:a", 1f, 0.18f);
            else
                Modulate = Colors.White;
        }

        public virtual void Close()
        {
            if (!_isOpen)
                return;

            _isOpen = false;
            Visible = false;

            if (_resumeOnClose && GameManager.Instance != null
                && GameManager.Instance.CurrentState == GameState.Paused)
            {
                GameManager.Instance.ChangeState(GameState.Playing);
            }
            _resumeOnClose = false;

            if (GameManager.Instance != null
                && GameFlowRules.PlayerInputEnabled(GameManager.Instance.CurrentState)
                && DisplayServer.GetName() != "headless")
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }

        public void Toggle(bool resumeOnClose = false)
        {
            if (_isOpen)
                Close();
            else
                Open(resumeOnClose);
        }

        protected Label AddBodyLabel(string text, int fontSize, Color? color = null)
        {
            var label = HudTheme.MakeLabel("Line", fontSize, HorizontalAlignment.Left);
            label.Text = text;
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.AddThemeColorOverride("font_color", color ?? new Color(0.94f, 0.94f, 0.94f));
            BodyBox?.AddChild(label);
            return label;
        }
    }
}
