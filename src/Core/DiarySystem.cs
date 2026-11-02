using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 日记系统（E3 / F-0013-E3，GDD §3.6-E：兴趣爱好如写日记——既是存档情感线索，也是自我调节手段）。
    ///
    /// 每日一篇（按 Day 判重，幂等）：条目为**情感快照**（压抑/理智/学业分的当时读数 + 自动短评），
    /// 即 GDD 说的"存档情感线索"——后续剧情系统可读这份历史回看玩家的心路；写日记本身回理智
    /// +DiarySanityGain（自我调节手段，§4.2 极少数可降低压抑/回理智的合法途径之一）。
    ///
    /// 存档：DiaryEntries 走 Collect/Apply 事件自报告（v9，ADR-0004）。
    /// 上限 DaysPerMonth*5 防异常膨胀（正常一学期 ≤126 条）。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：MonoBehaviour→Node；Instance 单例先例同
    /// MoneySystem；AcademicSystem.Instance 静态引用直用（已迁接口一致）；
    /// SceneSetupProbe.HasDiary 不迁移（P1a 注记先例）。
    /// </summary>
    public partial class DiarySystem : Node
    {
        public static DiarySystem? Instance { get; private set; }

        private readonly List<DiaryEntrySaveData> _entries = new();
        private int _currentDay = 1;                     // 由 DayChangedEvent 缓存（同 MoneySystem 口径：
        private int _currentWeekday;                     //  手动发布的换日事件在测试里也要能驱动日记日期）

        public int EntryCount => _entries.Count;

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);

            if (Instance == this)
                Instance = null;
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            _currentDay = e.NewDay;
            _currentWeekday = (int)e.NewWeekday;
        }

        /// <summary>
        /// 写今天的日记（幂等：当日已写返回 false）。日期用 DayChangedEvent 缓存钟（同 MoneySystem——
        /// 手动发布的换日事件在测试里也能驱动）；快照取 PressureManager/SanityManager/AcademicSystem
        /// 的当时读数；写完回理智 +DiarySanityGain 并广播通知。
        /// </summary>
        public bool WriteDiary()
        {
            if (_entries.Exists(e => e.Day == _currentDay))
                return false;

            GameManager? gm = GameManager.Instance;
            float pressure = gm != null && gm.Pressure != null ? gm.Pressure.PressureValue : 0f;
            float sanity = gm != null && gm.Sanity != null ? gm.Sanity.Sanity : 0f;
            int grade = gm != null && AcademicSystem.Instance != null
                ? AcademicSystem.Instance.LastExamScore
                : 0;

            _entries.Add(new DiaryEntrySaveData
            {
                Day = _currentDay,
                Weekday = _currentWeekday,
                Pressure = pressure,
                Sanity = sanity,
                Note = DiaryNote(pressure, sanity, grade),
            });
            TrimIfOverflow();

            if (gm != null && gm.Sanity != null)
                gm.Sanity.Restore(GameConstants.DiarySanityGain, "写日记");

            EventBus.Publish(new NoticeEvent(
                $"日记写好了（第 {_currentDay} 天）。把心事落在纸上，心里松快了一点（理智 +{GameConstants.DiarySanityGain:0}）。"));
            return true;
        }

        /// <summary>自动短评（情感线索：按当时三档读数生成一行，后续剧情系统可读）。</summary>
        private static string DiaryNote(float pressure, float sanity, int grade)
        {
            string mood = pressure >= 60f ? "胸口像压了块石头"
                : pressure >= 30f ? "有点闷，但还撑得住"
                : "难得的平静";
            return $"压抑 {pressure:0.#}，理智 {sanity:0.#}，最近考试 {grade} 分——{mood}。";
        }

        /// <summary>条目封顶（异常膨胀兜底；正常一学期 ≤126 条，远达不到）。</summary>
        private void TrimIfOverflow()
        {
            int cap = GameConstants.DaysPerMonth * 5;
            while (_entries.Count > cap)
                _entries.RemoveAt(0);
        }

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.DiaryEntries = new List<DiaryEntrySaveData>(_entries);
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data == null)
                return;

            _entries.Clear();
            if (e.Data.DiaryEntries != null)
                _entries.AddRange(e.Data.DiaryEntries);
        }
    }
}
