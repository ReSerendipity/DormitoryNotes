using System;
using Xunit;
using DormitoryNotes.UI;
using DormitoryNotes.World;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 导航审查 2026-12-29（P1）：校园地图底图地标与等比投影的回归钉子。
    ///
    /// P1-4 重钉（2026-12-30 校园重排）：旧布局（南门 z≈0 / 未名湖 (-6,-102) / 旧停车场 /
    /// 旧一号~三号楼）已按《坐标冻结表 v1.1》与 `World.CampusLayout` 整体重排；本组断言
    /// 从旧魔法数改为钉 CampusLayout 冻结值（旧→新逐条见 reports/relayout-stages/P1-4.md）。
    ///  MapRules 旧名保留、语义已变：
    ///   Road* → 龙门路；Gate* → 东门；Lake* → 两方池塘示意图；Parking* → 非机动车棚；
    ///   Teaching1/2/3 → 汇文楼/鸿文楼/腾文楼；Dorm* → 光明院；Canteen* → 服务大楼。
    ///  [派生·非冻结] GuardRoom*：图上无传达室，属语义锚（非冻结坐标）→ P2-1 随东门迁至
    ///  CampusLayout.Gatehouse*（东门开口东侧内侧、门楼图标点旁）；旧 (10,-4.5,4,3) 作废。
    /// 本组用例把"地标 = 布局真源坐标"和"投影等比"钉死，防止再次漂移。
    /// 数值唯一来源：reports/relayout-coordinates-freeze-2026-12-30.md（v1.1 §3 / §9）。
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
            // P1-4 重钉：取景 z[-58,44]（旧 z[-118,8]）——改用取景内的南北/东西对照点
            (float xNorth, float yNorth) = MapRules.Project(0f, -50f, ViewW, ViewH);
            (float xSouth, float ySouth) = MapRules.Project(0f, 20f, ViewW, ViewH);
            Assert.True(yNorth < ySouth, "z 越小（越北）图上越靠上");

            (float xWest, float yWest) = MapRules.Project(-40f, -20f, ViewW, ViewH);
            (float xEast, float yEast) = MapRules.Project(40f, -20f, ViewW, ViewH);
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

            // 越界点钳在框边，不画到框外（P1-4 重钉：取景改 x[-112,76]、z[-58,44]，
            // 画布按宽高中较小比例居中 → 真正出框需超出取景外约 24 m：南 (0,90)、北 (0,-100)）
            (float outSx, float outSy) = MapRules.Project(0f, 90f, ViewW, ViewH);
            (float outNx, float outNy) = MapRules.Project(0f, -100f, ViewW, ViewH);
            Assert.Equal(ViewH - pad, outSy, 2);
            Assert.Equal(pad, outNy, 2);
            Assert.InRange(outSx, pad, ViewW - pad);
            Assert.InRange(outNx, pad, ViewW - pad);
        }

        [Fact]
        public void WorldBounds_EqualExpandedView_AndCoverSpawnEastGateAndMapExtent()
        {
            // P1-4 重钉（U1 扩界）：取景 = CampusLayout.View* = x[-112,76]、z[-58,44]
            // （旧 WorldMinZ ≤ -115 的未名湖岸口径随 D4/旧湖废除作废）
            Assert.Equal(-112f, MapRules.WorldMinX, 3);
            Assert.Equal(76f, MapRules.WorldMaxX, 3);
            Assert.Equal(-58f, MapRules.WorldMinZ, 3);
            Assert.Equal(44f, MapRules.WorldMaxZ, 3);
            Assert.Equal(DormitoryNotes.World.CampusLayout.ViewXMin, MapRules.WorldMinX, 3);
            Assert.Equal(DormitoryNotes.World.CampusLayout.ViewXMax, MapRules.WorldMaxX, 3);
            Assert.Equal(DormitoryNotes.World.CampusLayout.ViewZMin, MapRules.WorldMinZ, 3);
            Assert.Equal(DormitoryNotes.World.CampusLayout.ViewZMax, MapRules.WorldMaxZ, 3);

            // 出生点 (46.98, 31.0)、东门 (48.04, 36.89) 与实测图幅 x[-108.12,72.02] z[-54.93,40.96] 都在取景内
            Assert.InRange(DormitoryNotes.World.CampusLayout.SpawnX, MapRules.WorldMinX, MapRules.WorldMaxX);
            Assert.InRange(DormitoryNotes.World.CampusLayout.SpawnZ, MapRules.WorldMinZ, MapRules.WorldMaxZ);
            Assert.InRange(MapRules.GateX + MapRules.GateWidth * 0.5f, MapRules.WorldMinX, MapRules.WorldMaxX);
            Assert.InRange(MapRules.GateZ, MapRules.WorldMinZ, MapRules.WorldMaxZ);
            Assert.True(MapRules.WorldMinX <= -108.12f && MapRules.WorldMaxX >= 72.02f,
                "实测图幅西缘 -108.12 / 东缘 72.02 都要能画出来");
            Assert.True(MapRules.WorldMinZ <= -54.93f && MapRules.WorldMaxZ >= 40.96f,
                "实测图幅北缘 -54.93 / 南缘 40.96 都要能画出来");
        }

        [Fact]
        public void Gate_IsAtActualEastGate_OpeningInSoutheast_RoadEndsAtGateLine()
        {
            // P1-4 重钉：真实校门改为图上「东门」——开口 x[45.42,50.66]（宽 5.24）、门线 z=36.89、
            // 开口中心 (48.04, 36.89)（冻结表 §3.4）；旧南门 z≈0..2 的断言作废。
            Assert.Equal(45.42f, MapRules.GateX, 3);
            Assert.Equal(36.89f, MapRules.GateZ, 3);
            Assert.Equal(5.24f, MapRules.GateWidth, 3);
            Assert.Equal(DormitoryNotes.World.CampusLayout.EastGateMarkerDepth, MapRules.GateDepth, 3); // 非冻结占位 2.5 m
            float gateCenterX = MapRules.GateX + MapRules.GateWidth * 0.5f;
            float gateCenterZ = MapRules.GateZ + MapRules.GateDepth * 0.5f;
            Assert.Equal(48.04f, gateCenterX, 3);
            Assert.Equal(36.89f + MapRules.GateDepth * 0.5f, gateCenterZ, 3);
            Assert.True(MapRules.GateZ > 30f, "东门在东南角（旧南门 z≈0 已作废）");
            Assert.True(MapRules.GateZ + MapRules.GateDepth <= MapRules.WorldMaxZ,
                "东门占位矩形须留在取景内");
            // 龙门路（旧 Road* 名）南端止于东门门线，中心线 x=46.98 落在门洞开口内
            Assert.Equal(MapRules.GateZ, MapRules.RoadZ + MapRules.RoadDepth, 3);
            Assert.InRange(46.98f, MapRules.GateX, MapRules.GateX + MapRules.GateWidth);
        }

        [Fact]
        public void GuardRoom_IsDerivedEastGateAnchor_BesideOpening_ClearOfOpeningRoadPlaza()
        {
            // P2-1 重钉：图上无传达室要素、冻结表未收录 → CampusLayout.Gatehouse* 非冻结派生锚点
            // （由 EastGate* + 门楼图标派生：开口东缘外 0.44 m / 门线内侧 2.89 m，中心 (53.10, 34.00)）。
            // 旧占位 (10,-4.5,4,3) 作废；MapRules.GuardRoom* 公开名保留、改指新锚点（最小角 + 宽深）。
            Assert.Equal(DormitoryNotes.World.CampusLayout.GatehouseMinX, MapRules.GuardRoomX, 3);
            Assert.Equal(DormitoryNotes.World.CampusLayout.GatehouseMinZ, MapRules.GuardRoomZ, 3);
            Assert.Equal(DormitoryNotes.World.CampusLayout.GatehouseWidth, MapRules.GuardRoomWidth, 3);
            Assert.Equal(DormitoryNotes.World.CampusLayout.GatehouseDepth, MapRules.GuardRoomDepth, 3);
            Assert.Equal(51.10f, MapRules.GuardRoomX, 3);
            Assert.Equal(32.50f, MapRules.GuardRoomZ, 3);
            Assert.Equal(4f, MapRules.GuardRoomWidth, 3);
            Assert.Equal(3f, MapRules.GuardRoomDepth, 3);

            // 在东门旁（东侧、门线内侧），不再远离东门
            Assert.True(MapRules.GuardRoomX > MapRules.GateX + MapRules.GateWidth,
                "传达室在开口东缘之外（不压开口 x[45.42,50.66]）");
            Assert.True(MapRules.GuardRoomZ + MapRules.GuardRoomDepth < MapRules.GateZ,
                "传达室在门线内侧（z 小于门线 36.89）");
            Assert.True(MapRules.GuardRoomX - (MapRules.GateX + MapRules.GateWidth) < 1.0f,
                "传达室紧邻东门开口东侧");

            // 不压冻结的东门开口带 / 龙门路带 / 校友广场
            CampusRect guardRoom = new(MapRules.GuardRoomX, MapRules.GuardRoomZ,
                MapRules.GuardRoomX + MapRules.GuardRoomWidth, MapRules.GuardRoomZ + MapRules.GuardRoomDepth);
            CampusGate east = CampusLayout.EastGate;
            CampusRect openingStrip = new(east.MinX, east.LineZ - 1.5f, east.MaxX, east.LineZ + 1.5f);
            Assert.False(guardRoom.Overlaps(openingStrip), "传达室不得压东门开口");
            Assert.False(guardRoom.Overlaps(CampusLayout.LongMenRoad.Bounds), "传达室不得压龙门路带");
            Assert.False(guardRoom.Overlaps(CampusLayout.AlumniPlaza.Bounds), "传达室不得压校友广场");

            // 参考地图门楼图标点 (52.60, 34.07) 落在传达室占位内（一带）
            Assert.True(guardRoom.Contains(CampusLayout.EastGateIcon.X, CampusLayout.EastGateIcon.Z),
                "传达室应位于地图门楼图标点 (52.60, 34.07) 一带");
        }

        [Fact]
        public void ParkingAlias_PointsToBikeShed_FrozenBikeShedBounds_NotOldParkingLot()
        {
            // P1-4 重钉（D4/§3.2/§3.5）：图上无停车场 → 旧 32×26 @(36,-24) 已废除；
            // MapRules.Parking* 旧名保留、值改指「非机动车棚」（CampusLayout.BikeShed）：
            // x[52.41,65.80]、z[8.74,34.17]（13.39×25.43 @(59.11,21.46)）。
            Assert.Equal(52.41f, MapRules.ParkingX, 3);
            Assert.Equal(65.80f, MapRules.ParkingX + MapRules.ParkingWidth, 3);
            Assert.Equal(8.74f, MapRules.ParkingZ, 3);
            Assert.Equal(34.17f, MapRules.ParkingZ + MapRules.ParkingDepth, 3);
            Assert.Equal(13.39f, MapRules.ParkingWidth, 3);
            Assert.Equal(25.43f, MapRules.ParkingDepth, 3);
            Assert.True(MapRules.ParkingX > 50f && MapRules.ParkingZ > 0f,
                "非机动车棚在东门北侧（旧停车场 x[20,52] z[-37,-11] / 旧图西北角均作废）");
        }

        [Fact]
        public void PondsAlias_CenterAndRadiusMatchLayout_AndProjectsAsTrueCircle()
        {
            // P1-4 重钉：旧「未名湖」(-6,-102) r=13 已按 D4 废除；Lake* 旧名保留、值指
            // 图上「两方池塘」：中心 (-29.60,-17.66)，半径取短边一半 8.54/2 = 4.27（示意圆，非冻结形状）。
            Assert.Equal(-29.60f, MapRules.LakeCenterX, 3);
            Assert.Equal(-17.66f, MapRules.LakeCenterZ, 3);
            Assert.Equal(4.27f, MapRules.LakeRadius, 3);
            Assert.Equal(DormitoryNotes.World.CampusLayout.Ponds.CenterX, MapRules.LakeCenterX, 3);
            Assert.Equal(DormitoryNotes.World.CampusLayout.Ponds.CenterZ, MapRules.LakeCenterZ, 3);
            Assert.Equal(MathF.Min(DormitoryNotes.World.CampusLayout.Ponds.Width,
                DormitoryNotes.World.CampusLayout.Ponds.Depth) * 0.5f, MapRules.LakeRadius, 3);

            // 等比投影：世界圆在屏幕上必须还是圆（x/z 方向的半径像素相等）
            (float cx, float cy) = MapRules.Project(MapRules.LakeCenterX, MapRules.LakeCenterZ, ViewW, ViewH);
            (float ex, float ey) = MapRules.Project(MapRules.LakeCenterX + MapRules.LakeRadius,
                MapRules.LakeCenterZ, ViewW, ViewH);
            (float sx, float sy) = MapRules.Project(MapRules.LakeCenterX,
                MapRules.LakeCenterZ + MapRules.LakeRadius, ViewW, ViewH);
            Assert.Equal(ex - cx, sy - cy, 2);
        }

        [Fact]
        public void TeachingBuildings_MatchThreeFrozenFootprints_HuiHongTeng()
        {
            // P1-4 重钉（冻结表 §3.1）：三栋教学楼自西向东 腾文/鸿文/汇文，进深 4.23–4.31 m（U2）。
            // Teaching1 = 汇文楼 24.00×4.23 @(21.68,2.51) → x[9.68,33.68] z[0.39,4.63]
            Assert.Equal(9.68f, MapRules.Teaching1X, 3);
            Assert.Equal(0.39f, MapRules.Teaching1Z, 3);
            Assert.Equal(24.00f, MapRules.Teaching1Width, 3);
            Assert.Equal(4.23f, MapRules.Teaching1Depth, 3);

            // Teaching2 = 鸿文楼 24.43×4.31 @(-4.37,2.51) → x[-16.58,7.84] z[0.36,4.67]
            Assert.Equal(-16.58f, MapRules.Teaching2X, 3);
            Assert.Equal(0.36f, MapRules.Teaching2Z, 3);
            Assert.Equal(24.43f, MapRules.Teaching2Width, 3);
            Assert.Equal(4.31f, MapRules.Teaching2Depth, 3);

            // Teaching3 = 腾文楼 23.99×4.23 @(-30.30,2.51) → x[-42.30,-18.30] z[0.39,4.63]
            Assert.Equal(-42.30f, MapRules.Teaching3X, 3);
            Assert.Equal(0.39f, MapRules.Teaching3Z, 3);
            Assert.Equal(23.99f, MapRules.Teaching3Width, 3);
            Assert.Equal(4.23f, MapRules.Teaching3Depth, 3);

            // 自西向东：腾文(3) < 鸿文(2) < 汇文(1)
            Assert.True(MapRules.Teaching3X < MapRules.Teaching2X && MapRules.Teaching2X < MapRules.Teaching1X);
        }

        [Fact]
        public void DormCanteenLibraryTrackAndRoad_MatchFrozenFootprints()
        {
            // P1-4 重钉（冻结表 §3.1/§3.3）：
            // 光明院（旧 Dorm* 名）24.65×2.52 @(39.11,-34.45) → x[26.79,51.44] z[-35.71,-33.19]
            Assert.Equal(26.79f, MapRules.DormX, 3);
            Assert.Equal(-35.71f, MapRules.DormZ, 3);
            Assert.Equal(24.65f, MapRules.DormWidth, 3);
            Assert.Equal(2.52f, MapRules.DormDepth, 3);

            // 服务大楼（旧 Canteen* 名）14.75×12.03 @(64.64,-15.91) → x[57.26,72.02] z[-21.93,-9.89]（L 形外接 AABB）
            Assert.Equal(57.26f, MapRules.CanteenX, 3);
            Assert.Equal(-21.93f, MapRules.CanteenZ, 3);
            Assert.Equal(14.75f, MapRules.CanteenWidth, 3);
            Assert.Equal(12.03f, MapRules.CanteenDepth, 3);

            // 图书馆 20.77×6.79 @(-30.77,-9.41) → x[-41.15,-20.38] z[-12.80,-6.01]（东西向 L 形）
            Assert.Equal(-41.15f, MapRules.LibraryX, 3);
            Assert.Equal(-12.80f, MapRules.LibraryZ, 3);
            Assert.Equal(20.77f, MapRules.LibraryWidth, 3);
            Assert.Equal(6.79f, MapRules.LibraryDepth, 3);

            // 田径场 76.87×25.23 @(0,20) → x[-38.43,38.43] z[7.38,32.62]
            Assert.Equal(-38.43f, MapRules.TrackX, 3);
            Assert.Equal(7.38f, MapRules.TrackZ, 3);
            Assert.Equal(76.87f, MapRules.TrackWidth, 3);
            Assert.Equal(25.23f, MapRules.TrackDepth, 3);
            Assert.True(MapRules.TrackInnerInsetX * 2f < MapRules.TrackWidth);
            Assert.True(MapRules.TrackInnerInsetZ * 2f < MapRules.TrackDepth);

            // 龙门路（旧 Road* 名）3.11×32.61 @中心线 x=46.98, z[4.28,36.89] → 带最小角 (45.425, 4.28)
            Assert.Equal(45.425f, MapRules.RoadX, 3);
            Assert.Equal(4.28f, MapRules.RoadZ, 3);
            Assert.Equal(3.11f, MapRules.RoadWidth, 3);
            Assert.Equal(32.61f, MapRules.RoadDepth, 3);
        }

        [Fact]
        public void Landmarks_StayInsideProjectedFrame()
        {
            float pad = MapRules.MapPad;
            var rects = new System.Collections.Generic.List<(float wx, float wz, float ww, float wd)>
            {
                // P1-4 重钉：CampusLayout 全部 21 栋建筑 + 17 条场地 + 校门占位都必须在投影内框里
                (MapRules.Teaching1X, MapRules.Teaching1Z, MapRules.Teaching1Width, MapRules.Teaching1Depth),
                (MapRules.Teaching2X, MapRules.Teaching2Z, MapRules.Teaching2Width, MapRules.Teaching2Depth),
                (MapRules.Teaching3X, MapRules.Teaching3Z, MapRules.Teaching3Width, MapRules.Teaching3Depth),
                (MapRules.DormX, MapRules.DormZ, MapRules.DormWidth, MapRules.DormDepth),
                (MapRules.CanteenX, MapRules.CanteenZ, MapRules.CanteenWidth, MapRules.CanteenDepth),
                (MapRules.LibraryX, MapRules.LibraryZ, MapRules.LibraryWidth, MapRules.LibraryDepth),
                (MapRules.TrackX, MapRules.TrackZ, MapRules.TrackWidth, MapRules.TrackDepth),
                (MapRules.ParkingX, MapRules.ParkingZ, MapRules.ParkingWidth, MapRules.ParkingDepth),
                (MapRules.GateX, MapRules.GateZ, MapRules.GateWidth, MapRules.GateDepth),
                // P2-1：传达室占位随东门迁到 CampusLayout.Gatehouse*（派生非冻结锚点）
                (MapRules.GuardRoomX, MapRules.GuardRoomZ, MapRules.GuardRoomWidth, MapRules.GuardRoomDepth),
                (MapRules.RoadX, MapRules.RoadZ, MapRules.RoadWidth, MapRules.RoadDepth),
            };
            foreach (CampusBuilding b in CampusLayout.Buildings)
                rects.Add((b.MinX, b.MinZ, b.Width, b.Depth));
            foreach (CampusArea a in CampusLayout.Areas)
                rects.Add((a.MinX, a.MinZ, a.Width, a.Depth));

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

            // 两方池塘示意圆心+半径也在内框里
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
            // P1-4 重钉：宿舍楼 → 光明院（冻结表 §3.1）中心 (39.11,-34.45)，建筑名画在
            // 矩形中心 + (0,5)（MapPanel.DrawArea 口径）；2F 203 床位示意点取光明院内、
            // 中心偏东 6.58 m（沿用旧床位相对楼心的东偏）且在北半幅 (39.11+6.58, -35.01)，
            // 仍在光明院 x[26.79,51.44] z[-35.71,-33.19] 内。
            const float bedX = 39.11f + 6.58f;
            const float bedZ = -35.01f;
            Assert.True(CampusLayout.GuangMing.Contains(bedX, bedZ),
                $"203 床位示意点 ({bedX},{bedZ}) 应落在光明院冻结 AABB 内");

            (float bx, float by) = MapRules.Project(CampusLayout.GuangMing.CenterX,
                CampusLayout.GuangMing.CenterZ, ViewW, ViewH);
            (float tx, float ty) = MapRules.Project(bedX, bedZ, ViewW, ViewH);

            const float w = 140f, h = 24f; // "203 床位(2F·楼上)" 13px 字号 + 气泡内边距
            // "宿舍楼" 楼名占位：画在楼心上下偏移 +5px、约 48×22 的矩形
            var dormLabel = new[] { (bx - 24f, by + 5f - 11f, 48f, 22f) };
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
            // P1-4 重钉：任务锚点（P2-3/P2-5/P2-6/P5-3 迁移前）先按冻结表落新布局代表点，
            // 保证投影后落在对应建筑/场地矩形内；正式锚点坐标由后续阶段按 CampusLayout 重接。
            (float wx, float wz, float x0, float z0, float w, float d)[] targets =
            {
                // 宿舍门口 → 光明院南缘（MaxZ -33.19）外 0.5 m
                (39.11f, -32.69f, MapRules.DormX - 1f, MapRules.DormZ, MapRules.DormWidth + 2f, MapRules.DormDepth + 1.5f),
                // 食堂门口 → 服务大楼西墙 x=57.26 外 0.5 m，西竖腿 z∈[-16.10,-9.89] 段
                (56.76f, -13.0f, MapRules.CanteenX - 1f, MapRules.CanteenZ, MapRules.CanteenWidth + 2f, MapRules.CanteenDepth),
                // 教室门口 → 汇文楼（Teaching1）1F 室内东南部
                (30.0f, 3.6f, MapRules.Teaching1X, MapRules.Teaching1Z, MapRules.Teaching1Width, MapRules.Teaching1Depth),
                // 操场跑道中心 → 田径场中心 (0, 20)
                (CampusLayout.Track.CenterX, CampusLayout.Track.CenterZ, MapRules.TrackX, MapRules.TrackZ, MapRules.TrackWidth, MapRules.TrackDepth),
                // 203 床位 → 光明院内 2F 示意点
                (39.11f + 6.58f, -35.01f, MapRules.DormX, MapRules.DormZ, MapRules.DormWidth, MapRules.DormDepth),
            };
            foreach ((float wx, float wz, float x0, float z0, float w, float d) in targets)
            {
                Assert.True(wx >= x0 && wx <= x0 + w, $"x={wx} 应落在 [{x0},{x0 + w}]");
                Assert.True(wz >= z0 && wz <= z0 + d, $"z={wz} 应落在 [{z0},{z0 + d}]");
            }
        }
    }
}