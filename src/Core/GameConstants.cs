using DormitoryNotes.World;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 全局常量定义。数值常量不散落在代码中，统一引用此处或 ScriptableObject 配置。
    /// </summary>
    public static class GameConstants
    {
        // 属性上限
        public const float MaxPressure = 100f;
        public const float MaxStamina = 100f;
        public const float MaxSanity = 100f;

        // ── 叙事真源（P0-06 / P0-23，2026-12-14；2027-01-02 用户拍板统一为蓝本真实校名）──
        // 校名原来在场景里有两套（南门石柱/围墙 Label）、校门资产上还有第三套（刻「住校手记」，
        // 那是作品名不是校名）。凡是玩家能读到的校名一律走这里，别再写第二份。
        // 2027-01-02 拍板：校名与北校区蓝本统一为「上犹中学」（此前虚构「临江县第一中学」作废，
        // 仅存 git 历史）；校训「求实」与门资产刻字不随本次拍板改动。真实校名商用授权边界由用户拍板接受。
        public const string SchoolName = "上犹中学";
        public const string SchoolShortName = "上犹中学";
        public const string SchoolMotto = "求实";

        /// <summary>故事年份（2005–2006 学年，2006 年 6 月高考）。只做文案/考据锚，不进玩法。</summary>
        public const int StoryYear = 2006;

        // 学期（v0.2 重构：7 章 / 21 天，2005-09 开学 → 2006-06 高考）。
        // 一天 = 一章里的一个游戏日；章与章之间走"时间跳跃"过场，章内不跳。
        // 日程（见 ExamRules）：
        //   day1 摸底 / day4 期中 / day7 上学期期末 / day13 一模 / day19 高考估分
        // 原 8 天压缩口径（周测 day6 + 期末 day8）随本次重构作废。
        public const int SemesterDays = 21;
        public const int DaysPerWeek = 7;
        /// <summary>学期末尾窗口长度（21 天口径下正好是高考三天 day19~21），
        /// 供结局翻墙账本统计用。</summary>
        public const int FinalWeekDays = 3;

        // 周结构（F-0005）：周日为半休日（上午照常上课、下午自由），校园人流量显著低于工作日
        public const float SundayAttendanceFactor = 0.5f;

        // 时间
        public const int MinutesPerDay = 1440;
        // 05:30 = 330 分钟。对齐现实中国住校生作息：清晨 05:30 起床洗漱（GDD §2.1）。
        public const int DayStartTime = 330;

        // 压抑值阶段边界（v0.2：21 天日程，日增 1.0 起底 → 一学期自然积累约 21，
// 四档按 15/30/50/70 重排，让"什么都不做"停在轻微不安，出事才往深处走）
        public const float PressureNormalMax = 15f;
        public const float PressureUneaseMax = 30f;
        public const float PressureDistortionMax = 50f;
        public const float PressureCollapseMax = 70f;

        // 理智分档边界
        public const float SanityStableMin = 80f;
        public const float SanityUneasyMin = 60f;
        public const float SanityDisturbedMin = 40f;
        public const float SanityCriticalMin = 20f;

        // 体力消耗速率（每分钟）
        public const float StaminaRunDrain = 5f;
        public const float StaminaRunDrainLow = 8f; // 体力低于60时
        public const float StaminaRecoverIdle = 10f;
        public const float StaminaRecoverWalk = 3f;
        public const float StaminaJumpCost = 8f;

        // 每日压抑值自然增长（v0.2：0.5 → 1.0。21 天 × 1.0 打底，配上事件才有高压轨）
        public const float PressureDailyBaseIncrease = 1.0f;

        // 事件驱动压抑值增量
        public const float PressureWitnessMonster = 3f;   // 目击黑影
        public const float PressureMonsterContact = 5f;   // 被黑影接触
        public const float PressureForbiddenArea = 2f;    // 进入禁地

        // 理智消耗
        public const float SanityMonsterContact = 25f; // 被黑影接触
        public const float SanityDarkDrainPerMin = 1f; // 黑暗环境

        // 玩家出生点（2026-12-30 校园重排 P1-2）：东门内龙门路中心线上 (46.98, 1.0, 31.0)、
        // yaw 0（面向北 / 校园内；东门门线 z=36.89 内约 5.9 m）。唯一真源 = World.CampusLayout.Spawn*。
        // 场景搭建与「新开局」周目重置都读这里，避免两处各写一份坐标导致新周目把玩家放回上一周目的位置。
        public const float PlayerSpawnX = CampusLayout.SpawnX;
        public const float PlayerSpawnY = CampusLayout.SpawnY;
        public const float PlayerSpawnZ = CampusLayout.SpawnZ;
        public const float PlayerSpawnYawDegrees = CampusLayout.SpawnYaw;

        // ── 东门（2026-12-30 校园重排 P1-2；冻结表 v1.1 §3.4）──
        // 开口 x[45.42, 50.66]（宽 5.24 m）、门线 z=36.89、开口中心 (48.04, 36.89)。
        // 派生自 World.CampusLayout.EastGate*，供后续阶段（P2-1 东门 / P3-6 围墙 / P5 锚点）引用。
        public const float EastGateMinX = CampusLayout.EastGateMinX;
        public const float EastGateMaxX = CampusLayout.EastGateMaxX;
        public const float EastGateWidth = CampusLayout.EastGateWidth;
        public const float EastGateLineZ = CampusLayout.EastGateLineZ;
        public const float EastGateCenterX = CampusLayout.EastGateCenterX;
        public const float EastGateCenterZ = CampusLayout.EastGateCenterZ;

        // 各系统开局值（新周目重置与旧档迁移共用同一口径，不在第二处重述）
        public const float SanityStart = 100f;
        public const float PressureStart = 0f;
        public const float StaminaStart = 100f;
        public const float BatteryStart = 100f;
        public const int NpcTrustStart = 20;                       // 具名 NPC 开局信任基线

        // 任务
        public const float QuestDisplayRange = 50f;   // 目标距离提示显示范围（米）

        // 理智连续低值阈值
        public const int LowSanityThreshold = 40;
        public const int LowSanityConsecutiveDaysForPressurePenalty = 3;
        /// <summary>第 1 天理智下限（QA-SANITYFLOOR）：新手期一天全错过也不该直接跌进
        /// Breaking 档并被「连续低理智 → 额外加压」恶性循环锁死整个学期。仅首日生效。</summary>
        public const float FirstDaySanityFloor = 30f;

        // 巡查与校纪执行（F-0006）
        // 巡查员总数固定生成，"密度"只改启用数与感知参数：
        // 动态增删本体会连带 Renderer/EventBus 订阅管理，且 SetActive 会让退订再也回不来
        public const int GuardTotalCount = 5;
        public const int GuardActiveDay = 2;      // 白天在岗 2 人
        public const int GuardActiveNight = 4;    // 熄灯后在岗 4 人（AC1 密度提高）
        public const float GuardPatrolSpeed = 1.5f;   // 慢于玩家行走 3.0，可被甩开
        public const float GuardNightSpeedMultiplier = 1.25f;
        public const float GuardDetectRangeDay = 12f;
        public const float GuardDetectRangeNight = 16f;
        public const float GuardHalfAngleDay = 55f;
        public const float GuardHalfAngleNight = 70f;
        public const float GuardCrouchDetectScale = 0.45f; // 蹲下缩短发现距离（AC4）
        public const float GuardBlindRange = 1.5f;         // 贴身不论朝向都能发觉
        public const float GuardDetectInterval = 0.25f;    // 判定节流（秒），射线复核只在节流窗口内跑一次
        public const float GuardCaptureCooldown = 8f;      // 单人抓捕冷却，防传送后立刻再抓
        public const int CaptureViolationAmount = 3;       // 被抓违规 +3（与翻墙同档）
        // 禁足滞留阈值。1 游戏分钟 = 1 真实秒（TimeManager._realSecondsPerGameMinute），
        // 故 120 分钟 ≈ 2 分钟现实时间：足够走去水房/热水房而不被误判
        public const int ConfinementStrayLimitMinutes = 120;

        // 存档
        // 手动存档半径：以宿舍门为圆心，必须覆盖整片楼前广场——童年照片所在的长椅在
        // (-11, 37)，离门 14.3m，原 12m 会把它排除在外，导致玩家被告知"回宿舍存档"
        // 却站在宿舍楼前仍然存不了。A 期宿舍楼可进入后，此半径应由 AreaRegistry 的
        // 区域判定取代（见 docs/BuildingInteriors.md §4），避免两处"宿舍附近"各说各话。
        public const float ManualSaveRadius = 16f;

        // v3（F-0008）：新增 TakenPickupIds，地面物品的拾取状态随档落盘。
        // 纯追加字段：旧档读入后该列表为空（拾取物会重新出现一次，不损坏进度）。
        // v4（F-0011）：ActiveQuests/CompletedQuests 开始真正写入——
        // 跑腿任务带上 State 与 AcceptedDay，跨天/过窗口即作废。仍是纯追加字段。
        // v5（F-0013-B2）：新增 DirtValue/DirtyPenaltyDay——脏衣度与"本日已罚"。
        // 纯追加：旧档读入脏衣度为 0（视作刚洗过），可接受。
        // v6（F-0013-B4）：新增 DormScore——宿舍分。**这一档不是纯追加**：旧档反序列化后
        // DormScore 会是 0，直接显示成"0 分"语义全错（初始应是满分），故 Migrate 里必须补初值。
        // （§7 拍板：B4 与 C2 严格串行，本次只加宿舍分一个字段；C2 生活费开工时再升 v7。）
        // v7（F-0013-C2）：新增 MoneyBalance/MoneyLastGrantMonth/MoneyLedger——生活费三件。
        // **同样有值要换算**：旧档余额 0 会让玩家吃不起饭，Migrate 按"当月生活费已发"口径
        // 补月额并把发放月对齐到存档所在天；流水补空表。
        // v8（F-0013-A1）：学业分 GradeScore 由 int 改 float（死字段转正，无读写者、类型变更加零风险），
        // 新增 ExamHistory——考试历史。有值要换算：旧档学业分 0 语义全错（初始应是及格档 50）。
        // v9（F-0013-E3/D2）：新增 DiaryEntries（日记情感快照）+ LearnedInfoIds（已听情报）。
        // —— 以上 v1~v9 为源仓（Unity 侧）的历史链，语义详见 ADR-0004 ——
        // Godot 迁移注记（P1a 第 6 批，决策 D-2026-11-02-01）：Godot 侧首版存档直接从 10 起，
        // 与 Unity v9 断代、不做跨引擎互通（§8-3 拍板）；读到 <10 的档一律视为 Unity 档拒载。
        public const int CurrentSaveVersion = 10;

        // ── F-0009 臆想分层配置表（AC5：间隔/时长/权重/冷却集中一处）──
        public const int DelusionCooldownGameMinutes = 15;         // 被揭穿的类型冷却这么久（游戏分钟）
        public const int DelusionFakeQuestExpireGameMinutes = 20;  // 假任务最长滞留（游戏分钟）
        public const float DelusionExposureGazeSeconds = 1.2f;     // 凝视超过即揭穿
        public const float DelusionExposureTouchMeters = 0.9f;     // 走进这个距离算触摸揭穿
        public const float DelusionWarpMaxExaggeration = 0.6f;     // 距离失真上限（显示=真实×1.6）
        public const float DelusionWarpRecoverWithinMeters = 5f;   // 真距离近于该值，UI 直接显示真值（走近即揭穿）
        public const float DelusionWarpRecoverStillSeconds = 3f;   // 原地停留这么久，失真退到 0
        public const float DelusionFaceBlurSeconds = 6f;           // 面目模糊窗口时长
        public const float DelusionGhostLifetimeSeconds = 3.5f;    // 人影无人揭穿时的自散时长
        public const float DelusionFakeDoorLifetimeSeconds = 8f;   // 假门自散时长

        // ── F-0013-B1 水房洗漱（清晨高峰更久，GDD §3.6"高峰排队"）──
        public const int WashMinutesDawn = 8;                      // 清晨洗漱耗时（含排队等待，游戏分钟）
        public const int WashMinutesDuty = 5;                      // 内务时段洗漱耗时
        public const float WashSanityBonus = 1f;                   // 每时段首次洗漱的理智小甜头

        // ── F-0013-C 食堂打饭（三餐排队 + 用餐，GDD §3.6-C）──
        public const int CanteenQueueMinutes = 8;                  // 打饭排队耗时（高峰，游戏分钟，抄 WashMinutesDawn）
        public const int MealEatMinutes = 15;                     // 用餐时长（游戏分钟）
        // 三餐营业尾巴（游戏分钟）：时段结束后再营业 20 分钟，1 游戏分钟 = 1 真实秒。
        // **单源**：打饭窗口（CanteenWindow）、早餐取物窗（ErrandItemSource 接线）、
        // 早餐跑腿截止（ErrandRules）三处共用本常量，不在各自类里重复写 20。
        // 作息表/学分/到课率/任务文案一律不动（试玩节奏口径变更，仅影响取餐与结算缓冲）。
        public const int MealTailMinutes = 20;

        // ── F-0013-B2 手洗衣服与晾晒（GDD §3.6"懒洗→侧目"）──
        public const float DirtDailyGain = 35f;                    // 每日就寝跨日的脏衣度增量
        public const float DirtPenaltyThreshold = 60f;             // 达到即"同学侧目"（约两天不洗）
        public const int DirtyPenaltyTrustDelta = -2;              // 社交减益：室友信任变化（经事件转 DialogueSystem 记账）
        public const int LaundryMinutes = 20;                      // 手洗+拧干+晾晒一串的耗时（游戏分钟）
        public const float LaundryMinDirt = 15f;                   // 低于此值洗衣盆善意劝阻（不必浪费水）

        // ── F-0013-B3 值日轮班与卫生检查（GDD §2.5"检查评分影响宿舍关系"）──
        // 房间清洁度 0-100：周内累积（每日缓慢变脏、值日打扫回升），周六检查按档位结算宿舍关系，
        // 检查后按周复位。路线丙：只在内存活、**不进存档**（v5 不变）；读档回到本周起点即可。
        public const float DutyWeekStart = 70f;                     // 本周起始清洁度（上周检查后复位到此）
        public const float DutyNightlyDecay = 12f;                  // 每日过夜的自然变脏量
        public const float DutyCleanlinessMin = 30f;                // 周内自然回落的下限（室友日常维持，不至于猪窝）
        public const float DutyCleanPerSweep = 25f;                 // 扫一次地（值日交互，每日至多一次）回升量：封顶 100
        public const float DutyGoodAt = 50f;                        // ≥此=合格（检查日临时扫一次勉强够，敷衍但不被罚）
        public const float DutyExcellentAt = 80f;                   // ≥此=优秀（提前一天+检查日各扫一次才够）
        public const int DutyRosterSize = 4;                        // 轮班名册人数（玩家+室友3，GDD §6.5）；赵蕾 NPC 未实装，轮转仅作通知风味
        public const int DutyExcellentTrustDelta = 2;               // 优秀检查：宿舍关系（信任）增量，经 DialogueSystem 记账
        public const int DutyGoodTrustDelta = 0;                    // 合格：无奖无罚
        public const int DutyPoorTrustDelta = -3;                   // 不合格：全班连累、室友不快
        public const float DutyPoorPressureDelta = 5f;             // 不合格：压抑上升（人际压力，GDD §4.3.2）
        public const float DutyExcellentPressureRelief = 3f;       // 优秀：一点喘息（压抑缓解）
        public const int DutySweepMinutes = 15;                     // 扫一次地+擦一遍的耗时（游戏分钟，抄 LaundryMinutes 口径）

        // ── F-0013-B4 熄灯后查寝（GDD §2.5/§3.6-B：不睡被抓→扣宿舍分→影响评优）──
        public const int DormScoreStart = 100;                      // 宿舍分初始满分（旧档迁移也要补这个值，不能留 0）
        public const int DormScorePenalty = 5;                      // 每被记一次未就寝扣的宿舍分
        public const int CurfewViolationAmount = 2;                 // 违规分（走既有 ViolationManager，已落档）
        public const float CurfewPressureDelta = 3f;                // 被查到时的压抑增量（人际压力，GDD §4.3.2）
        public const int RollCallMinute = 15;                       // 点名时刻：次日 00:15（跨天后，给玩家 23:30→00:15 共 45 分钟上床窗口）

        // ── F-0013-C2 生活费（GDD §3.6-C 按月发 / §2.5 周日补给日 / §10.909 数值锁定口径）──
        // 2026-10-08 拍板：月 600 元，早 2 / 午 6 / 晚 5（日均≈13，月餐费≈390，结余≈210 留补给）。
        public const int MoneyAllowancePerMonth = 600;              // 月发基准额（每月第一天发）
        public const int DaysPerMonth = 30;                         // 游戏历一个月的天数（每学期第 1 天发一次月钱）
        public const int MealPriceBreakfast = 2;                    // 早餐单价（元）
        public const int MealPriceLunch = 6;                        // 午餐单价（元）
        public const int MealPriceDinner = 5;                        // 晚餐单价（元）
        public const int MoneyLedgerMax = 50;                       // 流水保留条数上限（防无限增长）

        // ── F-0013-A1 学业与考试（GDD §3.4 成绩四档 / §3.4 考试制度 / §10.909 学业涨幅锁定口径）──
        // 2026-10-08 拍板：开局 50 分（及格档）、时段驱动慢涨封顶 100、考试节律照 GDD 原文。
        // v0.2（2026-12-15）：日程改成 21 天里五场——摸底 day1 / 期中 day4 / 期末 day7 /
        // 一模 day13 / 高考 day19。原来的"第 1 周周六周测"取消（周测和期中挤在同一天）。
        public const float GradeScoreStart = 50f;                   // 开局学业分（及格档；旧档迁移同补此值）
        public const float GradeScoreMax = 100f;                    // 封顶（考试定档 90+=优秀）
        public const float GradeGainPerClassPeriod = 0.2f;          // 每完整上课时段（早课/午课）+0.2
        public const float GradeGainPerSelfStudyHalfHour = 0.1f;    // 晚自习每完整 30 分钟 +0.1（每晚 6 个 = +0.6）
        // v0.2 五场考试的日号（单源：ExamRules 与测试都读这里，不再各写一个数字）。
        public const int MockExamDay = 1;                           // 摸底：建基线，不压不锁
        public const int MidtermExamDay = 4;                        // 期中
        public const int TermFinalExamDay = 7;                      // 上学期期末（不再触发结局）
        public const int FirstMockModelDay = 13;                    // 一模（复用 MonthlyExam 槽）
        public const int GaokaoDay = 19;                            // 高考（6/7）估分，结局在这一场开
        public const int FirstWeeklyTestWeek = 99;                  // 周测已取消（保留常量给旧档解析）
        public const int FinalExamDay = GaokaoDay;                  // 旧名兼容：从 v0.2 起指"最后一场大考"
        public const int FinalExamRevealMinute = 1050;              // 17:30 = 午课→自由活动，出分

        // ── F-0013-A2 排名公布与社交/压抑联动（GDD §3.4"排名波动直接影响社交与压抑值" / §4.3.2 学业高压节点 +3~5）──
        // 2026-10-08 拍板：班级 40 人同刻公布；大考揭晓 +4 / 排名倒退再 +3 / 周测不压；室友反应信任档位 +2/+1/-1/-3。
        public const int ClassSize = 40;                            // 班级同学名册人数（不含玩家；排名 1..41）
        public const float ClassmateAbilityMin = 30f;               // 同学固定能力值下限（均匀铺开）
        public const float ClassmateAbilityMax = 95f;               // 同学固定能力值上限（玩家 100 分可稳拿第一）
        public const float ClassmateVariationRange = 10f;           // 逐次波动幅度（±5，复用 SocialEventRules.Roll）
        public const int PressureExamReveal = 4;                    // 大考（月考/期中/期末）成绩揭晓的压抑增量
        public const int PressureRankDrop = 3;                      // 排名较上次倒退的额外压抑增量（周测不压）
        public const int TrustDeltaExcellent = 2;                   // 优秀档：被夸奖（室友信任 +2）
        public const int TrustDeltaGood = 1;                        // 良好档：被认可（+1）
        public const int TrustDeltaPass = -1;                       // 及格档：态度变差（-1，GDD §3.4）
        public const int TrustDeltaFail = -3;                       // 不及格档：被嘲笑（-3）

        // ── F-0013-A3 不及格后果链（GDD §3.4：补课/抄写占用自由时段 → 班主任谈话 → 请家长）──
        // 2026-10-08 拍板：周测不及格锁 1 个自由时段、大考锁 2；通知递进 周测=班主任谈话 / 大考=请家长。
        public const int FailLocksWeekly = 1;                       // 周测不及格：补课占用 1 个自由时段
        public const int FailLocksMajor = 2;                        // 大考不及格：补课占用 2 个自由时段

        // ── F-0013-E1 打电话回家（GDD §3.6-E：报喜报忧双走向——父母关心=短暂安心，也可能加压）──
        // 2026-10-08 拍板：效果由最近一次考试的档位决定（确定性，无随机）；每日一次（不落档，同 MealState 口径）。
        public const float PhoneSanityPraise = 3f;                  // 报喜（上次考试良好/优秀）：短暂安心
        public const float PhonePressureWorry = 4f;                 // 报忧（上次考试及格/不及格）："考得怎么样"加压
        public const float PhoneSanityNeutral = 1f;                 // 无考试历史：平常关心

        // ── F-0013-E2 课外减压活动（GDD §3.6-E：减压与"喘息"的主要途径）──
        // 2026-10-08 拍板：仅自由时段可用、每次耗时 30 分钟、每处每日一次（不落档）；小卖部走钱（接 C2）。
        public const int RecreationMinutes = 30;                    // 每次活动耗时
        public const float BasketballPressureRelief = 4f;           // 篮球：压抑 -4
        public const float BasketballSanityGain = 2f;               // 篮球：理智 +2
        public const float RunningPressureRelief = 3f;              // 跑步：压抑 -3
        public const float RunningSanityGain = 1f;                  // 跑步：理智 +1
        public const float ReadingSanityGain = 3f;                  // 图书馆门前阅读：理智 +3
        public const float ReadingPressureRelief = 2f;              // 阅读：压抑 -2
        public const int StoreSnackCost = 5;                        // 小卖部零食单价（元，走 C2 饭卡）
        public const float StorePressureRelief = 3f;                // 零食：压抑 -3
        public const float StoreSanityGain = 2f;                    // 零食：理智 +2

        // ── F-0013-E3 日记（GDD §3.6-E：既是存档情感线索，也是自我调节手段）──
        public const float DiarySanityGain = 1f;                    // 写日记：理智 +1（每日一篇，幂等）

        // ── F-0015-E1 夜景窗光与湖面动效（外观精修：纯表现层，零存档、零新系统）──
        // 熄灯节拍是"叙事装置"不是玩法：宿舍 23:30 整组黑掉＝LightsOut 的可见信号。
        public const int WindowGlowOnMinute = 1080;                 // 18:00 黄昏起亮（三组同源）
        public const int WindowGlowTeachingOffMinute = 1350;        // 22:30 晚自习结束→教学楼灭
        public const int WindowGlowDormitoryOffMinute = 1410;       // 23:30 熄灯→宿舍整组灭（与 TimePeriod.LightsOut 同点）
        public const int WindowGlowGatehouseOffMinute = 1320;       // 22:00 门卫收工→门卫室那扇窗先灭（E3，比教学楼还早，"门房先黑"）
        public const int WindowGlowLitPercent = 20;                 // 抽亮比例（确定性 hash，两轮 Setup 集合必须一致）
        public const float WaterScrollUVPerSecond = 0.012f;         // 湖面 UV 漂移速度（贴图块/秒）
    }
}
