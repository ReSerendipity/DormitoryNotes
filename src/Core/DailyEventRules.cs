using System.Collections.Generic;

namespace DormitoryNotes.Core
{
    /// <summary>一天的"今天会发生什么"（P0-19）。</summary>
    public sealed class DailyEventDef
    {
        public int Day { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Text { get; init; } = string.Empty;
    }

    /// <summary>
    /// 每日一事件表（v0.2：21 天 × 每天 1 条，2026-12-15）。
    ///
    /// 定位：这一天**学校里会发生的事**，不是任务目标。写法照 P0-01 口径——
    /// 一句话说清"今天有什么不一样"，不写"任务/目标/到达/结算"。
    /// 每条都必须落在 2006 年县城高中的真实节律上（报到、摸底、期末、寒假返校、
    /// 一模、体检、志愿草表、高考、估分），不用任何 2010 年以后的物件。
    ///
    /// 与 <see cref="ChapterRules"/> 一一对应：第 1~3 天开学、4~6 摸底、7~9 入冬、
    /// 10~12 寒假、13~15 倒计时、16~18 最后一百天、19~21 高考。
    /// </summary>
    public static class DailyEventRules
    {
        private static readonly DailyEventDef[] Table =
        {
            new() { Day = 1, Title = "摸底",
                Text = "报到当天下午就摸底，考的是初中底子。编班名单贴在教务处门口。" },
            new() { Day = 2, Title = "领东西",
                Text = "宿舍楼下领床单被套，报名字登记。被子是旧的，晒过太阳。" },
            new() { Day = 3, Title = "第一夜",
                Text = "熄灯以后走廊还有脚步声。别开门看，睡着了就听不见了。" },

            new() { Day = 4, Title = "期中",
                Text = "期中考试，上午两场，考场在二号楼。考完还要接着上课。" },
            new() { Day = 5, Title = "出分",
                Text = "成绩贴在教务处门口，从第一名排到最后一名。" },
            new() { Day = 6, Title = "电话",
                Text = "传达室喊你的名字，家里打来的。接完记得说这边都好。" },

            new() { Day = 7, Title = "期末",
                Text = "上午语文，下午数学。考完这一场，这学期就过去一半。" },
            new() { Day = 8, Title = "放假",
                Text = "收拾东西回家。被褥卷起来，柜子里的咸菜罐别忘了。" },
            new() { Day = 9, Title = "返校",
                Text = "正月初八，六点半的班车。车上全是回县城的学生。" },

            new() { Day = 10, Title = "在家",
                Text = "白天帮家里干活，晚上在灯下做题。桌子小，卷子摊不开。" },
            new() { Day = 11, Title = "行李",
                Text = "回校的行李里多了一罐咸菜，母亲塞的，说省着吃。" },
            new() { Day = 12, Title = "开学",
                Text = "交寒假作业，领新课本。书摞起来有半人高。" },

            new() { Day = 13, Title = "一模",
                Text = "一天考完四场。考场的钟走得比教室的快。" },
            new() { Day = 14, Title = "讲评",
                Text = "卷子发下来，错题抄三遍。抄完手是酸的，脑子是空的。" },
            new() { Day = 15, Title = "倒计时牌",
                Text = "教室后墙挂上了牌子：离高考还有九十天。" },

            new() { Day = 16, Title = "体检",
                Text = "早上空腹，去县医院。排队排到中午，抽血的时候别看书。" },
            new() { Day = 17, Title = "志愿草表",
                Text = "班主任发下志愿草表。周末带回家，和家里商量。" },
            new() { Day = 18, Title = "家长会",
                Text = "下午三点，教室。家长坐你的位子，你站在走廊等。" },

            new() { Day = 19, Title = "高考·第一天",
                Text = "语文、数学。考场在县二中，六点就醒了。" },
            new() { Day = 20, Title = "高考·第二天",
                Text = "文综、外语。考完最后一科，走廊里全是人。" },
            new() { Day = 21, Title = "估分",
                Text = "回校领答案，估分，填志愿草表。表交上去，就等通知书了。" },
        };

        public static IReadOnlyList<DailyEventDef> All => Table;

        /// <summary>按天取事件；学期外返回 null（不替越界天数编内容）。</summary>
        public static DailyEventDef? ForDay(int day)
        {
            if (day < 1 || day > Table.Length)
                return null;
            return Table[day - 1];
        }
    }
}