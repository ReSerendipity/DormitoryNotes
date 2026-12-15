using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 班级排名与考试社交/压抑联动纯逻辑（A2 / F-0013-A2，GDD §3.4"排名波动直接影响社交
    /// （被夸奖/被嘲笑）与压抑值" + §4.3.2 学业高压节点 +3~5）。
    /// 与 <see cref="ExamRules"/> 同族：确定性、零场景依赖、纯逻辑测试直接断言。
    ///
    /// **排名是纯函数、零存档改动**：同学分数确定性生成（固定能力值均匀铺开 30~95 +
    /// 复用 <see cref="SocialEventRules.Roll"/> 的逐次波动——**不造第二套 hash**，D3/B4 教训），
    /// 玩家分已在 ExamHistory，"上次排名"也从历史重算——"排名倒退"判定不需要任何新字段。
    ///
    /// 压抑（§4.3.2 学业高压节点 +3~5 取中）：月考/期中/期末成绩揭晓 +4；排名较上次倒退再 +3；
    /// 周测不压（§4.3.2 未列周测，GDD 定性"小压力源"）；排名提升不减压（§4.2 压抑只增不减）。
    /// 社交（被夸奖/被嘲笑）：按成绩档位给信任增量 +2/+1/-1/-3，由 DialogueSystem 应用到目标
    /// （Core 决定"多少"，NPC 侧决定"谁"——全班反应等 D 块社交再扩，同 B3 注释）。
    /// Godot 迁移注记（P1a 第 5 批）：UnityEngine.Mathf → Godot Mathf，语义等价。
    /// </summary>
    public static class RankRules
    {
        /// <summary>
        /// 同学的固定能力值：按名册序号在 [ClassmateAbilityMin, ClassmateAbilityMax] 均匀铺开
        /// （i=0 最弱 30，i=ClassSize-1 最强 95——玩家 100 分可稳拿第一，0 分必垫底）。
        /// </summary>
        public static float ClassmateAbility(int classmateIndex)
        {
            int last = GameConstants.ClassSize - 1;
            // Godot Mathf 无 Clamp01，用 Clamp 等价表达（语义同源仓 Mathf.Clamp01）
            float t = Mathf.Clamp((float)classmateIndex / last, 0f, 1f);
            return Mathf.Lerp(GameConstants.ClassmateAbilityMin, GameConstants.ClassmateAbilityMax, t);
        }

        /// <summary>
        /// 某次考试中某位同学的成绩：能力值 + 该次考试的确定性波动（±波动幅度一半）。
        /// 同一 (examDay, classmateIndex) 永远同一分——排名可从 ExamHistory 完整重算。
        /// </summary>
        public static float ClassmateScore(int examDay, int classmateIndex)
        {
            float variation = (SocialEventRules.Roll(examDay, classmateIndex) - 0.5f)
                * GameConstants.ClassmateVariationRange;
            return Mathf.Clamp(ClassmateAbility(classmateIndex) + variation, 0f, 100f);
        }

        /// <summary>
        /// 玩家在该次考试中的班级排名：1 + 成绩严格高于玩家的同学数（并列靠前，无同名次展开）。
        /// </summary>
        public static int RankOf(float playerScore, int examDay)
        {
            int rank = 1;
            for (int i = 0; i < GameConstants.ClassSize; i++)
            {
                if (ClassmateScore(examDay, i) > playerScore)
                    rank++;
            }
            return rank;
        }

        /// <summary>
        /// 成绩揭晓的压抑增量：大考（月考/期中/期末）揭晓 +PressureExamReveal；
        /// 排名较上次倒退再 +PressureRankDrop；周测揭晓本身不压（GDD"小压力源"，§4.3.2 未列）。
        /// </summary>
        public static int PressureDeltaFor(ExamKind kind, bool rankDropped)
        {
            int delta = 0;
            if (kind == ExamKind.MonthlyExam || kind == ExamKind.Midterm
                || kind == ExamKind.FinalExam || kind == ExamKind.Gaokao)
                delta += GameConstants.PressureExamReveal;
            if (rankDropped)
                delta += GameConstants.PressureRankDrop;
            return delta;
        }

        /// <summary>
        /// 成绩档位对应的信任增量（被夸奖/被嘲笑；GDD §3.4 及格档"部分 NPC 态度变差"）。
        /// </summary>
        public static int TrustDeltaFor(GradeBand band)
        {
            switch (band)
            {
                case GradeBand.Excellent: return GameConstants.TrustDeltaExcellent;
                case GradeBand.Good:      return GameConstants.TrustDeltaGood;
                case GradeBand.Pass:      return GameConstants.TrustDeltaPass;
                default:                  return GameConstants.TrustDeltaFail;
            }
        }
    }
}
