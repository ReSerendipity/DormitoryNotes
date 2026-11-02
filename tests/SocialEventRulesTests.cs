using System;
using System.Collections.Generic;
using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 社交短事件取样纯逻辑回归（D3 / F-0013-D3）。
    /// 直迁自 Unity 仓 EditMode SocialEventRulesTests（逐用例语义等价）。
    /// </summary>
    public class SocialEventRulesTests
    {
        [Fact]
        public void Roll_IsDeterministic_ForSameDayAndSeed()
        {
            Assert.Equal(SocialEventRules.Roll(7, 42), SocialEventRules.Roll(7, 42));
            Assert.InRange(SocialEventRules.Roll(7, 42), 0f, 1f); // [0,1)
            Assert.True(SocialEventRules.Roll(7, 42) < 1f);
        }

        [Fact]
        public void Roll_VariesAcrossDays()
        {
            // 大样本上不同天有差异（确定性 hash 对不同 day 不恒等）
            bool anyDifferent = false;
            for (int day = 1; day <= 20; day++)
                if (Math.Abs(SocialEventRules.Roll(day, 5) - SocialEventRules.Roll(1, 5)) > 0.01f)
                    anyDifferent = true;
            Assert.True(anyDifferent);
        }

        private static SocialEventDef Conflict(int seed) => new()
        {
            Id = "c_" + seed, Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
            Notice = "口角", TrustDelta = -2, Seed = seed,
        };

        private static SocialEventDef Reconcile(int seed) => new()
        {
            Id = "r_" + seed, Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
            Notice = "递台阶", TrustDelta = 2, Seed = seed,
        };

        [Fact]
        public void TryPick_SameInputs_ReturnsSameEvent()
        {
            var pool = new List<SocialEventDef> { Conflict(1), Conflict(2), Reconcile(3) };
            Assert.True(SocialEventRules.TryPick(9, pool, 20, 2, out var first));
            Assert.True(SocialEventRules.TryPick(9, pool, 20, 2, out var second));
            Assert.Same(first, second);
        }

        [Fact]
        public void TryPick_AtMostOne_PerDay()
        {
            var pool = new List<SocialEventDef> { Conflict(1), Conflict(2), Conflict(3), Conflict(4) };
            // 扫描 30 天：任何返回 true 的日子只产出一条
            for (int day = 1; day <= 30; day++)
            {
                Assert.True(SocialEventRules.TryPick(day, pool, 10, 2, out var picked));
                Assert.NotNull(picked); // 天花板：只挑一个
            }
        }

        [Fact]
        public void Conflict_PrefersLowTrust_Reconcile_PrefersHighPressure()
        {
            // 高信任：冲突的亲和权重趋近 0，激活分被压低
            float conflictHighTrust = SocialEventRules.ActivationScore(5, Conflict(99), 100, 0);
            float conflictLowTrust = SocialEventRules.ActivationScore(5, Conflict(99), 0, 3);
            Assert.True(conflictLowTrust > conflictHighTrust);

            // 和解：高压抑档激活分更高
            float reconcileHighP = SocialEventRules.ActivationScore(5, Reconcile(99), 50, 3);
            float reconcileLowP = SocialEventRules.ActivationScore(5, Reconcile(99), 50, 0);
            Assert.True(reconcileHighP > reconcileLowP);

            // 高信任日冲突数学上够不着阈值（0.35×(1+0.65×0) 封顶 0.35+…）
            Assert.True(SocialEventRules.ActivationScore(5, Conflict(99), 100, 0) <= 0.35f + 1e-4f);
        }

        [Fact]
        public void QuietDays_Exist_NothingCrossesThreshold()
        {
            var pool = new List<SocialEventDef> { Conflict(1), Reconcile(2), Conflict(3), Reconcile(4) };
            int quietDays = 0;
            for (int day = 1; day <= 28; day++)
                if (!SocialEventRules.TryPick(day, pool, 60, 1, out _))
                    quietDays++;
            Assert.True(quietDays > 0, "多数日子风平浪静——偶发才是插曲而非主菜");
        }

        [Fact]
        public void DescribeProblem_CatchesSemanticInversions()
        {
            Assert.Null(SocialEventRules.DescribeProblem(Conflict(1)));

            var inverted = new SocialEventDef
            {
                Id = "bad", Kind = SocialEventKind.Conflict, NpcId = "n", Notice = "x", TrustDelta = 2,
            };
            Assert.Contains("语义写反", SocialEventRules.DescribeProblem(inverted));

            Assert.Equal("定义为空", SocialEventRules.DescribeProblem(null));
            Assert.NotNull(SocialEventRules.DescribeProblem(new SocialEventDef { Kind = SocialEventKind.Conflict }));
        }

        [Fact]
        public void Clamp_GuardsOutOfRange()
        {
            Assert.Equal(0, SocialEventRules.ClampStage(-1));
            Assert.Equal(3, SocialEventRules.ClampStage(9));
            Assert.Equal(0, SocialEventRules.ClampTrust(-5));
            Assert.Equal(100, SocialEventRules.ClampTrust(150));
        }
    }
}
