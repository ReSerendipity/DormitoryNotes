namespace DormitoryNotes.Core
{
    /// <summary>
    /// 章节表（v0.2 重构：7 章 / 21 天，高三上学期 → 高考）。
    ///
    /// 约定：
    ///   · 一天 = 章内的一个游戏日，**章内不跳时间**；
    ///   · 章与章之间走一句"时间跳跃"过场（<see cref="TransitionFor"/>），
    ///     过场只交代季节与事件节点，不替玩家做选择；
    ///   · 章首日 = 该章第 1 天（day 1/4/7/10/13/16/19），供 UI 判断是否要放过场。
    ///
    /// 与 ExamRules 的对应（改章节必须同步）：
    ///   第 1 章 day1 摸底 · 第 2 章 day4 期中 · 第 3 章 day7 上学期期末 ·
    ///   第 5 章 day13 一模 · 第 7 章 day19 高考。
    /// </summary>
    public static class ChapterRules
    {
        public const int ChapterCount = 7;
        public const int DaysPerChapter = GameConstants.SemesterDays / ChapterCount; // 21/7 = 3

        /// <summary>章号（1..7）。学期外钳到首/末章，避免调用方各自兜底。</summary>
        public static int ChapterOf(int day)
        {
            if (day <= 1) return 1;
            if (day >= GameConstants.SemesterDays) return ChapterCount;
            return ((day - 1) / DaysPerChapter) + 1;
        }

        public static int FirstDayOf(int chapter)
        {
            int c = Clamp(chapter);
            return ((c - 1) * DaysPerChapter) + 1;
        }

        public static int LastDayOf(int chapter)
        {
            return FirstDayOf(chapter) + DaysPerChapter - 1;
        }

        /// <summary>是否章首日（章首才放过场；同一天重复进出不重放）。</summary>
        public static bool IsChapterStart(int day)
        {
            return day >= 1 && day <= GameConstants.SemesterDays && (day - 1) % DaysPerChapter == 0;
        }

        /// <summary>章名。用于存档页与"第 N 章"眉签，不带书名号。</summary>
        public static string TitleOf(int chapter)
        {
            switch (Clamp(chapter))
            {
                case 1: return "开学";
                case 2: return "期中";
                case 3: return "入冬";
                case 4: return "寒假";
                case 5: return "倒计时";
                case 6: return "最后一百天";
                default: return "高考";
            }
        }

        /// <summary>该章的日历标签（2005-09 ~ 2006-06；章内日期不精确到日，只到旬）。</summary>
        public static string DateLabelOf(int chapter)
        {
            switch (Clamp(chapter))
            {
                case 1: return "2005 年 9 月";
                case 2: return "2005 年 9 月末";
                case 3: return "2005 年 11 月";
                case 4: return "2006 年 1 月";
                case 5: return "2006 年 3 月";
                case 6: return "2006 年 4 月";
                default: return "2006 年 6 月";
            }
        }

        /// <summary>章尾的一句过场（进入下一章时显示）。最后一章返回空串。</summary>
        public static string TransitionFor(int chapter)
        {
            switch (Clamp(chapter))
            {
                case 1: return "九月过去了。梧桐叶落了一地，扫了又落。";
                case 2: return "天气说凉就凉。水房门口开始排队，熄灯后有人躲在被子里背书。";
                case 3: return "期末考完就是寒假。你回家过了年，正月初八又坐上回县城的班车。";
                case 4: return "三月开学，教室后墙挂上了倒计时牌：离高考还有九十天。";
                case 5: return "一模考完，卷子讲了一个星期。倒计时牌翻到了六十。";
                case 6: return "五月过完，教室里的座位空了几个。倒计时牌只剩最后几天。";
                default: return string.Empty;
            }
        }

        /// <summary>章首过场（进入该章第一天时显示）。第 1 章是开场，不重复交代。</summary>
        public static string OpeningFor(int chapter)
        {
            switch (Clamp(chapter))
            {
                case 1: return "2005 年 9 月。你提着一只编织袋，走进临江县一中的校门。";
                case 2: return "摸底考的成绩贴在教务处门口，红纸黑字，从第一名排到最后一名。";
                case 3: return "天转凉了。走廊尽头的窗户关不严，风一夜一夜地灌。";
                case 4: return "期末考完，宿舍楼一夜之间空了大半。";
                case 5: return "三月，倒计时牌挂到了教室后墙。";
                case 6: return "四月。体检、志愿草表、家长会，一件接一件地来。";
                default: return "六月七日。考场设在县二中，你六点就醒了。";
            }
        }

        private static int Clamp(int chapter)
        {
            if (chapter < 1) return 1;
            return chapter > ChapterCount ? ChapterCount : chapter;
        }
    }
}