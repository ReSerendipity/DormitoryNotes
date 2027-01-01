using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using DormitoryNotes.UI;
using DormitoryNotes.World;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 校园重排 P1-4（2026-12-30）：布局不变量钉子。
    ///
    /// 数值唯一来源：reports/relayout-coordinates-freeze-2026-12-30.md《坐标冻结表 v1.1》
    /// §3 / §9 验收方裁决（U1–U7）。断言直接迭代 World.CampusLayout 的公开真源
    /// （Buildings / Areas / Points / Roads / Gates / Polylines），不重抄坐标。
    ///
    /// 允许的「不可切分」图面事实（冻结表 §3.2/§3.3/§3.4/§6 已注明，本组不当作重叠违规）：
    ///  1) 体育馆 / 报告厅共边 z=26.99（同一桃色块上下二分，连体无间缝，overlap=0）；
    ///  2) 蓝田路带东北角与孔子雕像底座 x[43.09,45.42]×z[-6.015,-5.43]（2.33×0.585 m）
    ///     角部贴叠（图面图标压线；P1-3 碰撞按 GetLanTianRoadCollisionRects 扣角）；
    ///  3) 南沿篮球场 3 块 / 匹克球场 / 排球场画在南界折线之外并与南界重叠（图面压边，
    ///     冻结表 §3.4 注明「0–1 px」，按 2 位小数折线复核 0.05–0.76 m；P1-4 不判违规）；
    ///  4) 厚德楼西南角与两方池塘东北角有 1.36×0.19 m 的图面边角贴叠（建筑 vs 场地，
    ///     非建筑两两重叠；冻结 AABB 照表保留）。
    /// </summary>
    public class CampusLayoutTests
    {
        private const float Tol = 0.001f;

        // ── 通用工具 ────────────────────────────────────────────────

        private static void AssertNear(float expected, float actual, float tol = Tol)
            => Assert.True(MathF.Abs(expected - actual) <= tol,
                $"expected {expected}, actual {actual} (tol {tol})");

        private static void AssertRect(CampusRect actual,
            float minX, float minZ, float maxX, float maxZ, float tol = 0.01f)
        {
            AssertNear(minX, actual.MinX, tol);
            AssertNear(minZ, actual.MinZ, tol);
            AssertNear(maxX, actual.MaxX, tol);
            AssertNear(maxZ, actual.MaxZ, tol);
        }

        private static void AssertInsideView(CampusRect r, string what)
        {
            Assert.True(r.MinX >= CampusLayout.ViewXMin - Tol && r.MaxX <= CampusLayout.ViewXMax + Tol
                        && r.MinZ >= CampusLayout.ViewZMin - Tol && r.MaxZ <= CampusLayout.ViewZMax + Tol,
                $"{what} 越出可玩区/取景 bounds: x[{r.MinX},{r.MaxX}] z[{r.MinZ},{r.MaxZ}]");
        }

        private static float HillZAt(float x)
        {
            IReadOnlyList<CampusPoint> pts = CampusLayout.HillFoot.Points;
            if (x <= pts[0].X) return pts[0].Z;
            if (x >= pts[pts.Count - 1].X) return pts[pts.Count - 1].Z;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                if (x >= pts[i].X && x <= pts[i + 1].X)
                {
                    float t = (x - pts[i].X) / (pts[i + 1].X - pts[i].X);
                    return pts[i].Z + (pts[i + 1].Z - pts[i].Z) * t;
                }
            }
            return pts[pts.Count - 1].Z;
        }

        private static float SouthWallZAt(float x)
        {
            IReadOnlyList<CampusPoint> pts = CampusLayout.SouthWall.Points;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                if (x >= pts[i].X && x <= pts[i + 1].X)
                {
                    float t = (x - pts[i].X) / (pts[i + 1].X - pts[i].X);
                    return pts[i].Z + (pts[i + 1].Z - pts[i].Z) * t;
                }
            }
            throw new ArgumentOutOfRangeException(nameof(x), $"x={x} 不在南界折线 x 范围内");
        }

        private static bool TouchesOrOverlaps(CampusRect a, CampusRect b, float tol = 0.02f)
            => a.MinX <= b.MaxX + tol && a.MaxX >= b.MinX - tol
               && a.MinZ <= b.MaxZ + tol && a.MaxZ >= b.MinZ - tol;

        private static void AssertCorridorFreeOfBuildings(CampusRect corridor, string what)
        {
            foreach (CampusBuilding b in CampusLayout.Buildings)
            {
                Assert.False(b.Bounds.Overlaps(corridor),
                    $"{what} 被建筑 {b.Id}({b.Name}) 压占");
                if (b.SubRects == null) continue;
                foreach (CampusRect sub in b.SubRects)
                    Assert.False(sub.Overlaps(corridor), $"{what} 被建筑子块 {b.Id} 压占");
            }
        }

        // ── 1. bounds / 扩界（U1） ─────────────────────────────────

        [Fact]
        public void LayoutCounts_MatchFrozenTableSections()
        {
            Assert.Equal(21, CampusLayout.Buildings.Count);
            Assert.Equal(17, CampusLayout.Areas.Count);
            Assert.Equal(4, CampusLayout.Points.Count);
            Assert.Equal(5, CampusLayout.Roads.Count);
            Assert.Equal(2, CampusLayout.Gates.Count);
            Assert.Equal(6, CampusLayout.Polylines.Count);
            Assert.Equal(7, CampusLayout.Zones.Count);
            Assert.Equal(21, CampusLayout.Buildings.Select(b => b.Id).Distinct().Count());
            Assert.Equal(17, CampusLayout.Areas.Select(a => a.Id).Distinct().Count());
        }

        [Fact]
        public void ViewBounds_AndGroundColliderRange_MatchU1Decision()
        {
            // U1：可玩区 / MapRules.World* 取景 x∈[-112,76]、z∈[-58,44]
            AssertNear(-112f, CampusLayout.ViewXMin);
            AssertNear(76f, CampusLayout.ViewXMax);
            AssertNear(-58f, CampusLayout.ViewZMin);
            AssertNear(44f, CampusLayout.ViewZMax);
            AssertNear(188f, CampusLayout.ViewWidth);
            AssertNear(102f, CampusLayout.ViewDepth);
            AssertRect(CampusLayout.ViewBounds, -112f, -58f, 76f, 44f);

            // U1：Ground_Collider x∈[-112,76]、z∈[-135,44]（188×179 m，中心 (-18,-45.5)）
            AssertNear(-112f, CampusLayout.GroundXMin);
            AssertNear(76f, CampusLayout.GroundXMax);
            AssertNear(-135f, CampusLayout.GroundZMin);
            AssertNear(44f, CampusLayout.GroundZMax);
            AssertNear(188f, CampusLayout.GroundWidth);
            AssertNear(179f, CampusLayout.GroundDepth);
            AssertNear(-18f, CampusLayout.GroundCenterX);
            AssertNear(-45.5f, CampusLayout.GroundCenterZ);
            AssertRect(CampusLayout.GroundBounds, -112f, -135f, 76f, 44f);

            // 地面完整覆盖可玩区与实测图幅
            Assert.True(CampusLayout.GroundBounds.Contains(CampusLayout.ViewXMin, CampusLayout.ViewZMin)
                        && CampusLayout.GroundBounds.Contains(CampusLayout.ViewXMax, CampusLayout.ViewZMax),
                "Ground 必须覆盖整个可玩区");
            AssertRect(CampusLayout.MapExtent, -108.12f, -54.93f, 72.02f, 40.96f, 0.005f);
            Assert.True(CampusLayout.InsideGround(CampusLayout.MapExtent.MinX, CampusLayout.MapExtent.MinZ)
                        && CampusLayout.InsideGround(CampusLayout.MapExtent.MaxX, CampusLayout.MapExtent.MaxZ),
                "实测图幅必须在 Ground 内");
            Assert.True(CampusLayout.InsideView(CampusLayout.MapExtent.MinX, CampusLayout.MapExtent.MinZ)
                        && CampusLayout.InsideView(CampusLayout.MapExtent.MaxX, CampusLayout.MapExtent.MaxZ),
                "实测图幅必须在取景内");

            // 出生点：东门内龙门路中心线 (46.98, 31.0)、yaw 0
            AssertNear(46.98f, CampusLayout.SpawnX);
            AssertNear(1.0f, CampusLayout.SpawnY);
            AssertNear(31.0f, CampusLayout.SpawnZ);
            AssertNear(0f, CampusLayout.SpawnYaw);
            Assert.True(CampusLayout.InsideView(CampusLayout.SpawnX, CampusLayout.SpawnZ));
            Assert.True(CampusLayout.LongMenRoad.Bounds.Contains(CampusLayout.SpawnX, CampusLayout.SpawnZ),
                "出生点应落在龙门路带上");
        }

        [Fact]
        public void AllBuildings_AreInsidePlayableView_AndSouthOfHillFootLine()
        {
            float minHillGap = float.MaxValue;
            string minHillGapWho = "";
            foreach (CampusBuilding b in CampusLayout.Buildings)
            {
                AssertInsideView(b.Bounds, $"建筑 {b.Id}({b.Name})");
                if (b.SubRects != null)
                {
                    foreach (CampusRect sub in b.SubRects)
                    {
                        AssertInsideView(sub, $"建筑子块 {b.Id}");
                        Assert.True(sub.MinX >= b.MinX - Tol && sub.MaxX <= b.MaxX + Tol
                                    && sub.MinZ >= b.MinZ - Tol && sub.MaxZ <= b.MaxZ + Tol,
                            $"{b.Id} 子块应在外接 AABB 内");
                    }
                }

                // U7：北侧不可达边界＝飞凤山脚线折线；建筑整体必须位于脚线以南（z 更大）
                var samples = new List<float> { b.MinX, b.MaxX, b.CenterX };
                foreach (CampusPoint p in CampusLayout.HillFoot.Points)
                    if (p.X > b.MinX && p.X < b.MaxX) samples.Add(p.X);
                foreach (float x in samples)
                {
                    float gap = b.MinZ - HillZAt(x);
                    Assert.True(gap > 0f,
                        $"{b.Id}({b.Name}) 北缘 z={b.MinZ} 越过飞凤山脚线 z={HillZAt(x):F2} @x={x:F2}");
                    if (gap < minHillGap)
                    {
                        minHillGap = gap;
                        minHillGapWho = b.Id.ToString();
                    }
                }
            }
            // 冻结表 §4-6「全部位于山脚线以南、无越线」：最小净距出现在前进院西北角 ≈0.37 m
            Assert.True(minHillGap >= 0.3f,
                $"建筑距山脚线最小净距 {minHillGap:F3} m（{minHillGapWho}）应 ≥0.3 m");
        }

        [Fact]
        public void AllAreasPointsRoadsGatesAndPolylines_AreInsidePlayableView()
        {
            foreach (CampusArea a in CampusLayout.Areas)
                AssertInsideView(a.Bounds, $"场地 {a.Id}({a.Name})");

            foreach (CampusLandmark p in CampusLayout.Points)
                Assert.True(CampusLayout.InsideView(p.X, p.Z), $"点位 {p.Id}({p.Name}) 越界");

            foreach (CampusRoad r in CampusLayout.Roads)
                AssertInsideView(r.Bounds, $"道路 {r.Id}({r.Name})");

            foreach (CampusGate g in CampusLayout.Gates)
            {
                Assert.True(g.MinX >= CampusLayout.ViewXMin && g.MaxX <= CampusLayout.ViewXMax
                            && g.LineZ >= CampusLayout.ViewZMin && g.LineZ <= CampusLayout.ViewZMax,
                    $"校门 {g.Id} 开口越界");
            }

            // 边界折线也在取景内（南墙 maxZ 40.77 < 44；西界 minX −108.12 > −112；山脚线 minZ −54.93 > −58）
            foreach (CampusPolyline pl in CampusLayout.Polylines)
            {
                Assert.True(pl.Points.Count >= 2, $"{pl.Id} 折线点数不足");
                foreach (CampusPoint p in pl.Points)
                    Assert.True(CampusLayout.InsideView(p.X, p.Z), $"{pl.Id} 点 ({p.X},{p.Z}) 越出取景");
            }
        }

        // ── 2. AABB 两两不重叠（允许共边 / 已登记图面压边） ────────

        [Fact]
        public void Buildings_DoNotOverlapEachOther_Pairwise()
        {
            IReadOnlyList<CampusBuilding> bs = CampusLayout.Buildings;
            for (int i = 0; i < bs.Count; i++)
            {
                for (int j = i + 1; j < bs.Count; j++)
                {
                    Assert.False(bs[i].Bounds.Overlaps(bs[j].Bounds),
                        $"建筑 {bs[i].Id}({bs[i].Name}) 与 {bs[j].Id}({bs[j].Name}) AABB 重叠");
                }
            }
        }

        [Fact]
        public void BuildingSubRects_DoNotOverlapOtherBuildings_OrEachOther()
        {
            foreach (CampusBuilding b in CampusLayout.Buildings)
            {
                if (b.SubRects == null || b.SubRects.Count == 0) continue;
                for (int i = 0; i < b.SubRects.Count; i++)
                {
                    for (int j = i + 1; j < b.SubRects.Count; j++)
                        Assert.False(b.SubRects[i].Overlaps(b.SubRects[j]),
                            $"{b.Id} 子块 {i}/{j} 重叠");
                    foreach (CampusBuilding o in CampusLayout.Buildings)
                    {
                        if (o.Id == b.Id) continue;
                        Assert.False(b.SubRects[i].Overlaps(o.Bounds),
                            $"{b.Id} 子块 {i} 与 {o.Id} 重叠");
                        if (o.SubRects == null) continue;
                        foreach (CampusRect os in o.SubRects)
                            Assert.False(b.SubRects[i].Overlaps(os),
                                $"{b.Id} 子块 {i} 与 {o.Id} 子块重叠");
                    }
                }
            }
            // L 形建筑确定有 2 个子块（图书馆主条+南门廊；服务大楼上横条+西竖腿）
            Assert.Equal(2, CampusLayout.Library.SubRects!.Count);
            Assert.Equal(2, CampusLayout.ServiceBuilding.SubRects!.Count);
        }

        [Fact]
        public void DocumentedAttachedAndEdgeTouchExceptions_ArePinnedAsFrozen()
        {
            // ① 体育馆 / 报告厅：同一桃色块上下二分，共边 z=26.99（连体无间缝，overlap=0 允许）
            CampusBuilding gym = CampusLayout.Gymnasium;
            CampusBuilding hall = CampusLayout.LectureHall;
            AssertNear(26.99f, gym.MaxZ);
            AssertNear(26.99f, hall.MinZ);
            AssertNear(gym.MinX, hall.MinX);
            AssertNear(gym.MaxX, hall.MaxX);
            Assert.False(gym.Bounds.Overlaps(hall.Bounds), "体育馆/报告厅连体共边不算重叠");

            // ② 蓝田路带东北角与孔子底座角部贴叠（图面压边）→ P1-3 碰撞派生轮廓扣角
            CampusRect lt = CampusLayout.LanTianRoad.Bounds;
            CampusRect conf = CampusLayout.ConfuciusBase.Bounds;
            Assert.True(lt.Overlaps(conf), "冻结表 §3.3 注明蓝田路东端北角与孔子底座有角部贴叠");
            float notchW = conf.MinX < lt.MaxX ? lt.MaxX - conf.MinX : 0f;   // 45.42 − 43.09 = 2.33
            float notchD = conf.MaxZ > lt.MinZ ? conf.MaxZ - lt.MinZ : 0f;   // −5.43 − (−6.015) = 0.585
            AssertNear(2.33f, notchW, 0.01f);
            AssertNear(0.585f, notchD, 0.01f);

            CampusLayout.GetLanTianRoadCollisionRects(out CampusRect main, out CampusRect north);
            float roadArea = lt.Width * lt.Depth;
            float colArea = main.Width * main.Depth + north.Width * north.Depth;
            AssertNear(roadArea - notchW * notchD, colArea, 0.05f);
            Assert.True(north.MaxX <= conf.MinX + Tol, "扣角后北条止于底座西缘 x=43.09");
            Assert.False(main.Overlaps(conf), "扣角后南段不得压底座");
            Assert.False(north.Overlaps(conf), "扣角后北条不得压底座");
            Assert.True(main.MinZ >= conf.MaxZ - Tol, "南段从底座南缘 z=-5.43 起");

            // ③ 南沿球场与南界图面压边（冻结表 §3.4 注明重叠；不判违规，仅钉图面事实）
            CampusRect[] courts =
            {
                CampusLayout.SouthBasketball1.Bounds,
                CampusLayout.SouthBasketball2.Bounds,
                CampusLayout.SouthBasketball3.Bounds,
                CampusLayout.PickleballCourt.Bounds,
                CampusLayout.VolleyballCourt.Bounds,
            };
            foreach (CampusRect c in courts)
            {
                float wallZ = SouthWallZAt((c.MinX + c.MaxX) * 0.5f);
                Assert.True(c.MaxZ > wallZ, "冻结表注明南沿球场与南界折线重叠（图面压边）");
            }
        }

        // ── 3. 通道净宽按冻结表真值（U4 / U5） ────────────────────

        [Fact]
        public void Channels_MatchFrozenWidths_And3mGateOnlyAppliesToMainRoads()
        {
            CampusRoad longMen = CampusLayout.LongMenRoad;
            CampusRoad lanTian = CampusLayout.LanTianRoad;
            CampusRoad southWalk = CampusLayout.TeachingSouthWalk;
            CampusRoad jiChun = CampusLayout.JiChunRoad;
            CampusRoad fengTong = CampusLayout.FengTongRoad;

            // 主线车行通道：龙门路 3.11 m、蓝田路 3.11 m，均 ≥3 m 验收线（U4：Exempt=false）
            AssertNear(3.11f, longMen.Width);
            AssertNear(3.11f, lanTian.Width);
            Assert.True(longMen.Width >= 3f && lanTian.Width >= 3f, "龙门路/蓝田路须 ≥3 m");
            Assert.False(longMen.ExemptFrom3mGate);
            Assert.False(lanTian.ExemptFrom3mGate);

            // 走向 / 中心线 / 起止 / 长度
            Assert.Equal(RoadAxis.NorthSouth, longMen.Axis);
            AssertNear(46.98f, longMen.CenterLine);
            AssertNear(4.28f, longMen.Start);
            AssertNear(36.89f, longMen.End);
            AssertNear(32.61f, longMen.Length, 0.01f);

            Assert.Equal(RoadAxis.EastWest, lanTian.Axis);
            AssertNear(-4.46f, lanTian.CenterLine);
            AssertNear(-41.15f, lanTian.Start);
            AssertNear(45.42f, lanTian.End);
            AssertNear(86.57f, lanTian.Length, 0.01f);

            // 三栋教学楼南侧步道：按图 2.72 m（容差 ±0.05 m，U4 不套 ≥3 m）
            AssertNear(2.72f, southWalk.Width, 0.05f);
            Assert.True(southWalk.Width < 3f, "教学南步道按图为 2.72 m，不得被强行套 ≥3 m");
            Assert.True(southWalk.ExemptFrom3mGate, "U4：教学南步道豁免 ≥3 m 通用验收线");
            Assert.Equal(RoadAxis.EastWest, southWalk.Axis);
            AssertNear(6.02f, southWalk.CenterLine);
            AssertNear(-42.32f, southWalk.Start);
            AssertNear(33.78f, southWalk.End);
            AssertNear(76.10f, southWalk.Length, 0.01f);

            // 示意道路（U5）：继春路 4.08 / 风通路 5.44，不作 ≥3 m 校验
            AssertNear(4.08f, jiChun.Width);
            Assert.Equal(RoadAxis.EastWest, jiChun.Axis);
            AssertNear(-24.16f, jiChun.CenterLine);
            AssertNear(-50.66f, jiChun.Start);
            AssertNear(-16.89f, jiChun.End);
            Assert.True(jiChun.ExemptFrom3mGate);

            AssertNear(5.44f, fengTong.Width);
            Assert.Equal(RoadAxis.NorthSouth, fengTong.Axis);
            AssertNear(14.17f, fengTong.CenterLine);
            AssertNear(-23.87f, fengTong.Start);
            AssertNear(-5.62f, fengTong.End);
            Assert.True(fengTong.ExemptFrom3mGate);

            // 示意环线：只是折线参考（PolylineKind.Road），没有宽度字段，不做 ≥3 m 断言
            CampusPolyline ring = CampusLayout.GetPolyline(PolylineId.RingRoad);
            Assert.Equal(PolylineKind.Road, ring.Kind);
            Assert.True(ring.Points.Count >= 2);
            Assert.DoesNotContain(CampusLayout.Roads, r => r.Name.Contains("环线"));
        }

        [Fact]
        public void Gates_OpeningWidthEqualsWidth_AndOpeningIsClearOfBuildings()
        {
            CampusGate east = CampusLayout.EastGate;
            AssertNear(45.42f, east.MinX);
            AssertNear(50.66f, east.MaxX);
            AssertNear(5.24f, east.Width);
            AssertNear(east.MaxX - east.MinX, east.Width, 0.001f);
            AssertNear(36.89f, east.LineZ);
            AssertNear(48.04f, east.CenterX);
            AssertNear(36.89f, east.CenterZ);
            AssertNear((east.MinX + east.MaxX) * 0.5f, east.CenterX, 0.001f);
            Assert.True(east.Width >= 3f, "东门门洞净宽 5.24 m");

            CampusGate west = CampusLayout.WestGate;
            AssertNear(-78.03f, west.MinX);
            AssertNear(-74.73f, west.MaxX);
            AssertNear(3.30f, west.Width);
            AssertNear(west.MaxX - west.MinX, west.Width, 0.001f);
            AssertNear(35.72f, west.LineZ);
            AssertNear(-76.38f, west.CenterX);
            AssertNear(35.72f, west.CenterZ);
            Assert.True(west.Width >= 3f, "西门门洞净宽 3.30 m");

            // 门洞净宽 = 开口宽：开口带内不得有建筑占位
            foreach (CampusGate g in CampusLayout.Gates)
            {
                CampusRect opening = new(g.MinX, g.LineZ - 0.3f, g.MaxX, g.LineZ + 0.3f);
                foreach (CampusBuilding b in CampusLayout.Buildings)
                {
                    Assert.False(b.Bounds.Overlaps(opening), $"{g.Id} 门洞被 {b.Id} 压占");
                    if (b.SubRects == null) continue;
                    foreach (CampusRect sub in b.SubRects)
                        Assert.False(sub.Overlaps(opening), $"{g.Id} 门洞被 {b.Id} 子块压占");
                }
                Assert.True(CampusLayout.InsideView(g.CenterX, g.LineZ),
                    $"{g.Id} 开口中心应在取景内");
            }
            Assert.Equal(2, CampusLayout.Gates.Count);
        }

        [Fact]
        public void TeachingSouthWalk_AndLanTianRoad_TouchNeighborsWithinRoundingTolerance()
        {
            // P1-3 交接：教学南步道北缘 4.66 vs 鸿文楼南墙 4.67 是中心线±宽/2 的 1 cm 舍入差；
            // 蓝田路北缘 -6.015 vs 图书馆南门廊 -6.01 是 5 mm 舍入差 → 断言用 ≥0.02 m 容差。
            CampusRect walk = CampusLayout.TeachingSouthWalk.Bounds;
            AssertNear(2.72f, walk.Depth, 0.01f);
            AssertNear(6.02f, walk.CenterZ);
            AssertNear(4.66f, walk.MinZ, 0.005f);
            AssertNear(7.38f, walk.MaxZ, 0.005f);
            foreach (BuildingId id in new[] { BuildingId.TengWen, BuildingId.HongWen, BuildingId.HuiWen })
            {
                CampusBuilding b = CampusLayout.GetBuilding(id);
                float gap = walk.MinZ - b.MaxZ;
                Assert.True(gap >= -0.02f, $"{id} 南墙 z={b.MaxZ} 与步道北缘 z={walk.MinZ} 净距 {gap} 超 2 cm 容差");
            }
            Assert.True(walk.MaxZ <= CampusLayout.Track.MinZ + Tol,
                "教学南步道南缘不得越过田径场北外沿");

            CampusRect lt = CampusLayout.LanTianRoad.Bounds;
            AssertNear(-6.015f, lt.MinZ, 0.005f);
            AssertNear(-2.905f, lt.MaxZ, 0.005f);
            float libGap = CampusLayout.Library.MaxZ - lt.MinZ; // −6.01 − (−6.015) = +0.005
            Assert.True(MathF.Abs(libGap) <= 0.02f,
                $"图书馆南缘 {CampusLayout.Library.MaxZ} 与蓝田路北缘 {lt.MinZ} 的舍入差应 ≤2 cm（实 {libGap:F3}）");
            // 蓝田路南缘（−2.905）与桂花园北缘 MinZ（−2.91）同为 5 mm 舍入贴边
            AssertNear(-2.905f, CampusLayout.GuihuaYuan.MinZ, 0.01f);
        }

        // ── 4. 教学不压田径场 + 关键尺寸 ──────────────────────────

        [Fact]
        public void TeachingBuildings_DoNotOverlapTrack_SeparatedBySouthWalk()
        {
            CampusBuilding teng = CampusLayout.TengWen;
            CampusBuilding hong = CampusLayout.HongWen;
            CampusBuilding hui = CampusLayout.HuiWen;
            CampusArea track = CampusLayout.Track;

            // 三栋教学楼 z∈[0.36, 4.67]，田径场 z∈[7.38, 32.62]
            float teachMinZ = MathF.Min(teng.MinZ, MathF.Min(hong.MinZ, hui.MinZ));
            float teachMaxZ = MathF.Max(teng.MaxZ, MathF.Max(hong.MaxZ, hui.MaxZ));
            AssertNear(0.36f, teachMinZ);
            AssertNear(4.67f, teachMaxZ);
            AssertNear(7.38f, track.MinZ);
            AssertNear(32.62f, track.MaxZ);

            foreach (CampusBuilding b in new[] { teng, hong, hui })
            {
                Assert.False(b.Bounds.Overlaps(track.Bounds), $"{b.Id} 不得压田径场");
                Assert.True(b.MaxZ < track.MinZ, $"{b.Id} 应在田径场以北");
                Assert.True(b.MaxZ < CampusLayout.TeachingSouthWalk.Bounds.MaxZ);
                // 步道北缘 4.66：鸿文楼南墙 4.67（1 cm 舍入差）、腾文/汇文南墙 4.63（3 cm 图面边）→ 5 cm 容差
                Assert.True(CampusLayout.TeachingSouthWalk.Bounds.MinZ <= b.MaxZ + 0.05f,
                    "南侧步道应紧贴三栋教学楼南墙（≤5 cm：鸿文 1 cm 舍入差，腾文/汇文 3 cm）");
            }

            // 南侧步道夹在教学楼南墙与田径场北外沿之间，横向覆盖三栋
            CampusRect walk = CampusLayout.TeachingSouthWalk.Bounds;
            Assert.True(walk.MinZ >= teachMaxZ - 0.02f && walk.MaxZ <= track.MinZ + Tol);
            Assert.True(walk.MinX <= teng.MinX + 0.02f && walk.MaxX >= hui.MaxX - 0.02f,
                "教学南步道 x 范围应覆盖三栋教学楼");
        }

        [Fact]
        public void KeyFootprints_MatchFrozenDimensionsAndCenters()
        {
            // 田径场 76.87×25.23 @(0,20)
            CampusArea track = CampusLayout.Track;
            AssertNear(0f, track.CenterX);
            AssertNear(20f, track.CenterZ);
            AssertNear(76.87f, track.Width);
            AssertNear(25.23f, track.Depth);
            AssertRect(track.Bounds, -38.43f, 7.38f, 38.43f, 32.62f);

            // 服务大楼 14.75×12.03 @(64.64,−15.91)（L 形）
            CampusBuilding svc = CampusLayout.ServiceBuilding;
            AssertNear(64.64f, svc.CenterX);
            AssertNear(-15.91f, svc.CenterZ);
            AssertNear(14.75f, svc.Width);
            AssertNear(12.03f, svc.Depth);
            AssertRect(svc.Bounds, 57.26f, -21.93f, 72.02f, -9.89f);
            AssertRect(svc.SubRects![0], 57.26f, -21.93f, 72.02f, -16.10f);  // 上横条 14.75×5.82
            AssertRect(svc.SubRects[1], 57.26f, -16.10f, 64.25f, -9.89f);   // 西竖腿 6.99×6.21
            AssertNear(14.75f, svc.SubRects[0].Width, 0.01f);
            AssertNear(5.82f, svc.SubRects[0].Depth, 0.01f);
            AssertNear(6.99f, svc.SubRects[1].Width, 0.01f);
            AssertNear(6.21f, svc.SubRects[1].Depth, 0.01f);

            // 光明院 24.65×2.52 @(39.11,−34.45)
            CampusBuilding dorm = CampusLayout.GuangMing;
            AssertNear(39.11f, dorm.CenterX);
            AssertNear(-34.45f, dorm.CenterZ);
            AssertNear(24.65f, dorm.Width);
            AssertNear(2.52f, dorm.Depth);
            AssertRect(dorm.Bounds, 26.79f, -35.71f, 51.44f, -33.19f);

            // 图书馆 20.77×6.79 @(−30.77,−9.41)（L 形）
            CampusBuilding lib = CampusLayout.Library;
            AssertNear(-30.77f, lib.CenterX);
            AssertNear(-9.41f, lib.CenterZ);
            AssertNear(20.77f, lib.Width);
            AssertNear(6.79f, lib.Depth);
            AssertRect(lib.Bounds, -41.15f, -12.80f, -20.38f, -6.01f);
            AssertRect(lib.SubRects![0], -41.15f, -12.80f, -20.38f, -8.34f);  // 主条 20.77×4.46
            AssertRect(lib.SubRects[1], -26.78f, -8.34f, -20.38f, -6.01f);    // 南门廊 6.40×2.33
            AssertNear(20.77f, lib.SubRects[0].Width, 0.01f);
            AssertNear(4.46f, lib.SubRects[0].Depth, 0.01f);
            AssertNear(6.40f, lib.SubRects[1].Width, 0.01f);
            AssertNear(2.33f, lib.SubRects[1].Depth, 0.01f);
        }

        [Fact]
        public void ServiceBuildingP26_DerivedAnchorsAndWindowArrays()
        {
            // P2-6（2027-01-01）：派生锚点与 build_cant_p26.py / CampusSpike / 审计逐值一致。
            AssertRect(CampusLayout.ServiceFootprintRect, 57.265f, -21.925f, 72.015f, -9.895f);
            AssertNear(57.265f, CampusLayout.ServiceWestFaceX);
            AssertNear(72.015f, CampusLayout.ServiceEastFaceX);
            AssertNear(-21.925f, CampusLayout.ServiceNorthFaceZ);
            AssertNear(-9.895f, CampusLayout.ServiceSouthFaceZ);
            AssertNear(64.25f, CampusLayout.ServiceNotchX);
            AssertNear(-16.10f, CampusLayout.ServiceNotchZ);
            AssertNear(8.0f, CampusLayout.ServiceShellHeight);
            AssertNear(0.20f, CampusLayout.ServiceWallThickness);
            AssertNear(0.02f, CampusLayout.ServiceFloorTopY);
            AssertNear(9.36f, CampusLayout.ServiceCapTopY);

            AssertNear(59.14f, CampusLayout.ServiceDoorCenterX);
            AssertNear(-9.895f, CampusLayout.ServiceDoorCenterZ);
            AssertNear(59.14f, CampusLayout.ServiceDoorAnchorX);
            AssertNear(-9.395f, CampusLayout.ServiceDoorAnchorZ);
            AssertNear(62.24f, CampusLayout.ServiceDiningWindowX);
            AssertNear(-10.095f, CampusLayout.ServiceDiningWindowZ);
            AssertNear(90f, CampusLayout.ServiceDiningWindowYaw);
            AssertNear(57.065f, CampusLayout.ServiceBreakfastWindowX);
            AssertNear(-11.51f, CampusLayout.ServiceBreakfastWindowZ);
            AssertNear(57.465f, CampusLayout.ServiceLunchBoxX);
            AssertNear(-4.895f, CampusLayout.ServiceLunchBoxZ);
            AssertNear(64.64f, CampusLayout.TeachersOfficeCenterX);
            AssertNear(-25.725f, CampusLayout.TeachersOfficeCenterZ);
            AssertNear(44.64f, CampusLayout.TeachersOfficeOffsetX);
            AssertNear(1.775f, CampusLayout.TeachersOfficeOffsetZ);
            AssertNear(60.74f, CampusLayout.CanteenBenchX);
            AssertNear(-7.91f, CampusLayout.CanteenBenchZ);
            AssertNear(66.04f, CampusLayout.CanteenTrashCanX);
            AssertNear(-8.51f, CampusLayout.CanteenTrashCanZ);

            var w18 = CampusLayout.ServiceWindowsW18();
            var w16 = CampusLayout.ServiceWindowsW16();
            Assert.Equal(CampusLayout.ServiceWindowCountW18, w18.Length);
            Assert.Equal(CampusLayout.ServiceWindowCountW16, w16.Length);
            Assert.Equal(CampusLayout.ServiceWindowCountTotal, w18.Length + w16.Length);
            Assert.Equal(20, w18.Select(w => (w.X, w.Y, w.Z, w.Yaw)).Distinct().Count());
            Assert.Equal(2, w16.Select(w => (w.X, w.Y, w.Z, w.Yaw)).Distinct().Count());
            Assert.All(w18, w => Assert.True(w.Y == CampusLayout.ServiceWindowRowY1 || w.Y == CampusLayout.ServiceWindowRowY2));
            Assert.All(w16, w => AssertNear(CampusLayout.ServiceWindowRowY2, w.Y));
            Assert.Equal(4, w18.Count(w => w.Yaw == -90f && w.X == CampusLayout.ServiceWestFaceX));
            Assert.Equal(6, w18.Count(w => w.Yaw == 180f && w.Z == CampusLayout.ServiceNorthFaceZ));
            Assert.Equal(2, w18.Count(w => w.Yaw == 90f && w.X == CampusLayout.ServiceEastFaceX));
            Assert.Equal(4, w18.Count(w => w.Yaw == 0f && w.Z == CampusLayout.ServiceNotchZ));
            Assert.Equal(4, w18.Count(w => w.Yaw == 90f && w.X == CampusLayout.ServiceNotchX));
        }

        [Fact]
        public void LibraryP27_DerivedAnchorsAndWindowArrays()
        {
            // P2-7（2027-01-01）：图书馆按冻结 L 形 20.77×6.79 @(−30.77,−9.41) 重导的派生锚点
            //（与 art/src/lib/build_lib_p27.py / CampusSpike.BuildLibrary* / 审计逐值一致）。
            AssertRect(CampusLayout.LibraryFootprintRect, -41.155f, -12.805f, -20.385f, -6.015f);
            AssertNear(-41.155f, CampusLayout.LibraryWestFaceX);
            AssertNear(-20.385f, CampusLayout.LibraryEastFaceX);
            AssertNear(-12.805f, CampusLayout.LibraryNorthFaceZ);
            AssertNear(-6.015f, CampusLayout.LibrarySouthFaceZ);
            AssertNear(9.0f, CampusLayout.LibraryShellHeight);
            AssertNear(0.20f, CampusLayout.LibraryWallThickness);
            AssertNear(0.6f, CampusLayout.LibraryFloorTopY);
            AssertNear(10.81f, CampusLayout.LibraryCapTopY);
            AssertNear(3.225f, CampusLayout.LibrarySlab1BottomY);
            AssertNear(3.375f, CampusLayout.LibrarySlab1TopY);

            // 主条 20.77×4.46 + 南门廊台阶 6.40×2.33（东段）
            AssertNear(-3.395f, CampusLayout.LibraryLocalMainMinZ);
            AssertNear(1.065f, CampusLayout.LibraryLocalMainMaxZ);
            AssertNear(3.395f, CampusLayout.LibraryLocalPorchMaxZ);
            AssertNear(3.985f, CampusLayout.LibraryLocalPorchMinX);
            AssertNear(10.385f, CampusLayout.LibraryLocalPorchMaxX);
            AssertNear(-8.345f, CampusLayout.LibraryMainBarSouthZ);
            AssertRect(CampusLayout.LibraryPorchRect, -26.785f, -8.345f, -20.385f, -6.015f);
            // 主条净空 20.37×4.06
            AssertRect(CampusLayout.LibraryInteriorRect, -40.955f, -12.605f, -20.585f, -8.545f);
            AssertNear(20.37f, CampusLayout.LibraryInteriorRect.Width, 0.01f);
            AssertNear(4.06f, CampusLayout.LibraryInteriorRect.Depth, 0.01f);

            // 正门：门廊中线 x=7.185 → 世界 −23.585，洞 3.2 宽（x −25.185..−21.985）
            AssertNear(7.185f, CampusLayout.LibraryDoorLocalX);
            AssertNear(-23.585f, CampusLayout.LibraryDoorCenterX);
            AssertNear(-25.185f, CampusLayout.LibraryDoorHoleMinX);
            AssertNear(-21.985f, CampusLayout.LibraryDoorHoleMaxX);
            AssertNear(3.2f, CampusLayout.LibraryDoorWidth);
            AssertNear(3.7f, CampusLayout.LibraryDoorHeight);

            // 台阶坡道：run 1.695 / rise 0.6 → 长 1.798、坡角 19.50°
            AssertNear(1.695f, CampusLayout.LibraryPorchRampRun);
            AssertNear(0.6f, CampusLayout.LibraryPorchRampRise);
            AssertNear(1.798f, CampusLayout.LibraryPorchRampLength, 0.002f);
            AssertNear(19.50f, CampusLayout.LibraryPorchRampAngleDeg, 0.02f);
            AssertNear(0.635f, CampusLayout.LibraryPorchLandingDepth);

            // 匾 / 招牌：节点局部 (7.185, 8.955) yaw90；Label3D 局部 z 3.465
            AssertNear(7.185f, CampusLayout.LibraryPlaqueNodeX);
            AssertNear(8.955f, CampusLayout.LibraryPlaqueNodeZ);
            AssertNear(3.465f, CampusLayout.LibraryPlaqueLabelZ, 0.002f);
            AssertNear(7.4f, CampusLayout.LibraryPlaqueY);

            // 窗阵：南 6 + 北 6 = 12 樘（洞底 y=4.2，窗心 x=−8.15…8.15）
            var wins = CampusLayout.LibraryWindows();
            Assert.Equal(CampusLayout.LibraryWindowCount, wins.Length);
            Assert.Equal(12, wins.Select(w => (w.X, w.Y, w.Z, w.Yaw)).Distinct().Count());
            Assert.Equal(6, wins.Count(w => w.Yaw == 0f && MathF.Abs(w.Z - (-8.445f)) < 0.002f));
            Assert.Equal(6, wins.Count(w => w.Yaw == 180f && MathF.Abs(w.Z - (-12.705f)) < 0.002f));
            Assert.All(wins, w => AssertNear(4.2f, w.Y));
            Assert.Equal(6, CampusLayout.LibraryWindowLocalXs.Length);
            AssertNear(3.26f, CampusLayout.LibraryWindowLocalXs[1] - CampusLayout.LibraryWindowLocalXs[0], 0.01f);
            AssertNear(3.26f, CampusLayout.LibraryWindowLocalXs[5] - CampusLayout.LibraryWindowLocalXs[4], 0.01f);

            // 室内家具落位（局部）：全部在主条净空内且不越墙
            float[] allX = { CampusLayout.LibraryCounterX, CampusLayout.LibraryShelfCornerX };
            Assert.All(CampusLayout.LibraryShelfDoubleXs, x => Assert.InRange(x, -10.185f, 10.185f));
            Assert.All(CampusLayout.LibraryTableXs, x => Assert.InRange(x, -10.185f, 10.185f));
            Assert.All(CampusLayout.LibraryPendantXs, x => Assert.InRange(x, -10.185f, 10.185f));
            Assert.All(allX, x => Assert.InRange(x, -10.185f, 10.185f));
            Assert.InRange(CampusLayout.LibraryShelfDoubleZ, -3.195f, 0.865f);
            Assert.InRange(CampusLayout.LibraryTableZ, -3.195f, 0.865f);
            Assert.InRange(CampusLayout.LibraryCounterZ, -3.195f, 0.865f);
        }

        // ── 5. 主线连通：东门 → 龙门路 → 校友广场 → 蓝田路 → 图书馆 ──

        [Fact]
        public void MainLine_EastGate_LongMen_Plaza_LanTian_Library_IsContinuousAndClear()
        {
            CampusGate east = CampusLayout.EastGate;
            CampusRect road = CampusLayout.LongMenRoad.Bounds;
            CampusRect plaza = CampusLayout.AlumniPlaza.Bounds;
            CampusRect lt = CampusLayout.LanTianRoad.Bounds;
            CampusRect lib = CampusLayout.Library.Bounds;
            CampusRect approach = new(lib.MinX, lib.MaxZ, lib.MaxX, lib.MaxZ + 1.2f); // 图书馆南门前 1.2 m

            // ① 东门开口中心 (48.04, 36.89) 落在龙门路带内；龙门路南端止于门线
            Assert.True(road.Contains(east.CenterX, east.LineZ),
                "东门开口中心应落在龙门路带南端");
            Assert.Equal(RoadAxis.NorthSouth, CampusLayout.LongMenRoad.Axis);
            Assert.True(east.OpeningContainsX(CampusLayout.LongMenRoad.CenterLine),
                "龙门路中心线 x=46.98 应落在东门开口 [45.42,50.66] 内");
            AssertNear(east.LineZ, CampusLayout.LongMenRoad.End, 0.01f);

            // ② 龙门路北端接校友广场（东缘贴龙门路西缘，5 mm 舍入差 ≤0.02 m）
            Assert.True(TouchesOrOverlaps(road, plaza),
                $"龙门路带 x[{road.MinX},{road.MaxX}] z[{road.MinZ},{road.MaxZ}] 应接校友广场 " +
                $"x[{plaza.MinX},{plaza.MaxX}] z[{plaza.MinZ},{plaza.MaxZ}]");
            AssertNear(45.42f, plaza.MaxX);
            AssertNear(45.425f, road.MinX, 0.005f);
            Assert.True(CampusLayout.LongMenRoad.Start >= plaza.MinZ && CampusLayout.LongMenRoad.Start <= plaza.MaxZ,
                "龙门路北端 z=4.28 应落在校友广场 z 范围内");

            // ③ 校友广场西接蓝田路带（z 向有 0.195 m 重叠带）
            Assert.True(plaza.Overlaps(lt), "校友广场应与蓝田路带相接/重叠");

            // ④ 蓝田路西端 = 图书馆西墙 x=-41.15；北缘贴图书馆南门廊（5 mm 舍入差）
            AssertNear(lib.MinX, CampusLayout.LanTianRoad.Start, 0.01f);
            Assert.True(TouchesOrOverlaps(lt, approach, 0.02f),
                "蓝田路带应与图书馆南门前通道带相接");
            Assert.True(TouchesOrOverlaps(approach, lib, 0.02f),
                "图书馆南门前通道带应贴图书馆南缘");

            // ⑤ 整条主线走廊无任何建筑体积压占
            AssertCorridorFreeOfBuildings(road, "龙门路带");
            AssertCorridorFreeOfBuildings(plaza, "校友广场");
            CampusRect ltInner = new(lt.MinX + 0.02f, lt.MinZ + 0.02f, lt.MaxX - 0.02f, lt.MaxZ - 0.02f);
            AssertCorridorFreeOfBuildings(ltInner, "蓝田路带（内缩 0.02 m 避 5 mm 舍入边）");
            AssertCorridorFreeOfBuildings(approach, "图书馆南门前通道带");
            // 东门开口带内同样无建筑
            AssertCorridorFreeOfBuildings(
                new CampusRect(east.MinX, east.LineZ - 0.75f, east.MaxX, east.LineZ + 0.75f), "东门开口带");
        }

        // ── 6. MapRules 地标 == CampusLayout ───────────────────────

        [Fact]
        public void MapRules_ViewAndLandmarks_EqualCampusLayout()
        {
            // 取景 == x[−112,76]、z[−58,44]
            AssertNear(-112f, MapRules.WorldMinX);
            AssertNear(76f, MapRules.WorldMaxX);
            AssertNear(-58f, MapRules.WorldMinZ);
            AssertNear(44f, MapRules.WorldMaxZ);
            AssertNear(CampusLayout.ViewXMin, MapRules.WorldMinX);
            AssertNear(CampusLayout.ViewXMax, MapRules.WorldMaxX);
            AssertNear(CampusLayout.ViewZMin, MapRules.WorldMinZ);
            AssertNear(CampusLayout.ViewZMax, MapRules.WorldMaxZ);

            // 龙门路（旧 Road* 名）
            AssertNear(CampusLayout.LongMenRoad.Bounds.MinX, MapRules.RoadX);
            AssertNear(CampusLayout.LongMenRoad.Bounds.MinZ, MapRules.RoadZ);
            AssertNear(CampusLayout.LongMenRoad.Width, MapRules.RoadWidth);
            AssertNear(CampusLayout.LongMenRoad.Length, MapRules.RoadDepth);

            // 东门（旧 Gate* 名）
            AssertNear(CampusLayout.EastGate.MinX, MapRules.GateX);
            AssertNear(CampusLayout.EastGate.LineZ, MapRules.GateZ);
            AssertNear(CampusLayout.EastGate.Width, MapRules.GateWidth);
            AssertNear(CampusLayout.EastGateMarkerDepth, MapRules.GateDepth);

            // 两方池塘（旧 Lake* 名）
            AssertNear(CampusLayout.Ponds.CenterX, MapRules.LakeCenterX);
            AssertNear(CampusLayout.Ponds.CenterZ, MapRules.LakeCenterZ);
            AssertNear(MathF.Min(CampusLayout.Ponds.Width, CampusLayout.Ponds.Depth) * 0.5f,
                MapRules.LakeRadius);

            // 田径场
            AssertNear(CampusLayout.Track.MinX, MapRules.TrackX);
            AssertNear(CampusLayout.Track.MinZ, MapRules.TrackZ);
            AssertNear(CampusLayout.Track.Width, MapRules.TrackWidth);
            AssertNear(CampusLayout.Track.Depth, MapRules.TrackDepth);

            // 三栋教学楼：Teaching1=汇文楼、Teaching2=鸿文楼、Teaching3=腾文楼
            AssertNear(CampusLayout.HuiWen.MinX, MapRules.Teaching1X);
            AssertNear(CampusLayout.HuiWen.MinZ, MapRules.Teaching1Z);
            AssertNear(CampusLayout.HuiWen.Width, MapRules.Teaching1Width);
            AssertNear(CampusLayout.HuiWen.Depth, MapRules.Teaching1Depth);
            AssertNear(CampusLayout.HongWen.MinX, MapRules.Teaching2X);
            AssertNear(CampusLayout.HongWen.MinZ, MapRules.Teaching2Z);
            AssertNear(CampusLayout.HongWen.Width, MapRules.Teaching2Width);
            AssertNear(CampusLayout.HongWen.Depth, MapRules.Teaching2Depth);
            AssertNear(CampusLayout.TengWen.MinX, MapRules.Teaching3X);
            AssertNear(CampusLayout.TengWen.MinZ, MapRules.Teaching3Z);
            AssertNear(CampusLayout.TengWen.Width, MapRules.Teaching3Width);
            AssertNear(CampusLayout.TengWen.Depth, MapRules.Teaching3Depth);

            // 光明院（旧 Dorm* 名）
            AssertNear(CampusLayout.GuangMing.MinX, MapRules.DormX);
            AssertNear(CampusLayout.GuangMing.MinZ, MapRules.DormZ);
            AssertNear(CampusLayout.GuangMing.Width, MapRules.DormWidth);
            AssertNear(CampusLayout.GuangMing.Depth, MapRules.DormDepth);

            // 服务大楼（旧 Canteen* 名）
            AssertNear(CampusLayout.ServiceBuilding.MinX, MapRules.CanteenX);
            AssertNear(CampusLayout.ServiceBuilding.MinZ, MapRules.CanteenZ);
            AssertNear(CampusLayout.ServiceBuilding.Width, MapRules.CanteenWidth);
            AssertNear(CampusLayout.ServiceBuilding.Depth, MapRules.CanteenDepth);

            // 图书馆
            AssertNear(CampusLayout.Library.MinX, MapRules.LibraryX);
            AssertNear(CampusLayout.Library.MinZ, MapRules.LibraryZ);
            AssertNear(CampusLayout.Library.Width, MapRules.LibraryWidth);
            AssertNear(CampusLayout.Library.Depth, MapRules.LibraryDepth);

            // 非机动车棚（旧 Parking* 名，旧停车场已废除）
            AssertNear(CampusLayout.BikeShed.MinX, MapRules.ParkingX);
            AssertNear(CampusLayout.BikeShed.MinZ, MapRules.ParkingZ);
            AssertNear(CampusLayout.BikeShed.Width, MapRules.ParkingWidth);
            AssertNear(CampusLayout.BikeShed.Depth, MapRules.ParkingDepth);

            // [派生·非冻结] GuardRoom*：图上无传达室，属语义锚（非冻结坐标）；P2-1 随东门迁至
            // CampusLayout.Gatehouse*（开口东侧内侧、地图门楼图标点旁），公开名保留、旧值作废。
            AssertNear(CampusLayout.GatehouseMinX, MapRules.GuardRoomX);
            AssertNear(CampusLayout.GatehouseMinZ, MapRules.GuardRoomZ);
            AssertNear(CampusLayout.GatehouseWidth, MapRules.GuardRoomWidth);
            AssertNear(CampusLayout.GatehouseDepth, MapRules.GuardRoomDepth);
            Assert.True(MapRules.GuardRoomX > MapRules.GateX + MapRules.GateWidth - Tol,
                "传达室已迁至东门开口东侧（旧占位 10,-4.5 作废）");

            // [过渡·示意] TrackInnerInset 仅 MapPanel 画内框，不冻结
            Assert.True(MapRules.TrackInnerInsetX * 2f < MapRules.TrackWidth);
            Assert.True(MapRules.TrackInnerInsetZ * 2f < MapRules.TrackDepth);
        }

        // ── 6b. P2-1 东门附属派生锚点（非冻结语义锚） ─────────────

        [Fact]
        public void GatehouseAnchors_AreDerivedEastGateSide_ClearOfOpeningRoadPlaza()
        {
            CampusGate east = CampusLayout.EastGate;
            CampusRect gb = CampusLayout.GatehouseBounds;
            CampusRect cb = CampusLayout.GatehouseCounterBounds;
            CampusRect openingStrip = new(east.MinX, east.LineZ - 1.5f, east.MaxX, east.LineZ + 1.5f);

            // 体量沿用旧 4×3×2.6 m（图上无传达室，属语义锚，非冻结坐标）
            AssertNear(4f, CampusLayout.GatehouseWidth);
            AssertNear(3f, CampusLayout.GatehouseDepth);
            AssertNear(2.6f, CampusLayout.GatehouseHeight);
            AssertRect(gb, 51.10f, 32.50f, 55.10f, 35.50f);
            AssertNear(53.10f, CampusLayout.GatehouseCenterX);
            AssertNear(34.00f, CampusLayout.GatehouseCenterZ);

            // 由 EastGate* 派生：开口东缘外、门线内侧、参考门楼图标点 (52.60,34.07) 一带
            Assert.True(gb.MinX > east.MaxX, "传达室须在开口 x[45.42,50.66] 之外");
            Assert.True(gb.MaxZ < east.LineZ, "传达室须在门线 z=36.89 内侧");
            Assert.True(gb.Contains(CampusLayout.EastGateIcon.X, CampusLayout.EastGateIcon.Z),
                "传达室应位于地图门楼图标点 (52.60, 34.07) 一带");
            Assert.True(east.CenterX - CampusLayout.EastGateArchClearHalfWidth <= east.MinX + Tol
                        && east.CenterX + CampusLayout.EastGateArchClearHalfWidth >= east.MaxX - Tol,
                "门楼石柱净开口（±3.74）须包住冻结开口 5.24 m，柱脚不侵入开口净宽");

            // 不压开口带 / 龙门路带 / 校友广场
            Assert.False(gb.Overlaps(openingStrip), "传达室不得压东门开口");
            Assert.False(gb.Overlaps(CampusLayout.LongMenRoad.Bounds), "传达室不得压龙门路带");
            Assert.False(gb.Overlaps(CampusLayout.AlumniPlaza.Bounds), "传达室不得压校友广场");

            // 柜台在传达室内（沿用旧相对位移 0,0.45,-1.2），同样不压开口/路带/广场
            AssertRect(cb, 51.50f, 32.55f, 54.70f, 33.05f);
            Assert.True(cb.MinX >= gb.MinX && cb.MaxX <= gb.MaxX && cb.MinZ >= gb.MinZ && cb.MaxZ <= gb.MaxZ,
                "柜台须位于传达室体量内");
            Assert.False(cb.Overlaps(openingStrip) || cb.Overlaps(CampusLayout.LongMenRoad.Bounds)
                         || cb.Overlaps(CampusLayout.AlumniPlaza.Bounds), "柜台不得压开口/龙门路/校友广场");

            // 家书（窗台）/ 包裹柱（北墙外）随传达室迁到新址、在北侧室外，不在旧蓝田路走廊内
            CampusRect lanTian = CampusLayout.LanTianRoad.Bounds;
            foreach ((float x, float z, string what) in new[]
                     {
                         (CampusLayout.GatehouseLetterX, CampusLayout.GatehouseLetterZ, "家书"),
                         (CampusLayout.GatehouseParcelX, CampusLayout.GatehouseParcelZ, "包裹柱"),
                     })
            {
                Assert.False(gb.Contains(x, z), $"{what} 应在传达室外（窗台/北墙外）");
                Assert.True(z < gb.MinZ && z > gb.MinZ - 1.5f, $"{what} 应在传达室北侧近旁");
                Assert.False(lanTian.Contains(x, z), $"{what} 不得仍在蓝田路走廊（旧位已空）");
                Assert.False(openingStrip.Contains(x, z), $"{what} 不得落在东门开口带上");
            }

            // 东门组派生锚点：门柱/铁栅/地坪/局部地坪补丁都不侵入开口净宽
            Assert.True(CampusLayout.SouthGatePostLX + 0.55f <= east.MinX + Tol, "矮门柱柱帽不得侵入开口净宽");
            Assert.True(CampusLayout.SouthGatePostRX - 0.40f > east.MaxX, "右柱碰撞盒不得侵入开口净宽");
            Assert.True(CampusLayout.SouthGateNamePylonX - 1.01f > east.MaxX, "名碑（含柱座）须在开口东侧之外");
            Assert.True(CampusLayout.SouthGateIronX + 1.275f < east.MinX, "铁栅须在开口西侧之外");
            Assert.True(CampusLayout.EastGateCenterX - CampusLayout.EastGateArchHalfWidth < east.MinX
                        && CampusLayout.EastGateCenterX + CampusLayout.EastGateArchHalfWidth > east.MaxX,
                "门楼视觉外沿须包住冻结开口");
            AssertNear(east.LineZ + 9f, CampusLayout.EastGateApronCenterZ);
            AssertNear(east.LineZ + 98f, CampusLayout.EastGateOuterGroundCenterZ);
            Assert.True(CampusLayout.EastGateApronY + 0.14f <= Tol, "门外地坪顶面不得高于 Ground_Collider 顶面 0.00");

            // 门前局部地坪补丁：接旧 Ground 视觉上界 z=35 → 门线 36.89，覆盖开口全宽，顶面 0.00
            CampusRect patch = CampusLayout.GateGroundPatchBounds;
            AssertRect(patch, 34.04f, 35.00f, 62.04f, 36.89f);
            AssertNear(0f, CampusLayout.GateGroundPatchTopY);
            Assert.True(patch.MinX < east.MinX && patch.MaxX > east.MaxX, "补丁须横向覆盖东门开口");
            Assert.True(patch.MaxZ >= east.LineZ - Tol, "补丁须覆盖到门线");
            Assert.True(patch.MinZ >= 35f - Tol, "补丁不得与旧 Ground 视觉（z≤35）重叠产生 z-fighting");
        }

        // ── 7. §2.4 六条相对关系逐条断言 ──────────────────────────

        [Fact]
        public void Relation1_EastGate_LeadsNorthViaLongMen_ToPlaza_ThenWestViaLanTian_ToLibrary()
        {
            CampusGate east = CampusLayout.EastGate;
            CampusRoad longMen = CampusLayout.LongMenRoad;
            CampusArea plaza = CampusLayout.AlumniPlaza;
            CampusRoad lanTian = CampusLayout.LanTianRoad;
            CampusBuilding lib = CampusLayout.Library;

            // 东门在校园东南角（最东、最南的校门），开口中心 (48.04, 36.89)
            Assert.True(east.CenterX > CampusLayout.WestGate.CenterX);
            Assert.True(east.CenterX > CampusLayout.ViewCenterX && east.CenterZ > 30f, "东门应在东南角");
            AssertNear(48.04f, east.CenterX);
            AssertNear(36.89f, east.CenterZ);

            // 龙门路沿东门开口内正北延伸，北端 z=4.28 抵校友广场
            Assert.Equal(RoadAxis.NorthSouth, longMen.Axis);
            Assert.True(east.OpeningContainsX(longMen.CenterLine));
            AssertNear(east.LineZ, longMen.End, 0.01f);
            Assert.True(longMen.Start < longMen.End, "龙门路自北向南：Start=4.28 < End=36.89");
            Assert.True(MathF.Abs(plaza.Bounds.MaxX - longMen.Bounds.MinX) <= 0.02f,
                "校友广场东缘贴龙门路西缘");

            // 校友广场在龙门路西侧、东门正北（z 小 36.20 m）
            Assert.True(plaza.CenterX < east.CenterX && plaza.CenterZ < east.CenterZ);
            AssertNear(40.08f, plaza.CenterX);
            AssertNear(0.69f, plaza.CenterZ);
            AssertNear(36.20f, east.CenterZ - plaza.CenterZ, 0.05f);

            // 广场西接蓝田路（东西向）直抵图书馆西墙
            Assert.Equal(RoadAxis.EastWest, lanTian.Axis);
            Assert.True(plaza.Bounds.Overlaps(lanTian.Bounds), "广场与蓝田路带相接");
            AssertNear(-41.15f, lanTian.Start);
            AssertNear(lib.MinX, lanTian.Start, 0.01f);
            AssertNear(45.42f, lanTian.End);
            AssertNear(longMen.Bounds.MinX, lanTian.End, 0.01f);
            Assert.True(lib.CenterZ < lanTian.CenterLine, "图书馆在蓝田路北");
            Assert.True(lanTian.Bounds.MinZ <= lib.MaxZ + 0.02f, "蓝田路北缘贴图书馆南门廊");
        }

        [Fact]
        public void Relation2_ThreeTeachings_WestToEast_TengHongHui_FaceTrack_WithSouthWalk()
        {
            CampusBuilding teng = CampusLayout.TengWen;
            CampusBuilding hong = CampusLayout.HongWen;
            CampusBuilding hui = CampusLayout.HuiWen;
            CampusArea track = CampusLayout.Track;

            // 自西向东：腾文楼 → 鸿文楼 → 汇文楼（中心 x 递增、z 同排）
            Assert.True(teng.CenterX < hong.CenterX && hong.CenterX < hui.CenterX,
                "三栋教学楼应自西向东排成 腾文→鸿文→汇文");
            AssertNear(-30.30f, teng.CenterX);
            AssertNear(-4.37f, hong.CenterX);
            AssertNear(21.68f, hui.CenterX);
            AssertNear(2.51f, teng.CenterZ);
            AssertNear(2.51f, hong.CenterZ);
            AssertNear(2.51f, hui.CenterZ);
            Assert.True(teng.MaxX < hong.MinX && hong.MaxX < hui.MinX, "三栋楼互不贴叠（间距 1.7–1.8 m）");

            // 面朝田径场（田径场在三栋楼正南 +z 方向，南侧步道紧邻田径场北外沿）
            Assert.True(track.CenterZ > hong.CenterZ, "田径场应在教学楼南侧（面朝田径场）");
            AssertNear(7.38f, track.MinZ);
            CampusRect walk = CampusLayout.TeachingSouthWalk.Bounds;
            AssertNear(6.02f, CampusLayout.TeachingSouthWalk.CenterLine);
            AssertNear(2.72f, CampusLayout.TeachingSouthWalk.Width, 0.05f);
            Assert.True(walk.MaxZ <= track.MinZ + Tol && walk.MinZ < walk.MaxZ);
            Assert.True(walk.MinX <= teng.MinX && walk.MaxX >= hui.MaxX,
                "教学南步道覆盖三栋教学楼东西全长");
        }

        [Fact]
        public void Relation3_LibraryNorthOfLanTian_WestOfHouDe_HouDeNorthTaoli_LibraryNorthPonds()
        {
            CampusBuilding lib = CampusLayout.Library;
            CampusBuilding houDe = CampusLayout.HouDe;
            CampusArea taoli = CampusLayout.TaoliYuan;
            CampusArea ponds = CampusLayout.Ponds;
            CampusRoad lanTian = CampusLayout.LanTianRoad;

            // 图书馆在蓝田路北、厚德楼西
            Assert.True(lib.MaxZ <= lanTian.CenterLine + 0.01f && lib.CenterZ < lanTian.CenterLine,
                "图书馆在蓝田路北（z 更小）");
            Assert.True(lib.CenterX < houDe.CenterX && lib.MaxX < houDe.MinX,
                "图书馆在厚德楼西侧且不重叠");
            AssertNear(-30.77f, lib.CenterX);
            AssertNear(-4.56f, houDe.CenterX);
            AssertNear(26.21f, houDe.CenterX - lib.CenterX, 0.05f);
            Assert.True(houDe.MaxZ < lanTian.CenterLine, "厚德楼也在蓝田路北");

            // 厚德楼北为桃李园
            Assert.True(taoli.MaxZ < houDe.MinZ, "桃李园在厚德楼北（taoli.MaxZ < houDe.MinZ）");
            AssertNear(0.97f, houDe.MinZ - taoli.MaxZ, 0.05f);
            Assert.True(MathF.Abs(taoli.CenterX - houDe.CenterX) <= 2f, "桃李园与厚德楼中心 x 对齐偏差 1.45 m");

            // 图书馆北为池塘
            Assert.True(ponds.MaxZ < lib.MinZ, "两方池塘在图书馆北（ponds.MaxZ < library.MinZ）");
            AssertNear(0.59f, lib.MinZ - ponds.MaxZ, 0.05f);
            AssertNear(lib.MinX, ponds.MinX, 0.01f); // 西缘对齐偏差 0
        }

        [Fact]
        public void Relation4_GuangMingNortheast_HongZhuanNorthwest_SeparatedNotSideBySide()
        {
            CampusBuilding gm = CampusLayout.GuangMing;
            CampusBuilding hz1 = CampusLayout.HongZhuan1;
            CampusBuilding hz2 = CampusLayout.HongZhuan2;

            // 光明院（女生宿舍）在东北
            Assert.True(gm.CenterX > 0f && gm.CenterZ < 0f);
            AssertNear(39.11f, gm.CenterX);
            AssertNear(-34.45f, gm.CenterZ);

            // 红专院 1/2（男生公寓）在西北
            foreach (CampusBuilding hz in new[] { hz1, hz2 })
            {
                Assert.True(hz.CenterX < 0f && hz.CenterZ < 0f);
                Assert.True(hz.MaxX < gm.MinX - 50f,
                    $"红专院 {hz.Id} 与光明院应东西分居（间距 >50 m）");
            }
            AssertNear(-64.74f, hz1.CenterX);
            AssertNear(-63.96f, hz2.CenterX);

            // 分居、不并排：东西向分离 103.07 m，x 范围不相交
            float separation = gm.CenterX - hz2.CenterX;
            AssertNear(103.07f, separation, 0.05f);
            Assert.True(gm.MinX > hz2.MaxX, "两者 x 范围不重叠（分居东西，不并排）");
            Assert.True(gm.MinX > hz1.MaxX);
            // 均位于飞凤山脚线以南
            foreach (CampusBuilding b in new[] { gm, hz1, hz2 })
                Assert.True(b.MinZ > HillZAt(b.CenterX), $"{b.Id} 应在山脚线以南");
        }

        [Fact]
        public void Relation5_ServiceBuilding_AtEastEdge_SoutheastOfGuangMing_GateAndRoadToItsSouthwest()
        {
            CampusBuilding svc = CampusLayout.ServiceBuilding;
            CampusBuilding gm = CampusLayout.GuangMing;
            CampusGate east = CampusLayout.EastGate;
            CampusRoad longMen = CampusLayout.LongMenRoad;
            CampusArea plaza = CampusLayout.AlumniPlaza;

            // 服务大楼在校园东缘：东墙 x=72.02 = 东界折线 x=72.02 = 实测图幅东缘
            AssertNear(72.02f, svc.MaxX);
            AssertNear(72.02f, CampusLayout.MapExtent.MaxX, 0.01f);
            Assert.True(CampusLayout.EastWall.Points.All(p => MathF.Abs(p.X - 72.02f) <= 0.01f),
                "东界折线应沿 x=72.02");
            Assert.True(svc.CenterX > CampusLayout.ViewCenterX, "服务大楼在东半区");

            // 服务大楼在光明院东南（东偏 25.53 m、南偏 18.54 m）
            Assert.True(svc.CenterX > gm.CenterX && svc.CenterZ > gm.CenterZ,
                "服务大楼应在光明院东南侧（x 更大、z 更大）");
            AssertNear(25.53f, svc.CenterX - gm.CenterX, 0.05f);
            AssertNear(18.54f, svc.CenterZ - gm.CenterZ, 0.05f);

            // 东门与龙门路在服务大楼西南侧：东门 x 更小（西）、z 更大（南）
            Assert.True(east.CenterX < svc.MinX && east.CenterZ > svc.MaxZ,
                "东门应在服务大楼西南侧");
            Assert.True(longMen.CenterLine < svc.MinX, "龙门路在服务大楼西侧");
            Assert.True(longMen.Start > svc.MaxZ, "龙门路整体在服务大楼南侧");
            Assert.True(svc.CenterZ < east.CenterZ);

            // 龙门路通到校友广场（广场亦在服务大楼西南方向）
            AssertNear(east.LineZ, longMen.End, 0.01f);
            Assert.True(plaza.CenterX < svc.CenterX && plaza.CenterZ > svc.CenterZ,
                "校友广场同样位于服务大楼西南侧");
        }

        [Fact]
        public void Relation6_SouthwestSportsCluster_WestGateOnSouthWall_NorthHillFootBoundary()
        {
            // 西南角为体育 / 实验组团：敏行/智华/体育馆/报告厅/五人制/西篮球 ×2 全部在西南（x<-45、z>0）
            var southwest = new (string Name, float X, float Z, float MinX, float MaxX)[]
            {
                ("敏行楼", CampusLayout.MinXing.CenterX, CampusLayout.MinXing.CenterZ, CampusLayout.MinXing.MinX, CampusLayout.MinXing.MaxX),
                ("智华楼", CampusLayout.ZhiHua.CenterX, CampusLayout.ZhiHua.CenterZ, CampusLayout.ZhiHua.MinX, CampusLayout.ZhiHua.MaxX),
                ("体育馆", CampusLayout.Gymnasium.CenterX, CampusLayout.Gymnasium.CenterZ, CampusLayout.Gymnasium.MinX, CampusLayout.Gymnasium.MaxX),
                ("报告厅", CampusLayout.LectureHall.CenterX, CampusLayout.LectureHall.CenterZ, CampusLayout.LectureHall.MinX, CampusLayout.LectureHall.MaxX),
                ("五人制足球场", CampusLayout.FutsalCourt.CenterX, CampusLayout.FutsalCourt.CenterZ, CampusLayout.FutsalCourt.MinX, CampusLayout.FutsalCourt.MaxX),
                ("西侧篮球场1", CampusLayout.WestBasketball1.CenterX, CampusLayout.WestBasketball1.CenterZ, CampusLayout.WestBasketball1.MinX, CampusLayout.WestBasketball1.MaxX),
                ("西侧篮球场2", CampusLayout.WestBasketball2.CenterX, CampusLayout.WestBasketball2.CenterZ, CampusLayout.WestBasketball2.MinX, CampusLayout.WestBasketball2.MaxX),
            };
            foreach ((string name, float x, float z, float minX, float maxX) in southwest)
            {
                Assert.True(x < -45f && z > 0f, $"{name} 应在西南角（x<-45, z>0），实 ({x},{z})");
                Assert.True(minX >= CampusLayout.GroundXMin && maxX <= 0f);
            }
            Assert.True(CampusLayout.MinXing.MaxZ < CampusLayout.ZhiHua.MinZ, "敏行楼在智华楼北侧，不重叠");

            // 西门在西南角南墙：开口 x[-78.03,-74.73]、门线 z=35.72 落在南界折线上
            CampusGate west = CampusLayout.WestGate;
            Assert.True(west.CenterX < -60f && west.LineZ > 30f, "西门应在西南角南墙");
            AssertNear(-76.38f, west.CenterX);
            AssertNear(35.72f, west.LineZ);
            AssertNear(SouthWallZAt(west.CenterX), west.LineZ, 0.6f);
            Assert.True(west.MinX >= CampusLayout.SouthWall.Points[0].X
                        && west.MaxX <= CampusLayout.SouthWall.Points[2].X,
                "西门开口位于南界折线西段（西南斜墙）");

            // 北侧整面为飞凤山脚线：11 点折线横贯全校园（x 自 -102.10 增至 74.54，z 越来越北）
            IReadOnlyList<CampusPoint> hill = CampusLayout.HillFoot.Points;
            Assert.Equal(11, hill.Count);
            AssertNear(-102.10f, hill[0].X);
            AssertNear(-35.13f, hill[0].Z);
            AssertNear(74.54f, hill[hill.Count - 1].X);
            AssertNear(-54.93f, hill[hill.Count - 1].Z);
            for (int i = 1; i < hill.Count; i++)
            {
                Assert.True(hill[i].X > hill[i - 1].X, "山脚线 x 应自西向东递增");
                Assert.True(hill[i].Z < hill[i - 1].Z, "山脚线 z 应自西向东越降越北（斜线）");
            }
            Assert.Equal(PolylineKind.Boundary, CampusLayout.HillFoot.Kind);
            // 所有场地都在山脚线以南（线北为飞凤山背景带，不可达）
            foreach (CampusArea a in CampusLayout.Areas)
                Assert.True(a.MinZ > HillZAt(a.CenterX), $"{a.Id} 应在山脚线以南");
        }

        // ── 8. 图上新增要素（U5）有真源记录 ──────────────────────

        [Fact]
        public void AddedMapElements_AreRecordedInCampusLayout()
        {
            // ① 东北水体 + 栈桥
            CampusArea water = CampusLayout.GetArea(AreaId.NortheastWater);
            Assert.Equal(CampusAreaKind.Water, water.Kind);
            AssertNear(41.83f, water.CenterX);
            AssertNear(-20.47f, water.CenterZ);
            AssertNear(29.70f, water.Width);
            AssertNear(21.16f, water.Depth);
            AssertRect(water.Bounds, 26.98f, -31.05f, 56.68f, -9.89f);
            CampusPolyline bridge = CampusLayout.Bridge;
            Assert.Equal(PolylineKind.Site, bridge.Kind);
            Assert.Equal(4, bridge.Points.Count);
            Assert.True(water.Contains(bridge.Points[0].X, bridge.Points[0].Z));
            Assert.True(water.Contains(bridge.Points[bridge.Points.Count - 1].X, bridge.Points[bridge.Points.Count - 1].Z));

            // ② 匹克球场 13.20×6.02 @(6.60,37.96)
            CampusArea pickle = CampusLayout.PickleballCourt;
            AssertNear(6.60f, pickle.CenterX);
            AssertNear(37.96f, pickle.CenterZ);
            AssertNear(13.20f, pickle.Width);
            AssertNear(6.02f, pickle.Depth);
            AssertRect(pickle.Bounds, 0.00f, 34.95f, 13.20f, 40.96f);

            // ③ 南沿篮球场 3 块（计划草案写 ×2，以图为准）
            CampusArea[] bball =
            {
                CampusLayout.SouthBasketball1, CampusLayout.SouthBasketball2, CampusLayout.SouthBasketball3,
            };
            Assert.Equal(3, bball.Length);
            Assert.Equal(3, CampusLayout.Areas.Count(a =>
                a.Id == AreaId.SouthBasketball1 || a.Id == AreaId.SouthBasketball2 || a.Id == AreaId.SouthBasketball3));
            AssertNear(-21.64f, bball[0].CenterX);
            AssertNear(-13.59f, bball[1].CenterX);
            AssertNear(-5.82f, bball[2].CenterX);
            foreach (CampusArea c in bball)
            {
                AssertNear(37.96f, c.CenterZ);
                AssertNear(35.33f, c.MinZ);
                AssertNear(40.58f, c.MaxZ);
            }
            AssertNear(6.02f, bball[0].Width);
            AssertNear(5.82f, bball[1].Width);
            AssertNear(5.82f, bball[2].Width);
            AssertNear(5.24f, bball[0].Depth);

            // ④ 锦绣亭 (25.82, −8.15) 点位
            CampusLandmark pavilion = CampusLayout.GetLandmark(LandmarkId.JinxiuPavilion);
            AssertNear(25.82f, pavilion.X);
            AssertNear(-8.15f, pavilion.Z);
            Assert.Contains(CampusLayout.Points, p => p.Id == LandmarkId.JinxiuPavilion);

            // ⑤ 继春路 / 风通路（示意道路，不作 ≥3 m 校验）
            CampusRoad jiChun = CampusLayout.JiChunRoad;
            Assert.Equal(RoadAxis.EastWest, jiChun.Axis);
            AssertNear(-24.16f, jiChun.CenterLine);
            AssertNear(4.08f, jiChun.Width);
            AssertNear(-50.66f, jiChun.Start);
            AssertNear(-16.89f, jiChun.End);
            Assert.True(jiChun.ExemptFrom3mGate);

            CampusRoad fengTong = CampusLayout.FengTongRoad;
            Assert.Equal(RoadAxis.NorthSouth, fengTong.Axis);
            AssertNear(14.17f, fengTong.CenterLine);
            AssertNear(5.44f, fengTong.Width);
            AssertNear(-23.87f, fengTong.Start);
            AssertNear(-5.62f, fengTong.End);
            Assert.True(fengTong.ExemptFrom3mGate);
            Assert.Contains("风通路", fengTong.Name);

            // 图上没有的旧要素不得混入真源（§3.5）
            Assert.DoesNotContain(CampusLayout.Areas, a => a.Name.Contains("未名湖") || a.Name.Contains("停车场"));
            Assert.DoesNotContain(CampusLayout.Buildings, b => b.Name.Contains("春晖") || b.Name.Contains("2026"));
            Assert.DoesNotContain(CampusLayout.Buildings, b => b.Name.Contains("停车场"));
        }

        // ── 9. 早操路程：宿舍 → 田径场 ≤30 s ──────────────────────

        [Fact]
        public void MorningExercise_DormToTrack_IsReachableWithin30Seconds()
        {
            // 既有早操换算口径：CampusSpike.cs「宿舍门→操场 72m 步行 18s」= 4.0 m/s（旧 WalkSpeed）
            const float LegacyMorningWalkSpeed = 4.0f;
            // 现产 FirstPersonController.SprintSpeed 默认值（玩家实际跨区奔跑速）
            const float CurrentSprintSpeed = 3.2f;

            CampusBuilding dorm = CampusLayout.GuangMing;
            CampusArea track = CampusLayout.Track;
            float distance = MathF.Sqrt(
                (dorm.CenterX - track.CenterX) * (dorm.CenterX - track.CenterX)
                + (dorm.CenterZ - track.CenterZ) * (dorm.CenterZ - track.CenterZ));
            AssertNear(67.04f, distance, 0.05f);

            float legacySeconds = distance / LegacyMorningWalkSpeed; // 16.76 s（旧 72 m/18 s 同口径）
            float sprintSeconds = distance / CurrentSprintSpeed;     // 20.95 s
            Assert.True(legacySeconds <= 30f,
                $"按既有早操步行口径 {LegacyMorningWalkSpeed} m/s：{distance:F2} m 需 {legacySeconds:F2} s，应 ≤30 s");
            Assert.True(sprintSeconds <= 30f,
                $"按现产奔跑速度 {CurrentSprintSpeed} m/s：{distance:F2} m 需 {sprintSeconds:F2} s，应 ≤30 s");
        }

        // ── 10. P2-2 三栋教学楼：冻结落位 + 薄壳派生锚点（与 build_teach_compact_p22.py 对账）──

        [Fact]
        public void P22_Teaching_CompactShellAnchors_StayInsideFrozenAabb_AndKeepOrderAndWalkway()
        {
            CampusBuilding[] blds = { CampusLayout.TengWen, CampusLayout.HongWen, CampusLayout.HuiWen };
            foreach (CampusBuilding b in blds)
            {
                CampusRect body = CampusLayout.TeachingBodyBounds(b);
                // 视觉主体内缩于冻结 AABB（薄壳 3.5–3.6m，不是旧 12m 进深）
                Assert.True(body.MinX >= b.MinX + 0.12f && body.MaxX <= b.MaxX - 0.12f);
                Assert.True(body.MinZ >= b.MinZ + 0.15f && body.MaxZ <= b.MaxZ - 0.54f);
                Assert.True(body.Depth > 3.4f && body.Depth < 3.7f);
                // 雨棚/门廊饰件外沿仍收在冻结 AABB 内
                Assert.True(body.MaxZ + 0.54f <= b.MaxZ - 0.009f, $"{b.Name} 雨棚/屋面不得越冻结 maxZ");
                Assert.True(CampusLayout.TeachPorchColumnZ(b) + 0.36f <= b.MaxZ - 0.009f,
                    $"{b.Name} 门廊柱础不得越冻结 maxZ");
                Assert.True(CampusLayout.TeachPorchRoofCenterZ(b) + 0.325f <= b.MaxZ - 0.009f,
                    $"{b.Name} 门廊顶板不得越冻结 maxZ");
                // 山墙窗列在新深度内均匀分布
                float[] sideZ = CampusLayout.TeachingSideWindowZCenters(b);
                float sideW = CampusLayout.IsTb23(b)
                    ? CampusLayout.TeachTbSideWindowWidth : CampusLayout.TeachMainSideWindowWidth;
                Assert.True(sideZ.Length == (CampusLayout.IsTb23(b) ? 2 : 4));
                Assert.True(sideZ[0] - sideW * 0.5f >= body.MinZ + 0.20f - 0.001f);
                Assert.True(sideZ[^1] + sideW * 0.5f <= body.MaxZ - 0.20f + 0.001f);
            }

            // 主楼冻结窗阵：南 9×5-1(门)=44 + 东西山墙各 4×5=40 → 84 樘（AUD-707 不变）
            int mainSouth = CampusLayout.TeachMainSouthWindowOffsets.Length
                            * CampusLayout.TeachMainWindowRowsY.Length - 1;
            int mainSide = CampusLayout.TeachingSideWindowZCenters(CampusLayout.HuiWen).Length
                           * CampusLayout.TeachMainWindowRowsY.Length * 2;
            Assert.Equal(84, mainSouth + mainSide);
            int hongWins = CampusLayout.TeachHongSouthWindowOffsets.Length * CampusLayout.TeachTbWindowRowsY.Length
                           + CampusLayout.TeachingSideWindowZCenters(CampusLayout.HongWen).Length
                           * CampusLayout.TeachTbWindowRowsY.Length * 2;
            int tengWins = CampusLayout.TeachTengSouthWindowOffsets.Length * CampusLayout.TeachTbWindowRowsY.Length
                           + CampusLayout.TeachingSideWindowZCenters(CampusLayout.TengWen).Length
                           * CampusLayout.TeachTbWindowRowsY.Length * 2;
            Assert.Equal(24, hongWins);
            Assert.Equal(32, tengWins);

            // 主楼 6 件外壳 pivot = 新 GLB 烘焙 pivot（build_teach_compact_p22.py P22_PIVOT 逐值）
            AssertNear(3.9675f, CampusLayout.TeachShellSouthPivot(CampusLayout.HuiWen).Z, 0.001f);
            AssertNear(33.404f, CampusLayout.TeachShellEastPivot(CampusLayout.HuiWen).X, 0.001f);
            AssertNear(9.956f, CampusLayout.TeachShellWestPivot(CampusLayout.HuiWen).X, 0.001f);
            AssertNear(0.700f, CampusLayout.TeachShellNorthPivot(CampusLayout.HuiWen).Z, 0.001f);
            AssertNear(2.315f, CampusLayout.TeachSlabEdgesPivot(CampusLayout.HuiWen).Z, 0.001f);
            AssertNear(2.5425f, CampusLayout.TeachCanopyPivot(CampusLayout.HuiWen).Z, 0.001f);

            // 自西向东腾→鸿→汇、窄缝 1.72/1.84、南步道 2.72m、不压田径场 7.38
            CampusBuilding teng = CampusLayout.TengWen, hong = CampusLayout.HongWen, hui = CampusLayout.HuiWen;
            AssertNear(1.72f, hong.MinX - teng.MaxX, 0.02f);
            AssertNear(1.84f, hui.MinX - hong.MaxX, 0.02f);
            AssertNear(2.72f, CampusLayout.TeachingSouthWalk.Bounds.Depth, 0.01f);
            Assert.True(hui.MaxZ < CampusLayout.Track.MinZ && hong.MaxZ < CampusLayout.Track.MinZ
                        && teng.MaxZ < CampusLayout.Track.MinZ);

            // 门前路径：南止 7.36 < 田径场 7.38，且不压到三栋立面
            float pathMinZ = CampusLayout.TeachPathCenterZ - CampusLayout.TeachPathDepth * 0.5f;
            float pathMaxZ = CampusLayout.TeachPathCenterZ + CampusLayout.TeachPathDepth * 0.5f;
            AssertNear(4.36f, pathMinZ, 0.01f);
            Assert.True(pathMaxZ < CampusLayout.Track.MinZ - 0.015f);
            Assert.True(CampusLayout.TeachTb3PathScaleX > 0.77f && CampusLayout.TeachTb3PathScaleX < 0.78f);
        }

        // ── 11. P2-3 三栋教学楼 1F 室内：净空 / 门厅 / 教室锚点 / 走廊体积 / 门卫偏置 ──
        //     （与 art/src/teach/build_teach_interior_p23.py 导出的室内件尺寸逐值对账）

        [Fact]
        public void P23_TeachingInterior_DerivedAnchors_FitInsideShellBody_AndMatchInteriorAssets()
        {
            // 三栋 1F 净空 = 薄壳视觉主体内缩一个墙厚 0.30，且在冻结 AABB 内
            foreach (CampusBuilding b in new[] { CampusLayout.HuiWen, CampusLayout.HongWen, CampusLayout.TengWen })
            {
                CampusRect body = CampusLayout.TeachingBodyBounds(b);
                CampusRect inner = CampusLayout.TeachInteriorRect(b);
                AssertNear(0.30f, inner.MinX - body.MinX, 1e-3f);
                AssertNear(0.30f, body.MaxX - inner.MaxX, 1e-3f);
                AssertNear(0.30f, inner.MinZ - body.MinZ, 1e-3f);
                AssertNear(0.30f, body.MaxZ - inner.MaxZ, 1e-3f);
                Assert.True(inner.MinX > b.MinX && inner.MaxX < b.MaxX && inner.MinZ > b.MinZ && inner.MaxZ < b.MaxZ);
                Assert.True(inner.Depth > 2.9f && inner.Depth < 3.01f);
            }

            // 汇文楼 1F 净空 23.14×2.93：x[10.11,33.25] z[0.85,3.78]；锚点 (21.68,2.315)
            CampusRect hui = CampusLayout.TeachInteriorRect(CampusLayout.HuiWen);
            AssertNear(23.14f, hui.Width, 0.001f);
            AssertNear(2.93f, hui.Depth, 0.001f);
            AssertNear(10.11f, hui.MinX, 0.001f);
            AssertNear(33.25f, hui.MaxX, 0.001f);
            AssertNear(0.85f, hui.MinZ, 0.001f);
            AssertNear(3.78f, hui.MaxZ, 0.001f);
            AssertNear(21.68f, CampusLayout.TeachClassroomAnchor.X, 0.001f);
            AssertNear(2.315f, CampusLayout.TeachClassroomAnchor.Z, 0.001f);
            Assert.Equal(2.85f, CampusLayout.TeachInteriorCeilingBottomY);
            Assert.Equal(3.10f, CampusLayout.TeachInteriorCeilingTopY);
            Assert.Equal(0.01f, CampusLayout.TeachFloorSlabTopY);
            Assert.Equal(0.10f, CampusLayout.TeachFloorSlabThickness);

            // 鸿文 23.56×3.00 / 腾文 23.14×2.93
            AssertNear(23.56f, CampusLayout.TeachInteriorRect(CampusLayout.HongWen).Width, 0.001f);
            AssertNear(3.00f, CampusLayout.TeachInteriorRect(CampusLayout.HongWen).Depth, 0.001f);
            AssertNear(23.14f, CampusLayout.TeachInteriorRect(CampusLayout.TengWen).Width, 0.001f);
            AssertNear(2.93f, CampusLayout.TeachInteriorRect(CampusLayout.TengWen).Depth, 0.001f);

            // 汇文楼 1F 门厅：净 2.0×0.9 x[20.68,22.68] z[2.88,3.78]；外廓 x[20.48,22.88] z[2.68,3.78]
            CampusRect hallIn = CampusLayout.TeachHallInnerRect;
            CampusRect hallOut = CampusLayout.TeachHallOuterRect;
            AssertNear(2.0f, hallIn.Width, 0.001f);
            AssertNear(0.9f, hallIn.Depth, 0.001f);
            AssertNear(20.68f, hallIn.MinX, 0.001f);
            AssertNear(22.68f, hallIn.MaxX, 0.001f);
            AssertNear(2.88f, hallIn.MinZ, 0.001f);
            AssertNear(3.78f, hallIn.MaxZ, 0.001f);
            AssertNear(20.48f, hallOut.MinX, 0.001f);
            AssertNear(22.88f, hallOut.MaxX, 0.001f);
            AssertNear(2.68f, hallOut.MinZ, 0.001f);
            AssertNear(21.68f, CampusLayout.TeachHallCenter.X, 0.001f);
            AssertNear(3.33f, CampusLayout.TeachHallCenter.Z, 0.001f);
            AssertNear(2.78f, CampusLayout.TeachClassroomDoorZ, 0.001f);
            Assert.Equal(2.62f, CampusLayout.TeachHallSoffitBottomY);
            Assert.True(CampusLayout.TeachHallSoffitBottomY + CampusLayout.TeachHallSoffitThickness
                        < CampusLayout.TeachInteriorCeilingBottomY);
            AssertNear(hui.MaxZ, hallIn.MaxZ, 0.001f);   // 门厅贴净空南缘

            // 教室两跨真窗洞 = 南立面 1F 窗阵最西两跨（偏移 −10.6 / −8.0 → x 11.08 / 13.68），且在净空内
            float[] wins = CampusLayout.TeachClassroomWindowCenters();
            Assert.Equal(2, wins.Length);
            AssertNear(11.08f, wins[0], 0.001f);
            AssertNear(13.68f, wins[1], 0.001f);
            foreach (float off in CampusLayout.TeachClassroomWindowOffsets)
                Assert.Contains(off, CampusLayout.TeachMainSouthWindowOffsets);
            Assert.Equal(1.9f, CampusLayout.TeachWindowWidth);
            Assert.Equal(1.6f, CampusLayout.TeachClassroomWindowSillY);
            Assert.Equal(CampusLayout.TeachWindowHeight, CampusLayout.TeachClassroomWindowHeight);
            Assert.True(wins[0] - CampusLayout.TeachWindowWidth * 0.5f >= hui.MinX - 0.001f);
            Assert.True(wins[1] + CampusLayout.TeachWindowWidth * 0.5f <= hui.MaxX + 0.001f);

            // 锚点：门内侧 (21.68,2.66) 在净空内；外门 (21.68,5.15) 在冻结 AABB 外、教学南步道内
            CampusPoint doorIn = CampusLayout.TeachClassroomDoorInner;
            AssertNear(21.68f, doorIn.X, 0.001f);
            AssertNear(2.66f, doorIn.Z, 0.001f);
            Assert.True(hui.Contains(doorIn.X, doorIn.Z));
            AssertNear(5.15f, CampusLayout.TeachClassroomEntrance.Z, 0.001f);
            Assert.False(CampusLayout.HuiWen.Bounds.Contains(
                CampusLayout.TeachClassroomEntrance.X, CampusLayout.TeachClassroomEntrance.Z));
            Assert.True(CampusLayout.TeachingSouthWalk.Bounds.Contains(
                CampusLayout.TeachClassroomEntrance.X, CampusLayout.TeachClassroomEntrance.Z));

            // 走廊语义体型：汇文脊线 2.4×1.83（x[20.48,22.88] z[0.85,2.68]）；鸿文 23.16×2.4；腾文 22.74×2.4
            CampusRect spine = CampusLayout.TeachHuiWenSpineRect;
            AssertNear(2.4f, spine.Width, 0.001f);
            AssertNear(1.83f, spine.Depth, 0.001f);
            AssertNear(20.48f, spine.MinX, 0.001f);
            AssertNear(22.88f, spine.MaxX, 0.001f);
            AssertNear(0.85f, spine.MinZ, 0.001f);
            AssertNear(2.68f, spine.MaxZ, 0.001f);
            Assert.True(spine.MinZ >= hui.MinZ && spine.MaxZ <= hui.MaxZ);
            Assert.True(spine.MaxZ <= hallIn.MinZ);   // 1F 走廊体积不压 1F 门厅净空
            CampusRect hongCor = CampusLayout.TeachCorridorRect(CampusLayout.HongWen);
            CampusRect tengCor = CampusLayout.TeachCorridorRect(CampusLayout.TengWen);
            AssertNear(23.16f, hongCor.Width, 0.001f);
            AssertNear(2.4f, hongCor.Depth, 0.001f);
            AssertNear(22.74f, tengCor.Width, 0.001f);
            AssertNear(2.4f, tengCor.Depth, 0.001f);
            AssertNear(-4.37f, hongCor.CenterX, 0.001f);
            AssertNear(-30.30f, tengCor.CenterX, 0.001f);
            foreach ((CampusRect cor, CampusBuilding b) in new[]
                     { (hongCor, CampusLayout.HongWen), (tengCor, CampusLayout.TengWen) })
            {
                CampusRect inner = CampusLayout.TeachInteriorRect(b);
                Assert.True(cor.MinX >= inner.MinX && cor.MaxX <= inner.MaxX
                            && cor.MinZ >= inner.MinZ && cor.MaxZ <= inner.MaxZ);
            }

            // 门卫偏置：groundY 相对楼面 +0.85（1F 0.85 / 2F 3.95）
            Assert.Equal(0.85f, CampusLayout.TeachGuardGroundOffset);
        }

        [Fact]
        public void P24_Dorm_CompactShell_FourFloors_Stairs_Corridor_Windows_MatchFrozenAabb()
        {
            // 冻结新址：中心 (39.11,-34.45)、24.65×12×2.52（4 层，12m 沿用 D7；旧 20×12×12 作废）
            CampusBuilding gm = CampusLayout.GuangMing;
            AssertNear(39.11f, gm.CenterX);
            AssertNear(-34.45f, gm.CenterZ);
            AssertNear(24.65f, gm.Width);
            AssertNear(2.52f, gm.Depth);
            CampusRect fp = CampusLayout.DormFootprintRect;
            AssertRect(fp, 26.785f, -35.71f, 51.435f, -33.19f, 0.001f);
            Assert.Equal(12f, CampusLayout.DormShellHeight);
            Assert.Equal(0.30f, CampusLayout.DormShellWallThickness);
            Assert.Equal(3.0f, CampusLayout.DormFloorHeight);
            Assert.Equal(1.20f, CampusLayout.DormDoorWidth);
            Assert.Equal(2.40f, CampusLayout.DormDoorHeight);

            // 净空 = 冻结内缩墙厚 0.30 → 24.05×1.92 x[27.085,51.135] z[-35.41,-33.49]
            CampusRect inner = CampusLayout.DormInteriorRect;
            AssertNear(24.05f, inner.Width, 0.001f);
            AssertNear(1.92f, inner.Depth, 0.001f);
            AssertNear(0.30f, inner.MinX - fp.MinX, 0.001f);
            AssertNear(0.30f, fp.MaxX - inner.MaxX, 0.001f);
            AssertNear(0.30f, inner.MinZ - fp.MinZ, 0.001f);
            AssertNear(0.30f, fp.MaxZ - inner.MaxZ, 0.001f);
            Assert.True(inner.Depth > 1.9f && inner.Depth < 1.95f);   // 薄壳：旧 11.4 净深不再存在

            // 外墙面（主墙板内缩 δ=0.08）：南 -33.27 / 北 -35.63 / 西 26.865 / 东 51.355
            Assert.Equal(0.08f, CampusLayout.DormFacadeInset);
            AssertNear(-33.27f, CampusLayout.DormSouthFaceZ, 0.001f);
            AssertNear(-35.63f, CampusLayout.DormNorthFaceZ, 0.001f);
            AssertNear(26.865f, CampusLayout.DormWestFaceX, 0.001f);
            AssertNear(51.355f, CampusLayout.DormEastFaceX, 0.001f);
            Assert.True(CampusLayout.DormSouthFaceZ < fp.MaxZ && CampusLayout.DormWestFaceX > fp.MinX
                        && CampusLayout.DormEastFaceX < fp.MaxX && CampusLayout.DormNorthFaceZ > fp.MinZ);

            // 四层标高：1F 板顶 0.01 厚 0.10；2F/3F/4F 板顶 3.0/6.0/9.0 厚 0.20；4F 净高 12-9=3.0
            Assert.Equal(0.01f, CampusLayout.DormFloorSlabTopY);
            Assert.Equal(0.10f, CampusLayout.DormFloorSlabThickness);
            Assert.Equal(0.20f, CampusLayout.DormUpperSlabThickness);
            Assert.Equal(3.0f, CampusLayout.DormFloor2TopY);
            Assert.Equal(6.0f, CampusLayout.DormFloor3TopY);
            Assert.Equal(9.0f, CampusLayout.DormFloor4TopY);
            Assert.True(CampusLayout.DormFloor4TopY + 3.0f <= CampusLayout.DormShellHeight + 0.001f);

            // 楼梯井（P2-4R 方案 A 应急梯宽 1.10）3.08×1.10：x[30.385,33.465] z[-35.41,-34.31]（贴北内墙），
            // 11 级 run0.28 rise0.25 → 第 11 级顶 2.75；坡度 <45°；南侧通长走道 z[-34.31,-33.49] 宽 0.82。
            Assert.Equal(0.28f, CampusLayout.DormStairRun);
            Assert.Equal(0.25f, CampusLayout.DormStairRise);
            Assert.Equal(1.10f, CampusLayout.DormStairWidth);
            Assert.Equal(11, CampusLayout.DormStairStepCount);
            Assert.Equal(3.08f, CampusLayout.DormStairWellWidth);
            Assert.Equal(1.10f, CampusLayout.DormStairWellDepth);
            Assert.Equal(0.72f, CampusLayout.DormStairPlatformWidth);
            Assert.Equal(0.30f, CampusLayout.DormStairRampLead);
            AssertNear(30.385f, CampusLayout.DormStairWellMinX, 0.001f);
            AssertNear(33.465f, CampusLayout.DormStairWellMaxX, 0.001f);
            AssertNear(-34.86f, CampusLayout.DormStairCenterZ, 0.001f);
            AssertNear(-35.41f, CampusLayout.DormStairWellMinZ, 0.001f);
            AssertNear(-34.31f, CampusLayout.DormStairWellMaxZ, 0.001f);
            AssertNear(34.185f, CampusLayout.DormStairPlatformMaxX, 0.001f);
            AssertNear(-34.31f, CampusLayout.DormSouthStripMinZ, 0.001f);
            AssertNear(-33.49f, CampusLayout.DormSouthStripMaxZ, 0.001f);
            AssertNear(0.82f, CampusLayout.DormSouthStripWidth, 0.001f);
            AssertNear(-33.90f, CampusLayout.DormSouthStripCenterZ, 0.001f);
            CampusRect wb = CampusLayout.DormWestBlockRect;
            AssertNear(3.30f, wb.Width, 0.001f);
            AssertNear(1.92f, wb.Depth, 0.001f);
            AssertNear(inner.MinZ, wb.MinZ, 0.001f);
            AssertNear(inner.MaxZ, wb.MaxZ, 0.001f);
            AssertNear(CampusLayout.DormStairStepCount * CampusLayout.DormStairRun, CampusLayout.DormStairWellWidth, 0.001f);
            AssertNear(2.75f, CampusLayout.DormStairStepCount * CampusLayout.DormStairRise, 0.001f);
            AssertNear(0.25f, CampusLayout.DormFloor2TopY - CampusLayout.DormStairStepCount * CampusLayout.DormStairRise, 0.001f);
            // 井口 + 平台 + 走廊沿长轴拼满净空：3.08 + 0.72 + 16.95 = 20.75 → 30.385..51.135
            AssertNear(16.95f, CampusLayout.DormCorridorLength, 0.001f);
            AssertNear(42.66f, CampusLayout.DormCorridorCenterX, 0.001f);
            AssertNear(inner.MaxX, CampusLayout.DormStairPlatformMaxX + CampusLayout.DormCorridorLength, 0.001f);
            AssertNear(inner.MinX, CampusLayout.DormStairWellMinX - CampusLayout.DormStairEndMargin, 0.001f);
            float rampDx = CampusLayout.DormStairWellWidth + CampusLayout.DormStairRampLead;   // 3.38（30.085→33.465）
            float slopeDeg = MathF.Atan2(CampusLayout.DormFloorHeight, rampDx) * 180f / MathF.PI;
            Assert.True(slopeDeg > 40f && slopeDeg < 45f, $"ramp slope {slopeDeg}");
            AssertNear(41.59f, slopeDeg, 0.05f);
            float rampLen = MathF.Sqrt(rampDx * rampDx
                                       + CampusLayout.DormFloorHeight * CampusLayout.DormFloorHeight);
            Assert.True(rampLen > 4.4f && rampLen < 4.6f);
            AssertNear(CampusLayout.DormStairWellMinX - CampusLayout.DormStairRampLead, 30.085f, 0.001f);
            // 栏板沿踏步段（与 2F 同坡度），井口在净空内（北缘贴净空北内墙）
            Assert.Equal(0.25f, CampusLayout.DormStairRailHeight0);
            Assert.Equal(3.0f, CampusLayout.DormStairRailHeight1);
            Assert.True(CampusLayout.DormStairWellMinX > inner.MinX && CampusLayout.DormStairWellMaxX < inner.MaxX);
            AssertNear(inner.MinZ, CampusLayout.DormStairWellMinZ, 0.001f);
            Assert.True(CampusLayout.DormStairWellMaxZ < inner.MaxZ);

            // 走廊灯：2F/3F/4F 四盏（lay 0=2F 5.66 / 3F 8.66 / 4F 11.66），x=42.66±0.31×16.95=37.405/47.915 ⊂ 走廊段 x[34.185,51.135]
            AssertNear(5.2545f, CampusLayout.DormCorridorBulbOffset, 0.0005f);
            Assert.Equal(5.66f, CampusLayout.DormFloor2BulbY);
            Assert.Equal(5.66f, CampusLayout.DormCorridorBulbY(3));
            Assert.Equal(8.66f, CampusLayout.DormCorridorBulbY(6));
            Assert.Equal(11.66f, CampusLayout.DormCorridorBulbY(9));
            Assert.True(CampusLayout.DormCorridorBulbY(9) < CampusLayout.DormShellHeight);
            foreach (float bx in new[] { CampusLayout.DormCorridorCenterX - CampusLayout.DormCorridorBulbOffset,
                                         CampusLayout.DormCorridorCenterX + CampusLayout.DormCorridorBulbOffset })
            {
                Assert.True(bx > CampusLayout.DormStairPlatformMaxX && bx < inner.MaxX);
                AssertNear(-34.45f, inner.CenterZ, 0.001f);
                AssertNear(-34.45f, CampusLayout.GuangMing.CenterZ, 0.001f);
            }

            // 窗阵：南北长边各 4 跨×2 排 + 东西山墙各 1 跨×2 排 = 20 樘；长边洞 1.94×2.04、山墙洞 1.80×2.04
            Assert.Equal(2, CampusLayout.DormWindowRowY.Length);
            Assert.Equal(4, CampusLayout.DormWindowOffsetsX.Length);
            Assert.Equal(2.3f, CampusLayout.DormWindowRowY[0]);
            Assert.Equal(6.4f, CampusLayout.DormWindowRowY[1]);
            Assert.Equal(1.94f, CampusLayout.DormWindowHoleWidth);
            Assert.Equal(2.04f, CampusLayout.DormWindowHoleHeight);
            Assert.Equal(1.80f, CampusLayout.DormGableWindowHoleWidth);
            Assert.Equal(0.20f, CampusLayout.DormWindowModuleInset);
            int holes = CampusLayout.DormWindowRowY.Length * (CampusLayout.DormWindowOffsetsX.Length * 2 + 2);
            Assert.Equal(20, holes);
            foreach (float wy in CampusLayout.DormWindowRowY)
            {
                Assert.True(wy - CampusLayout.DormWindowHoleHeight * 0.5f > 0.01f
                            && wy + CampusLayout.DormWindowHoleHeight * 0.5f < CampusLayout.DormShellHeight);
            }
            float[] winX = new float[4];
            for (int i = 0; i < 4; i++)
            {
                winX[i] = gm.CenterX + CampusLayout.DormWindowOffsetsX[i];
                Assert.True(winX[i] - CampusLayout.DormWindowHoleWidth * 0.5f > inner.MinX
                            && winX[i] + CampusLayout.DormWindowHoleWidth * 0.5f < inner.MaxX);
            }
            // 长边 4 跨对称于中心；1F 南排让正中门洞 (38.51..39.71)：最近两跨边距 ≥ 0.5m
            AssertNear(gm.CenterX * 2f, winX[0] + winX[3], 0.001f);
            AssertNear(gm.CenterX * 2f, winX[1] + winX[2], 0.001f);
            float doorL = gm.CenterX - CampusLayout.DormDoorWidth * 0.5f, doorR = gm.CenterX + CampusLayout.DormDoorWidth * 0.5f;
            Assert.True(winX[1] + CampusLayout.DormWindowHoleWidth * 0.5f < doorL - 0.5f);
            Assert.True(winX[2] - CampusLayout.DormWindowHoleWidth * 0.5f > doorR + 0.5f);
            // 山墙窗：z 居中 -34.45，洞宽 1.80 ⊂ 净深 1.92
            Assert.True(CampusLayout.DormGableWindowHoleWidth < inner.Depth - 0.05f);

            // 窗光覆盖片在南墙皮外侧（墙面 -33.27 与净空南缘 -33.49 之间）：z=-33.3575，对齐 3F 排中两跨 x=36.66/41.56
            AssertNear(-33.3575f, CampusLayout.DormGlowPaneZ, 0.0005f);
            Assert.True(CampusLayout.DormGlowPaneZ < CampusLayout.DormSouthFaceZ
                        && CampusLayout.DormGlowPaneZ > inner.MaxZ);
            AssertNear(36.66f, gm.CenterX + CampusLayout.DormWindowOffsetsX[1], 0.001f);
            AssertNear(41.56f, gm.CenterX + CampusLayout.DormWindowOffsetsX[2], 0.001f);

            // 门牌平移：旧烘死 (16,-78.96) → 新南立面门头板心 (39.11,-33.24) ⊂ 冻结内
            Assert.Equal(16.0f, CampusLayout.LegacyDormPlaqueBakedX);
            Assert.Equal(-78.96f, CampusLayout.LegacyDormPlaqueBakedZ);
            float newPlaqueZ = CampusLayout.DormSouthFaceZ + 0.03f;
            AssertNear(-33.24f, newPlaqueZ, 0.001f);
            Assert.True(newPlaqueZ > fp.MinZ && newPlaqueZ < fp.MaxZ);
            // 旧 20×12 中心 (16,-85) 已完全出冻结（新址不含旧中心）
            Assert.False(fp.Contains(16f, -85f));
        }

        // ── P3-1（2027-01-01）：主路网 + 标线派生字段钉子 ───────────────────────
        [Fact]
        public void P31_RoadNetwork_Markings_DerivedFields_Pin_Freeze()
        {
            // 路网真源（冻结表 §3.3）：中心线 / 宽 / 起止 / 带 rect
            AssertNear(46.98f, CampusLayout.LongMenRoad.CenterLine);
            AssertNear(3.11f, CampusLayout.LongMenRoad.Bounds.Width);
            AssertRect(CampusLayout.LongMenRoad.Bounds, 45.425f, 4.28f, 48.535f, 36.89f, 0.001f);
            AssertNear(36.89f, CampusLayout.LongMenRoad.Bounds.MaxZ);
            AssertNear(CampusLayout.EastGateLineZ, CampusLayout.LongMenRoad.Bounds.MaxZ);

            AssertNear(-4.46f, CampusLayout.LanTianRoad.CenterLine);
            AssertNear(3.11f, CampusLayout.LanTianRoad.Bounds.Depth);
            AssertRect(CampusLayout.LanTianRoad.Bounds, -41.15f, -6.015f, 45.42f, -2.905f, 0.001f);

            AssertNear(6.02f, CampusLayout.TeachingSouthWalk.CenterLine);
            AssertNear(2.72f, CampusLayout.TeachingSouthWalk.Bounds.Depth);
            AssertRect(CampusLayout.TeachingSouthWalk.Bounds, -42.32f, 4.66f, 33.78f, 7.38f, 0.001f);
            Assert.True(CampusLayout.TeachingSouthWalk.Bounds.Depth < 3f, "U4：教学南步道 2.72m 豁免 ≥3m");

            AssertNear(-24.16f, CampusLayout.JiChunRoad.CenterLine);
            AssertNear(4.08f, CampusLayout.JiChunRoad.Bounds.Depth);
            AssertRect(CampusLayout.JiChunRoad.Bounds, -50.66f, -26.20f, -16.89f, -22.12f, 0.001f);

            AssertNear(14.17f, CampusLayout.FengTongRoad.CenterLine);
            AssertNear(5.44f, CampusLayout.FengTongRoad.Bounds.Width);
            AssertRect(CampusLayout.FengTongRoad.Bounds, 11.45f, -23.87f, 16.89f, -5.62f, 0.001f);

            // 冻结表中心 (40.08, 0.69) 为两位小数取整；由四边反算为 (40.085, 0.685)
            AssertNear(40.08f, CampusLayout.AlumniPlaza.Bounds.CenterX, 0.01f);
            AssertNear(0.69f, CampusLayout.AlumniPlaza.Bounds.CenterZ, 0.01f);
            AssertNear(10.68f, CampusLayout.AlumniPlaza.Bounds.Width, 0.02f);
            AssertNear(7.57f, CampusLayout.AlumniPlaza.Bounds.Depth, 0.02f);
            AssertRect(CampusLayout.AlumniPlaza.Bounds, 34.75f, -3.10f, 45.42f, 4.47f, 0.01f);

            // 地面/可玩区（U1）：Ground 188×179；扩界无缺口由 Ground 全幅承担
            AssertNear(188f, CampusLayout.GroundWidth);
            AssertNear(179f, CampusLayout.GroundDepth);
            AssertRect(CampusLayout.GroundBounds, -112f, -135f, 76f, 44f, 0.001f);

            // 视觉高度派生（与 P1-3 碰撞顶对齐）
            AssertNear(0.06f, CampusLayout.RoadColliderTopY, 0.0001f);
            AssertNear(CampusLayout.RoadColliderTopY, CampusLayout.RoadVisualTopY, 0.0001f);
            AssertNear(0.02f, CampusLayout.SchematicRoadTopY, 0.0001f);
            AssertNear(0.022f, CampusLayout.AlumniPlazaPavingTopY, 0.0001f);
            AssertNear(0.022f, CampusLayout.RingPathTopY, 0.0001f);
            AssertNear(0.075f, CampusLayout.RoadCurbTopY, 0.0001f);
            AssertNear(0.30f, CampusLayout.RoadCurbWidth, 0.0001f);
            AssertNear(0.061f, CampusLayout.RoadGrateTopY, 0.0001f);
            AssertNear(0.066f, CampusLayout.RoadMarkTopY, 0.0001f);

            // 东门标线（门线 36.89 内侧）：斑马线 6 道 + 停止线 1 条
            AssertNear(0.45f, CampusLayout.EastGateCrosswalkBarModuleWidth);
            AssertNear(0.70f, CampusLayout.EastGateCrosswalkBarModuleLength);
            AssertNear(0.667f, CampusLayout.EastGateCrosswalkBarScaleX, 0.0001f);
            AssertNear(0.30015f, CampusLayout.EastGateCrosswalkBarWidth, 0.0001f);
            AssertNear(0.20f, CampusLayout.EastGateCrosswalkGap, 0.0001f);
            AssertNear(0.50015f, CampusLayout.EastGateCrosswalkPitch, 0.0001f);
            Assert.Equal(6, CampusLayout.EastGateCrosswalkBarCount);
            AssertNear(34.90f, CampusLayout.EastGateCrosswalkCenterZ, 0.0001f);
            AssertNear(36.89f - 1.99f, CampusLayout.EastGateCrosswalkCenterZ, 0.0001f);
            AssertNear(36.35f, CampusLayout.EastGateStopLineCenterZ, 0.0001f);
            AssertNear(2.80f, CampusLayout.EastGateStopLineSpanX);
            AssertNear(1.20f, CampusLayout.EastGateStopLineScaleZ);

            float[] xs = CampusLayout.EastGateCrosswalkCenterXs();
            Assert.Equal(6, xs.Length);
            AssertNear(46.98f * 2f, xs[0] + xs[5], 0.001f);
            AssertNear(46.98f * 2f, xs[1] + xs[4], 0.001f);
            AssertNear(46.98f * 2f, xs[2] + xs[3], 0.001f);
            for (int i = 0; i < xs.Length; i++)
            {
                AssertNear(CampusLayout.LongMenRoad.CenterLine
                           + (i - 2.5f) * CampusLayout.EastGateCrosswalkPitch, xs[i], 0.001f);
                // 斑马线整道落在龙门路带内，且位于东门门线以北（z 更小）
                Assert.True(xs[i] - CampusLayout.EastGateCrosswalkBarWidth * 0.5f
                            > CampusLayout.LongMenRoad.Bounds.MinX);
                Assert.True(xs[i] + CampusLayout.EastGateCrosswalkBarWidth * 0.5f
                            < CampusLayout.LongMenRoad.Bounds.MaxX);
            }
            if (xs.Length > 1)
                AssertNear(CampusLayout.EastGateCrosswalkPitch, xs[1] - xs[0], 0.001f);
            // 斑马线带 z[34.55,35.25] 在路带内；停止线 z=36.35（厚 0.18 → z[36.26,36.44]）在斑马线南侧、门线内
            Assert.True(CampusLayout.EastGateCrosswalkCenterZ - CampusLayout.EastGateCrosswalkBarModuleLength * 0.5f
                        > CampusLayout.LongMenRoad.Bounds.MinZ);
            Assert.True(CampusLayout.EastGateCrosswalkCenterZ + CampusLayout.EastGateCrosswalkBarModuleLength * 0.5f
                        < CampusLayout.EastGateStopLineCenterZ - 0.05f);
            Assert.True(CampusLayout.EastGateStopLineCenterZ + 0.18f * 0.5f < CampusLayout.EastGateLineZ);
            Assert.True(CampusLayout.EastGateStopLineCenterZ - 0.18f * 0.5f
                        > CampusLayout.EastGateCrosswalkCenterZ + CampusLayout.EastGateCrosswalkBarModuleLength * 0.5f);

            // 蓝田路北缘路缘石分段：避图书馆南门廊与孔子底座扣角
            (float MinX, float MaxX)[] spans = CampusLayout.LanTianNorthCurbSpans();
            Assert.Equal(2, spans.Length);
            AssertNear(CampusLayout.LanTianRoad.Bounds.MinX, spans[0].MinX, 0.001f);
            AssertNear(CampusLayout.LibraryPorchRect.MinX, spans[0].MaxX, 0.001f);
            AssertNear(CampusLayout.LibraryPorchRect.MaxX, spans[1].MinX, 0.001f);
            AssertNear(CampusLayout.ConfuciusBase.Bounds.MinX, spans[1].MaxX, 0.001f);
            Assert.True(spans[1].MaxX < CampusLayout.LanTianRoad.Bounds.MaxX, "孔子底座扣角 2.33m 不铺缘石");
            Assert.True(spans[0].MaxX - spans[0].MinX > 14f);
            Assert.True(spans[1].MaxX - spans[1].MinX > 63f);

            // 三栋教学楼门前基座收口：每栋 2 条、避 1.2m 门洞、z 收在 body.MaxZ→步道北缘
            AssertNear(1.2f, CampusLayout.TeachDoorWidth, 0.0001f);
            int apronCount = 0;
            foreach (CampusBuilding b in new[] { CampusLayout.HuiWen, CampusLayout.HongWen, CampusLayout.TengWen })
            {
                CampusRect body = CampusLayout.TeachingBodyBounds(b);
                CampusRect[] aprons = CampusLayout.TeachingApronRects(b);
                Assert.Equal(2, aprons.Length);
                if (aprons.Length != 2) continue;
                CampusRect left = aprons[0], right = aprons[1];
                AssertNear(body.MaxZ, left.MinZ, 0.001f);
                AssertNear(body.MaxZ, right.MinZ, 0.001f);
                AssertNear(CampusLayout.TeachingSouthWalk.Bounds.MinZ, left.MaxZ, 0.001f);
                AssertNear(CampusLayout.TeachingSouthWalk.Bounds.MinZ, right.MaxZ, 0.001f);
                Assert.True(left.Depth > 0.3f && left.Depth < 1.0f, "薄壳南墙脚到步道北缘草带 ≤1m");
                AssertNear(b.CenterX - 0.6f, left.MaxX, 0.001f);
                AssertNear(b.CenterX + 0.6f, right.MinX, 0.001f);
                AssertNear(body.MinX, left.MinX, 0.001f);
                AssertNear(body.MaxX, right.MaxX, 0.001f);
                Assert.True(left.Width > 1f && right.Width > 1f);
                apronCount += 2;
            }
            Assert.Equal(6, apronCount);

            // S15 铺装模数实例数（SiteTiles.Field / 旋转铺装 cols×rows）
            Assert.Equal(2115, CampusLayout.GroundTileCols * CampusLayout.GroundTileRows); // 47×45
            Assert.Equal(5, CampusLayout.LongMenRoadCols * CampusLayout.LongMenRoadRows);  // 1×5
            Assert.Equal(14, CampusLayout.LanTianRoadCols);
            Assert.Equal(6, CampusLayout.JiChunRoadCols);
            Assert.Equal(3, CampusLayout.FengTongRoadRows);
            Assert.Equal(30, CampusLayout.TeachingSouthWalkCols);
            Assert.Equal(20, CampusLayout.AlumniPlazaSlabCols * CampusLayout.AlumniPlazaSlabRows); // 5×4
            Assert.Equal(47, CampusLayout.GroundTileCols);
            Assert.Equal(45, CampusLayout.GroundTileRows);

            // 示意环线步道：0.90m 宽；跳过 0.78m 西缝段 4；蓝田路重合段 8/9 不铺；共 21 件
            AssertNear(0.90f, CampusLayout.RingPathWidth, 0.0001f);
            Assert.Equal(4, CampusLayout.RingPathGapSegmentStart);
            Assert.Equal(new[] { 0, 1, 2, 3, 5, 6, 7 }, CampusLayout.RingPathPavedSegmentStarts);
            Assert.DoesNotContain(CampusLayout.RingPathGapSegmentStart, CampusLayout.RingPathPavedSegmentStarts);
            Assert.DoesNotContain(8, CampusLayout.RingPathPavedSegmentStarts);
            Assert.DoesNotContain(9, CampusLayout.RingPathPavedSegmentStarts);
            int ringModules = 0;
            var pts = CampusLayout.RingRoad.Points;
            foreach (int s in CampusLayout.RingPathPavedSegmentStarts)
            {
                float dx = pts[s + 1].X - pts[s].X, dz = pts[s + 1].Z - pts[s].Z;
                float len = MathF.Sqrt(dx * dx + dz * dz);
                ringModules += Math.Max(1, (int)MathF.Round(len / 2.5f));
            }
            Assert.Equal(21, ringModules);
            // 蓝田路带与龙门路、校友广场在端点处相接（主线贯通：东门→龙门路→校友广场→蓝田路→图书馆）
            Assert.True(CampusLayout.LongMenRoad.Bounds.MinZ < CampusLayout.AlumniPlaza.Bounds.MaxZ
                        && CampusLayout.LongMenRoad.Bounds.MaxZ > CampusLayout.AlumniPlaza.Bounds.MinZ,
                "龙门路北端 z=4.28 落在校友广场 z[−3.10,4.47] 内");
            Assert.True(MathF.Abs(CampusLayout.AlumniPlaza.Bounds.MaxX - CampusLayout.LongMenRoad.Bounds.MinX) < 0.01f,
                "校友广场东缘 45.42 贴龙门路西缘 45.425");
            Assert.True(CampusLayout.AlumniPlaza.Bounds.MinZ < CampusLayout.LanTianRoad.Bounds.MaxZ
                        && CampusLayout.AlumniPlaza.Bounds.MaxZ > CampusLayout.LanTianRoad.Bounds.MinZ,
                "校友广场南缘 z=−3.10 与蓝田路北缘 z=−2.905 搭接");
        }
    }
}
