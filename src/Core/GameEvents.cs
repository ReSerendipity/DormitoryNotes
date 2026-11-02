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
    // 压抑值事件
    // ──────────────────────────────────────────────

    public readonly struct PressureValueChangedEvent
    {
        public readonly float OldValue;
        public readonly float NewValue;
        public PressureValueChangedEvent(float old, float @new)
        {
            OldValue = old;
            NewValue = @new;
        }
    }

    public readonly struct PressureStageChangedEvent
    {
        public readonly PressureStage OldStage;
        public readonly PressureStage NewStage;
        public readonly float Value;
        public PressureStageChangedEvent(PressureStage old, PressureStage stage, float value)
        {
            OldStage = old;
            NewStage = stage;
            Value = value;
        }
    }

    // ──────────────────────────────────────────────
    // 理智事件
    // ──────────────────────────────────────────────

    public readonly struct SanityChangedEvent
    {
        public readonly float OldValue;
        public readonly float NewValue;
        public readonly float MaxSanity;
        public SanityChangedEvent(float old, float @new, float max)
        {
            OldValue = old;
            NewValue = @new;
            MaxSanity = max;
        }
    }

    public readonly struct SanityTierChangedEvent
    {
        public readonly SanityTier OldTier;
        public readonly SanityTier NewTier;
        public SanityTierChangedEvent(SanityTier old, SanityTier @new)
        {
            OldTier = old;
            NewTier = @new;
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
// P1a 迁移注记（2026-11-02，第 2 批建立）：本文件为 Unity 仓 GameEvents.cs 的最小事件子集
// 直迁，按批次逐段补入，保持源仓同名同命名空间：
// 第 2 批：时间三事件 + 游戏状态事件；第 4 批：压抑值两事件 + 理智两事件。
// 其余事件（体力/任务/存档等）随所属系统落地批次补入。
// 源仓中含 UnityEngine.Transform 依赖的 ErrandChangedEvent 等，待 P1d（NPC/跑腿）批次另行处理。
// ─────────────────────────────────────────────────────────────────────────────
