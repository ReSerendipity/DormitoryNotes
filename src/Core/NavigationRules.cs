using System;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 导航方位纯逻辑（2026-12-29 导航审查批次）。
    /// 约定：世界 +X=东、-Z=北；罗盘方位角固定北朝上：0°=正北，顺时针为正
    /// （东 90°、南 180°、西 270°）。玩家 yaw 走 Godot 右手系：yaw 0 面向 -Z（北），
    /// 正角向左，因此朝向与方位角互为相反数（bearing = -yaw）。
    /// 双轨直测见 tests/CompassDirectionTests.cs、tests/NavigationBearingTests.cs。
    /// </summary>
    public static class NavigationRules
    {
        /// <summary>玩家 yaw（Godot RotationDegrees.Y）→ 罗盘屏幕单位向量（x 向右、y 向下）。
        /// 前向 = (-sin yaw, 0, -cos yaw)，屏幕 x=世界X、y=世界Z → (-sin, -cos)。</summary>
        public static (float X, float Y) CompassPointer(float headingDegrees)
        {
            float rad = headingDegrees * (MathF.PI / 180f);
            return (-MathF.Sin(rad), -MathF.Cos(rad));
        }

        /// <summary>方位角：从 (fromX,fromZ) 指向 (toX,toZ)，返回 [0,360)，0=正北、顺时针。</summary>
        public static float BearingDegrees(float fromX, float fromZ, float toX, float toZ)
        {
            float dx = toX - fromX;
            float dz = toZ - fromZ;
            // atan2(东分量, 北分量)：北 = -Z，故北分量 = -(toZ - fromZ)
            float deg = MathF.Atan2(dx, -dz) * (180f / MathF.PI);
            return ((deg % 360f) + 360f) % 360f;
        }

        /// <summary>方位角 → 北朝上罗盘表盘的屏幕单位向量（x 向右、y 向下）。</summary>
        public static (float X, float Y) BearingPointer(float bearingDegrees)
        {
            float rad = bearingDegrees * (MathF.PI / 180f);
            return (MathF.Sin(rad), -MathF.Cos(rad));
        }

        // ──────────────────────────────────────────────
        // 2F / 室内导航口径（导航审查 2026-12-29 阶段 5）
        // ──────────────────────────────────────────────

        /// <summary>层高（米）：1F 地面 y=0，2F 楼板/床面 y≈3.0–3.05，2F 玩家胶囊中心 y≈3.85。</summary>
        public const float FloorHeight = 3.0f;

        /// <summary>
        /// 世界 y → 楼层索引（0=一层，1=二层…）。
        /// 向上偏 1m 再整除 3m：门槛落在 y=2.0，与地图标注门槛 MapRules.UpperFloorMinY 同源——
        /// 1F 目标 y=0 → 0、1F 玩家根 y≈0.85 → 0；2F 目标(203 床面) y≈3.05 → 1、2F 玩家根 y≈3.85 → 1。
        /// </summary>
        public static int FloorOf(float y)
            => Math.Max(0, (int)MathF.Floor((y + 1.0f) / FloorHeight));

        /// <summary>目标相对玩家所在楼层：+1=目标在楼上、-1=目标在楼下、0=同层。</summary>
        public static int FloorDelta(float playerY, float targetY)
            => Math.Sign(FloorOf(targetY) - FloorOf(playerY));

        /// <summary>水平（XZ）距离（米）：任务距离读数与到达判定用它。
        /// 同层时与旧 3D 距离只差脚底/目标锚点的高差（≤0.85m），跨层时不再把垂直高差算进"很近"。</summary>
        public static float HorizontalDistance(float ax, float az, float bx, float bz)
        {
            float dx = bx - ax;
            float dz = bz - az;
            return MathF.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>HUD 距离行后缀：跨层（楼上）/（楼下）；同层但目标在楼内而玩家还在楼外时（楼内）。
        /// 距离行在跨层/隔墙时不按"数字≤3m"淡出——人还没到那一层/还没进楼。</summary>
        public static string DistanceHintSuffix(int floorDelta, bool blockedByWall)
        {
            if (floorDelta > 0) return "（楼上）";
            if (floorDelta < 0) return "（楼下）";
            return blockedByWall ? "（楼内）" : string.Empty;
        }

        // 汇文楼 1F 室内平面范围（P2-3 2026-12-31 重钉：冻结表 §3.1 汇文楼 AABB x[9.68,33.68]、z[0.39,4.63]，
        // 与 CampusLayout.HuiWen / MapRules.Teaching1* 同源；旧主楼 24×12 @ (-14,0,-60) 的 x[-26,-2] z[-66,-54] 作废）。
        // 全楼足迹矩形，墙厚由碰撞体把玩家挡在外面——站在新南门外 (21.68, 5.0/5.15) 不在矩形内。
        // 注：MaxZ 取 MinZ + Depth（0.39 + 4.23 = 4.62，与 MapRules.Teaching1Z + Teaching1Depth 逐位一致；
        // 冻结表 MaxZ 4.63 是中心 2.51 + 2.115 的进位值，差 1cm 不影响「南墙外不算室内」）。
        public const float Teach1MinX = 9.68f;
        public const float Teach1MaxX = Teach1MinX + 24.00f;   // 33.68
        public const float Teach1MinZ = 0.39f;
        public const float Teach1MaxZ = Teach1MinZ + 4.23f;    // 4.62

        /// <summary>点 (x,z) 是否在汇文楼 1F 室内（需要进楼才够得着的那片室内区）。</summary>
        public static bool IsInIndoorZone(float x, float z)
            => x >= Teach1MinX && x <= Teach1MaxX && z >= Teach1MinZ && z <= Teach1MaxZ;

        /// <summary>
        /// 隔墙判定：目标是"必须进楼才够得着"的室内目标（汇文楼 1F 室内，如 1F 教室门内侧
        /// (21.68,0,2.66)），而玩家还在楼外——站在南门外 (21.68,5.0) 不能算到了教室门口。
        /// 玩家已进楼（哪怕在门厅/教室任一区）或目标在室外 → false。是否跨层由 <see cref="FloorDelta"/> 另行把关。
        /// </summary>
        public static bool BlockedByIndoorWall(float playerX, float playerZ, float targetX, float targetZ)
            => IsInIndoorZone(targetX, targetZ) && !IsInIndoorZone(playerX, playerZ);
    }
}
