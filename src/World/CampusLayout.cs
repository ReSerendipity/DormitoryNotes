using System;
using System.Collections.Generic;

namespace DormitoryNotes.World
{
    // ════════════════════════════════════════════════════════════════════════
    // 校园重排 · 布局坐标真源（P1-2）
    //
    // 坐标系：x 向东为正、z 向南为正（北 = −z）、y 向上；单位米（m）。
    // 本文件**无 Godot 依赖**（只用 System / System.Collections.Generic），
    // 游戏运行期（CampusSpike）、纯逻辑（MapRules / GameConstants）与 xUnit 共用。
    //
    // 唯一数值来源：
    //   reports/relayout-coordinates-freeze-2026-12-30.md
    //     《校园重排 · 坐标冻结表 v1.1（2026-12-30）》
    //     —— §3.1 建筑 21 / §3.2 场地·景观·水体 rect 17 / §3.2.1 点位 4 /
    //        §3.3 道路 5 / §3.4 校门 2 + 边界与折线 6 / §3.4 实测图幅 /
    //        §9 验收方裁决（U1–U7，v1.0 → v1.1 口径）
    //   计划：reports/old-campus-relayout-plan-2026-12-30.md（v1.3）
    //     §2.1–§2.4、§3 节点名不动、§4 P1-2 行
    //
    // 已拍板口径（冻结表 §9，2026-12-30 用户确认；不再按 §2.3 草案旧数）：
    //   U1 扩界：Ground_Collider x∈[−112,76]、z∈[−135,44]（188×179 m）；
    //            可玩区 / MapRules.World* 取景 x∈[−112,76]、z∈[−58,44]。
    //   U2 全按图，含进深：所有建筑平面 AABB 取冻结表值（三栋教学楼 4.23–4.31 m
    //            进深等），不沿用旧 12 / 14 m 进深；高度不冻结（P4-1 定稿）。
    //   U3 接受示意环线，不强行穿 0.78 m 缝。
    //   U4 教学南步道按图 2.72 m；≥3 m 通用验收线不套用于教学南步道与示意环线。
    //   U5 图上有的纳入：东北水体 + 栈桥、匹克球场、南沿篮球场 3 块、锦绣亭、
    //            继春路、风通路（示意路，不作 ≥3 m 校验）；风通路东侧 4 个
    //            不可辨灰块不建。
    //   U6 高度不冻结（仅 HeightHint 登记沿用/示意值，P4-1 定稿）。
    //   U7 北侧不可达边界 = §3.4 飞凤山脚线折线（HillFoot），废弃 z<−58 口径。
    //
    // 图上没有 → 不写入本真源（冻结表 §3.5）：未名湖、停车场、2026 新教学楼、
    // 东扩、春晖院、光明院五层、医务室 / 广播室 / 高三办公室 / 电话亭 / 旗杆、
    // 风通路东侧 4 个不可辨灰块。
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>世界平面点（x 向东、z 向南，单位 m）。</summary>
    public readonly record struct CampusPoint(float X, float Z);

    /// <summary>
    /// 世界 x/z 轴对齐矩形（单位 m）：由最小/最大角定义。
    /// 冻结要素的「中心 + 宽×深」在各自记录里按冻结表原值单列（避免两位小数
    /// AABB 反算宽度产生 0.01 差，见冻结表 §2 数值保留口径）。
    /// </summary>
    public readonly record struct CampusRect(float MinX, float MinZ, float MaxX, float MaxZ)
    {
        public float Width => MaxX - MinX;
        public float Depth => MaxZ - MinZ;
        public float CenterX => (MinX + MaxX) * 0.5f;
        public float CenterZ => (MinZ + MaxZ) * 0.5f;

        public bool Contains(float x, float z) => x >= MinX && x <= MaxX && z >= MinZ && z <= MaxZ;

        /// <summary>严格相交（共边不算重叠；体育馆 / 报告厅共边 z=26.99 即返回 false）。</summary>
        public bool Overlaps(CampusRect other)
            => MinX < other.MaxX && MaxX > other.MinX && MinZ < other.MaxZ && MaxZ > other.MinZ;

        /// <summary>派生辅助：由中心 + 宽深生成矩形（仅用于非冻结的临时派生；冻结项直接给 min/max）。</summary>
        public static CampusRect FromCenterSize(float centerX, float centerZ, float width, float depth)
            => new(centerX - width * 0.5f, centerZ - depth * 0.5f,
                   centerX + width * 0.5f, centerZ + depth * 0.5f);
    }

    /// <summary>校园分区（教学、宿舍、生活、体育、景观、入口道路、边界）。</summary>
    public enum CampusZone
    {
        /// <summary>教学（含教学 / 实验 / 综合楼与图书馆）。</summary>
        Teaching,
        /// <summary>宿舍（光明院、前进院、向阳院、红专院、人才楼）。</summary>
        Dormitory,
        /// <summary>生活服务（服务大楼 = 食堂落位、非机动车棚）。</summary>
        Living,
        /// <summary>体育（田径场、体育馆、报告厅、各类球场）。</summary>
        Sports,
        /// <summary>景观 / 水体 / 广场 / 亭像。</summary>
        Landscape,
        /// <summary>入口 / 校门 / 道路 / 门楼图标。</summary>
        Entrance,
        /// <summary>边界（围墙、校界、飞凤山脚线）。</summary>
        Boundary,
    }

    /// <summary>建筑枚举（21 栋；顺序同冻结表 §3.1）。</summary>
    public enum BuildingId
    {
        HuiWen,          // 汇文楼
        HongWen,         // 鸿文楼
        TengWen,         // 腾文楼
        Library,         // 图书馆
        HouDe,           // 厚德楼
        ShangDe,         // 尚德楼
        SiDe,            // 思德楼
        ZhiXing,         // 知行楼
        MinXing,         // 敏行楼
        ZhiHua,          // 智华楼
        Gymnasium,       // 体育馆
        LectureHall,     // 报告厅
        ServiceBuilding, // 服务大楼
        GuangMing,       // 光明院
        QianJin,         // 前进院
        XiangYang1,      // 向阳院 1
        XiangYang2,      // 向阳院 2
        HongZhuan2,      // 红专院 2
        HongZhuan1,      // 红专院 1
        TalentNorth,     // 人才楼（北）
        TalentSouth,     // 人才楼（南）
    }

    /// <summary>场地 / 景观 / 水体 / 场地设施枚举（冻结表 §3.2 全部 17 条 rect）。</summary>
    public enum AreaId
    {
        Track,              // 田径场（含直道外沿）
        Ponds,              // 两方池塘
        TaoliYuan,          // 桃李园
        GuihuaYuan,         // 桂花园
        FutsalCourt,        // 五人制足球场
        WestBasketball1,    // 西侧篮球场 1
        WestBasketball2,    // 西侧篮球场 2
        SouthBasketball1,   // 南沿篮球场 1（「篮」）
        SouthBasketball2,   // 南沿篮球场 2（「球」）
        SouthBasketball3,   // 南沿篮球场 3（「场」）
        PickleballCourt,    // 匹克球场
        VolleyballCourt,    // 排球场
        BikeShed,           // 非机动车棚
        NortheastWater,     // 东北水体（含栈桥）
        ReadingCorridor,    // 阅读长廊
        AlumniPlaza,        // 校友广场（圆形花坛外圈）
        ConfuciusBase,      // 孔子雕像底座
    }

    /// <summary>场地要素类别。</summary>
    public enum CampusAreaKind
    {
        /// <summary>运动场地。</summary>
        SportsField,
        /// <summary>绿地 / 园地。</summary>
        Garden,
        /// <summary>水体。</summary>
        Water,
        /// <summary>场地设施（车棚 / 长廊 / 广场 / 底座）。</summary>
        Facility,
    }

    /// <summary>点位枚举（冻结表 §3.2.1，共 4 个）。</summary>
    public enum LandmarkId
    {
        ConfuciusStatue, // 孔子雕像
        EastGateIcon,    // 东门门楼图标
        WestGateIcon,    // 西门门楼图标
        JinxiuPavilion,  // 锦绣亭
    }

    /// <summary>道路枚举（冻结表 §3.3，共 5 条）。</summary>
    public enum RoadId
    {
        LongMen,            // 龙门路
        LanTian,            // 蓝田路
        TeachingSouthWalk,  // 三栋教学楼南侧步道
        JiChun,             // 继春路
        FengTong,           // 风通路（图上首字被红箭头遮挡，记「风通路」待核）
    }

    public enum RoadAxis
    {
        /// <summary>南北向（NS）：中心线 x = CenterLine，起止为 z。</summary>
        NorthSouth,
        /// <summary>东西向（EW）：中心线 z = CenterLine，起止为 x。</summary>
        EastWest,
    }

    /// <summary>校门枚举（冻结表 §3.4，共 2 个）。</summary>
    public enum GateId
    {
        East, // 东门
        West, // 西门
    }

    /// <summary>边界 / 折线枚举（冻结表 §3.4，共 6 条：4 边界 + 环线 + 栈桥）。</summary>
    public enum PolylineId
    {
        SouthWall, // 南墙 / 南界折线
        WestWall,  // 西界（阶梯）折线
        EastWall,  // 东界
        HillFoot,  // 北侧飞凤山脚线（北侧不可达边界）
        RingRoad,  // 宿舍前场—服务大楼—图书馆环线（示意）
        Bridge,    // 栈桥（东北水体内白色步道）
    }

    public enum PolylineKind
    {
        /// <summary>校园边界（南墙 / 西界 / 东界 / 飞凤山脚线）。</summary>
        Boundary,
        /// <summary>示意道路（环线，不作 ≥3 m 校验）。</summary>
        Road,
        /// <summary>场地设施（栈桥）。</summary>
        Site,
    }

    /// <summary>分区表条目。</summary>
    public sealed record CampusZoneInfo(CampusZone Zone, string Name, string Members);

    /// <summary>冻结建筑（平面 AABB + 图上量取中心 / 宽深；高度只登记提示，不冻结）。</summary>
    public sealed record CampusBuilding(
        BuildingId Id,
        string Name,
        CampusZone Zone,
        float CenterX,
        float CenterZ,
        float Width,
        float Depth,
        float MinX,
        float MaxX,
        float MinZ,
        float MaxZ,
        string HeightHint,
        string Note,
        IReadOnlyList<CampusRect>? SubRects = null)
    {
        public CampusRect Bounds => new(MinX, MinZ, MaxX, MaxZ);
        public bool Contains(float x, float z) => Bounds.Contains(x, z);
    }

    /// <summary>冻结场地 / 景观 / 水体 / 场地设施 rect。</summary>
    public sealed record CampusArea(
        AreaId Id,
        string Name,
        CampusAreaKind Kind,
        CampusZone Zone,
        float CenterX,
        float CenterZ,
        float Width,
        float Depth,
        float MinX,
        float MaxX,
        float MinZ,
        float MaxZ,
        string Note)
    {
        public CampusRect Bounds => new(MinX, MinZ, MaxX, MaxZ);
        public bool Contains(float x, float z) => Bounds.Contains(x, z);
    }

    /// <summary>冻结点位（孔子雕像 / 两校门门楼图标 / 锦绣亭）。</summary>
    public sealed record CampusLandmark(LandmarkId Id, string Name, float X, float Z, string Note)
    {
        public CampusPoint Position => new(X, Z);
    }

    /// <summary>
    /// 冻结道路 / 通道。图上均未绘路缘线，按两侧地物边界量取（带 = 车行 / 通行带）。
    /// Axis = NorthSouth：中心线 x = CenterLine，Start/End 为 z；
    /// Axis = EastWest：中心线 z = CenterLine，Start/End 为 x。
    /// </summary>
    public sealed record CampusRoad(
        RoadId Id,
        string Name,
        RoadAxis Axis,
        float CenterLine,
        float Width,
        float Start,
        float End,
        bool ExemptFrom3mGate,
        string Note)
    {
        public float Length => End - Start;
        public CampusPoint StartPoint => Axis == RoadAxis.NorthSouth
            ? new CampusPoint(CenterLine, Start)
            : new CampusPoint(Start, CenterLine);
        public CampusPoint EndPoint => Axis == RoadAxis.NorthSouth
            ? new CampusPoint(CenterLine, End)
            : new CampusPoint(End, CenterLine);
        public CampusPoint MidPoint => Axis == RoadAxis.NorthSouth
            ? new CampusPoint(CenterLine, (Start + End) * 0.5f)
            : new CampusPoint((Start + End) * 0.5f, CenterLine);
        public CampusRect Bounds => Axis == RoadAxis.NorthSouth
            ? new CampusRect(CenterLine - Width * 0.5f, Start, CenterLine + Width * 0.5f, End)
            : new CampusRect(Start, CenterLine - Width * 0.5f, End, CenterLine + Width * 0.5f);
    }

    /// <summary>校门开口：开口 x 范围 + 门线 z + 开口中心。</summary>
    public sealed record CampusGate(
        GateId Id,
        string Name,
        float MinX,
        float MaxX,
        float Width,
        float LineZ,
        float CenterX,
        float CenterZ,
        string Note)
    {
        public CampusPoint Center => new(CenterX, CenterZ);
        public bool OpeningContainsX(float x) => x >= MinX && x <= MaxX;
    }

    /// <summary>边界 / 折线（世界坐标，按冻结表 §3.4 顺序）。</summary>
    public sealed record CampusPolyline(
        PolylineId Id,
        string Name,
        PolylineKind Kind,
        IReadOnlyList<CampusPoint> Points,
        string Note);

    /// <summary>
    /// DormitoryNotes 校园布局真源（静态只读；详见文件头口径说明）。
    /// 所有数值逐项照抄冻结表 v1.1（米制 2 位小数）。
    /// </summary>
    public static class CampusLayout
    {
        // ──────────────────────────────────────────────────────────────
        // 来源与比例尺（冻结表 §1–§2）；比例尺只作登记，数值不在此重算
        // ──────────────────────────────────────────────────────────────

        public const string FreezeTableSource =
            "reports/relayout-coordinates-freeze-2026-12-30.md（坐标冻结表 v1.1，2026-12-30，含 §9 验收方裁决）";
        public const string PlanSource =
            "reports/old-campus-relayout-plan-2026-12-30.md（v1.3，§2.1–§2.4 / §4 P1-2）";

        /// <summary>比例尺：汇文楼东西向 123.64 px = 24.00 m → 0.194112 m/px（冻结表 §1）。</summary>
        public const float ScaleMetersPerPixel = 0.194112f;

        // ──────────────────────────────────────────────────────────────
        // 地图边界 / 取景 / 实测图幅 / 出生点（冻结表 §3.4、§9 U1）
        // ──────────────────────────────────────────────────────────────

        /// <summary>Ground_Collider 扩界（U1）：x∈[−112, 76]、z∈[−135, 44]（188×179 m）。</summary>
        public const float GroundXMin = -112f;
        public const float GroundXMax = 76f;
        public const float GroundZMin = -135f;
        public const float GroundZMax = 44f;
        public const float GroundWidth = GroundXMax - GroundXMin;   // 188 m
        public const float GroundDepth = GroundZMax - GroundZMin;   // 179 m
        public const float GroundCenterX = (GroundXMin + GroundXMax) * 0.5f; // −18 m
        public const float GroundCenterZ = (GroundZMin + GroundZMax) * 0.5f; // −45.5 m

        /// <summary>可玩区 / MapRules.World* 取景范围（U1）：x∈[−112, 76]、z∈[−58, 44]（188×102 m）。</summary>
        public const float ViewXMin = -112f;
        public const float ViewXMax = 76f;
        public const float ViewZMin = -58f;
        public const float ViewZMax = 44f;
        public const float ViewWidth = ViewXMax - ViewXMin;   // 188 m
        public const float ViewDepth = ViewZMax - ViewZMin;   // 102 m
        public const float ViewCenterX = (ViewXMin + ViewXMax) * 0.5f;
        public const float ViewCenterZ = (ViewZMin + ViewZMax) * 0.5f;

        /// <summary>实测图幅（冻结表 §3.4 末段）：x[−108.12, 72.02]（180.14 m 宽）× z[−54.93, 40.96]（95.89 m 深）。</summary>
        public static readonly CampusRect MapExtent = new(-108.12f, -54.93f, 72.02f, 40.96f);

        public static readonly CampusRect GroundBounds = new(GroundXMin, GroundZMin, GroundXMax, GroundZMax);
        public static readonly CampusRect ViewBounds = new(ViewXMin, ViewZMin, ViewXMax, ViewZMax);

        /// <summary>出生点：东门内龙门路中心线上（东门门线 z=36.89 内约 5.9 m），yaw 0 面向北 / 校园内。</summary>
        public const float SpawnX = 46.98f;
        public const float SpawnY = 1.0f;
        public const float SpawnZ = 31.0f;
        public const float SpawnYaw = 0f;
        public static readonly CampusPoint SpawnPoint = new(SpawnX, SpawnZ);

        // ──────────────────────────────────────────────────────────────
        // §3.1 建筑（21 栋；AABB / 中心 / 宽深逐项照抄冻结表）
        // ──────────────────────────────────────────────────────────────

        public static readonly CampusBuilding HuiWen = new(
            Id: BuildingId.HuiWen, Name: "汇文楼", Zone: CampusZone.Teaching,
            CenterX: 21.68f, CenterZ: 2.51f, Width: 24.00f, Depth: 4.23f,
            MinX: 9.68f, MaxX: 33.68f, MinZ: 0.39f, MaxZ: 4.63f,
            HeightHint: "16.2 m 沿用（图无高度标注；沿用 TeachingBuilding 16.2）",
            Note: "标尺本体：东西 123.64 px = 24.00 m；深 21.8 px（南缘被树冠压 0–0.5 px，±0.1 m）");

        public static readonly CampusBuilding HongWen = new(
            Id: BuildingId.HongWen, Name: "鸿文楼", Zone: CampusZone.Teaching,
            CenterX: -4.37f, CenterZ: 2.51f, Width: 24.43f, Depth: 4.31f,
            MinX: -16.58f, MaxX: 7.84f, MinZ: 0.36f, MaxZ: 4.67f,
            HeightHint: "沿用现有资产高度（图无）",
            Note: "东西 125.83 px；bbox 不含其南侧「心理咨询室」桃色气泡(y380–393)");

        public static readonly CampusBuilding TengWen = new(
            Id: BuildingId.TengWen, Name: "腾文楼", Zone: CampusZone.Teaching,
            CenterX: -30.30f, CenterZ: 2.51f, Width: 23.99f, Depth: 4.23f,
            MinX: -42.30f, MaxX: -18.30f, MinZ: 0.39f, MaxZ: 4.63f,
            HeightHint: "沿用现有资产高度（图无）",
            Note: "东西 123.60 px = 23.99 m（标尺复核）");

        public static readonly CampusBuilding Library = new(
            Id: BuildingId.Library, Name: "图书馆", Zone: CampusZone.Teaching,
            CenterX: -30.77f, CenterZ: -9.41f, Width: 20.77f, Depth: 6.79f,
            MinX: -41.15f, MaxX: -20.38f, MinZ: -12.80f, MaxZ: -6.01f,
            HeightHint: "沿用现有资产（图无）",
            Note: "L 形：主条 [349,456]×[289,312] = 20.77×4.46（z[−12.80,−8.34]）+ 南门廊台阶 [423,456]×[312,324] = 6.40×2.33（z[−8.34,−6.01]）",
            SubRects: new[]
            {
                new CampusRect(-41.15f, -12.80f, -20.38f, -8.34f), // 主条 20.77×4.46
                new CampusRect(-26.78f, -8.34f, -20.38f, -6.01f),  // 南门廊 6.40×2.33（西缘由表列宽 6.40 与东缘 −20.38 推得）
            });

        public static readonly CampusBuilding HouDe = new(
            Id: BuildingId.HouDe, Name: "厚德楼", Zone: CampusZone.Teaching,
            CenterX: -4.56f, CenterZ: -11.45f, Width: 29.70f, Depth: 4.27f,
            MinX: -19.41f, MaxX: 10.29f, MinZ: -13.58f, MaxZ: -9.31f,
            HeightHint: "图无（P4-2 示意 16 m，P1 不冻结）",
            Note: "矩形；南缘 y307 起为门前树列（树列不计入建筑）");

        public static readonly CampusBuilding ShangDe = new(
            Id: BuildingId.ShangDe, Name: "尚德楼", Zone: CampusZone.Teaching,
            CenterX: -49.21f, CenterZ: -14.45f, Width: 11.84f, Depth: 3.69f,
            MinX: -55.13f, MaxX: -43.29f, MinZ: -16.30f, MaxZ: -12.61f,
            HeightHint: "图无（高度待 P4-1 定稿）",
            Note: "矩形");

        public static readonly CampusBuilding SiDe = new(
            Id: BuildingId.SiDe, Name: "思德楼", Zone: CampusZone.Teaching,
            CenterX: -33.19f, CenterZ: -28.24f, Width: 33.00f, Depth: 4.08f,
            MinX: -49.69f, MaxX: -16.69f, MinZ: -30.27f, MaxZ: -26.20f,
            HeightHint: "图无（P4-2 示意 16 m）",
            Note: "矩形；图上红框(x302–481, y193–225)为后加标注，不计入占地");

        public static readonly CampusBuilding ZhiXing = new(
            Id: BuildingId.ZhiXing, Name: "知行楼", Zone: CampusZone.Teaching,
            CenterX: -3.49f, CenterZ: -27.56f, Width: 25.23f, Depth: 5.44f,
            MinX: -16.11f, MaxX: 9.12f, MinZ: -30.27f, MaxZ: -24.84f,
            HeightHint: "图无（P4-2 示意 12 m）",
            Note: "缺角：左段 x[478,512] 到 y218，右段 x[512,608] 到 y227（外接矩形含左下缺口）");

        public static readonly CampusBuilding MinXing = new(
            Id: BuildingId.MinXing, Name: "敏行楼", Zone: CampusZone.Teaching,
            CenterX: -85.41f, CenterZ: 9.13f, Width: 20.58f, Depth: 5.44f,
            MinX: -95.70f, MaxX: -75.12f, MinZ: 6.41f, MaxZ: 11.85f,
            HeightHint: "图无（P4-3 示意 15 m）",
            Note: "矩形");

        public static readonly CampusBuilding ZhiHua = new(
            Id: BuildingId.ZhiHua, Name: "智华楼", Zone: CampusZone.Teaching,
            CenterX: -87.93f, CenterZ: 19.32f, Width: 25.62f, Depth: 5.63f,
            MinX: -100.74f, MaxX: -75.12f, MinZ: 16.51f, MaxZ: 22.14f,
            HeightHint: "图无（P4-3 示意 18 m）",
            Note: "矩形");

        public static readonly CampusBuilding Gymnasium = new(
            Id: BuildingId.Gymnasium, Name: "体育馆", Zone: CampusZone.Sports,
            CenterX: -57.94f, CenterZ: 24.56f, Width: 25.04f, Depth: 4.85f,
            MinX: -70.46f, MaxX: -45.42f, MinZ: 22.14f, MaxZ: 26.99f,
            HeightHint: "图无（P4-3 示意 10 m）",
            Note: "与报告厅为同一桃色块 [198,327]×[469,519]，按两行文字中线 y=494 上下二分；下半为报告厅");

        public static readonly CampusBuilding LectureHall = new(
            Id: BuildingId.LectureHall, Name: "报告厅", Zone: CampusZone.Sports,
            CenterX: -57.94f, CenterZ: 29.41f, Width: 25.04f, Depth: 4.85f,
            MinX: -70.46f, MaxX: -45.42f, MinZ: 26.99f, MaxZ: 31.84f,
            HeightHint: "图无（P4-3 示意 8 m）",
            Note: "体育馆下半块；与体育馆共边 z=26.99（图上连体无间缝，P1-4 允许共边 / 复合体）");

        public static readonly CampusBuilding ServiceBuilding = new(
            Id: BuildingId.ServiceBuilding, Name: "服务大楼", Zone: CampusZone.Living,
            CenterX: 64.64f, CenterZ: -15.91f, Width: 14.75f, Depth: 12.03f,
            MinX: 57.26f, MaxX: 72.02f, MinZ: -21.93f, MaxZ: -9.89f,
            HeightHint: "图无层数（P2-6 草案 2 层 8 m，待核）",
            Note: "L 形：上横条 [856,932]×[242,272] = 14.75×5.82（z[−21.93,−16.10]）+ 西竖腿 [856,892]×[272,304] = 6.99×6.21（z[−16.10,−9.89]）；外接矩形含右下缺口；东墙 x=72.02=校园东界",
            SubRects: new[]
            {
                new CampusRect(57.26f, -21.93f, 72.02f, -16.10f), // 上横条 14.75×5.82
                new CampusRect(57.26f, -16.10f, 64.25f, -9.89f),  // 西竖腿 6.99×6.21
            });

        public static readonly CampusBuilding GuangMing = new(
            Id: BuildingId.GuangMing, Name: "光明院", Zone: CampusZone.Dormitory,
            CenterX: 39.11f, CenterZ: -34.45f, Width: 24.65f, Depth: 2.52f,
            MinX: 26.79f, MaxX: 51.44f, MinZ: -35.71f, MaxZ: -33.19f,
            HeightHint: "12 m / 4 层沿用（D7）",
            Note: "东西长条 127×13 px（可进宿舍，沿用 DormitoryBuilding 四层）");

        public static readonly CampusBuilding QianJin = new(
            Id: BuildingId.QianJin, Name: "前进院", Zone: CampusZone.Dormitory,
            CenterX: 39.11f, CenterZ: -48.91f, Width: 24.65f, Depth: 2.33f,
            MinX: 26.79f, MaxX: 51.44f, MinZ: -50.07f, MaxZ: -47.75f,
            HeightHint: "图无（P4-4 示意 10 m）",
            Note: "东西长条 127×12 px");

        public static readonly CampusBuilding XiangYang1 = new(
            Id: BuildingId.XiangYang1, Name: "向阳院 1", Zone: CampusZone.Dormitory,
            CenterX: -33.29f, CenterZ: -34.45f, Width: 33.19f, Depth: 4.08f,
            MinX: -49.89f, MaxX: -16.69f, MinZ: -36.49f, MaxZ: -32.41f,
            HeightHint: "图无（P4-4 共用 kit）",
            Note: "东西长条 171×21 px");

        public static readonly CampusBuilding XiangYang2 = new(
            Id: BuildingId.XiangYang2, Name: "向阳院 2", Zone: CampusZone.Dormitory,
            CenterX: 5.24f, CenterZ: -34.45f, Width: 33.00f, Depth: 4.08f,
            MinX: -11.26f, MaxX: 21.74f, MinZ: -36.49f, MaxZ: -32.41f,
            HeightHint: "图无",
            Note: "东西长条 170×21 px");

        public static readonly CampusBuilding HongZhuan2 = new(
            Id: BuildingId.HongZhuan2, Name: "红专院 2", Zone: CampusZone.Dormitory,
            CenterX: -63.96f, CenterZ: -31.73f, Width: 17.28f, Depth: 4.08f,
            MinX: -72.60f, MaxX: -55.32f, MinZ: -33.77f, MaxZ: -29.69f,
            HeightHint: "图无",
            Note: "89×21 px");

        public static readonly CampusBuilding HongZhuan1 = new(
            Id: BuildingId.HongZhuan1, Name: "红专院 1", Zone: CampusZone.Dormitory,
            CenterX: -64.74f, CenterZ: -18.63f, Width: 15.72f, Depth: 5.05f,
            MinX: -72.60f, MaxX: -56.87f, MinZ: -21.15f, MaxZ: -16.10f,
            HeightHint: "图无",
            Note: "主条 [187,268]×[246,266] = 15.72×3.88 + 底部左右两脚（x187–201、x255–267 伸至 y272），中段内凹");

        public static readonly CampusBuilding TalentNorth = new(
            Id: BuildingId.TalentNorth, Name: "人才楼（北）", Zone: CampusZone.Dormitory,
            CenterX: -84.63f, CenterZ: -31.73f, Width: 17.47f, Depth: 4.08f,
            MinX: -93.37f, MaxX: -75.90f, MinZ: -33.77f, MaxZ: -29.69f,
            HeightHint: "图无（P4-4 约 16×8×10）",
            Note: "90×21 px");

        public static readonly CampusBuilding TalentSouth = new(
            Id: BuildingId.TalentSouth, Name: "人才楼（南）", Zone: CampusZone.Dormitory,
            CenterX: -84.63f, CenterZ: -24.94f, Width: 17.47f, Depth: 4.08f,
            MinX: -93.37f, MaxX: -75.90f, MinZ: -26.98f, MaxZ: -22.90f,
            HeightHint: "图无",
            Note: "90×21 px");

        /// <summary>§3.1 全部 21 栋建筑（顺序同冻结表）。</summary>
        public static readonly IReadOnlyList<CampusBuilding> Buildings = new[]
        {
            HuiWen, HongWen, TengWen, Library, HouDe, ShangDe, SiDe, ZhiXing,
            MinXing, ZhiHua, Gymnasium, LectureHall, ServiceBuilding, GuangMing,
            QianJin, XiangYang1, XiangYang2, HongZhuan2, HongZhuan1, TalentNorth, TalentSouth,
        };

        // ──────────────────────────────────────────────────────────────
        // §3.2 场地 / 景观 / 水体 / 场地设施 rect（冻结表逐行 17 条）
        //   注：冻结表 §3.2 表头写「共 18 条」，但表体实为 17 行（与
        //   reports/relayout_measure.py 的 RECTS 17 条一致）；此处不虚构第
        //   18 条，差 1 已在 P1-2 报告登记待验收方确认。
        // ──────────────────────────────────────────────────────────────

        public static readonly CampusArea Track = new(
            Id: AreaId.Track, Name: "田径场", Kind: CampusAreaKind.SportsField, Zone: CampusZone.Sports,
            CenterX: 0.00f, CenterZ: 20.00f, Width: 76.87f, Depth: 25.23f,
            MinX: -38.43f, MaxX: 38.43f, MinZ: 7.38f, MaxZ: 32.62f,
            Note: "含直道外沿：红色跑道外接矩形 396×130 px；环形跑道本体外沿 x[373,753]=73.76 m 宽；顶部红带（含 100 m 直道外沿）y393–416 与环形一体。对比草案 54×28：中心 (0,20) 一致、尺寸以图为准");

        public static readonly CampusArea Ponds = new(
            Id: AreaId.Ponds, Name: "两方池塘", Kind: CampusAreaKind.Water, Zone: CampusZone.Landscape,
            CenterX: -29.60f, CenterZ: -17.66f, Width: 23.10f, Depth: 8.54f,
            MinX: -41.15f, MaxX: -18.05f, MinZ: -21.93f, MaxZ: -13.39f,
            Note: "浅蓝圆角块 119×44 px，内含两处塘形（左「池」右「塘」）；对比草案 12×6");

        public static readonly CampusArea TaoliYuan = new(
            Id: AreaId.TaoliYuan, Name: "桃李园", Kind: CampusAreaKind.Garden, Zone: CampusZone.Landscape,
            CenterX: -3.11f, CenterZ: -17.46f, Width: 27.56f, Depth: 5.82f,
            MinX: -16.89f, MaxX: 10.68f, MinZ: -20.38f, MaxZ: -14.55f,
            Note: "主绿篱两段 x[474,545]、[554,615]；北侧另两条小绿篱 x[496,542]、[580,625]，y[229,236]（不并入主 rect）");

        public static readonly CampusArea GuihuaYuan = new(
            Id: AreaId.GuihuaYuan, Name: "桂花园", Kind: CampusAreaKind.Garden, Zone: CampusZone.Landscape,
            CenterX: -4.76f, CenterZ: -1.55f, Width: 75.51f, Depth: 2.72f,
            MinX: -42.51f, MaxX: 33.00f, MinZ: -2.91f, MaxZ: -0.19f,
            Note: "6 段各 56×14 px，起 x=342/410/477/546/611/676，依次标「桂/花/园/桂/花/园」；位于蓝田路与三栋教学楼之间");

        public static readonly CampusArea FutsalCourt = new(
            Id: AreaId.FutsalCourt, Name: "五人制足球场", Kind: CampusAreaKind.SportsField, Zone: CampusZone.Sports,
            CenterX: -87.54f, CenterZ: 26.31f, Width: 16.69f, Depth: 5.63f,
            MinX: -95.89f, MaxX: -79.20f, MinZ: 23.49f, MaxZ: 29.12f,
            Note: "绿色球场 86×29 px");

        public static readonly CampusArea WestBasketball1 = new(
            Id: AreaId.WestBasketball1, Name: "西侧篮球场 1", Kind: CampusAreaKind.SportsField, Zone: CampusZone.Sports,
            CenterX: -62.80f, CenterZ: 14.86f, Width: 6.02f, Depth: 6.79f,
            MinX: -65.80f, MaxX: -59.79f, MinZ: 11.46f, MaxZ: 18.25f,
            Note: "31×35 px，两人制半场式图标");

        public static readonly CampusArea WestBasketball2 = new(
            Id: AreaId.WestBasketball2, Name: "西侧篮球场 2", Kind: CampusAreaKind.SportsField, Zone: CampusZone.Sports,
            CenterX: -52.90f, CenterZ: 14.86f, Width: 6.02f, Depth: 6.79f,
            MinX: -55.90f, MaxX: -49.89f, MinZ: 11.46f, MaxZ: 18.25f,
            Note: "31×35 px，两人制半场式图标（同西侧篮球场 1）");

        public static readonly CampusArea SouthBasketball1 = new(
            Id: AreaId.SouthBasketball1, Name: "南沿篮球场 1", Kind: CampusAreaKind.SportsField, Zone: CampusZone.Sports,
            CenterX: -21.64f, CenterZ: 37.96f, Width: 6.02f, Depth: 5.24f,
            MinX: -24.65f, MaxX: -18.63f, MinZ: 35.33f, MaxZ: 40.58f,
            Note: "图上「篮」字场，31×27 px");

        public static readonly CampusArea SouthBasketball2 = new(
            Id: AreaId.SouthBasketball2, Name: "南沿篮球场 2", Kind: CampusAreaKind.SportsField, Zone: CampusZone.Sports,
            CenterX: -13.59f, CenterZ: 37.96f, Width: 5.82f, Depth: 5.24f,
            MinX: -16.50f, MaxX: -10.68f, MinZ: 35.33f, MaxZ: 40.58f,
            Note: "图上「球」字场，30×27 px");

        public static readonly CampusArea SouthBasketball3 = new(
            Id: AreaId.SouthBasketball3, Name: "南沿篮球场 3", Kind: CampusAreaKind.SportsField, Zone: CampusZone.Sports,
            CenterX: -5.82f, CenterZ: 37.96f, Width: 5.82f, Depth: 5.24f,
            MinX: -8.74f, MaxX: -2.91f, MinZ: 35.33f, MaxZ: 40.58f,
            Note: "图上「场」字场，30×27 px；田径场南沿共 3 块篮球场（计划草案写 ×2，以图为准）");

        public static readonly CampusArea PickleballCourt = new(
            Id: AreaId.PickleballCourt, Name: "匹克球场", Kind: CampusAreaKind.SportsField, Zone: CampusZone.Sports,
            CenterX: 6.60f, CenterZ: 37.96f, Width: 13.20f, Depth: 6.02f,
            MinX: 0.00f, MaxX: 13.20f, MinZ: 34.95f, MaxZ: 40.96f,
            Note: "蓝色场地 68×31 px；图上新增要素（计划未列，U5 纳入）");

        public static readonly CampusArea VolleyballCourt = new(
            Id: AreaId.VolleyballCourt, Name: "排球场", Kind: CampusAreaKind.SportsField, Zone: CampusZone.Sports,
            CenterX: 18.93f, CenterZ: 38.44f, Width: 9.51f, Depth: 5.05f,
            MinX: 14.17f, MaxX: 23.68f, MinZ: 35.92f, MaxZ: 40.96f,
            Note: "红框绿场 49×26 px");

        public static readonly CampusArea BikeShed = new(
            Id: AreaId.BikeShed, Name: "非机动车棚", Kind: CampusAreaKind.Facility, Zone: CampusZone.Living,
            CenterX: 59.11f, CenterZ: 21.46f, Width: 13.39f, Depth: 25.43f,
            MinX: 52.41f, MaxX: 65.80f, MinZ: 8.74f, MaxZ: 34.17f,
            Note: "灰色场地 69×131 px，四周及内部画有树冠点，边界 ±0.6 m；图上替换旧「停车场」（草案 x[24,38]×z[10,28] 作废）");

        public static readonly CampusArea NortheastWater = new(
            Id: AreaId.NortheastWater, Name: "东北水体", Kind: CampusAreaKind.Water, Zone: CampusZone.Landscape,
            CenterX: 41.83f, CenterZ: -20.47f, Width: 29.70f, Depth: 21.16f,
            MinX: 26.98f, MaxX: 56.68f, MinZ: -31.05f, MaxZ: -9.89f,
            Note: "含栈桥：浅蓝水面 153×109 px；栈桥折线见 Bridge；东缘距服务大楼西墙仅 4 px≈0.78 m（U3 不设通行验收）；图上新增要素（U5 纳入）");

        public static readonly CampusArea ReadingCorridor = new(
            Id: AreaId.ReadingCorridor, Name: "阅读长廊", Kind: CampusAreaKind.Facility, Zone: CampusZone.Landscape,
            CenterX: 41.15f, CenterZ: -31.73f, Width: 26.40f, Depth: 2.14f,
            MinX: 27.95f, MaxX: 54.35f, MinZ: -32.80f, MaxZ: -30.66f,
            Note: "光明院南、东北水体北的细线框长廊 136×11 px；只记录，不新增 interior");

        public static readonly CampusArea AlumniPlaza = new(
            Id: AreaId.AlumniPlaza, Name: "校友广场", Kind: CampusAreaKind.Facility, Zone: CampusZone.Landscape,
            CenterX: 40.08f, CenterZ: 0.69f, Width: 10.68f, Depth: 7.57f,
            MinX: 34.75f, MaxX: 45.42f, MinZ: -3.10f, MaxZ: 4.47f,
            Note: "圆形花坛外圈 / 椭圆环 55×39 px：外圈绿篱 + 白色环路 + 中心花坛；标注「校友广场」在 y328–337, x752–812；东缘 x=45.42 贴龙门路西缘");

        public static readonly CampusArea ConfuciusBase = new(
            Id: AreaId.ConfuciusBase, Name: "孔子雕像底座", Kind: CampusAreaKind.Facility, Zone: CampusZone.Landscape,
            CenterX: 46.20f, CenterZ: -7.18f, Width: 6.21f, Depth: 3.49f,
            MinX: 43.09f, MaxX: 49.30f, MinZ: -8.92f, MaxZ: -5.43f,
            Note: "灰色底座方块 32×18 px；雕像点坐标见 ConfuciusStatue（45.81, −7.56）");

        /// <summary>§3.2 全部 17 条场地 / 景观 / 水体 / 场地设施 rect（顺序同冻结表）。</summary>
        public static readonly IReadOnlyList<CampusArea> Areas = new[]
        {
            Track, Ponds, TaoliYuan, GuihuaYuan, FutsalCourt,
            WestBasketball1, WestBasketball2,
            SouthBasketball1, SouthBasketball2, SouthBasketball3,
            PickleballCourt, VolleyballCourt, BikeShed,
            NortheastWater, ReadingCorridor, AlumniPlaza, ConfuciusBase,
        };

        // ──────────────────────────────────────────────────────────────
        // §3.2.1 点位（4 个）
        // ──────────────────────────────────────────────────────────────

        public static readonly CampusLandmark ConfuciusStatue = new(
            LandmarkId.ConfuciusStatue, "孔子雕像", 45.81f, -7.56f,
            "铜像图标中心（底座灰块 783–815 × 309–327，见 ConfuciusBase）");

        public static readonly CampusLandmark EastGateIcon = new(
            LandmarkId.EastGateIcon, "东门门楼图标", 52.60f, 34.07f,
            "红色门楼图标 x[825,839]×y[523,538]，在开口东侧");

        public static readonly CampusLandmark WestGateIcon = new(
            LandmarkId.WestGateIcon, "西门门楼图标", -76.38f, 34.17f,
            "红色门楼图标 x[159,176]×y[524,538]，在西南斜墙边");

        public static readonly CampusLandmark JinxiuPavilion = new(
            LandmarkId.JinxiuPavilion, "锦绣亭", 25.82f, -8.15f,
            "圆亭图标中心；文字「锦绣亭」x[672,710], y[303,313]；图上新增要素（U5 纳入）");

        /// <summary>§3.2.1 全部 4 个点位（顺序同冻结表）。</summary>
        public static readonly IReadOnlyList<CampusLandmark> Points = new[]
        {
            ConfuciusStatue, EastGateIcon, WestGateIcon, JinxiuPavilion,
        };

        // ──────────────────────────────────────────────────────────────
        // §3.3 道路 / 通道（5 条；图上均未绘路缘线，按两侧地物边界量取）
        //   ExemptFrom3mGate=true：U4 / U5 裁决「按图既有宽度验收，
        //   ≥3 m 通用验收线不套用于教学南步道与示意道路（继春路 / 风通路）」。
        // ──────────────────────────────────────────────────────────────

        public static readonly CampusRoad LongMenRoad = new(
            RoadId.LongMen, "龙门路", RoadAxis.NorthSouth,
            CenterLine: 46.98f, Width: 3.11f, Start: 4.28f, End: 36.89f,
            ExemptFrom3mGate: false,
            Note: "南北向主干道：像素带 x[795,811]×y[377,545]；西缘=校友广场/桂花园东侧树列(x795)，东缘=车棚西侧树列(x811)；北起校友广场南缘(z=4.28)，南至东门门线(z=36.89)，长 32.61 m；穿广场段 y338–377 并入校友广场；中心线 x=46.98 落在东门开口内（距西缘 1.56 / 东缘 3.68 m）");

        public static readonly CampusRoad LanTianRoad = new(
            RoadId.LanTian, "蓝田路", RoadAxis.EastWest,
            CenterLine: -4.46f, Width: 3.11f, Start: -41.15f, End: 45.42f,
            ExemptFrom3mGate: false,
            Note: "东西向：像素带 x[349,795]×y[324,340]；北缘=图书馆南门廊底/厚德楼门前树列以南(y324)，南缘=桂花园北缘(y340)；西端=图书馆西墙 x=−41.15，东端=龙门路西缘 x=45.42，长 86.57 m；含树列前场总宽 33 px≈6.41 m 不计入车行道带；东端北角与孔子底座在 x[783,795]×y[324,327] 有约 2.3×0.6 m 角部贴叠（P1-3 碰撞需扣角）");

        public static readonly CampusRoad TeachingSouthWalk = new(
            RoadId.TeachingSouthWalk, "三栋教学楼南侧步道", RoadAxis.EastWest,
            CenterLine: 6.02f, Width: 2.72f, Start: -42.32f, End: 33.78f,
            ExemptFrom3mGate: true,
            Note: "东西向：像素带 x[343,735]×y[379,393]；北缘=三栋教学楼南墙(y≈379)，南缘=田径场北外沿(y393)；x 起腾文楼西墙 −42.32、止汇文楼东墙 33.78，长 76.10 m；净宽 2.72 m < 3 m 验收线（U4：按图 2.72 m，放宽 ≥3 m 验收线，不套用于本步道）");

        public static readonly CampusRoad JiChunRoad = new(
            RoadId.JiChun, "继春路", RoadAxis.EastWest,
            CenterLine: -24.16f, Width: 4.08f, Start: -50.66f, End: -16.89f,
            ExemptFrom3mGate: true,
            Note: "东西向次要道路（图上未绘路缘，示意）：像素带 x[300,474]×y[220,241]；北缘=思德楼南墙(y220)，南缘=池塘蓝块北缘(y241)；西起尚德楼北侧、东至桃李园西缘，长 33.77 m；U5：作示意道路，不作 ≥3 m 校验");

        public static readonly CampusRoad FengTongRoad = new(
            RoadId.FengTong, "风通路", RoadAxis.NorthSouth,
            CenterLine: 14.17f, Width: 5.44f, Start: -23.87f, End: -5.62f,
            ExemptFrom3mGate: true,
            Note: "南北向次要道路（图上未绘路缘，示意）：像素带 x[620,648]×y[232,326]；西缘=知行楼/桃李园东缘(x≈616–625)，东缘=灰块西缘(x653)；北接继春路/蓝田路，南抵校友广场北，长 18.25 m；名称：图上竖排绿字首字被红箭头遮挡（首字「风/凤」待核），按 U5 裁决暂记「风通路」；不作 ≥3 m 校验；风通路东侧 4 个文字不可辨灰块不建");

        /// <summary>§3.3 全部 5 条道路 / 通道（顺序：龙门、蓝田、教学南步道、继春、风通）。</summary>
        public static readonly IReadOnlyList<CampusRoad> Roads = new[]
        {
            LongMenRoad, LanTianRoad, TeachingSouthWalk, JiChunRoad, FengTongRoad,
        };

        // ──────────────────────────────────────────────────────────────
        // §3.4 校门（2 个）
        // ──────────────────────────────────────────────────────────────

        /// <summary>东门开口 x 范围下界（45.42）。</summary>
        public const float EastGateMinX = 45.42f;
        /// <summary>东门开口 x 范围上界（50.66）。</summary>
        public const float EastGateMaxX = 50.66f;
        /// <summary>东门开口宽 5.24 m（27 px）。</summary>
        public const float EastGateWidth = 5.24f;
        /// <summary>东门门线 z=36.89（南界 y=545）。</summary>
        public const float EastGateLineZ = 36.89f;
        /// <summary>东门开口中心 x=48.04。</summary>
        public const float EastGateCenterX = 48.04f;
        /// <summary>东门开口中心 z=36.89。</summary>
        public const float EastGateCenterZ = 36.89f;

        /// <summary>西门开口 x 范围下界（−78.03）。</summary>
        public const float WestGateMinX = -78.03f;
        /// <summary>西门开口 x 范围上界（−74.73）。</summary>
        public const float WestGateMaxX = -74.73f;
        /// <summary>西门开口宽 3.30 m（17 px）。</summary>
        public const float WestGateWidth = 3.30f;
        /// <summary>西门门线 z=35.72（西南斜墙 y≈539）。</summary>
        public const float WestGateLineZ = 35.72f;
        /// <summary>西门开口中心 x=−76.38。</summary>
        public const float WestGateCenterX = -76.38f;
        /// <summary>西门开口中心 z=35.72。</summary>
        public const float WestGateCenterZ = 35.72f;

        /// <summary>
        /// 门体占位进深（非冻结，2.5 m）：冻结表 §3.4 只给门线 z，不含门体进深；
        /// 仅供 MapRules.GateDepth / MapPanel 画门矩形与占位示意，P2-1 东门组件落位时定稿。
        /// </summary>
        public const float EastGateMarkerDepth = 2.5f;

        // ──────────────────────────────────────────────────────────────
        // P1-3 骨架碰撞占位派生常量（**非冻结**：冻结表只冻结平面坐标 / 通道宽 /
        // 门洞开口；以下为碰撞骨架占位尺寸，P2-1 / P3-1 / P3-6 / P4 随真实墙体与
        // 体量定稿后可调。集中在此，CampusSpike 不写魔法数。）
        // ──────────────────────────────────────────────────────────────

        /// <summary>道路碰撞面层厚（非冻结，0.06 m，沿用旧 MainRoad_Collider 顶面 0.06 口径）。</summary>
        public const float RoadColliderThickness = 0.06f;
        /// <summary>道路碰撞面层顶面 y（非冻结；面层落在地面 0.00 之上 6 cm，胶囊可正常跨过）。</summary>
        public const float RoadColliderTopY = 0.06f;
        /// <summary>建筑占位碰撞底面 y（地面 0.00）。</summary>
        public const float BuildingPlaceholderBaseY = 0.0f;
        /// <summary>建筑占位碰撞顶面 y（非冻结占位 20 m；高度不在冻结范围，P4-1 定稿后随真实体量收紧）。</summary>
        public const float BuildingPlaceholderTopY = 20.0f;
        /// <summary>校门门洞侧柱占位宽（非冻结，1.2 m；P2-1 东门 / P3-6 围墙定稿）。</summary>
        public const float GateJambPlaceholderWidth = 1.2f;
        /// <summary>校门门洞侧柱占位进深（非冻结，0.6 m；沿 z 方向）。</summary>
        public const float GateJambPlaceholderDepth = 0.6f;
        /// <summary>校门门洞侧柱占位高（非冻结，2.6 m，沿用旧围墙高）。</summary>
        public const float GateJambPlaceholderHeight = 2.6f;

        /// <summary>
        /// P1-3 派生辅助：蓝田路碰撞轮廓（**扣北东角**）。
        /// 蓝田路带 Bounds x[−41.15,45.42] × z[−6.015,−2.905] 与孔子雕像底座
        /// x[43.09,49.30] × z[−8.92,−5.43] 在 x[43.09,45.42] × z[−6.015,−5.43]
        /// （约 2.33×0.585 m）相叠（冻结表 §3.3 备注「P1-3 碰撞需扣角」）→ 该角不纳入道路碰撞：
        /// <paramref name="main"/> = 整宽南段 z[−5.43,−2.905]，<paramref name="northStrip"/> =
        /// x[−41.15,43.09] × z[−6.015,−5.43]，两者面积和 = 道路带面积 − 扣角面积。
        /// 若两矩形不相交（防御），退化为整带单矩形（<paramref name="northStrip"/> 为 default）。
        /// </summary>
        public static void GetLanTianRoadCollisionRects(out CampusRect main, out CampusRect northStrip)
        {
            CampusRect road = LanTianRoad.Bounds;
            CampusRect baseRect = ConfuciusBase.Bounds;
            bool overlap = baseRect.MaxX > road.MinX && baseRect.MinX < road.MaxX
                           && baseRect.MaxZ > road.MinZ && baseRect.MinZ < road.MaxZ;
            if (!overlap)
            {
                main = road;
                northStrip = default;
                return;
            }

            float notchZ = baseRect.MaxZ;          // −5.43（底座南缘，落在道路带 z 内）
            float notchX = baseRect.MinX;          // 43.09（底座西缘，落在道路带 x 内）
            if (notchX > road.MaxX) notchX = road.MaxX;
            main = new CampusRect(road.MinX, notchZ, road.MaxX, road.MaxZ);
            northStrip = new CampusRect(road.MinX, road.MinZ, notchX, notchZ);
        }

        public static readonly CampusGate EastGate = new(
            GateId.East, "东门",
            MinX: EastGateMinX, MaxX: EastGateMaxX, Width: EastGateWidth,
            LineZ: EastGateLineZ, CenterX: EastGateCenterX, CenterZ: EastGateCenterZ,
            Note: "开口 x[45.42, 50.66]（像素 x[795,822] × y=545，27 px = 5.24 m）= 龙门路西缘 x795 至门楼图标西缘 x822；门线 z=36.89（南界 y545）；中心 (48.04, 36.89)；门楼图标 (52.60, 34.07) 在开口东侧");

        public static readonly CampusGate WestGate = new(
            GateId.West, "西门",
            MinX: WestGateMinX, MaxX: WestGateMaxX, Width: WestGateWidth,
            LineZ: WestGateLineZ, CenterX: WestGateCenterX, CenterZ: WestGateCenterZ,
            Note: "开口 x[−78.03, −74.73]（像素 x[159,176] × y=539，17 px = 3.30 m）= 门楼图标及西南斜墙开口；门线 z=35.72（斜墙 y≈539，墙线 y=511+0.177x）；中心 (−76.38, 35.72)；门楼图标 (−76.38, 34.17)");

        /// <summary>§3.4 两个校门开口（东门、西门）。</summary>
        public static readonly IReadOnlyList<CampusGate> Gates = new[] { EastGate, WestGate };

        // ──────────────────────────────────────────────────────────────
        // P2-1 东门附属派生锚点（**非冻结**）
        //   图上无传达室，属语义锚，非冻结坐标：冻结表只冻结东门开口
        //   x[45.42,50.66]、门线 z=36.89、中心 (48.04,36.89) 与门楼图标点
        //   (52.60,34.07)；以下锚点/资产落位一律由 EastGate* + 门楼图标派生，
        //   供 CampusSpike / MapRules.GuardRoom* / P1a / xUnit 共用。
        //   P3-1（全地面铺装）/ P3-6（围墙门柱）/ P5-1（地图重接）可复核或替换。
        // ──────────────────────────────────────────────────────────────

        /// <summary>东门门楼（gate_campus.glb）落位中心 x（= 开口中心 48.04）。</summary>
        public const float EastGateModelX = EastGateCenterX;
        /// <summary>东门门楼落位门线 z（= 36.89，朝南：门外 +z）。</summary>
        public const float EastGateModelZ = EastGateLineZ;
        /// <summary>门楼视觉左右外沿半宽（gate_campus.glb GateStone AABB x±5.06，资产尺寸非冻结）。</summary>
        public const float EastGateArchHalfWidth = 5.06f;
        /// <summary>门楼石柱内沿半宽（GateStone 净开口 x±3.74 = 7.48 m；包住冻结开口 5.24 m，柱脚不侵入开口）。</summary>
        public const float EastGateArchClearHalfWidth = 3.74f;
        /// <summary>门楼门灯相对开口中心的 x 偏移（BuildGateLamps 原 ±4.4，落在两根石柱柱顶）。</summary>
        public const float EastGateLampOffsetX = 4.4f;
        /// <summary>门楼门灯高度 y（原 4.62，柱顶 4.57 之上）。</summary>
        public const float EastGateLampY = 4.62f;

        /// <summary>传达室（GuardRoom）体量：沿用旧 4×3×2.6 m（图上无传达室，属语义锚，非冻结坐标）。</summary>
        public const float GatehouseWidth = 4.0f;
        public const float GatehouseDepth = 3.0f;
        public const float GatehouseHeight = 2.6f;
        /// <summary>传达室中心 x = 开口东缘外 0.44 m + 半宽 2.0 = 53.10（不压开口 x[45.42,50.66]；檐口 4.7 宽仍 > 50.66）。</summary>
        public const float GatehouseCenterX = EastGateMaxX + 0.44f + GatehouseWidth * 0.5f; // 53.10
        /// <summary>传达室中心 z = 门线内侧 2.89 m = 34.00（南墙距门线 1.39 m、檐口距门线 1.04 m；含门楼图标点 (52.60,34.07)）。</summary>
        public const float GatehouseCenterZ = EastGateLineZ - 2.89f; // 34.00
        public const float GatehouseMinX = GatehouseCenterX - GatehouseWidth * 0.5f; // 51.10
        public const float GatehouseMaxX = GatehouseCenterX + GatehouseWidth * 0.5f; // 55.10
        public const float GatehouseMinZ = GatehouseCenterZ - GatehouseDepth * 0.5f; // 32.50
        public const float GatehouseMaxZ = GatehouseCenterZ + GatehouseDepth * 0.5f; // 35.50
        public static readonly CampusRect GatehouseBounds = new(GatehouseMinX, GatehouseMinZ, GatehouseMaxX, GatehouseMaxZ);

        /// <summary>传达室柜台（Gatehouse_Counter_Body）尺寸：沿用旧 3.2×0.9×0.5（非冻结）。</summary>
        public const float GatehouseCounterWidth = 3.2f;
        public const float GatehouseCounterHeight = 0.9f;
        public const float GatehouseCounterDepth = 0.5f;
        /// <summary>柜台中心：传达室北墙内侧（旧室心位移 (0, 0.45, −1.2) → 新址 (53.10, 0.45, 32.80)）。</summary>
        public const float GatehouseCounterX = GatehouseCenterX;
        public const float GatehouseCounterY = GatehouseCounterHeight * 0.5f;
        public const float GatehouseCounterZ = GatehouseCenterZ - 1.2f;
        public const float GatehouseCounterMinX = GatehouseCounterX - GatehouseCounterWidth * 0.5f; // 51.50
        public const float GatehouseCounterMaxX = GatehouseCounterX + GatehouseCounterWidth * 0.5f; // 54.70
        public const float GatehouseCounterMinZ = GatehouseCounterZ - GatehouseCounterDepth * 0.5f; // 32.55
        public const float GatehouseCounterMaxZ = GatehouseCounterZ + GatehouseCounterDepth * 0.5f; // 33.05
        public static readonly CampusRect GatehouseCounterBounds = new(
            GatehouseCounterMinX, GatehouseCounterMinZ, GatehouseCounterMaxX, GatehouseCounterMaxZ);

        /// <summary>传达室门牌（南墙外朝校门 +z）：旧室心位移 (0, 2.25, +1.56)。</summary>
        public const float GatehouseSignX = GatehouseCenterX;
        public const float GatehouseSignY = 2.25f;
        public const float GatehouseSignZ = GatehouseCenterZ + 1.56f;
        /// <summary>传达室室内灯高度 y（室内中心）。</summary>
        public const float GatehouseLightY = 2.3f;
        /// <summary>家书（窗台拾取）：旧室心位移 (+0.4, 1.05, −1.9) → 新址 (53.50, 1.05, 32.10)。</summary>
        public const float GatehouseLetterX = GatehouseCenterX + 0.4f;
        public const float GatehouseLetterY = 1.05f;
        public const float GatehouseLetterZ = GatehouseCenterZ - 1.9f;
        /// <summary>包裹取物立柱（北墙外）：旧室心位移 (+0.9, 0, −2.4) → 新址 (54.00, 0, 31.60)。</summary>
        public const float GatehouseParcelX = GatehouseCenterX + 0.9f;
        public const float GatehouseParcelZ = GatehouseCenterZ - 2.4f;
        /// <summary>site_gatehouse_furniture.glb 顶点烘焙的旧传达室中心 (12, −3)：仅作平移偏移基准，非布局坐标。</summary>
        public const float GatehouseFurnitureBakedOriginX = 12f;
        public const float GatehouseFurnitureBakedOriginZ = -3f;

        /// <summary>矮门柱（SouthGate_PostL，含柱帽/柱础/灯头）在开口西缘外：柱帽半宽 0.55 + 0.02 余量 → x=44.85；旧例在门线外 1.5 m。</summary>
        public const float SouthGatePostLX = EastGateMinX - 0.57f;
        public const float SouthGatePostLZ = EastGateLineZ + 1.5f;
        /// <summary>名碑（SouthGate_NamePylon 1.7×1.7，柱座 2.02）在门楼东柱外：门楼外沿 53.10 + 净距 0.24 + 座半宽 1.01 = 54.35。</summary>
        public const float SouthGateNamePylonX = EastGateCenterX + EastGateArchHalfWidth + 0.24f + 1.01f;
        public const float SouthGateNamePylonZ = EastGateLineZ;
        /// <summary>右柱占位（隐藏视觉、仅碰撞）贴开口东缘外：中心 = 开口东缘 + 0.45（盒宽 0.8 → 东缘外 0.05 m 起，不触开口）。</summary>
        public const float SouthGatePostRX = EastGateMaxX + 0.45f;
        public const float SouthGatePostRZ = EastGateLineZ;
        public const float SouthGateBeamX = EastGateCenterX;
        public const float SouthGateBeamY = 3.5f;
        public const float SouthGateBeamZ = EastGateLineZ;
        /// <summary>铁栅（SouthGate_IronPanel 2.55 宽）贴门楼西柱外：西柱外沿 42.98 − 0.105 缝 − 半宽 1.275 = 41.60；旧例略偏门外 +0.15。</summary>
        public const float SouthGateIronX = EastGateCenterX - EastGateArchHalfWidth - 0.105f - 1.275f;
        public const float SouthGateIronZ = EastGateLineZ + 0.15f;
        /// <summary>校门石材冷天光（旧相对门心 (−1, 7.5, +2)，门外 +z）。</summary>
        public const float SouthGateCoolFillX = EastGateCenterX - 1f;
        public const float SouthGateCoolFillY = 7.5f;
        public const float SouthGateCoolFillZ = EastGateLineZ + 2f;
        /// <summary>名碑竖排字位（旧相对名碑 +z 0.86；Label3D 保留但 Visible=false）。</summary>
        public const float SouthGateVerticalNameZ = EastGateLineZ + 0.86f;
        /// <summary>site_south_gate_stone.glb 四件柱帽/柱基烘焙的旧世界坐标（相对旧南门原点）：仅作对齐偏移基准，非布局坐标。</summary>
        public const float SouthGateStoneBakedPostLX = -8.0f;
        public const float SouthGateStoneBakedPostLZ = 1.5f;
        public const float SouthGateStoneBakedNameX = 6.2f;
        public const float SouthGateStoneBakedNameZ = 0f;

        /// <summary>门外地坪（gate_apron.glb 28×18，pivot 底面中心）：旧例中心在门线外 +9 m。</summary>
        public const float EastGateApronCenterX = EastGateCenterX;
        public const float EastGateApronCenterZ = EastGateLineZ + 9f; // 45.89
        /// <summary>地坪落位 y（板顶/缘石顶 y=0.00，与 Ground_Collider 顶面齐平；不高于碰撞面）。</summary>
        public const float EastGateApronY = -0.14f;
        /// <summary>门外路续接（Vis_GateApronRoad 7×18）：与地坪同中心，旧例 y=0.02。</summary>
        public const float EastGateApronRoadY = 0.02f;
        /// <summary>远处校外地面（Vis_GateOuterGround 220×160）：旧例中心在门线外 +98 m（南沿接门外地坪外缘）。</summary>
        public const float EastGateOuterGroundY = -0.11f;
        public const float EastGateOuterGroundCenterZ = EastGateLineZ + 98f; // 134.89

        /// <summary>东门门前局部地坪补丁（P2-1 临时非冻结）：x 与门外地坪同宽 28 m（34.04..62.04），
        /// z 从旧 Ground 视觉上界 35.00 接到东门门线 36.89；顶面 0.00 = Ground_Collider 顶面。
        /// 全校园 188×179 视觉地面重铺属 P3-1（由 P3-1 决定保留或替换）。</summary>
        public const float GateGroundPatchMinX = EastGateCenterX - 14f; // 34.04
        public const float GateGroundPatchMaxX = EastGateCenterX + 14f; // 62.04
        public const float GateGroundPatchMinZ = 35f;
        public const float GateGroundPatchMaxZ = EastGateLineZ;         // 36.89
        public const float GateGroundPatchTopY = 0f;
        public static readonly CampusRect GateGroundPatchBounds = new(
            GateGroundPatchMinX, GateGroundPatchMinZ, GateGroundPatchMaxX, GateGroundPatchMaxZ);

        // ──────────────────────────────────────────────────────────────
        // §3.4 边界与折线（6 条：南墙 / 西界 / 东界 / 飞凤山脚线 / 环线 / 栈桥）
        //   北侧不可达边界 = HillFoot 折线（U7；线北为飞凤山背景林带，废弃 z<−58 口径）。
        // ──────────────────────────────────────────────────────────────

        public static readonly CampusPolyline SouthWall = new(
            PolylineId.SouthWall, "南墙 / 南界折线", PolylineKind.Boundary,
            new[]
            {
                new CampusPoint(-108.90f, 30.09f),
                new CampusPoint(-75.90f, 36.11f),
                new CampusPoint(-50.27f, 40.77f),
                new CampusPoint(25.04f, 40.19f),
                new CampusPoint(38.63f, 37.47f),
                new CampusPoint(72.02f, 37.28f),
            },
            "像素折线 (0,510)→(170,541)[西门]→(302,565)→(690,562)→(760,548)→(932,547)[东南角]；中段被图幅下缘裁切(y≈565)；南沿球场(y 535–566)画在南界之外 0–1 px 并与界线重叠（图面如此）");

        public static readonly CampusPolyline WestWall = new(
            PolylineId.WestWall, "西界（阶梯）折线", PolylineKind.Boundary,
            new[]
            {
                new CampusPoint(-102.10f, -35.13f),
                new CampusPoint(-102.10f, -20.76f),
                new CampusPoint(-79.39f, -20.76f),
                new CampusPoint(-79.39f, -8.34f),
                new CampusPoint(-46.98f, -8.34f),
                new CampusPoint(-46.98f, 3.31f),
                new CampusPoint(-108.12f, 3.31f),
                new CampusPoint(-108.12f, 30.09f),
            },
            "像素折线 (35,174)→(35,248)→(152,248)→(152,312)→(319,312)→(319,372)→(4,372)→(4,510)；与图面浅蓝外部区边界逐级吻合");

        public static readonly CampusPolyline EastWall = new(
            PolylineId.EastWall, "东界", PolylineKind.Boundary,
            new[]
            {
                new CampusPoint(72.02f, -13.00f),
                new CampusPoint(72.02f, 37.28f),
            },
            "像素 x=932 竖线；y<288 段图面为空白浅底至图右缘(993)，未绘边界（不视为校园用地）");

        public static readonly CampusPolyline HillFoot = new(
            PolylineId.HillFoot, "北侧飞凤山脚线", PolylineKind.Boundary,
            new[]
            {
                new CampusPoint(-102.10f, -35.13f),
                new CampusPoint(-74.93f, -36.10f),
                new CampusPoint(-34.16f, -38.82f),
                new CampusPoint(-20.58f, -41.92f),
                new CampusPoint(-6.99f, -45.03f),
                new CampusPoint(6.60f, -47.75f),
                new CampusPoint(20.19f, -49.88f),
                new CampusPoint(33.78f, -51.04f),
                new CampusPoint(47.36f, -52.21f),
                new CampusPoint(60.95f, -54.15f),
                new CampusPoint(74.54f, -54.93f),
            },
            "像素点 (35,174),(175,169),(385,155),(455,139),(525,123),(595,109),(665,98),(735,92),(805,86),(875,76),(945,72)，每 35 px 取山体下缘（28 px 容差滤山道白线）；山脚线是斜线：西端 z=−35.13 → 东端 z=−54.93；U7：北侧不可达边界＝本折线，线北为飞凤山背景林带（不是 z<−58）");

        public static readonly CampusPolyline RingRoad = new(
            PolylineId.RingRoad, "宿舍前场—服务大楼—图书馆环线（示意）", PolylineKind.Road,
            new[]
            {
                new CampusPoint(39.02f, -32.41f),
                new CampusPoint(53.38f, -31.83f),
                new CampusPoint(61.53f, -28.53f),
                new CampusPoint(63.09f, -24.26f),
                new CampusPoint(56.78f, -23.09f),
                new CampusPoint(56.78f, -10.67f),
                new CampusPoint(54.55f, -5.23f),
                new CampusPoint(46.39f, -4.07f),
                new CampusPoint(45.23f, -4.46f),
                new CampusPoint(33.78f, -4.46f),
                new CampusPoint(-41.15f, -4.46f),
            },
            "图上无路缘：沿开放场地取节点——光明院前场(762,188)→阅读长廊东端(836,191)→服务大楼北侧空场(878,208→886,230)→服务大楼西侧缝隙(853.5,236–300，图宽仅约 4 px≈0.78 m)→孔子像东南(842,328→800,334)→蓝田路东端(794,332)→沿蓝田路中心线西行至图书馆(349,332)；U3：按示意折线保留，0.78 m 缝隙不设通行验收，不作 ≥3 m 校验");

        public static readonly CampusPolyline Bridge = new(
            PolylineId.Bridge, "栈桥（东北水体内白色步道）", PolylineKind.Site,
            new[]
            {
                new CampusPoint(41.35f, -30.86f),
                new CampusPoint(40.96f, -22.32f),
                new CampusPoint(34.55f, -18.05f),
                new CampusPoint(34.55f, -10.09f),
            },
            "像素 (774,196)→(772,240)→(739,262)→(739,303)，白线宽 4–5 px；位于东北水体内");

        /// <summary>§3.4 全部 6 条边界 / 折线（顺序：南墙、西界、东界、飞凤山脚线、环线、栈桥）。</summary>
        public static readonly IReadOnlyList<CampusPolyline> Polylines = new[]
        {
            SouthWall, WestWall, EastWall, HillFoot, RingRoad, Bridge,
        };

        // ──────────────────────────────────────────────────────────────
        // 分区表（供后续阶段按区筛选 / 验收引用）
        // ──────────────────────────────────────────────────────────────

        public static readonly IReadOnlyList<CampusZoneInfo> Zones = new[]
        {
            new CampusZoneInfo(CampusZone.Teaching, "教学",
                "汇文楼、鸿文楼、腾文楼、图书馆、厚德楼、尚德楼、思德楼、知行楼、敏行楼、智华楼"),
            new CampusZoneInfo(CampusZone.Dormitory, "宿舍",
                "光明院、前进院、向阳院 1、向阳院 2、红专院 1、红专院 2、人才楼（北）、人才楼（南）"),
            new CampusZoneInfo(CampusZone.Living, "生活",
                "服务大楼（食堂落位）、非机动车棚"),
            new CampusZoneInfo(CampusZone.Sports, "体育",
                "田径场、体育馆、报告厅、五人制足球场、西侧篮球场 1/2、南沿篮球场 1/2/3、匹克球场、排球场"),
            new CampusZoneInfo(CampusZone.Landscape, "景观",
                "两方池塘、桃李园、桂花园、东北水体、阅读长廊、校友广场、孔子雕像底座、孔子雕像、锦绣亭"),
            new CampusZoneInfo(CampusZone.Entrance, "入口与道路",
                "东门、西门（含门楼图标点位）、龙门路、蓝田路、三栋教学楼南侧步道、继春路、风通路、示意环线"),
            new CampusZoneInfo(CampusZone.Boundary, "边界",
                "南墙、西界、东界、北侧飞凤山脚线（北侧不可达边界）"),
        };

        // ──────────────────────────────────────────────────────────────
        // 查询辅助
        // ──────────────────────────────────────────────────────────────

        public static CampusBuilding GetBuilding(BuildingId id)
        {
            foreach (CampusBuilding b in Buildings)
                if (b.Id == id) return b;
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        public static CampusArea GetArea(AreaId id)
        {
            foreach (CampusArea a in Areas)
                if (a.Id == id) return a;
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        public static CampusLandmark GetLandmark(LandmarkId id)
        {
            foreach (CampusLandmark p in Points)
                if (p.Id == id) return p;
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        public static CampusRoad GetRoad(RoadId id)
        {
            foreach (CampusRoad r in Roads)
                if (r.Id == id) return r;
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        public static CampusGate GetGate(GateId id)
        {
            foreach (CampusGate g in Gates)
                if (g.Id == id) return g;
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        public static CampusPolyline GetPolyline(PolylineId id)
        {
            foreach (CampusPolyline p in Polylines)
                if (p.Id == id) return p;
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        // ──────────────────────────────────────────────────────────────
        // P2-2（2026-12-31）三栋教学楼：冻结 AABB 派生的外壳/立面/路径辅助。
        // 冻结坐标只在 §3.1（HuiWen/HongWen/TengWen）；此处全部是相对真源的派生量，
        // 与 art/src/teach/build_teach_compact_p22.py 导出的 pivot / 窗阵逐值对齐。
        // ──────────────────────────────────────────────────────────────

        public const float TeachShellHeight = 16.2f;
        public const float TeachShellWallTop = 15.92f;
        public const float TeachBodyInsetSide = 0.13f;
        public const float TeachBodyInsetBack = 0.16f;
        public const float TeachBodyInsetFront = 0.55f;
        public const float TeachWindowWidth = 1.9f;
        public const float TeachWindowHeight = 1.6f;
        public const float TeachMainSideWindowWidth = 0.72f;
        public const float TeachTbSideWindowWidth = 1.2f;
        public const float TeachMainSideWindowScaleX = TeachMainSideWindowWidth / TeachWindowWidth;
        public const float TeachTbSideWindowScaleX = TeachTbSideWindowWidth / TeachWindowWidth;

        /// <summary>主楼 5 层窗心高（1F 中柱让给 1.2×2.4 大门）。</summary>
        public static readonly float[] TeachMainWindowRowsY = { 2.4f, 5.5f, 8.6f, 11.7f, 14.8f };
        /// <summary>主楼南立面 9 列窗相对中心偏移（与旧立面节奏一致；偏移 0 的 1F 让门）。</summary>
        public static readonly float[] TeachMainSouthWindowOffsets = { -10.6f, -8.0f, -5.4f, -2.8f, 0.0f, 2.6f, 5.4f, 8.0f, 10.6f };
        /// <summary>2/3 号楼 4 层窗心高（均布于 16.2m 壳，顶层窗顶 14.0 &lt; 墙顶 15.92）。</summary>
        public static readonly float[] TeachTbWindowRowsY = { 2.4f, 6.0f, 9.6f, 13.2f };
        public static readonly float[] TeachHongSouthWindowOffsets = { -3.35f, 3.35f };
        public static readonly float[] TeachTengSouthWindowOffsets = { -5.45f, -2.95f, 2.95f, 5.45f };
        public static readonly float[] TeachMainPilasterOffsets = { -9.3f, -4.1f, -1.4f, 1.3f, 4.0f, 9.3f };
        public static readonly float[] TeachMainAcColumnOffsets = { -8.0f, -5.0f, 5.0f, 8.0f };
        public static readonly float[] TeachMainAcRowCentersY = { 4.11f, 7.21f, 10.31f, 13.41f };
        public static readonly float[] TeachWingWindowRowCenters = { 2.6f, 6.2f, 9.8f, 13.4f };
        public static readonly float[] TeachWingWindowColOffsets = { 0.75f, 2.30f, 3.85f, 5.40f, 6.95f, 8.50f, 10.05f };
        public const float TeachWingLeftPanelStartOffset = -11.4f;
        public const float TeachWingRightPanelStartOffset = 0.5f;

        public const float TeachPathDepth = 3.0f;
        public const float TeachTb2PathMeshLength = 10f;
        public const float TeachTb3PathMeshLength = 31f;
        /// <summary>教学路径南止于步道外缘内 2cm（7.36 &lt; 田径场北缘 7.38）。</summary>
        public static float TeachPathMaxZ => TeachingSouthWalk.Bounds.MaxZ - 0.02f;
        public static float TeachPathCenterZ => TeachPathMaxZ - TeachPathDepth * 0.5f;
        public const float TeachMainPathHalfWidth = 10f;
        public static float TeachTb3PathScaleX => TengWen.Width / TeachTb3PathMeshLength;

        /// <summary>三栋教学楼的薄壳视觉主体（外墙外皮；内缩于冻结 AABB）。</summary>
        public static CampusRect TeachingBodyBounds(CampusBuilding b)
            => new(b.MinX + TeachBodyInsetSide, b.MinZ + TeachBodyInsetBack,
                   b.MaxX - TeachBodyInsetSide, b.MaxZ - TeachBodyInsetFront);

        public static bool IsTb23(CampusBuilding b)
            => b.Id == BuildingId.HongWen || b.Id == BuildingId.TengWen;

        /// <summary>南立面窗偏移表（随楼栋；非三栋返回空表）。</summary>
        public static float[] TeachSouthWindowOffsets(CampusBuilding b) => b.Id switch
        {
            BuildingId.HuiWen => TeachMainSouthWindowOffsets,
            BuildingId.HongWen => TeachHongSouthWindowOffsets,
            BuildingId.TengWen => TeachTengSouthWindowOffsets,
            _ => System.Array.Empty<float>(),
        };

        public static float[] TeachWindowRowsY(CampusBuilding b)
            => IsTb23(b) ? TeachTbWindowRowsY : TeachMainWindowRowsY;

        /// <summary>山墙窗列沿 z 的窗心（主楼 4 列×0.72m；2/3 号楼 2 列×1.2m）。</summary>
        public static float[] TeachingSideWindowZCenters(CampusBuilding b)
        {
            CampusRect r = TeachingBodyBounds(b);
            bool tb = IsTb23(b);
            int n = tb ? 2 : 4;
            float w = tb ? TeachTbSideWindowWidth : TeachMainSideWindowWidth;
            var res = new float[n];
            if (n == 2)
            {
                res[0] = r.MinZ + 0.20f + w * 0.5f;
                res[1] = r.MaxZ - 0.20f - w * 0.5f;
            }
            else
            {
                float gap = (r.Depth - 0.40f - n * w) / (n - 1);
                for (int i = 0; i < n; i++)
                    res[i] = r.MinZ + 0.20f + w * 0.5f + i * (w + gap);
            }
            return res;
        }

        // ── 主楼 6 件外壳 pivot（= build_teach_compact_p22.py 的 P22_PIVOT 值；底面中心）──
        public static CampusPoint TeachShellSouthPivot(CampusBuilding b)
        {
            CampusRect r = TeachingBodyBounds(b);
            return new CampusPoint(b.CenterX, r.MaxZ - 0.1125f);
        }

        public static CampusPoint TeachShellEastPivot(CampusBuilding b)
        {
            CampusRect r = TeachingBodyBounds(b);
            return new CampusPoint(r.MaxX - 0.146f, r.CenterZ);
        }

        public static CampusPoint TeachShellWestPivot(CampusBuilding b)
        {
            CampusRect r = TeachingBodyBounds(b);
            return new CampusPoint(r.MinX + 0.146f, r.CenterZ);
        }

        public static CampusPoint TeachShellNorthPivot(CampusBuilding b)
        {
            CampusRect r = TeachingBodyBounds(b);
            return new CampusPoint(b.CenterX, r.MinZ + 0.15f);
        }

        public const float TeachSlabEdgesPivotY = 2.85f;

        public static CampusPoint TeachSlabEdgesPivot(CampusBuilding b)
        {
            CampusRect r = TeachingBodyBounds(b);
            return new CampusPoint(b.CenterX, r.CenterZ);
        }

        /// <summary>雨棚 pivot：资产 z 范围 [body.MinZ-0.085, body.MaxZ+0.54]，底面中心。</summary>
        public static CampusPoint TeachCanopyPivot(CampusBuilding b)
        {
            CampusRect r = TeachingBodyBounds(b);
            return new CampusPoint(b.CenterX, r.CenterZ + 0.2275f);
        }

        /// <summary>2/3 号楼门廊柱心 z（比薄壳正面外 0.15m；柱础外沿仍收在冻结 AABB 内）。</summary>
        public static float TeachPorchColumnZ(CampusBuilding b) => b.MaxZ - 0.40f;
        public static float TeachPorchRoofCenterZ(CampusBuilding b)
            => TeachingBodyBounds(b).MaxZ + 0.205f;

        /// <summary>主楼北立面两翼贴附立面的窗心 x（wing 0=西板 / 1=东板）。</summary>
        public static float TeachWingWindowX(CampusBuilding b, int wing, int col)
        {
            float start = b.CenterX + (wing == 0
                ? TeachWingLeftPanelStartOffset : TeachWingRightPanelStartOffset);
            return start + TeachWingWindowColOffsets[col];
        }

        // facade_name_plaques.glb 的 NamePlaque_Teach 烘死旧主楼中心/板心（只用于平移 delta，
        // 新址由 HuiWen/TeachingBodyBounds 派生；不再作为任何场景坐标使用）。
        public const float LegacyTeachPlaqueBakedX = -14.0f;
        public const float LegacyTeachPlaqueBakedZ = -53.96f;

        /// <summary>走廊灯锚点（主楼立面前，保持 _teachingScaleRoot 直接子级路径）。</summary>
        public static CampusPoint TeachCorridorLampAnchor(int index)
            => new(HuiWen.CenterX + (index == 0 ? -6f : 6f), HuiWen.MaxZ - 0.15f);

        // ──────────────────────────────────────────────────────────────
        // P2-3（2026-12-31）三栋教学楼 1F 室内派生锚点（只读派生；§3.1 冻结值一字不改）。
        // 与 art/src/teach/build_teach_interior_p23.py 逐值对齐：薄壳墙厚 0.30、1F 吊顶底 2.85
        // （梁底）/ 2F 楼面 3.10（= P2-2 薄壳 floor_tops[0]）、薄地板 0.10 厚板顶 0.01
        // （与 Dorm1F_Floor 同口径，站立面仍由 Ground 承担）。室内一切视觉/碰撞/语义区/门卫
        // 只准落在 TeachInteriorRect（净空）内，绝不超 TeachingBodyBounds / 冻结 AABB。
        // ──────────────────────────────────────────────────────────────

        public const float TeachShellWallThickness = 0.30f;
        public const float TeachFloorSlabTopY = 0.01f;
        public const float TeachFloorSlabThickness = 0.10f;
        /// <summary>1F 室内吊顶底（= 2F 楼面 3.10 − 吊顶板 0.25）。</summary>
        public const float TeachInteriorCeilingBottomY = 2.85f;
        /// <summary>2F 楼面（= 1F 吊顶顶，P2-2 薄壳 floor_tops[0]）。</summary>
        public const float TeachInteriorCeilingTopY = 3.10f;

        /// <summary>三栋教学楼 1F 净空 = 薄壳视觉主体（外墙外皮）内缩一个墙厚 0.30。</summary>
        public static CampusRect TeachInteriorRect(CampusBuilding b)
        {
            CampusRect r = TeachingBodyBounds(b);
            return new(r.MinX + TeachShellWallThickness, r.MinZ + TeachShellWallThickness,
                       r.MaxX - TeachShellWallThickness, r.MaxZ - TeachShellWallThickness);
        }

        // ── 汇文楼 1F 教室（整层长条教室：净 23.14×2.93，锚点 = 净空中心 (21.68, 2.315)）──
        /// <summary>汇文楼 1F 教室锚点：<c>Teach1F_ClassroomPilot</c> 的 Position，室内件全用 room-local。</summary>
        public static CampusPoint TeachClassroomAnchor
        {
            get { CampusRect r = TeachInteriorRect(HuiWen); return new CampusPoint(r.CenterX, r.CenterZ); }
        }

        // 门厅（再贴净空南缘居中）：净宽 2.0 × 净深 0.9，隔墙厚 0.2，北隔墙开 1.0×2.1 内门。
        public const float TeachHallHalfWidth = 1.0f;
        public const float TeachHallDepth = 0.9f;
        public const float TeachHallWallThickness = 0.2f;
        public const float TeachClassroomDoorWidth = 1.0f;
        public const float TeachClassroomDoorHeight = 2.1f;
        /// <summary>门厅吊顶（soffit）厚 0.13，底面 2.62（贴门厅净空顶；顶面 2.75 与主吊顶底 2.85 间空腔不可见）。</summary>
        public const float TeachHallSoffitThickness = 0.13f;
        public const float TeachHallSoffitBottomY = 2.62f;

        /// <summary>汇文楼 1F 门厅净空（x[20.68,22.68] z[2.88,3.78]）。</summary>
        public static CampusRect TeachHallInnerRect
        {
            get
            {
                CampusRect r = TeachInteriorRect(HuiWen);
                return new(HuiWen.CenterX - TeachHallHalfWidth, r.MaxZ - TeachHallDepth,
                           HuiWen.CenterX + TeachHallHalfWidth, r.MaxZ);
            }
        }

        public static CampusPoint TeachHallCenter
        {
            get { CampusRect h = TeachHallInnerRect; return new CampusPoint(h.CenterX, h.CenterZ); }
        }

        /// <summary>门厅 + 隔墙外廓（x[20.48,22.88] z[2.68,3.78]）。</summary>
        public static CampusRect TeachHallOuterRect
        {
            get
            {
                CampusRect h = TeachHallInnerRect;
                return new(h.MinX - TeachHallWallThickness, h.MinZ - TeachHallWallThickness,
                           h.MaxX + TeachHallWallThickness, h.MaxZ);
            }
        }

        /// <summary>北隔墙洞口中心 z（= 隔墙中面，汇文楼 2.78）：cls_door_frame 落位 z。</summary>
        public static float TeachClassroomDoorZ => TeachHallOuterRect.MinZ + TeachHallWallThickness * 0.5f;

        /// <summary>ClassroomDoorKey 锚点：新教室内门内侧（门厅北隔墙北面外 2cm，汇文楼 (21.68, 2.66)）。</summary>
        public static CampusPoint TeachClassroomDoorInner
            => new(HuiWen.CenterX, TeachHallOuterRect.MinZ - 0.02f);

        /// <summary>ClassroomEntrance 锚点：汇文楼新南门外侧 0.52m（冻结 maxZ 4.63 → z 5.15，南步道内）。</summary>
        public static CampusPoint TeachClassroomEntrance => new(HuiWen.CenterX, HuiWen.MaxZ + 0.52f);

        /// <summary>教室选定的两跨真窗洞偏移（新南立面 1F 窗阵最西两跨：−10.6 / −8.0，与 1F 窗模块同源）。</summary>
        public static readonly float[] TeachClassroomWindowOffsets = { -10.6f, -8.0f };

        /// <summary>教室两跨窗洞世界 x 中心（汇文楼中心 + 窗阵偏移 → 11.08 / 13.68）。</summary>
        public static float[] TeachClassroomWindowCenters()
        {
            var xs = new float[TeachClassroomWindowOffsets.Length];
            for (int i = 0; i < xs.Length; i++)
                xs[i] = HuiWen.CenterX + TeachClassroomWindowOffsets[i];
            return xs;
        }

        /// <summary>1F 室内窗洞下沿（= 1F 窗心 2.4 − 窗高 1.6/2）与洞高（= TeachWindowHeight）。</summary>
        public const float TeachClassroomWindowSillY = 1.6f;
        public const float TeachClassroomWindowHeight = TeachWindowHeight;

        // ── 走廊语义体积派生（AUD-501a 6 条 / AUD-441）──
        public const float TeachCorridorDepth = 2.4f;
        public const float TeachCorridorEndMargin = 0.2f;

        /// <summary>2/3 号楼 1F 走廊体积 rect：沿净空长轴居中、宽 2.4、两端各缩 0.2（鸿文 23.16×2.4 / 腾文 22.74×2.4）。</summary>
        public static CampusRect TeachCorridorRect(CampusBuilding b)
        {
            CampusRect r = TeachInteriorRect(b);
            return CampusRect.FromCenterSize(b.CenterX, r.CenterZ,
                r.Width - 2f * TeachCorridorEndMargin, TeachCorridorDepth);
        }

        /// <summary>汇文楼 1F 走廊脊线 rect：门厅外廓宽 2.4 × 净空北缘 0.85 到门厅北隔墙外皮 2.68（x[20.48,22.88] z[0.85,2.68]）。</summary>
        public static CampusRect TeachHuiWenSpineRect
        {
            get
            {
                CampusRect io = TeachHallOuterRect, r = TeachInteriorRect(HuiWen);
                return new(io.MinX, r.MinZ, io.MaxX, io.MinZ);
            }
        }

        /// <summary>室内门卫 path y / groundY 相对楼面偏置：= 胶囊半高 0.85（1F 楼面 0 → 0.85；2F 楼面 3.10 → 3.95）。</summary>
        public const float TeachGuardGroundOffset = 0.85f;

        // ──────────────────────────────────────────────
        // P2-4（2026-12-31）光明院（可进入宿舍）派生锚点：冻结 §3.1 GuangMing
        // （中心 (39.11,-34.45)、24.65×2.52、4 层 12m 沿用 D7）→ 薄壳外壳 / 净空 / 楼梯井 /
        // 走廊 / 门窗。**不改冻结值**，只做派生；CampusSpike 与 P1a/xUnit 共用同一份真源。
        // ──────────────────────────────────────────────
        /// <summary>外壳高度 12m（4 层 × 3.0，D7 沿用）。</summary>
        public const float DormShellHeight = 12.0f;
        /// <summary>碰撞外壳墙厚（BuildingWithDoor）：室内净空 = 冻结包络四边各内缩 0.30。</summary>
        public const float DormShellWallThickness = 0.30f;
        /// <summary>层高 3.0（2F 板顶 3.0 / 3F 6.0 / 4F 9.0）。</summary>
        public const float DormFloorHeight = 3.0f;
        public const float DormDoorWidth = 1.20f;
        public const float DormDoorHeight = 2.40f;
        /// <summary>1F 薄地板（Dorm1F_Floor）板顶 y=0.01、厚 0.10（站立面仍由 Ground 承担）。</summary>
        public const float DormFloorSlabTopY = 0.01f;
        public const float DormFloorSlabThickness = 0.10f;
        /// <summary>2F/3F/4F 楼板厚 0.20，板顶 y=3.0 / 6.0 / 9.0。</summary>
        public const float DormUpperSlabThickness = 0.20f;
        public const float DormFloor2TopY = 3.0f;
        public const float DormFloor3TopY = 6.0f;
        public const float DormFloor4TopY = 9.0f;

        /// <summary>精确冻结包络（由中心 ± 尺寸/2：x[26.785,51.435] z[-35.71,-33.19]；与冻结表两位小数值 26.79/51.44 差 ≤5mm）。</summary>
        public static CampusRect DormFootprintRect
            => CampusRect.FromCenterSize(GuangMing.CenterX, GuangMing.CenterZ, GuangMing.Width, GuangMing.Depth);

        /// <summary>室内净空（碰撞外壳内面）：x[27.085,51.135] z[-35.41,-33.49] = 24.05×1.92。</summary>
        public static CampusRect DormInteriorRect
        {
            get
            {
                CampusRect r = DormFootprintRect;
                return new(r.MinX + DormShellWallThickness, r.MinZ + DormShellWallThickness,
                           r.MaxX - DormShellWallThickness, r.MaxZ - DormShellWallThickness);
            }
        }

        /// <summary>外壳主墙面内缩量（δ=0.08）：墙板面内缩 0.08，四角壁柱/勒脚/压顶/窗框外挑到冻结包络，
        /// 外壳视觉 AABB 仍精确 = 24.65×12×2.52。</summary>
        public const float DormFacadeInset = 0.08f;
        /// <summary>南主墙面 z（-33.27）——窗模块/门套/楼名匾落位基准。</summary>
        public static float DormSouthFaceZ => DormFootprintRect.MaxZ - DormFacadeInset;
        public static float DormNorthFaceZ => DormFootprintRect.MinZ + DormFacadeInset;
        public static float DormWestFaceX => DormFootprintRect.MinX + DormFacadeInset;
        public static float DormEastFaceX => DormFootprintRect.MaxX - DormFacadeInset;

        /// <summary>窗模块（dorm_window_real，局部原点=窗洞中心、+Z 朝外、深 0.265）洞口中心离主墙面内缩量：
        /// target = 墙面 ± 0.20 → 窗框前沿 = 墙面外 0.045（仍距冻结包络 0.035）、后沿 = 内墙面。</summary>
        public const float DormWindowModuleInset = 0.20f;

        // 楼梯井（P2-4R 方案 A：梯/井整体贴北内墙；净空西端以东 3.30m、沿长轴 3.08m、沿 z 深 = 梯宽 1.10）
        // → x[30.385,33.465] z[-35.41,-34.31]；南侧留通长 0.82m 走道 z[-34.31,-33.49]，2F 西段可做 203 房。
        // （梯宽 1.20→1.10：1.20 时南带 0.72 对 0.70 胶囊仅余 2cm，DORM2FR_WALK 实测在楼梯栏板端角卡住，
        //   按 P2-4R 提示词应急条款统一收窄到 1.10，南带 0.82m；踏步/斜面/栏板/井口/护栏/楼板/断言同步。）
        public const float DormStairEndMargin = 3.30f;
        public const float DormStairWellWidth = 3.08f;
        public const float DormStairWellDepth = 1.10f;
        public const float DormStairRun = 0.28f;
        public const float DormStairRise = 0.25f;
        public const float DormStairWidth = 1.10f;
        public const int DormStairStepCount = 11;
        /// <summary>3F/4F 梯顶实体平台宽 0.72（楼板 E 从井口东缘 +0.72 起铺）。</summary>
        public const float DormStairPlatformWidth = 0.72f;
        /// <summary>斜面碰撞前接 0.30m 落地引坡。</summary>
        public const float DormStairRampLead = 0.30f;
        /// <summary>栏板坡段（stairX0→井口东缘，垂直高差 2.75）：长 4.12904、坡角 41.76°（&lt;45°）。</summary>
        public const float DormStairRailHeight0 = DormStairRise;
        public const float DormStairRailHeight1 = DormFloorHeight;

        public static float DormStairWellMinX => DormInteriorRect.MinX + DormStairEndMargin;
        public static float DormStairWellMaxX => DormStairWellMinX + DormStairWellWidth;
        /// <summary>P2-4R 方案 A：梯/井贴北内墙，z 心 = 净空 MinZ + 梯宽/2 = -34.81。</summary>
        public static float DormStairCenterZ => DormInteriorRect.MinZ + DormStairWidth * 0.5f;
        /// <summary>井口北缘 = 净空北内墙 -35.41（贴墙，不留北侧板带）。</summary>
        public static float DormStairWellMinZ => DormInteriorRect.MinZ;
        public static float DormStairWellMaxZ => DormStairWellMinZ + DormStairWellDepth;
        public static float DormStairPlatformMaxX => DormStairWellMaxX + DormStairPlatformWidth;

        /// <summary>P2-4R 南侧通长走道（z[-34.21,-33.49]，宽 0.72m）：2F 西段 203 与东翼房间的门前通道。</summary>
        public static float DormSouthStripMinZ => DormStairWellMaxZ;
        public static float DormSouthStripMaxZ => DormInteriorRect.MaxZ;
        public static float DormSouthStripWidth => DormSouthStripMaxZ - DormSouthStripMinZ;
        public static float DormSouthStripCenterZ => (DormSouthStripMinZ + DormSouthStripMaxZ) * 0.5f;
        /// <summary>P2-4R 2F 西段全进深房位（3.30×1.92，给 P2-5 的 203 房；x[27.085,30.385] z[-35.41,-33.49]）。</summary>
        public static CampusRect DormWestBlockRect => new(DormInteriorRect.MinX, DormInteriorRect.MinZ,
            DormStairWellMinX, DormInteriorRect.MaxZ);

        /// <summary>2F/3F/4F 东段走廊：x[34.185,51.135]（长 16.95、中心 42.66）。</summary>
        public static float DormCorridorLength => DormInteriorRect.MaxX - DormStairPlatformMaxX;
        public static float DormCorridorCenterX => (DormStairPlatformMaxX + DormInteriorRect.MaxX) * 0.5f;
        /// <summary>走廊灯泡沿长轴偏置 = ±0.31×走廊长（源仓 InteriorKit 同口径）→ 37.405 / 47.915。</summary>
        public static float DormCorridorBulbOffset => 0.31f * DormCorridorLength;
        public static float DormCorridorBulbY(int floorTop) => floorTop + 2.66f;
        /// <summary>2F 走廊灯 y=5.66（AUD-495 / P1a 钉点值）。</summary>
        public const float DormFloor2BulbY = 5.66f;

        // 窗阵：两排 y=2.3（1F）/ 6.4（3F 层）；南/北长边各 4 跨（偏移 ±2.45 / ±7.20、1F 让正中门洞），
        // 东西山墙各 2 跨（每排 1）→ 4+4+1+1=10 跨/排 ×2 排 = 20 樘（与原 20 樘口径一致）。
        public static readonly float[] DormWindowRowY = { 2.3f, 6.4f };
        public static readonly float[] DormWindowOffsetsX = { -7.20f, -2.45f, 2.45f, 7.20f };
        /// <summary>长边立面真窗洞 1.94×2.04（窗框 1.98×2.084 压边 2cm）；山墙真窗洞 1.80×2.04。</summary>
        public const float DormWindowHoleWidth = 1.94f;
        public const float DormWindowHoleHeight = 2.04f;
        public const float DormGableWindowHoleWidth = 1.80f;
        /// <summary>夜景窗光 WGlowD_0/1 落位：南立面 3F 排中两跨（x=36.66/41.56, y=6.4），z 贴玻璃前 4.65cm。</summary>
        public static float DormGlowPaneZ => DormSouthFaceZ - 0.0875f;

        /// <summary>旧立面附件烘死基准（重排前正立面：楼名匾心 (16,-78.96)、门厅入口 x=16、z=-79）。仅供旧→新平移量计算。</summary>
        public const float LegacyDormPlaqueBakedX = 16.0f;
        public const float LegacyDormPlaqueBakedZ = -78.96f;

        // ──────────────────────────────────────────────
        // P2-6（2027-01-01）服务大楼（食堂，按图放大）派生锚点：冻结 §3.1 ServiceBuilding
        // （中心 (64.64,-15.91)、外接 14.75×12.03 L 形、2 层；高度不冻结，本阶段取 2×4.0=8.0）。
        // 不改冻结值，只做派生；与 art/src/cant/build_cant_p26.py 逐值对齐。
        // 局部坐标系（相对楼心：x 东 / y 上 / z 南）：外墙包络 x∈[-7.375,7.375] z∈[-6.015,6.015]；
        // L 形 = 北横条 x[-7.375,7.375]×z[-6.015,-0.19] + 西竖腿 x[-7.375,-0.39]×z[-0.19,6.015]；
        // 右下缺口（凹口）x[-0.39,7.375]×z[-0.19,6.015] 不填。
        // ──────────────────────────────────────────────
        public const float ServiceShellHeight = 8.0f;
        public const float ServiceWallThickness = 0.20f;
        /// <summary>1F 视觉薄地板板顶 y=0.02（站立面仍由 Ground 承担）。</summary>
        public const float ServiceFloorTopY = 0.02f;
        /// <summary>1F 吊顶底 / 2F 楼板底 3.92、2F 楼面 4.10（板厚 0.18）。</summary>
        public const float ServiceSlab1BottomY = 3.92f;
        public const float ServiceSlab1TopY = 4.10f;
        /// <summary>2F 屋面：板底 8.0（=墙顶）、板顶 8.6（厚 0.6）。</summary>
        public const float ServiceRoofSlabBottomY = 8.0f;
        public const float ServiceRoofSlabTopY = 8.60f;
        public const float ServiceParapetTopY = 9.30f;
        public const float ServiceCapTopY = 9.36f;
        /// <summary>屋面设备最高点（排烟风帽/水箱顶，约 9.91；高度不冻结）。</summary>
        public const float ServiceRoofEquipTopY = 9.91f;

        /// <summary>精确冻结包络：x[57.265,72.015] z[-21.925,-9.895]（= 中心 ± 尺寸/2）。</summary>
        public static CampusRect ServiceFootprintRect
            => CampusRect.FromCenterSize(ServiceBuilding.CenterX, ServiceBuilding.CenterZ,
                ServiceBuilding.Width, ServiceBuilding.Depth);

        public static float ServiceWestFaceX => ServiceFootprintRect.MinX;   // 57.265
        public static float ServiceEastFaceX => ServiceFootprintRect.MaxX;   // 72.015
        public static float ServiceNorthFaceZ => ServiceFootprintRect.MinZ;  // -21.925
        public static float ServiceSouthFaceZ => ServiceFootprintRect.MaxZ;  // -9.895
        /// <summary>凹口边界（冻结 SubRects）：x=64.25（西竖腿东皮）、z=-16.10（北横条南皮）。</summary>
        public static float ServiceNotchX => ServiceBuilding.SubRects![1].MaxX; // 64.25
        public static float ServiceNotchZ => ServiceBuilding.SubRects![0].MaxZ; // -16.10

        /// <summary>正门（南墙西竖腿，局部 x=-5.5）：1.6×2.4 → 世界 x[58.34,59.94] z[SouthFace-T,SouthFace]。</summary>
        public const float ServiceDoorWidth = 1.6f;
        public const float ServiceDoorHeight = 2.4f;
        public const float ServiceDoorLocalX = -5.5f;
        public static float ServiceDoorCenterX => ServiceBuilding.CenterX + ServiceDoorLocalX; // 59.14
        public static float ServiceDoorCenterZ => ServiceSouthFaceZ;
        /// <summary>CanteenDoor 锚点（南门外 0.50m 广场侧）。</summary>
        public static float ServiceDoorAnchorX => ServiceDoorCenterX;
        public static float ServiceDoorAnchorZ => ServiceSouthFaceZ + 0.50f; // -9.395

        /// <summary>打饭窗口（南墙西竖腿，局部 x=-2.4，洞 1.6×1.85）；CanteenWindow 组原点在墙外 0.20m。</summary>
        public const float ServiceDiningWindowWidth = 1.6f;
        public const float ServiceDiningWindowHeight = 1.85f;
        public const float ServiceDiningWindowLocalX = -2.4f;
        public const float ServiceDiningWindowYaw = 90f;
        public static float ServiceDiningWindowX => ServiceBuilding.CenterX + ServiceDiningWindowLocalX; // 62.24
        public static float ServiceDiningWindowZ => ServiceSouthFaceZ - 0.20f; // -10.095

        /// <summary>早餐窗口（西墙南段，局部 z=+4.4，洞 1.4×1.85）；Errand 组原点贴墙外 0.20m。</summary>
        public const float ServiceBreakfastWindowWidth = 1.4f;
        public const float ServiceBreakfastWindowHeight = 1.85f;
        public const float ServiceBreakfastWindowLocalZ = 4.4f;
        public static float ServiceBreakfastWindowX => ServiceWestFaceX - 0.20f; // 57.065
        public static float ServiceBreakfastWindowZ => ServiceBuilding.CenterZ + ServiceBreakfastWindowLocalZ; // -11.51

        /// <summary>便当柜（按旧南西角相对位移来：西墙面线 +0.2、南墙外 5.0m；南侧广场可达）。</summary>
        public static float ServiceLunchBoxX => ServiceWestFaceX + 0.20f; // 57.465
        public static float ServiceLunchBoxZ => ServiceSouthFaceZ + 5.0f; // -4.895

        /// <summary>高三办公室（服务大楼北侧：5×3.6，南墙距服务大楼北墙 2.0m）。</summary>
        public static float TeachersOfficeCenterX => ServiceBuilding.CenterX; // 64.64
        public static float TeachersOfficeCenterZ => ServiceNorthFaceZ - 2.0f - 1.8f; // -25.725
        public const float TeachersOfficeLegacyCenterX = 20f;
        public const float TeachersOfficeLegacyCenterZ = -27.5f;
        public static float TeachersOfficeOffsetX => TeachersOfficeCenterX - TeachersOfficeLegacyCenterX; // 44.64
        public static float TeachersOfficeOffsetZ => TeachersOfficeCenterZ - TeachersOfficeLegacyCenterZ; // 1.775

        /// <summary>食堂前长椅（Bench_5）与垃圾桶（TrashCan_3）新锚（南侧广场，凹口前）。</summary>
        public static float CanteenBenchX => ServiceBuilding.CenterX - 3.9f; // 60.74
        public static float CanteenBenchZ => ServiceBuilding.CenterZ + 8.0f; // -7.91
        public const float CanteenBenchYaw = 90f;
        public static float CanteenTrashCanX => ServiceBuilding.CenterX + 1.4f; // 66.04
        public static float CanteenTrashCanZ => ServiceBuilding.CenterZ + 7.4f; // -8.51

        /// <summary>楼名匾：旧烘死基准 (18,1.6,-39.96) → 新址南立面正门上方 (59.14,3.50,SouthFace+0.04)。</summary>
        public const float LegacyCanteenPlaqueBakedX = 18.0f;
        public const float LegacyCanteenPlaqueBakedY = 1.6f;
        public const float LegacyCanteenPlaqueBakedZ = -39.96f;
        public static float ServicePlaqueX => ServiceDoorCenterX; // 59.14
        public const float ServicePlaqueY = 3.50f;
        public static float ServicePlaqueZ => ServiceSouthFaceZ + 0.09f; // -9.805（Label3D）
        public static float ServicePlaqueBoardZ => ServiceSouthFaceZ + 0.04f; // -9.855（板心）

        /// <summary>窗心高：1F 2.70（洞 2.05..3.35）/ 2F 6.20（洞 5.55..6.85）；窗模块原点=墙外皮、+Z 朝外。</summary>
        public const float ServiceWindowRowY1 = 2.70f;
        public const float ServiceWindowRowY2 = 6.20f;

        // ── 外壳读数（审计/测试引用；与 build_cant_p26.py 导出的 cant_shell.glb 逐值一致）──
        /// <summary>trim 外挑最大量（窗台/窗楣/门套 3cm；字牌 2.2cm）→ trim 世界 AABB 西/南各 +0.03。</summary>
        public const float ServiceShellTrimProtrusion = 0.03f;
        public static float ServiceTrimMinX => ServiceFootprintRect.MinX - ServiceShellTrimProtrusion; // 57.235
        public static float ServiceTrimMaxZ => ServiceFootprintRect.MaxZ + ServiceShellTrimProtrusion; // -9.865

        /// <summary>打饭售卖台（cant_counter，局部 x[-0.68,0.02] z±0.79 y[0,1.84] 装在 yaw+90 窗组内）。</summary>
        public const float ServiceCounterLength = 1.58f;
        public const float ServiceCounterDepth = 0.70f;
        public const float ServiceCounterHeight = 1.84f;
        public const float ServiceCounterEmbed = 0.02f;
        public static float ServiceCounterMinX => ServiceDiningWindowX - ServiceCounterLength * 0.5f;
        public static float ServiceCounterMinZ => ServiceSouthFaceZ - ServiceCounterEmbed; // -9.915
        public static float ServiceCounterMaxZ => ServiceSouthFaceZ + ServiceCounterDepth - ServiceCounterEmbed; // -9.215

        /// <summary>凹刻字牌 cant_shell_sign（南墙打饭窗口正上方，四字沿 +X、字面朝 +Z 南）。</summary>
        public const float ServiceSignWidth = 1.40f;
        public const float ServiceSignHeight = 0.60f;
        public const float ServiceSignThickness = 0.022f;
        public static float ServiceSignMinX => ServiceDiningWindowX - ServiceSignWidth * 0.5f;  // 61.54
        public static float ServiceSignBottomY => ServiceDiningWindowHeight;                   // 1.85
        public static float ServiceSignTopY => ServiceDiningWindowHeight + ServiceSignHeight;  // 2.45
        public static float ServiceSignFrontZ => ServiceSouthFaceZ + ServiceSignThickness;     // -9.873
        /// <summary>WindowSign Label3D 世界 z（局部 (-0.3,2.15,0) 经 yaw+90 → 南墙外 0.10m）。</summary>
        public static float ServiceDiningLabelZ => ServiceSouthFaceZ + 0.10f;                  // -9.795
        /// <summary>WindowSign Label3D 世界 y。</summary>
        public const float ServiceDiningLabelY = 2.15f;

        /// <summary>
        /// 22 樘真窗洞：W18×20（西墙 4 / 北墙 6 / 东横条 2 / 南横条 4 / 凹口东壁 4）+ W16×2（南墙 2F）。
        /// 返回 (X, Y, Z, Yaw)，X/Y/Z 为窗模块世界落位（窗洞中心在墙面外皮）。
        /// </summary>
        public static (float X, float Y, float Z, float Yaw)[] ServiceWindowsW18()
        {
            var list = new List<(float X, float Y, float Z, float Yaw)>(20);
            float cx = ServiceBuilding.CenterX, cz = ServiceBuilding.CenterZ;
            // 西墙 yaw -90（朝西）4 樘
            foreach (float y in new[] { ServiceWindowRowY1, ServiceWindowRowY2 })
            {
                float[] zs = y < 4f
                    ? new[] { cz - 1.0f, cz + 1.2f }
                    : new[] { cz - 4.0f, cz + 3.5f };
                foreach (float z in zs)
                    list.Add((ServiceWestFaceX, y, z, -90f));
            }
            // 北墙 yaw 180（朝北）6 樘
            foreach (float y in new[] { ServiceWindowRowY1, ServiceWindowRowY2 })
                foreach (float off in new[] { -4.5f, 0f, 4.5f })
                    list.Add((cx + off, y, ServiceNorthFaceZ, 180f));
            // 东横条外墙 x=EastFaceX yaw +90（朝东）2 樘
            foreach (float y in new[] { ServiceWindowRowY1, ServiceWindowRowY2 })
                list.Add((ServiceEastFaceX, y, cz - 3.1f, 90f));
            // 北横条南墙（凹口北侧 z=NotchZ）yaw 0（朝南）4 樘
            foreach (float y in new[] { ServiceWindowRowY1, ServiceWindowRowY2 })
                foreach (float off in new[] { 1.3f, 4.3f })
                    list.Add((cx + off, y, ServiceNotchZ, 0f));
            // 西竖腿东墙（凹口西壁 x=NotchX）yaw +90（朝东）4 樘
            foreach (float y in new[] { ServiceWindowRowY1, ServiceWindowRowY2 })
                foreach (float off in new[] { 1.2f, 4.2f })
                    list.Add((ServiceNotchX, y, cz + off, 90f));
            return list.ToArray();
        }

        /// <summary>W16×2（南墙西竖腿 2F，局部 x=-5.5 / -2.4）yaw 0（朝南）。</summary>
        public static (float X, float Y, float Z, float Yaw)[] ServiceWindowsW16()
        {
            float cx = ServiceBuilding.CenterX;
            return new[]
            {
                (cx - 5.5f, ServiceWindowRowY2, ServiceSouthFaceZ, 0f),
                (cx - 2.4f, ServiceWindowRowY2, ServiceSouthFaceZ, 0f),
            };
        }

        public const int ServiceWindowCountW18 = 20;
        public const int ServiceWindowCountW16 = 2;
        public const int ServiceWindowCountTotal = 22;

        // ──────────────────────────────────────────────
        // P2-7（2027-01-01）图书馆（东西向 L 形 20.77×6.79 按冻结轮廓重导）派生锚点
        // 冻结 §3.1 Library：中心 (−30.77,−9.41) 20.77×6.79；主条 20.77×4.46 +
        // 南门廊台阶 6.40×2.33（东段）。不改冻结值，只做派生；
        // 与 art/src/lib/build_lib_p27.py 逐值对齐。
        // 局部坐标系（相对楼心：x 东 / y 上 / z 南）：
        //   主条 x∈[−10.385,10.385] × z∈[−3.395,1.065]（z 北=−3.395、南=1.065）
        //   南门廊台阶 x∈[3.985,10.385] × z∈[1.065,3.395]
        // 高度不冻结：沿用旧馆三层 9m（墙底 0.3 → 墙顶 9.3；屋面板 9.45..10.05；
        // 女儿墙顶 10.75；压顶顶 10.81）；楼内地面 = 基座顶 0.6。
        // ──────────────────────────────────────────────
        public const float LibraryShellHeight = 9.0f;
        public const float LibraryWallBaseY = 0.3f;
        public const float LibraryWallTopY = 9.3f;
        public const float LibraryWallThickness = 0.20f;
        public const float LibraryMainBarDepth = 4.46f;
        public const float LibraryPorchWidth = 6.40f;
        public const float LibraryPorchDepth = 2.33f;
        /// <summary>楼内地面 = 基座顶 0.6。</summary>
        public const float LibraryFloorTopY = 0.6f;
        /// <summary>2F 楼板底（吊顶）/ 板顶；3F 同法 6.225..6.375。</summary>
        public const float LibrarySlab1BottomY = 3.225f;
        public const float LibrarySlab1TopY = 3.375f;
        public const float LibraryRoofSlabTopY = 10.05f;
        public const float LibraryParapetTopY = 10.75f;
        public const float LibraryCapTopY = 10.81f;

        /// <summary>精确冻结包络：x[−41.155,−20.385] z[−12.805,−6.015]（= 中心 ± 尺寸/2）。</summary>
        public static CampusRect LibraryFootprintRect
            => CampusRect.FromCenterSize(Library.CenterX, Library.CenterZ,
                Library.Width, Library.Depth);

        public static float LibraryWestFaceX => LibraryFootprintRect.MinX;   // -41.155
        public static float LibraryEastFaceX => LibraryFootprintRect.MaxX;   // -20.385
        public static float LibraryNorthFaceZ => LibraryFootprintRect.MinZ;  // -12.805
        public static float LibrarySouthFaceZ => LibraryFootprintRect.MaxZ;  // -6.015

        // 局部范围（相对楼心）
        public static float LibraryLocalMainMinZ => -Library.Depth * 0.5f;              // -3.395
        public static float LibraryLocalMainMaxZ => LibraryLocalMainMinZ + LibraryMainBarDepth; // 1.065
        public static float LibraryLocalPorchMinZ => LibraryLocalMainMaxZ;              // 1.065
        public static float LibraryLocalPorchMaxZ => Library.Depth * 0.5f;              // 3.395
        public static float LibraryLocalPorchMinX => Library.Width * 0.5f - LibraryPorchWidth; // 3.985
        public static float LibraryLocalPorchMaxX => Library.Width * 0.5f;              // 10.385
        /// <summary>主条南墙外皮 / 门廊北缘世界 z（局部 1.065 → −8.345）。</summary>
        public static float LibraryMainBarSouthZ => Library.CenterZ + LibraryLocalMainMaxZ; // -8.345

        /// <summary>正门（南墙东段门廊中线）：洞 3.2×3.7（y 0.3..4.0）；模块中心面局部 z=1.02、铰链轴 1.15。</summary>
        public const float LibraryDoorWidth = 3.2f;
        public const float LibraryDoorHeight = 3.7f;
        public const float LibraryDoorFrameCenterZ = 1.02f;
        public const float LibraryDoorHingeZ = 1.15f;
        public static float LibraryDoorLocalX => (LibraryLocalPorchMinX + LibraryLocalPorchMaxX) * 0.5f; // 7.185
        public static float LibraryDoorCenterX => Library.CenterX + LibraryDoorLocalX;  // -23.585
        public static float LibraryDoorHoleMinX => LibraryDoorCenterX - LibraryDoorWidth * 0.5f; // -25.185
        public static float LibraryDoorHoleMaxX => LibraryDoorCenterX + LibraryDoorWidth * 0.5f; // -21.985

        /// <summary>主条净空（墙内）：局部 x[−10.185,10.185] z[−3.195,0.865] → 20.37×4.06。</summary>
        public static float LibraryInteriorLocalMinX => -Library.Width * 0.5f + LibraryWallThickness; // -10.185
        public static float LibraryInteriorLocalMaxX => Library.Width * 0.5f - LibraryWallThickness;  // 10.185
        public static float LibraryInteriorLocalMinZ => LibraryLocalMainMinZ + LibraryWallThickness;   // -3.195
        public static float LibraryInteriorLocalMaxZ => LibraryLocalMainMaxZ - LibraryWallThickness;   // 0.865
        public static CampusRect LibraryInteriorRect => new(
            Library.CenterX + LibraryInteriorLocalMinX, Library.CenterZ + LibraryInteriorLocalMinZ,
            Library.CenterX + LibraryInteriorLocalMaxX, Library.CenterZ + LibraryInteriorLocalMaxZ);
        /// <summary>南门廊台阶（世界）：x[EastFaceX−6.40, EastFaceX] × z[MainBarSouthZ, SouthFaceZ]。</summary>
        public static CampusRect LibraryPorchRect => new(
            LibraryEastFaceX - LibraryPorchWidth, LibraryMainBarSouthZ,
            LibraryEastFaceX, LibrarySouthFaceZ);

        /// <summary>窗阵：南/北长墙各 6 樘高窗（2.2×2.4，洞 y 4.2..6.6，local x −8.15…8.15 步距 3.26）。</summary>
        public static readonly float[] LibraryWindowLocalXs = { -8.15f, -4.89f, -1.63f, 1.63f, 4.89f, 8.15f };
        public const float LibraryWindowHalfWidth = 1.1f;
        public const float LibraryWindowBottomY = 4.2f;
        public const float LibraryWindowTopY = 6.6f;
        public const float LibraryWindowCenterY = 5.4f;
        public const int LibraryWindowCount = 12;
        /// <summary>12 樘高窗世界落位 (X, Y, Z, Yaw)：窗模块原点 = 窗洞底、墙中心面（yaw 0 南墙朝 +Z / 180 北墙朝 −Z）。</summary>
        public static (float X, float Y, float Z, float Yaw)[] LibraryWindows()
        {
            var list = new List<(float X, float Y, float Z, float Yaw)>(LibraryWindowCount);
            float cx = Library.CenterX, cz = Library.CenterZ;
            float zS = cz + LibraryLocalMainMaxZ - LibraryWallThickness * 0.5f; // -8.445
            float zN = cz + LibraryLocalMainMinZ + LibraryWallThickness * 0.5f; // -12.705
            foreach (float lx in LibraryWindowLocalXs)
            {
                list.Add((cx + lx, LibraryWindowBottomY, zS, 0f));
                list.Add((cx + lx, LibraryWindowBottomY, zN, 180f));
            }
            return list.ToArray();
        }

        // 入口台阶/坡道（碰撞）：门廊前缘（局部 z=3.395，地面 y=0）→ 门廊平台前沿（z=1.700，顶 0.6）。
        // 台阶：平台顶 0.60（z 1.065..1.700，深 0.635）+ 踏步 0.40（1.700..2.265）+ 0.20（2.265..2.830）
        // + 前沿矮石条 0.05（2.830..3.395）；鼻线 (3.395,0)→(1.700,0.6)，坡角 19.50°。
        public const float LibraryPorchLandingDepth = 0.635f;
        public const float LibraryPorchRampRun = 1.695f;
        public const float LibraryPorchRampRise = 0.6f;
        public static float LibraryPorchRampLength =>
            MathF.Sqrt(LibraryPorchRampRun * LibraryPorchRampRun + LibraryPorchRampRise * LibraryPorchRampRise); // 1.798
        public static float LibraryPorchRampAngleDeg =>
            MathF.Atan2(LibraryPorchRampRise, LibraryPorchRampRun) * 180f / MathF.PI; // 19.50°
        public const float LibraryPorchRampThickness = 0.12f;

        // 楼名匾 / 「图书馆」Label3D（南墙外皮 z=SouthFace，正门正上方；匾心 y=7.4）。
        public const float LibraryPlaqueY = 7.4f;
        public const float LibraryPlaqueBoardThickness = 0.06f;
        /// <summary>lib_name_plaque.glb 旧烘死板心 (5.53,7.4,0)、沿 z 长 2.1；新址 yaw 90 后
        /// 节点平移：x=门中 7.185、z=局部(南墙皮 3.395 + 板心 0.03 + 5.53) = 8.955。</summary>
        public static float LibraryPlaqueNodeX => LibraryDoorLocalX; // 7.185
        public static float LibraryPlaqueNodeZ =>
            LibraryLocalPorchMaxZ + LibraryPlaqueBoardThickness * 0.5f + 5.53f; // 8.955
        public static float LibraryPlaqueLabelZ =>
            LibraryLocalPorchMaxZ + LibraryPlaqueBoardThickness + 0.01f; // 3.465（板前 1cm）

        // 室内家具（沿用旧资产与旧节点名，按新净空重排；局部坐标，地面 y=0.6）
        public const float LibraryShelfDoubleZ = -2.885f;   // 北墙一线（背贴北内墙 −3.195，深 0.62）
        public static readonly float[] LibraryShelfDoubleXs = { -8.2f, -6.8f, -5.4f, -4.0f, -2.6f, -1.2f };
        public const float LibraryShelfWallZ = -3.045f;     // 靠北内墙（深 0.30）
        public static readonly float[] LibraryShelfWallXs = { 1.0f, 2.6f };
        public const float LibraryCounterX = 9.865f;        // 东内墙（10.185 − 0.32），长 1.84 沿 z
        public const float LibraryCounterZ = -1.165f;
        public const float LibraryShelfCornerX = -9.785f;   // 西南内角（−10.185+0.40, 0.865−0.57）
        public const float LibraryShelfCornerZ = 0.295f;
        public const float LibraryTableZ = -1.15f;          // 阅览桌一线（南侧通道净宽 1.175）
        public static readonly float[] LibraryTableXs = { -8.3f, -6.3f, -4.3f, -2.3f };
        public static readonly float[] LibraryPendantXs = { -8.3f, -6.3f, -4.3f, -2.3f, 2.0f, 7.185f };
        public const float LibraryPendantZ = -1.15f;
        public const float LibraryFloorLightY = 2.85f;

        // ──────────────────────────────────────────────
        // P3-1（2027-01-01）主路网 + 标线视觉派生字段（只读派生）
        // 冻结表 §3.3 道路 5 条 / §3.4 校门与环线 / §9 U4·U5：冻结值一字不改，
        // 以下只保存「视觉高度 / 标线落位 / 路缘石分段 / 铺装模数实例数」等派生量，
        // 供 CampusSpike 铺装、SceneWiringAudit 判据迁移、xUnit 与 P1a 共用。
        // ──────────────────────────────────────────────

        /// <summary>主路视觉面顶 y = 碰撞顶 0.06（视觉面与碰撞盒同坐标）。</summary>
        public const float RoadVisualTopY = RoadColliderTopY;
        /// <summary>示意路（继春路 / 风通路，无碰撞）薄铺装顶 y（沿用装饰铺装 2cm 口径）。</summary>
        public const float SchematicRoadTopY = 0.02f;
        /// <summary>校友广场铺装顶 y（沿用旧前庭 2×2 石板顶 0.022 口径）。</summary>
        public const float AlumniPlazaPavingTopY = 0.022f;
        /// <summary>示意环线步道顶 y（无碰撞薄铺，同广场铺装口径）。</summary>
        public const float RingPathTopY = 0.022f;
        /// <summary>主路路缘石顶 y（路面顶 +1.5cm，沿用旧 S15 口径）。</summary>
        public const float RoadCurbTopY = 0.075f;
        /// <summary>路缘石模块宽 0.30 m（site_curb：1.0×0.30×0.15，长边沿路）。</summary>
        public const float RoadCurbWidth = 0.30f;
        /// <summary>雨水篦子顶 y（路面顶 +1mm，沿用旧 S15 口径）。</summary>
        public const float RoadGrateTopY = 0.061f;
        /// <summary>路面标线模块底 y（路面顶 +6mm，沿用旧 P9-B3 口径）。</summary>
        public const float RoadMarkTopY = 0.066f;

        /// <summary>东门斑马线：单道模块 0.45×0.70 m（site_road_mark）；横向缩放 0.667 → 实宽 0.300 m。</summary>
        public const float EastGateCrosswalkBarModuleWidth = 0.45f;
        public const float EastGateCrosswalkBarModuleLength = 0.70f;
        public const float EastGateCrosswalkBarScaleX = 0.667f;
        public const float EastGateCrosswalkBarWidth = EastGateCrosswalkBarModuleWidth * EastGateCrosswalkBarScaleX;
        /// <summary>斑马线 6 道净距 0.20 m（节距 = 道宽 + 净距 ≈ 0.500 m）。</summary>
        public const float EastGateCrosswalkGap = 0.20f;
        public const float EastGateCrosswalkPitch = EastGateCrosswalkBarWidth + EastGateCrosswalkGap;
        public const int EastGateCrosswalkBarCount = 6;
        /// <summary>斑马线中心 z（东门门线 36.89 内侧 1.99 m；门线内 0.70 m 长 → z[34.55,35.25]）。</summary>
        public static readonly float EastGateCrosswalkCenterZ = EastGateLineZ - 1.99f; // 34.90
        /// <summary>停止线中心 z（斑马线南侧 1.45 m，沿用旧 BuildRoadMarkings 间距口径）。</summary>
        public static readonly float EastGateStopLineCenterZ = EastGateCrosswalkCenterZ + 1.45f; // 36.35
        /// <summary>停止线横向长度（跨龙门路 3.11 净宽内收 ≈0.155/侧 → 2.80 m）。</summary>
        public const float EastGateStopLineSpanX = 2.80f;
        public const float EastGateStopLineScaleZ = 1.20f;

        /// <summary>东门斑马线 6 道中心 x（以龙门路中心线 46.98 对称，自西向东）。</summary>
        public static float[] EastGateCrosswalkCenterXs()
        {
            var xs = new float[EastGateCrosswalkBarCount];
            float c = LongMenRoad.CenterLine;
            for (int i = 0; i < xs.Length; i++)
                xs[i] = c + (i - (EastGateCrosswalkBarCount - 1) * 0.5f) * EastGateCrosswalkPitch;
            return xs;
        }

        /// <summary>蓝田路北缘路缘石分段：避图书馆南门廊台阶（LibraryPorchRect x[−26.785,−20.385]）
        /// 与孔子底座扣角区（x≥ConfuciusBase.MinX=43.09，z≤−5.43）。</summary>
        public static (float MinX, float MaxX)[] LanTianNorthCurbSpans()
        {
            CampusRect lt = LanTianRoad.Bounds;
            CampusRect porch = LibraryPorchRect;
            CampusRect conf = ConfuciusBase.Bounds;
            return new[]
            {
                (lt.MinX, porch.MinX),
                (porch.MaxX, MathF.Min(conf.MinX, lt.MaxX)),
            };
        }

        /// <summary>三栋教学楼薄壳南墙脚→南步道北缘的门前基座收口铺装（P2-3 遗留草带 z 4.08..4.66 收口）：
        /// 每栋门前左右各一条，避默认 1.2m 门洞（不压门槛石/门洞）。</summary>
        public const float TeachDoorWidth = 1.2f;
        public static CampusRect[] TeachingApronRects(CampusBuilding b)
        {
            CampusRect body = TeachingBodyBounds(b);
            float z0 = body.MaxZ;
            float z1 = TeachingSouthWalk.Bounds.MinZ;
            if (z1 <= z0 + 0.01f)
                return Array.Empty<CampusRect>();
            float half = TeachDoorWidth * 0.5f;
            return new[]
            {
                new CampusRect(body.MinX, z0, b.CenterX - half, z1),
                new CampusRect(b.CenterX + half, z0, body.MaxX, z1),
            };
        }

        // S15 模块实例数（SiteTiles.Field / 旋转铺装 的 cols×rows；审计 AUD-724 判据迁移用）
        public const int LongMenRoadCols = 1;
        public const int LongMenRoadRows = 5;          // round(32.61 / 6)
        public const int LanTianRoadCols = 14;         // round(86.57 / 6)
        public const int JiChunRoadCols = 6;           // round(33.77 / 6)
        public const int FengTongRoadRows = 3;         // round(18.25 / 6)
        public const int TeachingSouthWalkCols = 30;   // round(76.10 / 2.5)
        public const int AlumniPlazaSlabCols = 5;      // round(10.68 / 2)
        public const int AlumniPlazaSlabRows = 4;      // round(7.57 / 2)
        public const int GroundTileCols = 47;          // round(188 / 4)
        public const int GroundTileRows = 45;          // round(179 / 4)

        // 环线示意步道：沿冻结 RingRoad 折线铺 0.90 m 宽透水砖带；跳过 0.78 m 西缝段
        // （索引 4：P4(56.78,−23.09)→P5(56.78,−10.67)，U3 不强行穿）与蓝田路重合段（索引 8/9）。
        public const float RingPathWidth = 0.90f;
        public static readonly int[] RingPathPavedSegmentStarts = { 0, 1, 2, 3, 5, 6, 7 };
        public const int RingPathGapSegmentStart = 4;

        /// <summary>是否落在 Ground_Collider 扩界范围内（x∈[−112,76]、z∈[−135,44]）。</summary>
        public static bool InsideGround(float x, float z) => GroundBounds.Contains(x, z);

        /// <summary>是否落在可玩区 / 取景范围内（x∈[−112,76]、z∈[−58,44]）。</summary>
        public static bool InsideView(float x, float z) => ViewBounds.Contains(x, z);
    }
}
