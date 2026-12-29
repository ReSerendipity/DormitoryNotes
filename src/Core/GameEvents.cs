using Godot;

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

    // ──────────────────────────────────────────────
    // 体力事件（P1b 第 8 批直迁，源仓 §体力事件段）
    // ──────────────────────────────────────────────

    public readonly struct StaminaChangedEvent
    {
        public readonly float OldValue;
        public readonly float NewValue;
        public StaminaChangedEvent(float old, float @new)
        {
            OldValue = old;
            NewValue = @new;
        }
    }

    // ──────────────────────────────────────────────
    // 手电筒电池事件（P1b 第 8 批直迁）
    // ──────────────────────────────────────────────

    public readonly struct BatteryChangedEvent
    {
        public readonly float OldValue;
        public readonly float NewValue;
        public readonly bool IsOn;
        public BatteryChangedEvent(float old, float @new, bool isOn)
        {
            OldValue = old;
            NewValue = @new;
            IsOn = isOn;
        }
    }

    // ──────────────────────────────────────────────
    // 外部体力结算请求（供环境区域使用，避免跨程序集直接引用 PlayerStats）
    // ──────────────────────────────────────────────

    public readonly struct ExternalStaminaDrainEvent
    {
        public readonly float Amount;
        public readonly string Reason;
        public ExternalStaminaDrainEvent(float amount, string reason)
        {
            Amount = amount;
            Reason = reason;
        }
    }

    // ──────────────────────────────────────────────
    // 交互提示事件
    // ──────────────────────────────────────────────

    public readonly struct InteractionPromptChangedEvent
    {
        public readonly bool Visible;
        public readonly string Text;
        public InteractionPromptChangedEvent(bool visible, string text)
        {
            Visible = visible;
            Text = text;
        }
    }

    /// <summary>
    /// 玩家姿态变化。蹲下缩短巡查员的发现距离。
    /// 走事件而非直接引用，是为了让 NPC 程序集不必引用 Player 程序集
    /// （同 ExternalStaminaDrainEvent 的处理方式）。
    /// </summary>
    public readonly struct PlayerPostureChangedEvent
    {
        public readonly bool Crouching;
        public PlayerPostureChangedEvent(bool crouching) => Crouching = crouching;
    }

    /// <summary>
    /// 调试：无限体力开关（DebugTool 按 H 发布，PlayerStats 消费）。
    /// 必须是事件而不是直接调 PlayerStats 的方法——DebugTool 住在 Core，
    /// 而 Core.asmdef 不引用 Player 程序集（TechArchitecture §12.2）。
    /// </summary>
    public readonly struct InfiniteStaminaToggledEvent
    {
        public readonly bool Enabled;
        public InfiniteStaminaToggledEvent(bool enabled) => Enabled = enabled;
    }

    /// <summary>一次成功的 E 交互完成（交互确认音的触发点，F-0012 AC3）。</summary>
    public readonly struct InteractionPerformedEvent { }

    // ──────────────────────────────────────────────
    // 臆想事件（P1d 第 10 批直迁：StudentNPC 面目模糊订阅所需的最小子集）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 面目模糊窗口（20-39 档臆想）：true 换无特征面容，false 恢复。
    /// 恢复目标 = 该 NPC 行为正确的那张——疏离/回避行为的无脸是群体异常表现，不归臆想管。
    /// </summary>
    public readonly struct DelusionFaceBlurEvent
    {
        public readonly bool Blur;

        public DelusionFaceBlurEvent(bool blur)
        {
            Blur = blur;
        }
    }

    /// <summary>
    /// 幻听落地（WO-09d）：DelusionSystem 决定「这一刻玩家听到身后有动静」时发布，
    /// 不带载荷——声音方位/音量归 AudioManager，本事件只给观感层一个时机，
    /// 让主角把头转回去看一眼（臆想是主观的，身体反应却是玩家看得见的）。
    /// </summary>
    public readonly struct DelusionWhisperEvent { }

    // ──────────────────────────────────────────────
    // 区域事件（P1c 第 9 批直迁）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 区域变化事件（AreaRegistry 发布）。
    /// 存档、禁足、夜巡、熄灯巡查都订阅它，不再各持私有判定。
    /// BuildingName 可为 null（Outside 时）。
    /// </summary>
    public readonly struct AreaChangedEvent
    {
        public readonly AreaKind Kind;
        public readonly int FloorIndex;
        public readonly string? BuildingName;

        public AreaChangedEvent(AreaKind kind, int floorIndex, string? buildingName)
        {
            Kind = kind;
            FloorIndex = floorIndex;
            BuildingName = buildingName;
        }
    }

    /// <summary>
    /// 玩家与宿舍区的关系变化。Inside=false 意味着熄灯后在外游荡
    /// 或禁足期离校——巡查员据此判断"违规状态"，滞留计时据此累计。
    /// 保留此事件供旧系统兼容；新系统请优先订阅 AreaChangedEvent。
    /// </summary>
    public readonly struct DormitoryZoneChangedEvent
    {
        public readonly bool Inside;
        public DormitoryZoneChangedEvent(bool inside) => Inside = inside;
    }

    // ──────────────────────────────────────────────
    // 饭卡事件（C2 / F-0013-C2）
    // ──────────────────────────────────────────────

    public readonly struct MoneyChangedEvent
    {
        public readonly int OldBalance;
        public readonly int NewBalance;
        public readonly string Reason;

        public MoneyChangedEvent(int oldBalance, int newBalance, string reason)
        {
            OldBalance = oldBalance;
            NewBalance = newBalance;
            Reason = reason;
        }
    }

    /// <summary>
    /// 脏衣社交减益（F-0013-B2）：DirtSystem 内务时段够脏时发出，
    /// DialogueSystem 订阅做信任记账——Core 不引用 NPC。
    /// </summary>
    public readonly struct DirtyClothesPenaltyEvent
    {
        public readonly string NpcId;
        public readonly int TrustDelta;

        public DirtyClothesPenaltyEvent(string npcId, int trustDelta)
        {
            NpcId = npcId;
            TrustDelta = trustDelta;
        }
    }

    // ──────────────────────────────────────────────
    // 对话事件（DialogueSystem，P1d 第 10 批直迁）
    // ──────────────────────────────────────────────

    public readonly struct DialogueStartedEvent
    {
        public readonly string NpcName;
        public DialogueStartedEvent(string npcName) => NpcName = npcName;
    }

    /// <summary>展示一句台词。HasChoices=true 时随后会收到 DialogueChoiceOfferEvent。</summary>
    public readonly struct DialogueLineEvent
    {
        public readonly string Speaker;
        public readonly string Text;
        public readonly bool HasChoices;
        /// <summary>DLG-04：与台词同帧展示的动作旁白（空=无）。</summary>
        public readonly string Narration;

        public DialogueLineEvent(string speaker, string text, bool hasChoices,
            string narration = "")
        {
            Speaker = speaker;
            Text = text;
            HasChoices = hasChoices;
            Narration = narration;
        }
    }

    public readonly struct DialogueChoiceOfferEvent
    {
        public readonly string[] Labels;
        public DialogueChoiceOfferEvent(string[] labels) => Labels = labels;
    }

    public readonly struct DialogueEndedEvent
    {
        public readonly string NpcId;
        public DialogueEndedEvent(string npcId) => NpcId = npcId;
    }

    /// <summary>关系数值变化（P7 批 3a：亲密度/可疑度内存账变动通知）。</summary>
    public readonly struct RelationshipChangedEvent
    {
        public readonly string NpcId;
        public RelationshipChangedEvent(string npcId) => NpcId = npcId;
    }

    /// <summary>线索收集（P7 批 3c：五通道统一；UI 刷新/佐证行刷新用）。</summary>
    public readonly struct ClueCollectedEvent
    {
        public readonly string ClueId;
        public ClueCollectedEvent(string clueId) => ClueId = clueId;
    }

    // ──────────────────────────────────────────────
    // 黑影事件（MonsterAI，P1d 第 10 批直迁）
    // ──────────────────────────────────────────────

    public readonly struct MonsterSpottedEvent
    {
        public readonly float Distance;
        public MonsterSpottedEvent(float distance) => Distance = distance;
    }

    public readonly struct MonsterContactedEvent
    {
        public readonly float SanityDrain;
        public readonly float DistanceToPlayer;
        public MonsterContactedEvent(float sanityDrain, float distanceToPlayer)
        {
            SanityDrain = sanityDrain;
            DistanceToPlayer = distanceToPlayer;
        }
    }

    // ──────────────────────────────────────────────
    // 跑腿任务事件（ErrandManager，F-0011；本批先落事件契约，
    // 发布者 ErrandManager 候任务批次——P1d 前注记收口）──

    /// <summary>
    /// 跑腿显示态变化。ErrandManager 发布，QuestManager 据此占用/归还 HUD 任务槽
    /// （任务槽只有一个，跑腿在生效期间优先于时段任务显示）。
    /// Target 可为 null：锚点缺席时只显示文字，不显示距离。
    /// Godot 注记：UnityEngine.Transform→Node3D?（事件不落档，引用随发布-消费即时性存活）。
    /// </summary>
    public readonly struct ErrandChangedEvent
    {
        public readonly string ErrandId;
        public readonly bool Active;
        public readonly string Title;
        public readonly string Description;
        public readonly Node3D? Target;
        /// <summary>当前阶段的地点显示名（取物点 / 交付人所在处；导航审查 2026-12-29）。
        /// 空串时 QuestManager 回退到 Title（旧行为）。</summary>
        public readonly string TargetName;
        public ErrandChangedEvent(string errandId, bool active, string title,
            string description, Node3D? target, string targetName = "")
        {
            ErrandId = errandId;
            Active = active;
            Title = title;
            Description = description;
            Target = target;
            TargetName = targetName;
        }
    }

    /// <summary>
    /// 跑腿交付成功。信任度由 DialogueSystem（NPC 程序集）自己加——
    /// Core 不能反向引用 NPC，走事件自报告（同 CollectSaveEvent 的理由）。
    /// 理智奖励在 Core 内部直接结算，不经本事件。
    /// </summary>
    public readonly struct ErrandCompletedEvent
    {
        public readonly string ErrandId;
        public readonly string NpcId;
        public readonly int TrustReward;
        public ErrandCompletedEvent(string errandId, string npcId, int trustReward)
        {
            ErrandId = errandId;
            NpcId = npcId;
            TrustReward = trustReward;
        }
    }

    /// <summary>
    /// 强制触发下一条社交事件（M4·T6 实机走查用，DebugTool F10 发、SocialEventDirector 执行）。
    /// 与 InfiniteStamina/AudioMute 同一族通道：Core 不引用 NPC 程序集，只能事件化。
    /// Director 收到后绕过 TryPick 阈值与"一天至多一条"锁，按池内顺序循环直接 Settle 一条——
    /// 让"事件池逐条验收"不必靠等随机触发；正常换日取样路径零改动。
    /// Godot 注记（P2 场景接线·块 4，第 31 批）：随 SocialEventDirector 直迁补入。
    /// </summary>
    public readonly struct ForceSocialEventRequestedEvent { }

    /// <summary>
    /// 就寝事件（B4 / F-0013-B4）：DormBed（Player）在玩家成功上床睡觉时发布，
    /// CurfewSystem（Core）订阅记"今晚已就寝"。Player→Core 方向安全；反向不必引用。
    /// 睡觉是把时钟快进到清晨，快进途中时段仍在熄灯内——**光看时段分不出"睡着了"和"熬夜没睡"**，
    /// 必须有这个显式信号，否则点名会把睡着的玩家也记成未就寝。
    /// Godot 注记（P2 直迁批，第 34 批）：随 CurfewSystem 接入补迁（DormBed/床位交互候
    /// 后续场景批，本契约先行——CurfewSystem 已订阅，事件发布方接入即通）。
    /// </summary>
    public readonly struct SleptEvent
    {
        public readonly int Day;

        public SleptEvent(int day)
        {
            Day = day;
        }
    }

    // ──────────────────────────────────────────────
    // 任务事件（QuestManager，P1e 第 11 批直迁）
    // ──────────────────────────────────────────────

    public readonly struct QuestStartedEvent
    {
        public readonly string Title;
        public readonly string Description;
        public readonly string TargetName;
        /// <summary>臆想产生的假任务：UI 短时显示后消失，不进入任务逻辑。</summary>
        public readonly bool IsFake;
        public QuestStartedEvent(string title, string description, string targetName, bool isFake)
        {
            Title = title;
            Description = description;
            TargetName = targetName;
            IsFake = isFake;
        }
    }

    public readonly struct QuestProgressedEvent
    {
        public readonly string TargetName;
        /// <summary>水平（XZ）距离（米）。导航审查 2026-12-29 阶段 5 起不再含垂直高差。</summary>
        public readonly float Distance;
        public readonly bool WithinDisplayRange;
        /// <summary>目标相对玩家的罗盘方位角（0=正北，顺时针：东 90°/南 180°/西 270°）。
        /// 2026-12-29 导航审查：罗盘目标刻度用，50m 外距离行隐藏时仍有常驻方位。</summary>
        public readonly bool HasBearing;
        public readonly float BearingDegrees;
        /// <summary>目标相对玩家所在楼层：+1=楼上、-1=楼下、0=同层（导航审查阶段 5）。
        /// 跨层时距离行带（楼上/楼下）且不按到达淡出。</summary>
        public readonly int FloorDelta;
        /// <summary>目标在室内（一号楼 1F）而玩家还在楼外：隔墙不算到达，距离行带（楼内）。</summary>
        public readonly bool BlockedByWall;

        public QuestProgressedEvent(string targetName, float distance, bool withinDisplayRange)
            : this(targetName, distance, withinDisplayRange, false, 0f, 0, false)
        {
        }

        public QuestProgressedEvent(string targetName, float distance, bool withinDisplayRange,
            bool hasBearing, float bearingDegrees)
            : this(targetName, distance, withinDisplayRange, hasBearing, bearingDegrees, 0, false)
        {
        }

        public QuestProgressedEvent(string targetName, float distance, bool withinDisplayRange,
            bool hasBearing, float bearingDegrees, int floorDelta, bool blockedByWall)
        {
            TargetName = targetName;
            Distance = distance;
            WithinDisplayRange = withinDisplayRange;
            HasBearing = hasBearing;
            BearingDegrees = bearingDegrees;
            FloorDelta = floorDelta;
            BlockedByWall = blockedByWall;
        }
    }

    public readonly struct QuestCompletedEvent
    {
        public readonly string Title;
        public QuestCompletedEvent(string title) => Title = title;
    }

    public readonly struct QuestClearedEvent
    {
        public readonly bool Completed;
        public QuestClearedEvent(bool completed) => Completed = completed;
    }

    // ──────────────────────────────────────────────
    // 背包事件（InventorySystem，P1e 第 11 批直迁）
    // ──────────────────────────────────────────────

    public readonly struct ItemPickedUpEvent
    {
        public readonly string DisplayName;
        public readonly int Count;
        public ItemPickedUpEvent(string displayName, int count)
        {
            DisplayName = displayName;
            Count = count;
        }
    }

    /// <summary>背包内容变化（增删/堆叠），面板据此重建格位。无字段。</summary>
    public readonly struct InventoryChangedEvent
    {
    }

    /// <summary>物品被使用成功。</summary>
    public readonly struct ItemUsedEvent
    {
        public readonly string DisplayName;
        public ItemUsedEvent(string displayName) => DisplayName = displayName;
    }

    // ──────────────────────────────────────────────
    // 臆想假任务事件（F-0009，发布端 DelusionSystem 候后续批；契约先落）
    // ──────────────────────────────────────────────

    public readonly struct FakeQuestRequestedEvent
    {
        public readonly string Title;
        public readonly string Description;

        public FakeQuestRequestedEvent(string title, string description)
        {
            Title = title;
            Description = description;
        }
    }

    /// <summary>假任务撤下（到期/档位回升/理智恢复）。没有假任务在显示时是空操作。</summary>
    public readonly struct FakeQuestFinishedEvent { }

    // ──────────────────────────────────────────────
    // 音频事件（静音开关，SettingsPanel 消费；发布端 AudioManager 候音频批）
    // ──────────────────────────────────────────────

    public readonly struct AudioMuteToggledEvent
    {
        public readonly bool Muted;

        public AudioMuteToggledEvent(bool muted)
        {
            Muted = muted;
        }
    }

    // ──────────────────────────────────────────────
    // 臆想音请求（P1f 余项第 23 批直迁：F-0009×F-0012 联动契约）
    // ──────────────────────────────────────────────

    /// <summary>臆想心理音种类（心跳/低语）——素材映射与音量裁夺在 AudioManager。</summary>
    public enum DelusionSound
    {
        Heartbeat,
        Whisper,
    }

    /// <summary>CTL-02 脚步层：走/跑/蹲的支撑脚步，以及起跳与落地。</summary>
    public enum FootstepKind
    {
        Walk,
        Run,
        Crouch,
        Jump,
        Land,
    }

    /// <summary>
    /// CTL-02：由 FootstepDriver 按实际位移/落地沿发布，AudioManager 消费。
    /// Volume 是 0..1 的单次音量意图，最终还乘总线增益与主音量。
    /// </summary>
    public readonly struct FootstepEvent
    {
        public readonly FootstepKind Kind;
        public readonly float Volume;

        public FootstepEvent(FootstepKind kind, float volume)
        {
            Kind = kind;
            Volume = volume;
        }
    }

    /// <summary>
    /// 臆想音请求（F-0009×F-0012 联动）：DelusionSystem（Pressure 程序集）不持有
    /// 播放器/素材，只按触发逻辑发请求；AudioManager 走 SFX 总线，
    /// 音量 = Volume × AudioRules.DelusionGain(阶段)——"压低、渐强、不跳脸"归音频层统一裁。
    /// </summary>
    public readonly struct DelusionSoundRequestedEvent
    {
        public readonly DelusionSound Sound;
        public readonly float Volume;

        public DelusionSoundRequestedEvent(DelusionSound sound, float volume)
        {
            Sound = sound;
            Volume = volume;
        }
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// P1a 迁移注记（2026-11-02，第 2 批建立）：本文件为 Unity 仓 GameEvents.cs 的最小事件子集
// 直迁，按批次逐段补入，保持源仓同名同命名空间：
// 第 2 批：时间三事件 + 游戏状态事件；第 4 批：压抑值两事件 + 理智两事件；
// 第 5 批：校规违规/处分三事件 + 通用通知 + 存档两事件 + 卫生检查 + 排名公布。
// P1b 第 8 批（2026-11-02）：体力/电池/外部扣减/交互提示/玩家姿态/无限体力/交互完成七事件
// （Player 层依赖闭包，逐字直迁自源仓对应段落）。
// P1c 第 9 批（2026-11-02）：区域变化/宿舍区兼容层/饭卡余额/脏衣社交减益四事件
// （World 层依赖闭包，逐字直迁自源仓对应段落）。
// P1d 第 10 批（2026-11-03）：对话四事件/黑影两事件/跑腿两事件——其中
// ErrandChangedEvent 的 Transform 已收口为 Node3D?（源仓含 Transform 的事件自此清零）。
// P1e 第 11 批（2026-11-03）：任务四件/背包三件/臆想假任务两件/静音一件，共 10 事件
// （UI 依赖闭包；发布端 DelusionSystem/AudioManager 候各自批次，契约先落——
//  P1d ErrandChangedEvent 先例）。
// 其余事件随所属系统落地批次补入。
// ─────────────────────────────────────────────────────────────────────────────
