namespace DormitoryNotes.Core.Events
{
    // ──────────────────────────────────────────────
    // 时间事件
    // ──────────────────────────────────────────────

    public readonly struct TimeChangedEvent
    {
        public readonly int CurrentTime; // 0-1439 分钟
        public TimeChangedEvent(int time) => CurrentTime = time;
    }

    public readonly struct TimePeriodChangedEvent
    {
        public readonly TimePeriod OldPeriod;
        public readonly TimePeriod NewPeriod;
        public TimePeriodChangedEvent(TimePeriod old, TimePeriod @new)
        {
            OldPeriod = old;
            NewPeriod = @new;
        }
    }

    public readonly struct DayChangedEvent
    {
        public readonly int NewDay;
        public readonly Weekday NewWeekday;
        public readonly int NewWeek;
        public DayChangedEvent(int day, Weekday weekday, int week)
        {
            NewDay = day;
            NewWeekday = weekday;
            NewWeek = week;
        }
    }

    // ──────────────────────────────────────────────
    // 游戏状态事件
    // ──────────────────────────────────────────────

    public readonly struct GameStateChangedEvent
    {
        public readonly GameState OldState;
        public readonly GameState NewState;
        public GameStateChangedEvent(GameState old, GameState @new)
        {
            OldState = old;
            NewState = @new;
        }
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// P1a 迁移注记（2026-11-02，第 2 批）：本文件为 Unity 仓 GameEvents.cs 的最小事件子集
// 直迁（时间三事件 + 游戏状态事件），供 GameManager/TimeManager Node 化使用；
// 其余事件（压力/理智/任务/存档等）随所属系统落地批次逐段补入本文件，保持源仓同名同命名空间。
// 源仓中含 UnityEngine.Transform 依赖的 ErrandChangedEvent 等，待 P1d（NPC/跑腿）批次另行处理。
// ─────────────────────────────────────────────────────────────────────────────
