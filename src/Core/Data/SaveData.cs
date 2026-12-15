using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Godot;

namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// 存档数据。JSON 序列化（Godot 侧选型 System.Text.Json，见 reports/p1a-serializer-research.md）。
    /// Godot 迁移注记（P1a 第 5 批提前落地第 6 批数据层）：纯 POCO 直迁；
    /// [Serializable] 保留（无害），版本常量与 Migrate 归第 6 批 SaveSystem。
    /// </summary>
    public class SaveData
    {
        // 元数据（nullable 注记：旧档缺字段读入为 null，如实标注）
        public int SaveVersion;
        public string? SaveTime;
        public string? SaveName;

        // 游戏进度
        public int CurrentDay;
        public int CurrentWeek;
        public int CurrentTime;
        public int CurrentDayOfWeek;

        // 属性
        /// <summary>压抑值（代码/存档字段 v2 起更名为 PressureValue，见 ADR-0004 迁移链）。</summary>
        public float PressureValue;
        /// <summary>v1 遗留字段，仅用于旧档迁移（读取后转给 PressureValue，永不写入新值）。</summary>
        public float FearValue;
        public float SanityValue;
        public float StaminaValue;
        /// <summary>学业分 0-100（v8 起，F-0013-A1 转正：v1-v7 为从未读写的死字段）。
        /// 上课时段/晚自习慢涨积累，考试取整定档。旧档 0 语义全错（初始应是及格档 50），
        /// 必须由 SaveSystem.Migrate 补开局值。</summary>
        public float GradeScore;
        public int ViolationScore;
        /// <summary>理智连续低于阈值的已计天数。不存则读档后恶性循环从零重算。</summary>
        public int ConsecutiveLowSanityDays;

        // 任务进度。日程任务由时段推导，不入档；
        // 跑腿任务（F-0011）自 v4 起写这两张表：ActiveQuests 记已接未交的跑腿，
        // CompletedQuests 记已完成的跑腿 id（一次一抛，完成后不再派发）。
        public List<QuestSaveData> ActiveQuests = new();
        public List<string> CompletedQuests = new();

        // 背包。物品只记稳定 id，读档经 ItemCatalog 解析回资产（ADR-0004）
        public List<ItemSlotSaveData> Items = new();

        /// <summary>
        /// 已被拾取的地面物品 key（v3 起，F-0008）。
        /// 不记就会出洞：拾取物只是隐藏，重开游戏后电池与安宁之物全部复活，
        /// 而背包里的副本仍在档上——等于无限刷物品。
        /// </summary>
        public List<string> TakenPickupIds = new();

        // 处分状态（随 SaveSystem 读写，见 TD-0006）
        public PunishmentSaveData Punishment;

        /// <summary>脏衣度 0-100（v5 起，F-0013-B2）。DirtSystem 事件自报告；
        /// 旧档读入=0（视作刚洗过）。</summary>
        public float DirtValue;

        /// <summary>最近施加脏衣社交罚的绝对天数（v5 起）。防读档重刷当日惩罚。</summary>
        public int DirtyPenaltyDay;

        /// <summary>宿舍分（v6 起，F-0013-B4）：初始满分，熄灯后未就寝被查到即扣。
        /// 注意：这不是纯追加字段——v5 旧档反序列化后会是 0（语义全错），
        /// 必须由 SaveSystem.Migrate 补 CurfewRules 的初始满分。</summary>
        public int DormScore;

        /// <summary>饭卡余额（v7 起，F-0013-C2）：生活费按月发、三餐扣款。
        /// v6 旧档读到 0 会吃不起饭，必须由 Migrate 按"当月已发"口径补月额。</summary>
        public int MoneyBalance;

        /// <summary>上次发放生活费的游戏历月序号（v7 起）。防同月重复发放。</summary>
        public int MoneyLastGrantMonth;

        /// <summary>收支流水（v7 起）：按时间正序，封顶 MoneyLedgerMax 条（从最旧的开始丢）。
        /// Reason 为通用类目（"食堂-午餐"…），后续小卖部/补给直接复用。</summary>
        public List<MoneyLedgerSaveData> MoneyLedger = new();

        /// <summary>考试历史（v8 起，F-0013-A1）：已结算的考试按天正序追加。
        /// 由考试日程表界定了条目上限（约 20 条），天然有界；同时充当"该考试是否已结算"的幂等账本
        /// （按 Day 判重）。v7 旧档不回溯补算——历史里没有的考试不结算，从 v8 起记录。</summary>
        public List<ExamRecordSaveData> ExamHistory = new();

        /// <summary>日记（v9 起，F-0013-E3）：每日一篇的情感快照（压抑/理智/最近考试读数 + 自动短评）。
        /// 按 Day 天然有界（≤学期天数）；v8 旧档不回溯补写，从 v9 起记录。</summary>
        public List<DiaryEntrySaveData> DiaryEntries = new();

        /// <summary>已听过的情报 id（v9 起，F-0013-D2 最小情报载体）。
        /// 上限 = 情报目录条数（静态有界）；v8 旧档不回溯，从 v9 起记录。</summary>
        public List<string> LearnedInfoIds = new();

        // NPC关系
        public List<NPCRelationSaveData> NPCRelations = new();

        // 线索收集（v10 起真正读写；此前是没人读写的死字段——P0-04）
        public List<string> DiscoveredClues = new();

        /// <summary>已完成的一次性钩子/深交段 id（v10 起，P0-04）。
        /// 不存的话读档后同一段对话能再领一次信任/亲密度，深交线索也会重复弹。</summary>
        public List<string> DoneHooks = new();

        /// <summary>已结算的日常社交事件数（v10 起，P0-04）。结局的"和人说过话"读它，
        /// 不存则读档后清零，E2/E3 的社交门槛会被读档洗掉。</summary>
        public int SocialEventCount;

        // 玩家位置
        public string? CurrentScene;
        public SerializableVector3 PlayerPosition;
        public float PlayerRotationY;

        /// <summary>
        /// 本档是否真的含玩家坐标（不序列化）。JSON 缺 PlayerPosition 字段时 STJ 会给出
        /// 默认 (0,0,0)；读档若照单全收会把玩家传送到原点/墙里。只有字段真实存在才还原，
        /// 缺失时保持当前位置（旧档兼容，见 SaveSystem.DeserializeSaveData）。
        /// </summary>
        [JsonIgnore]
        public bool HasPlayerPosition;

        // 手电（电量与开关是玩家即时状态，不存则读档后满电复活）
        public float BatteryValue;
        public bool FlashlightOn;

        // 统计
        public float TotalPlayTime;

        /// <summary>
        /// 新周目的初始档。开局值一律取 GameConstants 的唯一口径（与字段初始化器、
        /// 旧档迁移同源），不在这里重述数字。
        ///
        /// 为什么要有这份工厂：GameManager.StartNewGame() 同时是「读档后进入游戏」的共用
        /// 入口，把重置塞进它会清掉继续游戏的存档；而直接喂一份 `new SaveData()` 走还原
        /// 管线更糟——学业分会变 0（开局应是及格档 50）、宿舍分变 0（应是满分）、
        /// 饭卡变 0（吃不起饭）、且缺 PlayerPosition 字段会让读档路径「保持当前位置」
        /// 把玩家留在上一周目的终点。QA-NEWRUN 测试钉住这些语义值。
        /// </summary>
        public static SaveData NewRunDefaults() => new SaveData
        {
            SaveVersion = GameConstants.CurrentSaveVersion,
            SaveName = "新周目",

            // 进度：第 1 天（星期一）05:30 起床
            CurrentDay = 1,
            CurrentWeek = 1,
            CurrentDayOfWeek = (int)Weekday.Monday,
            CurrentTime = GameConstants.DayStartTime,

            // 属性：平静开局，理智/体力/手电满值
            PressureValue = GameConstants.PressureStart,
            SanityValue = GameConstants.SanityStart,
            StaminaValue = GameConstants.StaminaStart,
            GradeScore = GameConstants.GradeScoreStart,
            ViolationScore = 0,
            ConsecutiveLowSanityDays = 0,

            // 生活：宿舍分满分、饭卡按月额、衣服干净、手电关
            DirtValue = 0f,
            DirtyPenaltyDay = 0,
            DormScore = GameConstants.DormScoreStart,
            MoneyBalance = GameConstants.MoneyAllowancePerMonth,
            MoneyLastGrantMonth = 0,
            BatteryValue = GameConstants.BatteryStart,
            FlashlightOn = false,

            // 处分：无记录
            Punishment = default,

            // 进度类账本全部留空（列表字段初始化器已 new()）
            // ActiveQuests / CompletedQuests / Items / TakenPickupIds / ExamHistory /
            // DiaryEntries / MoneyLedger / LearnedInfoIds / DiscoveredClues / NPCRelations

            // 新周目必须带出生点：HasPlayerPosition=false 的语义是「旧档缺字段，保持当前位置」，
            // 用在开局上就等于把玩家留在上一周目结束的地方。
            HasPlayerPosition = true,
            PlayerPosition = new SerializableVector3(
                GameConstants.PlayerSpawnX, GameConstants.PlayerSpawnY, GameConstants.PlayerSpawnZ),
            PlayerRotationY = GameConstants.PlayerSpawnYawDegrees,

            TotalPlayTime = 0f,
        };
    }

    public struct ItemSlotSaveData
    {
        public string ItemId;
        public int Count;
    }

    /// <summary>单笔收支流水（v7 起，F-0013-C2）。Amount 正=入账（生活费）/负=支出（餐费…）。</summary>
    public struct MoneyLedgerSaveData
    {
        public int Day;
        public int Amount;
        public string Reason;
    }

    /// <summary>单次考试记录（v8 起，F-0013-A1）。Kind 为 ExamKind 的 int 值；Score 为定档前取整分。</summary>
    public struct ExamRecordSaveData
    {
        public int Day;
        public int Kind;
        public int Score;
    }

    /// <summary>单篇日记（v9 起，F-0013-E3）：当日情感快照 + 自动短评（剧情系统可读的情感线索）。</summary>
    public struct DiaryEntrySaveData
    {
        public int Day;
        public int Weekday;
        public float Pressure;
        public float Sanity;
        public string Note;
    }

    public struct QuestSaveData
    {
        public string QuestId;
        public List<int> ObjectiveProgress;

        /// <summary>
        /// 跑腿状态（v4，F-0011）：取 <see cref="ErrandState"/> 的整数值。
        /// 1=已接（在 ActiveQuests 里），2=已完成（在 CompletedQuests 里以 id 记录）。
        /// 过期不落状态——过期即从 ActiveQuests 摘掉，次日窗口重开可再接。
        /// </summary>
        public int State;

        /// <summary>接单那天的游戏天数（v4）。跨天一律作废，读档后据此判过期。</summary>
        public int AcceptedDay;
    }

    public struct NPCRelationSaveData
    {
        public string NpcId;
        public int Trust;
        public int Suspicion;
        public List<string> CompletedDialogues;
    }

    public struct PunishmentSaveData
    {
        /// <summary>已执行的最高处分档位（0=无）。</summary>
        public int ServedTier;
        /// <summary>待封锁的 FreeTime 时段个数。</summary>
        public int FreeSlotLocks;
        /// <summary>待封锁的整天自由配额。</summary>
        public int DayLocks;
        /// <summary>留校察看：永久封锁。</summary>
        public bool PermanentLockdown;
    }

    /// <summary>
    /// 存档向量：平铺三 float。
    /// Godot 迁移注记（P1a 第 5 批，决策 D-2026-11-02-02 拍板）：**保留平铺 struct 不直连
    /// <see cref="Godot.Vector3"/>**——存档 schema 与引擎类型解耦；引擎类型仅在读写档边界转换
    /// （FromVector3/ToVector3）。字段语义与源仓逐字等价。
    /// </summary>
    public struct SerializableVector3
    {
        public float X;
        public float Y;
        public float Z;

        public SerializableVector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static SerializableVector3 FromVector3(Vector3 v)
        {
            return new SerializableVector3(v.X, v.Y, v.Z);
        }

        public Vector3 ToVector3()
        {
            return new Vector3(X, Y, Z);
        }
    }
}
