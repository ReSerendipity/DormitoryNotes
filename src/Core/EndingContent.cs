using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 结局面板文案表（SYS-01b / 设计稿 §2，P1e 第 15 批直迁）。
    ///
    /// **文案定稿（D9 审改，2026-11-16）**：源仓 Unity 同名文件的四轨正文与占位文本
    /// 逐字相同且自述「占位文案候用户审改」，源仓无真文案——D9 初稿（2026-11-04）经用户
    /// 授权审改定稿：修正时间表述与压缩学期口径的偏差（E1「最后几周」→「收尾的那几天」、
    /// E2「最后一个星期」→「期末那一周」与 EndingRules 期末周术语对齐、E4「这半年」→「这一学期」、
    /// E3「最后一周的名字」→「最后一格的名字」），其余措辞沿用初稿。
    /// 四轨正文与 `reports/ending-content-draft-2026-11-04.md` 逐字一致，每段 80~150 字，
    /// 语气沿用中性克制，语义对齐各轨触发条件；标题与判定依据未改。
    /// E5 真相轨本版不判定、不展示——<see cref="TitleFor"/> / <see cref="BodyFor"/> 返回空串，
    /// 不在文案层为搁置剧情编造结尾。
    /// （Unity→Godot：Mathf.Clamp 为纯托管等价，语义零变化。）
    /// </summary>
    public static class EndingContent
    {
        public static string TitleFor(EndingTrack track)
        {
            switch (track)
            {
                case EndingTrack.E1_Collapse:      return "《长夜》";
                case EndingTrack.E2_Escape:        return "《围墙之外》";
                case EndingTrack.E3_Ordinary:     return "《又是普通的一学期》";
                case EndingTrack.E4_Breakthrough:  return "《和一个自己讲和》";
                default:                           return string.Empty;
            }
        }

        public static string BodyFor(EndingTrack track)
        {
            switch (track)
            {
                case EndingTrack.E1_Collapse:
                    return "学期收尾的那几天，你把闹钟又提前了十分钟，也把想说的话又咽回去一次。" +
                           "夜里走廊的灯照在门缝上，你盯着天花板，分不清自己是醒着还是在做梦。" +
                           "成绩单发下来时，你已经没有力气去看那个名次。没有人问你撑得怎么样。" +
                           "你带着那段日子的痕迹离开，很久以后才敢承认，那不是懒，也不是脆弱，只是撑到了尽头。";

                case EndingTrack.E2_Escape:
                    return "期末那一周，你翻过那道墙三次。" +
                           "第一次是试探，第二次成了习惯，第三次你不再看校门的方向。" +
                           "墙外的路比校园里安静，安静得让人不知道往哪走。" +
                           "成绩出来那天，你的名字排在队伍的后半段。你没有后悔，也说不清得到了什么。" +
                           "你终于离开了那里，带着一个还没想明白的答案。";

                case EndingTrack.E3_Ordinary:
                    return "考完最后一科的那个下午，你把课桌里的卷子整理成一摞，又把柜子清了一遍。" +
                           "值日表还贴在门后，最后一格的名字没有人擦掉。" +
                           "成绩单上是意料之中的名次，不好也不坏。你没有留下什么，也没有带走什么。" +
                           "回家的车上你靠着窗睡了一会儿，醒来时天已经暗了。" +
                           "这个学期就这样过去，像之前很多个学期一样。";

                case EndingTrack.E4_Breakthrough:
                    return "最后一次考试结束，你在榜单前站了一会儿，自己的名字排在前几行。" +
                           "这一学期你做过很多件小事：替人带过午饭，在走廊里陪人说过几次话，也在该开口的时候没有躲开。" +
                           "那些压得人喘不过气的日子没有消失，只是你学会了在中间歇一口气。" +
                           "走出校门时，你给几个名字发了消息。前面的路还长，这一次你想自己选。";

                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// 判定依据展示（四项数值快照）。社交计数由 SocialEventDirector.TriggeredCount 提供；
        /// 排名展示同时给出名次与百分位，避免玩家只看到冷冰冰的班级序号。
        /// </summary>
        public static string BasisText(float pressurePeak, float sanityMin, int rank, int socialCount)
        {
            float percent = EndingRules.ExamRankPercent(rank);
            int total = GameConstants.ClassSize + 1;
            return "判定依据\n" +
                   $"压抑峰值：{pressurePeak:0.#}（崩溃线 {EndingRules.CollapsePressureLine:0}）\n" +
                   $"理智谷值：{sanityMin:0.#}（崩溃线 {EndingRules.CollapseSanityLine:0}）\n" +
                   $"期末排名：第 {Mathf.Clamp(rank, 1, total)} 名 / {total} 人（百分位 {percent:0.#}%）\n" +
                   $"社交参与：{socialCount} 次" +
                   // P7 批 3c：线索佐证行（只加展示，不改判定线；ClueSystem 缺席时省略）
                   (ClueSystem.Instance != null
                       ? "\n" + ClueSystem.Instance.BasisText()
                       : string.Empty);
        }
    }
}
