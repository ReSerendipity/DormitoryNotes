using DormitoryNotes.Core;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>AudioRules 纯逻辑直测（P1f 余项第 23 批；纯类，引擎外可宿主）。
    /// 全部数值为源仓 AudioRules.cs 逐字直译——改表必须同步源仓。</summary>
    public class AudioRulesTests
    {
        [Theory]
        [InlineData(PressureStage.Normal, "Snapshot_Normal")]
        [InlineData(PressureStage.Unease, "Snapshot_Unease")]
        [InlineData(PressureStage.Distortion, "Snapshot_Distortion")]
        [InlineData(PressureStage.Collapse, "Snapshot_Collapse")]
        [InlineData(PressureStage.Abyss, "Snapshot_Abyss")]
        public void SnapshotName_FollowsStageEnum(PressureStage stage, string expected)
        {
            Assert.Equal(expected, AudioRules.SnapshotName(stage));
        }

        [Fact]
        public void SnapshotName_UnknownStage_FallsBackToNormal()
        {
            Assert.Equal("Snapshot_Normal", AudioRules.SnapshotName((PressureStage)99));
        }

        [Theory]
        [InlineData(0, true)]      // 00:00 夜
        [InlineData(389, true)]    // 06:29 仍夜（<6:30）
        [InlineData(390, false)]   // 06:30 起白天（与起床点对齐）
        [InlineData(720, false)]   // 正午
        [InlineData(1109, false)] // 18:29 仍白天
        [InlineData(1110, true)]  // 18:30 起入夜（晚自习结束对齐）
        [InlineData(1439, true)] // 23:59 夜
        public void IsNightForAmbience_BoundaryMinutes(int minute, bool expected)
        {
            Assert.Equal(expected, AudioRules.IsNightForAmbience(minute));
        }

        [Theory]
        [InlineData(PressureStage.Normal, 0.9f)]
        [InlineData(PressureStage.Unease, 0.8f)]
        [InlineData(PressureStage.Distortion, 0.68f)]
        [InlineData(PressureStage.Collapse, 0.55f)]
        [InlineData(PressureStage.Abyss, 0.45f)]
        public void AmbienceGain_DeclinesWithStage(PressureStage stage, float expected)
        {
            Assert.Equal(expected, AudioRules.AmbienceGain(stage));
        }

        [Theory]
        [InlineData(PressureStage.Normal, 0.85f)]
        [InlineData(PressureStage.Unease, 0.88f)]
        [InlineData(PressureStage.Distortion, 0.92f)]
        [InlineData(PressureStage.Collapse, 0.96f)]
        [InlineData(PressureStage.Abyss, 1.0f)]
        public void SfxGain_RisesWithStage_SfxStaysAudible(PressureStage stage, float expected)
        {
            Assert.Equal(expected, AudioRules.SfxGain(stage));
        }

        [Theory]
        [InlineData(PressureStage.Normal, 0.25f)]
        [InlineData(PressureStage.Unease, 0.35f)]
        [InlineData(PressureStage.Distortion, 0.45f)]
        [InlineData(PressureStage.Collapse, 0.55f)]
        [InlineData(PressureStage.Abyss, 0.6f)]
        public void DelusionGain_CrescendosWithStage_Capped(PressureStage stage, float expected)
        {
            float gain = AudioRules.DelusionGain(stage);
            Assert.Equal(expected, gain);
            Assert.True(gain <= 0.6f, "心理音上限刻意不超过 0.6（不跳脸基调铁律）");
        }

        [Theory]
        [InlineData(PressureStage.Normal)]
        [InlineData(PressureStage.Unease)]
        [InlineData(PressureStage.Distortion)]
        public void DelusionGain_HealthyStagesBelowAmbience_CanBeMasked(PressureStage stage)
        {
            // "压低、可被环境声盖过"适用健康阶段（源仓注释前半句）；
            // 深层环境自退低位、心理音相对凸显正是"渐强"的题中之义——不做全档恒低断言
            Assert.True(AudioRules.DelusionGain(stage) < AudioRules.AmbienceGain(stage));
        }

        [Fact]
        public void UnknownStage_FallsBackToNormalGains()
        {
            var unknown = (PressureStage)99;
            Assert.Equal(0.9f, AudioRules.AmbienceGain(unknown));
            Assert.Equal(0.85f, AudioRules.SfxGain(unknown));
            Assert.Equal(0.25f, AudioRules.DelusionGain(unknown));
        }
    }
}
