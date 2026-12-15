using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 结局面板文案表（SYS-01b / 设计稿 §2，P1e 第 15 批直迁）。
    ///
    /// **v0.2 重写（2026-12-15）**：五段正文全部按 2006 年、二十一天、四个女生的口径重写——
    /// 周晚/李笑/赵蕾、六月初夏、零钱与饭卡、中巴车、估分而不是"出成绩"；
    /// 删掉 1996 口径的旧道具（准考证夹书、饭票、夏天七月）与"臆想还在"这类坐实超自然的句子。
    /// 每段 80~150 字，语气中性克制，E5 保持画面留白、不做任何定性。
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
                    // v0.2 重写：不写诊断、不写"崩溃"，只写一个具体的人怎么撑到尽头。
                    return "最后那几天，你把闹钟又提前了十分钟，也把想说的话又咽回去一次。" +
                           "夜里走廊的灯照在门缝上，你盯着天花板，分不清自己是醒着还是睡着了。" +
                           "估完分从教室出来，太阳很大，你站在台阶上，忽然想不起自己刚才写了什么。" +
                           "没有人问你撑得怎么样。你带着那段日子的痕迹离开，很久以后才敢承认：" +
                           "那不是懒，也不是脆弱，只是撑到了尽头。";

                case EndingTrack.E2_Companied:
                    // v0.2：四个人的具体动作，不写"友谊万岁"；六月，不是七月。
                    return "估完分那天下午，你们四个在操场坐到天快黑，谁都没提分数。" +
                           "周晚说她今晚肯定睡得着；李笑把攒下的零钱分了，一人一半；赵蕾说开学前一起去跑一次。" +
                           "你说好。考前那几晚不管怎么过的，好像都起了点作用——走出考场时，校门口真的有人在等你。" +
                           "走廊的灯还是会闪，夜里还是会有声音，但你不总是一个人了。";

                case EndingTrack.E3_Ordinary:
                    return "考完最后一科，你把课桌里的卷子整理成一摞，又把柜子清了一遍。" +
                           "值日表还贴在门后，最后一格的名字没有人擦掉。" +
                           "估出来的分是意料之中的样子，不好也不坏。你没有留下什么，也没有带走什么。" +
                           "回家的中巴上你靠着窗睡了一会儿，醒来时天已经暗了。" +
                           "这个学期就这样过去，像之前很多个学期一样。";

                case EndingTrack.E4_Numb:
                    // v0.2：麻木的具体动作；去掉"准考证夹回书本"这类九十年代意象里的旧道具感，
                    // 改成 2006 县城考场门口真实会发生的事。
                    return "交卷铃响，你平静地把笔收进笔袋，把草稿纸叠好放在桌角。" +
                           "走廊里人声鼎沸，你顺着人流往外走，谁喊你你都只点点头。" +
                           "成绩单会寄到家里，食堂的饭卡还剩几块钱，值日表上你的名字排在了最后一周。" +
                           "围墙外那条你翻过几次的路，如今一步就跨过去了——好像什么都没发生。" +
                           "六月来了，又好像没来。";

                case EndingTrack.E5_Echo:
                    // v0.2：画面留白，不做任何超自然定性。
                    return "估完分，你随人流走出考场。六月的太阳很晃眼，蝉在操场边的杨树上叫。" +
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
            int total = GameConstants.ClassSize + 1;
            return "这一学期，账是这样的\n" +
                   $"心里最沉的时候：{pressurePeak:0.#}（到 {EndingRules.CollapsePressureLine:0} 就撑不住了）\n" +
                   $"最清醒的时候：{sanityMin:0.#}（低到 {EndingRules.CollapseSanityLine:0} 就乱了）\n" +
                   $"最后一次大考：第 {Mathf.Clamp(rank, 1, total)} 名，全班 {total} 人\n" +
                   $"和人说过话：{socialCount} 次" +
                   // P7 批 3c：线索佐证行（只加展示，不改判定线；ClueSystem 缺席时省略）
                   (ClueSystem.Instance != null
                       ? "\n" + ClueSystem.Instance.BasisText()
                       : string.Empty);
        }
    }
}
