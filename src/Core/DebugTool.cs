using System.Text;
using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 调试工具。用快捷键即时操控压抑值/理智/时间，
    /// 否则走完一天需要 24 分钟现实时间，无法快速体验分档效果。
    /// 仅在开发态生效（Unity：Editor/Development Build → Godot：OS.IsDebugBuild，
    /// 搭建工具据此门控挂树，release 出货不装本组件）。
    ///
    /// Godot 迁移注记（P2 直迁批，第 37 批）：MonoBehaviour→Node；OnGUI 布局区→
    /// CanvasLayer+Label 承载 DescribeOverlay() 文本（内容行逐字， GUILayout 样式→
    /// Label 主题简化）；键读取→_Process 物理键沿检测（P1b 先例）。每个快捷键动作
    /// 抽成公开 Debug* 方法——键轮询薄壳与 headless 自检直驱共用同一真源
    ///（P1d DebugAdvance 先例，不旁路判定）。判定逻辑逐字直迁。
    /// </summary>
    public partial class DebugTool : Node
    {
        private float _pressureStep = 10f;
        private float _sanityStep = 30f;
        // 玩家试玩时默认不显示调试浮层；F12 随时打开。
        // headless 自检仍默认可见（P2t/P2i 的既有断言依赖这一口径）。
        private bool _showOverlay = DisplayServer.GetName() == "headless";

        /// <summary>开发态门（Unity Editor/Development Build 的 Godot 对应物）；安卓调试包不挂，避免触屏实机被调试面板挡住。</summary>
        public static bool IsDevBuild => OS.IsDebugBuild() && !OS.HasFeature("mobile") &&
                                         DisplayServer.GetName() != "android";

        // 无限体力开关的本地副本：真实状态在 PlayerStats（Core 不能引用 Player 程序集，
        // 只能靠事件通知），这里只用于面板显示与取反。
        private bool _infiniteStamina;

        // STATS-01 性能读数区（B 键开关）：FPS 滑动平均 1s＋帧时间＋分辨率。
        // 边界如实：Godot 无 UnityStats 对应公开件，不引未实证 API——渲染负载以
        // 场景静态账＋本读数帧率联合判读（源仓 B3 复评同口径）。
        private bool _showPerf;
        private float _perfAccum;
        private int _perfFrames;
        private float _fpsAvg;
        private float _frameMsAvg;

        // 音频静音的本地副本（同上：真实状态在 AudioManager，走事件）
        private bool _audioMuted;

        private CanvasLayer? _overlayLayer;
        private Label? _overlayLabel;
        private Label? _perfLabel;

        public override void _Ready()
        {
            // overlay 常建常隐（F12 切换）；Label 预建——运行期 new 中文 Label 靠系统字体，无需烘焙
            _overlayLayer = new CanvasLayer { Name = "DebugOverlay", Layer = 100 };
            AddChild(_overlayLayer);

            // 交付前验收缺陷 8：原 y=110 起排会压住左上任务弹窗（顶缘下 130，高 78）。
            // 下移到任务弹窗底缘（208）之后，两栏错行互不遮挡。
            _overlayLabel = new Label
            {
                Name = "DebugOverlayText",
                Position = new Vector2(10, 230),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            _overlayLabel.AddThemeFontSizeOverride("font_size", 13);
            _overlayLabel.AddThemeColorOverride("font_color", new Color(1f, 1f, 1f, 0.92f));
            _overlayLayer.AddChild(_overlayLabel);

            _perfLabel = new Label
            {
                Name = "DebugPerfText",
                AnchorRight = 1f,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            _perfLabel.AddThemeFontSizeOverride("font_size", 13);
            _overlayLayer.AddChild(_perfLabel);
        }

        public override void _Process(double delta)
        {
            // FPS 滑动平均：1 秒窗口结算一次（帧时间取窗口均值）
            _perfAccum += (float)delta;
            _perfFrames++;
            if (_perfAccum >= 1f)
            {
                _fpsAvg = _perfFrames / _perfAccum;
                _frameMsAvg = _perfAccum * 1000f / _perfFrames;
                _perfAccum = 0f;
                _perfFrames = 0;
            }

            if (KeyEdge(Key.F12)) DebugToggleOverlay();

            // 浮层关闭时不再抢 V/M/J/T/B 等键——这些键在正常游玩里是
            // 视角/地图/任务/静音/背包旁的常用键，调试动作只应在浮层打开时生效。
            if (!_showOverlay)
            {
                RenderOverlay();
                return;
            }

            // B 有两个源仓用途（性能读数开关 / 床位传送），但键沿每帧只能读一次：
            // 此前同一个帧连调两次 KeyEdge(Key.B)，第二次恒为 false（试玩缺陷 4）。
            bool bedKeyEdge = KeyEdge(Key.B);
            if (bedKeyEdge) DebugTogglePerf();
            if (KeyEdge(Key.Pageup)) DebugPressureUp();
            if (KeyEdge(Key.Pagedown)) DebugPressureDown();
            if (KeyEdge(Key.Home)) DebugSanityDown();
            if (KeyEdge(Key.End)) DebugSanityUp();
            if (KeyEdge(Key.Insert)) DebugAdvanceHour();
            if (KeyEdge(Key.Delete)) DebugAdvanceDay();
            if (KeyEdge(Key.M)) DebugNextWeekendDawn();
            if (KeyEdge(Key.P)) DebugTogglePause();
            if (KeyEdge(Key.V)) DebugAddViolation();
            if (KeyEdge(Key.H)) DebugToggleInfiniteStamina();
            if (KeyEdge(Key.G)) DebugAdvancePeriod();
            if (KeyEdge(Key.F6)) DebugJumpToLightsOut();
            if (KeyEdge(Key.N)) DebugTeleportToMainRoad();
            // B 的源仓第二用途：床位传送（与性能读数开关同键，源仓如此；共用同一键沿）
            if (bedKeyEdge) DebugTeleportToBed();
            if (KeyEdge(Key.T)) DebugToggleAudioMute();
            if (KeyEdge(Key.F10)) DebugForceSocialEvent();
            if (KeyEdge(Key.Y)) DebugAddDirt35();
            if (KeyEdge(Key.F8)) DebugSaveManualSlot1();
            if (KeyEdge(Key.F9)) DebugLoadAuto();
            if (KeyEdge(Key.F7)) DebugLoadManualSlot1();
            if (KeyEdge(Key.J)) DebugAddGrade5();
            if (KeyEdge(Key.K)) DebugJumpToExamDay();
            if (KeyEdge(Key.L)) DebugForceMidtermFail();

            RenderOverlay();
        }

        // ──────────────────────────────────────────────
        // 键沿检测（P1b 键盘沿检测先例：物理键，逐键状态）
        // ──────────────────────────────────────────────

        private readonly System.Collections.Generic.HashSet<Key> _pressed = new();

        private bool KeyEdge(Key key)
        {
            bool pressed = Input.IsPhysicalKeyPressed(key);
            bool edge = pressed && !_pressed.Contains(key);
            if (pressed)
                _pressed.Add(key);
            else
                _pressed.Remove(key);
            return edge;
        }

        // ──────────────────────────────────────────────
        // 调试动作（键轮询与 headless 直驱共用同一真源）
        // ──────────────────────────────────────────────

        public void DebugToggleOverlay() => _showOverlay = !_showOverlay;

        public void DebugTogglePerf() => _showPerf = !_showPerf;

        public void DebugPressureUp() =>
            GameManager.Instance?.Pressure?.AddPressure(_pressureStep, "调试");

        public void DebugPressureDown() =>
            GameManager.Instance?.Pressure?.ReducePressure(_pressureStep, "调试");

        public void DebugSanityDown() =>
            GameManager.Instance?.Sanity?.Drain(_sanityStep, "调试");

        public void DebugSanityUp() =>
            GameManager.Instance?.Sanity?.Restore(_sanityStep, "调试");

        public void DebugAdvanceHour() =>
            GameManager.Instance?.Time?.AdvanceMinutes(60);

        public void DebugAdvanceDay() =>
            GameManager.Instance?.Time?.AdvanceOneDay();

        /// <summary>跳到下一个周末日（周六/周日轮流）的清晨，验收周末日程差异。</summary>
        public void DebugNextWeekendDawn()
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null)
                return;

            int dawnMinute = GameConstants.DayStartTime + 1;
            Weekday today = gm.CurrentWeekday;
            Weekday target = today <= Weekday.Saturday ? Weekday.Saturday : Weekday.Sunday;
            if (target == today && gm.Time != null && gm.Time.CurrentTime >= dawnMinute)
                target = target == Weekday.Saturday ? Weekday.Sunday : Weekday.Saturday;
            gm.Time?.AdvanceToWeekday(target, dawnMinute);
        }

        /// <summary>只在 Playing/Paused 间切换：主菜单/对话下按 P 不应绕过状态机直接进游戏。</summary>
        public void DebugTogglePause() => GameManager.Instance?.TogglePause();

        public void DebugAddViolation() =>
            GameManager.Instance?.Violation?.AddViolation(3, "调试翻墙");

        /// <summary>H = 无限体力开关。走事件而不是直接改 PlayerStats：Core 不引用 Player 程序集。</summary>
        public void DebugToggleInfiniteStamina()
        {
            _infiniteStamina = !_infiniteStamina;
            EventBus.Publish(new InfiniteStaminaToggledEvent(_infiniteStamina));
        }

        public void DebugAdvancePeriod() =>
            GameManager.Instance?.Time?.AdvanceToNextPeriod();

        public void DebugJumpToLightsOut()
        {
            GameManager? gm = GameManager.Instance;
            // 最多推 24 段：熄灯每天必然出现，留兜底防时段表被改坏时死循环
            int safety = 0;
            while (gm != null && gm.Time != null && gm.Time.CurrentPeriod != TimePeriod.LightsOut &&
                   safety++ < 24)
                gm.Time.AdvanceToNextPeriod();
        }

        public void DebugTeleportToMainRoad()
        {
            Node3D? patrolTarget = SpawnAnchors.ResolvePlayerTransform();
            if (patrolTarget != null)
            {
                // 主干道中段：宿舍区之外且在 1 号巡逻路线必经之处
                PlayerMover.Teleport(patrolTarget, new Vector3(0f, 1f, -20f), 0f);
            }
        }

        /// <summary>床位链路（F-0014 B 期）：B 传送到床位，快捷走查「回寝室熄灯」。</summary>
        public void DebugTeleportToBed()
        {
            if (!SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? bedSpot))
                return;

            Node3D? player = SpawnAnchors.ResolvePlayerTransform();
            if (player != null && bedSpot != null)
                PlayerMover.Teleport(player, bedSpot.GlobalPosition,
                    bedSpot.RotationDegrees.Y);
        }

        /// <summary>音频静音开关（F-0012 AC6）：T 切换。</summary>
        public void DebugToggleAudioMute()
        {
            _audioMuted = !_audioMuted;
            EventBus.Publish(new AudioMuteToggledEvent(_audioMuted));
        }

        /// <summary>社交事件走查（M4·T6）：F10 强制触发池内下一条（事件化转发，Core 不引用 NPC）。</summary>
        public void DebugForceSocialEvent() =>
            EventBus.Publish(new ForceSocialEventRequestedEvent());

        /// <summary>脏衣链路（F-0013-B2）：Y 键脏衣 +35，模拟"懒洗两天"。</summary>
        public void DebugAddDirt35() => DirtSystem.Instance?.DebugAddDirt(35f);

        public void DebugSaveManualSlot1() => GameManager.Instance?.Save?.SaveToManualSlot(1);

        public void DebugLoadAuto() => GameManager.Instance?.Save?.LoadAutoSlot();

        public void DebugLoadManualSlot1() => GameManager.Instance?.Save?.LoadManualSlot(1);

        /// <summary>学业链路（F-0013-A1）：J 学业分 +5（改成绩验证定档）。</summary>
        public void DebugAddGrade5()
        {
            AcademicSystem? academic = AcademicSystem.Instance;
            academic?.DebugSetGrade((academic.Grade) + 5f);
        }

        /// <summary>K 跳到下一个考试日的清晨（考试日 00:00 后推到 05:31）。</summary>
        public void DebugJumpToExamDay()
        {
            GameManager? gm = GameManager.Instance;
            int safety = 0;
            while (gm != null && gm.Time != null && !ExamRules.IsExamDay(gm.CurrentDay) &&
                   safety++ < GameConstants.DaysPerMonth * 5)
                gm.Time.AdvanceOneDay();

            gm?.Time?.RestoreTime(GameConstants.DayStartTime + 1);
        }

        /// <summary>
        /// 学业链路·A3 验证（F-0013-A3）：L 强制模拟一次大考不及格，
        /// 直接注入自由时段锁（= ExamRules.FailLocksFor(Midterm)）。
        /// </summary>
        public void DebugForceMidtermFail()
        {
            GameManager? gm = GameManager.Instance;
            gm?.Punishment?.AddFreeSlotLocks(
                ExamRules.FailLocksFor(ExamKind.Midterm), "DebugTool 强制不及格");
        }

        // ──────────────────────────────────────────────
        // 读数面板（源仓 OnGUI 内容行逐字；Label 承载）
        // ──────────────────────────────────────────────

        public bool OverlayVisible => _showOverlay;

        private void RenderOverlay()
        {
            if (_overlayLayer == null)
                return;

            var gm = GameManager.Instance;
            if (gm == null || !_showOverlay)
            {
                if (_overlayLabel != null)
                    _overlayLabel.Visible = false;
            }
            else if (_overlayLabel != null)
            {
                _overlayLabel.Text = DescribeOverlay();
                _overlayLabel.Visible = true;
            }

            if (_perfLabel != null)
            {
                _perfLabel.Visible = _showPerf;
                if (_showPerf)
                {
                    // 复测缺陷 4：原用 ScreenGetUsableRect 读的是显示器分辨率，全屏切回窗口后
                    // 仍显示 3120×2080。源仓 Screen.width/height 的 Godot 等价是当前根窗口
                    // （视口）尺寸；每帧取真值，窗口尺寸变化后下一帧即跟随。
                    Vector2I windowSize = GetWindow().Size;
                    _perfLabel.Text = $"FPS {_fpsAvg:F0}  frame {_frameMsAvg:F1} ms  " +
                                       $"{windowSize.X}x{windowSize.Y}";
                }
            }
        }

        /// <summary>读数文本（headless 直驱口：与面板渲染共用同一真源）。</summary>
        public string DescribeOverlay()
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null)
                return string.Empty;

            var sb = new StringBuilder();
            sb.AppendLine("DEBUG");

            float pressure = gm.Pressure != null ? gm.Pressure.PressureValue : 0f;
            string pressureStage = gm.Pressure != null ? gm.Pressure.CurrentStage.ToString() : "-";
            float sanity = gm.Sanity != null ? gm.Sanity.Sanity : 0f;
            float maxSanity = gm.Sanity != null ? gm.Sanity.MaxSanity : 100f;
            string sanityTier = gm.Sanity != null ? gm.Sanity.CurrentTier.ToString() : "-";

            sb.AppendLine($"Pressure   {pressure:F1} / 100   {pressureStage}");
            sb.AppendLine($"Sanity {sanity:F1} / {maxSanity:F0}   {sanityTier}");

            string timeText = gm.Time != null
                ? $"{TimeRules.FormatTime(gm.Time.CurrentTime)} {TimeDisplayProvider.GetPeriodName(gm.Time.CurrentPeriod)}"
                : "-";
            sb.AppendLine($"Time   {timeText}  Day {gm.CurrentDay} ({gm.CurrentWeekday})");

            int violation = gm.Violation != null ? gm.Violation.ViolationScore : 0;
            string punishment = gm.Violation != null
                ? ViolationManager.GetPunishmentName(gm.Violation.PunishmentTier)
                : "-";
            sb.AppendLine($"Violation {violation}   {punishment}");

            string lockInfo = gm.Punishment != null && gm.Punishment.ConfinementActive
                ? $"{gm.Punishment.ConfinementLabel} 进行中 (余:自由×{gm.Punishment.FreeSlotLocks} 整天×{gm.Punishment.DayLocks}{(gm.Punishment.PermanentLockdown ? " 永久" : "")})"
                : "无封锁";
            sb.AppendLine($"Punish  {lockInfo}");

            AreaRegistry? reg = AreaRegistry.Instance;
            string areaKind = reg != null ? reg.CurrentKind.ToString() : "无 AreaReg";
            string areaBldg = reg != null ? reg.CurrentBuildingName ?? "校外" : "-";
            sb.AppendLine($"Area    {areaBldg}  {areaKind}");

            string manualHint = gm.Save != null && gm.Save.CanManualSave()
                ? (reg != null && reg.IsInsideDormitory() ? "楼内可存" : "楼前可存")
                : "不在宿舍范围";
            string dormDist = gm.Save != null && gm.Save.DistanceToDormitoryDoor >= 0f
                ? $"  {gm.Save.DistanceToDormitoryDoor:F1}/{gm.Save.ManualSaveRadius:F0}m"
                : string.Empty;
            sb.AppendLine($"Save    {manualHint}{dormDist}");

            ErrandManager? board = ErrandManager.Instance;
            sb.AppendLine("Errand  " + (board != null ? board.DescribeActive() : "无 ErrandManager"));

            sb.AppendLine("Bed    " + (SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? bedAnchor) && bedAnchor != null
                ? "床位 " + bedAnchor.GlobalPosition.ToString("F1")
                : "床位锚点未登记"));

            DirtSystem? dirtSys = DirtSystem.Instance;
            sb.AppendLine(dirtSys != null
                ? $"Dirt   {dirtSys.Dirt:F0}/100  [Y +35]"
                : "Dirt   缺脏衣系统");

            sb.AppendLine("Audio  静音 [" + (_audioMuted ? "ON" : "OFF") + "]（T）");

            // 情报读数（D2 最小情报载体）：听过几条 / 共几条（情报批已接线，同 Unity 口径）
            InfoSystem? infoSys = InfoSystem.Instance;
            sb.AppendLine("Info    " + (infoSys != null
                ? $"{infoSys.LearnedCount}/{infoSys.TotalCount} 条"
                : "-"));

            sb.AppendLine("-- pressure changes --");
            PressureLog? changes = gm.Pressure != null ? gm.Pressure.Changes : null;
            if (changes == null || changes.Count == 0)
            {
                sb.AppendLine("(无记录)");
            }
            else
            {
                int from = Mathf.Max(0, changes.Count - 4);
                for (int i = from; i < changes.Count; i++)
                {
                    PressureChange change = changes.Entries[i];
                    string sign = change.Delta >= 0f ? "+" : string.Empty;
                    sb.AppendLine($"D{change.Day} {sign}{change.Delta:F1} → " +
                                  $"{change.ValueAfter:F1}  {change.Reason}");
                }
            }

            sb.AppendLine("-- hotkeys --");
            sb.AppendLine("PgUp / PgDn : pressure +/-10");
            sb.AppendLine("Home / End  : sanity -30/+30");
            sb.AppendLine("Ins         : +1 hour    Del : +1 day");
            sb.AppendLine("M           : jump next weekend day (dawn)");
            sb.AppendLine("V           : +3 violation");
            sb.AppendLine("G           : advance one period");
            sb.AppendLine("F6          : jump to LightsOut  N : to main road");
            sb.AppendLine("H           : infinite stamina [" + (_infiniteStamina ? "ON" : "OFF") + "]");
            sb.AppendLine("F8 save / F9 load auto / F7 load slot1");
            sb.AppendLine("J/K/L       : 学业+5分 / 跳考试日 / 强制不及格");
            sb.AppendLine("F10         : 强制社交事件(走查事件池)");
            sb.AppendLine("P           : pause      F12 : hide");
            sb.AppendLine("B           : perf overlay [" + (_showPerf ? "ON" : "OFF") + "]");
            return sb.ToString();
        }
    }

    /// <summary>
    /// 时段显示名的轻量提供器，避免 DebugTool 依赖 UI 程序集。
    /// </summary>
    internal static class TimeDisplayProvider
    {
        public static string GetPeriodName(TimePeriod period)
        {
            return period switch
            {
                TimePeriod.Dawn => "Dawn",
                TimePeriod.MorningExercise => "Exercise",
                TimePeriod.MorningStudy => "MorningStudy",
                TimePeriod.Breakfast => "Breakfast",
                TimePeriod.MorningClass => "AM_Class",
                TimePeriod.Lunch => "Lunch",
                TimePeriod.NoonBreak => "NoonBreak",
                TimePeriod.AfternoonClass => "PM_Class",
                TimePeriod.FreeTime => "FreeTime",
                TimePeriod.EveningStudy => "EveningStudy",
                TimePeriod.DormitoryDuty => "DormitoryDuty",
                TimePeriod.DormStudy => "DormStudy",
                TimePeriod.LightsOut => "LightsOut",
                _ => "-"
            };
        }
    }
}
