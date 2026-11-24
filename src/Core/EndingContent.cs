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
                // 3e-1（2026-11-18）：五轨对齐 GDD §12——E2《有人陪着》/E4《收场》/
                // E5《回响》为新文案初稿候审改（P8-7）；旧《围墙之外》/《和一个自己讲和》
                // 随轨语义降级退役（git 历史留档）。
                case EndingTrack.E2_Companied:        return "《有人陪着》";
                case EndingTrack.E3_Ordinary:     return "《又是普通的一学期》";
                case EndingTrack.E4_Numb:  return "《收场》";
                case EndingTrack.E5_Echo:          return "《回响》";
                default:                           return string.Empty;
            }
        }

        /// <summary>
        /// 结局面板的轻量编号签（M7AM 页面重设计）：只把枚举轨号与既有轨名做成
        /// “结局 04 · 麻木收束”的眉签，不改任何剧情文案、不新增剧情信息。
        /// </summary>
        public static string TagFor(EndingTrack track)
        {
            switch (track)
            {
                case EndingTrack.E1_Collapse: return "结局 01 · 长夜";
                case EndingTrack.E2_Companied: return "结局 02 · 有人陪着";
                case EndingTrack.E3_Ordinary: return "结局 03 · 普通学期";
                case EndingTrack.E4_Numb: return "结局 04 · 麻木收束";
                case EndingTrack.E5_Echo: return "结局 05 · 臆想回响";
                default: return "结局";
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

                case EndingTrack.E2_Companied:
                    // 3e-1 五轨对齐：有人陪着（社交救赎轨，GDD §12.2 基调）。初稿候审改。
                    return "出成绩那天下午，你们几个在操场上坐了很久，谁都没提分数。" +
                           "周远说他今晚肯定睡得着；李笑把饭票分了，一人一半；赵磊说开学前一起去跑步。" +
                           "你说好。考前那晚不管怎么过的，好像都起了点作用——走出考场时，校门口真的有人在等你。" +
                           "臆想还在——走廊的灯还是会闪——但你不总是一个人了。";

                case EndingTrack.E3_Ordinary:
                    return "考完最后一科的那个下午，你把课桌里的卷子整理成一摞，又把柜子清了一遍。" +
                           "值日表还贴在门后，最后一格的名字没有人擦掉。" +
                           "成绩单上是意料之中的名次，不好也不坏。你没有留下什么，也没有带走什么。" +
                           "回家的车上你靠着窗睡了一会儿，醒来时天已经暗了。" +
                           "这个学期就这样过去，像之前很多个学期一样。";

                case EndingTrack.E4_Numb:
                    // 3e-1 五轨对齐：麻木收束（兜底轨，GDD §12.2 基调；围墙外的夜作为意象收尾）。
                    return "交卷铃响，你平静地把笔收进笔袋，把准考证夹回书本里。" +
                           "走廊里人声鼎沸，你顺着人流往外走，谁喊你你都只点点头。" +
                           "成绩单会寄到家里，饭票用到最后一张，值日表上你的名字排在了最后一周。" +
                           "围墙外你翻过几次的那条路，如今一步就跨过去了——好像什么都没发生。" +
                           "一切结束了。夏天来了，又好像没来。";

                case EndingTrack.E5_Echo:
                    // 3e-1 五轨对齐：臆想回响（高压抑+高线索门控；GDD §12.2 原文基调——
                    // 画面留白，不做任何超自然定性，留给玩家自己解释）。初稿候审改。
                    return "考完最后一科，你随人流走出考场。夏天的太阳很晃眼，蝉鸣铺天盖地。" +
                           "墙角那里，仿佛站着一个人影——你停下脚步，看了大概一秒。" +
                           "然后你转过头，继续往校门走。身后没有人叫你的名字。" +
                           "走廊的脚步声、多出来的名单、湖心的反光，你这一学期记住的那些，" +
                           "到底是学校的，还是你的？你没有答案，也走了出去。";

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
