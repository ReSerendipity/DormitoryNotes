using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>CTL-02：脚步间距、档位、播放倍率与支撑相滑移。</summary>
    public class FootstepRulesTests
    {
        [Theory]
        [InlineData(false, false, FootstepKind.Walk, 0.45f)]
        [InlineData(false, true, FootstepKind.Run, 0.88f)]
        [InlineData(true, false, FootstepKind.Crouch, 0.45f)]
        public void StepLengthAndKindFollowGait(bool crouch, bool run, FootstepKind kind, float meters)
        {
            Assert.Equal(kind, FootstepRules.KindFor(crouch, run));
            Assert.Equal(meters, FootstepRules.StepMetersFor(crouch, run));
        }

        [Fact]
        public void RunPlaybackScaleReachesFullSpeed()
        {
            // 3.2m/s ÷ 0.88m/s = 3.636；上限 3.7 不再截断。
            float scale = FootstepRules.PlaybackScale(3.2f, 0.88f, 0.95f, FootstepRules.RunGaitMaxScale);
            Assert.True(scale >= 3.63f && scale <= 3.7f);
            Assert.Equal(0f, FootstepRules.SupportSlip(3.2f, 0.88f, scale), 3);
        }

        [Fact]
        public void SupportSlipAppearsOnlyWhenScaleIsCapped()
        {
            // 旧上限 3.2：3.2 - 0.88×3.2 = 0.384m/s 的残余滑步。
            Assert.Equal(0.384f, FootstepRules.SupportSlip(3.2f, 0.88f, 3.2f), 3);
            Assert.Equal(0f, FootstepRules.SupportSlip(1.15f, 0.67f, 1.15f / 0.67f), 3);
        }

        [Fact]
        public void StationaryReturnsZeroScale()
        {
            Assert.Equal(0f, FootstepRules.PlaybackScale(0.05f, 0.67f, 0.9f, 3.2f));
        }

        [Fact]
        public void StepsInKeepsIntegerFootfalls()
        {
            Assert.Equal(2, FootstepRules.StepsIn(1.0f, 0.45f));
            Assert.Equal(2, FootstepRules.StepsIn(2.6f, 0.88f));
            Assert.Equal(0, FootstepRules.StepsIn(0.3f, 0.45f));
        }

        [Fact]
        public void VolumeOrderingMatchesGaitWeight()
        {
            float crouch = FootstepRules.VolumeFor(FootstepKind.Crouch, 0.9f);
            float walk = FootstepRules.VolumeFor(FootstepKind.Walk, 1.15f);
            float run = FootstepRules.VolumeFor(FootstepKind.Run, 3.2f);
            Assert.True(crouch < walk && walk < run);
        }
    }
}
