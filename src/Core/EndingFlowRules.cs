namespace DormitoryNotes.Core
{
    /// <summary>
    /// 结局触发/重演判据（SYS-01b）＋持久化键名单一真源（P1e 第 15 批直迁）。
    /// 判定本身在 <see cref="EndingRules"/>；本类只管「什么时候该开面板、什么时候该重演」，
    /// 保持 xUnit 可断言、UI 只做展示。
    ///
    /// 存档方案 A（设计稿 §3）：结局状态不进 SaveData，只用独立小存档记会话级标记
    /// 与一份展示快照（Unity 版走 PlayerPrefs；Godot 直译为 ConfigFile 存
    /// user://ending_state.cfg，键名照搬——存取在 EndingPanel 承载，本类不碰引擎 API）；
    /// 「新开局」清掉标记，避免旧结局串到新周目。
    /// </summary>
    public static class EndingFlowRules
    {
        public const string ReachedKey = "DormitoryNotes.Ending.Reached";
        public const string TrackKey = "DormitoryNotes.Ending.Track";
        public const string PressurePeakKey = "DormitoryNotes.Ending.PressurePeak";
        public const string SanityMinKey = "DormitoryNotes.Ending.SanityMin";
        public const string RankKey = "DormitoryNotes.Ending.Rank";
        public const string SocialCountKey = "DormitoryNotes.Ending.SocialCount";

        /// <summary>期末大考出分且本会话尚未达成过结局时开面板；其它考试不触发。</summary>
        public static bool ShouldOpen(bool alreadyReached, ExamKind kind)
        {
            return !alreadyReached && kind == ExamKind.FinalExam;
        }

        /// <summary>主菜单「继续」在结局标记存在时重演只读展示，不重新判定。</summary>
        public static bool ShouldReplay(bool endingReached)
        {
            return endingReached;
        }
    }
}
