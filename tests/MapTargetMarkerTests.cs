using Xunit;
using DormitoryNotes.UI;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// QA-MAPMARKER（八天人工通关补测第 4 节第 12/8 条）：地图目标标记的纯逻辑口径。
    ///
    /// 实测依据：GameConstants.QuestDisplayRange = 50f，目标在 50m 外时 HUD 只剩一句
    /// 「到达教室门口」的文案，没有任何方位或距离；而校园可玩区/取景范围（P1-4 起为
    /// x∈[-112,76]、z∈[-58,44]，见 CampusLayout.ViewBounds）跨区距离普遍 60–100m。
    /// 叠加「地图只有玩家黄点、不画目标」，
    /// 长距离寻路只能靠背地标——这是真人跑不通八天的实际卡点。
    /// 另一个坑：203 床位在宿舍 2 层（y≈3.05），俯视地图按 x/z 画点会与一层平面混淆，
    /// 本轮真实输入因此在楼外打转、始终上不了床。所以标记文案必须带上楼层。
    /// </summary>
    public class MapTargetMarkerTests
    {
        [Theory]
        [InlineData("教室门口", -55.2f, "教室门口")]        // 一层门：不加标注
        [InlineData("宿舍门口", 0f, "宿舍门口")]
        [InlineData("食堂入口", 1f, "食堂入口")]
        [InlineData("操场跑道", 0.1f, "操场跑道")]
        public void GroundFloorTargets_KeepPlainName(string name, float y, string expected)
        {
            Assert.Equal(expected, MapRules.TargetDisplayName(name, y));
        }

        [Theory]
        [InlineData("203床位", 3.05f, "203床位(2F)")]
        [InlineData("203床位", 2.0f, "203床位(2F)")]
        [InlineData("水房", 5.6f, "水房(2F)")]
        public void UpperFloorTargets_AreLabelledSoFlatMapIsNotMisread(
            string name, float y, string expected)
        {
            Assert.Equal(expected, MapRules.TargetDisplayName(name, y));
        }

        [Fact]
        public void EmptyTargetName_FallsBackToGenericLabel()
        {
            Assert.Equal("目标", MapRules.TargetDisplayName("", 0f));
            Assert.Equal("目标", MapRules.TargetDisplayName(null!, 0f));
        }

        [Fact]
        public void FloorLabelUsesTwoFloorThresholdNotExactHeight()
        {
            // 门槛以下不得误标 2F（一层室内地面 y≈0，楼梯中段 y≈1.5）
            Assert.DoesNotContain("2F", MapRules.TargetDisplayName("203床位", 1.9f));
        }
    }
}
