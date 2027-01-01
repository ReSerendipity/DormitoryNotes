using System;
using System.Collections.Generic;
using System.Linq;
using DormitoryNotes.Core;
using DormitoryNotes.World;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// 教室样板间（M7CG 2026-11-28 立项；P2-3 2026-12-31 迁入 P2-2 汇文楼新薄壳）。
///
/// 布局口径（room-local：<c>Teach1F_ClassroomPilot</c> 节点 Position = CampusLayout.TeachClassroomAnchor
/// = 汇文楼 1F 净空中心 (21.68, 0, 2.315)，室内件/碰撞/语义区/锚点全用局部坐标，世界 = 局部 + 锚点）：
/// - 净空（薄壳视觉主体内缩一个墙厚 0.30）：x[10.11,33.25] × z[0.85,3.78] = **23.14×2.93**，吊顶底 2.85、2F 楼面 3.10；
///   旧 7.8×11.2m 独立教室（西墙/北墙/东墙 3.6m 吊顶）整体作废，改为**整层 1F 一间长条大教室**；
/// - 门：汇文楼南立面正中既有 1.2×2.4 大门（x=21.68，楼壳切真洞）→ 贴南墙内侧的 0.9m 深小门厅
///   （净 2.0×0.9，隔墙厚 0.2，teach_partition.glb）→ 北隔墙 1.0×2.1 内门（门套 cls_door_frame、门扇开 90°
///   贴隔墙北面）→ 教室；<c>BuildingWithDoor</c> 的 3.2m 全宽隔墙已按 hallDepth:0 停建；
/// - 窗：南墙两跨真窗洞（新 1F 窗阵最西两跨：x 11.08 / 13.68，1.9×1.6，窗台 1.6；楼壳 frontOpenings 切真洞，
///   本文件补洞内衬/墙裙/窗下碰撞，玻璃与窗框仍由立面窗模块 teach_window_module 承担）；
/// - 家具：24 桌 + 24 椅 = 12 列 × 2 排面北（各 1 个 MultiMesh、各 24 个碰撞盒，逐件留名
///   ClassroomDeskCol_00..23 / ClassroomChairCol_00..23）；黑板/讲台居中贴北墙（与南门同轴），
///   挂钟/荣誉栏/课程表/投影幕/板报/窗下书包柜/教师柜/清扫柜/吊灯/补光全部按新房间边界重落位。
/// </summary>
public partial class CampusSpike
{
    // ── 教室边界（世界坐标；由 CampusLayout 汇文楼 1F 净空派生，无手写旧主楼坐标）──
    public static readonly float ClassroomWestX = CampusLayout.TeachInteriorRect(CampusLayout.HuiWen).MinX;   // 10.11
    public static readonly float ClassroomEastX = CampusLayout.TeachInteriorRect(CampusLayout.HuiWen).MaxX;   // 33.25
    public static readonly float ClassroomSouthZ = CampusLayout.TeachInteriorRect(CampusLayout.HuiWen).MaxZ;  // 3.78
    public static readonly float ClassroomNorthZ = CampusLayout.TeachInteriorRect(CampusLayout.HuiWen).MinZ;  // 0.85
    public static readonly float ClassroomAnchorX = CampusLayout.TeachClassroomAnchor.X;                     // 21.68
    public static readonly float ClassroomAnchorZ = CampusLayout.TeachClassroomAnchor.Z;                     // 2.315
    public const float ClassroomCeilingY = CampusLayout.TeachInteriorCeilingBottomY;                         // 2.85
    public const float ClassroomWallThickness = CampusLayout.TeachHallWallThickness;                         // 0.20（门厅隔墙）
    public const float ClassroomOuterDoorWidth = 1.2f;   // = BuildingWithDoor doorHalf 0.6 × 2（南立面大门）
    public const float ClassroomDoorWidth = CampusLayout.TeachClassroomDoorWidth;                            // 1.0（内门）
    public const float ClassroomDoorHeight = CampusLayout.TeachClassroomDoorHeight;                          // 2.1

    /// <summary>内门中心世界 z（门厅北隔墙中面）：2.78。</summary>
    public static float ClassroomDoorCenterZ => CampusLayout.TeachClassroomDoorZ;

    // 南墙两跨真窗洞：中心 x、洞宽、窗台高、洞高（由汇文楼新 1F 窗阵派生 → 11.08 / 13.68）
    public static readonly float[] ClassroomWindowCenterX = CampusLayout.TeachClassroomWindowCenters();
    public const float ClassroomWindowWidth = CampusLayout.TeachWindowWidth;
    public const float ClassroomWindowSillY = CampusLayout.TeachClassroomWindowSillY;
    public const float ClassroomWindowHeight = CampusLayout.TeachClassroomWindowHeight;

    /// <summary>门头压梁要避让的两段（世界 x 区间 = 楼壳局部 x）：与汇文楼 <c>frontOpenings</c> 同源。</summary>
    public static (float A, float B)[] ClassroomLintelSkipLocalX()
        => new (float, float)[]
        {
            (ClassroomWindowCenterX[0] - ClassroomWindowWidth / 2f,
                ClassroomWindowCenterX[0] + ClassroomWindowWidth / 2f),
            (ClassroomWindowCenterX[1] - ClassroomWindowWidth / 2f,
                ClassroomWindowCenterX[1] + ClassroomWindowWidth / 2f),
        };

    // 课桌阵（世界坐标）：12 列 × 2 排面北，列距 1.52；中央为门厅外廓对齐的通道带（带宽 2.4 + 两侧各留 1.01）；
    // 行中心 z = 1.25 / 2.55（桌 z 1.0–1.5 / 2.30–2.80，椅在桌南 +0.55）。
    public const int ClassroomDeskColumnCount = 12;
    public const int ClassroomDeskRowCount = 2;
    public const float ClassroomDeskColumnPitch = 1.52f;
    public const float ClassroomDeskSideMargin = 1.01f;   // 净空西/东缘到首列桌边
    public static readonly float[] ClassroomDeskColumnsX = BuildClassroomDeskColumnsX();
    public static readonly float[] ClassroomDeskRowsZ = { 1.25f, 2.55f };
    public const float ClassroomDeskWidth = 0.75f;
    public const float ClassroomDeskDepth = 0.5f;
    public const float ClassroomDeskHeight = 0.76f;
    public const float ClassroomChairOffsetZ = 0.55f;

    private static float[] BuildClassroomDeskColumnsX()
    {
        int perSide = ClassroomDeskColumnCount / 2;                          // 6
        float firstWest = ClassroomWestX + ClassroomDeskSideMargin + ClassroomDeskWidth * 0.5f;  // 11.495
        float firstEast = ClassroomEastX - ClassroomDeskSideMargin - ClassroomDeskWidth * 0.5f;  // 31.865
        var xs = new float[ClassroomDeskColumnCount];
        for (int i = 0; i < perSide; i++)
        {
            xs[i] = firstWest + i * ClassroomDeskColumnPitch;                // 11.495 … 19.095
            xs[ClassroomDeskColumnCount - 1 - i] = firstEast - i * ClassroomDeskColumnPitch;     // 31.865 … 24.265
        }
        return xs;
    }

    /// <summary>S04：教室家具资产目录（S01–S03 的 cls kit；glb 与同名 .colliders.json 同放）。</summary>
    public const string ClassroomAssetDir = "res://assets/art/models/cls/";

    /// <summary>S23：cls kit 共用图集目录（25 件 glb 已 --no-tex，贴图只在运行期挂这一套）。</summary>
    public const string ClassroomTextureDir = "res://assets/art/textures/cls/";

    /// <summary>灰模建出后复核用：座/椅/窗洞/门洞计数（AUD 与 P1a 读这里做交叉判据）。</summary>
    public int ClassroomDeskCount { get; private set; }

    public int ClassroomChairCount { get; private set; }

    public Node3D? ClassroomRoom { get; private set; }

    private void BuildClassroomPilot(Node3D campus)
    {
        float wx0 = ClassroomWestX, wx1 = ClassroomEastX;
        float ceil = ClassroomCeilingY;
        float halfW = (wx1 - wx0) * 0.5f;                               // 11.57
        float halfD = (ClassroomSouthZ - ClassroomNorthZ) * 0.5f;       // 1.465（净深 2.93 一半）
        float roomW = wx1 - wx0;                                        // 23.14
        float roomD = ClassroomSouthZ - ClassroomNorthZ;                // 2.93

        // P2-3：房间根落在汇文楼 1F 净空中心；室内件全部 room-local（世界 = 局部 + 锚点）。
        var room = new Node3D
        {
            Name = "Teach1F_ClassroomPilot",
            Position = new Vector3(ClassroomAnchorX, 0f, ClassroomAnchorZ),
        };
        campus.AddChild(room);
        ClassroomRoom = room;

        // ── 共享材质（GeometryKit 缓存；AUD-541 应合批集合口径）──
        Material plaster = GeometryKit.Textured("ClassroomPlaster", SurfaceTextures.Plaster,
            new Vector3(2f, 2f, 1f), new Color(0.95f, 0.93f, 0.88f));
        Material ceilingMat = GeometryKit.Textured("ClassroomCeiling", SurfaceTextures.Plaster,
            new Vector3(3f, 3f, 1f), new Color(0.97f, 0.96f, 0.92f));
        Material greenPaint = GeometryKit.Textured("ClassroomGreenPaint", SurfaceTextures.GreenPaint,
            new Vector3(2f, 1f, 1f), new Color(0.86f, 0.92f, 0.85f));
        Material paper = GeometryKit.Solid("ClassroomPaper", new Color(0.93f, 0.91f, 0.84f));
        Material dust = GeometryKit.Solid("ClassroomDust", new Color(0.80f, 0.80f, 0.76f));

        // S35/S40：吊顶（含两道横梁）/墙裙/南墙内衬 → classroom_shell_trim.glb（3 mesh）。
        // P2-3 重导为 room-local（23.14×2.93×2.85 薄壳尺寸，吊顶 2.85..3.10）；运行期按 mesh 名覆盖回
        // 共享 ceilingMat / greenPaint / plaster，不引新贴图。
        var classroomShell = InstantiateSiteAsset(SiteAssetDir, "classroom_shell_trim", room,
            "Vis_ClassroomShellTrim", Vector3.Zero);
        if (classroomShell != null)
        {
            OverrideSiteAssetMaterial(classroomShell, "ClassroomCeiling", ceilingMat);
            OverrideSiteAssetMaterial(classroomShell, "ClassroomWainscot", greenPaint);
            OverrideSiteAssetMaterial(classroomShell, "ClassroomSouthLiner", plaster);
            // P2-3 新增：门槛石（门洞 1.2 宽 × 0.84 深，穿过 0.30 外墙厚 + 外门斗 0.54，z 3.78..4.62 仍在冻结 AABB 内）
            // 顶 0.01 与室内地板齐平 → 换回与 Teach1F_Floor 同一个共享 T_Terrazzo 实例（"Teach1FFloor"，已由
            // BuildGroundFloorInterior 先建；同名缓存直接返回同一实例）。
            OverrideSiteAssetMaterial(classroomShell, "ClassroomThreshold",
                GeometryKit.Textured("Teach1FFloor", SurfaceTextures.Terrazzo, Vector3.One,
                    new Color(0.92f, 0.90f, 0.86f)));
        }

        // S37：讲台上的教案本 + 黑板下的粉笔灰带 → classroom_props.glb（2 mesh / 0 collider）。
        // P2-3 重导为 room-local（讲台 (0,0,1.35) 世界 21.68 / 黑板槽下方）。
        var classroomProps = InstantiateSiteAsset(SiteAssetDir, "classroom_props", room,
            "Vis_ClassroomProps", Vector3.Zero);
        if (classroomProps != null)
        {
            OverrideSiteAssetMaterial(classroomProps, "ClassroomLessonPlan", paper);
            OverrideSiteAssetMaterial(classroomProps, "ClassroomChalkDust", dust);
        }

        // S11：两跨真窗洞不再单独摆 cls_window（比洞口大、会与立面窗模块重影）；
        // 整樘由教学楼立面的 teach_window_module 承担（teach_glass Alpha=0.12 双面半透）。

        // ── 1. 门厅隔墙 + 壳内衬墙 碰撞（视觉由 teach_partition.glb / 楼壳承担；P2-3 新尺寸）──
        // 1a. 门厅（贴南墙内皮居中：净 2.0×0.9，隔墙厚 0.2；local x ±1.2 外廓、z 0.365..1.465）
        float hallHalfW = CampusLayout.TeachHallHalfWidth + CampusLayout.TeachHallWallThickness;   // 1.2
        float hallWallT = CampusLayout.TeachHallWallThickness;                                     // 0.2
        float hallZ0 = CampusLayout.TeachHallOuterRect.MinZ - ClassroomAnchorZ;                    // 0.365 北隔墙外皮
        float hallZN = hallZ0 + hallWallT;                                                         // 0.565 北隔墙内皮（门厅净空北缘）
        float hallZ1 = CampusLayout.TeachHallInnerRect.MaxZ - ClassroomAnchorZ;                    // 1.465 南墙内皮
        float doorHalf = CampusLayout.TeachClassroomDoorWidth * 0.5f;                              // 0.5
        // 两侧墙（贴南墙内皮）
        AddRoomWall(room, "ClassroomWall_W", new Vector3(hallWallT, ceil, hallZ1 - hallZ0),
            new Vector3(-(CampusLayout.TeachHallHalfWidth + hallWallT * 0.5f), ceil * 0.5f, (hallZ0 + hallZ1) * 0.5f));
        AddRoomWall(room, "ClassroomWall_E", new Vector3(hallWallT, ceil, hallZ1 - hallZ0),
            new Vector3(CampusLayout.TeachHallHalfWidth + hallWallT * 0.5f, ceil * 0.5f, (hallZ0 + hallZ1) * 0.5f));
        // 北隔墙：门洞 1.0×2.1 两侧门垛 + 门楣
        float nMidZ = (hallZ0 + hallZN) * 0.5f;                                                    // 0.465
        float nSideLen = hallHalfW - doorHalf;                                                     // 0.70
        float nSideCX = doorHalf + nSideLen * 0.5f;                                                // 0.85
        AddRoomWall(room, "ClassroomWall_N_W", new Vector3(nSideLen, ceil, hallWallT),
            new Vector3(-nSideCX, ceil * 0.5f, nMidZ));
        AddRoomWall(room, "ClassroomWall_N_E", new Vector3(nSideLen, ceil, hallWallT),
            new Vector3(nSideCX, ceil * 0.5f, nMidZ));
        float lintelH = ceil - ClassroomDoorHeight;                                                // 0.75
        AddRoomWall(room, "ClassroomWall_N_Lintel", new Vector3(ClassroomDoorWidth, lintelH, hallWallT),
            new Vector3(0f, ClassroomDoorHeight + lintelH * 0.5f, nMidZ));

        // 1b. 壳内衬碰撞：楼壳碰撞墙厚 0.30（= 冻结外廓）与 P2-2 视觉壳内表面差 0.55m（旧壳前墙
        //     z 4.325..4.625 vs 视觉墙 3.78..4.08）；在净空四面内侧补 0.30 内衬盒让碰撞面 = 视觉内皮，
        //     南墙内衬按 大门洞 1.2×2.4 + 教室两跨窗洞 1.9×1.6 切分。全部落在 TeachingBodyBounds 内。
        float wallT = CampusLayout.TeachShellWallThickness;                                        // 0.30
        AddRoomWall(room, "ClassroomLiner_W", new Vector3(wallT, ceil, roomD),
            new Vector3(-(halfW + wallT * 0.5f), ceil * 0.5f, 0f));
        AddRoomWall(room, "ClassroomLiner_E", new Vector3(wallT, ceil, roomD),
            new Vector3(halfW + wallT * 0.5f, ceil * 0.5f, 0f));
        AddRoomWall(room, "ClassroomLiner_N", new Vector3(roomW, ceil, wallT),
            new Vector3(0f, ceil * 0.5f, -(halfD + wallT * 0.5f)));
        float winHalf = ClassroomWindowWidth * 0.5f;                                               // 0.95
        float w0L = ClassroomWindowCenterX[0] - ClassroomAnchorX - winHalf;                       // -11.55
        float w0R = ClassroomWindowCenterX[0] - ClassroomAnchorX + winHalf;                       // -9.65
        float w1L = ClassroomWindowCenterX[1] - ClassroomAnchorX - winHalf;                       // -8.95
        float w1R = ClassroomWindowCenterX[1] - ClassroomAnchorX + winHalf;                       // -7.05
        float odHalf = ClassroomOuterDoorWidth * 0.5f;                                             // 0.60
        float sMidZ = halfD + wallT * 0.5f;                                                        // 1.615（world 3.93）
        void SouthLiner(string name, float x0, float x1, float y0, float y1)
            => AddRoomWall(room, name, new Vector3(x1 - x0, y1 - y0, wallT),
                new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, sMidZ));
        SouthLiner("ClassroomLinerS_Pier0", w0R, w1L, 0f, ceil);                                   // 两窗间垛 0.70
        SouthLiner("ClassroomLinerS_Mid", w1R, -odHalf, 0f, ceil);                                 // 东窗至大门 6.45
        SouthLiner("ClassroomLinerS_East", odHalf, halfW, 0f, ceil);                               // 大门至东墙 10.97
        SouthLiner("ClassroomLinerS_OverDoor", -odHalf, odHalf, 2.4f, ceil);                       // 大门门楣 2.4..2.85
        SouthLiner("ClassroomLinerS_UnderWin0", w0L, w0R, 0f, ClassroomWindowSillY);               // 窗台以下 0..1.6
        SouthLiner("ClassroomLinerS_UnderWin1", w1L, w1R, 0f, ClassroomWindowSillY);
        // 西角 10.11..10.13 只有 2cm 垛（窗洞自 10.13 起），放不下人，不单列碰撞盒。

        // ── 2. 教室门：门套/门扇 cls kit 资产（P2-3：内门改在北隔墙，1.0×2.1）──
        //    cls_door_frame 宽 1.12×高 2.16×深 0.20（墙厚）→ yaw 0 贴北隔墙中面 local z 0.465（world 2.78）；
        //    门扇开 90° 贴隔墙北面（hinge 在西门垛外沿 local x -0.525、z=hallZ0-0.025=0.34），不占门洞净宽。
        Vector3 doorFramePos = new(0f, 0f, nMidZ);
        PlaceCls(room, "cls_door_frame", "ClassroomDoorFrame", doorFramePos, 0f, "ClassroomDoorFrameMat");
        Vector3 doorLeafPos = new(-(doorHalf + 0.025f), 0f, hallZ0 - 0.025f);
        PlaceCls(room, "cls_door_leaf", "ClassroomDoorLeaf", doorLeafPos, 180f, "ClassroomDoorLeafMat");
        AttachPropColliders(room, "ClassroomDoor", "cls_door_leaf", doorLeafPos, 180f);

        // ── 3. 黑板（cls_blackboard 一体件，宽 5.12 × 高 1.54，居中贴北墙，与南门同轴）+ 板面文字 ──
        float boardH = 1.4f, boardY = 1.7f;
        float boardBottomY = boardY - boardH / 2f - 0.055f;         // 0.945：与资产粉笔槽底对齐
        float boardWallZ = -(halfD - 0.0825f);                      // -1.3825：贴北墙内皮（-1.465）
        float boardFrontZ = -halfD + 0.165f;                        // -1.30：资产前表面（yaw180 后朝 +Z）
        PlaceCls(room, "cls_blackboard", "ClassroomBoard",
            new Vector3(0f, boardBottomY, boardWallZ), 180f, "ClassroomBoardMat");
        room.AddChild(ChalkLabel("ClassroomBoardTitle", "第七课　荷塘月色",
            new Vector3(0f, boardY + 0.32f, boardFrontZ + 0.01f), 0.0032f,
            new Color(0.93f, 0.95f, 0.90f), 64));
        // P0-07：黑板只留值日生——日期由日历系统说，不在场景里另写一份。
        room.AddChild(ChalkLabel("ClassroomBoardNote", "值日：周晚　李笑",
            new Vector3(1.72f, boardY - 0.26f, boardFrontZ + 0.01f), 0.0022f,
            new Color(0.86f, 0.90f, 0.86f), 40));
        // 粉笔盒 / 板擦：坐在资产粉笔槽顶面（槽底=boardBottomY，槽高 0.05）
        PlaceCls(room, "cls_chalk_box", "ClassroomChalkBox",
            new Vector3(-1.9f, boardBottomY + 0.05f, -halfD + 0.13f), 0f, "ClassroomChalkBoxMat");
        PlaceCls(room, "cls_eraser", "ClassroomEraser",
            new Vector3(1.2f, boardBottomY + 0.05f, -halfD + 0.13f), 0f, "ClassroomEraserMat");

        // ── 4. 投影幕（cls_screen：资产高 1.82，幕顶 2.85 贴吊顶 → 幕底 1.03；北墙东坡、黑板东侧净墙，
        //      不与 2.485 顶的黑板叠放——新吊顶 2.85 放不下「黑板正上方 1.82m 幕」）──
        PlaceCls(room, "cls_screen", "ClassroomScreen",
            new Vector3(4.6f, ceil - 1.82f, -halfD), 0f, "ClassroomScreenMat");

        // ── 5. 讲台（cls_podium，面朝南 +Z 对全班）+ 水杯；教案本走 classroom_props.glb ──
        Vector3 podiumPos = new(0f, 0f, 1.35f - ClassroomAnchorZ);  // local z -0.965 → 世界 z 1.35（占 0.95..1.75）
        PlaceCls(room, "cls_podium", "ClassroomPodium", podiumPos, 180f, "ClassroomPodiumMat");
        AttachPropColliders(room, "ClassroomPodium", "cls_podium", podiumPos, 180f);
        // B5c（2026-12-24）：水杯换 Blender 真模 classroom_pilot_props_s70.glb（讲台面 0.97，杯底随台面）。
        var cupKit = InstantiateKitAsset(TeachAssetDir, room, "classroom_pilot_props_s70",
            "ClassroomPropsKit");
        AdoptKitMesh(cupKit, "ClassroomTeacherCup", room, paper,
            new Vector3(podiumPos.X + 0.18f, 1.03f, podiumPos.Z - 0.08f));
        ReleaseKitRoot(cupKit);

        // ── 6. 24 座课桌椅（12 列 × 2 排面北；S04 资产化：glb 实例取 mesh+共享材质建 MultiMesh）──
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
                Vector3 deskPos = new(dx - ClassroomAnchorX, 0f, dz - ClassroomAnchorZ);
                Vector3 chairPos = new(dx - ClassroomAnchorX, 0f, dz + ClassroomChairOffsetZ - ClassroomAnchorZ);
                deskPositions.Add(deskPos);
                chairPositions.Add(chairPos);

                deskColliderAll.AddRange(PlacedPropBoxes(deskBoxes, deskPos, 0f));
                // 椅子座+靠两个盒并成一个 AABB 单盒：保持每椅一个 ClassroomChairCol_i（灰模口径）。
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
        // 桌 1 draw + 椅 1 draw：两类各一个 MultiMesh。
        seating.AddChild(BuildPropMultiMesh("ClassroomDeskBatch", "cls_desk_student_a",
            "ClassroomDeskStudentMat", deskPositions));
        seating.AddChild(BuildPropMultiMesh("ClassroomChairBatch", "cls_chair_student",
            "ClassroomChairStudentMat", chairPositions));
        VisualMeshBatcher.Batch(seating);

        // ── 7. 柜体：窗下书包柜（南墙西段两窗下）+ 教师储物柜（西墙北段）+ 清扫柜（西墙南段）──
        // 窗下书包柜 6.24×0.89×0.392 背贴南墙内皮（local z 1.465）、面朝北
        Vector3 bookPos = new(-6.0f, 0f, halfD - 0.196f);
        PlaceCls(room, "cls_cabinet_book", "ClassroomWindowCabinet", bookPos, 0f, "ClassroomWindowCabinetMat");
        AttachPropColliders(room, "ClassroomWindowCabinet", "cls_cabinet_book", bookPos, 0f);

        // 教师储物柜 1.64×1.95×0.471：yaw -90 面朝 +X（室内），背贴西墙（留 0.02 墙裙厚）
        Vector3 teacherPos = new(-(halfW - 0.02f - 0.2355f), 0f, -0.415f);
        PlaceCls(room, "cls_cabinet_teacher", "ClassroomTeacherCabinet", teacherPos, -90f, "ClassroomTeacherCabinetMat");
        AttachPropColliders(room, "ClassroomTeacherCabinet", "cls_cabinet_teacher", teacherPos, -90f);

        // 清扫柜 0.66×1.55×0.422：yaw -90 面朝 +X，贴西墙南段
        Vector3 cleanPos = new(-(halfW - 0.02f - 0.211f), 0f, 0.885f);
        PlaceCls(room, "cls_cabinet_clean", "ClassroomCleaningCabinet", cleanPos, -90f, "ClassroomCleaningCabinetMat");
        AttachPropColliders(room, "ClassroomCleaningCabinet", "cls_cabinet_clean", cleanPos, -90f);

        // 扫帚（cls_broom 一体件）：清扫柜南侧贴西墙
        PlaceCls(room, "cls_broom", "ClassroomBroom",
            new Vector3(-(halfW - 0.22f), 0f, halfD - 0.12f), 0f, "ClassroomBroomMat");

        // ── 8. 后墙板报（东墙中段）+ 课程表/荣誉栏（北墙西/东段）+ 挂钟（北墙东段）—— 全部 cls 资产 ──
        // 板报 pivot 在底边中心、正面 +Z；yaw -90 后正面朝 -X（室内），贴东墙内皮（local x 11.57）内 3cm。
        PlaceCls(room, "cls_notice_board", "ClassroomNoticeBoard",
            new Vector3(halfW - 0.03f, 1.52f - 0.73f, 0f), -90f, "ClassroomNoticeBoardMat");
        // Cowork 2D：后墙板报内容（1024²，粉笔/剪纸边框），图像贴在板面前 5cm。
        var boardArt = new MeshInstance3D
        {
            Name = "ClassroomBoardArt",
            Mesh = new QuadMesh { Size = new Vector2(1.10f, 0.72f) },
            Position = new Vector3(halfW - 0.085f, 1.50f, 0f),
            RotationDegrees = new Vector3(0f, -90f, 0f),
            MaterialOverride = GeometryKit.PngAsset("ClassroomBoardPoster",
                "res://assets/art/textures/cls/classroom_board_poster.png",
                Vector3.One, Colors.White),
        };
        room.AddChild(boardArt);
        // 课程表 / 荣誉栏在北墙（正面 +Z 朝教室，yaw 0）：课程表在板报西侧段（x -9.8），荣誉栏在黑板东段（x 9.8）。
        PlaceCls(room, "cls_timetable", "ClassroomTimetable",
            new Vector3(-9.8f, 0.83f, -(halfD - 0.02f)), 0f, "ClassroomTimetableMat");
        room.AddChild(WallLabel("ClassroomTimetableText",
            "课程表\n周一　语文 数学 英语\n周二　数学 语文 科学\n周三　英语 语文 体育\n周四　语文 数学 音乐",
            new Vector3(-9.8f, 1.444f, -(halfD - 0.075f)), 0.0016f, 34, 0f,
            new Color(0.18f, 0.20f, 0.24f)));

        PlaceCls(room, "cls_honor_board", "ClassroomHonorBoard",
            new Vector3(9.8f, 0.946f, -(halfD - 0.02f)), 0f, "ClassroomHonorBoardMat");
        room.AddChild(WallLabel("ClassroomHonorText", "十月学习标兵\n周晚　李笑　赵蕾",
            new Vector3(9.8f, 1.376f, -(halfD - 0.075f)), 0.0017f, 34, 0f,
            new Color(0.32f, 0.20f, 0.16f)));

        // 挂钟：pivot 在盘底，yaw 0 盘面朝 +Z（北墙东段、投影幕与荣誉栏之间）。
        PlaceCls(room, "cls_clock", "ClassroomClock",
            new Vector3(7.5f, 2.0f, -(halfD - 0.03f)), 0f, "ClassroomClockMat");

        // ── 9. 生活层：偶发杂物（作业本/书包/雨伞/粉笔灰）──
        // 桌面高 0.76：作业本/书包底 0.76 放桌面（第 2/3/4 列第 1/2 排桌上；书包第 1 列第 2 排）。
        PlaceCls(room, "cls_notebook", "ClassroomNotebookA",
            new Vector3(13.035f - ClassroomAnchorX, 0.76f, 1.23f - ClassroomAnchorZ), 8f, "ClassroomNotebookMat");
        PlaceCls(room, "cls_notebook", "ClassroomNotebookB",
            new Vector3(14.57f - ClassroomAnchorX, 0.76f, 2.53f - ClassroomAnchorZ), -6f, "ClassroomNotebookMat");
        PlaceCls(room, "cls_notebook", "ClassroomNotebookC",
            new Vector3(16.03f - ClassroomAnchorX, 0.76f, 1.23f - ClassroomAnchorZ), 12f, "ClassroomNotebookMat");
        PlaceCls(room, "cls_schoolbag", "ClassroomSchoolbag",
            new Vector3(11.547f - ClassroomAnchorX, 0.76f, 2.53f - ClassroomAnchorZ), -18f, "ClassroomSchoolbagMat");
        // B5c（2026-12-24）：雨伞杆换同套件真模（倾斜 Rotation 保留）——靠门厅东侧隔墙北角。
        var shaftKit = InstantiateKitAsset(TeachAssetDir, room, "classroom_pilot_props_s70",
            "ClassroomPropsKit");
        MeshInstance3D? umbrella = AdoptKitMesh(shaftKit, "ClassroomUmbrellaShaft", room,
            GeometryKit.Solid("ClassroomUmbrella", new Color(0.30f, 0.18f, 0.20f)),
            new Vector3(1.45f, 0.46f, 0.28f));
        if (umbrella != null)
            umbrella.Rotation = new Vector3(0.12f, 0f, 0.10f);
        ReleaseKitRoot(shaftKit);

        // ── 10. 灯：2 盏教室吊灯（cls_lamp_pendant，吊顶 2.85 下挂）+ 1 盏门厅壁灯（都进 DayNightLighting 教学楼组）──
        float pendantBaseY = ceil - 1.305f; // 资产匀光板底→吊顶 2.85（资产高 1.305 顶贴吊顶）
        AddClassroomPendant(room, "教学楼_教室灯_00", new Vector3(-6.385f, pendantBaseY, 0f));
        AddClassroomPendant(room, "教学楼_教室灯_01", new Vector3(6.385f, pendantBaseY, 0f));
        // 门厅壁灯：挂门厅北隔墙南面（world z = 2.68 + 0.28 = 2.96），yaw -90 → 灯面朝 +Z（门厅内）。
        AddClassroomWallLamp(room, "教学楼_门厅灯_02",
            new Vector3(0f, 2.36f, hallZ0 + CampusLayout.TeachHallWallThickness + 0.08f), -90f);

        // 10b. 白天补光：薄壳两跨南窗 + 2.85 低吊顶，正午直射光只落窗下柜；两盏无阴影弱光当「室内天光」，
        //      白天满档、入夜归零（名字不含"教学楼"→ 不进 DayNight 走廊灯收集，自己按时钟走）。
        var dayFill = new ClassroomDayFill { Name = "ClassroomDayFill" };
        room.AddChild(dayFill);
        var fills = new Light3D[2];
        for (int i = 0; i < 2; i++)
        {
            var fill = new OmniLight3D
            {
                Name = "ClassroomDayFill_" + i,
                Position = i == 0 ? new Vector3(-6.385f, 2.3f, -0.2f) : new Vector3(6.385f, 2.3f, -0.2f),
                OmniRange = 11f,
                LightEnergy = 0f,
                LightColor = new Color(1f, 0.92f, 0.82f),
                ShadowEnabled = false,
            };
            room.AddChild(fill);
            fills[i] = fill;
        }
        dayFill.Bind(fills);

        // ── 11. 教室语义区（AreaVolume / TeachingBuildingClassroom / floor 0）──
        // P2-3：整层 1F 净空单盒（23.14×2.85×2.93，体积 ≈192.6 → Priority≈5192）；与 1F 门厅（净 2.0×2.85×0.9，
        // 体积 5.13 → ≈194931）和 1F 走廊脊线（2.4×2.85×1.83，体积 12.5 → ≈79904）在 XZ 重叠处按
        // AreaStack「Priority 最大者胜」让小体积门厅/走廊胜出（同旧「大盒 ⊃ 小盒」口径，不删不缩教室体积）。
        var area = new Area3D { Name = "Area_Teach1F_Classroom", Position = new Vector3(0f, ceil * 0.5f, 0f) };
        area.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(roomW, ceil, roomD) },
        });
        var volume = new World.AreaVolume { Name = "Teach1F_ClassroomVolume" };
        area.AddChild(volume);
        volume.Configure(AreaKind.TeachingBuildingClassroom, 0, "教学楼");
        room.AddChild(area);

        // ── 12. 教室门锚点（交互/任务距离都读 SpawnAnchors，不硬编码坐标）──
        // ClassroomDoorKey = 新内门内侧（北隔墙北面外 2cm，world (21.68, 0, 2.66)）。
        var doorAnchor = new Node3D
        {
            Name = "ClassroomDoorInner",
            Position = new Vector3(0f, 0f, CampusLayout.TeachClassroomDoorInner.Z - ClassroomAnchorZ),
        };
        room.AddChild(doorAnchor);
        SpawnAnchors.Register(SpawnAnchors.ClassroomDoorKey, doorAnchor);

        BuiltCount += 50; // S04 重算 55 − 隔墙视觉 5；碰撞盒仍在位（逐值不动）
    }

    /// <summary>室内隔墙/内衬：只建同尺寸静态碰撞（名字加 _Body 后缀防重名）。
    /// S10：视觉由 teach_partition.glb 承担；P2-3 起门厅隔墙与壳内衬碰撞按新房间尺寸由本函数建。</summary>
    private static void AddRoomWall(Node3D room, string name, Vector3 size, Vector3 pos)
    {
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
        // S23：cls kit 的 glb 已 --no-tex，贴图不再随件内嵌。带图集的 kit/灯罩材质统一挂
        // 运行期共享图集（25 件共用同一张 2K，UV 本来就落在这张图上）；匀光板补回暖白自发光；
        // 清玻（BLEND，无贴图）走原克隆口径不掉透明度。
        if (src.AlbedoTexture == null && src.Transparency == BaseMaterial3D.TransparencyEnum.Disabled)
        {
            if (src.EmissionEnabled || src.ResourceName == "cls_lamp_glow")
                return ClsLampGlowMaterial();
            if (src.ResourceName is "cls_kit" or "cls_lamp_shade")
                return ClsAtlasMaterial();
        }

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

    /// <summary>S23：cls kit 共享图集材质（cls_trim/orm/normal 一套 2048²，AUD-541 认 SolidCache 身份）。</summary>
    private static StandardMaterial3D ClsAtlasMaterial()
    {
        return GeometryKit.AtlasAsset("ClassroomClsAtlas",
            ClassroomTextureDir + "cls_trim.png",
            ClassroomTextureDir + "cls_orm.png",
            ClassroomTextureDir + "cls_normal.png");
    }

    /// <summary>S23：吊灯匀光板共享材质（贴图去掉后按 Blender 口径补回暖白自发光）。</summary>
    private static StandardMaterial3D ClsLampGlowMaterial()
    {
        StandardMaterial3D mat = GeometryKit.Solid("ClassroomClsLampGlow",
            new Color(1f, 0.86f, 0.72f));
        mat.EmissionEnabled = true;
        mat.Emission = new Color(1f, 0.86f, 0.72f);
        mat.EmissionEnergyMultiplier = 1f;
        mat.Roughness = 0.62f;
        mat.Metallic = 0f;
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

    /// <summary>把资产局部碰撞盒按 pivot/偏航摆到父节点局部（中心随 yaw 旋转，rotY 叠加；尺寸不变）。</summary>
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

    /// <summary>把一组已摆到父节点局部的碰撞盒并成一个轴对齐大盒（用于椅座+靠背这类多盒道具保持单节点计数）。</summary>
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

    /// <summary>门厅壁灯：挂门厅北隔墙南面、内门门楣上方，白天 0、夜间由 DayNight 点亮；
    /// <paramref name="yawDeg"/> 把灯面（资产 +X）转向门厅（-90 → +Z 朝南）。</summary>
    private static void AddClassroomWallLamp(Node3D room, string name, Vector3 pos, float yawDeg = 0f)
    {
        var lamp = new Node3D { Name = name, Position = pos, RotationDegrees = new Vector3(0f, yawDeg, 0f) };
        room.AddChild(lamp);
        Material shell = GeometryKit.Solid("ClassroomLampShell", new Color(0.30f, 0.32f, 0.32f));
        Material glow = GeometryKit.Solid("ClassroomLampGlow", new Color(0.92f, 0.90f, 0.82f));

        // S38：灯体 + 发光片两个代码盒 → classroom_wall_trim.glb（2 mesh / 0 collider，
        // 局部坐标已烘焙）。节点名 Body/Glow 保留；`Light` 仍由下面代码挂，
        // DayNightLighting 只按「名含教学楼的灯根 → 精确子名 Light 的 Light3D」收集。
        var trim = InstantiateSiteAsset(SiteAssetDir, "classroom_wall_trim", lamp,
            "Vis_ClassroomWallTrim", Vector3.Zero);
        if (trim != null)
        {
            OverrideSiteAssetMaterial(trim, "Body", shell);
            OverrideSiteAssetMaterial(trim, "Glow", glow);
        }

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
/// 薄壳教室只有两扇南窗，Godot Forward+ 没有室内反弹光，没有这层补光时桌椅/黑板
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
