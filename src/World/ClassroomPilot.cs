using System;
using System.Collections.Generic;
using System.Linq;
using DormitoryNotes.Core;
using DormitoryNotes.World;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// M7CG 教室样板间（2026-11-28，质量样板间 §4 阶段 1–2）：教学楼 1F 西端一间，
/// 净 7.8×11.2m（局部）/ 9.75×11.2m（世界，X/Y 经 1.25× 换算）、净高 3.6m（局部 4.5m 世界）。
///
/// 结构口径（世界坐标，挂在 Campus 下、不继承教学楼 1.25× 缩放——家具按真人尺度做）：
/// - 南墙真窗洞×2 由 <c>BuildingWithDoor</c> 在楼壳上切（局部 x=-22/-19.4，1.9×1.6，
///   窗心 y=2.4），本文件只补洞内侧壁/窗套/窗台，玻璃与窗框仍用立面既有单元（同坐标）；
/// - 北/东/西三面隔墙 0.2m 厚、到吊顶 4.5m；东墙靠南开 1.0×2.1 教室门（门扇开 95° 贴墙，
///   不挡门洞净宽），门厅隔墙在 <c>BuildingWithDoor</c> 内只留东侧 14m 门厅段；
/// - 吊顶 4.5m（局部 3.6m）+ 两根横梁；南墙窗下 0.85–2.0m 绿色墙裙（旧教室口径）。
///
/// 灰模口径：24 座 4 列×6 排面北，列距 1.9 / 排距 1.3，东西各留 1.65m 通道、
/// 南侧后排留 1.3m 通道（贴窗书包柜 0.35m 深，净 0.95m）；讲台/黑板/投影幕/储物柜/
/// 清扫柜/板报/课程表/挂钟/雨伞等生活件按 §2 清单落位。座椅子件走 VisualMeshBatcher
/// 合批（两种共享材质→2 个 draw），碰撞逐桌逐椅单独留名，供 AUD 计数与 P1a 行走判据。
/// </summary>
public partial class CampusSpike
{
    // ── 教室边界（世界坐标 = 教学楼真实坐标；S10 已撤销 1.25× 缩放根）──
    public const float ClassroomWestX = -24.6f;
    public const float ClassroomEastX = -16.8f;
    public const float ClassroomSouthZ = -54.3f;                        // 楼壳南墙内face
    public const float ClassroomNorthZ = -65.5f;
    public const float ClassroomCeilingY = 3.6f;
    public const float ClassroomWallThickness = 0.2f;

    // 南墙两跨真窗洞：中心 x、洞宽、窗台高、洞高
    public static readonly float[] ClassroomWindowCenterX = { -22f, -19.4f };
    public const float ClassroomWindowWidth = 1.9f;
    public const float ClassroomWindowSillY = 1.6f;
    public const float ClassroomWindowHeight = 1.6f;

    // 同上的教学楼局部口径（立面窗阵/门头压梁按局部坐标建，须共用一个真值）
    public static readonly float[] ClassroomWindowCenterLocalX = { -22f, -19.4f };
    public const float ClassroomWindowWidthLocal = 1.9f;
    public const float ClassroomWindowSillLocalY = 1.6f;
    public const float ClassroomWindowHeightLocal = 1.6f;

    /// <summary>门头压梁要避让的两段（局部 x 区间）：与 <c>frontOpenings</c> 同源。</summary>
    public static (float A, float B)[] ClassroomLintelSkipLocalX()
        => new (float, float)[]
        {
            (ClassroomWindowCenterLocalX[0] - ClassroomWindowWidthLocal / 2f,
                ClassroomWindowCenterLocalX[0] + ClassroomWindowWidthLocal / 2f),
            (ClassroomWindowCenterLocalX[1] - ClassroomWindowWidthLocal / 2f,
                ClassroomWindowCenterLocalX[1] + ClassroomWindowWidthLocal / 2f),
        };

    // 教室门（世界）
    public const float ClassroomDoorWidth = 1.0f;
    public const float ClassroomDoorHeight = 2.1f;
    public const float ClassroomDoorCenterZ = -55.2f;

    // 课桌阵（世界 = 真实坐标；由原缩放值 ÷1.25 去偏移换算）
    public static readonly float[] ClassroomDeskColumnsX = { -22.98f, -21.46f, -19.94f, -18.42f };
    public static readonly float[] ClassroomDeskRowsZ = { -62.9f, -61.6f, -60.3f, -59.0f, -57.7f, -56.4f };
    public const float ClassroomDeskWidth = 0.75f;
    public const float ClassroomDeskDepth = 0.5f;
    public const float ClassroomDeskHeight = 0.76f;
    public const float ClassroomChairOffsetZ = 0.55f;

    /// <summary>S04：教室家具资产目录（S01–S03 的 cls kit；glb 与同名 .colliders.json 同放）。</summary>
    public const string ClassroomAssetDir = "res://assets/art/models/cls/";

    /// <summary>灰模建出后复核用：座/椅/窗洞/门洞计数（AUD 与 P1a 读这里做交叉判据）。</summary>
    public int ClassroomDeskCount { get; private set; }

    public int ClassroomChairCount { get; private set; }

    public Node3D? ClassroomRoom { get; private set; }

    private void BuildClassroomPilot(Node3D campus)
    {
        float wx0 = ClassroomWestX, wx1 = ClassroomEastX;
        float cx = (wx0 + wx1) / 2f;
        float ceil = ClassroomCeilingY;
        float halfT = ClassroomWallThickness / 2f;

        var room = new Node3D { Name = "Teach1F_ClassroomPilot" };
        campus.AddChild(room);
        ClassroomRoom = room;

        // ── 共享材质（GeometryKit 缓存；AUD-541 应合批集合口径）──
        Material plaster = GeometryKit.Textured("ClassroomPlaster", SurfaceTextures.Plaster,
            new Vector3(2f, 2f, 1f), new Color(0.95f, 0.93f, 0.88f));
        Material ceilingMat = GeometryKit.Textured("ClassroomCeiling", SurfaceTextures.Plaster,
            new Vector3(3f, 3f, 1f), new Color(0.97f, 0.96f, 0.92f));
        Material greenPaint = GeometryKit.Textured("ClassroomGreenPaint", SurfaceTextures.GreenPaint,
            new Vector3(2f, 1f, 1f), new Color(0.86f, 0.92f, 0.85f));
        Material darkWood = GeometryKit.Textured("ClassroomDarkWood", SurfaceTextures.Wood,
            new Vector3(1.5f, 1.5f, 1f), new Color(0.38f, 0.30f, 0.24f));
        Material chalkTray = GeometryKit.Solid("ClassroomChalkTray", new Color(0.30f, 0.26f, 0.22f));
        Material paper = GeometryKit.Solid("ClassroomPaper", new Color(0.93f, 0.91f, 0.84f));
        Material screenMat = GeometryKit.Solid("ClassroomScreen", new Color(0.79f, 0.80f, 0.78f));
        Material cabinetMat = GeometryKit.Solid("ClassroomCabinet", new Color(0.55f, 0.57f, 0.55f));
        // S11：两跨真窗洞不再单独摆 cls_window（比洞口大、会与立面窗模块重影）；
        // 整樘由教学楼立面的 teach_window_module 承担，其 teach_glass Alpha=0.12 双面半透，
        // G4「窗外看内」口径不变（同为 0.12，未改洞口尺寸）。

        // ── 1. 三面隔墙碰撞（视觉由 teach_partition.glb 承担，S10 资产化）──
        // 红线：碰撞盒逐值不动，只去掉代码视觉盒（否则与资产双面重合 z-fighting）。
        float wallLenZ = ClassroomSouthZ - ClassroomNorthZ; // 11.2
        float wallLenX = wx1 - wx0;                          // 7.8
        float wallMidZ = (ClassroomSouthZ + ClassroomNorthZ) / 2f;

        AddRoomWall(room, "ClassroomWall_W", new Vector3(ClassroomWallThickness, ceil, wallLenZ),
            new Vector3(wx0 - halfT, ceil / 2f, wallMidZ), plaster, visual: false);
        AddRoomWall(room, "ClassroomWall_N", new Vector3(wallLenX + ClassroomWallThickness, ceil,
                ClassroomWallThickness),
            new Vector3(cx, ceil / 2f, ClassroomNorthZ - halfT), plaster, visual: false);

        // 东墙：北段 + 南段 + 门楣（门洞 1.0×2.1，靠南）
        float d0 = ClassroomDoorCenterZ - ClassroomDoorWidth / 2f; // -55.70
        float d1 = ClassroomDoorCenterZ + ClassroomDoorWidth / 2f; // -54.70
        float eWallX = wx1 + halfT;
        float northPier = d0 - ClassroomNorthZ;                    // 9.80
        AddRoomWall(room, "ClassroomWall_E_N", new Vector3(ClassroomWallThickness, ceil, northPier),
            new Vector3(eWallX, ceil / 2f, ClassroomNorthZ + northPier / 2f), plaster, visual: false);
        float southPier = ClassroomSouthZ - d1;                    // 0.40
        AddRoomWall(room, "ClassroomWall_E_S", new Vector3(ClassroomWallThickness, ceil, southPier),
            new Vector3(eWallX, ceil / 2f, d1 + southPier / 2f), plaster, visual: false);
        AddRoomWall(room, "ClassroomWall_E_Lintel",
            new Vector3(ClassroomWallThickness, ceil - ClassroomDoorHeight, ClassroomDoorWidth),
            new Vector3(eWallX, ClassroomDoorHeight + (ceil - ClassroomDoorHeight) / 2f,
                ClassroomDoorCenterZ), plaster, visual: false);

        // ── 2. 吊顶 + 两道横梁（吊顶不挂碰撞：玩家跳不到 4.5m）──
        room.AddChild(GeometryKit.Box("ClassroomCeiling",
            new Vector3(wallLenX + ClassroomWallThickness, 0.15f, wallLenZ + ClassroomWallThickness),
            new Vector3(cx, ceil + 0.075f, wallMidZ), ceilingMat));
        for (int i = 0; i < 2; i++)
        {
            float bz = i == 0 ? -61.0f : -57.0f;
            room.AddChild(GeometryKit.Box("ClassroomBeam_" + i,
                new Vector3(wallLenX, 0.28f, 0.24f), new Vector3(cx, ceil - 0.14f, bz), ceilingMat));
        }

        // ── 3. 南墙真窗洞：S11 起由教学楼立面窗模块（teach_window_module，84 樘含这两格）
        //        承担，本文件不再重复摆窗（红线：不动教室家具/设备，只去重）。──

        // ── 3b. 南墙内衬：楼壳内表面是蓝灰 BuildingWall，2.0m 以上/两窗之间直接露出来
        //         会读成"室外墙"。贴一层米白内衬（窗洞四周留结构性窗套，见上），
        //         0–2.0m 由窗下柜+绿墙裙盖住，内衬只做 2.0–4.5m。──
        float w0L = ClassroomWindowCenterX[0] - ClassroomWindowWidth / 2f;
        float w0R = ClassroomWindowCenterX[0] + ClassroomWindowWidth / 2f;
        float w1L = ClassroomWindowCenterX[1] - ClassroomWindowWidth / 2f;
        float w1R = ClassroomWindowCenterX[1] + ClassroomWindowWidth / 2f;
        float linerY0 = ClassroomWindowSillY;
        float linerY1 = ceil;
        void Liner(string name, float xa, float xb, float ya, float yb)
            => room.AddChild(GeometryKit.Box(name, new Vector3(xb - xa, yb - ya, 0.03f),
                new Vector3((xa + xb) / 2f, (ya + yb) / 2f, ClassroomSouthZ - 0.025f), plaster));
        Liner("ClassroomSouthLiner_W", wx0, w0L, linerY0, linerY1);
        Liner("ClassroomSouthLiner_M", w0R, w1L, linerY0, linerY1);
        Liner("ClassroomSouthLiner_E", w1R, wx1, linerY0, linerY1);
        Liner("ClassroomSouthLiner_Top", w0L, w1R,
            ClassroomWindowSillY + ClassroomWindowHeight, linerY1);

        // ── 4. 墙裙：南墙窗下 0.85–2.0m 连续绿裙 + 东西墙 0–1.1m 绿裙 ──
        room.AddChild(GeometryKit.Box("ClassroomWainscot_S",
            new Vector3(wallLenX, ClassroomWindowSillY - 0.85f, 0.02f),
            new Vector3(cx, 0.85f + (ClassroomWindowSillY - 0.85f) / 2f, ClassroomSouthZ - 0.012f),
            greenPaint));
        room.AddChild(GeometryKit.Box("ClassroomWainscot_W",
            new Vector3(0.02f, 1.1f, wallLenZ), new Vector3(wx0 + 0.012f, 0.55f, wallMidZ), greenPaint));
        room.AddChild(GeometryKit.Box("ClassroomWainscot_E",
            new Vector3(0.02f, 1.1f, wallLenZ), new Vector3(wx1 - 0.012f, 0.55f, wallMidZ), greenPaint));

        // ── 5. 教室门：门套/门扇改为 cls kit 资产（门扇开 90° 贴东墙北侧门垛，不占门洞净宽）──
        //     铰链在 (wx1, d0-0.025)、yaw 180°：扇面 x∈[wx1-0.98, wx1]、厚 0.049，与灰模 box 同足迹。
        PlaceCls(room, "cls_door_frame", "ClassroomDoorFrame",
            new Vector3(eWallX, 0f, ClassroomDoorCenterZ), 90f, "ClassroomDoorFrameMat");
        PlaceCls(room, "cls_door_leaf", "ClassroomDoorLeaf",
            new Vector3(wx1, 0f, d0 - 0.025f), 180f, "ClassroomDoorLeafMat");
        AttachPropColliders(room, "ClassroomDoor", "cls_door_leaf",
            new Vector3(wx1, 0f, d0 - 0.025f), 180f);

        // ── 6. 黑板（cls_blackboard 一体件：板面+木框+粉笔槽）+ 板面文字 ──
        float boardH = 1.4f, boardY = 1.7f;
        float boardBottomY = boardY - boardH / 2f - 0.055f;  // 与灰模粉笔槽底对齐
        float boardFrontZ = ClassroomNorthZ + 0.165f;          // 资产前表面（yaw180 后朝 +Z）
        PlaceCls(room, "cls_blackboard", "ClassroomBoard",
            new Vector3(cx, boardBottomY, ClassroomNorthZ + 0.0825f), 180f, "ClassroomBoardMat");
        room.AddChild(ChalkLabel("ClassroomBoardTitle", "第七课　荷塘月色",
            new Vector3(cx, boardY + 0.32f, boardFrontZ + 0.01f), 0.0032f,
            new Color(0.93f, 0.95f, 0.90f), 64));
        room.AddChild(ChalkLabel("ClassroomBoardNote", "10月28日　周三\n值日：周远　李笑",
            new Vector3(cx + 1.72f, boardY - 0.26f, boardFrontZ + 0.01f), 0.0022f,
            new Color(0.86f, 0.90f, 0.86f), 40));
        // 粉笔盒 / 板擦：坐在资产粉笔槽顶面（槽底=boardBottomY，槽高 0.05）
        room.AddChild(GeometryKit.Box("ClassroomChalkBox", new Vector3(0.30f, 0.08f, 0.12f),
            new Vector3(cx - 1.9f, boardBottomY + 0.09f, ClassroomNorthZ + 0.13f), paper));
        room.AddChild(GeometryKit.Box("ClassroomEraser", new Vector3(0.14f, 0.05f, 0.07f),
            new Vector3(cx + 1.2f, boardBottomY + 0.075f, ClassroomNorthZ + 0.13f),
            GeometryKit.Solid("ClassroomFelt", new Color(0.18f, 0.19f, 0.20f))));

        // ── 7. 投影幕（黑板正上方，卷降到位）──
        // 幕面原色 0.86 与白墙 0.95 只差 9%，G3 里读成一整片白。加深色幕框托一层，
        // 幕面压到 0.80 冷白，才在第一排/最后一排都读得出"幕降下来了"。
        room.AddChild(GeometryKit.Box("ClassroomScreenCase", new Vector3(3.36f, 0.12f, 0.12f),
            new Vector3(cx, 4.30f, ClassroomNorthZ + 0.10f), cabinetMat));
        room.AddChild(GeometryKit.Box("ClassroomScreenBezel", new Vector3(3.42f, 1.80f, 0.04f),
            new Vector3(cx, 3.44f, ClassroomNorthZ + 0.055f),
            GeometryKit.Solid("ClassroomScreenBezelMat", new Color(0.24f, 0.25f, 0.26f))));
        room.AddChild(GeometryKit.Box("ClassroomScreen", new Vector3(3.2f, 1.62f, 0.03f),
            new Vector3(cx, 3.44f, ClassroomNorthZ + 0.085f), screenMat));

        // ── 8. 讲台（cls_podium 一体件，抽屉面朝 +Z）+ 教案本 + 水杯 ──
        Vector3 podiumPos = new Vector3(cx - 2.2f, 0f, -64.62f);
        PlaceCls(room, "cls_podium", "ClassroomPodium", podiumPos, 180f, "ClassroomPodiumMat");
        AttachPropColliders(room, "ClassroomPodium", "cls_podium", podiumPos, 180f);
        room.AddChild(GeometryKit.Box("ClassroomLessonPlan", new Vector3(0.30f, 0.03f, 0.22f),
            new Vector3(cx - 2.35f, 0.792f, -64.58f), paper));
        room.AddChild(GeometryKit.Cylinder("ClassroomTeacherCup", 0.12f, 0.08f,
            new Vector3(cx - 2.02f, 0.824f, -64.70f), paper));

        // ── 9. 24 座课桌椅（S04 资产化：glb 实例取 mesh+共享材质建 MultiMesh；碰撞读 .colliders.json）──
        var seating = new Node3D { Name = "ClassroomSeating" };
        room.AddChild(seating);
        IReadOnlyList<ColliderBox> deskBoxes = LoadClsColliders("cls_desk_student_a");
        IReadOnlyList<ColliderBox> chairBoxes = LoadClsColliders("cls_chair_student");
        var deskPositions = new List<Vector3>();
        var chairPositions = new List<Vector3>();
        var deskColliderAll = new List<ColliderBox>();
        var chairColliderAll = new List<ColliderBox>();
        int deskIdx = 0, chairIdx = 0;
        foreach (float dx in ClassroomDeskColumnsX)
        {
            foreach (float dz in ClassroomDeskRowsZ)
            {
                Vector3 deskPos = new Vector3(dx, 0f, dz);
                Vector3 chairPos = new Vector3(dx, 0f, dz + ClassroomChairOffsetZ);
                deskPositions.Add(deskPos);
                chairPositions.Add(chairPos);

                deskColliderAll.AddRange(PlacedPropBoxes(deskBoxes, deskPos, 0f));
                // 椅子座+靠两个盒并成一个世界系 AABB 单盒：保持每椅一个 ClassroomChairCol_i（灰模口径）。
                chairColliderAll.Add(MergedWorldBox(PlacedPropBoxes(chairBoxes, chairPos, 0f)));
                deskIdx++;
                chairIdx++;
            }
        }

        // 一次挂 24 盒：PropColliders 按 boxes 顺序生成 ClassroomDeskCol_00..23 / ChairCol_00..23。
        PropColliders.Attach(room, "ClassroomDesk", deskColliderAll);
        PropColliders.Attach(room, "ClassroomChair", chairColliderAll);

        ClassroomDeskCount = deskIdx;
        ClassroomChairCount = chairIdx;
        // 桌 1 draw + 椅 1 draw：两类各一个 MultiMesh（ArrayMesh 不能走 VisualMeshBatcher
        // 的 PrimitiveMesh 合并路径，故按同一合批目标自建 MultiMesh）。
        seating.AddChild(BuildPropMultiMesh("ClassroomDeskBatch", "cls_desk_student_a",
            "ClassroomDeskStudentMat", deskPositions));
        seating.AddChild(BuildPropMultiMesh("ClassroomChairBatch", "cls_chair_student",
            "ClassroomChairStudentMat", chairPositions));
        VisualMeshBatcher.Batch(seating); // 剩余原生 PrimitiveMesh 仍走既有合批（本批已无）

        // ── 10. 柜体：窗下书包柜（南墙通长）+ 教师储物柜（北墙东）+ 清扫柜（西南角）──
        float cabX0 = -23.24f, cabX1 = -18.28f, cabCX = (cabX0 + cabX1) / 2f;
        Vector3 bookPos = new Vector3(cabCX, 0f, ClassroomSouthZ - 0.19f);
        PlaceCls(room, "cls_cabinet_book", "ClassroomWindowCabinet", bookPos, 0f, "ClassroomWindowCabinetMat");
        AttachPropColliders(room, "ClassroomWindowCabinet", "cls_cabinet_book", bookPos, 0f);

        Vector3 teacherPos = new Vector3(-17.52f, 0f, ClassroomNorthZ + 0.2355f);
        PlaceCls(room, "cls_cabinet_teacher", "ClassroomTeacherCabinet", teacherPos, 180f, "ClassroomTeacherCabinetMat");
        AttachPropColliders(room, "ClassroomTeacherCabinet", "cls_cabinet_teacher", teacherPos, 180f);

        // 清扫柜门朝 +X（yaw -90°）：旋转后 0.422 深变 x 向，贴西墙留 0.02 缝
        Vector3 cleanPos = new Vector3(wx0 + 0.231f, 0f, -56.3f);
        PlaceCls(room, "cls_cabinet_clean", "ClassroomCleaningCabinet", cleanPos, -90f, "ClassroomCleaningCabinetMat");
        AttachPropColliders(room, "ClassroomCleaningCabinet", "cls_cabinet_clean", cleanPos, -90f);

        MeshInstance3D broom = GeometryKit.Cylinder("ClassroomBroomHandle", 1.15f, 0.03f,
            new Vector3(wx0 + 0.32f, 0.464f, -55.95f), darkWood);
        broom.Rotation = new Vector3(0.10f, 0f, -0.12f);
        room.AddChild(broom);
        room.AddChild(GeometryKit.Box("ClassroomBroomHead", new Vector3(0.10f, 0.06f, 0.34f),
            new Vector3(wx0 + 0.26f, 0.048f, -55.98f),
            GeometryKit.Solid("ClassroomBristle", new Color(0.52f, 0.44f, 0.30f))));

        // ── 11. 后墙板报（东墙北段）+ 课程表/荣誉栏（西墙）+ 挂钟（东墙）──
        room.AddChild(GeometryKit.Box("ClassroomNoticeFrame", new Vector3(0.05f, 1.46f, 2.66f),
            new Vector3(wx1 - 0.03f, 1.52f, -60.4f), darkWood));
        room.AddChild(GeometryKit.Box("ClassroomNoticeBoard", new Vector3(0.03f, 1.34f, 2.54f),
            new Vector3(wx1 - 0.06f, 1.52f, -60.4f), GeometryKit.Solid("ClassroomNoticeFelt",
                new Color(0.16f, 0.28f, 0.22f))));
        room.AddChild(GeometryKit.Box("ClassroomNoticePaperA", new Vector3(0.01f, 0.34f, 0.44f),
            new Vector3(wx1 - 0.075f, 1.68f, -61.15f), paper));
        room.AddChild(GeometryKit.Box("ClassroomNoticePaperB", new Vector3(0.01f, 0.28f, 0.40f),
            new Vector3(wx1 - 0.075f, 1.696f, -59.85f), paper));
        room.AddChild(GeometryKit.Box("ClassroomNoticePaperC", new Vector3(0.01f, 0.30f, 0.52f),
            new Vector3(wx1 - 0.075f, 1.296f, -60.5f), paper));

        room.AddChild(GeometryKit.Box("ClassroomTimetableFrame", new Vector3(0.03f, 1.26f, 0.96f),
            new Vector3(wx0 + 0.03f, 1.296f, -60.55f), darkWood));
        room.AddChild(GeometryKit.Box("ClassroomTimetable", new Vector3(0.02f, 1.14f, 0.86f),
            new Vector3(wx0 + 0.05f, 1.296f, -60.55f), paper));
        room.AddChild(WallLabel("ClassroomTimetableText",
            "课程表\n周一　语文 数学 英语\n周二　数学 语文 科学\n周三　英语 语文 体育\n周四　语文 数学 音乐",
            new Vector3(wx0 + 0.075f, 1.28f, -60.55f), 0.0016f, 34, 90f,
            new Color(0.18f, 0.20f, 0.24f)));

        room.AddChild(GeometryKit.Box("ClassroomHonorFrame", new Vector3(0.03f, 0.86f, 1.10f),
            new Vector3(wx0 + 0.03f, 1.376f, -58.55f), darkWood));
        room.AddChild(GeometryKit.Box("ClassroomHonorPaper", new Vector3(0.02f, 0.74f, 0.98f),
            new Vector3(wx0 + 0.05f, 1.376f, -58.55f), paper));
        room.AddChild(WallLabel("ClassroomHonorText", "十月学习标兵\n周远　李笑　赵磊",
            new Vector3(wx0 + 0.075f, 1.376f, -58.55f), 0.0017f, 34, 90f,
            new Color(0.32f, 0.20f, 0.16f)));

        MeshInstance3D clock = GeometryKit.Cylinder("ClassroomClock", 0.04f, 0.34f,
            new Vector3(wx1 - 0.03f, 2.68f, -57.35f), cabinetMat);
        clock.Rotation = new Vector3(0f, 0f, Mathf.Pi / 2f); // 轴向 X：盘面朝室内（-X）
        room.AddChild(clock);
        room.AddChild(GeometryKit.Box("ClassroomClockHandH", new Vector3(0.01f, 0.02f, 0.12f),
            new Vector3(wx1 - 0.055f, 2.68f, -57.35f), chalkTray));
        room.AddChild(GeometryKit.Box("ClassroomClockHandM", new Vector3(0.01f, 0.10f, 0.02f),
            new Vector3(wx1 - 0.055f, 2.712f, -57.35f), chalkTray));

        // ── 12. 生活层：偶发杂物（作业本/书包/雨伞/粉笔灰）──
        room.AddChild(GeometryKit.Box("ClassroomNotebookA", new Vector3(0.30f, 0.03f, 0.22f),
            new Vector3(-21.44f, 0.628f, -61.62f), paper));
        room.AddChild(GeometryKit.Box("ClassroomNotebookB", new Vector3(0.30f, 0.03f, 0.22f),
            new Vector3(-19.904f, 0.628f, -59.02f), paper));
        room.AddChild(GeometryKit.Box("ClassroomNotebookC", new Vector3(0.28f, 0.03f, 0.20f),
            new Vector3(-18.448f, 0.628f, -57.72f),
            GeometryKit.Solid("ClassroomNotebookBlue", new Color(0.40f, 0.48f, 0.60f))));
        room.AddChild(GeometryKit.Box("ClassroomSchoolbag", new Vector3(0.32f, 0.40f, 0.20f),
            new Vector3(-22.928f, 0.544f, -56.42f),
            GeometryKit.Solid("ClassroomBag", new Color(0.24f, 0.30f, 0.36f))));
        MeshInstance3D umbrella = GeometryKit.Cylinder("ClassroomUmbrellaShaft", 0.92f, 0.035f,
            new Vector3(wx1 - 0.18f, 0.368f, -56.05f),
            GeometryKit.Solid("ClassroomUmbrella", new Color(0.30f, 0.18f, 0.20f)));
        umbrella.Rotation = new Vector3(0.12f, 0f, 0.10f);
        room.AddChild(umbrella);

        room.AddChild(GeometryKit.Box("ClassroomChalkDust", new Vector3(1.5f, 0.004f, 0.22f),
            new Vector3(cx - 0.2f, 0.012f, ClassroomNorthZ + 0.28f),
            GeometryKit.Solid("ClassroomDust", new Color(0.80f, 0.80f, 0.76f))));

        // ── 13. 灯：2 盏教室吊灯（cls_lamp_pendant 资产，吊杆+灯罩+匀光板一体）+ 1 盏门厅壁灯（都进 DayNightLighting 教学楼组）──
        float pendantBaseY = ceil - 1.305f; // 资产匀光板底→吊顶 3.6m（资产尺寸不随缩放根变）
        AddClassroomPendant(room, "教学楼_教室灯_00", new Vector3(-22.32f, pendantBaseY, -61.2f));
        AddClassroomPendant(room, "教学楼_教室灯_01", new Vector3(-19.04f, pendantBaseY, -57.4f));
        AddClassroomWallLamp(room, "教学楼_门厅灯_02", new Vector3(wx1 + 0.30f, 2.36f, ClassroomDoorCenterZ));

        // 13b. 白天补光：教室只有两扇南窗，正午光全打在窗下柜上，桌椅/黑板都在阴影里
        //      （G1–G3 首轮整体发暗发蓝就是这个原因）。两盏无阴影弱光当"室内天光"，
        //      白天满档、入夜归零（夜里只有两盏吊灯，G5 的暖调不被冲平）。
        //      名字不含"教学楼"→ 不进 DayNight 走廊灯收集，自己按时钟走。
        var dayFill = new ClassroomDayFill { Name = "ClassroomDayFill" };
        room.AddChild(dayFill);
        var fills = new Light3D[2];
        for (int i = 0; i < 2; i++)
        {
            var fill = new OmniLight3D
            {
                Name = "ClassroomDayFill_" + i,
                Position = i == 0 ? new Vector3(-22.32f, 3.2f, -62.0f) : new Vector3(-19.28f, 3.2f, -57.2f),
                OmniRange = 11f,
                LightEnergy = 0f,
                LightColor = new Color(1f, 0.92f, 0.82f),
                ShadowEnabled = false,
            };
            room.AddChild(fill);
            fills[i] = fill;
        }
        dayFill.Bind(fills);

        // ── 14. 教室语义区（AreaVolume / TeachingBuildingClassroom / floor 0）──
        var area = new Area3D { Name = "Area_Teach1F_Classroom" };
        area.Position = new Vector3(cx, ceil / 2f, wallMidZ);
        area.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(wallLenX, ceil, wallLenZ) },
        });
        var volume = new World.AreaVolume { Name = "Teach1F_ClassroomVolume" };
        area.AddChild(volume);
        volume.Configure(AreaKind.TeachingBuildingClassroom, 0, "教学楼");
        room.AddChild(area);

        // ── 15. 教室门锚点（交互/任务距离都读 SpawnAnchors，不硬编码坐标）──
        var doorAnchor = new Node3D
        {
            Name = "ClassroomDoorInner",
            Position = new Vector3(wx1 - 0.02f, 0f, ClassroomDoorCenterZ),
        };
        room.AddChild(doorAnchor);
        SpawnAnchors.Register(SpawnAnchors.ClassroomDoorKey, doorAnchor);

        // S10：隔墙 5 个代码视觉盒撤掉（由 teach_partition.glb 承担），只留 _Body 碰撞。
        BuiltCount += 50; // S04 重算 55 − 隔墙视觉 5；碰撞盒仍在位（逐值不动）
    }

    /// <summary>室内隔墙：默认视觉盒 + 同尺寸静态碰撞（成对加，名字加 _Body 后缀防重名）。
    /// S10：<paramref name="visual"/>=false 时只建碰撞——视觉由 teach_partition.glb 承担，
    /// 避免代码盒与资产双面重合 z-fighting；碰撞盒尺寸/位置逐值不变。</summary>
    private static void AddRoomWall(Node3D room, string name, Vector3 size, Vector3 pos,
        Material mat, bool visual = true)
    {
        if (visual)
            room.AddChild(GeometryKit.Box(name, size, pos, mat));
        room.AddChild(GeometryKit.StaticBox(name + "_Body", size, pos));
    }

    // ── S04 cls kit 资产化辅助 ───────────────────────────────────────────────

    /// <summary>实例化 cls glb，剥掉导入器加的同名空壳根（与 DormAssetKit 同口径）。</summary>
    private static Node3D InstantiateCls(string stem)
    {
        var packed = GD.Load<PackedScene>(ClassroomAssetDir + stem + ".glb");
        if (packed == null)
        {
            GD.PushError($"教室资产缺失：{ClassroomAssetDir}{stem}.glb");
            return new Node3D { Name = stem };
        }
        Node inst = packed.Instantiate();
        while (inst.GetChildCount() == 1 && inst is not MeshInstance3D)
        {
            Node child = inst.GetChild(0);
            inst.RemoveChild(child);
            inst.QueueFree();
            inst = child;
        }
        if (inst is Node3D root)
        {
            root.Owner = null;
            return root;
        }
        var wrap = new Node3D { Name = stem };
        wrap.AddChild(inst);
        wrap.Owner = null;
        return wrap;
    }

    /// <summary>摆一件 cls 资产：命名/定位/转向 + 把导入材质换成 GeometryKit 共享克隆（AUD-541）。</summary>
    private static Node3D PlaceCls(Node3D parent, string stem, string name, Vector3 pos,
        float yawDeg, string materialKey)
    {
        Node3D inst = InstantiateCls(stem);
        inst.Name = name;
        inst.Position = pos;
        inst.RotationDegrees = new Vector3(0f, yawDeg, 0f);
        ApplySharedMaterials(inst, materialKey);
        parent.AddChild(inst);
        return inst;
    }

    /// <summary>子树内所有 MeshInstance3D 的材质换成共享缓存克隆（保留贴图/颜色，只换实例身份）。</summary>
    private static void ApplySharedMaterials(Node root, string cacheKeyPrefix)
    {
        int i = 0;
        foreach (MeshInstance3D mi in EnumerateMeshInstances(root))
        {
            Material? raw = mi.MaterialOverride;
            if (raw == null && mi.Mesh != null && mi.Mesh.GetSurfaceCount() > 0)
                raw = mi.Mesh.SurfaceGetMaterial(0);
            StandardMaterial3D? src = raw as StandardMaterial3D;
            if (src != null)
                mi.MaterialOverride = SharedCloneOf(src, cacheKeyPrefix + "_" + (i++));
        }
    }

    private static System.Collections.Generic.IEnumerable<MeshInstance3D> EnumerateMeshInstances(Node node)
    {
        if (node is MeshInstance3D mi)
            yield return mi;
        foreach (Node child in node.GetChildren())
        {
            foreach (MeshInstance3D found in EnumerateMeshInstances(child))
                yield return found;
        }
    }

    private static MeshInstance3D? FirstMesh(Node node)
    {
        if (node is MeshInstance3D mi)
            return mi;
        foreach (Node child in node.GetChildren())
        {
            MeshInstance3D? found = FirstMesh(child);
            if (found != null)
                return found;
        }
        return null;
    }

    /// <summary>导入材质 → GeometryKit.Solid 共享缓存实例（同贴图、同色系，只是可被判据识别为共享）。</summary>
    private static StandardMaterial3D SharedCloneOf(StandardMaterial3D src, string cacheKey)
    {
                var mat = GeometryKit.Solid(cacheKey, src.AlbedoColor);
        if (src.AlbedoTexture != null)
            mat.AlbedoTexture = src.AlbedoTexture;
        mat.AlbedoColor = src.AlbedoColor;
        if (src.NormalTexture != null)
            mat.NormalTexture = src.NormalTexture;
        if (src.OrmTexture != null)
            mat.OrmTexture = src.OrmTexture;
        mat.Roughness = src.Roughness;
        mat.Metallic = src.Metallic;
        return mat;
    }

    /// <summary>读 cls kit 的同名 .colliders.json（PIPELINE §7）。</summary>
    private static IReadOnlyList<ColliderBox> LoadClsColliders(string stem)
    {
        string path = ClassroomAssetDir + stem + ".colliders.json";
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (file == null)
            return System.Array.Empty<ColliderBox>();
        return PropColliders.Parse(file.GetAsText());
    }

    /// <summary>把资产局部碰撞盒按 pivot/偏航摆到世界（中心随 yaw 旋转，rotY 叠加；尺寸不变，形状自身带转角）。</summary>
    private static ColliderBox[] PlacedPropBoxes(IReadOnlyList<ColliderBox> boxes,
        Vector3 pos, float yawDeg)
    {
        float a = yawDeg * Mathf.Pi / 180f;
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        var result = new List<ColliderBox>(boxes.Count);
        foreach (ColliderBox b in boxes)
        {
            Vector3 rc = new Vector3(c * b.Center.X + s * b.Center.Z, b.Center.Y,
                -s * b.Center.X + c * b.Center.Z);
            result.Add(b with { Center = pos + rc, RotYDegrees = yawDeg + b.RotYDegrees });
        }
        return result.ToArray();
    }

    /// <summary>把一组已摆到世界的碰撞盒并成一个轴对齐大盒（用于椅座+靠背这类多盒道具保持单节点计数）。</summary>
    private static ColliderBox MergedWorldBox(IReadOnlyList<ColliderBox> boxes)
    {
        bool first = true;
        Vector3 lo = Vector3.Zero, hi = Vector3.Zero;
        foreach (ColliderBox b in boxes)
        {
            float a = b.RotYDegrees * Mathf.Pi / 180f;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            for (int k = 0; k < 8; k++)
            {
                Vector3 local = new Vector3(
                    b.Center.X + ((k & 1) == 0 ? -1f : 1f) * b.Size.X / 2f,
                    b.Center.Y + ((k & 2) == 0 ? -1f : 1f) * b.Size.Y / 2f,
                    b.Center.Z + ((k & 4) == 0 ? -1f : 1f) * b.Size.Z / 2f);
                Vector3 w = new Vector3(c * local.X + s * local.Z, local.Y,
                    -s * local.X + c * local.Z);
                if (first)
                {
                    lo = w;
                    hi = w;
                    first = false;
                }
                else
                {
                    lo = new Vector3(Mathf.Min(lo.X, w.X), Mathf.Min(lo.Y, w.Y), Mathf.Min(lo.Z, w.Z));
                    hi = new Vector3(Mathf.Max(hi.X, w.X), Mathf.Max(hi.Y, w.Y), Mathf.Max(hi.Z, w.Z));
                }
            }
        }
        return new ColliderBox("merged", (lo + hi) / 2f, hi - lo, 0f);
    }

    private static void AttachPropColliders(Node3D room, string visualName, string stem,
        Vector3 pos, float yawDeg)
    {
        IReadOnlyList<ColliderBox> boxes = LoadClsColliders(stem);
        if (boxes.Count == 0)
            return;
        PropColliders.Attach(room, visualName, PlacedPropBoxes(boxes, pos, yawDeg));
    }

    /// <summary>同类资产的多份拷贝合一个 MultiMesh（桌/椅各 1 draw；网格与 ResourcePath 均沿用 glb 源）。</summary>
    private static MultiMeshInstance3D BuildPropMultiMesh(string name, string stem, string materialKey,
        System.Collections.Generic.IReadOnlyList<Vector3> positions)
    {
        Node3D proto = InstantiateCls(stem);
        MeshInstance3D? src = FirstMesh(proto);
        var mm = new MultiMesh
        {
            ResourceName = name,
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = src?.Mesh,
        };
        mm.InstanceCount = positions.Count;
        for (int i = 0; i < positions.Count; i++)
            mm.SetInstanceTransform(i, new Transform3D(Basis.Identity, positions[i]));

        var node = new MultiMeshInstance3D { Name = name, Multimesh = mm };
        Material? rawMat = src?.MaterialOverride;
        if (rawMat == null && src?.Mesh != null && src.Mesh.GetSurfaceCount() > 0)
            rawMat = src.Mesh.SurfaceGetMaterial(0);
        StandardMaterial3D? srcMat = rawMat as StandardMaterial3D;
        if (srcMat != null)
        {
            node.MaterialOverride = SharedCloneOf(srcMat, materialKey);
            // 源网格共享材质也换成同一实例：多网格资源本身也能通过 AUD-541 材质对账。
            if (src?.Mesh != null && src.Mesh.GetSurfaceCount() > 0)
                src.Mesh.SurfaceSetMaterial(0, node.MaterialOverride);
        }
        proto.QueueFree();
        return node;
    }

    /// <summary>教室吊灯：cls_lamp_pendant 资产（吊杆+灯罩+匀光板）+ 点光（DayNightLighting 按名收集，夜间 0.85）。</summary>
    private static void AddClassroomPendant(Node3D room, string name, Vector3 pos)
    {
        var lamp = new Node3D { Name = name, Position = pos };
        room.AddChild(lamp);
        Node3D pendant = InstantiateCls("cls_lamp_pendant");
        pendant.Name = "ClassroomPendantMesh";
        ApplySharedMaterials(pendant, "ClassroomLampPendantMat");
        lamp.AddChild(pendant);

        var light = new OmniLight3D
        {
            Name = "Light",
            Position = new Vector3(0, -0.32f, 0),
            OmniRange = 7f,
            LightEnergy = 0f,
            LightColor = new Color(1f, 0.86f, 0.72f), // ≈4000K 暖白
            ShadowEnabled = false,
        };
        lamp.AddChild(light);
    }

    /// <summary>门厅壁灯：贴教室东墙外侧、门楣上方，白天 0、夜间由 DayNight 点亮。</summary>
    private static void AddClassroomWallLamp(Node3D room, string name, Vector3 pos)
    {
        var lamp = new Node3D { Name = name, Position = pos };
        room.AddChild(lamp);
        Material shell = GeometryKit.Solid("ClassroomLampShell", new Color(0.30f, 0.32f, 0.32f));
        lamp.AddChild(GeometryKit.Box("Body", new Vector3(0.16f, 0.12f, 0.30f), Vector3.Zero, shell));
        lamp.AddChild(GeometryKit.Box("Glow", new Vector3(0.03f, 0.06f, 0.26f),
            new Vector3(0.09f, -0.03f, 0), GeometryKit.Solid("ClassroomLampGlow",
                new Color(0.92f, 0.90f, 0.82f))));

        var light = new OmniLight3D
        {
            Name = "Light",
            Position = new Vector3(0.25f, -0.10f, 0),
            OmniRange = 6.5f,
            LightEnergy = 0f,
            LightColor = new Color(1f, 0.88f, 0.76f),
            ShadowEnabled = false,
        };
        lamp.AddChild(light);
    }

    /// <summary>黑板上的粉笔字（Label3D 面向 +Z，系统黑体保证中文覆盖）。</summary>
    private static Label3D ChalkLabel(string name, string text, Vector3 pos, float pixelSize,
        Color color, int fontSize)
    {
        var label = new Label3D
        {
            Name = name,
            Text = text,
            Position = pos,
            Font = UI.HudTheme.CreateUiFont(),
            FontSize = fontSize,
            PixelSize = pixelSize,
            Modulate = color,
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
            HorizontalAlignment = HorizontalAlignment.Center,
            NoDepthTest = false,
        };
        return label;
    }

    /// <summary>贴墙纸质内容（课程表/荣誉栏）：默认朝 +Z，<paramref name="yawDeg"/> 把纸面转到背墙上。</summary>
    private static Label3D WallLabel(string name, string text, Vector3 pos, float pixelSize,
        int fontSize, float yawDeg, Color color)
    {
        Label3D label = ChalkLabel(name, text, pos, pixelSize, color, fontSize);
        label.RotationDegrees = new Vector3(0f, yawDeg, 0f);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return label;
    }
}

/// <summary>
/// 教室"白天补光"开关：07:30–17:30 满档、日出/黄昏半档、夜里归零。
/// 教室只有两扇南窗，Godot Forward+ 没有室内反弹光，没有这层补光时桌椅/黑板
/// 全落在阴影里（G1–G3 首轮判废口径）。只读时钟，不改 DayNight 的任何档位。
/// </summary>
public partial class ClassroomDayFill : Node
{
    private Light3D[] _lights = System.Array.Empty<Light3D>();
    private int _lastMinute = -1;

    public void Bind(params Light3D[] lights) => _lights = lights;

    public override void _Process(double delta)
    {
        GameManager? gm = GameManager.Instance;
        if (gm?.Time == null)
            return;
        int minute = gm.Time.CurrentTime;
        if (minute == _lastMinute)
            return;
        _lastMinute = minute;

        float energy;
        if (minute >= 450 && minute < 1050)
            energy = 0.85f;          // 07:30–17:30 白天满档
        else if (minute >= 420 && minute < 1140)
            energy = 0.35f;          // 07:00–07:30 / 17:30–19:00 早晚过渡
        else
            energy = 0f;             // 夜里只剩吊灯

        foreach (Light3D light in _lights)
        {
            if (IsInstanceValid(light))
                light.LightEnergy = energy;
        }
    }
}


