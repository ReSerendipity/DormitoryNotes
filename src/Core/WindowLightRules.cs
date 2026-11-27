namespace DormitoryNotes.Core
{
    /// <summary>
    /// 夜景窗光纯逻辑（F-0015-E1，TestingStrategy §4.1：可测的部分留纯逻辑）。
    /// （P1c 第 9 批直迁；xUnit 见 tests/WindowLightRulesTests.cs。）
    ///
    /// 只回答两件事：
    /// ① 某个时刻这一组窗户该不该亮（宿舍跟熄灯 23:30、教学楼跟晚自习结束 22:30）；
    /// ② 某面立面上的第 (row, column) 格窗是否被抽亮。
    ///
    /// ②必须**确定性**：搭建工具是幂等的，同一格在两轮 Setup 里必须得到同样的结论，
    /// 否则"夜里哪几扇窗亮"每重搭一次就换一批，审计无法钉数、观感也无法验收。
    /// 因此用乘法散列 + 取模，不用 System.Random（其序列依赖调用次序，重排搭建步骤就会变脸），
    /// 也不用 string.GetHashCode（跨运行时不保证稳定）。
    /// </summary>
    public static class WindowLightRules
    {
        // 散列常数：取三个互质的奇数质数，保证 (salt,row,column) 的每一位都能影响结果。
        private const int SaltMix = 73856093;
        private const int RowMix = 19349663;
        private const int ColumnMix = 83492791;

        /// <summary>salt 上限：再大就会让 salt*SaltMix 溢出 int（溢出本身仍确定，但避开它才好手算复核）。</summary>
        public const int MaxSalt = 29;

        /// <summary>
        /// 该组的灭灯时刻（当日分钟）；None 返回 -1 表示"永不参与"。
        /// </summary>
        public static int OffMinuteFor(WindowLightGroup group)
        {
            if (group == WindowLightGroup.Dormitory)
                return GameConstants.WindowGlowDormitoryOffMinute;
            if (group == WindowLightGroup.Teaching)
                return GameConstants.WindowGlowTeachingOffMinute;
            if (group == WindowLightGroup.Gatehouse)
                return GameConstants.WindowGlowGatehouseOffMinute;
            return -1;
        }

        /// <summary>
        /// 这一组窗此刻该亮吗？黄昏起亮，各自灭灯点后整夜不亮（不做"凌晨回亮"——
        /// 住校的真实节律是灭了就是灭了，也才有 23:30 整栋楼一瞬间黑掉的那一下）。
        /// </summary>
        public static bool IsGroupLit(WindowLightGroup group, int minute)
        {
            int off = OffMinuteFor(group);
            if (off < 0)
                return false;

            return minute >= GameConstants.WindowGlowOnMinute && minute < off;
        }

        /// <summary>
        /// M7BL：这一格窗的起亮时刻（当日分钟）。原来 18:00 全组同一分钟一起亮，
        /// 25 块「啪」地一声全开；现在按格错开，顺序由节点序号确定性给出
        /// （同一份场景每轮一致，不用随机数，审计才钉得住）。
        ///
        /// 两个例外必须为 0 偏移：
        /// ① 教学组 0/3/6/9/12 这 5 格正是黄昏组 `DuskLitWindows` 占的格子
        ///    （`CampusSpike` 按 `teachLit` 的 i += 3 取的），18:00 黄昏组让位给 WGlow，
        ///    这几格要是晚亮就会先黑一下再亮，比不换批更难看；
        /// ② 门房组只有一格，没有错开的余地。
        /// </summary>
        public static int OnMinuteForPiece(WindowLightGroup group, int pieceIndex, int staggerMinutes)
        {
            if (staggerMinutes <= 0 || pieceIndex < 0)
                return GameConstants.WindowGlowOnMinute;
            if (group == WindowLightGroup.Teaching)
            {
                if (pieceIndex < 14 && pieceIndex % 3 == 0)
                    return GameConstants.WindowGlowOnMinute;
                return GameConstants.WindowGlowOnMinute + 1 + pieceIndex * 5 % staggerMinutes;
            }
            if (group == WindowLightGroup.Dormitory)
            {
                // 宿舍只有两片：第二片晚 2 分钟，夜里看着像自己那间先开灯。
                return GameConstants.WindowGlowOnMinute + (pieceIndex * 2 > staggerMinutes ? staggerMinutes : pieceIndex * 2);
            }
            return GameConstants.WindowGlowOnMinute;
        }

        /// <summary>
        /// 确定性抽亮：同一 (salt, row, column) 恒得同一结论。
        /// salt 由调用方按立面给定（教学楼＝楼号×3、宿舍正面 12、背面 14），
        /// 让相邻立面不至于亮出同一列形状。
        /// </summary>
        public static bool IsCellLit(int salt, int row, int column)
        {
            int h = salt * SaltMix ^ row * RowMix ^ column * ColumnMix;
            int bucket = (h % 100 + 100) % 100;
            return bucket < GameConstants.WindowGlowLitPercent;
        }
    }
}
