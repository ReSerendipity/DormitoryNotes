namespace DormitoryNotes.Core
{
    /// <summary>
    /// 情报选条纯逻辑（D2 / F-0013-D2）：口耳相传时"从还没听过的情报里按 day 确定性选一条"。
    /// 逐字直迁自 Unity InfoSystem.LearnNextUnlearned 的取样式
    /// <c>(day * 7 + remaining.Count * 13) % remaining.Count</c>——无随机、同日同余量得同一条
    /// （与 D3/SocialEventRules 的确定性取样同口径）。
    ///
    /// 为什么拆成纯函数：InfoSystem 是 Node（引擎外宿主构造即 Fatal），
    /// 而取样式是无引擎依赖的纯算术——按双轨测试口径放进 xUnit 穷举，
    /// 账本/通知/存档往返仍由 headless 断言承载。
    /// </summary>
    public static class InfoRules
    {
        /// <summary>
        /// 在"未听清单"里应取的索引。remainingCount ≤ 0 返回 -1（调用方据此判定"全学完、静默跳过"）。
        /// 公式与 Unity 完全一致：多乘的 7/13 是让 day 与存量都参与错位的素因子。
        /// </summary>
        public static int PickNextIndex(int day, int remainingCount)
        {
            if (remainingCount <= 0)
                return -1;

            return (day * 7 + remainingCount * 13) % remainingCount;
        }
    }
}
