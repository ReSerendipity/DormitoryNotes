using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 臆想分层纯逻辑（F-0009）：Unity EditMode DelusionRulesTests 等价直迁——
    /// GDD §5.3 档位表、AC3 压抑阶段门槛、揭穿冷却的绝对游戏分钟换算、
    /// 距离失真曲线的单调与恢复。
    /// </summary>
    public class DelusionRulesTests
    {
        // ── AC1：理智档门控（GDD §5.3）──
        public static TheoryData<DelusionType, SanityTier, bool> TierBands => new()
        {
            { DelusionType.Whisper, SanityTier.Stable, false },
            { DelusionType.Whisper, SanityTier.Uneasy, true },
            { DelusionType.PeripheralFog, SanityTier.Uneasy, true },
            { DelusionType.GhostFigure, SanityTier.Uneasy, false },
            { DelusionType.GhostFigure, SanityTier.Disturbed, true },
            { DelusionType.FakeDoor, SanityTier.Disturbed, true },
            { DelusionType.FakeDoor, SanityTier.Uneasy, false },
            { DelusionType.FakeQuest, SanityTier.Disturbed, false },
            { DelusionType.FakeQuest, SanityTier.Critical, true },
            { DelusionType.FaceBlur, SanityTier.Critical, true },
            { DelusionType.FaceBlur, SanityTier.Disturbed, false },
            { DelusionType.SpaceWarp, SanityTier.Critical, false },
            { DelusionType.SpaceWarp, SanityTier.Breaking, true },
        };

        [Theory]
        [MemberData(nameof(TierBands))]
        public void TierAllows_MatchesGddBands(DelusionType type, SanityTier tier, bool expected)
        {
            Assert.Equal(expected, DelusionRules.TierAllows(type, tier));
        }

        // ── AC3：Normal/Unease 压抑阶段不出重度臆想 ──
        public static TheoryData<DelusionType, PressureStage, bool> StageGates => new()
        {
            { DelusionType.Whisper, PressureStage.Normal, true },
            { DelusionType.PeripheralFog, PressureStage.Unease, true },
            { DelusionType.GhostFigure, PressureStage.Normal, false },
            { DelusionType.FakeDoor, PressureStage.Unease, false },
            { DelusionType.FakeQuest, PressureStage.Normal, false },
            { DelusionType.FaceBlur, PressureStage.Unease, false },
            { DelusionType.SpaceWarp, PressureStage.Normal, false },
            { DelusionType.GhostFigure, PressureStage.Distortion, true },
            { DelusionType.FakeQuest, PressureStage.Collapse, true },
            { DelusionType.SpaceWarp, PressureStage.Abyss, true },
        };

        [Theory]
        [MemberData(nameof(StageGates))]
        public void StageAllows_SevereGatedByPressure(DelusionType type, PressureStage stage, bool expected)
        {
            Assert.Equal(expected, DelusionRules.StageAllows(type, stage));
        }

        [Fact]
        public void CanAppear_RequiresBothGates()
        {
            // 理智够深但压抑阶段太浅：重度被拦
            Assert.False(DelusionRules.CanAppear(DelusionType.FakeQuest, SanityTier.Breaking, PressureStage.Normal));
            // 阶段够深但理智还浅：档位被拦
            Assert.False(DelusionRules.CanAppear(DelusionType.FakeQuest, SanityTier.Uneasy, PressureStage.Abyss));
            // 双门都过
            Assert.True(DelusionRules.CanAppear(DelusionType.FakeQuest, SanityTier.Breaking, PressureStage.Distortion));
        }

        // ── AC4：冷却的绝对游戏分钟换算（跨午夜必须单调）──
        [Fact]
        public void AbsoluteMinute_MonotonicAcrossMidnight()
        {
            int lateNight = DelusionRules.AbsoluteMinute(1, 1410);   // 第 1 天 23:30
            int nextDawn = DelusionRules.AbsoluteMinute(2, 330);     // 第 2 天 05:30
            Assert.True(nextDawn > lateNight,
                "跨午夜后绝对分钟必须继续增长，冷却比较才不会复活过期任务");
        }

        public static TheoryData<int, int, bool> CooldownCases => new()
        {
            { 100, 90, true },   // 还在冷却里
            { 100, 100, false }, // 到点即解
            { 100, 120, false }, // 已出冷却
            { 0, 0, false },     // 从未冷却
        };

        [Theory]
        [MemberData(nameof(CooldownCases))]
        public void OnCooldown_ComparesAbsoluteMinutes(int until, int now, bool expected)
        {
            Assert.Equal(expected, DelusionRules.OnCooldown(until, now));
        }

        // ── AC2：距离失真曲线 ──
        [Fact]
        public void WarpScale_MonotonicDeeperMeansStronger()
        {
            float at20 = DelusionRules.WarpScale(20f, 0f, 0.6f);
            float at10 = DelusionRules.WarpScale(10f, 0f, 0.6f);
            float at0 = DelusionRules.WarpScale(0f, 0f, 0.6f);

            Assert.True(at10 > at20);
            Assert.True(at0 > at10);
            Assert.InRange(at0, 1.599f, 1.601f); // 上限 = 1 + maxExaggeration
        }

        [Fact]
        public void WarpScale_FullRecoverRestoresTruth()
        {
            // 静止够久/走近后 recover=1 → 显示回到真实值，揭穿即恢复
            Assert.InRange(DelusionRules.WarpScale(0f, 1f, 0.6f), 0.9999f, 1.0001f);
        }

        [Fact]
        public void WarpScale_ClampsOutsideBreakingBand()
        {
            // 理智 20 以上无失真（档位外由 CanAppear/常驻逻辑双重把守）
            Assert.InRange(DelusionRules.WarpScale(80f, 0f, 0.6f), 0.9999f, 1.0001f);
        }
    }
}
