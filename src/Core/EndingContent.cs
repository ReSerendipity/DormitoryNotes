using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 结局面板文案表（SYS-01b / 设计稿 §2，P1e 第 15 批直迁，零文案改动）。
    ///
    /// **占位文案候用户审改**：四轨正文均为源仓程序化占位，每轨 3~5 句、中性克制，
    /// 只负责把演出链路跑通；用户逐条审改后只需替换本文件文本，面板与判定框架不动。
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
                    return "最后一周的夜里，走廊的灯一直亮着。" +
                           "你记不清自己在哪一天开始分不清梦和醒，只记得窗外的天始终没有亮起来。" +
                           "学期就这样结束了，没有人问你发生了什么。" +
                           "你带着那段时间留下的东西，离开了这所学校。";

                case EndingTrack.E2_Escape:
                    return "你在最后一个星期翻过那道墙，三次。" +
                           "墙外的路比想象中更安静，安静得让你一时不知道该往哪走。" +
                           "成绩单发下来时，你的名字落在队伍的后半段。" +
                           "你终于离开了这里，只是没有人能说清，这算不算你想要的自由。";

                case EndingTrack.E3_Ordinary:
                    return "期末考试结束，成绩单上是意料之中的名次。" +
                           "你收拾好行李，和室友道别，像每个学期结束时那样。" +
                           "没有特别的事发生，也没有特别的话要说。" +
                           "你回到家里，把书包放下，准备迎接又一个普通的假期。";

                case EndingTrack.E4_Breakthrough:
                    return "最后一次考试结束，你在榜单前站了一会儿。" +
                           "那些曾经压得你喘不过气的日子，好像在这一刻松开了一点。" +
                           "你试着和过去的自己说话，没有责怪，也没有原谅，只是把话说完。" +
                           "走出校门时，你第一次觉得，前面的路可以自己选。";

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
                   $"社交参与：{socialCount} 次";
        }
    }
}
