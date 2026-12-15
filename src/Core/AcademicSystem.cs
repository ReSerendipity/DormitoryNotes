using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 学业与考试系统（A1 / F-0013-A1）。挂在 GameManager 下随其常驻。
    ///
    /// 两件事：
    /// ①**学业分慢涨积累**（拍板 A：时段驱动、无位置门控）：
    ///   每完整上课时段（早课→午餐 / 午课→放学）+GradeGainPerClassPeriod，
    ///   晚自习每完整 30 分钟 +GradeGainPerSelfStudyHalfHour（封顶 GradeScoreMax）。
    ///   周日无午课（GetPeriod 按星期覆写为自由活动），必须按星期挡掉，否则周日白拿学分。
    /// ②**考试结算**：考试日（ExamRules.GetExamFor）放学时（AfternoonClass→FreeTime，17:30）
    ///   幂等结算一次——学业分取整定档、记入历史、通知。按 Day 判重（历史即账本）。
    ///
    /// 划界：排名公布与压力联动归 A2；不及格后果链归 A3；
    /// 通知只报分数与档位，不承诺尚未实现的后果。
    ///
    /// 存档：GradeScore + ExamHistory 走 Collect/Apply 事件自报告。
    /// Godot 迁移注记（P1a 第 5 批）：MonoBehaviour → Node；OnEnable/OnDisable → _EnterTree/_ExitTree；
    /// Debug.Log → GD.Print；SceneSetupProbe 为 Unity 场景管理专属，不迁移；
    /// Mathf.Min → Godot Mathf。
    /// </summary>
    public partial class AcademicSystem : Node
    {
        public static AcademicSystem? Instance { get; private set; }

        private float _grade = GameConstants.GradeScoreStart;
        private int _currentDay = 1;                        // 由 DayChangedEvent 缓存（流水/幂等记账用）
        private Weekday _currentWeekday = Weekday.Monday;   // 同上（周日无午课的挡板用）
        private readonly List<ExamRecordSaveData> _history = new();

        public float Grade => _grade;
        public int HistoryCount => _history.Count;

        /// <summary>最近一次考试的取整得分（无历史时为 0）。供电话走向/排名重算等外部查询。</summary>
        public int LastExamScore
        {
            get { return _history.Count > 0 ? _history[_history.Count - 1].Score : 0; }
        }

        public override void _Ready()
        {
            Instance = this;
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimeChangedEvent>(OnTimeChanged);
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);
            if (Instance == this)
                Instance = null; // Godot 迁移注记：对应 Unity OnDestroy 后引擎 null 化
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<TimeChangedEvent>(OnTimeChanged);
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            _currentDay = e.NewDay;
            _currentWeekday = e.NewWeekday;
        }

        private void OnTimeChanged(TimeChangedEvent e)
        {
            // 晚自习每完整 30 分钟（18:30=1110 起，含收尾的 21:30=1290，每晚 6 个 = +0.6）
            if (e.CurrentTime > 1110 && e.CurrentTime <= 1290
                && (e.CurrentTime - 1110) % 30 == 0)
            {
                AddGrade(GameConstants.GradeGainPerSelfStudyHalfHour);
            }
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            // 上课时段学分：早课结束（→午餐）
            if (e.NewPeriod == TimePeriod.Lunch && e.OldPeriod == TimePeriod.MorningClass)
            {
                AddGrade(GameConstants.GradeGainPerClassPeriod);
                TrySettleExam(atDayEnd: false);
                return;
            }

            // 午课结束（→放学）。周日下午没有午课（GetPeriod 按星期把 14:00-17:30 覆写为自由活动），
            // 但 AfternoonClass→FreeTime 的转换在该边界照样会发——必须按星期挡掉，否则周日白拿学分。
            if (e.NewPeriod == TimePeriod.FreeTime && e.OldPeriod == TimePeriod.AfternoonClass)
            {
                if (_currentWeekday != Weekday.Sunday)
                    AddGrade(GameConstants.GradeGainPerClassPeriod);

                // 考试结算：考试日放学时（17:30）幂等结算一次；期末大考只认这一班岗
                TrySettleExam(atDayEnd: true);
            }
        }

        private void AddGrade(float amount)
        {
            _grade = Mathf.Min(GameConstants.GradeScoreMax, _grade + amount);
        }

        private bool IsSettled(int day)
        {
            return _history.Exists(r => r.Day == day);
        }

        private void TrySettleExam(bool atDayEnd)
        {
            if (!ExamRules.IsExamDay(_currentDay))
                return;

            if (IsSettled(_currentDay))
                return;

            ExamKind kind = ExamRules.GetExamFor(_currentDay);

            // 期末大考固定在放学 17:30（AfternoonClass→FreeTime）出分；
            // 午课结束 12:00 的结算点只放行小考，避免期末在中午提前开结局面板。
            // v0.2：高考那一场（Gaokao）同理，只在日末估分一次。
            if ((kind == ExamKind.FinalExam || kind == ExamKind.Gaokao) && !atDayEnd)
                return;

            int score = ExamRules.ExamScore(_grade);
            GradeBand band = ExamRules.GradeBandOf(score);

            _history.Add(new ExamRecordSaveData { Day = _currentDay, Kind = (int)kind, Score = score });

            // 排名（A2）：纯函数可重算——同学分数确定性生成 + 玩家分在历史里，零存档改动。
            // "排名倒退"用上一次考试的名次比对（历史按天正序，倒数第二条即上次）。
            int rank = RankRules.RankOf(score, _currentDay);
            bool rankDropped = false;
            if (_history.Count >= 2)
            {
                ExamRecordSaveData prev = _history[_history.Count - 2];
                int prevRank = RankRules.RankOf(prev.Score, prev.Day);
                rankDropped = rank > prevRank;
            }

            // 压抑（§4.3.2 学业高压节点）：大考揭晓 +4、排名倒退再 +3、周测不压、提升不减压
            int pressureDelta = RankRules.PressureDeltaFor(kind, rankDropped);
            if (pressureDelta > 0)
            {
                GameManager? gm = GameManager.Instance;
                if (gm != null && gm.Pressure != null)
                    gm.Pressure.AddPressure(pressureDelta,
                        rankDropped ? "成绩揭晓，排名倒退" : "成绩揭晓");
            }

            // 社交（被夸奖/被嘲笑）：按档位算好的信任增量交 DialogueSystem 应用（同 B3 划界）
            EventBus.Publish(new ExamRankedEvent(_currentDay, (int)kind, rank,
                RankRules.TrustDeltaFor(band)));

            // 不及格后果链（A3，GDD §3.4）：锁走 PunishmentSystem 的非违规入口（AddFreeSlotLocks），
            // 与违规锁同池子同消耗同落档，不把不及格混进违规分（§3.5 语义不污染）。
            // 压抑不加：A2 的"成绩揭晓 +4"已覆盖本次压力事件，同一件事不罚两遍。
            string consequenceText = "";
            if (band == GradeBand.Fail)
            {
                PunishmentSystem? pun = GameManager.Instance != null
                    ? GameManager.Instance.Punishment
                    : null;
                if (pun != null)
                {
                    pun.AddFreeSlotLocks(ExamRules.FailLocksFor(kind), "不及格补课");
                    consequenceText = kind == ExamKind.WeeklyTest
                        ? "班主任要你放学去办公室谈话，接下来的自由时段到补课室抄写。"
                        : "考成这样，班主任已经联系家长了——接下来的自由时段全部补课，别想出去。";
                }
            }
            else if (band == GradeBand.Pass)
            {
                consequenceText = "放学后去班主任办公室一趟。";
            }

            string rankText = rankDropped ? $"，比上次退了（现第 {rank} 名）" : $"，班级第 {rank} 名";
            EventBus.Publish(new NoticeEvent(
                $"{ExamName(kind)}成绩出来了：{score} 分（{BandName(band)}）{rankText}。{consequenceText}"));
            GD.Print($"[Academic] {ExamName(kind)}结算：{score} 分（{BandName(band)}），" +
                     $"班级第 {rank} 名，学业分 {_grade:0.#}");
        }

        private static string ExamName(ExamKind kind)
        {
            switch (kind)
            {
                case ExamKind.MockExam:    return "摸底考";
                case ExamKind.WeeklyTest:  return "周测";
                case ExamKind.MonthlyExam: return "一模";
                case ExamKind.Midterm:     return "期中考试";
                case ExamKind.FinalExam:   return "期末考试";
                case ExamKind.Gaokao:      return "高考";
                default:                   return "考试";
            }
        }

        private static string BandName(GradeBand band)
        {
            switch (band)
            {
                case GradeBand.Excellent: return "优秀";
                case GradeBand.Good:      return "良好";
                case GradeBand.Pass:      return "及格";
                default:                  return "不及格";
            }
        }

        /// <summary>DebugTool / 测试夹具：直接设定学业分（钳 0-封顶）。</summary>
        public void DebugSetGrade(float value)
        {
            _grade = ExamRules.ClampGrade(value);
        }

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.GradeScore = _grade;
            e.Data.ExamHistory = new List<ExamRecordSaveData>(_history);
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data == null)
                return;

            _grade = ExamRules.ClampGrade(e.Data.GradeScore);
            _history.Clear();
            if (e.Data.ExamHistory != null)
                _history.AddRange(e.Data.ExamHistory);

            // 读档后同步日历缓存：RestoreProgress 刻意不发 DayChangedEvent，
            // 若不同步，day 8 读档后的 17:30 期末结算会拿旧缓存（day 1）判非考试日而漏考。
            GameManager? gm = GameManager.Instance;
            _currentDay = gm != null ? gm.CurrentDay : GameManager.ClampDayToSemester(e.Data.CurrentDay);
            _currentWeekday = gm != null
                ? gm.CurrentWeekday
                : (Weekday)((_currentDay - 1) % GameConstants.DaysPerWeek);
        }
    }
}
