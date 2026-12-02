"""S07 水房 + 门厅走廊 kit：生成 art/src/hall/hall.blend。

用法（无头）：

    blender -b --factory-startup -P art/tools/build_hall.py -- \
        --out art/src/hall/hall.blend --textures assets/art/textures/hall

七件（尺寸口径见 S07-report.md；坐标：Blender +Y = Godot -Z 资产正面，pivot 底面中心）：
- hall_sink_trough   水房长条水槽 3.40 × 0.55 × 0.85（溢流口/下水口）
- hall_faucet        鹅颈水龙头 0.12 × 0.19 × 0.34（含阀柄，可重复实例）
- hall_pipe_set      立管 + 横管 + 卡箍 3.46 × 0.11 × 1.55（单 mesh 单材质）
- hall_notice_board  门厅公告栏 1.50 × 0.06 × 1.00（木框 + 玻璃门 + 锁）
- hall_mailboxes     信箱墙 3×4 格 1.30 × 0.20 × 1.50（含投信口）
- hall_fire_hydrant  消防栓箱 0.70 × 0.23 × 0.90（红漆 + 玻璃门 + 标识位）
- hall_stair_rail    楼梯扶手一段（立柱 + 扶手 + 横撑，可拼接）1.03 × 0.06 × 1.92

旧代码对照（src/CampusSpike.cs）：
- 水房三台盥洗柜（1.1×0.75×0.5 ×3，位 x=21.75/23.05/24.35、z=-79.6）→ 一条长水槽；
  龙头 3 件落位同前；管路为新增（旧代码无管盒，见报告偏差节）。
- 走廊西端公告板 CorridorBoard_*（x=6.33、y=4.45、z=-83.1，朝 +X）→ hall_notice_board。
- 楼梯双侧栏板 Dorm2F_Rail_0/1（斜面 41.76°）→ 3 段/侧拼接。
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy
from mathutils import Vector

# ── atlas 分区（与 gen_hall_textures.py 保持一致）──────────────────────
ZONE = {
    "red": (0.02, 0.52, 0.34, 0.98),
    "chrome": (0.36, 0.52, 0.68, 0.98),
    "wood": (0.70, 0.52, 0.98, 0.98),
    "paper": (0.02, 0.02, 0.40, 0.48),
    "steel": (0.42, 0.02, 0.72, 0.48),
}
UV_MARGIN = 0.02

BEVEL = 0.008
SMOOTH_ANGLE_DEG = 35.0

MATS: dict[str, bpy.types.Material] = {}
ZONE_OF_MAT = {
    "hall_red": "red",
    "hall_chrome": "chrome",
    "hall_wood": "wood",
    "hall_paper": "paper",
    "hall_steel": "steel",
    "hall_glass": "chrome",
}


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


def map_zone(u: float, v: float, zone: str) -> tuple[float, float]:
    u0, v0, u1, v1 = ZONE[zone]
    m = UV_MARGIN
    return (
        u0 + m + max(0.0, min(1.0, u)) * (u1 - u0 - 2.0 * m),
        v0 + m + max(0.0, min(1.0, v)) * (v1 - v0 - 2.0 * m),
    )


def assign_box_uv(obj, zone: str):
    """U 对齐每个面的长边（木纹/拉丝沿长边、UV 不旋转），V 对齐短边。"""
    mesh = obj.data
    uv = ensure_uv(mesh)
    xs = [v.co.x for v in mesh.vertices]
    ys = [v.co.y for v in mesh.vertices]
    zs = [v.co.z for v in mesh.vertices]
    mn = Vector((min(xs), min(ys), min(zs)))
    mx = Vector((max(xs), max(ys), max(zs)))
    span = mx - mn
    ext = [span.x, span.y, span.z]

    for poly in mesh.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        a, b = [i for i in range(3) if i != axis]
        uax, vax = (a, b) if ext[a] >= ext[b] else (b, a)
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            u = (co[uax] - mn[uax]) / (ext[uax] or 1.0)
            v = (co[vax] - mn[vax]) / (ext[vax] or 1.0)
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


def add_box(name, size, loc, mat, coll, bevel=BEVEL, segments=2):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    zone = ZONE_OF_MAT.get(mat.name, "chrome")
    assign_box_uv(obj, zone)
    bw = min(bevel, min(size) * 0.3)
    apply_bevel(obj, bw, segments)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(mat)
    return obj


def add_cyl(name, p0, p1, radius, mat, coll, segments=16, bevel=0.0):
    """两点间圆柱（任意轴向）。"""
    p0, p1 = Vector(p0), Vector(p1)
    direction = p1 - p0
    length = direction.length
    bpy.ops.mesh.primitive_cylinder_add(vertices=segments, radius=radius,
                                        depth=length, location=(0, 0, 0))
    obj = bpy.context.active_object
    obj.name = name
    quat = direction.to_track_quat("Z", "Y")
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = quat
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    obj.location = (p0 + p1) * 0.5
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    zone = ZONE_OF_MAT.get(mat.name, "chrome")
    assign_box_uv(obj, zone)
    if bevel > 0.0005:
        apply_bevel(obj, bevel, 2)
    move_to_collection(obj, coll)
    obj.data.materials.append(mat)
    return obj


def add_tube(name, points, radius, mat, coll, resolution=3):
    """折线管（鹅颈）：poly 曲线 + 圆形倒角后转 mesh。"""
    curve = bpy.data.curves.new(name, type="CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = radius
    curve.bevel_resolution = resolution
    curve.resolution_u = 2
    spline = curve.splines.new("POLY")
    spline.points.add(len(points) - 1)
    for i, p in enumerate(points):
        spline.points[i].co = (p[0], p[1], p[2], 1.0)
    obj = bpy.data.objects.new(name, curve)
    bpy.context.scene.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.active_object
    zone = ZONE_OF_MAT.get(mat.name, "chrome")
    assign_box_uv(obj, zone)
    move_to_collection(obj, coll)
    obj.data.materials.append(mat)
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
    try:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(SMOOTH_ANGLE_DEG))
    except Exception as exc:  # noqa: BLE001
        print(f"[warn] shade_auto_smooth 不可用（{exc}），回退 shade_smooth")
        bpy.ops.object.shade_smooth()
    return obj


def center_xy(obj):
    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    for v in obj.data.vertices:
        v.co.x -= (min(xs) + max(xs)) / 2.0
        v.co.y -= (min(ys) + max(ys)) / 2.0


def center_group_xy(objs) -> tuple[float, float]:
    """把一组 mesh 的组合包围盒 X/Y 中心平移到 0（多 mesh 件 pivot 底面中心口径）。"""
    xs = [v.co.x for o in objs for v in o.data.vertices]
    ys = [v.co.y for o in objs for v in o.data.vertices]
    dx = -(min(xs) + max(xs)) / 2.0
    dy = -(min(ys) + max(ys)) / 2.0
    for o in objs:
        for v in o.data.vertices:
            v.co.x += dx
            v.co.y += dy
    return dx, dy


def add_col(name, size, loc, coll):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    return obj


# ── 各件构造 ─────────────────────────────────────────────────────────
def build_sink_trough(coll):
    m = MATS["chrome"]
    parts = [
        add_box("trough_back", (3.40, 0.06, 0.85), (0.0, -0.245, 0.425), m, coll),
        add_box("trough_apron", (3.40, 0.05, 0.78), (0.0, 0.250, 0.390), m, coll),
        add_box("trough_side_l", (0.05, 0.44, 0.85), (-1.675, 0.0, 0.425), m, coll),
        add_box("trough_side_r", (0.05, 0.44, 0.85), (1.675, 0.0, 0.425), m, coll),
        add_box("trough_bottom", (3.30, 0.46, 0.05), (0.0, 0.0, 0.025), m, coll),
    ]
    # 溢流口（后壁内侧环形）+ 下水口（盆底）
    parts.append(add_cyl("trough_overflow", (0.95, -0.215, 0.60), (0.95, -0.175, 0.60),
                         0.050, m, coll, segments=16))
    parts.append(add_cyl("trough_overflow_in", (0.95, -0.213, 0.60), (0.95, -0.175, 0.60),
                         0.030, m, coll, segments=16))
    parts.append(add_cyl("trough_drain", (0.0, 0.0, 0.050), (0.0, 0.0, 0.062),
                         0.058, m, coll, segments=16))
    parts.append(add_cyl("trough_drain_in", (0.0, 0.0, 0.060), (0.0, 0.0, 0.070),
                         0.028, m, coll, segments=16))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (3.40, 0.55, 0.85), (0.0, 0.0, 0.425), coll)
    return obj


def build_faucet(coll):
    m = MATS["chrome"]
    parts = [
        add_cyl("faucet_base", (0.0, 0.0, 0.0), (0.0, 0.0, 0.035), 0.035, m, coll, segments=12),
        add_cyl("faucet_riser", (0.0, 0.0, 0.030), (0.0, 0.0, 0.255), 0.017, m, coll, segments=12),
    ]
    # 鹅颈：圆心 (0, 0.07, 0.255)、半径 0.07 的上半圆，从竖直向上转到水平朝 +Y
    pts = []
    for i in range(9):
        phi = math.pi - math.pi * i / 8.0
        pts.append((0.0, 0.07 + 0.07 * math.cos(phi), 0.255 + 0.07 * math.sin(phi)))
    parts.append(add_tube("faucet_neck", pts, 0.016, m, coll, resolution=2))
    parts.append(add_cyl("faucet_spout", (0.0, 0.14, 0.200), (0.0, 0.14, 0.252),
                         0.015, m, coll, segments=10))
    parts.append(add_cyl("faucet_aerator", (0.0, 0.14, 0.188), (0.0, 0.14, 0.202),
                         0.018, m, coll, segments=10))
    # 阀柄：侧面阀杆 + T 形手柄
    parts.append(add_cyl("faucet_valve_stem", (0.020, 0.0, 0.190), (0.062, 0.0, 0.190),
                         0.008, m, coll, segments=10))
    parts.append(add_box("faucet_valve_handle", (0.016, 0.075, 0.016),
                         (0.070, 0.0, 0.190), m, coll, bevel=0.003))
    obj = join_parts(parts, coll.name)
    center_xy(obj)
    return obj


def build_pipe_set(coll):
    m = MATS["chrome"]
    parts = [
        add_cyl("pipe_riser", (-1.65, 0.0, 0.0), (-1.65, 0.0, 1.55), 0.035, m, coll, segments=16),
        add_cyl("pipe_horizontal", (-1.65, 0.0, 1.55), (1.75, 0.0, 1.55), 0.030, m, coll,
                segments=16),
        add_cyl("pipe_elbow", (-1.685, 0.0, 1.55), (-1.615, 0.0, 1.55), 0.040, m, coll,
                segments=16),
    ]
    for i, x in enumerate((-0.60, 0.30, 1.20)):
        parts.append(add_cyl(f"pipe_clamp_h{i}", (x - 0.018, 0.0, 1.55),
                             (x + 0.018, 0.0, 1.55), 0.055, m, coll, segments=14))
    for i, z in enumerate((0.45, 1.05)):
        parts.append(add_cyl(f"pipe_clamp_v{i}", (-1.65, 0.0, z - 0.018),
                             (-1.65, 0.0, z + 0.018), 0.055, m, coll, segments=14))
    obj = join_parts(parts, coll.name)
    center_xy(obj)
    return obj


def build_notice_board(coll):
    wood = MATS["wood"]
    paper = MATS["paper"]
    glass = MATS["glass"]
    chrome = MATS["chrome"]

    frame = join_parts([
        add_box("board_top", (1.50, 0.06, 0.05), (0.0, 0.0, 0.975), wood, coll),
        add_box("board_bottom", (1.50, 0.06, 0.05), (0.0, 0.0, 0.025), wood, coll),
        add_box("board_left", (0.05, 0.06, 0.90), (-0.725, 0.0, 0.50), wood, coll),
        add_box("board_right", (0.05, 0.06, 0.90), (0.725, 0.0, 0.50), wood, coll),
    ], "board_frame")

    sheets = join_parts([
        add_box("board_backing", (1.42, 0.02, 0.92), (0.0, -0.020, 0.50), paper, coll,
                bevel=0.0),
        add_box("board_note_0", (0.40, 0.012, 0.50), (-0.38, 0.004, 0.62), paper, coll,
                bevel=0.0),
        add_box("board_note_1", (0.36, 0.012, 0.30), (0.04, 0.004, 0.34), paper, coll,
                bevel=0.0),
        add_box("board_note_2", (0.38, 0.012, 0.44), (0.40, 0.004, 0.66), paper, coll,
                bevel=0.0),
        add_box("board_note_3", (0.30, 0.012, 0.22), (-0.30, 0.004, 0.20), paper, coll,
                bevel=0.0),
    ], "board_paper")

    pane = add_box("board_glass", (1.42, 0.008, 0.92), (0.0, 0.024, 0.50), glass, coll,
                   bevel=0.0)
    lock = add_box("board_lock", (0.05, 0.035, 0.09), (0.60, 0.036, 0.50), chrome, coll,
                   bevel=0.004)
    center_group_xy([frame, sheets, pane, lock])
    return [frame, sheets, pane, lock]


def build_mailboxes(coll):
    steel = MATS["steel"]
    chrome = MATS["chrome"]
    paper = MATS["paper"]

    body_parts = [add_box("mail_body", (1.30, 0.18, 1.50), (0.0, 0.0, 0.75), steel, coll,
                          bevel=0.006)]
    door_parts = []
    label_parts = []
    cols = (-0.42, 0.0, 0.42)
    rows = (0.225, 0.575, 0.925, 1.275)
    for cx in cols:
        for rz in rows:
            door_parts.append(add_box(f"mail_door_{cx:+.2f}_{rz:.3f}",
                                      (0.36, 0.02, 0.30), (cx, 0.090, rz), chrome, coll,
                                      bevel=0.0))
            body_parts.append(add_box(f"mail_slot_{cx:+.2f}_{rz:.3f}",
                                      (0.22, 0.012, 0.025), (cx, 0.100, rz + 0.095),
                                      steel, coll, bevel=0.0))
            label_parts.append(add_box(f"mail_label_{cx:+.2f}_{rz:.3f}",
                                       (0.12, 0.012, 0.040), (cx, 0.100, rz - 0.095),
                                       paper, coll, bevel=0.0))
    body = join_parts(body_parts, "mail_body")
    doors = join_parts(door_parts, "mail_doors")
    labels = join_parts(label_parts, "mail_labels")
    _, dy = center_group_xy([body, doors, labels])
    add_col("COL_body", (1.30, 0.20, 1.50), (0.0, 0.003 + dy, 0.75), coll)
    return [body, doors, labels]


def build_fire_hydrant(coll):
    red = MATS["red"]
    glass = MATS["glass"]
    paper = MATS["paper"]
    steel = MATS["steel"]
    chrome = MATS["chrome"]

    body = join_parts([
        add_box("hydrant_body", (0.70, 0.22, 0.90), (0.0, 0.0, 0.45), red, coll),
        add_box("hydrant_frame_l", (0.05, 0.03, 0.70), (-0.295, 0.105, 0.40), red, coll,
                bevel=0.0),
        add_box("hydrant_frame_r", (0.05, 0.03, 0.70), (0.295, 0.105, 0.40), red, coll,
                bevel=0.0),
        add_box("hydrant_frame_b", (0.64, 0.03, 0.05), (0.0, 0.105, 0.075), red, coll,
                bevel=0.0),
        add_box("hydrant_frame_t", (0.64, 0.03, 0.05), (0.0, 0.105, 0.725), red, coll,
                bevel=0.0),
    ], "hydrant_body")

    pane = add_box("hydrant_glass", (0.56, 0.008, 0.62), (0.0, 0.100, 0.40), glass, coll,
                   bevel=0.0)

    sign = add_box("hydrant_sign", (0.56, 0.012, 0.14), (0.0, 0.115, 0.815), paper, coll,
                   bevel=0.0)

    gear_steel = join_parts([
        add_cyl("hydrant_reel", (0.0, -0.02, 0.38), (0.0, 0.07, 0.38), 0.11, steel, coll,
                segments=20),
        add_cyl("hydrant_nozzle", (0.20, -0.02, 0.60), (0.20, 0.08, 0.60), 0.018, steel,
                coll, segments=12),
    ], "hydrant_reel")

    hardware = join_parts([
        add_cyl("hydrant_hub", (0.0, -0.02, 0.38), (0.0, 0.09, 0.38), 0.035, chrome, coll,
                segments=12),
        add_box("hydrant_lock", (0.04, 0.03, 0.05), (0.24, 0.115, 0.40), chrome, coll,
                bevel=0.003),
    ], "hydrant_hardware")

    _, dy = center_group_xy([body, pane, sign, gear_steel, hardware])
    add_col("COL_body", (0.70, 0.23, 0.90), (0.0, 0.005 + dy, 0.45), coll)
    return [body, pane, sign, gear_steel, hardware]


RAIL_RUN = 3.08 / 3.0
RAIL_RISE = 2.75 / 3.0


def build_stair_rail(coll):
    """一段标准层：run 1.0267 / rise 0.9167（41.76°），拼接 3 段即整跑。"""
    m = MATS["chrome"]
    r, v = RAIL_RUN, RAIL_RISE
    parts = [
        add_box("rail_newel", (0.06, 0.06, 1.05), (0.05, 0.0, 0.525), m, coll),
        add_box("rail_post", (0.05, 0.05, 0.95),
                (r - 0.05, 0.0, v * (r - 0.05) / r + 0.475), m, coll),
        add_cyl("rail_newel_base", (0.05, 0.0, 0.0), (0.05, 0.0, 0.03), 0.055, m, coll,
                segments=12),
    ]
    parts.append(add_cyl("rail_top", (0.03, 0.0, 0.98), (r - 0.03, 0.0, v + 0.98),
                         0.028, m, coll, segments=14))
    parts.append(add_cyl("rail_mid", (0.03, 0.0, 0.50), (r - 0.03, 0.0, v + 0.50),
                         0.016, m, coll, segments=12))
    parts.append(add_cyl("rail_low", (0.03, 0.0, 0.18), (r - 0.03, 0.0, v + 0.18),
                         0.014, m, coll, segments=12))
    obj = join_parts(parts, coll.name)
    center_xy(obj)
    return obj


# ── 材质 ─────────────────────────────────────────────────────────────
def load_image(path, non_color=False):
    img = bpy.data.images.load(path, check_existing=True)
    img.colorspace_settings.name = "Non-Color" if non_color else "sRGB"
    img.pack()
    return img


def build_materials(tex_dir):
    trim = load_image(os.path.join(tex_dir, "hall_trim.png"))
    orm = load_image(os.path.join(tex_dir, "hall_orm.png"), non_color=True)
    normal = load_image(os.path.join(tex_dir, "hall_normal.png"), non_color=True)

    def make(name, zone):
        mat = bpy.data.materials.new(name)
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
        return mat

    MATS["red"] = make("hall_red", "red")
    MATS["chrome"] = make("hall_chrome", "chrome")
    MATS["wood"] = make("hall_wood", "wood")
    MATS["paper"] = make("hall_paper", "paper")
    MATS["steel"] = make("hall_steel", "steel")

    glass = bpy.data.materials.new("hall_glass")
    glass.use_nodes = True
    gnt = glass.node_tree
    gnt.nodes.clear()
    gout = gnt.nodes.new("ShaderNodeOutputMaterial")
    gbsdf = gnt.nodes.new("ShaderNodeBsdfPrincipled")
    gbsdf.inputs["Base Color"].default_value = (0.78, 0.86, 0.90, 1.0)
    gbsdf.inputs["Roughness"].default_value = 0.05
    gbsdf.inputs["Alpha"].default_value = 0.22
    gtex = gnt.nodes.new("ShaderNodeTexImage")
    gtex.image = trim
    gnt.links.new(gtex.outputs["Color"], gbsdf.inputs["Base Color"])
    gnt.links.new(gbsdf.outputs["BSDF"], gout.inputs["Surface"])
    glass.blend_method = "BLEND"
    try:
        glass.surface_render_method = "BLENDED"
    except Exception:  # noqa: BLE001 - 旧版 Blender 无此属性
        pass
    MATS["glass"] = glass


def main() -> int:
    args = parse_args()
    out = os.path.abspath(args.out)
    tex_dir = os.path.abspath(args.textures)
    os.makedirs(os.path.dirname(out), exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    build_materials(tex_dir)

    specs = [
        ("hall_sink_trough", build_sink_trough),
        ("hall_faucet", build_faucet),
        ("hall_pipe_set", build_pipe_set),
        ("hall_notice_board", build_notice_board),
        ("hall_mailboxes", build_mailboxes),
        ("hall_fire_hydrant", build_fire_hydrant),
        ("hall_stair_rail", build_stair_rail),
    ]
    for name, fn in specs:
        coll = new_collection(name)
        made = fn(coll)
        objs = made if isinstance(made, list) else [made]
        verts = sum(len(o.data.vertices) for o in objs)
        tris = sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons)
        mn = Vector((min(min(v.co.x for v in o.data.vertices) for o in objs),
                     min(min(v.co.y for v in o.data.vertices) for o in objs),
                     min(min(v.co.z for v in o.data.vertices) for o in objs)))
        mx = Vector((max(max(v.co.x for v in o.data.vertices) for o in objs),
                     max(max(v.co.y for v in o.data.vertices) for o in objs),
                     max(max(v.co.z for v in o.data.vertices) for o in objs)))
        span = mx - mn
        print(f"BUILD {name} meshes={len(objs)} verts={verts} tris~{tris} "
              f"dims=({span.x:.3f},{span.z:.3f},{span.y:.3f})")

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"HALL saved {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
