using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 开机启动画面（2026-12-31 重做）：照片级主视觉 + 引擎内缓推与标题编排，承担「启动动画」的位置。
    ///
    /// 口径：
    /// - 主视觉是北校区**1970 年代初建的老校门实照**（assets/boot/splash_hero.png，1920×1080；
    ///   来源：钟培发《飞凤山下·犹中往事(八)》，美篇；只做裁切 + 褪色胶片分级，不重绘、不生成元素）；
    ///   不引入视频编解码与额外运行时依赖；
    /// - 标题组落在左下角暗区（画面上方是真实的「上犹中学」红底金字匾额，不能压）：换 21:9 / 竖屏时标题跟着左下角走；
    /// - 只在正式 GUI 启动装一次，headless 自检/审计/截图门控不装（五门禁读数保持不变）；
    /// - 任意键/点击跳过；退场第一帧发 FadeOutStarted，主菜单的封面推镜从这一刻起算——
    ///   此前两处动画各跑各的（主菜单推镜 7.0s 整段被启动画面 6.9s 遮住），玩家只看到静止的主菜单；
    /// - 动效关闭（P9-D3 无障碍）时只保留黑场淡入淡出，不做推镜与标题缩放。
    /// </summary>
    public partial class BootSplash : Control
    {
        private const string HeroPath = "res://assets/boot/splash_hero.png";

        // 时间轴（秒）：黑场淡出 → 强调条展开 → 标题 → 副标题 → 版本号 → 停留 → 淡出
        private const float FadeInSec = 0.9f;
        private const float ZoomSec = 6.4f;
        private const float AccentStartSec = 0.8f;
        private const float AccentEndSec = 1.45f;
        private const float TitleStartSec = 1.05f;
        private const float TitleEndSec = 2.05f;
        private const float SubtitleStartSec = 1.7f;
        private const float SubtitleEndSec = 2.5f;
        private const float VersionStartSec = 1.3f;
        private const float VersionEndSec = 1.9f;
        private const float HintStartSec = 1.5f;
        private const float HintEndSec = 2.0f;
        private const float HintOutSec = 4.6f;
        private const float HintOutEndSec = 5.2f;
        private const float HoldSec = 5.2f;
        private const float FadeOutSec = 0.85f;
        private const float SkipFadeSec = 0.35f;

        // 标题组版式：整块落在左下角（1920×1080 基准）。老校门实照上方是真实的「上犹中学」金字，
        // 游戏标题让开它 —— 落在左下的湿路面暗区，与主菜单同一套 MenuSkin 构件。
        private const float TitleLeft = 64f;

        private static readonly Color BlackTone = new(0.012f, 0.016f, 0.030f);

        /// <summary>启动画面是否在位（主菜单据此决定何时播自己的封面推镜）。</summary>
        public static bool IsActive { get; private set; }

        /// <summary>退场开始（淡出第一帧）：主菜单的封面推镜与标题淡入从此刻起算。</summary>
        public static event System.Action? FadeOutStarted;

        private ColorRect _black = null!;
        private TextureRect _hero = null!;
        private Control _titleBlock = null!;
        private ColorRect _accent = null!;
        private Label _title = null!;
        private Label _subtitle = null!;
        private Label _version = null!;
        private Label _skipHint = null!;

        private float _elapsed;
        private float _exitElapsed = -1f;
        private float _exitDuration = FadeOutSec;
        private bool _fadeOutSignalled;

        /// <summary>在 Panels 画布上装一块全屏启动画面（调用方无需持有，播完自毁）。</summary>
        public static BootSplash Attach(CanvasLayer panels)
        {
            var splash = new BootSplash { Name = "BootSplash", ZIndex = 100 };
            // IsActive 必须在入树前置位：AddChild 会同步触发 _Ready（缺图分支会清标志）。
            IsActive = true;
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
                IsActive = false;
                FadeOutStarted?.Invoke();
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

            // 标题块：与主菜单同一构件（MenuSkin.MakeTitleBlock）——金条 + 展示宋体大标题 + 副标题。
            // 整块落在左下角的湿路面暗区，不压画面上方那四个真实的金色校名。
            _titleBlock = MenuSkin.MakeTitleBlock(this, "TitleBlock",
                "住校手记", "一个学期，一点一点渗进来的日常", MenuSkin.TitleSizeLarge);
            HudTheme.PlaceTopLeft(_titleBlock, TitleLeft, 800f, 900f, 250f);

            _accent = _titleBlock.GetNode<ColorRect>("Accent");
            _title = _titleBlock.GetNode<Label>("Title");
            _subtitle = _titleBlock.GetNode<Label>("Subtitle");
            _accent.Modulate = new Color(1f, 1f, 1f, 0f);
            _title.Modulate = new Color(1f, 1f, 1f, 0f);
            _subtitle.Modulate = new Color(1f, 1f, 1f, 0f);

            // 版本号：原先烧在引擎启动图里（assets/boot/splash.png 已不再显示），改为运行期读设置。
            _version = MenuSkin.MakeFootnote("Version",
                "v" + ProjectSettings.GetSetting("application/config/version", "0.0.0").ToString(),
                HorizontalAlignment.Left);
            HudTheme.PlaceBottomLeft(_version, TitleLeft, 44f, 220f, 22f);
            AddChild(_version);

            _skipHint = MenuSkin.MakeFootnote("SkipHint", "任意键跳过", HorizontalAlignment.Right);
            HudTheme.PlaceBottomRight(_skipHint, TitleLeft, 44f, 240f, 22f);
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
            IsActive = false;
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

            // 强调条：横向展开（轴心在左缘），淡入。
            float accent = Ramp(_elapsed, AccentStartSec, AccentEndSec);
            _accent.Modulate = new Color(1f, 1f, 1f, accent);
            _accent.Scale = new Vector2(Mathf.Max(0.01f, accent), 1f);

            // 标题：淡入 + 轻微上浮收位（无动效时只留淡入）。
            float title = Ramp(_elapsed, TitleStartSec, TitleEndSec);
            _title.Modulate = new Color(1f, 1f, 1f, title);
            float lift = motion ? Mathf.Lerp(1.03f, 1.0f, EaseOutCubic(title)) : 1f;
            ApplyZoom(_title, lift);

            float subtitle = Ramp(_elapsed, SubtitleStartSec, SubtitleEndSec);
            _subtitle.Modulate = new Color(1f, 1f, 1f, subtitle);

            float version = Ramp(_elapsed, VersionStartSec, VersionEndSec);
            _version.Modulate = new Color(1f, 1f, 1f, version);

            float hint = Mathf.Min(Ramp(_elapsed, HintStartSec, HintEndSec),
                1f - Ramp(_elapsed, HintOutSec, HintOutEndSec));
            _skipHint.Modulate = new Color(1f, 1f, 1f, Mathf.Max(0f, hint) * 0.6f);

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

            // 淡出第一帧就通知主菜单：它的封面推镜与标题淡入从这一刻起算，
            // 双方叠在一起做交叉过渡，而不是各跑各的时间轴。
            if (!_fadeOutSignalled)
            {
                _fadeOutSignalled = true;
                FadeOutStarted?.Invoke();
            }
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
