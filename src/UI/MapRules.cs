using System;
using DormitoryNotes.Core;
using DormitoryNotes.World;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 地图目标标记 / 罗盘指针 / 校园底图的纯逻辑口径
    /// （双轨直测见 tests/MapTargetMarkerTests.cs、tests/CompassDirectionTests.cs、
    /// tests/MapGeometryTests.cs）。
    /// </summary>
    public static class MapRules
    {
        /// <summary>俯视地图按 x/z 投影，y 超过此值即视为在二层，文案补 (2F) 标注。</summary>
        public const float UpperFloorMinY = 2.0f;

        /// <summary>标记文案。地图是 x/z 俯视，楼层信息只能靠文案补——
        /// 203 床位实际在宿舍 2 层（y≈3.05），不标注就会被读成一层平面上的点。</summary>
        public static string TargetDisplayName(string? targetName, float worldY)
        {
            string baseName = string.IsNullOrEmpty(targetName) ? "目标" : targetName!;
            return worldY >= UpperFloorMinY ? baseName + "(2F)" : baseName;
        }

        /// <summary>玩家黄点文案（2026-12-29 阶段 5）：玩家在二层及以上补 (2F) 标注，
        /// 门槛与目标标注同源 <see cref="UpperFloorMinY"/>。默认 "你在这里"。</summary>
        public static string PlayerMarkerName(float playerY, string baseName = "你在这里")
            => playerY >= UpperFloorMinY ? baseName + "(2F)" : baseName;

        /// <summary>目标标记文案（带玩家楼层视角）：目标自身带 (2F) 标注；若与玩家不在同一层，
        /// 二层目标写成 "203 床位(2F·楼上)"，一层目标写成 "宿舍门口·楼下"。</summary>
        public static string TargetDisplayNameFor(string? targetName, float targetY, float playerY)
        {
            string baseName = string.IsNullOrEmpty(targetName) ? "目标" : targetName!;
            int delta = NavigationRules.FloorDelta(playerY, targetY);
            string relation = delta > 0 ? "楼上" : delta < 0 ? "楼下" : string.Empty;
            if (targetY >= UpperFloorMinY)
                return relation.Length > 0 ? $"{baseName}(2F·{relation})" : baseName + "(2F)";
            return relation.Length > 0 ? $"{baseName}·{relation}" : baseName;
        }

        // ──────────────────────────────────────────────
        // 标记文案气泡摆放（2026-12-29 导航审查·阶段 6）
        // ──────────────────────────────────────────────

        /// <summary>标记气泡离锚点的水平/垂直净距（px）：钻石半高 10 + 6px 缝。</summary>
        public const float MarkerLabelGap = 16f;

        /// <summary>
        /// 选标记文案气泡的中心点，避开地标文字（旧图「教室门口」压在「教学楼」下沿）。
        /// 候选顺序：preferBelow ? 下→上→右→左 : 上→下→右→左；取第一个完整落在视图内、
        /// 且不与任一 obstacle 相交的候选；都被占/出框时回退到首选方向（宁可重叠不丢标签）。
        /// obstacle 为左上角矩形 (X, Y, W, H)；返回值为气泡中心点 (中心X, 中心Y)。
        /// </summary>
        public static (float X, float Y) PlaceMarkerLabelCenter(float anchorX, float anchorY,
            float labelWidth, float labelHeight, float viewWidth, float viewHeight,
            (float X, float Y, float W, float H)[]? obstacles = null, bool preferBelow = true)
        {
            float halfW = labelWidth * 0.5f;
            float halfH = labelHeight * 0.5f;
            float sideX = MarkerLabelGap + halfW;
            float vertY = MarkerLabelGap + halfH;
            (float X, float Y) below = (anchorX, anchorY + vertY);
            (float X, float Y) above = (anchorX, anchorY - vertY);
            (float X, float Y) right = (anchorX + sideX, anchorY);
            (float X, float Y) left = (anchorX - sideX, anchorY);
            (float X, float Y)[] candidates = preferBelow
                ? new[] { below, above, right, left }
                : new[] { above, below, right, left };

            foreach ((float X, float Y) c in candidates)
            {
                if (c.X - halfW < 0f || c.Y - halfH < 0f ||
                    c.X + halfW > viewWidth || c.Y + halfH > viewHeight)
                    continue;

                bool overlaps = false;
                if (obstacles != null)
                {
                    foreach ((float ox, float oy, float ow, float oh) in obstacles)
                    {
                        bool separated =
                            c.X + halfW <= ox || c.X - halfW >= ox + ow ||
                            c.Y + halfH <= oy || c.Y - halfH >= oy + oh;
                        if (!separated)
                        {
                            overlaps = true;
                            break;
                        }
                    }
                }

                if (!overlaps)
                    return c;
            }

            return candidates[0];
        }

        /// <summary>
        /// 罗盘指针在屏幕上的单位向量（x 向右、y 向下；正北 = -Y）。
        /// 实现统一走 Core.NavigationRules.CompassPointer（QuestManager 算目标方位也用它），
        /// 这里保留同名入口供 UI/既有单测调用。
        /// </summary>
        public static (float X, float Y) CompassPointer(float headingDegrees)
            => NavigationRules.CompassPointer(headingDegrees);

        // ──────────────────────────────────────────────
        // 校园底图（2026-12-30 校园重排 P1-2）：地标真源 = World.CampusLayout
        //
        // 数值唯一来源：坐标冻结表 v1.1（reports/relayout-coordinates-freeze-2026-12-30.md）
        // + §9 验收方裁决；地标常量全部由 CampusLayout.* 派生（旧南门 / 未名湖 /
        // 旧停车场 / 旧主干道的数值已作废）。MapRules.* 公开名字全部保留，供 MapPanel
        // 与旧测试继续编译；图上已废除、无冻结对应物的旧成员标注 [过渡·旧布局]，
        // 待 P3/P5 重接 MapPanel 后删除。画布仍固定等比+居中（Project / MapScale 未改）。
        // ──────────────────────────────────────────────

        /// <summary>地图取景范围（= CampusLayout.View*，U1 扩界）：x∈[−112,76]、z∈[−58,44]；
        /// 覆盖实测图幅 x[−108.12,72.02]、z[−54.93,40.96] 四周留边；
        /// 北界以飞凤山脚线折线（CampusLayout.HillFoot）为准。越界点由 Project 钳到内框边缘。
        /// 旧范围 x±60 / z[−118,8] 作废。</summary>
        public const float WorldMinX = CampusLayout.ViewXMin;
        public const float WorldMaxX = CampusLayout.ViewXMax;
        public const float WorldMinZ = CampusLayout.ViewZMin;
        public const float WorldMaxZ = CampusLayout.ViewZMax;

        /// <summary>地图内框边距（px）。</summary>
        public const float MapPad = 18f;

        // 主干道 → 图上「龙门路」（[过渡·旧名] Road* 旧名保留；语义为龙门路带：
        // 矩形最小角 + 带宽 + 带长，供 MapPanel DrawArea(RoadX,RoadZ,RoadWidth,RoadDepth)）。
        public static readonly float RoadX = CampusLayout.LongMenRoad.Bounds.MinX;        // 45.425
        public static readonly float RoadZ = CampusLayout.LongMenRoad.Bounds.MinZ;        // 4.28
        public static readonly float RoadWidth = CampusLayout.LongMenRoad.Width;          // 3.11
        public static readonly float RoadDepth = CampusLayout.LongMenRoad.Length;         // 32.61

        // 校门 → 图上「东门」（[过渡·旧名] Gate* 旧名保留；值为东门开口 + 门线）
        public static readonly float GateX = CampusLayout.EastGate.MinX;                  // 45.42
        public static readonly float GateZ = CampusLayout.EastGate.LineZ;                 // 36.89
        public static readonly float GateWidth = CampusLayout.EastGate.Width;             // 5.24
        // GateDepth：冻结表只冻结门线 z，不含门体进深；暂用非冻结占位进深
        // CampusLayout.EastGateMarkerDepth（2.5 m，仅供 MapPanel 画门矩形；P2-1 定稿）。
        public static readonly float GateDepth = CampusLayout.EastGateMarkerDepth;        // 2.5

        // [过渡·派生非冻结] 传达室 / 门卫室：图上无此要素，属语义锚（非冻结坐标）；P2-1 随东门
        // 迁至 CampusLayout.Gatehouse*（东门开口东侧内侧、地图门楼图标点旁），公开名保留；
        // P5-1 地图重接时 MapPanel 改用 CampusLayout.Gatehouse*。旧值 (10,-4.5,4,3) 作废。
        public static readonly float GuardRoomX = CampusLayout.GatehouseMinX;      // 51.10
        public static readonly float GuardRoomZ = CampusLayout.GatehouseMinZ;      // 32.50
        public static readonly float GuardRoomWidth = CampusLayout.GatehouseWidth; // 4.0
        public static readonly float GuardRoomDepth = CampusLayout.GatehouseDepth; // 3.0

        // [过渡·改新名] 旧「未名湖」已按 D4 废除（图上无湖 → 两方池塘 + 桃李园）。
        // Lake* 旧名保留；值改指图上「两方池塘」：中心取冻结值，半径取短边一半
        // （示意圆，非冻结形状；P3-3 / P5-1 地图重绘时去掉旧名改画 rect）。
        public static readonly float LakeCenterX = CampusLayout.Ponds.CenterX;            // −29.60
        public static readonly float LakeCenterZ = CampusLayout.Ponds.CenterZ;            // −17.66
        public static readonly float LakeRadius =
            MathF.Min(CampusLayout.Ponds.Width, CampusLayout.Ponds.Depth) * 0.5f;         // 4.27

        // 操场 / 跑道 → 图上「田径场」（TrackX/Z 为 AABB 最小角；宽深取冻结表 76.87×25.23）
        public static readonly float TrackX = CampusLayout.Track.MinX;                    // −38.43
        public static readonly float TrackZ = CampusLayout.Track.MinZ;                    // 7.38
        public static readonly float TrackWidth = CampusLayout.Track.Width;               // 76.87
        public static readonly float TrackDepth = CampusLayout.Track.Depth;               // 25.23
        // [过渡·示意] 内场缩进不在冻结表内，沿用旧 3 / 4 m 仅供 MapPanel 画内框；
        // P3-2 重导田径场按图定稿后替换，不作验收依据。
        public const float TrackInnerInsetX = 3f;
        public const float TrackInnerInsetZ = 4f;

        // 三栋教学楼（旧称 一号/二号/三号楼 → 图上 汇文楼/鸿文楼/腾文楼；P2-2 对应
        // TeachingBuilding / Teaching2 / Teaching3）。X/Z 为 AABB 最小角，宽深取冻结表。
        public static readonly float Teaching1X = CampusLayout.HuiWen.MinX;               // 9.68
        public static readonly float Teaching1Z = CampusLayout.HuiWen.MinZ;               // 0.39
        public static readonly float Teaching1Width = CampusLayout.HuiWen.Width;          // 24.00
        public static readonly float Teaching1Depth = CampusLayout.HuiWen.Depth;          // 4.23
        public static readonly float Teaching2X = CampusLayout.HongWen.MinX;              // −16.58
        public static readonly float Teaching2Z = CampusLayout.HongWen.MinZ;              // 0.36
        public static readonly float Teaching2Width = CampusLayout.HongWen.Width;         // 24.43
        public static readonly float Teaching2Depth = CampusLayout.HongWen.Depth;         // 4.31
        public static readonly float Teaching3X = CampusLayout.TengWen.MinX;              // −42.30
        public static readonly float Teaching3Z = CampusLayout.TengWen.MinZ;              // 0.39
        public static readonly float Teaching3Width = CampusLayout.TengWen.Width;         // 23.99
        public static readonly float Teaching3Depth = CampusLayout.TengWen.Depth;         // 4.23

        // 宿舍楼 → 图上「光明院」（可进宿舍；DormitoryBuilding）
        public static readonly float DormX = CampusLayout.GuangMing.MinX;                 // 26.79
        public static readonly float DormZ = CampusLayout.GuangMing.MinZ;                 // −35.71
        public static readonly float DormWidth = CampusLayout.GuangMing.Width;            // 24.65
        public static readonly float DormDepth = CampusLayout.GuangMing.Depth;            // 2.52

        // 食堂 → 图上「服务大楼」（Canteen 落位；L 形外接 AABB）
        public static readonly float CanteenX = CampusLayout.ServiceBuilding.MinX;       // 57.26
        public static readonly float CanteenZ = CampusLayout.ServiceBuilding.MinZ;       // −21.93
        public static readonly float CanteenWidth = CampusLayout.ServiceBuilding.Width;   // 14.75
        public static readonly float CanteenDepth = CampusLayout.ServiceBuilding.Depth;   // 12.03

        // 图书馆 → 图上「图书馆」（东西向 L 形外接 AABB）
        public static readonly float LibraryX = CampusLayout.Library.MinX;                // −41.15
        public static readonly float LibraryZ = CampusLayout.Library.MinZ;                // −12.80
        public static readonly float LibraryWidth = CampusLayout.Library.Width;           // 20.77
        public static readonly float LibraryDepth = CampusLayout.Library.Depth;           // 6.79

        // [过渡·改新名] 旧「停车场」图上无 → 已废除（图上为「非机动车棚」替换项）。
        // Parking* 旧名保留；值改指图上「非机动车棚」，P3-5 / P5-1 MapPanel 改标签后去掉旧名。
        public static readonly float ParkingX = CampusLayout.BikeShed.MinX;               // 52.41
        public static readonly float ParkingZ = CampusLayout.BikeShed.MinZ;               // 8.74
        public static readonly float ParkingWidth = CampusLayout.BikeShed.Width;          // 13.39
        public static readonly float ParkingDepth = CampusLayout.BikeShed.Depth;          // 25.43

        /// <summary>等比缩放系数（px / 米）：取宽高两个方向能放下的较小值。</summary>
        public static float MapScale(float viewWidth, float viewHeight, float pad = MapPad)
        {
            float drawW = MathF.Max(1f, viewWidth - pad * 2f);
            float drawH = MathF.Max(1f, viewHeight - pad * 2f);
            float worldW = WorldMaxX - WorldMinX;
            float worldD = WorldMaxZ - WorldMinZ;
            return MathF.Min(drawW / worldW, drawH / worldD);
        }

        /// <summary>
        /// 世界 (x,z) → 地图视图像素 (X,Y)。等比缩放并在内框中居中：
        /// 北（-Z）在上、南（+Z）在下、西（-X）在左、东（+X）在右。
        /// 超出取景范围的点钳到内框边缘（地图上不让点画到框外）。
        /// </summary>
        public static (float X, float Y) Project(float worldX, float worldZ,
            float viewWidth, float viewHeight, float pad = MapPad)
        {
            float drawW = MathF.Max(1f, viewWidth - pad * 2f);
            float drawH = MathF.Max(1f, viewHeight - pad * 2f);
            float scale = MapScale(viewWidth, viewHeight, pad);
            float offsetX = pad + (drawW - (WorldMaxX - WorldMinX) * scale) * 0.5f;
            float offsetY = pad + (drawH - (WorldMaxZ - WorldMinZ) * scale) * 0.5f;

            float px = offsetX + (worldX - WorldMinX) * scale;
            float py = offsetY + (worldZ - WorldMinZ) * scale;
            float maxX = MathF.Max(pad, viewWidth - pad);
            float maxY = MathF.Max(pad, viewHeight - pad);
            return (Math.Clamp(px, pad, maxX), Math.Clamp(py, pad, maxY));
        }
    }
}
