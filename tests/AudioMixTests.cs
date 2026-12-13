using DormitoryNotes.Core;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    public class AudioMixTests
    {
        [Theory]
        [InlineData(0.0, 0f)]
        [InlineData(0.25, 0.25f)]
        [InlineData(1.0, 1f)]
        [InlineData(2.0, 1f)]
        [InlineData(-1.0, 0f)]
        public void Sanitize_ClampsToUnitRange(double raw, float expected)
        {
            Assert.Equal(expected, AudioMix.Sanitize(raw), 4);
        }

        [Fact]
        public void ToDb_UsesSilenceFloorAndUnityGain()
        {
            Assert.Equal(-60f, AudioMix.ToDb(0f), 3);
            Assert.Equal(-6.0206f, AudioMix.ToDb(0.5f), 3);
            Assert.Equal(0f, AudioMix.ToDb(1f), 3);
        }

        [Theory]
        [InlineData("主音量", 0.5f, "主音量：50%")]
        [InlineData("音乐", 1f, "音乐：100%")]
        [InlineData("音效", 0f, "音效：0%")]
        public void Label_RoundsToWholePercent(string channel, float value, string expected)
        {
            Assert.Equal(expected, AudioMix.Label(channel, value));
        }
    }
}
