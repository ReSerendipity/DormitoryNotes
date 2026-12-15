namespace DormitoryNotes.Core
{
    /// <summary>
    /// 区域种类：AreaRegistry / AreaVolume 用它回答"玩家在哪栋楼第几层"。
    /// A 期先落宿舍楼 1 层与楼外，其余值为后续 B~E 期预留。
    /// </summary>
    public enum AreaKind
    {
        Outside = 0,          // 楼外（操场/广场/路/湖/墙外窄道）
        DormitoryHall,        // 宿舍楼门厅（1 层入口过渡）
        DormitoryCorridor,    // 宿舍楼走廊（含每层公共走道）
        DormitoryRoom,        // 宿舍楼寝室（单间）
        DormitoryStairwell,   // 宿舍楼楼梯间/坡道
        DormitoryShared,      // 宿舍楼公共区域（水房/洗衣间，B 期启用）
        TeachingBuildingHall,
        TeachingBuildingCorridor,
        TeachingBuildingClassroom,
        TeachingBuildingStairwell,
        LibraryHall,
        LibraryCorridor,
        LibraryReadingRoom,
        LibraryStairwell,
        CanteenHall,
        CanteenDiningArea,
        CanteenKitchen,
        CanteenStairwell
    }

    /// <summary>
    /// 压抑值阶段，对应世界从正常走向压抑化的5个阶段。
    /// </summary>
    public enum PressureStage
    {
        Normal,      // 0-20
        Unease,      // 21-40
        Distortion,  // 41-60
        Collapse,    // 61-80
        Abyss        // 81-100
    }

    /// <summary>
    /// 每日时段，驱动日程切换。对齐现实中国住校生作息（5:30 起 / 23:30 熄灯）。
    /// </summary>
    public enum TimePeriod
    {
        Dawn,            // 05:30-06:00 起床洗漱
        MorningExercise, // 06:00-06:30
        MorningStudy,   // 06:30-07:00
        Breakfast,      // 07:00-07:30
        MorningClass,   // 07:30-12:00
        Lunch,          // 12:00-12:30
        NoonBreak,     // 12:30-14:00
        AfternoonClass, // 14:00-17:30
        FreeTime,      // 17:30-18:30
        EveningStudy,  // 18:30-21:30 晚自习
        DormitoryDuty, // 21:30-22:30 宿舍内务（洗澡/洗漱/洗衣服）
        DormStudy,     // 22:30-23:30 宿舍自习（床头灯学习）
        LightsOut       // 23:30-05:30 就寝
    }

    /// <summary>
    /// 星期，驱动每周结构。
    /// </summary>
    public enum Weekday
    {
        Monday, Tuesday, Wednesday, Thursday, Friday, Saturday, Sunday
    }

    /// <summary>
    /// 考试种类（A1 / F-0013-A1，GDD §3.4 考试制度）。
    /// v0.2 五场：摸底 day1 / 期中 day4 / 期末 day7 / 一模 day13 / 高考 day19。
    /// </summary>
    public enum ExamKind
    {
        None,
        WeeklyTest,   // 周测：周六小考（v0.2 二十一 Rip 程里不再排，保留解析旧档）
        MonthlyExam,  // 月考槽：v0.2 起用作「一模」
        Midterm,      // 期中：day4
        FinalExam,    // 期末：上学期末 day7（不再触发结局）
        MockExam,     // 摸底：day1，只建基线，不压不锁
        Gaokao,       // 高考：day19 估分，结局在这一场开
    }

    /// <summary>
    /// 学业成绩档位（GDD §3.4：90 优秀 / 70 良好 / 50 及格 / <50 不及格）。
    /// </summary>
    public enum GradeBand
    {
        Fail,      // <50 不及格（A3 后果链：补课/抄写→家长谈话）
        Pass,      // 50-69 及格（班主任找谈话，部分 NPC 态度变差）
        Good,      // 70-89 良好
        Excellent, // 90-100 优秀（NPC 尊重，解锁特定线索）
    }

    /// <summary>
    /// 游戏全局状态。
    /// </summary>
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Dialogue,
        Cutscene,
        GameOver
    }

    /// <summary>
    /// 理智值分档，决定臆想触发强度。
    /// </summary>
    public enum SanityTier
    {
        Stable,    // 80-100
        Uneasy,    // 60-79
        Disturbed, // 40-59
        Critical,  // 20-39
        Breaking   // 0-19
    }

    /// <summary>
    /// 高考结局轨道（SYS-01 / GDD §12）。判定表见 <see cref="EndingRules"/>：
    /// 先中先得，E3 为默认兜底；E5 真相轨本版只保留枚举位（剧情线搁置，不参与判定）。
    /// </summary>
    public enum EndingTrack
    {
        E1_Collapse,        // 崩溃：《长夜》
        E2_Companied,          // 逃离：《围墙之外》
        E3_Ordinary,        // 平凡：《又是普通的一学期》
        E4_Numb,    // 破茧：《和一个自己讲和》
        E5_Echo    // 真相：预留（候剧情拍板，本版不判定）
    }

    /// <summary>
    /// 夜景窗光分组（F-0015-E1/E3）。熄灯节拍按组切换，各组有各自的灭灯时刻：
    /// 宿舍跟 LightsOut(23:30)、教学楼跟晚自习结束(22:30)、门卫室跟门卫收工(22:00)。
    /// None = 该立面不参与抽亮（图书馆/食堂夜间闭馆保持黑，写实）。
    /// </summary>
    public enum WindowLightGroup
    {
        None = 0,
        Dormitory,
        Teaching,
        Gatehouse
    }
}
