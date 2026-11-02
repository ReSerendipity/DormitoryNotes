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
    // 校规违规事件
    // ──────────────────────────────────────────────

    public readonly struct ViolationChangedEvent
    {
        public readonly int OldScore;
        public readonly int NewScore;
        public readonly string Reason;
        public readonly int PunishmentTier;
        public ViolationChangedEvent(int oldScore, int newScore, string reason)
        {
            OldScore = oldScore;
            NewScore = newScore;
            Reason = reason;
            PunishmentTier = ViolationManager.TierForScore(newScore);
        }
    }

    // ──────────────────────────────────────────────
    // 处分执行事件（PunishmentSystem）
    // ──────────────────────────────────────────────

    /// <summary>处分落地通知。EffectText 描述实际后果，供 UI 呈现。</summary>
    public readonly struct PunishmentAppliedEvent
    {
        public readonly int Tier;
        public readonly string PunishmentName;
        public readonly string EffectText;
        public PunishmentAppliedEvent(int tier, string punishmentName, string effectText)
        {
            Tier = tier;
            PunishmentName = punishmentName;
            EffectText = effectText;
        }
    }

    /// <summary>当前是否处于封锁时段。Label 为处分名（禁足/家长谈话/留校察看）。</summary>
    public readonly struct ConfinementStateChangedEvent
    {
        public readonly bool Active;
        public readonly string Label;
        public ConfinementStateChangedEvent(bool active, string label)
        {
            Active = active;
            Label = label;
        }
    }

    /// <summary>交互因处分被拒绝，Message 为拒绝理由。</summary>
    public readonly struct PunishmentBlockedEvent
    {
        public readonly string Message;
        public PunishmentBlockedEvent(string message) => Message = message;
    }

    // ──────────────────────────────────────────────
    // 通用系统通知（NoticePanel 呈现）
    // ──────────────────────────────────────────────

    public readonly struct NoticeEvent
    {
        public readonly string Message;
        public NoticeEvent(string message) => Message = message;
    }

    // ──────────────────────────────────────────────
    // 存档事件（SaveSystem，ADR-0004）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 请求各业务系统把自身状态写入 Data 指向的同一份存档。
    /// 走事件而非直接引用，是为了守住架构边界：Core 不得引用 Player/NPC 程序集。
    /// </summary>
    public readonly struct CollectSaveEvent
    {
        public readonly Data.SaveData Data;
        public CollectSaveEvent(Data.SaveData data) => Data = data;
    }

    /// <summary>读档后请求各业务系统从 Data 还原自身状态。</summary>
    public readonly struct ApplySaveEvent
    {
        public readonly Data.SaveData Data;
        public ApplySaveEvent(Data.SaveData data) => Data = data;
    }

    /// <summary>存档写入成功。SlotName 为 "auto" 或手动槽号。</summary>
    public readonly struct SaveCompletedEvent
    {
        public readonly string SlotName;
        public readonly bool IsAuto;
        public readonly int Day;
        public readonly int Time;
        public SaveCompletedEvent(string slotName, bool isAuto, int day, int time)
        {
            SlotName = slotName;
            IsAuto = isAuto;
            Day = day;
            Time = time;
        }
    }

    /// <summary>读档完成，各系统据此刷新派生表现。</summary>
    public readonly struct GameLoadedEvent
    {
        public readonly int Day;
        public readonly int Time;
        public readonly string SlotName;
        public GameLoadedEvent(int day, int time, string slotName)
        {
            Day = day;
            Time = time;
            SlotName = slotName;
        }
    }

    // ──────────────────────────────────────────────
    // 日常生活（F-0013）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 卫生检查结算（F-0013-B3）：DutySystem 周六内务时段评分后发出，
    /// 信任记账订阅方应用；压抑增减由 DutySystem 直接调 GameManager.Pressure（Core→Core）。
    /// </summary>
    public readonly struct DutyInspectionEvent
    {
        public readonly string NpcId;
        public readonly int TrustDelta;

        public DutyInspectionEvent(string npcId, int trustDelta)
        {
            NpcId = npcId;
            TrustDelta = trustDelta;
        }
    }

    // ──────────────────────────────────────────────
    // 排名公布（A2 / F-0013-A2）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 排名公布：AcademicSystem 考试结算时顺带广播（排名可从 ExamHistory +
    /// 确定性同学名册完整重算，**零存档改动**）。TrustDelta 为按成绩档位算好的社交反应量，
    /// 由 DialogueSystem 应用到目标 NPC（Core 决定"多少"，NPC 侧决定"谁"）。
    /// </summary>
    public readonly struct ExamRankedEvent
    {
        public readonly int Day;
        public readonly int Kind;       // ExamKind 的 int 值
        public readonly int Rank;       // 班级名次（1 起，1..ClassSize+1）
        public readonly int TrustDelta; // 按成绩档位算好的信任增量（可负）

        public ExamRankedEvent(int day, int kind, int rank, int trustDelta)
        {
            Day = day;
            Kind = kind;
            Rank = rank;
            TrustDelta = trustDelta;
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
// 第 2 批：时间三事件 + 游戏状态事件；第 4 批：压抑值两事件 + 理智两事件；
// 第 5 批：校规违规/处分三事件 + 通用通知 + 存档两事件 + 卫生检查 + 排名公布。
// 其余事件（体力/任务/存档等）随所属系统落地批次补入。
// 源仓中含 UnityEngine.Transform 依赖的 ErrandChangedEvent 等，待 P1d（NPC/跑腿）批次另行处理。
// ─────────────────────────────────────────────────────────────────────────────
