using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using DormitoryNotes.UI;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 导航审查 2026-12-29（P1 阶段 5）：2F / 室内导航纯逻辑口径。
    ///
    /// 旧问题（阶段 5 修）：
    ///  1) 「教室门口」锚点是一号楼 1F 室内门 (-16.82,0,-55.2)，旧的 3D 距离判定让站在南墙外
    ///     (-16.8,根 y=0.85,-53.6) 的玩家以 1.8m ≤ 2.5m "隔墙自动完成"；
    ///  2) 203 床位在 2F（y≈3.05），旧 3D 距离在 1F 床正下方只有 ≈2.2m——距离行（≤3m 淡出）
    ///     直接消失，读起来像"到了"，实际人在楼下；
    ///  3) 地图黄点不标楼层，俯视图把 2F 的玩家与 1F 的目标画在同一平面。
    /// </summary>
    public class NavigationFloorTests
    {
        // ── 楼层划分 ──

        [Theory]
        [InlineData(0f, 0)]        // 1F 地面目标（门锚/操场）
        [InlineData(0.85f, 0)]     // 1F 玩家胶囊中心
        [InlineData(1.7f, 0)]      // 自检探针相机高度
        [InlineData(1.9f, 0)]      // 一层吊顶上沿（门槛 2.0 以下仍算 1F）
        [InlineData(2.0f, 1)]      // 门槛：与 MapRules.UpperFloorMinY 同源 → 2F
        [InlineData(3.05f, 1)]     // 203 床面
        [InlineData(3.85f, 1)]     // 2F 玩家胶囊中心
        [InlineData(6.85f, 2)]     // 3F 玩家胶囊中心（预留）
        public void FloorOf_MatchesMapFloorThreshold(float y, int expectedFloor)
        {
            Assert.Equal(expectedFloor, NavigationRules.FloorOf(y));
            // 与地图标注门槛一致：FloorOf≥1 ⇔ y ≥ UpperFloorMinY
            Assert.Equal(y >= MapRules.UpperFloorMinY, NavigationRules.FloorOf(y) >= 1);
        }

        [Fact]
        public void FloorOf_NeverNegative()
        {
            Assert.Equal(0, NavigationRules.FloorOf(-5f));
            Assert.Equal(0, NavigationRules.FloorOf(-0.1f));
        }

        [Fact]
        public void FloorDelta_BedAbove_BedBelow_SameFloor()
        {
            // 1F 正下方（玩家根 0.85）看 203 床位（3.05）→ 目标在楼上
            Assert.Equal(1, NavigationRules.FloorDelta(0.85f, 3.05f));
            // 2F 看 1F 教室门口（y=0）→ 目标在楼下
            Assert.Equal(-1, NavigationRules.FloorDelta(3.85f, 0f));
            // 同层
            Assert.Equal(0, NavigationRules.FloorDelta(0.85f, 0f));
            Assert.Equal(0, NavigationRules.FloorDelta(3.85f, 3.05f));
            // 自检探针（y=1.7）与 1F 目标同层
            Assert.Equal(0, NavigationRules.FloorDelta(1.7f, 0f));
        }

        // ── 水平距离 ──

        [Fact]
        public void HorizontalDistance_IgnoresVerticalGap()
        {
            Assert.Equal(5f, NavigationRules.HorizontalDistance(0f, 0f, 3f, 4f), 3);
            Assert.Equal(0f, NavigationRules.HorizontalDistance(22.58f, -87.02f, 22.58f, -87.02f), 3);
            // 食堂窗口取餐位 (9.3,-41) → 食堂入口 (10.5,-45)：旧 3D(含探针 y=1.7)=4.47，水平=4.18
            Assert.Equal(4.176f, NavigationRules.HorizontalDistance(9.3f, -41f, 10.5f, -45f), 2);
        }

        [Fact]
        public void BedFromFirstFloorUnderneath_Old3DWasUnderArrival_NewRuleKeepsItVisible()
        {
            // 1F 床正下方：玩家根 y=0.85，床位 y=3.05 → 旧 3D 距离 ≈2.20m（≤3m 淡出线，曾被当成"到了"）
            float old3D = 3.05f - 0.85f;
            Assert.InRange(old3D, 2.0f, 3.0f);
            // 新口径：水平距离 0m（同 x/z），但 FloorDelta=+1 → 距离行带（楼上）且不淡出
            Assert.Equal(0f, NavigationRules.HorizontalDistance(22.58f, -87.02f, 22.58f, -87.02f), 3);
            Assert.Equal(1, NavigationRules.FloorDelta(0.85f, 3.05f));
            Assert.Equal("（楼上）", NavigationRules.DistanceHintSuffix(1, false));
        }

        // ── 室内目标 / 隔墙 ──

        [Fact]
        public void ClassroomDoorIsIndoor_OutsideSouthWallIsNot()
        {
            // P2-3：1F 教室门内侧锚点 (21.68,0,2.66) 在汇文楼 1F 室内（冻结 AABB x[9.68,33.68] z[0.39,4.63]）
            Assert.True(NavigationRules.IsInIndoorZone(21.68f, 2.66f));
            // 新南门外站位 (21.68,5.0)：墙外（冻结 maxZ 4.63 之外），不属于室内区
            Assert.False(NavigationRules.IsInIndoorZone(21.68f, 5.0f));
            // 楼外南门锚点 (21.68,5.15) 在楼外
            Assert.False(NavigationRules.IsInIndoorZone(21.68f, 5.15f));
            // 门厅内 (21.68,3.33) 在楼内
            Assert.True(NavigationRules.IsInIndoorZone(21.68f, 3.33f));
        }

        [Fact]
        public void BlockedByIndoorWall_ClassroomDoor_BlocksOnlyWhenPlayerOutside()
        {
            const float tx = 21.68f, tz = 2.66f;
            // 站新南门外 2.34m：隔墙 → 拦截（旧 3D 距离 ≤2.5m 会隔墙自动完成）
            Assert.True(NavigationRules.BlockedByIndoorWall(21.68f, 5.0f, tx, tz));
            Assert.Equal("（楼内）", NavigationRules.DistanceHintSuffix(0, true));
            // 已进楼到门厅：不拦（距离由半径单独把关）
            Assert.False(NavigationRules.BlockedByIndoorWall(21.68f, 3.33f, tx, tz));
            // 走到 1F 教室门口：不拦
            Assert.False(NavigationRules.BlockedByIndoorWall(21.0f, 2.66f, tx, tz));
        }

        [Fact]
        public void BlockedByIndoorWall_LeavesOutdoorTargetsAlone()
        {
            // 室外任务/跑腿锚点都不在汇文楼 1F 室内：玩家站新南门外不管看哪儿都不隔墙
            (float x, float z, string what)[] outdoor =
            {
                (16f, -78.5f, "宿舍门口"),
                (10.5f, -45f, "食堂门口"),
                (-36f, -28f, "操场跑道"),
                (12.9f, -5.4f, "传达室包裹柱"),
                (-5.6f, -52f, "教学楼前步道占座条"),
                (-17.6f, -52.4f, "教学楼前步道作业纸"),
                (-12.2f, -66.8f, "二号楼门口值日表"),
                (22.58f, -87.02f, "203 床位（宿舍 2F）"),
                (12f, -75.5f, "周晚"),
            };
            foreach ((float x, float z, string what) in outdoor)
            {
                Assert.False(NavigationRules.IsInIndoorZone(x, z), $"{what} 不应被算作汇文楼 1F 室内");
                Assert.False(NavigationRules.BlockedByIndoorWall(21.68f, 5.0f, x, z),
                    $"{what} 是室外目标，不应被隔墙拦截");
            }
        }

        [Fact]
        public void IndoorGate_IsWiredThroughFloodedClassroomGeometryConstants()
        {
            // 汇文楼 1F 室内矩形 = 汇文楼冻结 AABB x[9.68,33.68]、z[0.39,4.63]（CampusLayout.HuiWen /
            // MapRules.Teaching1*）；P2-3 已把 NavigationRules.Teach1* 从旧主楼 x[-26,-2] z[-66,-54] 重钉到同源值。
            Assert.Equal(NavigationRules.Teach1MinX, MapRules.Teaching1X, 3);
            Assert.Equal(NavigationRules.Teach1MinZ, MapRules.Teaching1Z, 3);
            Assert.Equal(NavigationRules.Teach1MaxX, MapRules.Teaching1X + MapRules.Teaching1Width, 3);
            Assert.Equal(NavigationRules.Teach1MaxZ, MapRules.Teaching1Z + MapRules.Teaching1Depth, 3);
        }

        // ── HUD 距离行后缀 ──

        [Theory]
        [InlineData(0, false, "")]
        [InlineData(1, false, "（楼上）")]
        [InlineData(-1, false, "（楼下）")]
        [InlineData(0, true, "（楼内）")]
        [InlineData(1, true, "（楼上）")]   // 跨层优先：人在楼下、目标在楼上同一室内的情形不出现"楼内"
        [InlineData(-1, true, "（楼下）")]
        public void DistanceHintSuffix_FloorTakesPrecedenceOverWall(int floorDelta, bool blocked, string expected)
        {
            Assert.Equal(expected, NavigationRules.DistanceHintSuffix(floorDelta, blocked));
        }

        // ── QuestProgressedEvent 兼容 ──

        [Fact]
        public void QuestProgressedEvent_OldConstructorsDefaultToSameFloorNotBlocked()
        {
            var three = new QuestProgressedEvent("教学楼入口", 13f, true);
            Assert.Equal("教学楼入口", three.TargetName);
            Assert.Equal(13f, three.Distance, 3);
            Assert.True(three.WithinDisplayRange);
            Assert.False(three.HasBearing);
            Assert.Equal(0, three.FloorDelta);
            Assert.False(three.BlockedByWall);

            var five = new QuestProgressedEvent("教室门口", 62f, false, true, 344.2f);
            Assert.True(five.HasBearing);
            Assert.Equal(344.2f, five.BearingDegrees, 2);
            Assert.Equal(0, five.FloorDelta);
            Assert.False(five.BlockedByWall);

            var seven = new QuestProgressedEvent("203 床位", 0.4f, true, true, 0f, 1, false);
            Assert.Equal(1, seven.FloorDelta);
            Assert.False(seven.BlockedByWall);
            var wall = new QuestProgressedEvent("教室门口", 1.6f, true, true, 344f, 0, true);
            Assert.Equal(0, wall.FloorDelta);
            Assert.True(wall.BlockedByWall);
        }

        // ── 地图楼层文案 ──

        [Theory]
        [InlineData(0.85f, "你在这里")]
        [InlineData(1.9f, "你在这里")]
        [InlineData(2.0f, "你在这里(2F)")]
        [InlineData(3.85f, "你在这里(2F)")]
        public void MapPlayerMarker_ShowsFloorOnlyFromThresholdUp(float playerY, string expected)
        {
            Assert.Equal(expected, MapRules.PlayerMarkerName(playerY));
        }

        [Fact]
        public void MapTargetLabel_AddsUpstairsDownstairsRelativeToPlayer()
        {
            // 1F 看 203 床位 → 目标 (2F) 且 ·楼上
            Assert.Equal("203 床位(2F·楼上)", MapRules.TargetDisplayNameFor("203 床位", 3.05f, 0.85f));
            // 2F 看 203 床位 → 同层，只留 (2F)
            Assert.Equal("203 床位(2F)", MapRules.TargetDisplayNameFor("203 床位", 3.05f, 3.85f));
            // 1F 看 1F 教室门口 → 平名
            Assert.Equal("教室门口", MapRules.TargetDisplayNameFor("教室门口", 0f, 0.85f));
            // 2F 看 1F 宿舍门口 → ·楼下
            Assert.Equal("宿舍门口·楼下", MapRules.TargetDisplayNameFor("宿舍门口", 0f, 3.85f));
            // 空名仍回退「目标」
            Assert.Equal("目标", MapRules.TargetDisplayNameFor("", 0f, 0.85f));
        }
    }
}