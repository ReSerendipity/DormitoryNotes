using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 压抑值纯逻辑回归测试。边界值取自 GameConstants，语义对齐 GDD §4.4/§4.5。
    /// 直迁自 Unity 仓 Assets/Tests/EditMode/Core/PressureCalculatorTests.cs（NUnit→xUnit 逐用例等价）。
    /// headless 自检（P1aSelfTest）保留同语义断言做引擎内端到端兜底。
    /// </summary>
    public class PressureCalculatorTests
    {
        [Theory]
        // v0.2 四档边界：15 / 30 / 50 / 70。GetStage 是按整数档上界（+1）判的，
        // 所以 15.9 仍算 Normal、16 才进 Unease——断言只用整数，别拿小数试。
        [InlineData(0f, PressureStage.Normal)]
        [InlineData(15f, PressureStage.Normal)]
        [InlineData(16f, PressureStage.Unease)]
        [InlineData(30f, PressureStage.Unease)]
        [InlineData(31f, PressureStage.Distortion)]
        [InlineData(50f, PressureStage.Distortion)]
        [InlineData(51f, PressureStage.Collapse)]
        [InlineData(70f, PressureStage.Collapse)]
        [InlineData(71f, PressureStage.Abyss)]
        [InlineData(100f, PressureStage.Abyss)]
        public void GetStage_AtStageBoundaries_ReturnsConfiguredStage(float pressure, PressureStage expected)
        {
            Assert.Equal(expected, PressureCalculator.GetStage(pressure));
        }

        [Fact]
        public void GetStage_AcrossFullRange_NeverSkipsOrRegressesStage()
        {
            PressureStage previous = PressureCalculator.GetStage(0f);
            for (int value = 1; value <= 100; value++)
            {
                PressureStage current = PressureCalculator.GetStage(value);
                Assert.True((int)current >= (int)previous,
                    $"压抑值 {value} 的阶段 {current} 不得倒退到 {previous}");
                Assert.True((int)current <= (int)previous + 1,
                    $"压抑值 {value} 跳档：{previous} → {current}");
                previous = current;
            }

            Assert.Equal(PressureStage.Abyss, previous);
        }

        [Theory]
        [InlineData(-5f, 0f)]
        [InlineData(0f, 0f)]
        [InlineData(37.5f, 37.5f)]
        [InlineData(100f, 100f)]
        [InlineData(140f, 100f)]
        public void ClampPressure_OutOfRangeInput_ClampsToValidBounds(float input, float expected)
        {
            Assert.Equal(expected, PressureCalculator.ClampPressure(input));
        }

        [Theory]
        [InlineData(0.5f, 1f, false, 0, 0.5f)]
        [InlineData(0.5f, 2f, false, 0, 1f)]
        [InlineData(2f, 1f, true, 3, 3f)]
        [InlineData(2f, 1f, true, 2, 2f)]
        [InlineData(2f, 1f, false, 9, 2f)]
        public void CalculatePressureIncrease_BelowLowSanityThreshold_AppliesBonusOnlyAtThreeDays(
            float baseIncrease, float weatherMultiplier, bool consecutiveLowSanity,
            int lowSanityDays, float expected)
        {
            float result = PressureCalculator.CalculatePressureIncrease(
                baseIncrease, weatherMultiplier, consecutiveLowSanity, lowSanityDays);

            Assert.Equal(expected, result);
        }
    }
}
