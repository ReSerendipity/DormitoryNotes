#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""B0 全量视觉代码几何审计（报告模式 / 新基线）。

背景
----
旧护栏 ``art/tools/check_no_code_geom.py`` 只统计 ``GeometryKit.Box(``（基线 44：
CampusSpike.cs 43 + PlayerAvatar.cs 1），会漏掉：
  - GeometryKit.Cylinder( / GeometryKit.Sphere(
  - 直接 ``new BoxMesh / CylinderMesh / SphereMesh / CapsuleMesh / TorusMesh /
    QuadMesh / PlaneMesh / ArrayMesh``（含 ``new SurfaceTool()`` 提交出的网格）
  - ``Mesh = UnitSphere`` 缩放实例（湖石/草叶）
  - 合批器与运行期网格重建

本脚本扫描 ``src/**/*.cs`` 全部代码几何构造点，并**按 B0 分类表**归入：
  - ``visible_model``      可见低质模型（后续 B1–B5 迁移对象）
  - ``collision_aux``      碰撞/语义辅助（GeometryKit.StaticBox；不算缺陷）
  - ``intentional_effect`` 有意特效/贴花面片（逐项说明）
  - ``fallback``           降级/兜底/遗留路径（标注主路径是否可达）
  - ``audit_locked``       被审计锁定为代码几何的项（改前必须先改断言）
  - ``excluded_infra``     排除：GeometryKit 工厂定义 / VisualMeshBatcher /
                           UnitSphere 字段声明 / 零三角占位

统计口径
--------
- **构造点（site）** = 源码里的一个构造调用点（正则命中一次算 1 个），与旧护栏
  "按文件计 GeometryKit.Box( 命中数"同口径，可手工 grep 复核。
- **runtime_instances** = 该构造点在主路径上展开出的实例数（仅静态可判定的才填，
  循环/条件注明；不等于 site 数）。
- 注释里的调用不计（扫描前剥离 // 与 /* */，字符串内容剥离后做花括号/方法解析）。
- ``GeometryKit.StaticBox(`` 单列为 collision_aux，**不计入代码几何总数**。
- ``BoxShape3D`` / ``CapsuleShape3D`` 等 Shape3D 碰撞、``Label3D``、``GPUParticles3D``
  不是视觉网格构造，不进入构造点表（雾粒子使用 ``PlaneMesh`` 作 DrawPass1，
  只计那个 PlaneMesh 构造点并归 intentional_effect）。

用法
----
    python art\\tools\\audit_code_geometry.py                  # 报告模式（恒 exit 0，不阻断 CI）
    python art\\tools\\audit_code_geometry.py --list           # 逐条明细（文件:行 分类 方法 目标）
    python art\\tools\\audit_code_geometry.py --json <path>     # 写全量 JSON（默认 B0-visual-geometry-baseline.json）
    python art\\tools\\audit_code_geometry.py --update-baseline # 重写新基线 code_geometry_baseline_v2.json
    python art\\tools\\audit_code_geometry.py --check          # 护栏模式：四类内容构造点超新基线/未分类/锚点失配 → 非 0 退出

旧脚本 ``check_no_code_geom.py`` 与其 ``code_geom_baseline.json`` 保持不变，
CI / tools/verify.ps1 仍只调用旧脚本；本脚本默认报告模式，不破坏既有门禁。
"""

from __future__ import annotations

import argparse
import bisect
import json
import re
import sys
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "src"
BASELINE_V2 = ROOT / "art" / "tools" / "code_geometry_baseline_v2.json"
REPORT_JSON = ROOT / "reports" / "blender-migration" / "B0-visual-geometry-baseline.json"

SKIP_DIRS = {"bin", "obj"}

# (kind, regex, 说明)
PATTERNS: list[tuple[str, re.Pattern[str], str]] = [
    ("gk.box", re.compile(r"GeometryKit\.Box\("), "GeometryKit.Box("),
    ("gk.cylinder", re.compile(r"GeometryKit\.Cylinder\("), "GeometryKit.Cylinder("),
    ("gk.sphere", re.compile(r"GeometryKit\.Sphere\("), "GeometryKit.Sphere("),
    ("gk.staticbox", re.compile(r"GeometryKit\.StaticBox\("), "GeometryKit.StaticBox("),
    ("new.boxmesh", re.compile(r"new\s+BoxMesh\b"), "new BoxMesh"),
    ("new.cylindermesh", re.compile(r"new\s+CylinderMesh\b"), "new CylinderMesh"),
    ("new.spheremesh", re.compile(r"new\s+SphereMesh\b"), "new SphereMesh"),
    ("new.capsulemesh", re.compile(r"new\s+CapsuleMesh\b"), "new CapsuleMesh"),
    ("new.torusmesh", re.compile(r"new\s+TorusMesh\b"), "new TorusMesh"),
    ("new.quadmesh", re.compile(r"new\s+QuadMesh\b"), "new QuadMesh"),
    ("new.planemesh", re.compile(r"new\s+PlaneMesh\b"), "new PlaneMesh"),
    ("new.arraymesh", re.compile(r"new\s+ArrayMesh\b"), "new ArrayMesh"),
    ("new.surfacetool", re.compile(r"new\s+SurfaceTool\s*\("), "new SurfaceTool()"),
    ("unitsphere.instance", re.compile(r"\bMesh\s*=\s*UnitSphere\b"), "Mesh = UnitSphere（缩放实例）"),
    ("unitsphere.decl", re.compile(r"\bUnitSphere\s*=\s*new\s*\("), "UnitSphere 共享基元声明"),
]

CATEGORY_LABELS = {
    "visible_model": "可见低质模型（B1–B5 迁移对象）",
    "collision_aux": "碰撞/语义辅助（不算缺陷）",
    "intentional_effect": "有意特效/贴花面片（保留）",
    "fallback": "降级/兜底/遗留路径",
    "audit_locked": "被审计锁定为代码几何（先改断言再迁）",
    "excluded_infra": "排除：工厂定义/合批器/占位",
}
CONTENT_CATEGORIES = ["audit_locked", "visible_model", "intentional_effect", "fallback"]
ALL_CATEGORIES = CONTENT_CATEGORIES + ["collision_aux", "excluded_infra"]

# ---------------------------------------------------------------------------
# B0 分类表（2026-12-22 冻结，按 file + line + must 锚定；行号漂移会报 stale）
# B1（2026-12-22）宿舍垂直切片更新：DormitoryBuilding 外壳 / DormitoryBuilding_RoofTrim /
# Dorm2F_Slab_N/S/W/E / Step_1..11 / StairRampVis / Dorm1F_Floor / Teach1F_Floor 已迁 Blender 真模
# GLB（dorm_shell_real_s57、dorm_floor_stairs_real_s57），对应 5 个构造点锚点删除（新基线只降不升）；
# 6915/6946 两处 BuildingWithDoor 代码分支保留给教学楼二/三，改归 B2 visible_model。
# B2（2026-12-23）教学楼二/三真模 + 剩余立面收口：删 12 个已迁移构造点锚点——
#   DrainPipe L/R（换 facade_drainpipes_s59）、TeachingBuilding2/3 Pillar_*（换 teach_tb23_real_s58）、
#   AddWindowBatch 食堂旧窗模板（换 cant_window_real_s59）、Vis_Hydrant_*/Body|Cap（换 hydrant_real_s59）、
#   Vis_WingGlassPane L/R/Vis_WingSideGlass/Vis_TeachLinkGlass（换 teach_wing_glass_s59）、
#   TeachingBuilding2/3 外壳 SurfaceTool 与 _RoofTrim（BuildingWithDoor 两分支删除，改传 visualShellMesh）；
#   其余 src/CampusSpike.cs 锚点按 B2 后行号重锚（行号漂移，语义/分类/批号不变）。
#   仍保留：WGlowT_W0..8（WGlow=25 锁定）、WGlowT_0..13/WGlowD_0..1/DuskPane_*（audit_locked）、
#   Canteen_RoofTrim（audit_locked，B5）、TeachingBuilding 零三角占位（excluded_infra）。
#   category / target / batch / locks / runtime / note
#   must = 该行（或对象初始化器 ±6 行）必须出现的锚文本
# B3b（2026-12-23）早餐窗口真模：删除 BuildErrandSources 中 6 个构造点锚点（8 个可见
#   BoxMesh：FrameMesh/Counter/SvcWin_Open_A/SvcWin_Jamb_A_L/R/SvcWin_Menu_Board/
#   SvcWin_Menu_Paper1/2，换 errand_breakfast_window_s60.glb）；CampusSpike 其后锚点整体
#   上移 17 行并重锚。保留其余 HelpSource / 活动点 / 被褥 / 旗杆等 B4/B5 站点。
# B3c（2026-12-23）取物立柱与活动点立柱真模：删除 BuildOneHelpSource 的 3 个构造点
#   （PostMesh/Cab_Skirt/Cab_Cap，各×5，换 help_source_kit_s61.glb）与 BuildRecreationSpots
#   的 1 个构造点（SpotPost/PostMesh BoxMesh ×4，换 rec_spot_post_s61.glb）；共删 19 个
#   可见 BoxMesh 实例。CampusSpike 其后锚点按 B3c 后行号重锚。
#   category / target / batch / locks / runtime / note
# B4a（2026-12-23）操场跑道/草皮真模：删除 BuildPlayground 的 6 个构造点锚点——
#   Track_North/South/West/East（4 直段）、Field、TrackArc_（12 弧段，单构造点循环），
#   换 playground_track_s63.glb；保留 TrackArcP_ 12 旋转组（C# 仍建）与 AUD-617
#   前缀计数。CampusSpike 其后锚点按 B4a 后行号重锚。
# B3d（2026-12-23）被褥卷/麻绳箍 + 旗杆 + 电池真模：删除 6 个构造点锚点——
#   BuildFlagpole 的 Pole（audit_locked，AUD-526/P1a 断言同步改为 ArrayMesh+等价包络）、
#   FlagBall、FlagRope（换 flagpole_real_s62.glb）；BuildDormSuppliesStation 的
#   DormSupplies_Bundle_*（CylinderMesh ×5）与 _Rope_*（TorusMesh ×10，换
#   dorm_supplies_bundles_s62.glb）；BuildSceneContent 电池 Body_Mesh（CylinderMesh ×4，
#   换 battery_real_s62.glb）。共删 22 个可见基元；CampusSpike 其后锚点整体 +4 行重锚。
# B4b（2026-12-23）广场三层圆盘真模：删除 BuildPlazaTerrazzo 的 3 个构造点锚点——
#   PlazaApron / PlazaRing / PlazaTerrazzoInner（GeometryKit.Cylinder ×3），换
#   plaza_terrazzo_s64.glb；AUD-611~613 同步改为 ArrayMesh + 等价 AABB（直径×高度/
#   顶面标高）判据，AUD-614 零碰撞保留。CampusSpike 其后锚点整体 +15 行重锚（ kit 块 +16 行、删除未用常量 r −1 行）。
#   category / target / batch / locks / runtime / note
# B4c（2026-12-24）湖面/汀步石/芦苇真模：删除 BuildLake 的 3 个构造点锚点——
#   WaterSurface（audit_locked，AUD-730/732 断言同步改为 ArrayMesh + AABB 等价
#   直径 28×高 0.1×世界顶面 0.35，P1a 水面 UV 漂移/tint 读 MaterialOverride 不变）、
#   Reed_（18 根循环构造点）、Lake/Rock_0..2（UnitSphere 经 SpherePart，换
#   lake_real_s65.glb）；同时删除已无引用的 SpherePart 辅助方法（UnitSphere 字段仍供
#   围墙壁草 Blade_* 使用，excluded_infra 锚点保留）。CampusSpike 其后锚点整体 -3 行重锚。
# B4d（2026-12-24）南门柱/名碑/灯头真模：删除 BuildCampus 的 2 条构造点锚点——
#   SouthGate_PostL_Lamp（GeometryKit.Box，换 south_gate_real_s66.glb 共用灯头）与
#   Pillar（原 BoxMesh 视觉 + StaticBox 碰撞；现在只保留 StaticBox 碰撞与 BuiltCount+=2，
#   同名 SouthGate_PostL_Collider / SouthGate_NamePylon_Collider 不变）。AUD-431 只查
#   节点存在性，断言未改；CampusSpike 其后 39 条锚点按 B4d 后行号重锚。
# B5d（2026-12-24）死代码兜底清理：删除 7 条锚点——CrowdStudent/Simple 三件套、
#   NamedStudent/Student 三件套、Building() !visualFromAsset 本体盒；删除
#   PlayerAvatar 的 CuffL/CuffR/Limb/Box/Sphere（程序化替身）与 AddPantsStripe
#   （运行期 ArrayMesh 重建）、UniformVariants.Rebuild。保留 PlayerAvatar/BlobShadow
#   （intentional_effect）。其后锚点按 B5d 后行号重锚；旧护栏 GeometryKit.Box( 命中 8 -> 7。
# B5e（2026-12-24）两翼亮窗真模：删除 WGlowT_W0..W8（new BoxMesh ×9）错点，
#   换 wing_glow_pane_s71.glb 的共享 WGlowTPane 原型；节点名/父级/WGlow=25 计数/
#   DayNightLighting 按名收集/VisualMeshBatcher 跳过规则均不变。其后 CampusSpike 锚点 +18 重锚。
# B5b（2026-12-24）南缘与土带盖片真模：删除 3 条锚点——SouthEdgeShelf（×2）、
#   SouthEdgeBerm（×2）、Outside_<S|N|W|E>_Mesh（×4），换 south_edge_real_s69.glb；
#   碰撞 StaticBody3D Outside_X + BoxShape3D 保留（AUD-607）。
# B5c（2026-12-24）教室小件真模：删除 2 条锚点——ClassroomTeacherCup、
#   ClassroomUmbrellaShaft，换 classroom_pilot_props_s70.glb；ClassroomBoardArt
#   （intentional_effect）锚点随插入块 +4。其后 CampusSpike 锚点整体 +36 重锚。
# B5a（2026-12-24）室外环带可见件真模：删除 10 条锚点——Tread_S/N/W/E（4）、
#   Apron_S/N/W/E（4）、Weed_*/Blade_*（UnitSphere ×360，换 outside_ring_real_s68.glb
#   的 BladeProto）、Pebble_0..59（GeometryKit.Box ×60，换同套件 PebbleProto）；
#   同时删除已无引用的 UnitSphere 字段声明（excluded_infra -1）。其余 CampusSpike 锚点
#   按 B5a 后行号重锚（插入块后 +7、删字段后 +5）。旧护栏 GeometryKit.Box( 命中 20 -> 12
#   （CampusSpike 19 -> 11 + PlayerAvatar 1）。
# B4e（2026-12-24）铺地/地坪/前庭垫层真模：删除 7 条锚点——Path_TB2 / Path_TB3
#   （GeometryKit.Box ×2）、ParkingLot/Surface（GeometryKit.Box）、ParkingPad 的
#   Slab 视觉盒（GeometryKit.Box，Slab 现仅保留同名 StaticBox 与 BuiltCount+=2）、
#   Vis_GateApronRoad / Vis_GateOuterGround（GeometryKit.Box ×2）、
#   Vis_ForecourtSeamUnderlay（原 PlaneMesh intentional_effect，改 paving_real_s67.glb
#   内单面 2 三角薄片，保留共享 ForecourtSeamUnderlay 材质与零碰撞、不投影），
#   全部换 paving_real_s67.glb。CampusSpike 其后 32 条锚点按 B4e 后行号重锚；
#   旧护栏 GeometryKit.Box( 命中 26 -> 20（CampusSpike 25 -> 19 + PlayerAvatar 1）。
# B6（2026-12-24）遗留 audit_locked 收口：删除 5 条锚点——WGlowD_0/WGlowD_1（×2）、
#   WGlowT_0..13（主楼 14 片）、DuskPane_<i>（黄昏 5 片）、Canteen_RoofTrim；
#   前四组换 facade_residual_s72.glb 的 GlowPaneTeach/GlowPaneDorm 真模
#   （ArrayMesh；AUD-412 先升级为「ArrayMesh + 共享发光材质 + 等价包络」更严判据，
#   再迁几何；DayNightLighting 按名收集、VisualMeshBatcher 跳过 WGlow* 均不变），
#   Canteen_RoofTrim 换同套件 Canteen_RoofTrim（AUD-430 自 B1 起已读 AABB，无需改锁）。
#   SouthGate_BeamMesh（不可见贴图载体）与 7 处 intentional_effect 固化为最终保留清单。
#   CampusSpike 其后 3 条锚点（SurfaceTool / WallPoster203 / Lamp_Pool）按 B6 后行号重锚；
#   旧护栏 GeometryKit.Box( 命中 6 -> 1（仅剩 SouthGate_BeamMesh）。
# V4b（2026-12-25）夜景窗光 Spill 分档：AttachWindowSpill 改为按节点序号分 3 档，
#   新增 SpillTierFor 辅助方法（纯灯光参数分级，不新增几何/网格）；CampusSpike 其后
#   3 条锚点（SurfaceTool / WallPoster203 / Lamp_Pool）整体 +24 行重锚，分类/语义不变。
# ---------------------------------------------------------------------------
SITES: list[dict] = []


def S(file: str, line: int, must: str, category: str, target: str, batch: str = "-",
      locks: list[str] | None = None, runtime: int | None = None, note: str = "") -> None:
    SITES.append({
        "file": file,
        "line": line,
        "must": must,
        "category": category,
        "target": target,
        "batch": batch,
        "locks": locks or [],
        "runtime_instances": runtime,
        "note": note,
    })


CS = "src/CampusSpike.cs"
PA = "src/PlayerAvatar.cs"
CP = "src/World/ClassroomPilot.cs"
DS = "src/Pressure/DelusionSystem.cs"
UV = "src/NPC/UniformVariants.cs"
VB = "src/VisualMeshBatcher.cs"
GK = "src/GeometryKit.cs"

# ===== src/CampusSpike.cs =====
# —— 校门 / 场地 / 室外环 / 操场 / 停车场 / 湖 ——
S(CS, 887, "SouthGate_BeamMesh", "audit_locked", "SouthGate_BeamMesh", "B6 冻结",
  ["AUD-402/552 GateConcrete 贴图使用账", "AUD-431 只查 SouthGate_Beam 节点（Node3D，另建）"], 1,
  "Visible=false 不可见梁体：仅承载 GateConcrete CC0 贴图使用账（AUD-402/552），无可见网格。"
  "B6 评估：全树唯一 GateConcrete 使用者，删除即红 AUD-402/552；无等效可见网格可接替，"
  "资产化不可见件零视觉收益，故固化保留。")
# B3d（2026-12-23）删除 6 条构造点锚点：Pole（audit_locked，先改锁 AUD-526/P1a→ArrayMesh+等价包络）、
# FlagBall、FlagRope、DormSupplies_Bundle_*（×5）、_Rope_*（×10）、Battery_*/Body_Mesh（×4）；
# 对应代码已改 Blender 真模 kit（flagpole_real_s62 / dorm_supplies_bundles_s62 / battery_real_s62）。
S(CS, 2650, "PlaneMesh", "intentional_effect", "ExtFog_Ground_Playground/DrawPass1", "保留",
  ["P1a 4162-4177 钉 PlaneMesh FaceY/材质参数"], 1,
  "GPUParticles3D DrawPass1 贴地雾粒子面片（非 MeshInstance3D）；有意特效，保留。")
# B6（2026-12-24）删除 WGlowD_0/WGlowD_1 两条锚点：换 facade_residual_s72.glb 的
#   GlowPaneDorm 真模（ArrayMesh）；AUD-412 先升级（共享 WindowGlowDorm 材质 + 等价包络）。
# B3a（2026-12-23）室内门卫真模化：BuildIndoorGuard 的 CapsuleMesh(Body)/SphereMesh(Head)/
# CylinderMesh(Cap)/BoxMesh(Nightstick) 四个构造点删除（6 名门卫换 npc_lod_v1 真模 +
# NpcGuardVisual 共享 ShaderMaterial 制服 + npc_guard_cap_s60 / npc_guard_baton_s60 小件），
# 旧锚点 5897/5902/5908/5914 删除；其后 src/CampusSpike.cs 锚点整体上移 11 行（行号漂移，语义不变）。
# B6（2026-12-24）删除 WGlowT_0..13 / DuskPane_<i> / Canteen_RoofTrim 三条锚点：
#   亮窗换 facade_residual_s72.glb 的 GlowPaneTeach（AUD-412 先升级），
#   屋面板换同套件 Canteen_RoofTrim（AUD-430 已 AABB 化，无需改锁）。
S(CS, 7187, "SurfaceTool", "excluded_infra", "TeachingBuilding（零三角占位 MeshInstance）", "-", [], 1,
  "BuildingWithDoor(visualFromAsset=true) 分支：SurfaceTool 空提交出零三角网格，仅供按名/AUD-706/AUD-541 命中；B2a（2026-12-23）TB2/3 改传 visualShellMesh 后，非资产 SurfaceTool 可见壳分支已删除；此 else 只剩零三角占位兜底（主楼 visualFromAsset=true 与资产缺失告警），非可见几何。")
S(CS, 8334, "QuadMesh", "intentional_effect", "WallPoster203", "保留", [], 1,
  "203 北墙旧校园海报贴片（QuadMesh 0.62×0.82 + PngAsset 双面共享材质）；有意贴花面片，保留。")
S(CS, 8743, "QuadMesh", "intentional_effect", "Lamp_<NN>_Pool", "保留",
  ["DayNightLighting.cs:218-241 按 *_Pool 结尾收集并写 pool_strength"], 19,
  "路灯地面光斑水平面片（5×5 QuadMesh + 加色 shader，白天 Visible=false）；21 盏灯中 2 盏坏灯不建 → 19 片；有意特效，保留。")

# ===== src/PlayerAvatar.cs =====
S(PA, 930, "PlaneMesh", "intentional_effect", "PlayerAvatar/BlobShadow", "保留", [], 1,
  "角色脚下椭圆软阴影贴片（PlaneMesh 1.14×0.68 + 64² 程序化 alpha 贴图）；主路径 TryLoadCharacterModel 保留调用，有意贴花，保留。")

# ===== src/World/ClassroomPilot.cs =====
S(CP, 294, "QuadMesh", "intentional_effect", "ClassroomBoardArt", "保留", [], 1,
  "教室后墙板报贴图面片（QuadMesh 1.10×0.72 + ClassroomBoardPoster 共享 PngAsset）；有意贴花，保留。")
# ===== src/Pressure/DelusionSystem.cs =====
S(DS, 305, "CapsuleMesh", "intentional_effect", "DelusionFigure", "保留", [], None,
  "臆想黑影：运行时临时 CapsuleMesh（纯黑、挂 Area3D 凝视判定、DelusionFade 生命周期自动销毁）；有意特效，保留。")
S(DS, 358, "QuadMesh", "intentional_effect", "DelusionDoor", "保留", [], None,
  "臆想假门：贴墙射线命中点的 QuadMesh 深色门洞片 + Area3D 触摸判定；临时淡出；有意特效，保留。")

# ===== src/NPC/UniformVariants.cs =====

# ===== src/VisualMeshBatcher.cs =====
S(VB, 190, "ArrayMesh", "excluded_infra", "VisualMeshBatcher.MergeIntoGroupSpace", "-", [], None,
  "合批器：把现有 PrimitiveMesh 顶点烘成一张 ArrayMesh 以减 draw call；不是内容几何，按规则排除。")

# ===== src/GeometryKit.cs =====
S(GK, 757, "BoxMesh", "excluded_infra", "GeometryKit.Box 工厂定义", "-", [], None,
  "GeometryKit 工厂定义本身（被调用方按调用点计数），排除。")
S(GK, 764, "CylinderMesh", "excluded_infra", "GeometryKit.Cylinder 工厂定义", "-", [], None,
  "GeometryKit 工厂定义本身，排除。")
S(GK, 771, "SphereMesh", "excluded_infra", "GeometryKit.Sphere 工厂定义", "-", [], None,
  "GeometryKit 工厂定义本身，排除。")


# ---------------------------------------------------------------------------
# 扫描与 C# 方法解析
# ---------------------------------------------------------------------------
def strip_code_noise(text: str) -> str:
    """把注释与字符串/字符字面量内容替换为空格（保留换行与长度），供正则/花括号解析。"""
    out = list(text)
    n = len(text)

    def blank(a: int, b: int) -> None:
        for k in range(a, min(b, n)):
            if out[k] != "\n":
                out[k] = " "

    def skip_plain_string(j: int) -> int:
        """j 指向开引号；返回闭合引号之后。"""
        j += 1
        while j < n:
            if text[j] == "\\":
                j += 2
                continue
            if text[j] == '"':
                return j + 1
            if text[j] == "\n":
                return j
            j += 1
        return n

    def skip_interp_string(j: int, verbatim: bool) -> int:
        """j 指向开引号；处理 {expr} 插值（其中可含嵌套字符串/花括号）。"""
        j += 1
        brace = 0
        while j < n:
            c = text[j]
            if brace == 0:
                if not verbatim and c == "\\":
                    j += 2
                    continue
                if c == '"':
                    if verbatim and j + 1 < n and text[j + 1] == '"':
                        j += 2
                        continue
                    return j + 1
                if c == "{":
                    if j + 1 < n and text[j + 1] == "{":
                        j += 2
                        continue
                    brace = 1
                    j += 1
                    continue
                if c == "}" and j + 1 < n and text[j + 1] == "}":
                    j += 2
                    continue
                if c == "\n" and not verbatim:
                    return j
                j += 1
            else:
                if c == '"':
                    j = skip_plain_string(j)
                    continue
                if c == "{":
                    brace += 1
                elif c == "}":
                    brace -= 1
                j += 1
        return n

    i = 0
    while i < n:
        c = text[i]
        nxt = text[i + 1] if i + 1 < n else ""
        if c == "/" and nxt == "/":
            j = text.find("\n", i)
            if j < 0:
                j = n
            blank(i, j)
            i = j
            continue
        if c == "/" and nxt == "*":
            j = text.find("*/", i + 2)
            j = n if j < 0 else j + 2
            blank(i, j)
            i = j
            continue
        # 插值字符串 $"..."/$@"..."/@$"..."
        if c == "$" and nxt == '"':
            j = skip_interp_string(i + 1, False)
            blank(i, j)
            i = j
            continue
        if c == "$" and nxt == "@" and i + 2 < n and text[i + 2] == '"':
            j = skip_interp_string(i + 2, True)
            blank(i, j)
            i = j
            continue
        if c == "@" and nxt == "$" and i + 2 < n and text[i + 2] == '"':
            j = skip_interp_string(i + 2, True)
            blank(i, j)
            i = j
            continue
        if c == "@" and nxt == '"':
            j = i + 2
            while j < n:
                if text[j] == '"':
                    if j + 1 < n and text[j + 1] == '"':
                        j += 2
                        continue
                    j += 1
                    break
                j += 1
            blank(i, j)
            i = j
            continue
        if c == '"':
            j = skip_plain_string(i)
            blank(i, j)
            i = j
            continue
        if c == "'":
            j = i + 1
            while j < n:
                if text[j] == "\\":
                    j += 2
                    continue
                if text[j] == "'":
                    j += 1
                    break
                if text[j] == "\n":
                    break
                j += 1
            blank(i, j)
            i = j
            continue
        i += 1
    return "".join(out)


NOT_METHOD_NAMES = {
    "if", "for", "foreach", "while", "switch", "catch", "using", "lock", "fixed",
    "checked", "unchecked", "else", "do", "try", "finally", "new", "return", "when",
    "nameof", "typeof", "sizeof", "stackalloc", "default", "throw", "await", "yield",
}


def resolve_methods(code: str) -> list[tuple[int, int, str, int]]:
    """从去噪码解析方法/局部函数范围：返回 (start_line, end_line, name, open_depth)。"""
    newlines = [i for i, ch in enumerate(code) if ch == "\n"]

    def line_of(pos: int) -> int:
        return bisect.bisect_left(newlines, pos) + 1

    methods: list[tuple[int, int, str, int]] = []
    scopes: list[dict] = []
    depth = 0
    n = len(code)
    i = 0
    while i < n:
        ch = code[i]
        if ch == "{":
            j = i - 1
            while j >= 0 and code[j] in " \t\r\n":
                j -= 1
            name = None
            if j >= 0 and code[j] == ")":
                pdepth = 0
                k = j
                while k >= 0:
                    if code[k] == ")":
                        pdepth += 1
                    elif code[k] == "(":
                        pdepth -= 1
                        if pdepth == 0:
                            break
                    k -= 1
                if k > 0:
                    m = k - 1
                    while m >= 0 and code[m] in " \t\r\n":
                        m -= 1
                    if m >= 0 and code[m] == ">":
                        ang = 0
                        while m >= 0:
                            if code[m] == ">":
                                ang += 1
                            elif code[m] == "<":
                                ang -= 1
                                if ang == 0:
                                    m -= 1
                                    break
                            m -= 1
                        while m >= 0 and code[m] in " \t\r\n":
                            m -= 1
                    end_name = m
                    while m >= 0 and (code[m].isalnum() or code[m] == "_"):
                        m -= 1
                    cand = code[m + 1:end_name + 1]
                    before = code[:m + 1].rstrip()
                    if cand and cand not in NOT_METHOD_NAMES:
                        if not (before.endswith("new") or before.endswith(".") or before.endswith("=>")
                                or before.endswith("=") or before.endswith(",") or before.endswith("(")
                                or before.endswith("return")):
                            name = cand
            if name:
                scopes.append({
                    "name": name,
                    "open_depth": depth,
                    "start_line": line_of(i),
                })
            depth += 1
        elif ch == "}":
            depth -= 1
            while scopes and depth <= scopes[-1]["open_depth"]:
                s = scopes.pop()
                methods.append((s["start_line"], line_of(i), s["name"], s["open_depth"]))
        i += 1
    for s in scopes:
        methods.append((s["start_line"], line_of(n - 1) + 1, s["name"], s["open_depth"]))
    return methods


def method_chain(methods: list[tuple[int, int, str, int]], line: int) -> str:
    hits = [m for m in methods if m[0] <= line <= m[1]]
    hits.sort(key=lambda m: (m[0], m[1] - m[0]))
    names: list[str] = []
    for m in hits:
        if not names or names[-1] != m[2]:
            names.append(m[2])
    return " > ".join(names) if names else "(顶层)"


def iter_cs() -> list[Path]:
    out: list[Path] = []
    for p in SRC.rglob("*.cs"):
        if any(part in SKIP_DIRS for part in p.parts):
            continue
        out.append(p)
    return sorted(out)


def scan() -> tuple[list[dict], list[str]]:
    """返回 (hits, warnings)。hits 含所有匹配点（含 staticbox/excluded）。"""
    by_site: dict[tuple[str, int], dict] = {}
    for s in SITES:
        key = (s["file"], s["line"])
        if key in by_site:
            raise SystemExit(f"分类表重复锚点：{s['file']}:{s['line']}")
        by_site[key] = s

    warnings: list[str] = []
    hits: list[dict] = []
    used: set[tuple[str, int]] = set()

    for p in iter_cs():
        rel = p.relative_to(ROOT).as_posix()
        raw = p.read_text(encoding="utf-8", errors="replace")
        raw_lines = raw.splitlines()
        code = strip_code_noise(raw)
        code_lines = code.splitlines()
        methods = resolve_methods(code)

        for kind, pat, _desc in PATTERNS:
            for m in pat.finditer(code):
                line = code.count("\n", 0, m.start()) + 1
                chain = method_chain(methods, line)
                snippet = raw_lines[line - 1].strip() if 0 < line <= len(raw_lines) else ""

                key = (rel, line)
                site = by_site.get(key)
                if site is None and kind != "gk.staticbox":
                    # 允许同一行多个匹配点：若该行已有一个分类且 kind 不同，尝试匹配同 file/line 不同 kind
                    # （本仓库无此类；如出现会走 unclassified）
                    pass
                rec = {
                    "file": rel,
                    "line": line,
                    "kind": kind,
                    "method": chain,
                    "snippet": snippet[:180],
                    "category": "unclassified",
                    "target": None,
                    "batch": "-",
                    "locks": [],
                    "runtime_instances": None,
                    "note": "",
                    "classified": False,
                }
                if site is not None:
                    # 校验锚文本（该行 ±6 行）
                    window = "\n".join(raw_lines[max(0, line - 7):min(len(raw_lines), line + 6)])
                    if site["must"] not in window:
                        warnings.append(
                            f"STALE 分类锚点失配 {rel}:{line} 期望含「{site['must']}」，实际：{snippet[:80]}")
                    elif kind == "gk.staticbox" and site["category"] != "collision_aux":
                        warnings.append(f"STALE {rel}:{line} 分类表写的是 {site['category']}，实际命中 gk.staticbox")
                    else:
                        rec.update({
                            "category": site["category"],
                            "target": site["target"],
                            "batch": site["batch"],
                            "locks": site["locks"],
                            "runtime_instances": site["runtime_instances"],
                            "note": site["note"],
                            "classified": True,
                        })
                        used.add(key)
                elif kind == "gk.staticbox":
                    rec.update({
                        "category": "collision_aux",
                        "target": "(StaticBox 碰撞/语义辅助)",
                        "batch": "-",
                        "locks": [],
                        "note": "GeometryKit.StaticBox() 只建 StaticBody3D+BoxShape3D 碰撞，不产出可见网格；不计入代码几何总数。",
                        "classified": True,
                    })
                else:
                    warnings.append(f"UNCLASSIFIED {rel}:{line} [{kind}] {chain} | {snippet[:100]}")
                hits.append(rec)

    stale = [s for s in SITES if (s["file"], s["line"]) not in used]
    for s in stale:
        if not any(s["file"] in w and str(s["line"]) in w for w in warnings):
            warnings.append(f"STALE 未命中分类表条目 {s['file']}:{s['line']}（{s['target']}）")

    hits.sort(key=lambda h: (h["file"], h["line"], h["kind"]))
    return hits, warnings


def summarize(hits: list[dict]) -> dict:
    by_cat = Counter(h["category"] for h in hits)
    by_cat_file: dict[str, Counter] = defaultdict(Counter)
    for h in hits:
        by_cat_file[h["file"]][h["category"]] += 1

    non_collision = [h for h in hits if h["category"] != "collision_aux"]
    content = [h for h in non_collision if h["category"] != "excluded_infra"]
    # 旧护栏口径：GeometryKit.Box( 且不在旧白名单（src 内白名单只有 PropColliders.cs）
    legacy_box_files = Counter(
        h["file"] for h in hits if h["kind"] == "gk.box" and h["file"] != "src/World/PropColliders.cs"
    )
    return {
        "scanned_sites_total": len(hits),
        "collision_aux_sites": by_cat.get("collision_aux", 0),
        "non_collision_sites": len(non_collision),
        "content_sites": len(content),
        "excluded_infra_sites": by_cat.get("excluded_infra", 0),
        "by_category": {c: by_cat.get(c, 0) for c in ALL_CATEGORIES + ["unclassified"]},
        "by_category_file": {
            f: {c: by_cat_file[f].get(c, 0) for c in ALL_CATEGORIES if by_cat_file[f].get(c, 0)}
            for f in sorted(by_cat_file)
        },
        "legacy_box_count": sum(legacy_box_files.values()),
        "legacy_box_files": dict(sorted(legacy_box_files.items())),
    }


def print_report(summary: dict, hits: list[dict], warnings: list[str]) -> None:
    print("=== B0 全量视觉代码几何审计（报告模式）===")
    print(f"扫描命中总数：{summary['scanned_sites_total']} 处（含 StaticBox 碰撞 {summary['collision_aux_sites']}）")
    print(f"非碰撞构造点：{summary['non_collision_sites']} 处 = "
          f"内容/锁定/兜底 {summary['content_sites']} + 排除基建 {summary['excluded_infra_sites']}")
    print("\n按分类：")
    for c in ALL_CATEGORIES + ["unclassified"]:
        n = summary["by_category"][c]
        if n or c != "unclassified":
            print(f"  {c:18s} {n:3d}  {CATEGORY_LABELS.get(c, '未分类（需补分类表）')}")
    print("\n按文件 × 分类：")
    for f, cats in summary["by_category_file"].items():
        parts = ", ".join(f"{c}={n}" for c, n in cats.items())
        print(f"  {f}: {parts}")
    print(f"\n旧护栏口径（GeometryKit.Box(）复核：{summary['legacy_box_count']} 处 "
          f"{summary['legacy_box_files']}")
    if warnings:
        print(f"\n警告 {len(warnings)} 条：")
        for w in warnings:
            print("  " + w)
    else:
        print("\n分类表与扫描结果完全对齐（0 stale / 0 unclassified）。")


def main() -> int:
    ap = argparse.ArgumentParser(description="B0 全量视觉代码几何审计 / 新基线")
    ap.add_argument("--list", action="store_true", help="逐条打印构造点")
    ap.add_argument("--json", nargs="?", const=str(REPORT_JSON), default=None,
                    help="写全量 JSON（默认 reports/archive/blender-migration/B0-visual-geometry-baseline.json）")
    ap.add_argument("--update-baseline", action="store_true", help="重写新基线 art/tools/code_geometry_baseline_v2.json")
    ap.add_argument("--check", action="store_true", help="护栏模式：超过新基线或存在未分类/失配 → 非 0 退出")
    args = ap.parse_args()

    hits, warnings = scan()
    summary = summarize(hits)

    if args.list:
        for h in hits:
            rt = "" if h["runtime_instances"] is None else f" ×{h['runtime_instances']}"
            locks = (" [" + ",".join(h["locks"]) + "]") if h["locks"] else ""
            print(f"{h['file']}:{h['line']}  {h['category']:18s} {h['kind']:18s} "
                  f"{h['target'] or '-'}{rt}{locks}")
            print(f"    方法: {h['method']}  | {h['snippet'][:110]}")
        return 0

    if args.json is not None:
        out = Path(args.json)
        if not out.is_absolute():
            out = ROOT / out
        out.parent.mkdir(parents=True, exist_ok=True)
        data = {
            "_comment": "B0 全量视觉代码几何基线（报告数据）：构造点按 file+line+method+kind+category 逐条列出；"
                        "统计口径见 art/tools/audit_code_geometry.py 头部说明。",
            "generated_from": "art/tools/audit_code_geometry.py",
            "source_root": "src/**/*.cs",
            "counts": summary,
            "sites": hits,
        }
        out.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(f"REPORT_WRITTEN {out.relative_to(ROOT).as_posix()} sites={len(hits)}")
        if not args.check and not args.update_baseline:
            print_report(summary, hits, warnings)
            return 0

    if args.update_baseline:
        data = {
            "_comment": "B0 全量代码几何基线 v2（报告模式/新护栏，2026-12-22）：按文件×分类冻结构造点数，只许降不许升；"
                        "新脚本默认报告模式，--check 才作为门禁。旧基线 code_geom_baseline.json 保持不变。",
            "version": 2,
            "scope": "src/**/*.cs（排除 bin/obj）",
            "counts": {
                "scanned_sites_total": summary["scanned_sites_total"],
                "non_collision_sites": summary["non_collision_sites"],
                "content_sites": summary["content_sites"],
                "by_category": summary["by_category"],
            },
            "files": summary["by_category_file"],
        }
        BASELINE_V2.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(f"BASELINE_V2_WRITTEN {BASELINE_V2.relative_to(ROOT).as_posix()} content_sites={summary['content_sites']}")
        return 0

    print_report(summary, hits, warnings)

    if args.check:
        if not BASELINE_V2.exists():
            print("CHECK_CODE_GEOM_V2_FAIL 缺少新基线，先跑 --update-baseline")
            return 2
        base = json.loads(BASELINE_V2.read_text(encoding="utf-8"))
        problems: list[str] = []
        if warnings:
            problems.extend(warnings)
        base_files = base.get("files", {})
        base_total = int(base.get("counts", {}).get("content_sites", 0))
        for f, cats in summary["by_category_file"].items():
            for c in CONTENT_CATEGORIES:
                n = int(cats.get(c, 0))
                allowed = int(base_files.get(f, {}).get(c, 0))
                if n > allowed:
                    problems.append(f"{f} / {c}: 基线 {allowed} → 现在 {n}（+{n - allowed}）")
        for f, cats in base_files.items():
            for c in CONTENT_CATEGORIES:
                allowed = int(cats.get(c, 0))
                now = int(summary["by_category_file"].get(f, {}).get(c, 0))
                if now < allowed:
                    print(f"NOTE 可下调 v2 基线：{f} / {c} {allowed} → {now}")
        if problems:
            print("CHECK_CODE_GEOM_V2_FAIL")
            for p in problems:
                print("  " + p)
            return 1
        print(f"CHECK_CODE_GEOM_V2_PASS content_sites={summary['content_sites']} baseline={base_total}")
        return 0
    return 0


if __name__ == "__main__":
    sys.exit(main())