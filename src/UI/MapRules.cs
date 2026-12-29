using System;
using DormitoryNotes.Core;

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
        // 校园底图（2026-12-29 导航审查）：地标常量化 + 等比投影
        //
        // 旧图把校门画在 z 36..41、停车场画在 (-44..-32,-72..-64)、湖心画在 (0,-102)，
        // 与当前场景不符；且 x 方向 9.07 px/m / z 方向 2.97 px/m（3.06:1）不等比，
        // 建筑被横向拉宽、湖泊像素圆在世界上是竖椭圆。本表与 Project 一并收口：
        // 地标数值全部取自场景真源（出处见各常量注释），画布固定等比+居中。
        // ──────────────────────────────────────────────

        /// <summary>地图取景范围：覆盖 图书馆西缘(-56) 到 停车场东缘(52)、
        /// 湖岸北缘(-115) 到 出生点/校门南侧(z≈4~8)；地面本身更宽（z -135..35），
        /// 越界点由 Project 钳到内框边缘。</summary>
        public const float WorldMinX = -60f;
        public const float WorldMaxX = 60f;
        public const float WorldMinZ = -118f;
        public const float WorldMaxZ = 8f;

        /// <summary>地图内框边距（px）。</summary>
        public const float MapPad = 18f;

        // 主干道（MainRoad_Collider：6×89 @ (0,-42.5) → x[-3,3], z[-87,2]）
        public const float RoadX = -3f;
        public const float RoadZ = -87f;
        public const float RoadWidth = 6f;
        public const float RoadDepth = 89f;

        // 校门（SouthGate_PostL (-8,1.65,1.5)、NamePylon (6.2,2.45,0)、横梁 z=0）
        public const float GateX = -9f;
        public const float GateZ = -1f;
        public const float GateWidth = 18f;
        public const float GateDepth = 2.5f;

        // 传达室 / 门卫室（GuardRoom 4×3 @ (12,0,-3) → x[10,14], z[-4.5,-1.5]）
        public const float GuardRoomX = 10f;
        public const float GuardRoomZ = -4.5f;
        public const float GuardRoomWidth = 4f;
        public const float GuardRoomDepth = 3f;

        // 未名湖（Lake 节点 (-6,0,-102)、lakeR=13，CampusSpike.cs:3676-3677）
        public const float LakeCenterX = -6f;
        public const float LakeCenterZ = -102f;
        public const float LakeRadius = 13f;

        // 操场 / 跑道（V1d 让位矩形 x[-52,-20], z[-42,-14]；内场按旧图同口径内缩 x3 / z4）
        public const float TrackX = -52f;
        public const float TrackZ = -42f;
        public const float TrackWidth = 32f;
        public const float TrackDepth = 28f;
        public const float TrackInnerInsetX = 3f;
        public const float TrackInnerInsetZ = 4f;

        // 教学楼：一号（(24×12) @ (-14,0,-60)）、二号（(13×11) @ (-14,0,-74)）、
        // 三号（(16×11) @ (-40,0,-74)）——CampusSpike.cs:961、5784-5787
        public const float Teaching1X = -26f;
        public const float Teaching1Z = -66f;
        public const float Teaching1Width = 24f;
        public const float Teaching1Depth = 12f;
        public const float Teaching2X = -20.5f;
        public const float Teaching2Z = -79.5f;
        public const float Teaching2Width = 13f;
        public const float Teaching2Depth = 11f;
        public const float Teaching3X = -48f;
        public const float Teaching3Z = -79.5f;
        public const float Teaching3Width = 16f;
        public const float Teaching3Depth = 11f;

        // 宿舍楼（(20×12) @ (16,0,-85) → x[6,26], z[-91,-79]）
        public const float DormX = 6f;
        public const float DormZ = -91f;
        public const float DormWidth = 20f;
        public const float DormDepth = 12f;

        // 食堂（(14×10) @ (18,0,-45) → x[11,25], z[-50,-40]）
        public const float CanteenX = 11f;
        public const float CanteenZ = -50f;
        public const float CanteenWidth = 14f;
        public const float CanteenDepth = 10f;

        // 图书馆（(-50.5,0,-54)，depth 11 沿 x × width 14 沿 z → x[-56,-45], z[-61,-47]）
        public const float LibraryX = -56f;
        public const float LibraryZ = -61f;
        public const float LibraryWidth = 11f;
        public const float LibraryDepth = 14f;

        // 停车场（ParkingLot (36,0,-24) 32×26 → x[20,52], z[-37,-11]）
        public const float ParkingX = 20f;
        public const float ParkingZ = -37f;
        public const float ParkingWidth = 32f;
        public const float ParkingDepth = 26f;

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
