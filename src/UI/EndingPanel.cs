using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 结局面板的可视节点束（M7AM 页面重设计）。建造器负责布局与样式，
    /// 面板只负责把判定结果写进对应标签；Basis 保留为完整判定快照（自检/读屏兼容），
    /// 视觉上的四项数值由 PressureValue/SanityValue/RankValue/SocialValue 四张卡承载。
    /// </summary>
    public sealed class EndingPanelView
    {
        public Control Host = null!;
        public Control PanelRoot = null!;
        public Label Title = null!;
        public Label Basis = null!;
        public Label Body = null!;
        public Label TrackTag = null!;
        public Label PressureValue = null!;
        public Label PressureCaption = null!;
        public Label SanityValue = null!;
        public Label SanityCaption = null!;
        public Label RankValue = null!;
        public Label RankCaption = null!;
        public Label SocialValue = null!;
        public Label SocialCaption = null!;
        public Label ClueText = null!;
        public Button ContinueButton = null!;
    }

    /// <summary>
    /// 结局面板（SYS-01b / 设计稿 §1~§3，P1e 第 15 批直迁）：
    /// 期末考试出分 → EndingRules.Resolve 判定 → 全屏遮罩展示结局标题、
    /// 四项数值快照与占位正文 → 「返回主菜单」结束页。
    ///
    /// 触发挂点：AcademicSystem 在期末大考结算时广播的 ExamRankedEvent（Kind=FinalExam）。
    /// 判定线常量与判定表全在 EndingRules，本类只读 Manager 当前值并跟踪会话峰值/谷值，
    /// **零数值改动**。文案为占位（EndingContent「占位文案候用户审改」）；E5 真相轨不判定、不展示。
    ///
    /// Godot 迁移注记：PlayerPrefs → ConfigFile（user://ending_state.cfg，键名照搬
    /// EndingFlowRules——存档方案 A「不进 SaveData」语义同源）；MonoBehaviour→Control；
    /// Awake 置 Instance → _Ready；Start 的 EnsureBaseline → Bind 尾（_Ready 早于 Bind，
    /// DialoguePanel/SettingsPanel 同款时序坑）；Cursor → Input.MouseMode（headless 跳过）。
    /// 社交账本：P2 场景接线·块 4（第 31 批）起接 SocialEventDirector.TriggeredCount——
    /// 源仓「Instance != null ? TriggeredCount : 0」的 null 回退分支保留为 Director
    /// 缺席兜底（OnExamRanked 内，自检各段不挂 Director 时取 0 同前）。
    /// M7AM：页面视觉重排，判定/持久化/回主菜单逻辑零变化；ContinueButton 增加
    /// 真实 Viewport 点击自检与打开时聚焦，键盘/鼠标都能收尾。
    /// </summary>
    public partial class EndingPanel : Control
    {
        private EndingPanelView? _view;

        private const string PrefsPath = "user://ending_state.cfg";
        private const string PrefsSection = "ending";

        public static EndingPanel? Instance { get; private set; }

        private bool _isOpen;
        public bool IsOpen => _isOpen;
        public EndingTrack LastTrack { get; private set; } = EndingTrack.E3_Ordinary;

        public bool HasReached => PrefsGetInt(EndingFlowRules.ReachedKey, 0) == 1;

        private float _pressurePeak;
        private float _sanityMin = GameConstants.MaxSanity;
        private bool _baselineReady;

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<ExamRankedEvent>(OnExamRanked);
            EventBus.Unsubscribe<PressureValueChangedEvent>(OnPressureChanged);
            EventBus.Unsubscribe<SanityChangedEvent>(OnSanityChanged);
            if (Instance == this)
                Instance = null;
        }

        public void Bind(EndingPanelView view)
        {
            _view = view;

            // 信号订阅在 Bind 尾（_Ready 早于 Bind 的既证时序坑）；源仓 Awake 的
            // 默认隐藏由建造器 Bind 后补
            if (view.ContinueButton != null)
                view.ContinueButton.Pressed += ContinueToMainMenu;
            EventBus.Subscribe<ExamRankedEvent>(OnExamRanked);
            EventBus.Subscribe<PressureValueChangedEvent>(OnPressureChanged);
            EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged);

            EnsureBaseline(); // 源仓 Start 里的基线初始化
            if (view.PanelRoot != null)
                view.PanelRoot.Visible = false;
            // host 是全屏模态层；隐藏时必须连 host 一起收起，否则 MouseFilter=Stop
            // 会在结局关闭后继续吞掉主菜单/暂停页的鼠标点击。
            view.Host.Visible = false;
        }

        /// <summary>
        /// 会话峰值/谷值基线：Manager 本身不记 peak/min，故面板从场景初始读数起跟踪事件。
        /// 读档重进只从读档值起算——设计稿 §3 接受“读旧档重演判定”的代价。
        /// </summary>
        private void EnsureBaseline()
        {
            if (_baselineReady)
                return;

            GameManager? gm = GameManager.Instance;
            if (gm == null)
                return;

            _pressurePeak = gm.Pressure != null ? gm.Pressure.PressureValue : 0f;
            _sanityMin = gm.Sanity != null ? gm.Sanity.Sanity : GameConstants.MaxSanity;
            _baselineReady = true;
        }

        private void OnPressureChanged(PressureValueChangedEvent e)
        {
            EnsureBaseline();
            if (e.NewValue > _pressurePeak)
                _pressurePeak = e.NewValue;
        }

        private void OnSanityChanged(SanityChangedEvent e)
        {
            EnsureBaseline();
            if (e.NewValue < _sanityMin)
                _sanityMin = e.NewValue;
        }

        private void OnExamRanked(ExamRankedEvent e)
        {
            if (!EndingFlowRules.ShouldOpen(HasReached, (ExamKind)e.Kind))
                return;

            EnsureBaseline();

            GameManager? gm = GameManager.Instance;
            if (gm != null)
            {
                if (gm.Pressure != null)
                    _pressurePeak = Mathf.Max(_pressurePeak, gm.Pressure.PressureValue);
                if (gm.Sanity != null)
                    _sanityMin = Mathf.Min(_sanityMin, gm.Sanity.Sanity);
            }

            // ACCOUNTS-01：两本运行期账本——社交（P2 场景接线·块 4 起接
            // SocialEventDirector.TriggeredCount，Director 缺席走源仓 null 回退取 0）；
            // 翻墙取学期末尾三天（高考日 day19~21）的日账。
            int socialEventCount = NPC.SocialEventDirector.Instance != null
                ? NPC.SocialEventDirector.Instance.TriggeredCount
                : 0;
            EndingRules.FinalWeekDayRange(out int firstDay, out int lastDay);
            int wallClimbCount = gm != null && gm.Violation != null
                ? gm.Violation.CountClimbsInDays(firstDay, lastDay)
                : 0;
            int trueClues = Core.ClueSystem.Instance?.TrueCollectedCount ?? 0;
            // T4（v0.2 设定补齐）：E2 还要"至少 2 名室友信任 ≥70"——信任账本在 DialogueSystem，
            // 这里现取三名室友的信任值传给纯判定类（缺系统时按 0 人过线，E2 自然不中）。
            NPC.DialogueSystem? dialogue = NPC.DialogueSystem.Instance;
            int trustedRoommates = dialogue != null
                ? EndingRules.CountTrustedRoommates(
                    dialogue.GetTrust("roommate_a"),
                    dialogue.GetTrust("roommate_b"),
                    dialogue.GetTrust("roommate_c"))
                : 0;
            EndingTrack track = EndingRules.Resolve(
                _pressurePeak, _sanityMin,
                EndingRules.ExamRankPercent(e.Rank), socialEventCount, wallClimbCount,
                trueClues, trustedRoommates);

            ShowEnding(track, _pressurePeak, _sanityMin, e.Rank, socialEventCount);
        }

        /// <summary>展示指定结局（3e-4 起 E5 臆想回响为正式轨，照常展示）。</summary>
        public void ShowEnding(EndingTrack track, float pressurePeak, float sanityMin,
            int rank, int socialCount)
        {
            _isOpen = true;
            LastTrack = track;

            EndingPanelView? view = _view;
            if (view != null)
            {
                view.Title.Text = EndingContent.TitleFor(track);
                view.Basis.Text = EndingContent.BasisText(pressurePeak, sanityMin, rank, socialCount);
                view.Body.Text = EndingContent.BodyFor(track);
                view.TrackTag.Text = EndingContent.TagFor(track);

                int total = GameConstants.ClassSize + 1;
                int safeRank = Mathf.Clamp(rank, 1, total);
                view.PressureValue.Text = $"{pressurePeak:0.#}";
                view.PressureCaption.Text = $"最沉的时候 · 到 {EndingRules.CollapsePressureLine:0} 就撑不住";
                view.SanityValue.Text = $"{sanityMin:0.#}";
                view.SanityCaption.Text = $"最清醒的时候 · 低到 {EndingRules.CollapseSanityLine:0} 就乱";
                view.RankValue.Text = $"{safeRank} / {total}";
                view.RankCaption.Text = $"名次 · 全班 {total} 人";
                view.SocialValue.Text = $"{socialCount}";
                view.SocialCaption.Text = "和人说过话 · 次";
                view.ClueText.Text = Core.ClueSystem.Instance != null
                    ? Core.ClueSystem.Instance.BasisText()
                    : "线索证据：暂无记录";

                view.Host.Visible = true;
                view.PanelRoot.Visible = true;
                if (DisplayServer.GetName() != "headless" && view.ContinueButton.IsInsideTree())
                    view.ContinueButton.GrabFocus();
            }

            Persist(track, pressurePeak, sanityMin, rank, socialCount);

            GameManager.Instance?.ChangeState(GameState.Cutscene);

            if (DisplayServer.GetName() != "headless")
                Input.MouseMode = Input.MouseModeEnum.Visible;
        }

        /// <summary>
        /// 键盘兜底：按钮已获焦时 Enter 由 Button 自身处理；焦点丢失时仍允许
        /// ui_accept 收尾。鼠标真实点击走 Button.Pressed，不在本处模拟。
        /// </summary>
        public override void _UnhandledInput(InputEvent @event)
        {
            if (!_isOpen)
                return;
            if (@event.IsActionPressed("ui_accept"))
            {
                ContinueToMainMenu();
                GetViewport().SetInputAsHandled();
            }
        }

        private static void Persist(EndingTrack track, float pressurePeak, float sanityMin,
            int rank, int socialCount)
        {
            var cfg = new ConfigFile();
            cfg.Load(PrefsPath); // 首次落盘前文件不存在，忽略载入结果
            cfg.SetValue(PrefsSection, EndingFlowRules.ReachedKey, 1);
            cfg.SetValue(PrefsSection, EndingFlowRules.TrackKey, (int)track);
            cfg.SetValue(PrefsSection, EndingFlowRules.PressurePeakKey, pressurePeak);
            cfg.SetValue(PrefsSection, EndingFlowRules.SanityMinKey, sanityMin);
            cfg.SetValue(PrefsSection, EndingFlowRules.RankKey, rank);
            cfg.SetValue(PrefsSection, EndingFlowRules.SocialCountKey, socialCount);
            cfg.Save(PrefsPath);
        }

        private static int PrefsGetInt(string key, int @default)
        {
            var cfg = new ConfigFile();
            if (cfg.Load(PrefsPath) != Error.Ok)
                return @default;
            return (int)cfg.GetValue(PrefsSection, key, @default);
        }

        private static float PrefsGetFloat(string key, float @default)
        {
            var cfg = new ConfigFile();
            if (cfg.Load(PrefsPath) != Error.Ok)
                return @default;
            return (float)cfg.GetValue(PrefsSection, key, @default);
        }

        /// <summary>主菜单「继续」读到结局标记时重演展示（不重新判定、不改数值）。</summary>
        public void Replay()
        {
            if (!EndingFlowRules.ShouldReplay(HasReached))
                return;

            var track = (EndingTrack)PrefsGetInt(EndingFlowRules.TrackKey,
                (int)EndingTrack.E3_Ordinary);
            // E5-R1（2026-11-19 拍板）：E5 臆想回响为正式轨，重演不再挡回
            //（旧挡回残留使 day8 判 E5 后主菜单重演静默不展示）。

            ShowEnding(track,
                PrefsGetFloat(EndingFlowRules.PressurePeakKey, 0f),
                PrefsGetFloat(EndingFlowRules.SanityMinKey, GameConstants.MaxSanity),
                PrefsGetInt(EndingFlowRules.RankKey, 1),
                PrefsGetInt(EndingFlowRules.SocialCountKey, 0));
        }

        /// <summary>「返回主菜单」：收起面板回主菜单，结局标记保留供「继续」重演。</summary>
        public void ContinueToMainMenu()
        {
            _isOpen = false;
            if (_view != null)
            {
                _view.PanelRoot.Visible = false;
                _view.Host.Visible = false;
                if (_view.ContinueButton.IsInsideTree())
                    _view.ContinueButton.ReleaseFocus();
            }

            GameManager.Instance?.ReturnToMainMenu();
        }

        /// <summary>新开局清掉上一轮结局标记与快照，避免旧结局串到新周目。</summary>
        public static void ClearEndingState()
        {
            var cfg = new ConfigFile();
            if (cfg.Load(PrefsPath) != Error.Ok)
                return; // 无文件＝无标记，等价已清（避免引擎打 nonexistent section 错误）
            if (cfg.HasSection(PrefsSection))
                cfg.EraseSection(PrefsSection);
            cfg.Save(PrefsPath);
        }
    }
}
