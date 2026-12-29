using Xunit;
using DormitoryNotes.UI;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 导航审查 2026-12-29（P1）：校园地图底图地标与等比投影的回归钉子。
    ///
    /// 旧图问题（已修）：
    ///  1) 校门画在 z 36..41、停车场画在 (-44..-32,-72..-64)、湖心画在 (0,-102)，
    ///     与当前场景不符（真实校门 z≈0、停车场 x[20,52] z[-37,-11]、湖心 (-6,-102)）；
    ///  2) x 方向 9.07 px/m、z 方向 2.97 px/m（3.06:1），建筑被横向拉宽、湖泊变竖椭圆。
    /// 本组用例把"地标 = 场景真源坐标"和"投影等比"钉死，防止再次漂移。
    /// 场景坐标出处：CampusSpike.cs（SouthGate / ParkingLot / Lake / BuildingWithDoor /
    /// TeachingExpansion / Library）、V1Environment.cs（V1StreetReserveRects）。
    /// </summary>
    public class MapGeometryTests
    {
        // 与 MapPanel 实际视图像素一致（MapPanel.Build：780 面板内 704×570 视图）
        private const float ViewW = 704f;
        private const float ViewH = 570f;

        [Fact]
        public void Projection_IsUniform_PixelsPerMeterEqualInXAndZ()
        {
            (float x0, float y0) = MapRules.Project(0f, -50f, ViewW, ViewH);
            (float x1, float _unused1) = MapRules.Project(10f, -50f, ViewW, ViewH);
            (float _unused2, float y1) = MapRules.Project(0f, -40f, ViewW, ViewH);

            float px10mX = x1 - x0;
            float px10mZ = y1 - y0;
            Assert.True(px10mX > 0f && px10mZ > 0f);
            Assert.Equal(px10mX, px10mZ, 2);

            float scale = MapRules.MapScale(ViewW, ViewH);
            Assert.Equal(scale * 10f, px10mX, 2);
            // 旧图 10m 在 x 上 90.7px、在 z 上 29.7px（3.06 倍差）；新图同一比例
            Assert.InRange(scale, 3.5f, 5.0f);
        }

        [Fact]
        public void Projection_NorthIsUp_EastIsRight()
        {
            (float xNorth, float yNorth) = MapRules.Project(0f, -90f, ViewW, ViewH);
            (float xSouth, float ySouth) = MapRules.Project(0f, 0f, ViewW, ViewH);
            Assert.True(yNorth < ySouth, "z 越小（越北）图上越靠上");

            (float xWest, float yWest) = MapRules.Project(-40f, -30f, ViewW, ViewH);
            (float xEast, float yEast) = MapRules.Project(40f, -30f, ViewW, ViewH);
            Assert.True(xWest < xEast, "x 越大（越东）图上越靠右");
        }

        [Fact]
        public void Projection_StaysInsideFrame_AndClampsOutOfRangePoints()
        {
            float pad = MapRules.MapPad;
            // 四角（取景范围端点）落在内框内
            foreach ((float wx, float wz) in new[]
                     {
                         (MapRules.WorldMinX, MapRules.WorldMinZ),
                         (MapRules.WorldMaxX, MapRules.WorldMinZ),
                         (MapRules.WorldMinX, MapRules.WorldMaxZ),
                         (MapRules.WorldMaxX, MapRules.WorldMaxZ),
                     })
            {
                (float px, float py) = MapRules.Project(wx, wz, ViewW, ViewH);
                Assert.InRange(px, pad - 0.01f, ViewW - pad + 0.01f);
                Assert.InRange(py, pad - 0.01f, ViewH - pad + 0.01f);
            }

            // 越界点（南门外很远 / 湖以北）钳在框边，不画到框外
            (float outSx, float outSy) = MapRules.Project(0f, 30f, ViewW, ViewH);
            (float outNx, float outNy) = MapRules.Project(0f, -140f, ViewW, ViewH);
            Assert.Equal(ViewH - pad, outSy, 2);
            Assert.Equal(pad, outNy, 2);
            Assert.InRange(outSx, pad, ViewW - pad);
            Assert.InRange(outNx, pad, ViewW - pad);
        }

        [Fact]
        public void WorldBounds_CoverSpawnGateAndLakeNorthShore()
        {
            // 出生点 (0,1,4)、校门 z≈0..1.5、湖岸北缘 z=-115 都必须在取景范围内
            Assert.True(MapRules.WorldMaxZ >= 4f, "出生点 z=4 要能画出来");
            Assert.True(MapRules.WorldMinZ <= -115f, "湖岸北缘 z=-115 要能画出来");
            Assert.True(MapRules.WorldMinX <= -56f && MapRules.WorldMaxX >= 52f,
                "图书馆西缘 -56 到停车场东缘 52 都要能画出来");
        }

        [Fact]
        public void Gate_IsAtActualSouthGate_NotTheOldFarSouthBlock()
        {
            // 真实校门：LeftPost (-8,1.5)、NamePylon (6.2,0)、横梁 z=0（CampusSpike.cs:826/852/882）
            float gateCenterZ = MapRules.GateZ + MapRules.GateDepth * 0.5f;
            Assert.InRange(gateCenterZ, -1f, 2f);
            Assert.True(MapRules.GateZ + MapRules.GateDepth <= 2f, "校门不得再画到 z 36..41");
            Assert.True(MapRules.GateX <= -8f && MapRules.GateX + MapRules.GateWidth >= 6.2f,
                "校门横跨左门柱到名碑");
            // 主路南端 (z=2) 与校门相接/穿过，不再断开 30m
            Assert.True(MapRules.RoadZ + MapRules.RoadDepth >= MapRules.GateZ,
                "主路南端应抵达校门");
        }

        [Fact]
        public void GuardRoom_IsBesideGateAtActualPosition()
        {
            // GuardRoom 4×3 @ (12,0,-3) → x[10,14], z[-4.5,-1.5]（CampusSpike.cs:4445）
            Assert.Equal(10f, MapRules.GuardRoomX, 3);
            Assert.Equal(-4.5f, MapRules.GuardRoomZ, 3);
            Assert.Equal(4f, MapRules.GuardRoomWidth, 3);
            Assert.Equal(3f, MapRules.GuardRoomDepth, 3);
        }

        [Fact]
        public void ParkingLot_IsEastOfCanteen_NotNorthwestByLibrary()
        {
            // ParkingLot (36,0,-24) 32×26 → x[20,52], z[-37,-11]（CampusSpike.cs:4732-4735）
            Assert.Equal(20f, MapRules.ParkingX, 3);
            Assert.Equal(52f, MapRules.ParkingX + MapRules.ParkingWidth, 3);
            Assert.Equal(-37f, MapRules.ParkingZ, 3);
            Assert.Equal(-11f, MapRules.ParkingZ + MapRules.ParkingDepth, 3);
            // 停车场所画位置在东半区（旧图 x -44..-32 是错的）
            Assert.True(MapRules.ParkingX > 0f);
        }

        [Fact]
        public void Lake_CenterAndRadiusMatchScene_AndProjectsAsTrueCircle()
        {
            // Lake 节点 (-6,0,-102)、lakeR=13（CampusSpike.cs:3676-3677）
            Assert.Equal(-6f, MapRules.LakeCenterX, 3);
            Assert.Equal(-102f, MapRules.LakeCenterZ, 3);
            Assert.Equal(13f, MapRules.LakeRadius, 3);

            // 等比投影：世界圆在屏幕上必须还是圆（x/z 方向的半径像素相等）
            (float cx, float cy) = MapRules.Project(MapRules.LakeCenterX, MapRules.LakeCenterZ, ViewW, ViewH);
            (float ex, float ey) = MapRules.Project(MapRules.LakeCenterX + MapRules.LakeRadius,
                MapRules.LakeCenterZ, ViewW, ViewH);
            (float sx, float sy) = MapRules.Project(MapRules.LakeCenterX,
                MapRules.LakeCenterZ + MapRules.LakeRadius, ViewW, ViewH);
            Assert.Equal(ex - cx, sy - cy, 2);
        }

        [Fact]
        public void TeachingBuildings_MatchAllThreeRealFootprints()
        {
            // 一号楼 (24×12) @ (-14,0,-60) → x[-26,-2], z[-66,-54]（CampusSpike.cs:961）
            Assert.Equal(-26f, MapRules.Teaching1X, 3);
            Assert.Equal(-66f, MapRules.Teaching1Z, 3);
            Assert.Equal(24f, MapRules.Teaching1Width, 3);
            Assert.Equal(12f, MapRules.Teaching1Depth, 3);

            // 二号楼 (13×11) @ (-14,0,-74) → x[-20.5,-7.5], z[-79.5,-68.5]（:5784-5785）
            Assert.Equal(-20.5f, MapRules.Teaching2X, 3);
            Assert.Equal(-79.5f, MapRules.Teaching2Z, 3);
            Assert.Equal(13f, MapRules.Teaching2Width, 3);
            Assert.Equal(11f, MapRules.Teaching2Depth, 3);

            // 三号楼 (16×11) @ (-40,0,-74) → x[-48,-32], z[-79.5,-68.5]（:5786-5787）
            Assert.Equal(-48f, MapRules.Teaching3X, 3);
            Assert.Equal(-79.5f, MapRules.Teaching3Z, 3);
            Assert.Equal(16f, MapRules.Teaching3Width, 3);
            Assert.Equal(11f, MapRules.Teaching3Depth, 3);
        }

        [Fact]
        public void DormCanteenLibraryAndTrack_MatchSceneFootprints()
        {
            // 宿舍楼 20×12 @ (16,0,-85)
            Assert.Equal(6f, MapRules.DormX, 3);
            Assert.Equal(-91f, MapRules.DormZ, 3);
            Assert.Equal(20f, MapRules.DormWidth, 3);
            Assert.Equal(12f, MapRules.DormDepth, 3);

            // 食堂 14×10 @ (18,0,-45)
            Assert.Equal(11f, MapRules.CanteenX, 3);
            Assert.Equal(-50f, MapRules.CanteenZ, 3);
            Assert.Equal(14f, MapRules.CanteenWidth, 3);
            Assert.Equal(10f, MapRules.CanteenDepth, 3);

            // 图书馆 @ (-50.5,0,-54)，11 深(x)×14 宽(z) → x[-56,-45], z[-61,-47]
            Assert.Equal(-56f, MapRules.LibraryX, 3);
            Assert.Equal(-61f, MapRules.LibraryZ, 3);
            Assert.Equal(11f, MapRules.LibraryWidth, 3);
            Assert.Equal(14f, MapRules.LibraryDepth, 3);

            // 操场/跑道 x[-52,-20], z[-42,-14]（V1Environment V1StreetReserveRects）
            Assert.Equal(-52f, MapRules.TrackX, 3);
            Assert.Equal(-42f, MapRules.TrackZ, 3);
            Assert.Equal(32f, MapRules.TrackWidth, 3);
            Assert.Equal(28f, MapRules.TrackDepth, 3);
            Assert.True(MapRules.TrackInnerInsetX * 2f < MapRules.TrackWidth);
            Assert.True(MapRules.TrackInnerInsetZ * 2f < MapRules.TrackDepth);

            // 主路 6×89 @ (0,-42.5) → z[-87,2]
            Assert.Equal(-3f, MapRules.RoadX, 3);
            Assert.Equal(-87f, MapRules.RoadZ, 3);
            Assert.Equal(6f, MapRules.RoadWidth, 3);
            Assert.Equal(89f, MapRules.RoadDepth, 3);
        }

        [Fact]
        public void Landmarks_StayInsideProjectedFrame()
        {
            float pad = MapRules.MapPad;
            (float wx, float wz, float ww, float wd)[] rects =
            {
                (MapRules.Teaching1X, MapRules.Teaching1Z, MapRules.Teaching1Width, MapRules.Teaching1Depth),
                (MapRules.Teaching2X, MapRules.Teaching2Z, MapRules.Teaching2Width, MapRules.Teaching2Depth),
                (MapRules.Teaching3X, MapRules.Teaching3Z, MapRules.Teaching3Width, MapRules.Teaching3Depth),
                (MapRules.DormX, MapRules.DormZ, MapRules.DormWidth, MapRules.DormDepth),
                (MapRules.CanteenX, MapRules.CanteenZ, MapRules.CanteenWidth, MapRules.CanteenDepth),
                (MapRules.LibraryX, MapRules.LibraryZ, MapRules.LibraryWidth, MapRules.LibraryDepth),
                (MapRules.TrackX, MapRules.TrackZ, MapRules.TrackWidth, MapRules.TrackDepth),
                (MapRules.ParkingX, MapRules.ParkingZ, MapRules.ParkingWidth, MapRules.ParkingDepth),
                (MapRules.GateX, MapRules.GateZ, MapRules.GateWidth, MapRules.GateDepth),
                (MapRules.GuardRoomX, MapRules.GuardRoomZ, MapRules.GuardRoomWidth, MapRules.GuardRoomDepth),
            };
            foreach ((float wx, float wz, float ww, float wd) in rects)
            {
                (float x0, float y0) = MapRules.Project(wx, wz, ViewW, ViewH);
                (float x1, float y1) = MapRules.Project(wx + ww, wz + wd, ViewW, ViewH);
                Assert.InRange(x0, pad - 0.01f, ViewW - pad + 0.01f);
                Assert.InRange(y0, pad - 0.01f, ViewH - pad + 0.01f);
                Assert.InRange(x1, pad - 0.01f, ViewW - pad + 0.01f);
                Assert.InRange(y1, pad - 0.01f, ViewH - pad + 0.01f);
                Assert.True(x1 > x0 && y1 > y0, $"地标矩形应为正向：{wx},{wz}");
            }

            // 湖岸圆心+半径也在内框里
            (float lx, float ly) = MapRules.Project(MapRules.LakeCenterX, MapRules.LakeCenterZ, ViewW, ViewH);
            float lr = MapRules.LakeRadius * MapRules.MapScale(ViewW, ViewH);
            Assert.InRange(lx - lr, pad - 0.01f, ViewW - pad);
            Assert.InRange(ly - lr, pad - 0.01f, ViewH - pad);
        }

        // ── 标记文案气泡避让（导航审查 2026-12-29 阶段 6）──
        // 旧图目标标签固定画在 t+(0,24)，「教室门口」正压在「教学楼」楼名下沿；现在按
        // 下→上→右→左 选第一个不压地标文字、不出视图框的位置，并带深色底气泡。

        [Fact]
        public void MarkerLabelPlacement_DefaultBelow_ThenAbove_Right_Left()
        {
            const float w = 80f, h = 22f, ax = 300f, ay = 200f;
            float belowY = ay + MapRules.MarkerLabelGap + h * 0.5f;
            float aboveY = ay - MapRules.MarkerLabelGap - h * 0.5f;
            float rightX = ax + MapRules.MarkerLabelGap + w * 0.5f;
            float leftX = ax - MapRules.MarkerLabelGap - w * 0.5f;

            // 无障碍：首选下方
            (float x0, float y0) = MapRules.PlaceMarkerLabelCenter(ax, ay, w, h, ViewW, ViewH);
            Assert.Equal(ax, x0, 2);
            Assert.Equal(belowY, y0, 2);

            // 下方被楼名占住 → 上方
            var below = new[] { (ax - w * 0.5f, belowY - h * 0.5f, w, h) };
            (float x1, float y1) = MapRules.PlaceMarkerLabelCenter(ax, ay, w, h, ViewW, ViewH, below);
            Assert.Equal(ax, x1, 2);
            Assert.Equal(aboveY, y1, 2);

            // 上、下都被占 → 右侧
            var two = new[]
            {
                (ax - w * 0.5f, belowY - h * 0.5f, w, h),
                (ax - w * 0.5f, aboveY - h * 0.5f, w, h),
            };
            (float x2, float y2) = MapRules.PlaceMarkerLabelCenter(ax, ay, w, h, ViewW, ViewH, two);
            Assert.Equal(rightX, x2, 2);
            Assert.Equal(ay, y2, 2);

            // 右也被占 → 左侧
            var three = new[]
            {
                (ax - w * 0.5f, belowY - h * 0.5f, w, h),
                (ax - w * 0.5f, aboveY - h * 0.5f, w, h),
                (rightX - w * 0.5f, ay - h * 0.5f, w, h),
            };
            (float x3, float y3) = MapRules.PlaceMarkerLabelCenter(ax, ay, w, h, ViewW, ViewH, three);
            Assert.Equal(leftX, x3, 2);
            Assert.Equal(ay, y3, 2);
        }

        [Fact]
        public void MarkerLabelPlacement_PlayerPrefersAbove_AndOutOfFrameCandidateIsSkipped()
        {
            // 玩家气泡 preferBelow=false → 首选上方
            (float px, float py) = MapRules.PlaceMarkerLabelCenter(300f, 200f, 80f, 22f, ViewW, ViewH,
                null, preferBelow: false);
            Assert.Equal(300f, px, 2);
            Assert.Equal(200f - MapRules.MarkerLabelGap - 11f, py, 2);

            // 贴近底边：下方候选出框 → 自动选上方（气泡完整留在视图内）
            float anchorY = ViewH - 8f;
            (float bx, float by) = MapRules.PlaceMarkerLabelCenter(300f, anchorY, 80f, 22f, ViewW, ViewH);
            Assert.Equal(300f, bx, 2);
            Assert.True(by + 11f <= ViewH, "气泡不得越出视图下沿");
            Assert.True(by < anchorY, "下方出框时应改放上方");
        }

        [Fact]
        public void MarkerLabelPlacement_AllBlocked_FallsBackToPreferredDirection()
        {
            const float w = 80f, h = 22f, ax = 300f, ay = 200f;
            float belowY = ay + MapRules.MarkerLabelGap + h * 0.5f;
            float aboveY = ay - MapRules.MarkerLabelGap - h * 0.5f;
            float rightX = ax + MapRules.MarkerLabelGap + w * 0.5f;
            float leftX = ax - MapRules.MarkerLabelGap - w * 0.5f;
            var all = new[]
            {
                (ax - w * 0.5f, belowY - h * 0.5f, w, h),
                (ax - w * 0.5f, aboveY - h * 0.5f, w, h),
                (rightX - w * 0.5f, ay - h * 0.5f, w, h),
                (leftX - w * 0.5f, ay - h * 0.5f, w, h),
            };
            // 四个方向全被占：回退首选下方（宁可重叠，不丢标签）
            (float x, float y) = MapRules.PlaceMarkerLabelCenter(ax, ay, w, h, ViewW, ViewH, all);
            Assert.Equal(ax, x, 2);
            Assert.Equal(belowY, y, 2);
        }

        [Fact]
        public void DormBedLabel_AvoidsDormBuildingName_AtRealMapCoordinates()
        {
            // 真实坐标：宿舍楼名中心 (16,-85)、2F 目标「203 床位」站位 (22.58,-87.02)（宿舍楼内东南角）。
            // 固定下方标签 (t+(0,24)) 会压住「宿舍楼」楼名；新摆放必须换到不重叠的候选并留框。
            (float bx, float by) = MapRules.Project(16f, -85f, ViewW, ViewH);
            (float tx, float ty) = MapRules.Project(22.58f, -87.02f, ViewW, ViewH);

            const float w = 140f, h = 24f; // "203 床位(2F·楼上)" 13px 字号 + 气泡内边距
            var dormLabel = new[] { (bx - 24f, by - 10f, 48f, 22f) };
            (float cx, float cy) = MapRules.PlaceMarkerLabelCenter(tx, ty, w, h, ViewW, ViewH, dormLabel);
            bool overlaps =
                cx + w * 0.5f > dormLabel[0].Item1 && cx - w * 0.5f < dormLabel[0].Item1 + dormLabel[0].Item3 &&
                cy + h * 0.5f > dormLabel[0].Item2 && cy - h * 0.5f < dormLabel[0].Item2 + dormLabel[0].Item4;
            Assert.False(overlaps, $"「203 床位」气泡 (中心 {cx:F1},{cy:F1}) 不得与「宿舍楼」楼名重叠");
            Assert.InRange(cx - w * 0.5f, 0f, ViewW);
            Assert.InRange(cy - h * 0.5f, 0f, ViewH);
            // 首选下方确实被楼名挡下（证明该用例真的触发了避让，而不是碰巧下方可用）
            float belowY = ty + MapRules.MarkerLabelGap + h * 0.5f;
            Assert.True(cy < ty, $"应改放上方（下方中心 y={belowY:F1} 与宿舍楼名重叠）");
        }

        [Fact]
        public void RealQuestTargets_FallInsideTheMappedBuildingOrSpot()
        {
            // 任务锚点（CampusSpike.cs:2716-2742 / 8150）投影后应落在对应建筑/场地矩形内
            (float wx, float wz, float x0, float z0, float w, float d)[] targets =
            {
                // 宿舍门口 (16,-78.5) → 宿舍楼南缘外 0.5m，含边界容差
                (16f, -78.5f, MapRules.DormX - 1f, MapRules.DormZ, MapRules.DormWidth + 2f, MapRules.DormDepth + 1.5f),
                // 食堂门口 (10.5,-45) → 食堂西缘外 0.5m
                (10.5f, -45f, MapRules.CanteenX - 1f, MapRules.CanteenZ, MapRules.CanteenWidth + 2f, MapRules.CanteenDepth),
                // 教室门口 (-16.82,-55.2) → 一号楼内东南角
                (-16.82f, -55.2f, MapRules.Teaching1X, MapRules.Teaching1Z, MapRules.Teaching1Width, MapRules.Teaching1Depth),
                // 操场跑道中心 (-36,-28) → 操场内
                (-36f, -28f, MapRules.TrackX, MapRules.TrackZ, MapRules.TrackWidth, MapRules.TrackDepth),
                // 203 床位 (22.58,-87.02) → 宿舍楼内
                (22.58f, -87.02f, MapRules.DormX, MapRules.DormZ, MapRules.DormWidth, MapRules.DormDepth),
            };
            foreach ((float wx, float wz, float x0, float z0, float w, float d) in targets)
            {
                Assert.True(wx >= x0 && wx <= x0 + w, $"x={wx} 应落在 [{x0},{x0 + w}]");
                Assert.True(wz >= z0 && wz <= z0 + d, $"z={wz} 应落在 [{z0},{z0 + d}]");
            }
        }
    }
}