using System;
using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// V1a（s73，2026-12-24）：外围地形与远景层。
    /// 只加载 Blender 程序化资产 v1_outer_backdrop_s73.glb 的 6 个 mesh，重建为：
    ///   * V1_Backdrop_OuterTerrain（单件 MeshInstance3D，800×900m 起伏地形裙边）；
    ///   * V1_Backdrop_Skyline_A / _B（MultiMesh，10 + 8 件环带远景楼群）；
    ///   * V1_Backdrop_FarTree_A / _B / _C（MultiMesh，45 + 45 + 30 件远景树线）。
    /// 零碰撞、零交互、零灯光、零 Label3D，BuiltCount 不变；材质全部走 GeometryKit
    /// 共享缓存（V1OuterTerrain / V1Skyline / V1FarFoliage），AUD-541 口径不变。
    /// 摆放使用确定性表（无 Random）：全部实例位于既有校园与 16m 外环带之外
    /// （x&lt;-85 或 x&gt;85 或 z&lt;-160 或 z&gt;62），避开 Vis_GateOuterGround 顶面，
    /// 南门轴线 |x|&lt;12m 保留开口；基座高度取实际地形网格高度，不悬空。
    /// </summary>
    public partial class CampusSpike
    {
        private const string V1BackdropAsset = "v1_outer_backdrop_s73";
        private const float V1TerrainFlatY = -0.14f;

        // 与 art/tools/build_v1_outer_backdrop_s73.py 完全一致的地形网格与高度函数
        // （仅用于把远景实例基座放到渲染网格表面；不生成任何几何）。
        private static readonly float[] V1TerrainGridX =
        {
            -400f, -350f, -300f, -255f, -215f, -180f, -150f, -128f, -110f,
            -98f, -88f, -76f, -64f, -50f, -38f, -26f, -14f, 0f, 14f, 26f,
            38f, 50f, 64f, 76f, 88f, 98f, 110f, 128f, 150f, 180f, 215f,
            255f, 300f, 350f, 400f,
        };

        private static readonly float[] V1TerrainGridZ =
        {
            -500f, -450f, -400f, -350f, -305f, -265f, -230f, -200f, -176f,
            -151f, -128f, -108f, -88f, -70f, -54f, -38f, -22f, -8f, 8f, 22f,
            35f, 45f, 51f, 55f, 62f, 69f, 80f, 92f, 105f, 120f, 140f, 162f,
            185f, 207f, 229f, 250f, 276f, 306f, 340f, 380f, 400f,
        };

        // 环带天际线 18 件（A 10 / B 8）：种类、世界 x/z、朝向（度）、缩放。
        // 半径 170–258m，避开 Vis_GateOuterGround 与南门方向。
        private static readonly (string Kind, float X, float Z, float Yaw, float Scale)[] V1SkylineSpecs =
        {
            ("A", -182.43f, 132.43f, 228.0f, 0.9f),
            ("B", -226.09f, 74.29f, 235.2f, 1.05f),
            ("A", -228.36f, 1.05f, 251.4f, 1.0f),
            ("A", -185.65f, -61.36f, 270.5f, 1.15f),
            ("B", -235.37f, -134.27f, 283.7f, 1.15f),
            ("A", -170.11f, -173.14f, 302.9f, 0.9f),
            ("B", -148.66f, -240.96f, 322.1f, 1.05f),
            ("A", -66.1f, -215.27f, 341.2f, 1.1f),
            ("A", -24.4f, -298.81f, 345.4f, 0.9f),
            ("B", 32.74f, -224.96f, 19.6f, 0.95f),
            ("A", 80.26f, -208.88f, 17.8f, 1.0f),
            ("B", 115.72f, -174.53f, 39.9f, 0.95f),
            ("A", 159.6f, -145.52f, 59.1f, 1.1f),
            ("A", 179.91f, -97.2f, 72.3f, 1.0f),
            ("B", 233.92f, -43.87f, 100.5f, 1.05f),
            ("A", 207.8f, 15.92f, 104.6f, 0.9f),
            ("B", 174.51f, 66.82f, 123.8f, 1.0f),
            ("B", 160.7f, 141.51f, 143.0f, 1.1f),
        };

        // 远景树线 120 件（A 45 / B 45 / C 30）：种类、世界 x/z、缩放、朝向（度）。
        // 半径 94.9–156.2m；北/东/西为主，南墙两翼 24 件均 |x|≥23.8m（南门轴线开口）。
        private static readonly (string Kind, float X, float Z, float Scale, float Yaw)[] V1FarTreeSpecs =
        {
            ("A", -100.79f, -95.89f, 1.23f, 0.0f),
            ("B", -62.09f, -178.09f, 1.53f, 148.5f),
            ("C", 124.35f, -76.5f, 1.34f, 297.0f),
            ("A", 115.34f, -135.47f, 1.16f, 85.5f),
            ("B", -23.86f, -176.12f, 1.46f, 234.0f),
            ("A", -109.24f, -79.51f, 1.27f, 22.5f),
            ("C", -83.49f, -168.26f, 1.09f, 171.0f),
            ("B", 120.64f, -97.26f, 1.39f, 319.6f),
            ("A", 8.85f, -164.03f, 1.2f, 108.1f),
            ("B", -44.89f, -172.83f, 1.5f, 256.6f),
            ("C", 114.89f, -62.57f, 1.32f, 45.1f),
            ("A", -103.32f, -154.83f, 1.13f, 193.6f),
            ("B", 113.42f, -117.49f, 1.43f, 342.1f),
            ("A", -10.03f, -166.36f, 1.25f, 130.6f),
            ("C", -94.9f, -86.25f, 1.54f, 279.1f),
            ("B", 84.55f, -171.95f, 1.36f, 67.6f),
            ("A", -65.46f, -166.0f, 1.18f, 216.1f),
            ("B", 113.65f, -81.75f, 1.47f, 4.6f),
            ("C", -120.95f, -138.05f, 1.29f, 153.1f),
            ("A", 102.78f, -136.61f, 1.11f, 301.7f),
            ("B", -29.42f, -165.52f, 1.4f, 90.2f),
            ("A", -101.91f, -70.81f, 1.22f, 238.7f),
            ("C", 109.16f, -100.83f, 1.52f, 27.2f),
            ("B", -135.82f, -118.28f, 1.33f, 175.7f),
            ("A", 88.9f, -154.01f, 1.15f, 324.2f),
            ("B", 104.87f, -68.15f, 1.45f, 112.7f),
            ("C", 42.26f, -197.29f, 1.26f, 261.2f),
            ("A", -102.84f, -142.07f, 1.56f, 49.7f),
            ("B", 101.44f, -119.28f, 1.38f, 198.2f),
            ("A", -147.43f, -96.0f, 1.19f, 346.7f),
            ("C", 72.04f, -169.16f, 1.49f, 135.2f),
            ("B", 102.8f, -85.77f, 1.31f, 283.7f),
            ("A", -118.49f, -125.42f, 1.12f, 72.3f),
            ("B", 90.57f, -136.53f, 1.42f, 220.8f),
            ("C", -93.95f, -63.15f, 1.24f, 9.3f),
            ("A", 52.6f, -181.54f, 1.53f, 157.8f),
            ("B", 97.74f, -103.17f, 1.35f, 306.3f),
            ("A", -131.4f, -106.09f, 1.17f, 94.8f),
            ("C", 94.63f, -72.54f, 1.46f, 243.3f),
            ("B", 31.02f, -190.7f, 1.28f, 31.8f),
            ("A", -101.2f, -129.81f, 1.1f, 180.3f),
            ("B", 89.7f, -119.85f, 1.39f, 328.8f),
            ("C", -141.13f, -84.54f, 1.21f, 117.3f),
            ("A", 60.23f, -165.31f, 1.51f, 265.8f),
            ("B", 91.94f, -88.57f, 1.32f, 54.4f),
            ("A", 7.85f, -196.29f, 1.14f, 202.9f),
            ("C", -114.95f, -113.46f, 1.43f, 351.4f),
            ("B", 146.41f, -69.56f, 1.25f, 139.9f),
            ("A", 41.43f, -175.87f, 1.55f, 288.4f),
            ("B", -16.32f, -198.02f, 1.36f, 76.9f),
            ("C", -126.02f, -94.72f, 1.18f, 225.4f),
            ("A", 143.59f, -93.83f, 1.48f, 13.9f),
            ("B", 102.64f, -91.14f, 1.29f, 162.4f),
            ("A", 94.94f, -28.48f, 1.11f, 310.9f),
            ("C", 136.55f, -70.7f, 1.41f, 99.4f),
            ("B", 112.24f, 4.72f, 1.22f, 247.9f),
            ("A", 111.27f, -41.05f, 1.52f, 36.4f),
            ("B", 94.2f, -78.42f, 1.34f, 185.0f),
            ("C", 132.48f, -7.41f, 1.15f, 333.5f),
            ("A", 125.68f, -57.84f, 1.45f, 122.0f),
            ("B", 102.16f, -97.55f, 1.27f, 270.5f),
            ("A", 98.04f, -33.33f, 1.08f, 59.0f),
            ("C", 137.28f, -78.53f, 1.38f, 207.5f),
            ("B", 117.0f, -0.65f, 1.2f, 356.0f),
            ("A", 113.7f, -47.06f, 1.49f, 144.5f),
            ("B", 94.5f, -84.23f, 1.31f, 293.0f),
            ("C", 136.64f, -14.16f, 1.13f, 81.5f),
            ("A", 127.16f, -64.92f, 1.42f, 230.0f),
            ("B", 101.43f, 3.75f, 1.24f, 18.5f),
            ("A", 100.9f, -38.45f, 1.54f, 167.1f),
            ("C", 137.56f, -86.5f, 1.35f, 315.6f),
            ("B", 121.49f, -6.38f, 1.17f, 104.1f),
            ("A", 115.8f, -53.32f, 1.47f, 252.6f),
            ("B", 140.46f, -21.22f, 1.28f, 41.1f),
            ("C", -102.64f, -8.86f, 1.1f, 189.6f),
            ("A", -94.94f, -71.52f, 1.4f, 338.1f),
            ("B", -136.55f, -29.3f, 1.21f, 126.6f),
            ("A", -112.24f, -104.72f, 1.51f, 275.1f),
            ("C", -111.27f, -58.95f, 1.33f, 63.6f),
            ("B", -94.2f, -21.58f, 1.14f, 212.1f),
            ("A", -132.48f, -92.59f, 1.44f, 0.6f),
            ("B", -125.68f, -42.16f, 1.26f, 149.1f),
            ("C", -102.16f, -2.45f, 1.55f, 297.7f),
            ("A", -98.04f, -66.67f, 1.37f, 86.2f),
            ("B", -137.28f, -21.47f, 1.19f, 234.7f),
            ("A", -117.0f, -99.35f, 1.48f, 23.2f),
            ("C", -113.7f, -52.94f, 1.3f, 171.7f),
            ("B", -94.5f, -15.77f, 1.12f, 320.2f),
            ("A", -136.64f, -85.84f, 1.41f, 108.7f),
            ("B", -127.16f, -35.08f, 1.23f, 257.2f),
            ("C", -101.43f, -103.75f, 1.53f, 45.7f),
            ("A", -100.9f, -61.55f, 1.34f, 194.2f),
            ("B", -137.56f, -13.5f, 1.16f, 342.7f),
            ("A", -121.49f, -93.62f, 1.46f, 131.2f),
            ("C", -115.8f, -46.68f, 1.27f, 279.8f),
            ("B", -94.43f, -9.85f, 1.09f, 68.3f),
            ("A", 23.82f, 62.6f, 1.39f, 216.8f),
            ("B", 28.18f, 64.41f, 1.2f, 5.3f),
            ("C", 32.69f, 66.04f, 1.5f, 153.8f),
            ("A", 103.95f, 66.64f, 1.32f, 302.3f),
            ("B", 87.7f, 59.7f, 1.13f, 90.8f),
            ("A", 37.34f, 67.5f, 1.43f, 239.3f),
            ("C", 93.06f, 58.82f, 1.25f, 27.8f),
            ("B", 98.45f, 57.69f, 1.54f, 176.3f),
            ("A", 87.61f, 49.87f, 1.36f, 324.8f),
            ("B", 92.73f, 48.91f, 1.18f, 113.3f),
            ("C", 64.13f, 62.33f, 1.47f, 261.8f),
            ("A", 69.24f, 62.48f, 1.29f, 50.4f),
            ("B", -88.26f, 63.71f, 1.11f, 198.9f),
            ("A", -53.25f, 65.07f, 1.4f, 347.4f),
            ("C", -76.37f, 66.24f, 1.22f, 135.9f),
            ("B", -42.34f, 64.34f, 1.52f, 284.4f),
            ("A", -102.65f, 57.51f, 1.33f, 72.9f),
            ("B", -67.1f, 63.07f, 1.15f, 221.4f),
            ("C", -100.85f, 62.88f, 1.45f, 9.9f),
            ("A", -31.88f, 62.63f, 1.26f, 158.4f),
            ("B", -28.8f, 66.27f, 1.08f, 306.9f),
            ("A", -94.24f, 51.24f, 1.38f, 95.4f),
            ("C", -92.64f, 56.36f, 1.19f, 243.9f),
            ("B", -58.42f, 62.14f, 1.49f, 32.5f),
        };

        private void BuildV1Environment(Node3D campus)
        {
            BuildV1Backdrop(campus);
            BuildV1BoundaryGreen(campus);
            BuildV1CampusTrees(campus);
            BuildV1StreetLife(campus);
            BuildV1ShoreDetail(campus);
        }

        // ──────────────────────────────────────────────
        // V1c（s75，2026-12-25）：校内树阵与三层绿化。
        // 只加载 v1_tree_kit_s75.glb 的 7 个 mesh（4 种校内乔木 + 2 种墙外树线 +
        // 树池），重建为 V1_Trees 组下 9 个 MultiMesh（4 校内树种 + 2 树线 + 树池 +
        // 2 灌木）；零碰撞/零交互/零灯光/零 Label3D，BuiltCount 不变；材质全部走
        // GeometryKit 共享缓存（树叶复用 TreeV2LeafPlane/TreeV2LeafPine，树皮复用
        // TreeV2BarkNormal）。14 棵近路树作为实例子集并入对应树种批（不单独成批），
        // 本批统一 CastShadow=Off：perf 口径下 dc 已触顶 683 预算，开投影无余量。
        // 摆放为确定性表（无 Random）：校内 3–7 棵成簇的乔木 50–60 棵、灌木
        // 60–75 团、树池 16–20 个、墙外中景树线 40–50 棵。
        // ──────────────────────────────────────────────

        private const string V1TreeAsset = "v1_tree_kit_s75";

        // 摆放账：headless 下 MultiMesh 实例缓冲不可回读（GetInstanceTransform 恒零，
        // 既有 TreeKitV2 批次同现象），故装配时把实际写入的 XZ 落点记进静态表，
        // 供 AUD-803 与运行期探针实算间距/数量（数值与 SetInstanceTransform 逐个对应）。
        public static readonly List<Vector2> V1TreePoints = new();
        public static readonly List<Vector2> V1ShrubPoints = new();
        public static readonly List<Vector2> V1PitPoints = new();
        public static readonly List<(int Species, float Scale)> V1TreeKinds = new();
        public static float V1TreeMinGap { get; private set; }
        public static float V1ShrubMinGap { get; private set; }
        public static int V1NearTreeCount { get; private set; }

        // V1c 额外让位矩形（世界 x0,x1,z0,z1）；V1b 的 PointAllowed 保留不动。
        private static readonly (float X0, float X1, float Z0, float Z1)[] V1TreeReserveRects =
        {
            (-57f, -42.5f, -62f, -46f),     // 图书馆（东界放宽到 -42.5）
            (-36f, -30f, -64.1f, -59.9f),   // 医务室
            (5.2f, 8.8f, -25.6f, -22.4f),   // 广播室
            (17.5f, 22.5f, -29.3f, -25.7f), // 高三办公室
        };

        private static readonly (float X, float Z, float Radius)[] V1TreeReserveCircles =
        {
            (16f, -70f, 10.5f),   // 广场（r<=10.5）
            (-6f, -102f, 19f),    // 湖心（环湖草坪 r>=19）
        };

        private static bool V1TreeSpotAllowed(float x, float z)
        {
            if (Math.Abs(x) <= 6f)
                return false;   // 主路走廊加严到 |x|<=6
            if (!PointAllowed(x, z))
                return false;
            foreach (var r in V1TreeReserveRects)
            {
                if (x >= r.X0 && x <= r.X1 && z >= r.Z0 && z <= r.Z1)
                    return false;
            }
            foreach (var c in V1TreeReserveCircles)
            {
                double dx = x - c.X;
                double dz = z - c.Z;
                if (Math.Sqrt(dx * dx + dz * dz) <= c.Radius)
                    return false;
            }
            return true;
        }

        private readonly struct V1TreeCluster
        {
            public readonly float CX, CZ, RX, RZ;
            public readonly int Count;
            public readonly bool Ring;

            public V1TreeCluster(float cx, float cz, float rx, float rz, int count,
                bool ring = false)
            {
                CX = cx; CZ = cz; RX = rx; RZ = rz; Count = count; Ring = ring;
            }
        }

        // 校内 6 个树簇：南门内东西草坪 / 食堂—宿舍与停车场东侧 /
        // 宿舍北大地块 / 湖外环带 / 教学楼西翼。近路树单独成带（见下）。
        private static readonly V1TreeCluster[] V1TreeClusters =
        {
            new V1TreeCluster(-32.5f, 18f, 20.5f, 11f, 7),     // 南门内西草坪
            new V1TreeCluster( 32.5f, 18f, 20.5f, 11f, 7),     // 南门内东草坪
            new V1TreeCluster( 42f, -62f, 13f, 15f, 10),       // 食堂—宿舍/停车场东
            new V1TreeCluster( 42f,-113f, 13f, 16f, 10),       // 宿舍北大地块
            new V1TreeCluster( -6f,-102f, 20f, 26f, 6, true),  // 湖外环带 r20-26
            new V1TreeCluster(-34f, -49f, 7f, 4f, 4),          // 教学楼西翼
        };

        private sealed class V1Placed
        {
            public Vector3 Pos;
            public float Scale;
            public float Yaw;
            public int Species;
            public bool Near;
        }

        /// <summary>
        /// 语境无关的既有占据点：MultiMesh 批次在 headless 下 GetInstanceTransform
        /// 恒零、GUI 下才是真值，若靠运行期读取会让审计与实机摆放不一致；故对既有
        /// MMI 植被/石/花/草/芦苇/路灯等按源码同一公式重建坐标（确定性、可复算），
        /// 单件 MeshInstance 与长椅/路灯/电池/公告板则直接读节点变换。
        /// </summary>
        private static void CollectV1Occupied(Node3D root,
            List<(Vector3 P, float Gap)> into)
        {
            into.AddRange(BuildV1KnownOccupied());
            foreach (Node node in root.FindChildren("*", "MeshInstance3D", true, false))
            {
                var mi = (MeshInstance3D)node;
                if (!V1FoliageWord(mi.Name.ToString(), out float gap))
                    continue;
                into.Add((mi.GlobalPosition, gap));
            }
            foreach (Node node in root.FindChildren("*", "Node3D", true, false))
            {
                var n = (Node3D)node;
                string name = n.Name.ToString();
                if (name.StartsWith("Bench_", StringComparison.Ordinal)
                    || name.StartsWith("Lamp_", StringComparison.Ordinal)
                    || name.StartsWith("Battery_", StringComparison.Ordinal)
                    || name == "AnnouncementBoard")
                    into.Add((n.GlobalPosition, 2.0f));
            }
        }

        /// <summary>按源码同一公式重建的既有摆放点（世界 XZ + 最小净距）。</summary>
        private static List<(Vector3 P, float Gap)> BuildV1KnownOccupied()
        {
            var pts = new List<(Vector3 P, float Gap)>();
            void Add(float x, float z, float gap) => pts.Add((new Vector3(x, 0f, z), gap));

            // TreeKitV2 specs（含碰撞树干；TreeV2_Plane_04 已移至 -23.5,-40）
            (float X, float Z)[] kitV2 =
            {
                (-11f, 2f), (17f, 2f), (-12f, -18f), (12f, -22f), (-23.5f, -40f),
                (8f, -60f), (-16f, -10f), (12.5f, -31.5f), (-17f, -48f),
                (-8f, 12f), (8f, 14f), (-7f, 4f), (7f, 2f), (-20f, -72f),
            };
            foreach (var p in kitV2) Add(p.X, p.Z, 3.0f);

            //  Vis_Trees / Cc0_Nature / Cc0_Pines / Legacy
            (float X, float Z)[] singles =
            {
                (-14.5f, -12f), (9.5f, -20f), (15f, -34f), (29.5f, -46f),
                (-9f, -72f), (9f, -72f), (-20f, -94f), (20f, -94f),
                (-24f, -112f), (24f, -112f),
                (-26f, -88f), (11.5f, -60f), (-30f, -118f), (30f, -100f),
                (-52f, -84f), (6.2f, -27.5f), (-24f, -84f),
                (-38f, -100f), (36f, -112f), (42f, -64f), (-35f, 3f),
            };
            foreach (var p in singles) Add(p.X, p.Z, 3.0f);

            // 长椅 6 + 坐地点 2
            (float X, float Z)[] benches =
            {
                (-6f, -86f), (2f, -86f), (-12f, -46f), (5f, -20f),
                (12f, -70f), (8f, -36f), (-2.5f, -84f), (5.5f, -84f),
            };
            foreach (var p in benches) Add(p.X, p.Z, 2.0f);

            // 电池 4 + 公告板
            Add(52f, -32f, 2.0f);
            Add(-52f, -14f, 2.0f);
            Add(14f, -66f, 2.0f);
            Add(-63f, -38f, 2.0f);
            Add(9f, -46f, 2.0f);

            // 路灯：主干道 10 盏（源码线性映射）+ 环湖 4 + 操场/停车场 4 + 门前 3
            const float xScale = 6f / 9f;
            const float zScale = 89f / 62f;
            const float srcGateZ = -55f;
            for (int i = 0; i < 5; i++)
            {
                float westZ = -((-46f + 11f * i) - srcGateZ) * zScale;
                float eastZ = -((-40.5f + 11f * i) - srcGateZ) * zScale;
                float wx = -6.5f * xScale;
                if (i == 3)
                    wx = -6.5f * xScale;
                float wz = i == 3 ? eastZ : westZ;
                Add(wx, wz, 2.0f);
                Add(6.5f * xScale, eastZ, 2.0f);
            }
            (float X, float Z)[] lamps2 =
            {
                (-20f, -92f), (8f, -110f), (-19f, -112f), (7f, -113f),
                (-22f, -44f), (-52f, -14f), (22f, -40f), (52f, -10f),
                (6f, -76.5f), (26f, -76.5f), (-16.5f, -42.5f),
            };
            foreach (var p in lamps2) Add(p.X, p.Z, 2.0f);

            // 花：主路 18 + 湖岸 12 + 图书馆南 6
            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (5.35f + 0.25f * ((i * 5) % 3));
                if (i == 12)
                    x = 5.35f;
                Add(x, -6.5f - i * 4.5f, 1.6f);
            }
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.DegToRad(20f + i * 11.5f);
                float r = 16.4f + 0.35f * ((i * 3) % 3);
                Add(-6f + Mathf.Cos(a) * r, -102f + Mathf.Sin(a) * r, 1.6f);
            }
            for (int i = 0; i < 6; i++)
                Add(-40f + i * 2f, -51.8f, 1.6f);

            // 草：主路 42×2 + 湖岸 28
            for (int i = 0; i < 42; i++)
            {
                float z = -4f - i * 2f;
                for (int s = 0; s < 2; s++)
                {
                    float side = s == 0 ? -1f : 1f;
                    float x = side * (3.55f + 0.50f * ((i * 7 + s * 3) % 9) / 8f);
                    Add(x, z, 1.2f);
                }
            }
            for (int i = 0; i < 28; i++)
            {
                float a = Mathf.DegToRad(i * 360f / 28f + 7f);
                float r = 16.05f + 0.16f * ((i * 5) % 4);
                float x = -6f + Mathf.Cos(a) * r;
                float z = -102f + Mathf.Sin(a) * r;
                if (Mathf.Abs(x) < 3.3f && z > -92f)
                    continue;
                Add(x, z, 1.2f);
            }

            // 石：湖岸散石 10 + 路缘/湖岸碎石 8 簇×3
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.DegToRad(i * 36f + 14f);
                float rr = 16.9f + (i % 3) * 0.35f;
                Add(Mathf.Cos(a) * rr, -Mathf.Sin(a) * rr, 2.0f);
            }
            (float CX, float CZ, float CS)[] clusters =
            {
                (4.9f, -13f, 0.72f), (-5f, -21f, 0.64f), (5.1f, -35f, 0.82f),
                (-4.9f, -49f, 0.60f), (5f, -63f, 0.76f), (-5.1f, -77f, 0.68f),
                (4.8f, -88f, 0.62f), (-17.5f, -90f, 0.70f),
            };
            foreach (var c in clusters)
            {
                for (int k = 0; k < 3; k++)
                {
                    float a = Mathf.DegToRad(c.CX * 41f + k * 113f);
                    float rr = 0.24f + k * 0.24f;
                    Add(c.CX + Mathf.Cos(a) * rr, c.CZ + Mathf.Sin(a) * rr, 2.0f);
                }
            }

            // 芦苇 6 簇×3（湖岸滩地）
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.DegToRad(150f + i * 36f);
                float rr = 17.4f;
                float bx = Mathf.Cos(a) * rr;
                float bz = -Mathf.Sin(a) * rr;
                for (int j = 0; j < 3; j++)
                {
                    float ox = j * 0.14f - 0.14f;
                    float oz = -((j % 2) * 0.12f - 0.06f);
                    Add(bx + ox, bz + oz, 1.4f);
                }
            }
            return pts;
        }

        private static bool V1FoliageWord(string name, out float gap)
        {
            if (name.Contains("Hedge") || name.Contains("Shrub") || name.Contains("Bush")
                || name.Contains("Tree") || name.Contains("Pine") || name.Contains("Cc0"))
            {
                gap = 3.0f;
                return true;
            }
            if (name.Contains("Rock") || name.Contains("Grass") || name.Contains("Flower")
                || name.Contains("Reed") || name.Contains("Boulder"))
            {
                gap = 2.0f;
                return true;
            }
            gap = 2.0f;
            return false;
        }

        private static bool V1FarFromAll(float x, float z, List<V1Placed> trees, float minDist)
        {
            foreach (var t in trees)
            {
                float dx = x - t.Pos.X;
                float dz = z - t.Pos.Z;
                if (dx * dx + dz * dz < minDist * minDist)
                    return false;
            }
            return true;
        }

        private static bool V1FarFromPoints(float x, float z,
            List<(Vector3 P, float Gap)> points, float extra)
        {
            foreach (var p in points)
            {
                float dx = x - p.P.X;
                float dz = z - p.P.Z;
                float need = p.Gap + extra;
                if (dx * dx + dz * dz < need * need)
                    return false;
            }
            return true;
        }

        private static bool V1FarFromVectors(float x, float z, List<Vector3> pts, float minDist)
        {
            foreach (var p in pts)
            {
                float dx = x - p.X;
                float dz = z - p.Z;
                if (dx * dx + dz * dz < minDist * minDist)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// 确定性生成校内乔木：先铺 14 棵近路树（东门/西路缘，香樟/桂花各半，
        /// 供 CastShadow 近景批），再按 6 簇铺 44 棵常规树（4 种轮转）。
        /// </summary>
        private static List<V1Placed> BuildV1TreePlacements(
            List<(Vector3 P, float Gap)> occupied)
        {
            var trees = new List<V1Placed>();

            // 近路树：|x| 12.5–19.5、z 6–31 两条路缘带，每侧 7 棵。
            for (int side = 0; side < 2; side++)
            {
                float sx = side == 0 ? -1f : 1f;
                int made = 0;
                for (int attempt = 0; made < 7 && attempt < 120; attempt++)
                {
                    float h1 = V1Hash(900 + attempt * 2 + side * 501);
                    float h2 = V1Hash(950 + attempt * 2 + side * 501);
                    float x = sx * (12.5f + h1 * 7.0f);
                    float z = 6.0f + h2 * 25.0f;
                    if (!V1TreeSpotAllowed(x, z))
                        continue;
                    if (!V1FarFromAll(x, z, trees, 3.5f))
                        continue;
                    if (!V1FarFromPoints(x, z, occupied, 2.2f))
                        continue;
                    trees.Add(new V1Placed
                    {
                        Pos = new Vector3(x, 0f, z),
                        Scale = 0.90f + V1Hash(attempt + 77) * 0.30f,
                        Yaw = V1Hash(attempt + 313) * 360f,
                        Species = made % 2 == 0 ? 0 : 3,
                        Near = true,
                    });
                    made++;
                }
            }

            int ci = 0;
            foreach (var c in V1TreeClusters)
            {
                int made = 0;
                for (int attempt = 0; made < c.Count && attempt < c.Count * 60; attempt++)
                {
                    float h1 = V1Hash(ci * 1000 + attempt * 2 + 3);
                    float h2 = V1Hash(ci * 1000 + attempt * 2 + 4);
                    float ang = h1 * 6.2831855f;
                    float x;
                    float z;
                    if (c.Ring)
                    {
                        float rr = c.RX + (c.RZ - c.RX) * h2;
                        x = c.CX + Mathf.Cos(ang) * rr;
                        z = c.CZ + Mathf.Sin(ang) * rr;
                    }
                    else
                    {
                        float rr = Mathf.Sqrt(h2);
                        x = c.CX + Mathf.Cos(ang) * c.RX * rr;
                        z = c.CZ + Mathf.Sin(ang) * c.RZ * rr;
                    }
                    if (!V1TreeSpotAllowed(x, z))
                        continue;
                    if (!V1FarFromAll(x, z, trees, 3.5f))
                        continue;
                    if (!V1FarFromPoints(x, z, occupied, 2.2f))
                        continue;
                    trees.Add(new V1Placed
                    {
                        Pos = new Vector3(x, 0f, z),
                        Scale = 0.85f + V1Hash(ci * 1000 + attempt + 55) * 0.35f,
                        Yaw = V1Hash(ci * 1000 + attempt + 211) * 360f,
                        Species = (made + ci) % 4,
                        Near = false,
                    });
                    made++;
                }
                ci++;
            }
            return trees;
        }

        /// <summary>灌木：每棵树 1–2 个卫星位（2.4–4.0m）+ 树簇外缘补足到 68。</summary>
        private static List<Vector3> BuildV1ShrubPlacements(List<V1Placed> trees,
            List<(Vector3 P, float Gap)> occupied)
        {
            var shrubs = new List<Vector3>();
            int si = 0;
            foreach (var t in trees)
            {
                if (shrubs.Count >= 72)
                    break;
                for (int k = 0; k < 2; k++)
                {
                    float h1 = V1Hash(2000 + si * 2 + k);
                    float h2 = V1Hash(2200 + si * 2 + k);
                    float ang = h1 * 6.2831855f;
                    float dist = 2.4f + h2 * 1.6f;
                    float x = t.Pos.X + Mathf.Cos(ang) * dist;
                    float z = t.Pos.Z + Mathf.Sin(ang) * dist;
                    if (!V1TreeSpotAllowed(x, z))
                        continue;
                    if (!V1FarFromAll(x, z, trees, 1.2f))
                        continue;
                    if (!V1FarFromVectors(x, z, shrubs, 1.2f))
                        continue;
                    if (!V1FarFromPoints(x, z, occupied, 1.2f))
                        continue;
                    shrubs.Add(new Vector3(x, 0f, z));
                    if (shrubs.Count >= 72)
                        break;
                }
                si++;
            }
            const int target = 72;
            int ci = 0;
            foreach (var c in V1TreeClusters)
            {
                for (int attempt = 0; shrubs.Count < target && attempt < 90; attempt++)
                {
                    float h1 = V1Hash(3000 + ci * 100 + attempt * 2);
                    float h2 = V1Hash(3300 + ci * 100 + attempt * 2);
                    float ang = h1 * 6.2831855f;
                    float x;
                    float z;
                    if (c.Ring)
                    {
                        float rr = c.RX - 1.5f + h2 * 2.5f;
                        x = c.CX + Mathf.Cos(ang) * rr;
                        z = c.CZ + Mathf.Sin(ang) * rr;
                    }
                    else
                    {
                        float rr = 1.02f + h2 * 0.30f;
                        x = c.CX + Mathf.Cos(ang) * c.RX * rr;
                        z = c.CZ + Mathf.Sin(ang) * c.RZ * rr;
                    }
                    if (!V1TreeSpotAllowed(x, z))
                        continue;
                    if (!V1FarFromAll(x, z, trees, 1.2f))
                        continue;
                    if (!V1FarFromVectors(x, z, shrubs, 1.2f))
                        continue;
                    if (!V1FarFromPoints(x, z, occupied, 1.2f))
                        continue;
                    shrubs.Add(new Vector3(x, 0f, z));
                }
                ci++;
            }
            return shrubs;
        }

        /// <summary>树池：取最靠主路的 18 棵树的树根做 1.8×0.12×1.8 收边。</summary>
        private static List<Vector3> BuildV1PitPlacements(List<V1Placed> trees,
            List<Vector3> shrubs)
        {
            var pits = new List<Vector3>();
            var ordered = new List<V1Placed>(trees);
            ordered.Sort((a, b) => Math.Abs(a.Pos.X).CompareTo(Math.Abs(b.Pos.X)));
            foreach (var t in ordered)
            {
                if (pits.Count >= 18)
                    break;
                if (!V1FarFromVectors(t.Pos.X, t.Pos.Z, pits, 2.2f))
                    continue;
                if (!V1FarFromVectors(t.Pos.X, t.Pos.Z, shrubs, 1.4f))
                    continue;
                pits.Add(new Vector3(t.Pos.X, 0f, t.Pos.Z));
            }
            return pits;
        }

        /// <summary>
        /// 墙外中景树线：W/E/N 三条土带外缘分段（间距 4–7m），避让缺口与
        /// 校门轴线；基底 y=-0.07（土带顶）。40–50 棵。
        /// </summary>
        private static List<V1Placed> BuildV1TreeLinePlacements()
        {
            var list = new List<V1Placed>();
            void AddRun(bool alongX, float fixedCoord, float from, float to, float step,
                float gap0, float gap1, float y)
            {
                int i = 0;
                for (float a = from; a <= to + 1e-3f; a += step)
                {
                    float h = V1Hash(5000 + i * 17 + (alongX ? 1 : 2)
                        + (int)(fixedCoord * 10));
                    float jitter = (h - 0.5f) * 1.2f;
                    float x = alongX ? a : fixedCoord + jitter;
                    float z = alongX ? fixedCoord + jitter : a;
                    if (x > gap0 && x < gap1 && z > gap0 && z < gap1)
                        continue;   // 缺口/校门轴线让位
                    if (!PointAllowed(x, z))
                        continue;
                    list.Add(new V1Placed
                    {
                        Pos = new Vector3(x, y, z),
                        Scale = 0.85f + V1Hash(6000 + i * 13) * 0.35f,
                        Yaw = V1Hash(6500 + i * 7) * 360f,
                        Species = 1,
                        Near = false,
                    });
                    i++;
                }
            }

            // 西外土带 x=-61.2：北段、缺口南侧段、南段（避西缺口 z[-42,-34]）
            AddRun(false, -61.2f, -126f, -96f, 5.0f, -42f, -34f, -0.07f);
            AddRun(false, -61.2f, -58f, -38f, 5.0f, -42f, -34f, -0.07f);
            AddRun(false, -61.2f, -16f, 10f, 5.0f, -42f, -34f, -0.07f);
            // 东外土带 x=+61.2：北段、中段、南段（避东缺口 z[-24,-16]）
            AddRun(false, 61.2f, -126f, -96f, 5.0f, -24f, -16f, -0.07f);
            AddRun(false, 61.2f, -52f, -30f, 5.0f, -24f, -16f, -0.07f);
            AddRun(false, 61.2f, -10f, 16f, 5.0f, -24f, -16f, -0.07f);
            // 北外土带 z=-136.2：西段、东段（避北缺口 x[26,34]）
            AddRun(true, -136.2f, -62f, -38f, 5.5f, 26f, 34f, -0.07f);
            AddRun(true, -136.2f, -18f, 24f, 5.5f, 26f, 34f, -0.07f);
            return list;
        }

        private static Material V1TreeSurfaceMat(string surfaceMatName,
            Material bark, Material leaf, Material pine)
        {
            if (surfaceMatName.Contains("pine", StringComparison.OrdinalIgnoreCase))
                return pine;
            if (surfaceMatName.Contains("leaf", StringComparison.OrdinalIgnoreCase))
                return leaf;
            return bark;
        }

        private static void AddV1TreeBatch(Node3D parent, string name, Mesh source,
            List<Transform3D> transforms, Func<int, string, Material> matForSurface,
            bool castShadow, bool singleMaterialOverride, Material singleMat)
        {
            if (transforms.Count == 0)
            {
                GD.PushError($"V1c {name} 无可放置实例（素材或摆放表异常）");
                return;
            }

            Mesh mesh = (Mesh)source.Duplicate();
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                string smn = mesh.SurfaceGetMaterial(i)?.ResourceName ?? string.Empty;
                if (string.IsNullOrEmpty(smn))
                    smn = i == 0 ? "bark" : "leaf";
                mesh.SurfaceSetMaterial(i, matForSurface(i, smn));
            }

            var mm = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh,
                InstanceCount = transforms.Count,
                // 用实例实际包围盒（含 2m 余量）而不是并入全校园大盒：
                // 后者会让所有批次恒与视锥相交、无法被剔除，dc 直接超标。
                CustomAabb = V1BatchBounds(source.GetAabb(), transforms),
            };
            for (int i = 0; i < transforms.Count; i++)
                mm.SetInstanceTransform(i, transforms[i]);

            var inst = new MultiMeshInstance3D
            {
                Name = name,
                Multimesh = mm,
                CastShadow = castShadow
                    ? GeometryInstance3D.ShadowCastingSetting.On
                    : GeometryInstance3D.ShadowCastingSetting.Off,
            };
            if (singleMaterialOverride)
                inst.MaterialOverride = singleMat;
            parent.AddChild(inst);
        }

        private static float V1MinGap(List<Vector2> pts)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i < pts.Count; i++)
                for (int j = i + 1; j < pts.Count; j++)
                {
                    float dx = pts[i].X - pts[j].X;
                    float dz = pts[i].Y - pts[j].Y;
                    float d = MathF.Sqrt(dx * dx + dz * dz);
                    if (d < best)
                        best = d;
                }
            return best;
        }

        private static Transform3D V1Xf(Vector3 pos, float yawDeg, float scale)
        {
            Basis basis = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(yawDeg), 0f))
                .Scaled(new Vector3(scale, scale, scale));
            return new Transform3D(basis, pos);
        }

        /// <summary>V1c 校内树阵装配：11 个 MultiMesh（4 校内树种 + 2 近景投影 +
        /// 2 树线 + 树池 + 2 灌木）。缺资产只报错，不回退代码几何。</summary>
        private void BuildV1CampusTrees(Node3D campus)
        {
            var group = new Node3D { Name = "V1_Trees" };
            campus.AddChild(group);

            var occupied = new List<(Vector3 P, float Gap)>();
            CollectV1Occupied(campus, occupied);

            var kit = InstantiateKitAsset(V1VegAssetDir, campus, V1TreeAsset, "V1TreesKit");
            if (kit == null)
            {
                GD.PushError("V1c v1_tree_kit_s75.glb 未导入：校内树阵缺失（不回退代码几何）");
                return;
            }
            Mesh? camphor = FindKitMesh(kit, "Tree_Camphor_A");
            Mesh? plane = FindKitMesh(kit, "Tree_Plane_B");
            Mesh? cedar = FindKitMesh(kit, "Tree_Cedar_C");
            Mesh? osmanthus = FindKitMesh(kit, "Tree_Osmanthus_D");
            Mesh? lineA = FindKitMesh(kit, "TreeLine_A");
            Mesh? lineB = FindKitMesh(kit, "TreeLine_B");
            Mesh? pit = FindKitMesh(kit, "TreePit_A");
            ReleaseKitRoot(kit);

            var hedgeKit = InstantiateKitAsset(V1VegAssetDir, campus, V1HedgeAsset,
                "V1TreesHedgeKit");
            Mesh? shrubA = hedgeKit == null ? null : FindKitMesh(hedgeKit, "Shrub_A");
            Mesh? shrubB = hedgeKit == null ? null : FindKitMesh(hedgeKit, "Shrub_B");
            ReleaseKitRoot(hedgeKit);

            if (camphor == null || plane == null || cedar == null || osmanthus == null
                || lineA == null || lineB == null || pit == null
                || shrubA == null || shrubB == null)
            {
                GD.PushError("V1c v1_tree_kit_s75.glb / v1_hedge_kit_s74.glb 缺 mesh" +
                              "（不回退代码几何）");
                return;
            }

            StandardMaterial3D bark = GeometryKit.Cc0Nature("TreeV2BarkNormal",
                Cc0NatureDir + "Bark_NormalTree.png", cutout: false,
                normalPath: Cc0NatureDir + "Bark_NormalTree_Normal.png");
            bark.AlbedoColor = new Color(0.38f, 0.33f, 0.28f);
            ShaderMaterial leafPlane = GeometryKit.TreeLeaf("TreeV2LeafPlane",
                Cc0NatureDir + "Leaves_NormalTree_C.png", new Color(0.36f, 0.50f, 0.24f));
            ShaderMaterial leafPine = GeometryKit.TreeLeaf("TreeV2LeafPine",
                Cc0NatureDir + "Leaf_Pine_C.png", new Color(0.26f, 0.40f, 0.23f));
            StandardMaterial3D lineMat = GeometryKit.Solid("V1FarFoliage",
                new Color(0.13f, 0.20f, 0.14f));
            StandardMaterial3D pitMat = GeometryKit.Solid("V1TreePit",
                new Color(0.30f, 0.24f, 0.17f));
            StandardMaterial3D shrubMatA = GeometryKit.Solid("V1ShrubLeafA",
                new Color(0.22f, 0.33f, 0.17f));
            shrubMatA.Roughness = 0.97f;
            StandardMaterial3D shrubMatB = GeometryKit.Solid("V1ShrubLeafB",
                new Color(0.26f, 0.38f, 0.20f));
            shrubMatB.Roughness = 0.97f;

            var trees = BuildV1TreePlacements(occupied);
            var shrubs = BuildV1ShrubPlacements(trees, occupied);
            var pits = BuildV1PitPlacements(trees, shrubs);

            Mesh[] speciesMeshes = { camphor, plane, cedar, osmanthus };
            string[] speciesNames =
            {
                "V1_Trees_Interior_Camphor_A", "V1_Trees_Interior_Plane_B",
                "V1_Trees_Interior_Cedar_C", "V1_Trees_Interior_Osmanthus_D",
            };
            var interior = new List<Transform3D>[4];
            for (int i = 0; i < 4; i++)
                interior[i] = new List<Transform3D>();
            int nearCount = 0;
            foreach (var t in trees)
            {
                var xf = V1Xf(t.Pos, t.Yaw, t.Scale);
                if (t.Near)
                    nearCount++;
                interior[t.Species].Add(xf);
            }
            for (int i = 0; i < 4; i++)
            {
                AddV1TreeBatch(group, speciesNames[i], speciesMeshes[i], interior[i],
                    (idx, smn) => V1TreeSurfaceMat(smn, bark, leafPlane, leafPine),
                    castShadow: false, singleMaterialOverride: false, singleMat: bark);
            }

            // 墙外中景树线：A/B 两批交替
            var lineSpecs = BuildV1TreeLinePlacements();
            var la = new List<Transform3D>();
            var lb = new List<Transform3D>();
            for (int i = 0; i < lineSpecs.Count; i++)
            {
                var t = lineSpecs[i];
                if (i % 2 == 0)
                    la.Add(V1Xf(t.Pos, t.Yaw, t.Scale));
                else
                    lb.Add(V1Xf(t.Pos, t.Yaw, t.Scale));
            }
            AddV1TreeBatch(group, "V1_Trees_Line_A", lineA, la,
                (idx, smn) => lineMat, castShadow: false,
                singleMaterialOverride: true, singleMat: lineMat);
            AddV1TreeBatch(group, "V1_Trees_Line_B", lineB, lb,
                (idx, smn) => lineMat, castShadow: false,
                singleMaterialOverride: true, singleMat: lineMat);

            // 树池
            var pitXfs = new List<Transform3D>();
            foreach (var p in pits)
                pitXfs.Add(V1Xf(p, 0f, 1f));
            AddV1TreeBatch(group, "V1_Trees_Pits", pit, pitXfs,
                (idx, smn) => pitMat, castShadow: false,
                singleMaterialOverride: true, singleMat: pitMat);

            // 灌木（复用 V1b 的 Shrub_A/B 网格与共享叶色）
            var sa = new List<Transform3D>();
            var sb = new List<Transform3D>();
            for (int i = 0; i < shrubs.Count; i++)
            {
                float h1 = V1Hash(4000 + i * 2);
                float h2 = V1Hash(4200 + i * 2);
                var xf = V1Xf(shrubs[i], h1 * 360f, 0.9f + h2 * 0.25f);
                if (i % 2 == 0)
                    sa.Add(xf);
                else
                    sb.Add(xf);
            }
            AddV1TreeBatch(group, "V1_Trees_Shrubs_A", shrubA, sa,
                (idx, smn) => shrubMatA, castShadow: false,
                singleMaterialOverride: true, singleMat: shrubMatA);
            AddV1TreeBatch(group, "V1_Trees_Shrubs_B", shrubB, sb,
                (idx, smn) => shrubMatB, castShadow: false,
                singleMaterialOverride: true, singleMat: shrubMatB);

            V1TreePoints.Clear();
            V1ShrubPoints.Clear();
            V1PitPoints.Clear();
            V1TreeKinds.Clear();
            foreach (var t in trees)
            {
                V1TreePoints.Add(new Vector2(t.Pos.X, t.Pos.Z));
                V1TreeKinds.Add((t.Species, t.Scale));
            }
            foreach (var s in shrubs)
                V1ShrubPoints.Add(new Vector2(s.X, s.Z));
            foreach (var p in pits)
                V1PitPoints.Add(new Vector2(p.X, p.Z));
            V1TreeMinGap = V1MinGap(V1TreePoints);
            V1ShrubMinGap = V1MinGap(V1ShrubPoints);
            V1NearTreeCount = nearCount;
            GD.Print($"V1C_TREES group=V1_Trees trees={trees.Count} near={nearCount} " +
                     $"shrubs={shrubs.Count} pits={pits.Count} line={lineSpecs.Count} " +
                     $"gap_tree={V1TreeMinGap:F3} gap_shrub={V1ShrubMinGap:F3}");
        }

        // ──────────────────────────────────────────────
        // V1d（s76，2026-12-25）：街具与生活道具 + 停车场绿化。
        // 只加载 v1_street_kit_s76.glb 的 10 个 mesh（2 单车 / 车架 / 车棚 /
        // 宣传栏 / 横幅架 / 路桩 / 垃圾箱 / 配电箱 / 货箱），重建为 V1_Street 组下
        // 12 个 MultiMesh；另复用 v1_tree_kit_s75 的 Tree_Plane_B + TreePit_A 与
        // v1_hedge_kit_s74 的 Shrub_A 做停车场绿化。零碰撞/零交互/零灯光/
        // 零 Label3D，BuiltCount 不变；材质全部走 GeometryKit 共享缓存
        // （树叶/树皮/树池/灌木与 V1c 同名同参 = 同一缓存实例）。
        // 本批统一 CastShadow=Off（dc 预算触顶，无投影余量）；CustomAabb 取每批
        // 实例实际包围盒（V1c 的 V1BatchBounds 口径，不并入全校园大盒）。
        // dc 实测 694 超 693：按预算表预案去掉 V1_Street_Bikes_B（-1）与
        // V1_Street_Shrubs_B（-1，12 团灌木全用 Shrub_A）两个批次；
        // Bike_B / Shrub_B mesh 仍在各自 GLB 内（资产门禁过），运行期不实例化。
        // 摆放为锚点 + 哈希抖动（无 Random）：停车场中央绿岛 3 处树池树、外缘
        // 树池树 7 棵、单车棚 2 座、车架 4 个、单车 14 辆、宣传栏 3 座、横幅 6 条、
        // 路桩 16 个、垃圾箱 6 个、配电箱 3 个、货箱 14 个、灌木 12 团。
        // ──────────────────────────────────────────────

        private const string V1StreetAsset = "v1_street_kit_s76";

        // 摆放账：headless 下 MultiMesh.GetInstanceTransform 恒零（V1c 已证），
        // 故装配期把实际 SetInstanceTransform 的 XZ 落点记进静态表，供 AUD-804
        // 与运行期探针实算数量/间距（数值与实例逐个对应）。
        public static readonly List<Vector2> V1StreetTreePoints = new();
        public static readonly List<Vector2> V1StreetShrubPoints = new();
        public static readonly List<Vector2> V1StreetPitPoints = new();
        public static readonly List<Vector2> V1StreetBikePoints = new();
        public static readonly List<Vector2> V1StreetRackPoints = new();
        public static readonly List<Vector2> V1StreetShelterPoints = new();
        public static readonly List<Vector2> V1StreetBoardPoints = new();
        public static readonly List<Vector2> V1StreetBannerPoints = new();
        public static readonly List<Vector2> V1StreetBollardPoints = new();
        public static readonly List<Vector2> V1StreetBinPoints = new();
        public static readonly List<Vector2> V1StreetBoxPoints = new();
        public static readonly List<Vector2> V1StreetCratePoints = new();
        public static float V1StreetTreeMinGap { get; private set; }
        public static float V1StreetShrubMinGap { get; private set; }
        public static float V1StreetPitMinGap { get; private set; }
        public static float V1StreetBollardMinGap { get; private set; }
        public static int V1StreetTreeCount { get; private set; }
        public static int V1StreetPitCount { get; private set; }
        public static int V1StreetShrubCount { get; private set; }
        public static int V1StreetBikeCount { get; private set; }
        public static int V1StreetRackCount { get; private set; }
        public static int V1StreetShelterCount { get; private set; }
        public static int V1StreetBoardCount { get; private set; }
        public static int V1StreetBannerCount { get; private set; }
        public static int V1StreetBollardCount { get; private set; }
        public static int V1StreetBinCount { get; private set; }
        public static int V1StreetBoxCount { get; private set; }
        public static int V1StreetCrateCount { get; private set; }

        // V1d 让位矩形（世界 x0,x1,z0,z1）：建筑 footprint + 校门/门卫室 +
        // 操场/跑道 + 停车场两排车位（中央 z[-29.7,-18.3] 为车道，允许绿岛）。
        private static readonly (float X0, float X1, float Z0, float Z1)[] V1StreetReserveRects =
        {
            (-57f, -42.5f, -62f, -46f),     // 图书馆
            (-36f, -30f, -64.1f, -59.9f),   // 医务室
            (5.2f, 8.8f, -25.6f, -22.4f),   // 广播室
            (17.5f, 22.5f, -29.3f, -25.7f), // 高三办公室
            (6f, 26f, -91f, -79f),          // 宿舍楼
            (11f, 25f, -50f, -40f),         // 食堂
            (-26f, -2f, -66f, -54f),        // 一号教学楼
            (-20.5f, -7.5f, -79.5f, -68.5f),// 二号楼
            (-48f, -32f, -79.5f, -68.5f),   // 三号楼
            (10f, 14f, -4.5f, -1.5f),       // 门卫室
            (-9f, 9f, 48f, 53f),            // 校门门洞/门柱
            (-52f, -20f, -42f, -14f),       // 操场/跑道
            (19.5f, 52.5f, -35.3f, -29.7f), // 停车场北排车位
            (19.5f, 52.5f, -18.3f, -12.7f), // 停车场南排车位
        };

        private static readonly (float X, float Z, float Radius)[] V1StreetReserveCircles =
        {
            (16f, -70f, 11f),   // 广场（r<=10.5 + 让距）
            (-6f, -102f, 19f),  // 湖面
        };

        // 既有 7 辆车（Car_0..6，公式同 BuildSceneContent）
        private static readonly (float X, float Z)[] V1CarSlots =
        {
            (25.6f, -15.5f), (30.8f, -15.5f), (41.2f, -15.5f), (46.4f, -15.5f),
            (30.8f, -32.5f), (36.0f, -32.5f), (51.6f, -32.5f),
        };

        /// <summary>V1d 点位让位：主路走廊 |x|&lt;=6.5、保留矩形/圆、既有车。</summary>
        private static bool V1StreetSpotAllowed(float x, float z)
        {
            if (Math.Abs(x) <= 6.5f)
                return false;
            foreach (var r in V1StreetReserveRects)
            {
                if (x >= r.X0 && x <= r.X1 && z >= r.Z0 && z <= r.Z1)
                    return false;
            }
            foreach (var c in V1StreetReserveCircles)
            {
                double dx = x - c.X;
                double dz = z - c.Z;
                if (Math.Sqrt(dx * dx + dz * dz) <= c.Radius)
                    return false;
            }
            foreach (var car in V1CarSlots)
            {
                float dx = x - car.X;
                float dz = z - car.Z;
                if (dx * dx + dz * dz < 2.6f * 2.6f)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// 锚点 + 哈希抖动摆放（无 Random）：第 0 次尝试用精确锚点，失败再按
        /// V1Hash 抖动；仍失败记一条错误并跳过该锚点。返回世界 XZ(+Y) 列表。
        /// </summary>
        private static List<Vector3> V1StreetPlace(
            List<(float X, float Z, float Y)> anchors, float jitter, float occGap,
            List<(Vector3 P, float Gap)> occupied,
            List<Vector3>? existTrees, List<Vector3>? existShrubs, List<Vector3>? existPits,
            List<Vector3>? newTrees, List<Vector3>? newShrubs, List<Vector3>? newPits,
            float treeGap, float shrubGap, float pitGap, float selfGap)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i < anchors.Count; i++)
            {
                var (ax, az, ay) = anchors[i];
                bool done = false;
                string reason = "unknown";
                for (int attempt = 0; attempt < 6 && !done; attempt++)
                {
                    float jx = attempt == 0
                        ? 0f : (V1Hash(i * 37 + attempt * 11) - 0.5f) * jitter;
                    float jz = attempt == 0
                        ? 0f : (V1Hash(i * 53 + attempt * 17) - 0.5f) * jitter;
                    float x = ax + jx;
                    float z = az + jz;
                    if (!V1StreetSpotAllowed(x, z))
                    {
                        reason = "reserve";
                        continue;
                    }
                    if (!V1FarFromPoints(x, z, occupied, occGap))
                    {
                        reason = "occupied";
                        continue;
                    }
                    if (existTrees != null && !V1FarFromVectors(x, z, existTrees, treeGap))
                    {
                        reason = "existTree";
                        continue;
                    }
                    if (existShrubs != null && !V1FarFromVectors(x, z, existShrubs, shrubGap))
                    {
                        reason = "existShrub";
                        continue;
                    }
                    if (existPits != null && !V1FarFromVectors(x, z, existPits, pitGap))
                    {
                        reason = "existPit";
                        continue;
                    }
                    if (newTrees != null && !V1FarFromVectors(x, z, newTrees, treeGap))
                    {
                        reason = "newTree";
                        continue;
                    }
                    if (newShrubs != null && !V1FarFromVectors(x, z, newShrubs, shrubGap))
                    {
                        reason = "newShrub";
                        continue;
                    }
                    if (newPits != null && !V1FarFromVectors(x, z, newPits, pitGap))
                    {
                        reason = "newPit";
                        continue;
                    }
                    if (!V1FarFromVectors(x, z, pts, selfGap))
                    {
                        reason = "self";
                        continue;
                    }
                    pts.Add(new Vector3(x, ay, z));
                    done = true;
                }
                if (!done)
                    GD.PushError($"V1d 摆放失败 anchor={ax:F2},{az:F2} reason={reason}");
            }
            return pts;
        }

        /// <summary>
        /// V1d 批次装配：单材质件逐面换共享材质；树件按表面名映射 bark/leaf。
        /// 全部 CastShadow=Off、CustomAabb=实例实际包围盒（V1c 口径）。
        /// </summary>
        private static void AddV1StreetBatch(Node3D parent, string name, Mesh source,
            List<Transform3D> transforms, Material solid, Material? bark, Material? leaf)
        {
            if (transforms.Count == 0)
            {
                GD.PushError($"V1d {name} 无可放置实例（素材或摆放表异常）");
                return;
            }

            Mesh mesh = (Mesh)source.Duplicate();
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                if (bark != null && leaf != null)
                {
                    string smn = mesh.SurfaceGetMaterial(i)?.ResourceName ?? string.Empty;
                    if (string.IsNullOrEmpty(smn))
                        smn = i == 0 ? "bark" : "leaf";
                    mesh.SurfaceSetMaterial(i, V1TreeSurfaceMat(smn, bark, leaf, leaf));
                }
                else
                {
                    mesh.SurfaceSetMaterial(i, solid);
                }
            }

            var mm = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh,
                InstanceCount = transforms.Count,
                CustomAabb = V1BatchBounds(source.GetAabb(), transforms),
            };
            for (int i = 0; i < transforms.Count; i++)
                mm.SetInstanceTransform(i, transforms[i]);

            var inst = new MultiMeshInstance3D
            {
                Name = name,
                Multimesh = mm,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            if (bark == null)
                inst.MaterialOverride = solid;
            parent.AddChild(inst);
        }

        /// <summary>V1d 街具装配：14 个 MultiMesh + 复用树/树池/灌木。</summary>
        private void BuildV1StreetLife(Node3D campus)
        {
            var group = new Node3D { Name = "V1_Street" };
            campus.AddChild(group);

            var occupied = new List<(Vector3 P, float Gap)>();
            CollectV1Occupied(campus, occupied);

            var kit = InstantiateKitAsset(PropAssetDir, campus, V1StreetAsset, "V1StreetKit");
            if (kit == null)
            {
                GD.PushError("V1d v1_street_kit_s76.glb 未导入：街具缺失（不回退代码几何）");
                return;
            }
            Mesh? bikeA = FindKitMesh(kit, "Bike_A");
            Mesh? bikeB = FindKitMesh(kit, "Bike_B");
            Mesh? rack = FindKitMesh(kit, "BikeRack");
            Mesh? shelter = FindKitMesh(kit, "BikeShelter");
            Mesh? board = FindKitMesh(kit, "NoticeBoard_V1");
            Mesh? banner = FindKitMesh(kit, "BannerFrame");
            Mesh? bollard = FindKitMesh(kit, "Bollard");
            Mesh? bin = FindKitMesh(kit, "TrashBin_V1");
            Mesh? utility = FindKitMesh(kit, "UtilityBox");
            Mesh? crate = FindKitMesh(kit, "Crate_A");
            ReleaseKitRoot(kit);

            var treeKit = InstantiateKitAsset(V1VegAssetDir, campus, V1TreeAsset,
                "V1StreetTreeKit");
            Mesh? streetTree = treeKit == null ? null : FindKitMesh(treeKit, "Tree_Plane_B");
            Mesh? streetPit = treeKit == null ? null : FindKitMesh(treeKit, "TreePit_A");
            ReleaseKitRoot(treeKit);

            var hedgeKit = InstantiateKitAsset(V1VegAssetDir, campus, V1HedgeAsset,
                "V1StreetHedgeKit");
            Mesh? shrubA = hedgeKit == null ? null : FindKitMesh(hedgeKit, "Shrub_A");
            Mesh? shrubB = hedgeKit == null ? null : FindKitMesh(hedgeKit, "Shrub_B");
            ReleaseKitRoot(hedgeKit);

            if (bikeA == null || bikeB == null || rack == null || shelter == null
                || board == null || banner == null || bollard == null || bin == null
                || utility == null || crate == null
                || streetTree == null || streetPit == null || shrubA == null || shrubB == null)
            {
                GD.PushError("V1d v1_street_kit_s76.glb / v1_tree_kit_s75.glb / " +
                              "v1_hedge_kit_s74.glb 缺 mesh（不回退代码几何）");
                return;
            }

            // 共享材质：全部进 GeometryKit 缓存（AUD-541/804 判据；不逐实例克隆）。
            StandardMaterial3D bikeAMat = GeometryKit.Solid("V1StreetBikeA",
                new Color(0.16f, 0.18f, 0.22f));
            bikeAMat.Metallic = 0.55f;
            bikeAMat.Roughness = 0.45f;
            StandardMaterial3D rackMat = GeometryKit.Solid("V1StreetRackMetal",
                new Color(0.30f, 0.32f, 0.35f));
            rackMat.Metallic = 0.60f;
            rackMat.Roughness = 0.42f;
            StandardMaterial3D shelterMat = GeometryKit.Solid("V1StreetShelterMetal",
                new Color(0.24f, 0.30f, 0.28f));
            shelterMat.Metallic = 0.45f;
            shelterMat.Roughness = 0.50f;
            StandardMaterial3D boardMat = GeometryKit.Solid("V1StreetBoard",
                new Color(0.24f, 0.30f, 0.26f));
            boardMat.Roughness = 0.70f;
            StandardMaterial3D bannerMat = GeometryKit.Solid("V1StreetBanner",
                new Color(0.52f, 0.14f, 0.12f));
            bannerMat.Roughness = 0.85f;
            StandardMaterial3D bollardMat = GeometryKit.Solid("V1StreetBollard",
                new Color(0.34f, 0.36f, 0.38f));
            bollardMat.Metallic = 0.35f;
            bollardMat.Roughness = 0.55f;
            StandardMaterial3D binMat = GeometryKit.Solid("V1StreetBin",
                new Color(0.18f, 0.32f, 0.22f));
            binMat.Roughness = 0.75f;
            StandardMaterial3D utilityMat = GeometryKit.Solid("V1StreetUtility",
                new Color(0.44f, 0.46f, 0.42f));
            utilityMat.Metallic = 0.25f;
            utilityMat.Roughness = 0.60f;
            StandardMaterial3D crateMat = GeometryKit.Solid("V1StreetCrate",
                new Color(0.40f, 0.28f, 0.16f));
            crateMat.Roughness = 0.85f;

            // 复用 V1c 同名同参材质 → GeometryKit 缓存返回同一实例。
            StandardMaterial3D bark = GeometryKit.Cc0Nature("TreeV2BarkNormal",
                Cc0NatureDir + "Bark_NormalTree.png", cutout: false,
                normalPath: Cc0NatureDir + "Bark_NormalTree_Normal.png");
            bark.AlbedoColor = new Color(0.38f, 0.33f, 0.28f);
            ShaderMaterial leafPlane = GeometryKit.TreeLeaf("TreeV2LeafPlane",
                Cc0NatureDir + "Leaves_NormalTree_C.png", new Color(0.36f, 0.50f, 0.24f));
            StandardMaterial3D pitMat = GeometryKit.Solid("V1TreePit",
                new Color(0.30f, 0.24f, 0.17f));
            StandardMaterial3D shrubMatA = GeometryKit.Solid("V1ShrubLeafA",
                new Color(0.22f, 0.33f, 0.17f));
            shrubMatA.Roughness = 0.97f;

            var existTrees = new List<Vector3>();
            foreach (Vector2 p in V1TreePoints)
                existTrees.Add(new Vector3(p.X, 0f, p.Y));
            var existShrubs = new List<Vector3>();
            foreach (Vector2 p in V1ShrubPoints)
                existShrubs.Add(new Vector3(p.X, 0f, p.Y));
            var existPits = new List<Vector3>();
            foreach (Vector2 p in V1PitPoints)
                existPits.Add(new Vector3(p.X, 0f, p.Y));

            // ── 树木：中央绿岛 3 + 北外缘 5 + 南外缘 2 ──
            var treeAnchors = new List<(float X, float Z, float Y)>
            {
                (26f, -24f, 0f), (36f, -24f, 0f), (46f, -24f, 0f),
                (24f, -38.2f, 0f), (30f, -38.2f, 0f), (36f, -38.2f, 0f),
                (42f, -38.2f, 0f), (48f, -38.2f, 0f),
                (30f, -9.4f, 0f), (44f, -9.4f, 0f),
            };
            var treePts = V1StreetPlace(treeAnchors, 0.5f, 0.6f, occupied,
                existTrees, existShrubs, existPits,
                null, null, null, 3.5f, 1.2f, 2.2f, 3.5f);
            var newTrees = new List<Vector3>(treePts);

            // ── 树池：与树同点（树池套根） ──
            var pitPts = V1StreetPlace(treeAnchors, 0.5f, 0.5f, occupied,
                null, existShrubs, existPits,
                null, null, null, 3.5f, 1.4f, 2.2f, 2.2f);
            var newPits = new List<Vector3>(pitPts);

            // ── 灌木：绿岛周边 6 + 棚边 4 + 外缘 2 ──
            var shrubAnchors = new List<(float X, float Z, float Y)>
            {
                (24.6f, -22.3f, 0f), (27.4f, -25.7f, 0f), (34.6f, -22.1f, 0f),
                (37.4f, -25.9f, 0f), (44.6f, -22.2f, 0f), (47.4f, -25.8f, 0f),
                (26.4f, -83.6f, 0f), (31.6f, -82.8f, 0f),
                (10.5f, -38.5f, 0f), (19.2f, -37.2f, 0f),
                (30f, -36.4f, 0f), (42f, -36.4f, 0f),
            };
            var shrubPts = V1StreetPlace(shrubAnchors, 0.5f, 0.4f, occupied,
                existTrees, existShrubs, existPits,
                newTrees, null, newPits, 1.2f, 1.2f, 1.4f, 1.2f);
            var newShrubs = new List<Vector3>(shrubPts);

            // ── 单车棚 2 座 ──
            var shelterPts = V1StreetPlace(new List<(float X, float Z, float Y)>
                {
                    (28.5f, -84f, 0f), (16f, -39f, 0f),
                }, 0.3f, 0.8f, occupied,
                existTrees, existShrubs, existPits,
                newTrees, newShrubs, newPits, 2.0f, 1.2f, 1.6f, 8f);

            // ── 车架 4 个 ──
            var rackPts = V1StreetPlace(new List<(float X, float Z, float Y)>
                {
                    (27.0f, -80.6f, 0f), (29.4f, -80.6f, 0f),
                    (12.0f, -36.5f, 0f), (12.8f, -39.6f, 0f),
                }, 0.3f, 0.8f, occupied,
                existTrees, existShrubs, existPits,
                newTrees, newShrubs, newPits, 2.0f, 1.2f, 1.6f, 2.5f);

            // ── 单车 14 辆（A 棚 11 + B 棚 3；长度沿 X、沿 Z 排列） ──
            var bikeAnchors = new List<(float X, float Z, float Y)>();
            for (int i = 0; i < 11; i++)
                bikeAnchors.Add((28.5f, -82.4f - 0.75f * i, 0f));
            for (int i = 0; i < 3; i++)
                bikeAnchors.Add((16.0f, -38.3f - 0.62f * i, 0f));
            var bikePts = V1StreetPlace(bikeAnchors, 0.12f, 0.4f, occupied,
                existTrees, existShrubs, existPits,
                newTrees, newShrubs, newPits, 2.0f, 1.0f, 1.4f, 0.6f);

            // ── 宣传栏 3 座 ──
            var boardPts = V1StreetPlace(new List<(float X, float Z, float Y)>
                {
                    (20f, -55f, 0f), (27f, -79f, 0f), (22f, -36.2f, 0f),
                }, 0.3f, 0.6f, occupied,
                existTrees, existShrubs, existPits,
                newTrees, newShrubs, newPits, 2.4f, 1.2f, 1.8f, 12f);

            // ── 横幅 6 条 ──
            var bannerPts = V1StreetPlace(new List<(float X, float Z, float Y)>
                {
                    (7.5f, -16f, 0f), (-7.5f, -34f, 0f), (7.5f, -52f, 0f),
                    (-8.5f, -80f, 0f), (-8.5f, -20f, 0f), (-52.5f, -25f, 0f),
                }, 0.3f, 0.5f, occupied,
                existTrees, existShrubs, existPits,
                newTrees, newShrubs, newPits, 2.4f, 1.2f, 1.8f, 12f);

            // ── 路桩 16 个 ──
            var bollardPts = V1StreetPlace(new List<(float X, float Z, float Y)>
                {
                    (17.0f, -24f, 0f), (17.0f, -25.5f, 0f), (17.0f, -27f, 0f),
                    (17.0f, -28.5f, 0f), (17.5f, -30f, 0f), (17.5f, -31.5f, 0f),
                    (-7.6f, 44f, 0f), (7.6f, 44f, 0f),
                    (-7.6f, 45.5f, 0f), (7.6f, 45.5f, 0f),
                    (-7.6f, 47f, 0f), (7.6f, 47f, 0f),
                    (14f, -56.5f, 0f), (14.5f, -58f, 0f),
                    (-7.6f, 41.5f, 0f), (7.6f, 41.5f, 0f),
                }, 0.08f, 0.3f, occupied,
                existTrees, existShrubs, existPits,
                newTrees, newShrubs, newPits, 2.0f, 1.0f, 1.4f, 1.2f);

            // ── 垃圾箱 6 个 ──
            var binPts = V1StreetPlace(new List<(float X, float Z, float Y)>
                {
                    (24f, -56f, 0f), (20f, -58f, 0f), (25.4f, -41.5f, 0f),
                    (-30f, -44f, 0f), (27f, -74f, 0f), (24.5f, -92.5f, 0f),
                }, 0.3f, 0.4f, occupied,
                existTrees, existShrubs, existPits,
                newTrees, newShrubs, newPits, 2.0f, 1.2f, 1.4f, 2.5f);

            // ── 配电箱 3 个 ──
            var boxPts = V1StreetPlace(new List<(float X, float Z, float Y)>
                {
                    (26.6f, -81.0f, 0f), (10.2f, -42.5f, 0f), (-14f, -53.4f, 0f),
                }, 0.2f, 0.4f, occupied,
                existTrees, existShrubs, existPits,
                newTrees, newShrubs, newPits, 2.0f, 1.2f, 1.4f, 8f);

            // ── 货箱 9 个落地（另有 3 个叠层直接落位） ──
            var cratePts = V1StreetPlace(new List<(float X, float Z, float Y)>
                {
                    (13f, -51.6f, 0f), (13.65f, -51.6f, 0f),
                    (27.5f, -91.6f, 0f), (28.1f, -91.2f, 0f),
                    (22.5f, -54.0f, 0f), (23.1f, -54.0f, 0f),
                    (27.2f, -50.0f, 0f), (27.8f, -50.0f, 0f),
                    (25.5f, -48.5f, 0f),
                }, 0.12f, 0.4f, occupied,
                existTrees, existShrubs, existPits,
                newTrees, newShrubs, newPits, 2.0f, 1.0f, 1.4f, 0.5f);
            cratePts.Add(new Vector3(13.3f, 0.56f, -51.6f));
            cratePts.Add(new Vector3(27.2f, 0.56f, -50.0f));
            cratePts.Add(new Vector3(25.5f, 0.56f, -48.5f));

            // ── 组装批次 ──
            var treeXfs = new List<Transform3D>();
            for (int i = 0; i < treePts.Count; i++)
            {
                float scale = 0.90f + V1Hash(700 + i * 2) * 0.18f;
                treeXfs.Add(V1Xf(treePts[i], V1Hash(740 + i * 3) * 360f, scale));
            }
            AddV1StreetBatch(group, "V1_Street_Trees_Plane_B", streetTree, treeXfs,
                bark, bark, leafPlane);

            var pitXfs = new List<Transform3D>();
            foreach (Vector3 p in pitPts)
                pitXfs.Add(V1Xf(p, 0f, 1f));
            AddV1StreetBatch(group, "V1_Street_Pits", streetPit, pitXfs,
                pitMat, null, null);

            var sa = new List<Transform3D>();
            for (int i = 0; i < shrubPts.Count; i++)
            {
                float h1 = V1Hash(760 + i * 2);
                float h2 = V1Hash(780 + i * 2);
                sa.Add(V1Xf(shrubPts[i], h1 * 360f, 0.9f + h2 * 0.25f));
            }
            // dc 预算无余量（实测 693/694 抖动）：灌木只用 Shrub_A 一个批次（12 团）；
            // Shrub_B mesh 仍在 v1_hedge_kit_s74.glb 内，运行期不实例化。
            AddV1StreetBatch(group, "V1_Street_Shrubs_A", shrubA, sa,
                shrubMatA, null, null);

            var shelterXfs = new List<Transform3D>();
            for (int i = 0; i < shelterPts.Count; i++)
                shelterXfs.Add(V1Xf(shelterPts[i], i == 0 ? 90f : 0f, 1f));
            AddV1StreetBatch(group, "V1_Street_BikeShelters", shelter, shelterXfs,
                shelterMat, null, null);

            var rackXfs = new List<Transform3D>();
            for (int i = 0; i < rackPts.Count; i++)
            rackXfs.Add(V1Xf(rackPts[i], i >= 2 ? 90f : 0f, 1f));
            AddV1StreetBatch(group, "V1_Street_BikeRacks", rack, rackXfs,
                rackMat, null, null);

            var bikesA = new List<Transform3D>();
            var bikesB = new List<Transform3D>();
            for (int i = 0; i < bikePts.Count; i++)
            {
                float yaw = (V1Hash(800 + i * 2) - 0.5f) * 24f;
                float scale = 0.96f + V1Hash(820 + i * 2) * 0.08f;
                var xf = V1Xf(bikePts[i], yaw, scale);
                if (i % 2 == 0)
                    bikesA.Add(xf);
                else
                    bikesB.Add(xf);
            }
            // dc 预算触顶（实测 694 超 693）：本批只保留 1 个单车批次，
            // 14 辆全部用 Bike_A；Bike_B 仍在 GLB 内（资产门禁过），运行期不实例化。
            bikesA.AddRange(bikesB);
            AddV1StreetBatch(group, "V1_Street_Bikes_A", bikeA, bikesA,
                bikeAMat, null, null);

            var boardXfs = new List<Transform3D>();
            for (int i = 0; i < boardPts.Count; i++)
            {
                float yaw = i == 0 ? 0f : (i == 1 ? 180f : -90f);
                boardXfs.Add(V1Xf(boardPts[i], yaw, 1f));
            }
            AddV1StreetBatch(group, "V1_Street_NoticeBoards", board, boardXfs,
                boardMat, null, null);

            var bannerXfs = new List<Transform3D>();
            for (int i = 0; i < bannerPts.Count; i++)
                bannerXfs.Add(V1Xf(bannerPts[i], 90f, 1f));
            AddV1StreetBatch(group, "V1_Street_Banners", banner, bannerXfs,
                bannerMat, null, null);

            var bollardXfs = new List<Transform3D>();
            foreach (Vector3 p in bollardPts)
                bollardXfs.Add(V1Xf(p, 0f, 1f));
            AddV1StreetBatch(group, "V1_Street_Bollards", bollard, bollardXfs,
                bollardMat, null, null);

            var binXfs = new List<Transform3D>();
            for (int i = 0; i < binPts.Count; i++)
                binXfs.Add(V1Xf(binPts[i], V1Hash(900 + i * 2) * 360f, 1f));
            AddV1StreetBatch(group, "V1_Street_TrashBins", bin, binXfs,
                binMat, null, null);

            var boxXfs = new List<Transform3D>();
            foreach (Vector3 p in boxPts)
                boxXfs.Add(V1Xf(p, 0f, 1f));
            AddV1StreetBatch(group, "V1_Street_UtilityBoxes", utility, boxXfs,
                utilityMat, null, null);

            var crateXfs = new List<Transform3D>();
            for (int i = 0; i < cratePts.Count; i++)
                crateXfs.Add(V1Xf(cratePts[i], V1Hash(950 + i * 2) * 90f, 1f));
            AddV1StreetBatch(group, "V1_Street_Crates", crate, crateXfs,
                crateMat, null, null);

            // ── 摆放账落盘（供 AUD-804 与探针） ──
            V1StreetTreePoints.Clear();
            V1StreetShrubPoints.Clear();
            V1StreetPitPoints.Clear();
            V1StreetBikePoints.Clear();
            V1StreetRackPoints.Clear();
            V1StreetShelterPoints.Clear();
            V1StreetBoardPoints.Clear();
            V1StreetBannerPoints.Clear();
            V1StreetBollardPoints.Clear();
            V1StreetBinPoints.Clear();
            V1StreetBoxPoints.Clear();
            V1StreetCratePoints.Clear();
            foreach (Vector3 p in treePts)
                V1StreetTreePoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in shrubPts)
                V1StreetShrubPoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in pitPts)
                V1StreetPitPoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in bikePts)
                V1StreetBikePoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in rackPts)
                V1StreetRackPoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in shelterPts)
                V1StreetShelterPoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in boardPts)
                V1StreetBoardPoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in bannerPts)
                V1StreetBannerPoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in bollardPts)
                V1StreetBollardPoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in binPts)
                V1StreetBinPoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in boxPts)
                V1StreetBoxPoints.Add(new Vector2(p.X, p.Z));
            foreach (Vector3 p in cratePts)
                V1StreetCratePoints.Add(new Vector2(p.X, p.Z));

            V1StreetTreeCount = treePts.Count;
            V1StreetPitCount = pitPts.Count;
            V1StreetShrubCount = shrubPts.Count;
            V1StreetBikeCount = bikePts.Count;
            V1StreetRackCount = rackPts.Count;
            V1StreetShelterCount = shelterPts.Count;
            V1StreetBoardCount = boardPts.Count;
            V1StreetBannerCount = bannerPts.Count;
            V1StreetBollardCount = bollardPts.Count;
            V1StreetBinCount = binPts.Count;
            V1StreetBoxCount = boxPts.Count;
            V1StreetCrateCount = cratePts.Count;
            V1StreetTreeMinGap = V1MinGap(V1StreetTreePoints);
            V1StreetShrubMinGap = V1MinGap(V1StreetShrubPoints);
            V1StreetPitMinGap = V1MinGap(V1StreetPitPoints);
            V1StreetBollardMinGap = V1MinGap(V1StreetBollardPoints);

            GD.Print($"V1D_STREET group=V1_Street trees={treePts.Count} pits={pitPts.Count} " +
                     $"shrubs={shrubPts.Count} bikes={bikePts.Count} racks={rackPts.Count} " +
                     $"shelters={shelterPts.Count} boards={boardPts.Count} " +
                     $"banners={bannerPts.Count} bollards={bollardPts.Count} " +
                     $"bins={binPts.Count} boxes={boxPts.Count} crates={cratePts.Count} " +
                     $"gap_tree={V1StreetTreeMinGap:F3} gap_shrub={V1StreetShrubMinGap:F3} " +
                     $"gap_pit={V1StreetPitMinGap:F3} gap_bollard={V1StreetBollardMinGap:F3}");
        }

        // ──────────────────────────────────────────────
        // V1e（s77，2026-12-25）：湖岸与草坪地被。
        // 只加载 v1_shore_kit_s77.glb 的 3 个 mesh（芦苇簇 / 卵石群 / 花丛），
        // 重建为 V1_Shore 组下 5 个 MultiMesh（芦苇 1 + 卵石 1 + 花 2 色 + 草 1，
        // 草复用既有 veg_grass_tuft 网格与 Cc0GrassTufts 共享材质）；零碰撞/
        // 零交互/零灯光/零 Label3D，BuiltCount 不变；材质全部走 GeometryKit
        // 共享缓存。本批统一 CastShadow=Off（dc 预算触顶，无投影余量）；
        // CustomAabb 取每批实例实际包围盒（V1BatchBounds，不并入全校园大盒）。
        // Σsurface=5（Reeds 1 + Pebbles 1 + Grass 1 + Flowers 2 色 × 1）：
        // 工单原计划 3 色 = 6（绝对上限），实测 dc 699/698/698 命中「≥699 砍到
        // 2 色」预案，故去掉 V1Shore_Flowers_Yellow（-1），相对 V1d rew1 基线
        // dc=692 → 预期 ≤697（绝对红线 699）。
        // 摆放为弧段哈希（无 Random）：芦苇 60–75 簇按 3–8 簇成丛、卵石 40–55 组、
        // 花 30–38 簇（两色 cream/pink 轮转）、草 100–130 簇；全部 y=0（校内平地，湖岸外环带
        // 亦为平地；水碟在 y=0.3、岸堤在 r≤15.9，本批落点 r≥16.2 不触水）。
        // ──────────────────────────────────────────────

        private const string V1ShoreAsset = "v1_shore_kit_s77";
        private const float V1LakeCenterX = -6f;
        private const float V1LakeCenterZ = -102f;

        // 摆放账：headless 下 MultiMesh.GetInstanceTransform 恒零（V1c/V1d 已证），
        // 故装配期把实际 SetInstanceTransform 的 XZ 落点记进静态表，供 AUD-805
        // 与运行期探针实算数量/间距（数值与实例逐个对应）。
        public static readonly List<Vector2> V1ShoreReedPoints = new();
        public static readonly List<Vector2> V1ShorePebblePoints = new();
        public static readonly List<Vector2> V1ShoreFlowerCreamPoints = new();
        public static readonly List<Vector2> V1ShoreFlowerPinkPoints = new();
        public static readonly List<Vector2> V1ShoreGrassPoints = new();
        // 初始让位账（既有公式占据点 + V1c 树/灌/池 + V1d 街具），供跨批最小净距实算。
        public static readonly List<Vector2> V1ShoreBlockedPoints = new();

        public static int V1ShoreReedCount { get; private set; }
        public static int V1ShorePebbleCount { get; private set; }
        public static int V1ShoreFlowerCreamCount { get; private set; }
        public static int V1ShoreFlowerPinkCount { get; private set; }
        public static int V1ShoreFlowerTotalCount => V1ShoreFlowerCreamCount
            + V1ShoreFlowerPinkCount;
        public static int V1ShoreGrassCount { get; private set; }

        public static float V1ShoreReedMinGap { get; private set; }
        public static float V1ShorePebbleMinGap { get; private set; }
        public static float V1ShoreFlowerMinGap { get; private set; }
        public static float V1ShoreGrassMinGap { get; private set; }
        public static float V1ShoreReedPebbleGap { get; private set; }
        public static float V1ShoreReedFlowerGap { get; private set; }
        public static float V1ShorePebbleFlowerGap { get; private set; }
        public static float V1ShoreGrassVsExistingGap { get; private set; }

        // 南门内 / 宿舍前的可见草坪边（湖环外围草坪之外的花丛补位区）。
        private static readonly (float X0, float X1, float Z0, float Z1)[] V1ShoreLawnRects =
        {
            (-34f, -12f, 8f, 34f),      // 南门内西草坪
            (12f, 34f, 8f, 34f),        // 南门内东草坪
            (30f, 46f, -68f, -80f),     // 宿舍前东侧草坪边
        };

        /// <summary>
        /// V1e 让位：主路 |x|≤6.5、建筑/操场/停车场/校门保留矩形（沿用 V1d 表）、
        /// 宿舍前广场 r≤11、湖心水面 r&lt;16 不放。
        /// </summary>
        private static bool V1ShoreSpotAllowed(float x, float z)
        {
            if (Math.Abs(x) <= 6.5f)
                return false;
            foreach (var r in V1StreetReserveRects)
            {
                if (x >= r.X0 && x <= r.X1 && z >= r.Z0 && z <= r.Z1)
                    return false;
            }
            double dx = x - 16.0;
            double dz = z + 70.0;
            if (Math.Sqrt(dx * dx + dz * dz) <= 11.0)
                return false;
            dx = x - V1LakeCenterX;
            dz = z - V1LakeCenterZ;
            if (Math.Sqrt(dx * dx + dz * dz) < 16.0)
                return false;
            return true;
        }

        private static bool V1ShoreCandidate(float x, float z,
            List<(Vector3 P, float Gap)> blocked, List<Vector3> own,
            float selfGap, float blockedExtra)
        {
            if (!V1FarFromVectors(x, z, own, selfGap))
                return false;
            return V1FarFromPoints(x, z, blocked, blockedExtra);
        }

        /// <summary>芦苇弧段斑块：每斑块 3–8 簇（r 16.2–17.6）。</summary>
        private static void AddV1ShoreReedPatches(List<Vector3> pts,
            List<(Vector3 P, float Gap)> blocked, int patchCount,
            float blockedExtra, float selfGap, int seedBase)
        {
            for (int k = 0; k < patchCount && pts.Count < 75; k++)
            {
                float ca = V1Hash(seedBase + 101 + k * 7) * 6.2831855f;
                float cr = 16.35f + V1Hash(seedBase + 102 + k * 7) * 1.10f;
                int target = 3 + (int)(V1Hash(seedBase + 103 + k * 7) * 6f);
                int made = 0;
                for (int j = 0; j < target * 12 && made < target && pts.Count < 75; j++)
                {
                    float h1 = V1Hash(seedBase + 1000 + k * 100 + j * 2);
                    float h2 = V1Hash(seedBase + 1000 + k * 100 + j * 2 + 1);
                    float a = ca + (h1 - 0.5f) * 0.45f;
                    float r = Mathf.Clamp(cr + (h2 - 0.5f) * 1.30f, 16.2f, 17.6f);
                    float x = V1LakeCenterX + Mathf.Cos(a) * r;
                    float z = V1LakeCenterZ - Mathf.Sin(a) * r;
                    if (!V1ShoreSpotAllowed(x, z))
                        continue;
                    if (!V1ShoreCandidate(x, z, blocked, pts, selfGap, blockedExtra))
                        continue;
                    pts.Add(new Vector3(x, 0f, z));
                    made++;
                }
            }
        }

        /// <summary>
        /// 芦苇：三段渐进摆放——①严格（离既有占据点 +0.25m）→ ②贴既有账 gap →
        /// ③全环兜底扫描；目标 68 簇（区间 60–75）。
        /// </summary>
        private static List<Vector3> BuildV1ShoreReedPlacements(
            List<(Vector3 P, float Gap)> blocked)
        {
            var pts = new List<Vector3>();
            AddV1ShoreReedPatches(pts, blocked, 18, 0.25f, 0.75f, 0);
            if (pts.Count < 68)
                AddV1ShoreReedPatches(pts, blocked, 24, 0.0f, 0.75f, 100000);
            for (int attempt = 0; attempt < 20000 && pts.Count < 68; attempt++)
            {
                float a = V1Hash(200000 + attempt * 2) * 6.2831855f;
                float r = 16.2f + V1Hash(200001 + attempt * 2) * 1.4f;
                float x = V1LakeCenterX + Mathf.Cos(a) * r;
                float z = V1LakeCenterZ - Mathf.Sin(a) * r;
                if (!V1ShoreSpotAllowed(x, z))
                    continue;
                if (!V1ShoreCandidate(x, z, blocked, pts, 0.6f, 0.0f))
                    continue;
                pts.Add(new Vector3(x, 0f, z));
            }
            return pts;
        }

        /// <summary>卵石群：r 16.6–18.8 环带，组间距 ≥1.0m。</summary>
        private static List<Vector3> BuildV1ShorePebblePlacements(
            List<(Vector3 P, float Gap)> blocked)
        {
            var pts = new List<Vector3>();
            const int target = 48;
            for (int attempt = 0; attempt < 24000 && pts.Count < target; attempt++)
            {
                float a = V1Hash(60000 + attempt * 2) * 6.2831855f;
                float r = 16.6f + V1Hash(60001 + attempt * 2) * 2.2f;
                float x = V1LakeCenterX + Mathf.Cos(a) * r;
                float z = V1LakeCenterZ - Mathf.Sin(a) * r;
                if (!V1ShoreSpotAllowed(x, z))
                    continue;
                if (!V1ShoreCandidate(x, z, blocked, pts, 1.0f, 0.25f))
                    continue;
                pts.Add(new Vector3(x, 0f, z));
            }
            return pts;
        }

        /// <summary>花丛：先湖环外围草坪 r 18–23，再南门内/宿舍前草坪边；间距 ≥1.5m。</summary>
        private static List<Vector3> BuildV1ShoreFlowerPlacements(
            List<(Vector3 P, float Gap)> blocked)
        {
            var pts = new List<Vector3>();
            const int target = 34;
            for (int attempt = 0; attempt < 16000 && pts.Count < target; attempt++)
            {
                float a = V1Hash(70000 + attempt * 2) * 6.2831855f;
                float r = 18.0f + V1Hash(70001 + attempt * 2) * 5.0f;
                float x = V1LakeCenterX + Mathf.Cos(a) * r;
                float z = V1LakeCenterZ - Mathf.Sin(a) * r;
                if (!V1ShoreSpotAllowed(x, z))
                    continue;
                if (!V1ShoreCandidate(x, z, blocked, pts, 1.5f, 0.25f))
                    continue;
                pts.Add(new Vector3(x, 0f, z));
            }
            for (int attempt = 0; attempt < 16000 && pts.Count < target; attempt++)
            {
                var rect = V1ShoreLawnRects[attempt % V1ShoreLawnRects.Length];
                float x = rect.X0 + V1Hash(80000 + attempt * 2) * (rect.X1 - rect.X0);
                float z = rect.Z0 + V1Hash(80001 + attempt * 2) * (rect.Z1 - rect.Z0);
                if (!V1ShoreSpotAllowed(x, z))
                    continue;
                if (!V1ShoreCandidate(x, z, blocked, pts, 1.5f, 0.25f))
                    continue;
                pts.Add(new Vector3(x, 0f, z));
            }
            return pts;
        }

        /// <summary>草簇：湖环岸坡/草坪 r 17–20 + 少量草坪边；间距 ≥0.35m。</summary>
        private static List<Vector3> BuildV1ShoreGrassPlacements(
            List<(Vector3 P, float Gap)> blocked)
        {
            var pts = new List<Vector3>();
            const int target = 115;
            for (int attempt = 0; attempt < 60000 && pts.Count < target; attempt++)
            {
                float a = V1Hash(90000 + attempt * 2) * 6.2831855f;
                float r = 17.0f + V1Hash(90001 + attempt * 2) * 3.0f;
                float x = V1LakeCenterX + Mathf.Cos(a) * r;
                float z = V1LakeCenterZ - Mathf.Sin(a) * r;
                if (!V1ShoreSpotAllowed(x, z))
                    continue;
                if (!V1ShoreCandidate(x, z, blocked, pts, 0.35f, 0.15f))
                    continue;
                pts.Add(new Vector3(x, 0f, z));
            }
            for (int attempt = 0; attempt < 40000 && pts.Count < target; attempt++)
            {
                var rect = V1ShoreLawnRects[attempt % V1ShoreLawnRects.Length];
                float x = rect.X0 + V1Hash(95000 + attempt * 2) * (rect.X1 - rect.X0);
                float z = rect.Z0 + V1Hash(95001 + attempt * 2) * (rect.Z1 - rect.Z0);
                if (!V1ShoreSpotAllowed(x, z))
                    continue;
                if (!V1ShoreCandidate(x, z, blocked, pts, 0.35f, 0.15f))
                    continue;
                pts.Add(new Vector3(x, 0f, z));
            }
            return pts;
        }

        /// <summary>V1e 批次装配：单材质件逐面换共享材质；CastShadow=Off。</summary>
        private static void AddV1ShoreBatch(Node3D parent, string name, Mesh source,
            Material mat, List<Transform3D> transforms)
        {
            if (transforms.Count == 0)
            {
                GD.PushError($"V1e {name} 无可放置实例（素材或摆放表异常）");
                return;
            }
            Mesh mesh = (Mesh)source.Duplicate();
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
                mesh.SurfaceSetMaterial(i, mat);

            var mm = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh,
                InstanceCount = transforms.Count,
                CustomAabb = V1BatchBounds(source.GetAabb(), transforms),
            };
            for (int i = 0; i < transforms.Count; i++)
                mm.SetInstanceTransform(i, transforms[i]);

            parent.AddChild(new MultiMeshInstance3D
            {
                Name = name,
                Multimesh = mm,
                MaterialOverride = mat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }

        private static float V1CrossGap(List<Vector2> a, List<Vector2> b)
        {
            float best = float.PositiveInfinity;
            foreach (Vector2 pa in a)
            {
                foreach (Vector2 pb in b)
                {
                    float dx = pa.X - pb.X;
                    float dz = pa.Y - pb.Y;
                    float d = MathF.Sqrt(dx * dx + dz * dz);
                    if (d < best)
                        best = d;
                }
            }
            return best;
        }

        /// <summary>V1e 湖岸地被装配：6 个 MultiMesh（芦苇/卵石/花 3 色/草）。</summary>
        private void BuildV1ShoreDetail(Node3D campus)
        {
            var group = new Node3D { Name = "V1_Shore" };
            campus.AddChild(group);

            var kit = InstantiateKitAsset(V1VegAssetDir, campus, V1ShoreAsset, "V1ShoreKit");
            if (kit == null)
            {
                GD.PushError("V1e v1_shore_kit_s77.glb 未导入：湖岸地被缺失（不回退代码几何）");
                return;
            }
            Mesh? reedMesh = FindKitMesh(kit, "ReedClump_A");
            Mesh? pebbleMesh = FindKitMesh(kit, "PebbleCluster_A");
            Mesh? flowerMesh = FindKitMesh(kit, "FlowerBed_A");
            ReleaseKitRoot(kit);
            Mesh? grassMesh = LoadVegMesh("veg_grass_tuft");

            if (reedMesh == null || pebbleMesh == null || flowerMesh == null
                || grassMesh == null)
            {
                GD.PushError("V1e v1_shore_kit_s77.glb / veg_grass_tuft.glb 缺 mesh" +
                              "（不回退代码几何）");
                return;
            }

            var occupied = new List<(Vector3 P, float Gap)>();
            CollectV1Occupied(campus, occupied);
            var blocked = new List<(Vector3 P, float Gap)>(occupied);
            foreach (Vector2 p in V1TreePoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 3.0f));
            foreach (Vector2 p in V1ShrubPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 1.2f));
            foreach (Vector2 p in V1PitPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 2.2f));
            foreach (Vector2 p in V1StreetTreePoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 3.0f));
            foreach (Vector2 p in V1StreetShrubPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 1.2f));
            foreach (Vector2 p in V1StreetPitPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 2.2f));
            foreach (Vector2 p in V1StreetBoardPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 2.4f));
            foreach (Vector2 p in V1StreetBannerPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 2.4f));
            foreach (Vector2 p in V1StreetBollardPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 2.0f));
            foreach (Vector2 p in V1StreetBinPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 2.0f));
            foreach (Vector2 p in V1StreetBoxPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 2.0f));
            foreach (Vector2 p in V1StreetCratePoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 2.0f));
            foreach (Vector2 p in V1StreetShelterPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 2.0f));
            foreach (Vector2 p in V1StreetRackPoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 2.0f));
            foreach (Vector2 p in V1StreetBikePoints)
                blocked.Add((new Vector3(p.X, 0f, p.Y), 1.2f));

            V1ShoreReedPoints.Clear();
            V1ShorePebblePoints.Clear();
            V1ShoreFlowerCreamPoints.Clear();
            V1ShoreFlowerPinkPoints.Clear();
            V1ShoreGrassPoints.Clear();
            V1ShoreBlockedPoints.Clear();
            foreach ((Vector3 P, float Gap) b in blocked)
                V1ShoreBlockedPoints.Add(new Vector2(b.P.X, b.P.Z));

            // ── 芦苇 → 卵石 → 花 → 草：后者让前者 ──
            var reeds = BuildV1ShoreReedPlacements(blocked);
            foreach (Vector3 p in reeds)
            {
                V1ShoreReedPoints.Add(new Vector2(p.X, p.Z));
                blocked.Add((p, 0.6f));
            }

            var pebbles = BuildV1ShorePebblePlacements(blocked);
            foreach (Vector3 p in pebbles)
            {
                V1ShorePebblePoints.Add(new Vector2(p.X, p.Z));
                blocked.Add((p, 0.6f));
            }

            var flowers = BuildV1ShoreFlowerPlacements(blocked);
            for (int i = 0; i < flowers.Count; i++)
            {
                Vector3 p = flowers[i];
                if (i % 2 == 0)
                    V1ShoreFlowerCreamPoints.Add(new Vector2(p.X, p.Z));
                else
                    V1ShoreFlowerPinkPoints.Add(new Vector2(p.X, p.Z));
                blocked.Add((p, 0.6f));
            }

            var grass = BuildV1ShoreGrassPlacements(blocked);
            foreach (Vector3 p in grass)
                V1ShoreGrassPoints.Add(new Vector2(p.X, p.Z));

            // ── 共享材质（GeometryKit 缓存；草复用既有 Cc0GrassTufts） ──
            StandardMaterial3D reedMat = GeometryKit.Solid("V1ShoreReed",
                new Color(0.40f, 0.46f, 0.24f));
            reedMat.Roughness = 0.85f;
            StandardMaterial3D pebbleMat = GeometryKit.Solid("V1ShorePebble",
                new Color(0.46f, 0.46f, 0.47f));
            pebbleMat.Roughness = 0.80f;
            StandardMaterial3D creamMat = GeometryKit.Solid("V1ShoreFlowerCream",
                new Color(0.88f, 0.84f, 0.66f));
            creamMat.Roughness = 0.75f;
            StandardMaterial3D pinkMat = GeometryKit.Solid("V1ShoreFlowerPink",
                new Color(0.86f, 0.52f, 0.58f));
            pinkMat.Roughness = 0.75f;
            ShaderMaterial grassMat = GeometryKit.Cc0KeyedFoliage("Cc0GrassTufts",
                Cc0NatureDir + "Grass.png", Vector2.One, Vector2.Zero, 0.99f);

            var reedXfs = new List<Transform3D>();
            for (int i = 0; i < reeds.Count; i++)
            {
                float h1 = V1Hash(100 + i * 2);
                float h2 = V1Hash(101 + i * 2);
                reedXfs.Add(V1Xf(reeds[i], h1 * 360f, 0.80f + h2 * 0.35f));
            }
            var pebbleXfs = new List<Transform3D>();
            for (int i = 0; i < pebbles.Count; i++)
            {
                float h1 = V1Hash(200 + i * 2);
                float h2 = V1Hash(201 + i * 2);
                pebbleXfs.Add(V1Xf(pebbles[i], h1 * 360f, 0.85f + h2 * 0.35f));
            }
            var creamXfs = new List<Transform3D>();
            var pinkXfs = new List<Transform3D>();
            for (int i = 0; i < flowers.Count; i++)
            {
                float h1 = V1Hash(300 + i * 2);
                float h2 = V1Hash(301 + i * 2);
                var xf = V1Xf(flowers[i], h1 * 360f, 0.85f + h2 * 0.35f);
                if (i % 2 == 0)
                    creamXfs.Add(xf);
                else
                    pinkXfs.Add(xf);
            }
            var grassXfs = new List<Transform3D>();
            for (int i = 0; i < grass.Count; i++)
            {
                float h1 = V1Hash(400 + i * 2);
                float h2 = V1Hash(401 + i * 2);
                grassXfs.Add(V1Xf(grass[i], h1 * 360f, 0.80f + h2 * 0.45f));
            }

            AddV1ShoreBatch(group, "V1_Shore_Reeds", reedMesh, reedMat, reedXfs);
            AddV1ShoreBatch(group, "V1_Shore_Pebbles", pebbleMesh, pebbleMat, pebbleXfs);
            AddV1ShoreBatch(group, "V1_Shore_Flowers_Cream", flowerMesh, creamMat, creamXfs);
            AddV1ShoreBatch(group, "V1_Shore_Flowers_Pink", flowerMesh, pinkMat, pinkXfs);
            AddV1ShoreBatch(group, "V1_Shore_Grass", grassMesh, grassMat, grassXfs);

            // ── 摆放账收口 ──
            V1ShoreReedCount = reeds.Count;
            V1ShorePebbleCount = pebbles.Count;
            V1ShoreFlowerCreamCount = V1ShoreFlowerCreamPoints.Count;
            V1ShoreFlowerPinkCount = V1ShoreFlowerPinkPoints.Count;
            V1ShoreGrassCount = grass.Count;
            V1ShoreReedMinGap = V1MinGap(V1ShoreReedPoints);
            V1ShorePebbleMinGap = V1MinGap(V1ShorePebblePoints);
            var allFlowers = new List<Vector2>(V1ShoreFlowerCreamPoints);
            allFlowers.AddRange(V1ShoreFlowerPinkPoints);
            V1ShoreFlowerMinGap = V1MinGap(allFlowers);
            V1ShoreGrassMinGap = V1MinGap(V1ShoreGrassPoints);
            V1ShoreReedPebbleGap = V1CrossGap(V1ShoreReedPoints, V1ShorePebblePoints);
            V1ShoreReedFlowerGap = V1CrossGap(V1ShoreReedPoints, allFlowers);
            V1ShorePebbleFlowerGap = V1CrossGap(V1ShorePebblePoints, allFlowers);
            V1ShoreGrassVsExistingGap = V1CrossGap(V1ShoreGrassPoints, V1ShoreBlockedPoints);

            GD.Print($"V1E_SHORE group=V1_Shore reeds={reeds.Count} pebbles={pebbles.Count} " +
                     $"flowers={V1ShoreFlowerTotalCount}" +
                     $"(cream={V1ShoreFlowerCreamCount}/pink={V1ShoreFlowerPinkCount}) grass={grass.Count} " +
                     $"gap_reed={V1ShoreReedMinGap:F3} gap_pebble={V1ShorePebbleMinGap:F3} " +
                     $"gap_flower={V1ShoreFlowerMinGap:F3} gap_grass={V1ShoreGrassMinGap:F3} " +
                     $"gap_reed_pebble={V1ShoreReedPebbleGap:F3} " +
                     $"gap_reed_flower={V1ShoreReedFlowerGap:F3} " +
                     $"gap_pebble_flower={V1ShorePebbleFlowerGap:F3} " +
                     $"gap_grass_existing={V1ShoreGrassVsExistingGap:F3}");
        }

        // ──────────────────────────────────────────────
        // V1b（s74，2026-12-24）：墙根绿带与边界树篱。
        // 只加载 v1_hedge_kit_s74.glb 的 5 个 mesh（Hedge_A/B/C、Shrub_A/B），
        // 重建为 V1_Boundary 组下 5 个 MultiMesh；零碰撞/零交互/零灯光/零 Label3D，
        // BuiltCount 不变；材质全部走 GeometryKit 共享缓存（AUD-541 口径）。
        // 摆放为确定性表（无 Random）：沿围墙内侧墙根 + W/E/N 外侧土带墙脚，
        // 缺口/校门/落点/主路/广场/停车场/操场/楼体/湖一律留空。
        // ──────────────────────────────────────────────

        private const string V1HedgeAsset = "v1_hedge_kit_s74";
        private const string V1VegAssetDir = "res://assets/art/models/veg/";
        private const float V1HedgePitch = 3.25f;

        private sealed class V1GreenRow
        {
            public readonly string Name;
            public readonly bool AlongX;
            public readonly float Fixed;
            public readonly float Y;
            public readonly (float From, int Count)[] Runs;

            public V1GreenRow(string name, bool alongX, float fixedCoord, float y,
                params (float, int)[] runs)
            {
                Name = name;
                AlongX = alongX;
                Fixed = fixedCoord;
                Y = y;
                Runs = runs;
            }
        }

        // 7 条墙线：南/北墙沿 x，西/东墙沿 z；内侧基底 y=0（南内为土带顶 -0.07），
        // 外侧 W/E/N 基底 y=-0.07；缺口段不入表。
        private static readonly V1GreenRow[] V1GreenRows =
        {
            new V1GreenRow("SouthInner", true, 49.7f, -0.07f, (-72f, 9), (-20f, 3), (12f, 12)),
            new V1GreenRow("NorthInner", true, -133.8f, 0f, (-70f, 7), (38f, 6)),
            new V1GreenRow("WestInner", false, -58.8f, 0f, (-120f, 6), (-20f, 5)),
            new V1GreenRow("EastInner", false, 58.8f, 0f, (-120f, 6), (-4f, 5)),
            new V1GreenRow("WestOuter", false, -61.2f, -0.07f, (-110f, 4), (0f, 4)),
            new V1GreenRow("EastOuter", false, 61.2f, -0.07f, (-110f, 4), (0f, 4)),
            new V1GreenRow("NorthOuter", true, -136.2f, -0.07f, (-62f, 4), (38f, 2)),
        };

        // 强制让位矩形（世界 x0,x1,z0,z1）：主路走廊另有 |x|<=4.5 判据。
        private static readonly (float X0, float X1, float Z0, float Z1)[] V1ReserveRects =
        {
            (-52f, -20f, -42f, -14f),   // 操场/跑道
            (19f, 53f, -38f, -10f),     // 停车场
            (6f, 26f, -91f, -79f),      // 宿舍楼
            (11f, 25f, -50f, -40f),     // 食堂
            (-26f, -2f, -66f, -54f),    // 一号教学楼
            (-20.5f, -7.5f, -79.5f, -68.5f), // 二号楼
            (-48f, -32f, -79.5f, -68.5f),    // 三号楼
            (-56f, -45f, -61f, -47f),   // 图书馆
            (10f, 14f, -4.5f, -1.5f),   // 门卫室
            (-9f, 9f, 48f, 53f),        // 校门门洞/门柱
            (-76f, 76f, 50.8f, 51.2f),  // 南墙本体
            (-76f, 76f, -135.2f, -134.8f), // 北墙本体
            (-60.2f, -59.8f, -135f, 51f),  // 西墙本体
            (59.8f, 60.2f, -135f, 51f),    // 东墙本体
        };

        private static readonly (float X, float Z, float Radius)[] V1ReserveCircles =
        {
            (16f, -70f, 12f),   // 广场（r<=11 + 1m 让距）
            (-6f, -102f, 15f),  // 湖面（r14 + 1m 让距）
        };

        /// <summary>
        /// 本批可复用的让位判据（V1c/V1d 同款语义）：点在保留矩形/圆内、
        /// 或落在主路走廊 |x|&lt;=4.5 时返回 false。
        /// </summary>
        private static bool PointAllowed(float x, float z)
        {
            if (Math.Abs(x) <= 4.5f)
                return false;
            foreach (var r in V1ReserveRects)
            {
                if (x >= r.X0 && x <= r.X1 && z >= r.Z0 && z <= r.Z1)
                    return false;
            }
            foreach (var c in V1ReserveCircles)
            {
                double dx = x - c.X;
                double dz = z - c.Z;
                if (Math.Sqrt(dx * dx + dz * dz) <= c.Radius)
                    return false;
            }
            return true;
        }

        private static float V1Hash(int i)
        {
            double s = Math.Sin(i * 12.9898 + 78.233) * 43758.5453;
            return (float)(s - Math.Floor(s));
        }

        /// <summary>V1b 墙根绿带装配：5 个 MultiMesh（3 绿篱 + 2 灌木）。</summary>
        private void BuildV1BoundaryGreen(Node3D campus)
        {
            var group = new Node3D { Name = "V1_Boundary" };
            campus.AddChild(group);

            var kit = InstantiateKitAsset(V1VegAssetDir, campus, V1HedgeAsset, "V1BoundaryKit");
            if (kit == null)
            {
                GD.PushError("V1b v1_hedge_kit_s74.glb 未导入：墙根绿带缺失（不回退代码几何）");
                return;
            }

            Mesh? hedgeA = FindKitMesh(kit, "Hedge_A");
            Mesh? hedgeB = FindKitMesh(kit, "Hedge_B");
            Mesh? hedgeC = FindKitMesh(kit, "Hedge_C");
            Mesh? shrubA = FindKitMesh(kit, "Shrub_A");
            Mesh? shrubB = FindKitMesh(kit, "Shrub_B");
            ReleaseKitRoot(kit);

            if (hedgeA == null || hedgeB == null || hedgeC == null
                || shrubA == null || shrubB == null)
            {
                GD.PushError("V1b v1_hedge_kit_s74.glb 缺 Hedge_A/B/C 或 Shrub_A/B（不回退代码几何）");
                return;
            }

            // 共享材质：全部进 GeometryKit 缓存（AUD-541 判据；不逐实例克隆）。
            StandardMaterial3D hedgeMatA = GeometryKit.Solid("V1HedgeLeafA",
                new Color(0.20f, 0.31f, 0.16f));
            hedgeMatA.Roughness = 0.96f;
            StandardMaterial3D hedgeMatB = GeometryKit.Solid("V1HedgeLeafB",
                new Color(0.24f, 0.36f, 0.19f));
            hedgeMatB.Roughness = 0.96f;
            StandardMaterial3D shrubMatA = GeometryKit.Solid("V1ShrubLeafA",
                new Color(0.22f, 0.33f, 0.17f));
            shrubMatA.Roughness = 0.97f;
            StandardMaterial3D shrubMatB = GeometryKit.Solid("V1ShrubLeafB",
                new Color(0.26f, 0.38f, 0.20f));
            shrubMatB.Roughness = 0.97f;

            var hedgeTrans = BuildV1HedgeTransforms(out var hedgePositions);
            var shrubTrans = BuildV1ShrubTransforms(hedgePositions);

            var hedges = new (string Name, Mesh Mesh, Material Mat, List<Transform3D> Xf)[]
            {
                ("V1_Boundary_Hedge_A", hedgeA, hedgeMatA, hedgeTrans.A),
                ("V1_Boundary_Hedge_B", hedgeB, hedgeMatB, hedgeTrans.B),
                ("V1_Boundary_Hedge_C", hedgeC, hedgeMatA, hedgeTrans.C),
            };
            foreach (var h in hedges)
                AddV1BoundaryBatch(group, h.Name, h.Mesh, h.Mat, h.Xf);

            var shrubs = new (string Name, Mesh Mesh, Material Mat, List<Transform3D> Xf)[]
            {
                ("V1_Boundary_Shrub_A", shrubA, shrubMatA, shrubTrans.A),
                ("V1_Boundary_Shrub_B", shrubB, shrubMatB, shrubTrans.B),
            };
            foreach (var s in shrubs)
                AddV1BoundaryBatch(group, s.Name, s.Mesh, s.Mat, s.Xf);
        }

        private static (List<Transform3D> A, List<Transform3D> B, List<Transform3D> C)
            BuildV1HedgeTransforms(out List<Vector3> positions)
        {
            var a = new List<Transform3D>();
            var b = new List<Transform3D>();
            var c = new List<Transform3D>();
            positions = new List<Vector3>();
            int index = 0;
            foreach (var row in V1GreenRows)
            {
                foreach (var run in row.Runs)
                {
                    for (int k = 0; k < run.Count; k++)
                    {
                        float along = run.From + k * V1HedgePitch;
                        float x = row.AlongX ? along : row.Fixed;
                        float z = row.AlongX ? row.Fixed : along;
                        if (!PointAllowed(x, z))
                            continue;

                        float yaw = (row.AlongX ? 0f : 90f) + V1Hash(index) * 8f - 4f;
                        float scale = 0.94f + V1Hash(index + 101) * 0.14f;
                        Basis basis = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(yaw), 0f))
                            .Scaled(new Vector3(scale, scale, scale));
                        var xf = new Transform3D(basis, new Vector3(x, row.Y, z));
                        switch (index % 3)
                        {
                            case 0: a.Add(xf); break;
                            case 1: b.Add(xf); break;
                            default: c.Add(xf); break;
                        }
                        positions.Add(new Vector3(x, row.Y, z));
                        index++;
                    }
                }
            }
            return (a, b, c);
        }

        private static (List<Transform3D> A, List<Transform3D> B) BuildV1ShrubTransforms(
            List<Vector3> hedgePositions)
        {
            // (行号, 沿墙坐标, 横向偏移)：横向正值朝 +z/+x，负值朝 -z/-x。
            (int Row, float Along, float Lat)[] anchors =
            {
                (0, -74f, -1.15f), (0, -62f, -1.15f), (0, -52f, -1.15f), (0, -44f, -1.15f),
                (0, -18f, -1.15f), (0, 12f, -1.15f), (0, 22f, -1.15f), (0, 34f, -1.15f),
                (0, 46f, -1.15f), (0, 58f, -1.15f), (0, 70f, -1.15f),
                (1, -72f, 1.15f), (1, -60f, 1.15f), (1, -48f, 1.15f), (1, -36f, 1.15f),
                (1, -24f, 1.15f), (1, -12f, 1.15f), (1, 14f, 1.15f), (1, 40f, 1.15f),
                (1, 52f, 1.15f), (1, 64f, 1.15f), (1, 74f, 1.15f),
                (2, -128f, 1.15f), (2, -116f, 1.15f), (2, -104f, 1.15f), (2, -92f, 1.15f),
                (2, -80f, 1.15f), (2, -68f, 1.15f), (2, -56f, 1.15f), (2, -30f, 1.15f),
                (2, -18f, 1.15f), (2, -6f, 1.15f), (2, 6f, 1.15f), (2, 18f, 1.15f),
                (3, -128f, -1.15f), (3, -116f, -1.15f), (3, -104f, -1.15f), (3, -92f, -1.15f),
                (3, -80f, -1.15f), (3, -68f, -1.15f), (3, -56f, -1.15f), (3, -30f, -1.15f),
                (3, -18f, -1.15f), (3, -6f, -1.15f), (3, 6f, -1.15f), (3, 18f, -1.15f),
                (4, -124f, -0.9f), (4, -108f, -0.9f), (4, -92f, -0.9f), (4, -76f, -0.9f),
                (4, -60f, -0.9f), (4, -20f, -0.9f), (4, -8f, -0.9f), (4, 4f, -0.9f),
                (4, 16f, -0.9f), (4, 28f, -0.9f), (4, 40f, -0.9f),
                (5, -124f, 0.9f), (5, -108f, 0.9f), (5, -92f, 0.9f), (5, -76f, 0.9f),
                (5, -60f, 0.9f), (5, -20f, 0.9f), (5, -8f, 0.9f), (5, 4f, 0.9f),
                (5, 16f, 0.9f), (5, 28f, 0.9f), (5, 40f, 0.9f),
                (6, -72f, -0.9f), (6, -56f, -0.9f), (6, -40f, -0.9f), (6, -24f, -0.9f),
                (6, -8f, -0.9f), (6, 8f, -0.9f), (6, 44f, -0.9f), (6, 58f, -0.9f),
                (6, 72f, -0.9f),
            };

            var a = new List<Transform3D>();
            var b = new List<Transform3D>();
            var placed = new List<Vector3>();
            int[] rowQuota = { 8, 7, 6, 6, 5, 4, 4 };   // 合计 40 团，落在 35-45 预算内
            int[] rowUsed = new int[V1GreenRows.Length];
            int accepted = 0;
            const int totalCap = 40;
            int index = 0;
            foreach (var anchor in anchors)
            {
                if (accepted >= totalCap || rowUsed[anchor.Row] >= rowQuota[anchor.Row])
                    continue;
                var row = V1GreenRows[anchor.Row];
                float x = row.AlongX ? anchor.Along : row.Fixed + anchor.Lat;
                float z = row.AlongX ? row.Fixed + anchor.Lat : anchor.Along;
                if (!PointAllowed(x, z))
                    continue;

                bool clear = true;
                foreach (Vector3 p in hedgePositions)
                {
                    if ((new Vector3(x, row.Y, z) - p).Length() < 1.35f)
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear)
                {
                    foreach (Vector3 p in placed)
                    {
                        if ((new Vector3(x, row.Y, z) - p).Length() < 1.2f)
                        {
                            clear = false;
                            break;
                        }
                    }
                }
                if (!clear)
                    continue;

                float yaw = V1Hash(index + 7) * 360f;
                float scale = 0.9f + V1Hash(index + 313) * 0.25f;
                Basis basis = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(yaw), 0f))
                    .Scaled(new Vector3(scale, scale, scale));
                var xf = new Transform3D(basis, new Vector3(x, row.Y, z));
                if (index % 2 == 0)
                    a.Add(xf);
                else
                    b.Add(xf);
                placed.Add(new Vector3(x, row.Y, z));
                rowUsed[anchor.Row]++;
                accepted++;
                index++;
            }
            return (a, b);
        }

        /// <summary>
        /// V1b 批次包围盒 = campusFoliageBounds 与实例实际并集的**最小外接盒**。
        /// 工单字面要求 CustomAabb = campusFoliageBounds，但该盒（x[-60,60]、z[-135,35]、
        /// y[0,16]）容不下本批强制摆放的南侧内墙根（z=49.7）与 W/E/N 外侧土带
        /// （x≈±61.2、z≈-136.2），实测整批被视锥剔除（截图为证），故取并集。
        /// </summary>
        private static Aabb V1BoundaryAabb(Aabb batch)
        {
            Vector3 lo = new(
                Mathf.Min(campusFoliageBounds.Position.X, batch.Position.X),
                Mathf.Min(campusFoliageBounds.Position.Y, batch.Position.Y),
                Mathf.Min(campusFoliageBounds.Position.Z, batch.Position.Z));
            Vector3 hi = new(
                Mathf.Max(campusFoliageBounds.End.X, batch.End.X),
                Mathf.Max(campusFoliageBounds.End.Y, batch.End.Y),
                Mathf.Max(campusFoliageBounds.End.Z, batch.End.Z));
            return new Aabb(lo, hi - lo);
        }

        private static void AddV1BoundaryBatch(Node3D parent, string name, Mesh source, Material mat,
            List<Transform3D> transforms)
        {
            if (transforms.Count == 0)
            {
                GD.PushError($"V1b {name} 无可放置实例（素材或摆放表异常）");
                return;
            }

            Mesh mesh = (Mesh)source.Duplicate();
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
                mesh.SurfaceSetMaterial(i, mat);

            var mm = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh,
                InstanceCount = transforms.Count,
                CustomAabb = V1BoundaryAabb(V1BatchBounds(source.GetAabb(), transforms)),
            };
            for (int i = 0; i < transforms.Count; i++)
                mm.SetInstanceTransform(i, transforms[i]);

            parent.AddChild(new MultiMeshInstance3D
            {
                Name = name,
                Multimesh = mm,
                MaterialOverride = mat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }

        /// <summary>
        /// 外围地形与远景层装配：只从 v1_outer_backdrop_s73.glb 取 6 个 mesh，
        /// 缺失只报错不回退代码几何；BuiltCount 不计（装饰远景层）。
        /// </summary>
        private void BuildV1Backdrop(Node3D campus)
        {
            var group = new Node3D { Name = "V1_Backdrop" };
            campus.AddChild(group);

            var kit = InstantiateKitAsset(SiteAssetDir, campus, V1BackdropAsset, "V1BackdropKit");
            if (kit == null)
            {
                GD.PushError("V1a v1_outer_backdrop_s73.glb 未导入：外围地形与远景层缺失（不回退代码几何）");
                return;
            }

            Mesh? terrainMesh = FindKitMesh(kit, "OuterTerrain");
            Mesh? skylineA = FindKitMesh(kit, "Skyline_Town_A");
            Mesh? skylineB = FindKitMesh(kit, "Skyline_Town_B");
            Mesh? farTreeA = FindKitMesh(kit, "FarTree_A");
            Mesh? farTreeB = FindKitMesh(kit, "FarTree_B");
            Mesh? farTreeC = FindKitMesh(kit, "FarTree_C");
            ReleaseKitRoot(kit);

            if (terrainMesh == null || skylineA == null || skylineB == null
                || farTreeA == null || farTreeB == null || farTreeC == null)
            {
                GD.PushError("V1a v1_outer_backdrop_s73.glb 缺 OuterTerrain/Skyline_Town_A/B/FarTree_A/B/C（不回退代码几何）");
                return;
            }

            // 共享材质：均进 GeometryKit 缓存（AUD-541 判据；不逐实例克隆）。
            StandardMaterial3D terrainMat = GeometryKit.Textured("V1OuterTerrain",
                SurfaceTextures.Grass, Vector3.One, new Color(0.78f, 0.86f, 0.70f));
            terrainMat.Roughness = 0.98f;
            StandardMaterial3D skylineMat = GeometryKit.Solid("V1Skyline",
                new Color(0.25f, 0.29f, 0.35f));
            skylineMat.Roughness = 0.95f;
            StandardMaterial3D foliageMat = GeometryKit.Solid("V1FarFoliage",
                new Color(0.13f, 0.20f, 0.14f));
            foliageMat.Roughness = 0.97f;

            var terrain = new MeshInstance3D
            {
                Name = "V1_Backdrop_OuterTerrain",
                Mesh = terrainMesh,
                MaterialOverride = terrainMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                CustomAabb = new Aabb(new Vector3(-400f, -1f, -500f), new Vector3(800f, 16f, 900f)),
            };
            group.AddChild(terrain);

            AddV1Batch(group, "V1_Backdrop_Skyline_A", skylineA, skylineMat,
                BuildV1SkylineTransforms(skylineA, "A"));
            AddV1Batch(group, "V1_Backdrop_Skyline_B", skylineB, skylineMat,
                BuildV1SkylineTransforms(skylineB, "B"));
            AddV1Batch(group, "V1_Backdrop_FarTree_A", farTreeA, foliageMat,
                BuildV1FarTreeTransforms("A"));
            AddV1Batch(group, "V1_Backdrop_FarTree_B", farTreeB, foliageMat,
                BuildV1FarTreeTransforms("B"));
            AddV1Batch(group, "V1_Backdrop_FarTree_C", farTreeC, foliageMat,
                BuildV1FarTreeTransforms("C"));
        }

        private static List<Transform3D> BuildV1SkylineTransforms(Mesh source, string kind)
        {
            var list = new List<Transform3D>();
            foreach (var spec in V1SkylineSpecs)
            {
                if (spec.Kind != kind)
                    continue;
                Basis basis = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(spec.Yaw), 0f))
                    .Scaled(new Vector3(spec.Scale, spec.Scale, spec.Scale));
                list.Add(new Transform3D(basis, V1SkylineBasePosition(source, spec)));
            }
            return list;
        }

        private static Vector3 V1SkylineBasePosition(Mesh source,
            (string Kind, float X, float Z, float Yaw, float Scale) spec)
        {
            Aabb local = source.GetAabb();
            float yawRad = Mathf.DegToRad(spec.Yaw);
            float cos = Mathf.Cos(yawRad);
            float sin = Mathf.Sin(yawRad);
            float minTerrain = float.PositiveInfinity;
            // 采样覆盖楼体足迹的 5×3 局部网格，基座取足迹内最低地形再下沉 0.30m：
            // 低侧不悬空，高侧自然埋入坡脚。
            for (int ix = 0; ix <= 4; ix++)
            {
                float lx = Mathf.Lerp(local.Position.X, local.End.X, ix / 4f) * spec.Scale;
                for (int iz = 0; iz <= 2; iz++)
                {
                    float lz = Mathf.Lerp(local.Position.Z, local.End.Z, iz / 2f) * spec.Scale;
                    float wx = spec.X + lx * cos + lz * sin;
                    float wz = spec.Z - lx * sin + lz * cos;
                    minTerrain = Mathf.Min(minTerrain, V1TerrainMeshHeight(wx, wz));
                }
            }
            return new Vector3(spec.X, minTerrain - 0.30f, spec.Z);
        }

        private static List<Transform3D> BuildV1FarTreeTransforms(string kind)
        {
            var list = new List<Transform3D>();
            foreach (var spec in V1FarTreeSpecs)
            {
                if (spec.Kind != kind)
                    continue;
                float y = V1TreeGroundY(spec.X, spec.Z) - 0.10f;
                Basis basis = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(spec.Yaw), 0f))
                    .Scaled(new Vector3(spec.Scale, spec.Scale, spec.Scale));
                list.Add(new Transform3D(basis, new Vector3(spec.X, y, spec.Z)));
            }
            return list;
        }

        private static float V1TreeGroundY(float x, float z)
        {
            float y = V1TerrainMeshHeight(x, z);
            y = Mathf.Min(y, V1TerrainMeshHeight(x + 0.9f, z));
            y = Mathf.Min(y, V1TerrainMeshHeight(x - 0.9f, z));
            y = Mathf.Min(y, V1TerrainMeshHeight(x, z + 0.9f));
            y = Mathf.Min(y, V1TerrainMeshHeight(x, z - 0.9f));
            return y;
        }

        private static void AddV1Batch(Node3D parent, string name, Mesh source, Material mat,
            List<Transform3D> transforms)
        {
            if (transforms.Count == 0)
            {
                GD.PushError($"V1a {name} 无可放置实例（素材或摆放表异常）");
                return;
            }

            // 与 BuildTreeKitV2 同口径：复制网格资源后逐面换回共享材质，不逐实例克隆材质。
            Mesh mesh = (Mesh)source.Duplicate();
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
                mesh.SurfaceSetMaterial(i, mat);

            var mm = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh,
                InstanceCount = transforms.Count,
                CustomAabb = V1BatchBounds(source.GetAabb(), transforms),
            };
            for (int i = 0; i < transforms.Count; i++)
                mm.SetInstanceTransform(i, transforms[i]);

            parent.AddChild(new MultiMeshInstance3D
            {
                Name = name,
                Multimesh = mm,
                MaterialOverride = mat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }

        private static Aabb V1BatchBounds(Aabb local, List<Transform3D> transforms)
        {
            Vector3 lo = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 hi = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            foreach (Transform3D xf in transforms)
            {
                Aabb box = xf * local;
                lo = new Vector3(Mathf.Min(lo.X, box.Position.X), Mathf.Min(lo.Y, box.Position.Y),
                    Mathf.Min(lo.Z, box.Position.Z));
                hi = new Vector3(Mathf.Max(hi.X, box.End.X), Mathf.Max(hi.Y, box.End.Y),
                    Mathf.Max(hi.Z, box.End.Z));
            }
            const float pad = 2f;
            return new Aabb(lo - new Vector3(pad, pad, pad), (hi - lo) + new Vector3(pad * 2f, pad * 2f, pad * 2f));
        }

        private static double V1Smooth01(double v)
        {
            v = Math.Min(1.0, Math.Max(0.0, v));
            return v * v * (3.0 - 2.0 * v);
        }

        private static double V1DistRect(float x, float z, double x0, double x1, double z0, double z1)
        {
            double dx = Math.Max(Math.Max(x0 - x, 0.0), x - x1);
            double dz = Math.Max(Math.Max(z0 - z, 0.0), z - z1);
            return Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>与 build_v1_outer_backdrop_s73.py 的 terrain_height() 同一公式。</summary>
        private static float V1TerrainHeight(float x, float z)
        {
            double d = Math.Min(V1DistRect(x, z, -76.0, 76.0, -151.0, 55.0),
                Math.Min(V1DistRect(x, z, -110.0, 110.0, 69.0, 229.0),
                    V1DistRect(x, z, -14.0, 14.0, 51.0, 69.0)));
            if (d <= 0.0)
                return V1TerrainFlatY;
            double t = V1Smooth01(d / 26.0);
            double u = 2.0
                + 1.10 * Math.Sin(x * 0.017 + 0.7) * Math.Cos(z * 0.013 - 0.4)
                + 0.80 * Math.Sin((x + z) * 0.011 + 1.3)
                + 0.50 * Math.Sin(x * 0.029 - z * 0.021 + 2.1);
            u = Math.Min(3.5, Math.Max(0.5, u));
            double r = Math.Sqrt((double)x * x + (double)(z + 50.0) * (z + 50.0));
            double rimT = V1Smooth01((r - 285.0) / 110.0);
            double rimWave = 0.5
                + 0.30 * Math.Sin(x * 0.019 + 0.4) * Math.Cos(z * 0.016 - 1.1)
                + 0.20 * Math.Sin((x - z) * 0.031 + 0.9);
            double rimH = 4.0 + 6.0 * Math.Min(1.0, Math.Max(0.0, rimWave));
            return (float)(V1TerrainFlatY + t * (u + rimT * rimH));
        }

        private static int V1GridCell(float[] grid, float v)
        {
            int i = 0;
            while (i < grid.Length - 2 && v > grid[i + 1])
                i++;
            return i;
        }

        /// <summary>
        /// 渲染地形网格（与 Blender 同一三角剖分：每格沿 a-c 对角线分两三角）在 (x,z) 的表面高度，
        /// 用于把远景件基座精确落在坡面上。
        /// </summary>
        private static float V1TerrainMeshHeight(float x, float z)
        {
            int i = V1GridCell(V1TerrainGridX, x);
            int j = V1GridCell(V1TerrainGridZ, z);
            float x0 = V1TerrainGridX[i];
            float x1 = V1TerrainGridX[i + 1];
            float z0 = V1TerrainGridZ[j];
            float z1 = V1TerrainGridZ[j + 1];
            float u = Mathf.Clamp((x - x0) / (x1 - x0), 0f, 1f);
            float v = Mathf.Clamp((z - z0) / (z1 - z0), 0f, 1f);
            float h00 = V1TerrainHeight(x0, z0);
            float h10 = V1TerrainHeight(x1, z0);
            float h01 = V1TerrainHeight(x0, z1);
            float h11 = V1TerrainHeight(x1, z1);
            if (v >= u)
                return h00 * (1f - v) + h01 * (v - u) + h11 * u;
            return h00 * (1f - u) + h10 * (u - v) + h11 * v;
        }
    }
}
