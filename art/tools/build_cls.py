"""S01 教室桌椅 + S02 讲台/黑板/柜体 + S03 门/窗/吊灯 kit：生成 art/src/cls/cls.blend。

用法（无头）：

    blender -b --factory-startup -P art/tools/build_cls.py -- \
        --out art/src/cls/cls.blend --textures assets/art/textures/cls

口径：尺寸以 src/World/ClassroomPilot.cs 的常量与盒体构造为准。
- 学生桌 0.75 x 0.50 x 0.76（桌面厚 0.04，桌斗/侧板按 AddDeskParts）；
- 学生椅座面 0.42 x 0.42、座面顶 0.475、靠背顶 0.89（AddChairParts 外包络），
  靠背做 6° 后倾但整体 bbox 不超出代码盒体；
- 教师桌 1.20 x 0.60 x 0.76；教师椅同学生椅、靠背顶 0.92（S01 提示词）。
- S02：讲台 1.28x0.80x0.97（含独立抽屉）、黑板 5.12x0.165x1.54（板面 5.0x1.4，
  中央 4.2x1.25 干净区）、书包柜 6.24x0.89x0.39、教师柜 1.64x1.95x0.47、
  清扫柜 0.66x1.55x0.42。atlas 由 cls_atlas.py 统一为 2 行 x 4 列。
- S03：门扇 0.98x2.08x0.045（pivot 在 -X 铰链边中点底面）、门套 1.12x2.16x0.20
  （三面 + 门槛压条）、窗 2.375x2.0x0.30（外框/竖挺/内扇/窗台，玻璃独立 mesh）、
  吊灯 0.55x1.305x0.55（吊杆+灯罩+匀光板，灯罩双面、匀光板自发光）。
- S20：教室墙面教学件（板报 2.66x1.46、课程表 0.96x1.26、荣誉栏 1.10x0.86、
  投影幕 3.42x1.82）+ 讲台小件（粉笔盒 0.30x0.12x0.08、板擦 0.14x0.07x0.05）
  + 生活杂物（作业本 0.30x0.22x0.03、书包 0.32x0.40x0.20、扫帚 1.17）
  + 挂钟 Ø0.68x0.05。

坐标：Blender +Y = Godot -Z（资产正面），pivot 在底面中心（门扇除外，见上）。
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from cls_atlas import ZONE, UV_MARGIN, map_zone  # noqa: E402

BEVEL = 0.010
BEVEL_SEGMENTS = 2
SMOOTH_ANGLE_DEG = 35.0

MAT = None  # type: ignore[assignment]
GLASS_MAT = None  # type: ignore[assignment]
LAMP_SHADE_MAT = None  # type: ignore[assignment]
LAMP_GLOW_MAT = None  # type: ignore[assignment]


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--textures", required=True)
    return ap.parse_args(argv)


def move_to_collection(obj, coll):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    coll.objects.link(obj)


def ensure_uv(mesh):
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    return mesh.uv_layers.active


def assign_box_uv(obj, zone: str):
    mesh = obj.data
    uv = ensure_uv(mesh)
    xs = [v.co.x for v in mesh.vertices]
    ys = [v.co.y for v in mesh.vertices]
    zs = [v.co.z for v in mesh.vertices]
    mn = Vector((min(xs), min(ys), min(zs)))
    mx = Vector((max(xs), max(ys), max(zs)))
    span = mx - mn

    for poly in mesh.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            if axis == 0:
                u = (co.y - mn.y) / (span.y or 1.0)
                v = (co.z - mn.z) / (span.z or 1.0)
            elif axis == 1:
                u = (co.x - mn.x) / (span.x or 1.0)
                v = (co.z - mn.z) / (span.z or 1.0)
            else:
                u = (co.x - mn.x) / (span.x or 1.0)
                v = (co.y - mn.y) / (span.y or 1.0)
            uv.data[li].uv = map_zone(u, v, zone)


def assign_cyl_uv(obj, radius: float, depth: float, zone: str):
    mesh = obj.data
    uv = ensure_uv(mesh)
    for poly in mesh.polygons:
        if abs(poly.normal.z) > 0.5:
            for li in poly.loop_indices:
                co = mesh.vertices[mesh.loops[li].vertex_index].co
                u = co.x / (2.0 * radius) + 0.5
                v = co.y / (2.0 * radius) + 0.5
                uv.data[li].uv = map_zone(u, v, zone)
        else:
            for li in poly.loop_indices:
                co = mesh.vertices[mesh.loops[li].vertex_index].co
                u = math.atan2(co.y, co.x) / (2.0 * math.pi) + 0.5
                v = (co.z + depth / 2.0) / depth
                uv.data[li].uv = map_zone(u, v, zone)


def apply_bevel(obj, width: float, segments: int):
    if width <= 0.0005:
        return
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(40.0)
    mod.harden_normals = True
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)


def add_box(name, size, loc, zone, coll, bevel=BEVEL, segments=BEVEL_SEGMENTS,
            rot_x=0.0, rot_y=0.0, mat=None):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if zone is None:
        ensure_uv(obj.data)  # 无贴图材质也要 UV 层，glTF 切线导出才不报缺 UV
    else:
        assign_box_uv(obj, zone)
    bw = min(bevel, min(size) * 0.3)
    apply_bevel(obj, bw, segments)
    if abs(rot_x) > 1e-6 or abs(rot_y) > 1e-6:
        obj.rotation_euler = (rot_x, rot_y, 0.0)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(mat or MAT)
    return obj


def add_cyl(name, radius, depth, loc, zone, coll, axis="Z", verts=12,
            bevel=0.003, rot_x=0.0, mat=None):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=(0.0, 0.0, 0.0)
    )
    obj = bpy.context.active_object
    obj.name = name
    assign_cyl_uv(obj, radius, depth, zone)
    apply_bevel(obj, bevel, 1)
    if axis == "X":
        obj.rotation_euler = (0.0, math.radians(90.0), 0.0)
    elif axis == "Y":
        obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    if abs(rot_x) > 1e-6:
        obj.rotation_euler.x += rot_x
    if abs(obj.rotation_euler.x) + abs(obj.rotation_euler.y) + abs(obj.rotation_euler.z) > 1e-6:
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(mat or MAT)
    return obj


def add_cone_shell(name, r_bottom, r_top, depth, loc, zone, coll, verts=16,
                   bevel=0.001, mat=None):
    """开口截锥壳（无上下盖）：灯罩内壁需要双面材质才可见。"""
    bpy.ops.mesh.primitive_cone_add(
        vertices=verts, radius1=r_bottom, radius2=r_top, depth=depth,
        end_fill_type="NOTHING", location=(0.0, 0.0, 0.0),
    )
    obj = bpy.context.active_object
    obj.name = name
    mesh = obj.data
    uv = ensure_uv(mesh)
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            u = math.atan2(co.y, co.x) / (2.0 * math.pi) + 0.5
            v = (co.z + depth / 2.0) / depth
            uv.data[li].uv = map_zone(u, v, zone)
    apply_bevel(obj, bevel, 1)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(mat or MAT)
    return obj


def translate_objects(objs, dx, dy, dz):
    for obj in objs:
        obj.location = (obj.location.x + dx, obj.location.y + dy, obj.location.z + dz)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)


def add_curved_back(name, width, height, thickness, zone, coll, target_top,
                    tilt_deg=6.0, bend_deg=22.0, cuts=6):
    """靠背弧：X 向分段的薄板，绕 Z 弯出约 20mm 弧，再绕 X 后倾。"""
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (width, thickness, height)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    edges = [
        e for e in bm.edges
        if abs(e.verts[0].co.x - e.verts[1].co.x) > width * 0.9
    ]
    bmesh.ops.subdivide_edges(bm, edges=edges, cuts=cuts, use_grid_fill=True)
    bm.to_mesh(me)
    bm.free()
    me.update()

    mod = obj.modifiers.new("Bend", "SIMPLE_DEFORM")
    mod.deform_method = "BEND"
    mod.deform_axis = "Z"
    mod.angle = math.radians(bend_deg)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)

    obj.rotation_euler = (math.radians(tilt_deg), 0.0, 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)

    assign_box_uv(obj, zone)
    apply_bevel(obj, 0.005, 1)

    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    zs = [v.co.z for v in me.vertices]
    # 最靠后（-Y）与最高点对齐到目标，整体仍落在代码盒体内。
    loc = (0.0, -0.21 - min(ys), target_top - max(zs))
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(MAT)
    return obj


def new_collection(name):
    coll = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(coll)
    return coll


def join_parts(parts, name):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    obj.data.name = name
    # glTF 切线需要三角面；先三角化再 Smooth by Angle。
    tri = obj.modifiers.new("Triangulate", "TRIANGULATE")
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=tri.name)
    try:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(SMOOTH_ANGLE_DEG))
    except Exception as exc:  # noqa: BLE001
        print(f"[warn] shade_auto_smooth 不可用（{exc}），回退 shade_smooth")
        bpy.ops.object.shade_smooth()
    return obj


def add_col(name, size, loc, coll):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    # 位置保留在 object transform 上：export_kit 读 matrix_world 写 colliders.json。
    obj.location = loc
    move_to_collection(obj, coll)
    return obj


# ── 各件构造 ─────────────────────────────────────────────────────────
def build_student_desk_a(coll):
    parts = []
    # 桌面 0.75 x 0.50 x 0.04，顶 0.76
    parts.append(add_box("desk_top", (0.75, 0.50, 0.04), (0.0, 0.0, 0.74),
                         "wood", coll))
    # 两侧钢侧板（代码 AddDeskParts：0.05 x 0.44 x 0.71，x=±0.34）
    for s, sx in enumerate((-0.34, 0.34)):
        parts.append(add_box(f"desk_side_{s}", (0.05, 0.44, 0.71),
                             (sx, 0.0, 0.355), "steel", coll))
    # 桌斗：底 + 前挡板(+Y) + 两侧 + 学生侧挡边(-Y)
    parts.append(add_box("desk_bin_bottom", (0.65, 0.42, 0.02), (0.0, 0.0, 0.56),
                         "paint", coll, bevel=0.006))
    parts.append(add_box("desk_bin_baffle", (0.65, 0.02, 0.14), (0.0, 0.20, 0.62),
                         "paint", coll, bevel=0.004, segments=1))
    for s, sx in enumerate((-0.325, 0.325)):
        parts.append(add_box(f"desk_bin_side_{s}", (0.02, 0.42, 0.14),
                             (sx, 0.0, 0.62), "paint", coll,
                             bevel=0.004, segments=1))
    parts.append(add_box("desk_bin_lip", (0.65, 0.02, 0.035), (0.0, -0.20, 0.575),
                         "paint", coll, bevel=0.004, segments=1))
    # 两根下横撑
    for s, sy in enumerate((-0.20, 0.20)):
        parts.append(add_box(f"desk_stretcher_{s}", (0.63, 0.035, 0.035),
                             (0.0, sy, 0.12), "steel", coll, bevel=0.004,
                             segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (0.75, 0.50, 0.76), (0.0, 0.0, 0.38), coll)
    return obj


def build_student_desk_b(coll):
    parts = []
    parts.append(add_box("desk_top", (0.75, 0.50, 0.04), (0.0, 0.0, 0.74),
                         "wood", coll))
    # 旧式全木：四条方木腿 + 桌斗 + 裙板
    for ix, sx in enumerate((-0.325, 0.325)):
        for iy, sy in enumerate((-0.20, 0.20)):
            parts.append(add_box(f"desk_leg_{ix}_{iy}", (0.05, 0.05, 0.72),
                                 (sx, sy, 0.36), "darkwood", coll,
                                 bevel=0.006, segments=1))
    parts.append(add_box("desk_apron_f", (0.65, 0.02, 0.10), (0.0, 0.22, 0.67),
                         "darkwood", coll, bevel=0.004, segments=1))
    parts.append(add_box("desk_apron_b", (0.65, 0.02, 0.10), (0.0, -0.22, 0.67),
                         "darkwood", coll, bevel=0.004, segments=1))
    parts.append(add_box("desk_bin_bottom", (0.65, 0.42, 0.02), (0.0, 0.0, 0.56),
                         "wood", coll, bevel=0.005))
    parts.append(add_box("desk_bin_baffle", (0.65, 0.02, 0.14), (0.0, 0.20, 0.62),
                         "wood", coll, bevel=0.004, segments=1))
    for s, sx in enumerate((-0.325, 0.325)):
        parts.append(add_box(f"desk_bin_side_{s}", (0.02, 0.42, 0.14),
                             (sx, 0.0, 0.62), "wood", coll,
                             bevel=0.004, segments=1))
    for s, sx in enumerate((-0.325, 0.325)):
        parts.append(add_box(f"desk_side_rail_{s}", (0.05, 0.40, 0.03),
                             (sx, 0.0, 0.15), "darkwood", coll,
                             bevel=0.003, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (0.75, 0.50, 0.76), (0.0, 0.0, 0.38), coll)
    return obj


def build_chair(coll, teacher=False):
    parts = []
    seat_top = 0.475
    parts.append(add_box("chair_seat", (0.42, 0.42, 0.05), (0.0, 0.0, 0.45),
                         "wood", coll))
    parts.append(add_box("chair_seat_frame", (0.40, 0.40, 0.02), (0.0, 0.0, 0.415),
                         "steel", coll, bevel=0.004, segments=1))
    # 四根 12 段圆管腿
    for ix, sx in enumerate((-0.185, 0.185)):
        for iy, sy in enumerate((-0.185, 0.185)):
            parts.append(add_cyl(f"chair_leg_{ix}_{iy}", 0.016, 0.45,
                                 (sx, sy, 0.225), "steel", coll, verts=12,
                                 bevel=0.002))
    # 侧撑 + 前撑
    for s, sx in enumerate((-0.185, 0.185)):
        parts.append(add_cyl(f"chair_stretcher_side_{s}", 0.012, 0.37,
                             (sx, 0.0, 0.15), "steel", coll, axis="Y",
                             verts=12, bevel=0.0015))
    parts.append(add_cyl("chair_stretcher_front", 0.012, 0.37,
                         (0.0, -0.185, 0.15), "steel", coll, axis="X",
                         verts=12, bevel=0.0015))
    # 靠背：弧面 + 6° 后倾；学生顶 0.89，教师顶 0.92
    if teacher:
        back_h = 0.45
        target_top = 0.92
        center_z = 0.6958
    else:
        back_h = 0.42
        target_top = 0.89
        center_z = 0.6827
    parts.append(add_curved_back("chair_back", 0.42, back_h, 0.03, "wood", coll,
                                 target_top, tilt_deg=6.0, bend_deg=22.0))
    # 两根靠背立柱（跟着 6° 倾）
    for s, sx in enumerate((-0.17, 0.17)):
        parts.append(add_cyl(f"chair_back_post_{s}", 0.014,
                             back_h + 0.03, (sx, -0.16, center_z - 0.05),
                             "steel", coll, verts=12, bevel=0.0015,
                             rot_x=math.radians(6.0)))
    obj = join_parts(parts, coll.name)
    # 碰撞：座+腿一个盒，靠背一个盒（PIPELINE §7 / S01 提示词）
    add_col("COL_seat", (0.42, 0.42, 0.475), (0.0, 0.0, 0.2375), coll)
    if teacher:
        add_col("COL_back", (0.42, 0.08, 0.448), (0.0, -0.185, 0.696), coll)
    else:
        add_col("COL_back", (0.42, 0.08, 0.42), (0.0, -0.185, 0.68), coll)
    return obj


def build_teacher_desk(coll):
    parts = []
    parts.append(add_box("desk_top", (1.20, 0.60, 0.04), (0.0, 0.0, 0.74),
                         "wood", coll))
    for s, sx in enumerate((-0.575, 0.575)):
        parts.append(add_box(f"desk_side_{s}", (0.05, 0.56, 0.72),
                             (sx, 0.0, 0.36), "paint", coll))
    parts.append(add_box("desk_modesty", (1.10, 0.02, 0.50), (0.0, 0.28, 0.47),
                         "paint", coll, bevel=0.005, segments=1))
    parts.append(add_box("desk_back_rail", (1.10, 0.02, 0.08), (0.0, -0.28, 0.20),
                         "paint", coll, bevel=0.004, segments=1))
    # 右侧抽屉柜
    parts.append(add_box("desk_pedestal", (0.42, 0.56, 0.70), (0.36, 0.0, 0.35),
                         "paint", coll))
    for i, z in enumerate((0.16, 0.38, 0.60)):
        parts.append(add_box(f"desk_drawer_{i}", (0.36, 0.02, 0.18),
                             (0.36, -0.28, z), "darkwood", coll,
                             bevel=0.004, segments=1))
        parts.append(add_box(f"desk_handle_{i}", (0.10, 0.008, 0.02),
                             (0.36, -0.295, z), "steel", coll,
                             bevel=0.002, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (1.20, 0.60, 0.76), (0.0, 0.0, 0.38), coll)
    return obj


# ── S02：讲台 / 黑板 / 柜体 ──────────────────────────────────────────
def build_podium(coll):
    """讲台 1.28 × 0.80 × 0.97（台体 1.2×0.72×0.92 + 台面 1.28×0.80×0.05）。

    V5b：在台体轮廓内补足近景完成度——台面下挑沿勒带、踢脚两级内收、
    正面双抽屉分缝 + 拉手槽、两侧检修门分格。全部件落在旧 1.28×0.97×0.80
    包络内（最大外沿由台面与台体决定，新件不超限）。
    """
    parts = []
    # 台体：背板 + 左右侧板 + 顶底板，前脸做成带抽屉洞的框（洞 0.60×0.22）
    parts.append(add_box("podium_back", (1.20, 0.02, 0.80), (0.0, -0.34, 0.52),
                         "darkwood", coll, bevel=0.006, segments=1))
    for s, sx in enumerate((-0.59, 0.59)):
        parts.append(add_box(f"podium_side_{s}", (0.02, 0.72, 0.80),
                             (sx, 0.0, 0.52), "wood", coll,
                             bevel=0.006, segments=1))
    parts.append(add_box("podium_top_panel", (1.20, 0.72, 0.02), (0.0, 0.0, 0.91),
                         "wood", coll, bevel=0.005, segments=1))
    parts.append(add_box("podium_bottom_panel", (1.20, 0.72, 0.02),
                         (0.0, 0.0, 0.13), "wood", coll,
                         bevel=0.005, segments=1))
    for s, sx in enumerate((-0.45, 0.45)):
        parts.append(add_box(f"podium_front_side_{s}", (0.30, 0.02, 0.80),
                             (sx, 0.35, 0.52), "wood", coll,
                             bevel=0.006, segments=1))
    parts.append(add_box("podium_front_above", (0.60, 0.02, 0.12),
                         (0.0, 0.35, 0.86), "wood", coll,
                         bevel=0.005, segments=1))
    parts.append(add_box("podium_front_below", (0.60, 0.02, 0.46),
                         (0.0, 0.35, 0.35), "wood", coll,
                         bevel=0.005, segments=1))
    # 踏脚：比台面前脸缩进 0.05；V5b 再落一级台基（仍小于台体 footprint）
    parts.append(add_box("podium_toe_kick", (1.12, 0.62, 0.12),
                         (0.0, 0.0, 0.06), "darkwood", coll,
                         bevel=0.005, segments=1))
    parts.append(add_box("podium_plinth", (1.16, 0.66, 0.03),
                         (0.0, 0.0, 0.015), "darkwood", coll,
                         bevel=0.004, segments=1))
    # V5b 挑沿：台面下的一圈勒带，介于台体与台面外沿之间，形成两层出檐
    parts.append(add_box("podium_fascia", (1.26, 0.78, 0.02),
                         (0.0, 0.0, 0.905), "darkwood", coll,
                         bevel=0.004, segments=1))
    parts.append(add_box("podium_top", (1.28, 0.80, 0.05), (0.0, 0.0, 0.945),
                         "darkwood", coll))
    # V5b 正面双抽屉：填掉抽屉洞，中间留 8mm 分缝，各配一条外凸拉手槽
    for s, sx in enumerate((-0.152, 0.152)):
        parts.append(add_box(f"podium_drawer_{s}", (0.296, 0.02, 0.20),
                             (sx, 0.36, 0.69), "darkwood", coll,
                             bevel=0.004, segments=1))
        parts.append(add_box(f"podium_handle_{s}", (0.16, 0.014, 0.02),
                             (sx, 0.368, 0.755), "steel", coll,
                             bevel=0.002, segments=1))
    # V5b 侧面检修门：门片微凸出侧板，两条横分格缝
    for s, sx in enumerate((-0.595, 0.595)):
        parts.append(add_box(f"podium_access_{s}", (0.02, 0.52, 0.56),
                             (sx, 0.0, 0.55), "paint", coll,
                             bevel=0.004, segments=1))
        for j, sz in enumerate((0.45, 0.65)):
            parts.append(add_box(f"podium_access_seam_{s}_{j}",
                                 (0.018, 0.52, 0.012),
                                 (sx * 1.005, 0.0, sz), "darkwood", coll,
                                 bevel=0.0015, segments=1))
    # V5b 正面中缝（隐藏件，素面盒省面）+ 抽屉上方的小铭牌位
    parts.append(add_box("podium_front_seam", (0.006, 0.016, 0.20),
                         (0.0, 0.36, 0.69), "darkwood", coll,
                         bevel=0.0004, segments=1))
    parts.append(add_box("podium_nameplate", (0.24, 0.006, 0.05),
                         (0.0, 0.372, 0.84), "steel", coll,
                         bevel=0.002, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (1.28, 0.80, 0.97), (0.0, 0.0, 0.485), coll)
    return obj


def build_podium_drawer(coll):
    """可动抽屉：前脸 0.58×0.20，盒深 0.50；pivot 在底面中心（滑轨方向原点）。"""
    parts = []
    parts.append(add_box("drawer_front", (0.58, 0.02, 0.20), (0.0, 0.22, 0.10),
                         "darkwood", coll))
    parts.append(add_box("drawer_bottom", (0.54, 0.46, 0.02), (0.0, -0.02, 0.01),
                         "wood", coll, bevel=0.004, segments=1))
    for s, sx in enumerate((-0.26, 0.26)):
        parts.append(add_box(f"drawer_side_{s}", (0.02, 0.46, 0.18),
                             (sx, -0.02, 0.10), "wood", coll,
                             bevel=0.004, segments=1))
    parts.append(add_box("drawer_back", (0.54, 0.02, 0.18), (0.0, -0.24, 0.10),
                         "wood", coll, bevel=0.004, segments=1))
    parts.append(add_box("drawer_handle", (0.16, 0.02, 0.02), (0.0, 0.24, 0.10),
                         "steel", coll, bevel=0.004, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_drawer", (0.58, 0.50, 0.20), (0.0, 0.0, 0.10), coll)
    return obj


def build_blackboard(coll):
    """黑板 5.12×0.165×1.54：木框 + 凹进板面 5.0×1.4 + 粉笔槽 + 挂图钩。

    板面中心留 4.2×1.25 干净矩形（x ±2.10、z 0.155..1.405），不放任何几何/文字。
    V5b：木框加剖面层次（外沿 -> 内台阶 -> 内凹板面），上楣下沿做滴水线，
    粉笔槽加深；全部件仍在旧 5.12×1.54×0.165 包络内。
    """
    parts = []
    parts.append(add_box("board_back", (5.12, 0.06, 1.52), (0.0, -0.0525, 0.78),
                         "darkwood", coll, bevel=0.006, segments=1))
    parts.append(add_box("board_face", (5.00, 0.04, 1.40), (0.0, -0.0125, 0.78),
                         "board", coll, bevel=0.003, segments=1))
    for s, sx in enumerate((-2.53, 2.53)):
        parts.append(add_box(f"board_stile_{s}", (0.06, 0.10, 1.52),
                             (sx, 0.0075, 0.78), "darkwood", coll,
                             bevel=0.005, segments=1))
    parts.append(add_box("board_rail_top", (5.00, 0.10, 0.06),
                         (0.0, 0.0075, 1.51), "darkwood", coll,
                         bevel=0.005, segments=1))
    parts.append(add_box("board_rail_bottom", (5.00, 0.10, 0.06),
                         (0.0, 0.0075, 0.05), "darkwood", coll,
                         bevel=0.005, segments=1))
    # V5b 框内侧台阶（四根）：在板面与外框之间再压出一层 25mm 台阶，
    # 让边框剖面从「一片平板」变成「外沿 -> 台阶 -> 凹板」三层。
    parts.append(add_box("board_step_top", (4.96, 0.03, 0.03),
                         (0.0, 0.0225, 1.44), "darkwood", coll,
                         bevel=0.0025, segments=1))
    parts.append(add_box("board_step_bottom", (4.96, 0.03, 0.03),
                         (0.0, 0.0225, 0.12), "darkwood", coll,
                         bevel=0.0025, segments=1))
    for s, sx in enumerate((-2.47, 2.47)):
        parts.append(add_box(f"board_step_side_{s}", (0.03, 0.03, 1.30),
                             (sx, 0.0225, 0.78), "darkwood", coll,
                             bevel=0.0025, segments=1))
    # V5b 滴水线：上楣下沿外凸的一条小线脚
    parts.append(add_box("board_drip", (5.06, 0.035, 0.016),
                         (0.0, 0.0425, 1.470), "darkwood", coll,
                         bevel=0.002, segments=1))
    # V5b 粉笔槽加深：前沿仍在旧 y-max（0.0825），槽腔向内延伸
    parts.append(add_box("board_tray", (5.06, 0.15, 0.05), (0.0, 0.0075, 0.025),
                         "darkwood", coll, bevel=0.004, segments=1))
    parts.append(add_box("board_tray_floor", (4.96, 0.02, 0.012),
                         (0.0, -0.045, 0.012), "board", coll,
                         bevel=0.0015, segments=1))
    # V5b 槽下托座一对 + 上楣压顶条（丰富框体剖面，仍在包络内）
    for s, sx in enumerate((-2.40, 2.40)):
        parts.append(add_box(f"board_bracket_{s}", (0.05, 0.08, 0.02),
                             (sx, 0.02, 0.01), "darkwood", coll,
                             bevel=0.002, segments=1))
    parts.append(add_box("board_crown", (5.12, 0.018, 0.018),
                         (0.0, 0.055, 1.525), "darkwood", coll,
                         bevel=0.002, segments=1))
    for s, sx in enumerate((-2.30, 2.30)):
        parts.append(add_box(f"board_hook_{s}", (0.03, 0.05, 0.06),
                             (sx, 0.02, 1.44), "steel", coll,
                             bevel=0.003, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (5.12, 0.165, 1.54), (0.0, 0.0, 0.77), coll)
    return obj


def build_book_cabinet(coll):
    """窗下书包柜 6.24×0.89×0.39：5 格柜门（2mm 缝）+ 编号牌位。"""
    parts = []
    parts.append(add_box("bookcab_body", (6.20, 0.35, 0.85), (0.0, 0.0, 0.425),
                         "paint", coll, bevel=0.008))
    parts.append(add_box("bookcab_top", (6.24, 0.39, 0.04), (0.0, 0.0, 0.87),
                         "wood", coll))
    w = (6.20 - 4 * 0.002) / 5.0
    for i in range(5):
        left = -3.10 + i * (w + 0.002)
        cx = left + w / 2.0
        parts.append(add_box(f"bookcab_door_{i}", (w, 0.02, 0.80),
                             (cx, 0.185, 0.43), "paint", coll,
                             bevel=0.004, segments=1))
        parts.append(add_box(f"bookcab_plate_{i}", (0.12, 0.002, 0.06),
                             (cx, 0.196, 0.78), "label", coll,
                             bevel=0.0006, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (6.24, 0.392, 0.89), (0.0, 0.001, 0.445), coll)
    return obj


def build_teacher_cabinet(coll):
    """教师柜 1.64×1.95×0.47：下双门 + 上顶柜双门，拉手独立倒角。"""
    parts = []
    parts.append(add_box("tcab_body", (1.60, 0.43, 1.90), (0.0, 0.0, 0.95),
                         "paint", coll, bevel=0.008))
    parts.append(add_box("tcab_top", (1.64, 0.47, 0.05), (0.0, 0.0, 1.925),
                         "wood", coll))
    dw = (1.60 - 0.002) / 2.0
    for i, cx in enumerate((-0.4005, 0.4005)):
        hx = -0.06 if i == 0 else 0.06
        parts.append(add_box(f"tcab_door_low_{i}", (dw, 0.02, 1.38),
                             (cx, 0.225, 0.73), "paint", coll,
                             bevel=0.004, segments=1))
        parts.append(add_box(f"tcab_door_up_{i}", (dw, 0.02, 0.44),
                             (cx, 0.225, 1.66), "paint", coll,
                             bevel=0.004, segments=1))
        parts.append(add_box(f"tcab_handle_low_{i}", (0.02, 0.016, 0.16),
                             (hx, 0.228, 1.34), "steel", coll,
                             bevel=0.003, segments=1))
        parts.append(add_box(f"tcab_handle_up_{i}", (0.02, 0.016, 0.16),
                             (hx, 0.228, 1.52), "steel", coll,
                             bevel=0.003, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (1.64, 0.471, 1.95), (0.0, 0.0005, 0.975), coll)
    return obj


def build_clean_cabinet(coll):
    """清扫柜 0.66×1.55×0.42：双门 + 百叶（横条真实凸起）+ 拉手。"""
    parts = []
    parts.append(add_box("ccab_body", (0.66, 0.40, 1.55), (0.0, -0.011, 0.775),
                         "paint", coll, bevel=0.008))
    dw = (0.66 - 0.002) / 2.0
    for i, cx in enumerate((-0.1655, 0.1655)):
        hx = -0.04 if i == 0 else 0.04
        parts.append(add_box(f"ccab_door_{i}", (dw, 0.01, 1.45),
                             (cx, 0.194, 0.775), "paint", coll,
                             bevel=0.003, segments=1))
        for j in range(6):
            z = 0.18 + j * 0.19
            parts.append(add_box(f"ccab_louver_{i}_{j}", (dw - 0.04, 0.012, 0.035),
                                 (cx, 0.205, z), "paint", coll,
                                 bevel=0.0015, segments=1))
        parts.append(add_box(f"ccab_handle_{i}", (0.02, 0.012, 0.12),
                             (hx, 0.205, 1.42), "steel", coll,
                             bevel=0.0015, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (0.66, 0.422, 1.55), (0.0, 0.0, 0.775), coll)
    return obj


# ── S03：门 / 窗 / 吊灯 ─────────────────────────────────────────────
def build_door_leaf(coll):
    """门扇 0.98×2.08×0.045，pivot 在 -X 铰链边中点底面（x=0, y=0, z=0）。

    门扇本体从 x=0 长到 x=0.98；双嵌板/执手两面各向 ±Y 凸 2 mm（总深 0.049，
    仍在 0.045±5 mm 验收内）。门开 90° 后朝室内的是 -Y 面，两面同款才不会
    读成一块光板。合页用独立倒角小件，不超出板厚。
    """
    parts = [
        add_box("leaf_slab", (0.98, 0.045, 2.08), (0.49, 0.0, 1.04),
                "wood", coll, bevel=0.008, segments=2),
        add_box("leaf_panel_top", (0.62, 0.002, 0.72), (0.49, 0.0235, 1.48),
                "darkwood", coll, bevel=0.0008, segments=1),
        add_box("leaf_panel_bottom", (0.62, 0.002, 0.72), (0.49, 0.0235, 0.52),
                "darkwood", coll, bevel=0.0008, segments=1),
        add_box("leaf_handle", (0.14, 0.002, 0.02), (0.86, 0.0235, 1.00),
                "steel", coll, bevel=0.0008, segments=1),
        add_box("leaf_handle_rose", (0.05, 0.002, 0.10), (0.86, 0.0230, 1.00),
                "steel", coll, bevel=0.0008, segments=1),
        add_box("leaf_panel_top_b", (0.62, 0.002, 0.72), (0.49, -0.0235, 1.48),
                "darkwood", coll, bevel=0.0008, segments=1),
        add_box("leaf_panel_bottom_b", (0.62, 0.002, 0.72), (0.49, -0.0235, 0.52),
                "darkwood", coll, bevel=0.0008, segments=1),
        add_box("leaf_handle_b", (0.14, 0.002, 0.02), (0.86, -0.0235, 1.00),
                "steel", coll, bevel=0.0008, segments=1),
        add_box("leaf_handle_rose_b", (0.05, 0.002, 0.10), (0.86, -0.0230, 1.00),
                "steel", coll, bevel=0.0008, segments=1),
    ]
    for i, z in enumerate((0.30, 1.78)):
        parts.append(add_box(f"leaf_hinge_{i}", (0.03, 0.044, 0.10),
                             (0.015, 0.0, z), "steel", coll,
                             bevel=0.0015, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (0.98, 0.049, 2.08), (0.49, 0.0, 1.04), coll)
    return obj


def build_door_frame(coll):
    """门套 1.12×2.16×0.20：左右立梃 + 上楣 + 门槛压条，按 1.0×2.1 门洞 + 0.2 墙厚。"""
    parts = [
        add_box("frame_jamb_l", (0.06, 0.20, 2.10), (-0.53, 0.0, 1.05),
                "darkwood", coll, bevel=0.008, segments=2),
        add_box("frame_jamb_r", (0.06, 0.20, 2.10), (0.53, 0.0, 1.05),
                "darkwood", coll, bevel=0.008, segments=2),
        add_box("frame_header", (1.12, 0.20, 0.06), (0.0, 0.0, 2.13),
                "darkwood", coll, bevel=0.008, segments=2),
        add_box("frame_threshold", (1.00, 0.20, 0.02), (0.0, 0.0, 0.01),
                "steel", coll, bevel=0.004, segments=1),
    ]
    return join_parts(parts, coll.name)


def build_window(coll):
    """单樘窗 2.375×2.0×0.30（含内窗台）：外框 + 中竖挺 + 双内扇 + 窗台。

    玻璃为独立 mesh `glass`，材质 `cls_glass`（Alpha=0.12、Roughness=0.03、
    CullMode=Disabled）。整体在 Blender -Y 侧为室外，+Y 侧为室内（窗台向 +Y 出挑）。
    """
    W, H = 2.375, 2.0
    frame_d = 0.10
    stile_x = W / 2.0 - 0.03
    sash_w = (W - 2.0 * 0.06 - 0.06) / 2.0
    sash_cx = (0.06 + 0.06) / 2.0 + sash_w / 2.0  # 0.57875
    parts = [
        add_box("win_stile_l", (0.06, frame_d, H), (-stile_x, 0.0, H / 2.0),
                "wood", coll, bevel=0.006, segments=2),
        add_box("win_stile_r", (0.06, frame_d, H), (stile_x, 0.0, H / 2.0),
                "wood", coll, bevel=0.006, segments=2),
        add_box("win_rail_top", (W, frame_d, 0.06), (0.0, 0.0, H - 0.03),
                "wood", coll, bevel=0.006, segments=2),
        add_box("win_rail_bottom", (W, frame_d, 0.06), (0.0, 0.0, 0.03),
                "wood", coll, bevel=0.006, segments=2),
        add_box("win_mullion", (0.06, 0.08, 1.88), (0.0, 0.0, 1.0),
                "wood", coll, bevel=0.004, segments=1),
        add_box("win_sill", (W, 0.20, 0.05), (0.0, 0.15, 1.975),
                "wood", coll, bevel=0.005, segments=2),
    ]
    for i, cx in enumerate((-sash_cx, sash_cx)):
        for s, dx in enumerate((-sash_w / 2.0 + 0.02, sash_w / 2.0 - 0.02)):
            parts.append(add_box(f"win_sash_stile_{i}_{s}", (0.04, 0.08, 1.88),
                                 (cx + dx, 0.0, 1.0), "wood", coll,
                                 bevel=0.003, segments=1))
        for s, z in enumerate((0.08, 1.92)):
            parts.append(add_box(f"win_sash_rail_{i}_{s}", (sash_w, 0.08, 0.04),
                                 (cx, 0.0, z), "wood", coll,
                                 bevel=0.003, segments=1))
    translate_objects(parts, 0.0, -0.10, 0.0)
    # 多 mesh 件导出时临时 root 会占用 collection 名，frame 用 _frame 后缀避免重名。
    frame_obj = join_parts(parts, coll.name + "_frame")

    glass_w = sash_w - 2.0 * 0.04
    glass_h = 1.88 - 2.0 * 0.04
    glass_parts = []
    for i, cx in enumerate((-sash_cx, sash_cx)):
        glass_parts.append(add_box(f"glass_pane_{i}", (glass_w, 0.006, glass_h),
                                   (cx, 0.0, 1.0), None, coll,
                                   bevel=0.0008, segments=1, mat=GLASS_MAT))
    translate_objects(glass_parts, 0.0, -0.10, 0.0)
    glass_obj = join_parts(glass_parts, "glass")

    add_col("COL_body", (W, 0.30, H), (0.0, 0.0, H / 2.0), coll)
    return [frame_obj, glass_obj]


def build_lamp_pendant(coll):
    """吊灯：吊杆 Ø0.02×1.2 + 开口灯罩 Ø0.55×0.16 + 匀光板 Ø0.46×0.03。

    pivot 在底面中心（匀光板下沿）；S04 落位 y = 代码灯位 y - 0.105。
    灯罩材质双面（CullMode=Disabled），匀光板单独自发光材质。
    """
    parts = [
        add_cyl("lamp_rod", 0.01, 1.20, (0.0, 0.0, 0.60), "lamp", coll,
                verts=12, bevel=0.001, mat=LAMP_SHADE_MAT),
        add_cone_shell("lamp_shade", 0.275, 0.22, 0.16, (0.0, 0.0, 0.0),
                       "lamp", coll, verts=16, bevel=0.001,
                       mat=LAMP_SHADE_MAT),
        add_cyl("lamp_collar", 0.06, 0.02, (0.0, 0.0, 0.09), "lamp", coll,
                verts=12, bevel=0.001, mat=LAMP_SHADE_MAT),
        add_cyl("lamp_diffuser", 0.23, 0.03, (0.0, 0.0, -0.09), "glow", coll,
                verts=24, bevel=0.0015, mat=LAMP_GLOW_MAT),
    ]
    translate_objects(parts, 0.0, 0.0, 0.105)
    obj = join_parts(parts, coll.name)
    # 灯单盒：覆盖整件（吊杆 + 灯罩 + 匀光板），挂在 3.2 m 以上，不影响行走。
    add_col("COL_body", (0.55, 0.55, 1.305), (0.0, 0.0, 0.6525), coll)
    return obj


# ── S20：教室墙面教学件 / 讲台小件 / 生活杂物 / 挂钟 ─────────────────
# 统一口径：一个材质一张 mesh（PlaceCls 的 ApplySharedMaterials 会整网格覆写材质，
# 多材质共用一张 mesh 会被压成单色）；pivot 在底面中心，-Y 面为正面（朝室内）。

def build_notice_board(coll):
    """后墙板报 2.66×1.46×0.05：深木框 + 墨绿毡面 + 三张通知。

    纸片 A/B/C 的位置直接照抄 ClassroomPilot.cs 的三处盒体
    （world Δz=-0.75/+0.55/-0.10，离地 0.89/0.906/0.506）。
    """
    W, H, D = 2.66, 1.46, 0.05
    frame = [
        add_box("notice_back", (W - 0.06, 0.018, H - 0.06), (0.0, 0.016, H / 2.0),
                "darkwood", coll, bevel=0.003, segments=1),
        add_box("notice_rail_top", (W, D, 0.06), (0.0, 0.0, H - 0.03),
                "darkwood", coll, bevel=0.005, segments=2),
        add_box("notice_rail_bottom", (W, D, 0.06), (0.0, 0.0, 0.03),
                "darkwood", coll, bevel=0.005, segments=2),
        add_box("notice_stile_l", (0.06, D, H - 0.12), (-W / 2.0 + 0.03, 0.0, H / 2.0),
                "darkwood", coll, bevel=0.005, segments=2),
        add_box("notice_stile_r", (0.06, D, H - 0.12), (W / 2.0 - 0.03, 0.0, H / 2.0),
                "darkwood", coll, bevel=0.005, segments=2),
    ]
    felt = [
        add_box("notice_felt", (W - 0.12, 0.02, H - 0.12), (0.0, 0.001, H / 2.0),
                "board", coll, bevel=0.0015, segments=1),
    ]
    papers = []
    for name, w, h, x, z, yaw in (
        ("notice_paper_a", 0.44, 0.34, -0.75, 0.89, 1.6),
        ("notice_paper_b", 0.40, 0.28, 0.55, 0.906, -2.2),
        ("notice_paper_c", 0.52, 0.30, -0.10, 0.506, 0.8),
    ):
        papers.append(add_box(name, (w, 0.006, h), (x, -0.012, z), "label", coll,
                              bevel=0.0008, segments=1, rot_y=math.radians(yaw)))
    return [
        join_parts(frame, "notice_frame"),
        join_parts(felt, "notice_felt_mesh"),
        join_parts(papers, "notice_papers"),
    ]


def build_timetable(coll):
    """课程表 0.96×1.26×0.03：深木框 + 冷白纸面（文字由代码 Label3D 叠上去）。"""
    W, H, D = 0.96, 1.26, 0.03
    frame = [
        add_box("tt_back", (W - 0.08, 0.016, H - 0.08), (0.0, 0.007, H / 2.0),
                "darkwood", coll, bevel=0.003, segments=1),
        add_box("tt_stile_l", (0.04, D, H), (-W / 2.0 + 0.02, 0.0, H / 2.0),
                "darkwood", coll, bevel=0.004, segments=2),
        add_box("tt_stile_r", (0.04, D, H), (W / 2.0 - 0.02, 0.0, H / 2.0),
                "darkwood", coll, bevel=0.004, segments=2),
        add_box("tt_rail_top", (W, D, 0.04), (0.0, 0.0, H - 0.02),
                "darkwood", coll, bevel=0.004, segments=2),
        add_box("tt_rail_bottom", (W, D, 0.04), (0.0, 0.0, 0.02),
                "darkwood", coll, bevel=0.004, segments=2),
    ]
    paper = [
        add_box("tt_paper", (W - 0.10, 0.008, H - 0.10), (0.0, -0.008, H / 2.0),
                "label", coll, bevel=0.001, segments=1),
    ]
    return [join_parts(frame, "tt_frame"), join_parts(paper, "tt_paper_mesh")]


def build_honor_board(coll):
    """荣誉栏 1.10×0.86×0.03：深木框 + 冷白纸面。"""
    W, H, D = 1.10, 0.86, 0.03
    frame = [
        add_box("honor_back", (W - 0.08, 0.016, H - 0.08), (0.0, 0.007, H / 2.0),
                "darkwood", coll, bevel=0.003, segments=1),
        add_box("honor_stile_l", (0.04, D, H), (-W / 2.0 + 0.02, 0.0, H / 2.0),
                "darkwood", coll, bevel=0.004, segments=2),
        add_box("honor_stile_r", (0.04, D, H), (W / 2.0 - 0.02, 0.0, H / 2.0),
                "darkwood", coll, bevel=0.004, segments=2),
        add_box("honor_rail_top", (W, D, 0.04), (0.0, 0.0, H - 0.02),
                "darkwood", coll, bevel=0.004, segments=2),
        add_box("honor_rail_bottom", (W, D, 0.04), (0.0, 0.0, 0.02),
                "darkwood", coll, bevel=0.004, segments=2),
    ]
    paper = [
        add_box("honor_paper", (W - 0.12, 0.008, H - 0.12), (0.0, -0.008, H / 2.0),
                "label", coll, bevel=0.001, segments=1),
    ]
    return [join_parts(frame, "honor_frame"), join_parts(paper, "honor_paper_mesh")]


def build_screen(coll):
    """投影幕 3.42×1.82（幕底 2.54 m）：吊箱 + 深框 + 冷白幕面 + 下配重杆。

    吊箱/幕框/幕面三层的 y 偏移与厚度照抄 ClassroomPilot.cs 的三处盒体
    （case +0.10 / bezel +0.055 / screen +0.085），换算成 -Y 朝室内。
    """
    BZ = 0.90
    panel = [
        add_box("scr_case", (3.36, 0.12, 0.12), (0.0, -0.10, 1.76), "paint", coll,
                bevel=0.008, segments=2),
        add_box("scr_back", (3.42, 0.012, 1.80), (0.0, -0.038, BZ), "paint", coll,
                bevel=0.002, segments=1),
        add_box("scr_rail_top", (3.42, 0.04, 0.11), (0.0, -0.055, BZ + 0.845), "paint", coll,
                bevel=0.004, segments=2),
        add_box("scr_rail_bottom", (3.42, 0.04, 0.11), (0.0, -0.055, BZ - 0.845), "paint", coll,
                bevel=0.004, segments=2),
        add_box("scr_rail_l", (0.11, 0.04, 1.80), (-1.655, -0.055, BZ), "paint", coll,
                bevel=0.004, segments=2),
        add_box("scr_rail_r", (0.11, 0.04, 1.80), (1.655, -0.055, BZ), "paint", coll,
                bevel=0.004, segments=2),
    ]
    metal = [
        add_box("scr_cap_l", (0.06, 0.13, 0.13), (-1.70, -0.10, 1.76), "steel", coll,
                bevel=0.004, segments=1),
        add_box("scr_cap_r", (0.06, 0.13, 0.13), (1.70, -0.10, 1.76), "steel", coll,
                bevel=0.004, segments=1),
        add_box("scr_bar", (3.24, 0.05, 0.05), (0.0, -0.09, 0.075), "steel", coll,
                bevel=0.004, segments=2),
    ]
    face = [
        add_box("scr_face", (3.20, 0.03, 1.62), (0.0, -0.085, BZ), "label", coll,
                bevel=0.002, segments=1),
    ]
    return [
        join_parts(panel, "scr_panel"),
        join_parts(metal, "scr_metal"),
        join_parts(face, "scr_face_mesh"),
    ]


def build_chalk_box(coll):
    """粉笔盒 0.30×0.08×0.12：四壁 + 底板 + 三支粉笔（盒体与粉笔分两张 mesh）。"""
    W, H, D = 0.30, 0.08, 0.12
    t = 0.008
    body = [
        add_box("cb_floor", (W, D, t), (0.0, 0.0, t / 2.0), "paint", coll,
                bevel=0.0015, segments=1),
        add_box("cb_front", (W, t, H - t), (0.0, -D / 2.0 + t / 2.0, (H + t) / 2.0),
                "paint", coll, bevel=0.0012, segments=1),
        add_box("cb_back", (W, t, H - t), (0.0, D / 2.0 - t / 2.0, (H + t) / 2.0),
                "paint", coll, bevel=0.0012, segments=1),
        add_box("cb_left", (t, D - 2.0 * t, H - t), (-W / 2.0 + t / 2.0, 0.0, (H + t) / 2.0),
                "paint", coll, bevel=0.0012, segments=1),
        add_box("cb_right", (t, D - 2.0 * t, H - t), (W / 2.0 - t / 2.0, 0.0, (H + t) / 2.0),
                "paint", coll, bevel=0.0012, segments=1),
    ]
    chalks = [
        add_cyl("cb_chalk_0", 0.006, 0.075, (-0.078, 0.020, 0.020), "label", coll,
                axis="X", verts=8, bevel=0.0006),
        add_cyl("cb_chalk_1", 0.006, 0.075, (0.010, -0.018, 0.019), "label", coll,
                axis="X", verts=8, bevel=0.0006),
        add_cyl("cb_chalk_2", 0.006, 0.070, (0.092, 0.016, 0.021), "label", coll,
                axis="X", verts=8, bevel=0.0006),
    ]
    return [join_parts(body, "cb_body_mesh"), join_parts(chalks, "cb_chalks")]


def build_eraser(coll):
    """板擦 0.14×0.05×0.07：木背 + 深灰毡底。"""
    felt = [
        add_box("er_felt", (0.14, 0.07, 0.018), (0.0, 0.0, 0.009), "board", coll,
                bevel=0.002, segments=1),
    ]
    body = [
        add_box("er_body", (0.14, 0.07, 0.032), (0.0, 0.0, 0.034), "wood", coll,
                bevel=0.004, segments=2),
    ]
    return [join_parts(felt, "er_felt_mesh"), join_parts(body, "er_body_mesh")]


def build_notebook(coll):
    """作业本 0.30×0.03×0.22：硬壳 + 纸芯（桌面平放，Z 向 0.03 厚）。

    V5b：书脊由直盒改为三级弧面台阶（下肩 / 脊峰 / 上肩），封面外缘加一条
    微卷唇边；纸芯由单块改为三张错缝薄板叠合。两 mesh 结构与旧包络不变。
    """
    cover = [
        add_box("nb_cover_bottom", (0.30, 0.22, 0.0025), (0.0, 0.0, 0.00125), "paint", coll,
                bevel=0.0006, segments=1),
        add_box("nb_cover_top", (0.30, 0.22, 0.0025), (0.0, 0.0, 0.02875), "paint", coll,
                bevel=0.0006, segments=1),
        # 书脊弧面：下肩 / 脊峰（最外沿 x=-0.153）/ 上肩
        add_box("nb_spine_low", (0.010, 0.226, 0.011), (-0.148, 0.0, 0.0055), "paint", coll,
                bevel=0.0012, segments=1),
        add_box("nb_spine_mid", (0.006, 0.226, 0.008), (-0.150, 0.0, 0.015), "paint", coll,
                bevel=0.0010, segments=1),
        add_box("nb_spine_high", (0.010, 0.226, 0.011), (-0.148, 0.0, 0.0245), "paint", coll,
                bevel=0.0012, segments=1),
        # 胶装口：书脊内侧的一条凹槽背衬（比封面略低，读作粘口）；隐藏件用素面盒省面
        add_box("nb_glue_back", (0.006, 0.212, 0.026), (-0.140, 0.0, 0.015), "label", coll,
                bevel=0.0004, segments=1),
        # 封面外缘微卷唇边（前口一侧；小件素面即可）
        add_box("nb_cover_lip", (0.006, 0.218, 0.006), (0.147, 0.0, 0.027), "paint", coll,
                bevel=0.0004, segments=1),
    ]
    pages = [
        add_box("nb_pages_core", (0.286, 0.212, 0.016), (0.006, 0.0, 0.015), "label", coll,
                bevel=0.0008, segments=1),
        # 页边分层：两张错缝薄板（上下外沿恰好补齐旧 0.024 厚度）
        add_box("nb_pages_leaf_a", (0.282, 0.209, 0.004), (0.008, 0.001, 0.005), "label", coll,
                bevel=0.0006, segments=1),
        add_box("nb_pages_leaf_b", (0.283, 0.210, 0.004), (0.004, -0.001, 0.025), "label", coll,
                bevel=0.0006, segments=1),
    ]
    return [join_parts(cover, "nb_cover_mesh"), join_parts(pages, "nb_pages_mesh")]


def build_schoolbag(coll):
    """书包 0.32×0.40×0.20：圆角包体 + 前袋/翻盖 + 双肩带（背带在 +Y 背面）。"""
    body = [
        add_box("bag_body", (0.32, 0.20, 0.40), (0.0, 0.0, 0.20), "paint", coll,
                bevel=0.030, segments=3),
        add_box("bag_flap", (0.30, 0.03, 0.15), (0.0, -0.105, 0.30), "paint", coll,
                bevel=0.010, segments=2),
        add_box("bag_pocket", (0.24, 0.03, 0.13), (0.0, -0.105, 0.09), "paint", coll,
                bevel=0.012, segments=2),
    ]
    straps = [
        add_box("bag_strap_l", (0.045, 0.012, 0.30), (-0.090, 0.104, 0.26), "darkwood", coll,
                bevel=0.004, segments=1, rot_x=math.radians(5.0)),
        add_box("bag_strap_r", (0.045, 0.012, 0.30), (0.090, 0.104, 0.26), "darkwood", coll,
                bevel=0.004, segments=1, rot_x=math.radians(5.0)),
    ]
    return [join_parts(body, "bag_body_mesh"), join_parts(straps, "bag_straps")]


def build_broom(coll):
    """扫帚：鬃头 0.10×0.06×0.34 + 木柄 Ø0.03×1.05。pivot 在鬃头底面中心。"""
    head = [
        add_box("broom_block", (0.10, 0.34, 0.06), (0.0, 0.0, 0.03), "wood", coll,
                bevel=0.012, segments=2),
        add_box("broom_band", (0.112, 0.356, 0.02), (0.0, 0.0, 0.070), "darkwood", coll,
                bevel=0.004, segments=1),
    ]
    handle = [
        add_cyl("broom_handle", 0.015, 1.05, (0.0, 0.0, 0.615), "darkwood", coll,
                verts=10, bevel=0.002),
    ]
    return [join_parts(head, "broom_head_mesh"), join_parts(handle, "broom_handle_mesh")]


def build_clock(coll):
    """挂钟 Ø0.68×0.05：钢圈 + 白盘 + 时/分针 + 轴帽（盘面朝 -Y）。"""
    CZ = 0.34
    rim = [
        add_cyl("clock_rim", 0.34, 0.05, (0.0, 0.0, CZ), "steel", coll,
                axis="Y", verts=32, bevel=0.004),
        add_cyl("clock_pin", 0.012, 0.008, (0.0, -0.040, CZ), "steel", coll,
                axis="Y", verts=8, bevel=0.001),
    ]
    dial = [
        add_cyl("clock_dial", 0.315, 0.012, (0.0, -0.026, CZ), "label", coll,
                axis="Y", verts=32, bevel=0.001),
    ]
    hands = [
        add_box("clock_hand_h", (0.014, 0.004, 0.16), (0.0, -0.036, CZ + 0.070), "board", coll,
                bevel=0.001, segments=1),
        add_box("clock_hand_m", (0.120, 0.004, 0.014), (0.052, -0.036, CZ), "board", coll,
                bevel=0.001, segments=1),
    ]
    return [
        join_parts(rim, "clock_body"),
        join_parts(dial, "clock_dial_mesh"),
        join_parts(hands, "clock_hands"),
    ]


# ── 材质 ─────────────────────────────────────────────────────────────
def load_image(path, non_color=False):
    img = bpy.data.images.load(path, check_existing=True)
    img.colorspace_settings.name = "Non-Color" if non_color else "sRGB"
    img.pack()
    return img


def build_glass_material():
    """cls_glass：清玻。Alpha=0.12 / Roughness=0.03 / CullMode=Disabled。"""
    mat = bpy.data.materials.new("cls_glass")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (0.86, 0.93, 0.95, 1.0)
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.03
    bsdf.inputs["IOR"].default_value = 1.45
    bsdf.inputs["Alpha"].default_value = 0.12
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    mat.use_backface_culling = False
    mat.show_transparent_back = True
    try:
        mat.blend_method = "BLEND"
    except Exception:  # noqa: BLE001
        pass
    try:
        mat.surface_render_method = "BLENDED"
    except Exception:  # noqa: BLE001
        pass
    return mat


def build_glow_material(trim_image):
    """cls_lamp_glow：匀光板，暖白自发光；底色仍取 atlas glow 分区便于换色。"""
    mat = bpy.data.materials.new("cls_lamp_glow")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex_a = nt.nodes.new("ShaderNodeTexImage")
    tex_a.image = trim_image
    bsdf.inputs["Roughness"].default_value = 0.62
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Emission Color"].default_value = (1.0, 0.86, 0.72, 1.0)
    bsdf.inputs["Emission Strength"].default_value = 1.0
    nt.links.new(tex_a.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def build_material(tex_dir):
    global MAT, GLASS_MAT, LAMP_SHADE_MAT, LAMP_GLOW_MAT
    trim = load_image(os.path.join(tex_dir, "cls_trim.png"))
    orm = load_image(os.path.join(tex_dir, "cls_orm.png"), non_color=True)
    normal = load_image(os.path.join(tex_dir, "cls_normal.png"), non_color=True)

    mat = bpy.data.materials.new("cls_kit")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex_a = nt.nodes.new("ShaderNodeTexImage")
    tex_a.image = trim
    tex_o = nt.nodes.new("ShaderNodeTexImage")
    tex_o.image = orm
    tex_n = nt.nodes.new("ShaderNodeTexImage")
    tex_n.image = normal

    sep = nt.nodes.new("ShaderNodeSeparateColor")
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0
    nmap = nt.nodes.new("ShaderNodeNormalMap")

    nt.links.new(tex_a.outputs["Color"], mix.inputs["A"])
    nt.links.new(tex_o.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Red"], mix.inputs["B"])
    nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    nt.links.new(sep.outputs["Green"], bsdf.inputs["Roughness"])
    nt.links.new(sep.outputs["Blue"], bsdf.inputs["Metallic"])
    nt.links.new(tex_n.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    MAT = mat

    LAMP_SHADE_MAT = mat.copy()
    LAMP_SHADE_MAT.name = "cls_lamp_shade"
    LAMP_SHADE_MAT.use_backface_culling = False
    GLASS_MAT = build_glass_material()
    LAMP_GLOW_MAT = build_glow_material(trim)
    return mat


def main() -> int:
    args = parse_args()
    out = os.path.abspath(args.out)
    tex_dir = os.path.abspath(args.textures)
    os.makedirs(os.path.dirname(out), exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    build_material(tex_dir)

    specs = [
        ("cls_desk_student_a", build_student_desk_a),
        ("cls_desk_student_b", build_student_desk_b),
        ("cls_chair_student", lambda c: build_chair(c, teacher=False)),
        ("cls_desk_teacher", build_teacher_desk),
        ("cls_chair_teacher", lambda c: build_chair(c, teacher=True)),
        # S02
        ("cls_podium", build_podium),
        ("cls_podium_drawer", build_podium_drawer),
        ("cls_blackboard", build_blackboard),
        ("cls_cabinet_book", build_book_cabinet),
        ("cls_cabinet_teacher", build_teacher_cabinet),
        ("cls_cabinet_clean", build_clean_cabinet),
        # S03
        ("cls_door_leaf", build_door_leaf),
        ("cls_door_frame", build_door_frame),
        ("cls_window", build_window),
        ("cls_lamp_pendant", build_lamp_pendant),
        # S20：教室墙面教学件 / 讲台小件 / 生活杂物 / 挂钟
        ("cls_notice_board", build_notice_board),
        ("cls_timetable", build_timetable),
        ("cls_honor_board", build_honor_board),
        ("cls_screen", build_screen),
        ("cls_chalk_box", build_chalk_box),
        ("cls_eraser", build_eraser),
        ("cls_notebook", build_notebook),
        ("cls_schoolbag", build_schoolbag),
        ("cls_broom", build_broom),
        ("cls_clock", build_clock),
    ]
    for name, fn in specs:
        coll = new_collection(name)
        made = fn(coll)
        objs = made if isinstance(made, list) else [made]
        verts = sum(len(o.data.vertices) for o in objs)
        tris = sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons)
        print(f"BUILD {name} verts={verts} tris~{tris}")

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"CLS saved {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
