using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 开机启动画面（2026-12-07）：静帧主视觉 + 引擎内缓推动效，承担「启动动画」的位置。
    ///
    /// 口径：
    /// - 主视觉是夜景宿舍楼取景（assets/boot/splash_hero.png，生成于 2026-12-07 的
    ///   低多边形风格图），不引入视频编解码与额外运行时依赖；
    /// - 只在正式 GUI 启动装一次，headless 自检/审计/截图门控不装（五门禁读数保持不变）；
    /// - 任意键/点击跳过，正常播完自行 queue_free；不改 GameState、不改面板可见性，
    ///   底层主菜单照常按状态驱动打开，画面淡出即露出主菜单；
    /// - 动效关闭（P9-D3 无障碍）时只保留黑场淡入淡出，不做推镜与标题缩放。
    /// </summary>
    public partial class BootSplash : Control
    {
        private const string HeroPath = "res://assets/boot/splash_hero.png";

        // 时间轴（秒），与主视觉的构图留白配套：先出景，再出标题，停一拍后退场。
        private const float FadeInSec = 1.1f;
        private const float ZoomSec = 6.9f;
        private const float TitleStartSec = 0.85f;
        private const float TitleEndSec = 2.0f;
        private const float SubtitleStartSec = 1.5f;
        private const float SubtitleEndSec = 2.5f;
        private const float HoldSec = 6.0f;
        private const float FadeOutSec = 0.9f;
        private const float SkipFadeSec = 0.35f;

        private static readonly Color BlackTone = new(0.012f, 0.016f, 0.030f);

        private ColorRect _black = null!;
        private TextureRect _hero = null!;
        private ColorRect _accent = null!;
        private Label _title = null!;
        private Label _subtitle = null!;
        private Label _skipHint = null!;

        private float _elapsed;
        private float _exitElapsed = -1f;
        private float _exitDuration = FadeOutSec;

        /// <summary>在 Panels 画布上装一块全屏启动画面（调用方无需持有，播完自毁）。</summary>
        public static BootSplash Attach(CanvasLayer panels)
        {
            var splash = new BootSplash { Name = "BootSplash", ZIndex = 100 };
            panels.AddChild(splash);
            return splash;
        }

        public override void _Ready()
        {
            // CanvasLayer 不是 Control：挂在它下面的 Control 不会按锚点拿到父级尺寸（实测 0×0，
            // 全屏件因此不显示）。这里显式按视口可见区定尺寸，并跟随窗口拉伸。
            AnchorLeft = 0f; AnchorTop = 0f; AnchorRight = 0f; AnchorBottom = 0f;
            Position = Vector2.Zero;
            ApplyViewportSize();
            GetViewport().SizeChanged += ApplyViewportSize;
            // 启动期间吞掉鼠标/键盘：底下的主菜单按钮不该在画面还没露出来时被点到。
            MouseFilter = MouseFilterEnum.Stop;

            var hero = GD.Load<Texture2D>(HeroPath);
            if (hero == null)
            {
                // 图未导入时不静默黑屏：直接退场，主菜单照常出现。
                GD.PrintErr($"[BootSplash] 缺少主视觉 {HeroPath}，启动画面已跳过");
                QueueFree();
                return;
            }

            _hero = new TextureRect
            {
                Name = "Hero",
                Texture = hero,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            _hero.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(_hero);

            _black = new ColorRect
            {
                Name = "Black",
                Color = new Color(BlackTone.R, BlackTone.G, BlackTone.B, 1f),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            _black.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(_black);

            // 标题落在主视觉右侧的干净夜空区（图占左 60%），不用压暗整屏。
            _accent = new ColorRect
            {
                Name = "Accent",
                Color = HudTheme.Accent,
                MouseFilter = MouseFilterEnum.Ignore,
                PivotOffset = Vector2.Zero,
            };
            HudTheme.PlaceTopLeft(_accent, 1186f, 430f, 76f, 3f);
            _accent.Modulate = new Color(1f, 1f, 1f, 0f);
            AddChild(_accent);

            _title = HudTheme.MakeLabel("Title", 96, HorizontalAlignment.Left);
            _title.AddThemeFontOverride("font", HudTheme.CreateDisplayFont());
            HudTheme.PlaceTopLeft(_title, 1184f, 452f, 700f, 132f);
            _title.Text = "住校手记";
            _title.AddThemeConstantOverride("outline_size", 12);
            _title.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.55f));
            _title.Modulate = new Color(1f, 1f, 1f, 0f);
            AddChild(_title);

            _subtitle = HudTheme.MakeLabel("Subtitle", 20, HorizontalAlignment.Left);
            HudTheme.PlaceTopLeft(_subtitle, 1190f, 604f, 640f, 34f);
            _subtitle.Text = "一个学期，一点一点渗进来的日常";
            _subtitle.AddThemeColorOverride("font_color", new Color(0.72f, 0.76f, 0.80f, 1f));
            _subtitle.AddThemeConstantOverride("outline_size", 6);
            _subtitle.Modulate = new Color(1f, 1f, 1f, 0f);
            AddChild(_subtitle);

            _skipHint = HudTheme.MakeLabel("SkipHint", 13, HorizontalAlignment.Right);
            HudTheme.PlaceBottomRight(_skipHint, 56f, 44f, 240f, 22f);
            _skipHint.Text = "任意键跳过";
            _skipHint.AddThemeColorOverride("font_color", new Color(0.70f, 0.74f, 0.78f, 1f));
            _skipHint.Modulate = new Color(1f, 1f, 1f, 0f);
            AddChild(_skipHint);
        }

        public override void _ExitTree()
        {
            if (IsInstanceValid(this))
            {
                var viewport = GetViewport();
                if (viewport != null)
                    viewport.SizeChanged -= ApplyViewportSize;
            }
        }

        private void ApplyViewportSize()
        {
            Size = GetViewport().GetVisibleRect().Size;
        }

        public override void _Process(double delta)
        {
            _elapsed += (float)delta;

            if (_exitElapsed >= 0f)
            {
                _exitElapsed += (float)delta;
                float progress = Mathf.Clamp(_exitElapsed / _exitDuration, 0f, 1f);
                Modulate = new Color(1f, 1f, 1f, 1f - progress);
                if (progress >= 1f)
                    QueueFree();
                return;
            }

            if (_hero == null)
                return; // _Ready 已退场（缺图），本帧起不再动

            bool motion = HudTheme.MotionEnabled;

            _black.Color = new Color(BlackTone.R, BlackTone.G, BlackTone.B,
                1f - EaseOutCubic(Mathf.Clamp(_elapsed / FadeInSec, 0f, 1f)));

            float zoom = motion
                ? Mathf.Lerp(1.07f, 1.0f, EaseOutCubic(Mathf.Clamp(_elapsed / ZoomSec, 0f, 1f)))
                : 1f;
            ApplyZoom(_hero, zoom);

            float title = Ramp(_elapsed, TitleStartSec, TitleEndSec);
            _accent.Modulate = new Color(1f, 1f, 1f, title);
            _accent.Scale = motion ? new Vector2(Mathf.Max(0.01f, title), 1f) : Vector2.One;
            _title.Modulate = new Color(1f, 1f, 1f, title);
            ApplyZoom(_title, motion ? Mathf.Lerp(1.03f, 1f, EaseOutCubic(title)) : 1f);

            float subtitle = Ramp(_elapsed, SubtitleStartSec, SubtitleEndSec);
            _subtitle.Modulate = new Color(1f, 1f, 1f, subtitle);

            float hint = Mathf.Min(Ramp(_elapsed, 1.2f, 1.8f), 1f - Ramp(_elapsed, 4.2f, 4.8f));
            _skipHint.Modulate = new Color(1f, 1f, 1f, Mathf.Max(0f, hint) * 0.55f);

            if (_elapsed >= HoldSec)
                BeginExit(FadeOutSec);
        }

        public override void _Input(InputEvent @event)
        {
            if (_exitElapsed >= 0f)
                return;

            bool press = @event is InputEventKey { Pressed: true }
                         or InputEventMouseButton { Pressed: true }
                         or InputEventScreenTouch { Pressed: true };
            if (!press)
                return;

            // 跳过键不落到下层：这一次按键只用于退场，主菜单不会同时被触发。
            GetViewport().SetInputAsHandled();
            BeginExit(SkipFadeSec);
        }

        private void BeginExit(float duration)
        {
            if (_exitElapsed >= 0f)
                return;
            _exitDuration = duration;
            _exitElapsed = 0f;
        }

        /// <summary>以控件中心为轴缩放（改尺寸后重算轴心，窗口拉伸也成立）。</summary>
        private static void ApplyZoom(Control control, float zoom)
        {
            control.PivotOffset = control.Size / 2f;
            control.Scale = new Vector2(zoom, zoom);
        }

        /// <summary>区间内的线性进度（夹到 0..1）。</summary>
        private static float Ramp(float t, float start, float end)
        {
            if (end <= start)
                return t >= start ? 1f : 0f;
            return Mathf.Clamp((t - start) / (end - start), 0f, 1f);
        }

        private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
    }
}
