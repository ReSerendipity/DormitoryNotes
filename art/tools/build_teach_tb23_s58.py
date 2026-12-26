"""S58 / B2a（2026-12-23）教学楼二 / 三 整栋真模（外壳 + 门厅隔墙 + 屋面女儿墙 + 立面窗洞 + 门廊柱身）。

产物（1 个 collection `teach_tb23_real_s58`，`--no-tex`，导出 assets/art/models/teach/teach_tb23_real_s58.glb）：

- `TeachingBuilding2`（size 13×12×11，basePos (-14,0,-74)）：
  世界坐标真厚度外墙（0.3m）+ 正面 1.2×2.4 门洞（x=-14±0.6，与 BuildingWithDoor 碰撞门洞一致）
  + 门厅隔墙（z -72.0..-71.7，hallDepth 3.2 / wall 0.3 同碰撞三角面）+ 南/东西山墙真窗洞
  （1.9×1.6，复用 teach_window_module/_open/_surround/_backdrop 体系与锚点）
  + 勒脚/门套/三道层间腰线/转角壁柱/3m 模数分格缝 + 檐口叠级/屋面板/女儿墙/压顶
  + 门厅前室地坪薄板（顶面 y=0.008，贴地不参与碰撞）。
  窗阵：南立面 x=-17.35 / -10.65（2 列）；东/西山墙 z=-76.2 / -71.8（各 2 列）；4 层
  窗心 y=1.7 / 4.7 / 7.7 / 10.7（洞下沿 y=0.9/3.9/6.9/9.9）→ 共 24 樘。
- `TeachingBuilding3`（size 16×12×11，basePos (-40,0,-74)）：
  同构造；南立面 x=-45.45 / -42.95 / -37.05 / -34.55（4 列）+ 山墙 2 列 ×2 → 共 32 樘。
  注：既存 `teach_wing_facade` 左翼盒体 x[-42,-26] z[-72,-60] 与三号楼西南部重叠（红线不动），
  三号楼门厅隔墙北面内收 3mm（z=-71.997）避免与左翼北面 z=-72.0 共面 z-fighting。
- `Pillar_2_-1/0/1`、`Pillar_3_-1/0/1`（6 个独立 mesh，局部坐标绕柱轴心、节点由 C# 落位到
  原代码位置 (basePos.X + p*size.X/4, 2.1, basePos.Z + size.Z/2 + 1.4)，高 0.32..4.06，
  上下各有线脚箍环；柱础/柱帽仍由 teach_porch_trim.glb 提供，本件不重复）。

uv：单材质（运行期覆盖：外壳→DoubleSided TeachAtlas，柱身→TBWall），UV 直接按世界尺度映射进
teach 图集分区（wall / concrete / plinth），与 main teach shell 的 map_zone 口径一致。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup `
        -P art/tools/build_teach_tb23_s58.py -- --out art/src/teach/teach_tb23_real_s58.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b art/src/teach/teach_tb23_real_s58.blend `
        -P art/tools/export_kit.py -- --out assets/art/models/teach --only teach_tb23_real_s58 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

WALL = 0.30
SHELL_TOP = 12.10
DOOR_HALF = 0.6
DOOR_H = 2.4
WIN_W, WIN_H = 1.9, 1.6
FLOOR_CENTERS = (1.7, 4.7, 7.7, 10.7)       # 4 层窗心
SIDE_Z = (-76.2, -71.8)                      # 山墙两列（TB2/TB3 同）
MODULE = 3.0
GROOVE_W = 0.010
GROOVE_D = 0.012
GROOVE_MARGIN = 0.02
CHAMFER = 0.015
BEVEL = 0.010

ZONE = {
    "wall": (0.02, 0.52, 0.48, 0.98),
    "concrete": (0.52, 0.52, 0.98, 0.98),
    "plinth": (0.02, 0.02, 0.48, 0.48),
    "metal": (0.52, 0.02, 0.98, 0.48),
}
UV_MARGIN = 0.02
TILE = {"wall": 3.0, "concrete": 1.5, "plinth": 1.5, "metal": 0.6}

BUILDINGS = {
    "2": {
        "name": "TeachingBuilding2", "bx": -14.0, "bz": -74.0, "sx": 13.0, "sz": 11.0,
        "south_x": (-17.35, -10.65),
        "partition_north": -72.0,
    },
    "3": {
        "name": "TeachingBuilding3", "bx": -40.0, "bz": -74.0, "sx": 16.0, "sz": 11.0,
        "south_x": (-45.45, -42.95, -37.05, -34.55),
        "partition_north": -71.997,
    },
}


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


# ── 坐标（Godot 世界 (x, y, z) → Blender (x, -z, y)）──────────────────────
def _b(x, y, z):
    return (x, -z, y)


def link(obj):
    bpy.context.scene.collection.objects.link(obj)
    return obj


def mesh_from_bm(name, bm):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    return me


def box_obj(name, x0, x1, y0, y1, z0, z1):
    bm = bmesh.new()
    res = bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        c = v.co
        gx = c.x * (x1 - x0) + (x0 + x1) * 0.5
        gy = c.y * (y1 - y0) + (y0 + y1) * 0.5
        gz = c.z * (z1 - z0) + (z0 + z1) * 0.5
        v.co = Vector(_b(gx, gy, gz))
    return link(bpy.data.objects.new(name, mesh_from_bm(name, bm)))


def boxes_obj(name, boxes):
    bm = bmesh.new()
    for (x0, x1, y0, y1, z0, z1) in boxes:
        res = bmesh.ops.create_cube(bm, size=1.0)
        for v in res["verts"]:
            c = v.co
            gx = c.x * (x1 - x0) + (x0 + x1) * 0.5
            gy = c.y * (y1 - y0) + (y0 + y1) * 0.5
            gz = c.z * (z1 - z0) + (z0 + z1) * 0.5
            v.co = Vector(_b(gx, gy, gz))
    return link(bpy.data.objects.new(name, mesh_from_bm(name, bm)))


def apply_mods(ob) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    for mod in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)


def bool_diff(ob, cutter) -> None:
    m = ob.modifiers.new("cut", "BOOLEAN")
    m.operation = "DIFFERENCE"
    m.solver = "EXACT"
    m.object = cutter
    apply_mods(ob)
    me = cutter.data
    bpy.data.objects.remove(cutter)
    if me.users == 0:
        bpy.data.meshes.remove(me)


def bevel(ob, width: float, segments: int = 2) -> None:
    if width <= 0.0005:
        return
    m = ob.modifiers.new("bevel", "BEVEL")
    m.width = width
    m.segments = segments
    m.limit_method = "ANGLE"
    m.angle_limit = math.radians(40.0)
    m.harden_normals = True
    apply_mods(ob)


def map_zone(u: float, v: float, zone: str) -> tuple[float, float]:
    u0, v0, u1, v1 = ZONE[zone]
    m = UV_MARGIN
    fu = (u / TILE[zone]) % 1.0
    fv = (v / TILE[zone]) % 1.0
    return (u0 + m + fu * (u1 - u0 - 2 * m), v0 + m + fv * (v1 - v0 - 2 * m))


def assign_uv(ob, zone: str) -> None:
    """世界尺度盒投影 UV（Godot 坐标），所有件共享单材质、UV 决定图集分区。"""
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        n = poly.normal
        ng = (abs(n.x), abs(n.z), abs(n.y))  # Godot x, y, z
        axis = max(range(3), key=lambda i: ng[i])
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            if axis == 1:
                u, v = gx, gz
            elif axis == 0:
                u, v = gz, gy
            else:
                u, v = gx, gy
            uv.data[li].uv = map_zone(u, v, zone)


def new_material(name: str):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (0.67, 0.70, 0.66, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.88
    return mat


# ── 分格缝（3m 模数，避开洞口；与 build_teach.groove_cuts 同口径）───────────
def split_segments(a0, a1, blocked, margin=GROOVE_MARGIN):
    segs, cur = [], a0
    for (b0, b1) in sorted(blocked):
        b0 -= margin
        b1 += margin
        if b1 <= cur:
            continue
        if b0 >= a1:
            break
        if b0 > cur:
            segs.append((cur, b0))
        cur = max(cur, b1)
    if cur < a1:
        segs.append((cur, a1))
    return [(s, e) for (s, e) in segs if e - s > 0.02]


def grid_positions(a0, a1, phase=0.0):
    out = []
    k = 1
    while True:
        p = a0 + phase + MODULE * k
        if p >= a1 - 0.25:
            break
        out.append(p)
        k += 1
    return out


def groove_cuts_x(solid, z_face, toward_plus_z, openings):
    """南/北墙：openings = [(cx, cy, w, h)]（沿 x 长边、y 高）。"""
    x0, x1, y0, y1, _z0, _z1 = solid
    z0, z1 = ((z_face - GROOVE_D, z_face + 0.05) if toward_plus_z
              else (z_face - 0.05, z_face + GROOVE_D))
    boxes = []
    vgs = grid_positions(x0, x1)
    reserved = [(g - GROOVE_W / 2 - 0.004, g + GROOVE_W / 2 + 0.004) for g in vgs]
    for g in vgs:
        blocked = [(cy - h / 2, cy + h / 2) for (cx, cy, w, h) in openings
                   if abs(cx - g) < w / 2]
        for (a, b) in split_segments(y0 - 0.05, y1 + 0.05, blocked):
            boxes.append((g - GROOVE_W / 2, g + GROOVE_W / 2, a, b, z0, z1))
    for gy in (1.5, 4.5, 7.5, 10.5):
        blocked = [(cx - w / 2, cx + w / 2) for (cx, cy, w, h) in openings
                   if abs(cy - gy) < h / 2]
        blocked += reserved
        for (a, b) in split_segments(x0 - 0.05, x1 + 0.05, blocked):
            boxes.append((a, b, gy - GROOVE_W / 2, gy + GROOVE_W / 2, z0, z1))
    return boxes


def groove_cuts_side(solid, x_face, toward_plus_x, openings):
    """东/西山墙：openings = [(cz, cy, w, h)]（沿 z 长边、y 高）。"""
    x0, x1, y0, y1, z0, z1 = solid
    dx0, dx1 = ((x_face - GROOVE_D, x_face + 0.05) if toward_plus_x
                else (x_face - 0.05, x_face + GROOVE_D))
    boxes = []
    vgs = grid_positions(z0, z1)
    reserved = [(g - GROOVE_W / 2 - 0.004, g + GROOVE_W / 2 + 0.004) for g in vgs]
    for g in vgs:
        blocked = [(cy - h / 2, cy + h / 2) for (cz, cy, w, h) in openings
                   if abs(cz - g) < w / 2]
        for (a, b) in split_segments(y0 - 0.05, y1 + 0.05, blocked):
            boxes.append((dx0, dx1, a, b, g - GROOVE_W / 2, g + GROOVE_W / 2))
    for gy in (1.5, 4.5, 7.5, 10.5):
        blocked = [(cz - w / 2, cz + w / 2) for (cz, cy, w, h) in openings
                   if abs(cy - gy) < h / 2]
        blocked += reserved
        for (a, b) in split_segments(z0 - 0.05, z1 + 0.05, blocked):
            boxes.append((dx0, dx1, gy - GROOVE_W / 2, gy + GROOVE_W / 2, a, b))
    return boxes


def finish_part(ob, coll, mat, zone, bevel_width=BEVEL, do_bevel=True):
    if do_bevel:
        bevel(ob, bevel_width, 2)
    assign_uv(ob, zone)
    # 布尔/倒角可能留下空材质槽：统一清空为单槽 mat（否则 join 后拆成 2 primitive）
    ob.data.materials.clear()
    ob.data.materials.append(mat)
    for poly in ob.data.polygons:
        poly.material_index = 0
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


def join_parts(parts, name, coll):
    bpy.ops.object.select_all(action="DESELECT")
    for ob in parts:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    ob = bpy.context.active_object
    ob.name = name
    ob.data.name = name
    ob.location = (0.0, 0.0, 0.0)
    # 布尔/倒角留下的 ngon 先三角化，保证导出能算切线（法线贴图）
    tri = ob.modifiers.new("tri", "TRIANGULATE")
    tri.quad_method = "BEAUTY"
    tri.ngon_method = "BEAUTY"
    apply_mods(ob)
    try:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(35.0))
    except Exception as exc:  # noqa: BLE001
        print(f"[warn] shade_auto_smooth 不可用（{exc}）")
        bpy.ops.object.shade_smooth()
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


# ── 屋面 / 腰线 / 勒脚 / 壁柱 / 门套 ───────────────────────────────────────
def ring_boxes(x0, x1, z0, z1, y0, y1, out, embed=0.04, full_corners=True):
    """外挑 out 的四边环（front/back 通长，左右夹在中间）；内嵌 embed 进墙避免共面缝。"""
    boxes = []
    boxes.append((x0 - out, x1 + out, y0, y1, z1 - embed, z1 + out))            # front (+z)
    boxes.append((x0 - out, x1 + out, y0, y1, z0 - out, z0 + embed))            # back (-z)
    boxes.append((x0 - out, x0 + embed, y0, y1, z0 + embed, z1 - embed))        # left (-x)
    boxes.append((x1 - embed, x1 + out, y0, y1, z0 + embed, z1 - embed))        # right (+x)
    return boxes


def build_roof(parts, x0, x1, y1, z0, z1, mat, coll):
    # 檐口叠级（下/上两层）
    for out, ya, yb in ((0.12, 11.72, 11.86), (0.22, 11.86, 12.02)):
        for i, b in enumerate(ring_boxes(x0, x1, z0, z1, ya, yb, out, embed=0.10)):
            parts.append(finish_part(box_obj(f"cornice_{out}_{i}", *b), coll, mat, "concrete", 0.008))
    # 屋面板（挑出 0.40）
    parts.append(finish_part(
        box_obj("roof_deck", x0 - 0.40, x1 + 0.40, 12.02, 12.30, z0 - 0.40, z1 + 0.40),
        coll, mat, "concrete", 0.012))
    # 女儿墙（厚 0.24，外皮内收 0.14 from deck edge）：手工四段避免圆角/内嵌语义
    pout = 0.26
    pin = 0.02
    boxes = [
        (x0 - pout, x1 + pout, 12.30, 12.86, z1 + pin, z1 + pout),
        (x0 - pout, x1 + pout, 12.30, 12.86, z0 - pout, z0 - pin),
        (x0 - pout, x0 - pin, 12.30, 12.86, z0 - pin, z1 + pin),
        (x1 + pin, x1 + pout, 12.30, 12.86, z0 - pin, z1 + pin),
    ]
    for i, b in enumerate(boxes):
        parts.append(finish_part(box_obj(f"parapet_{i}", *b), coll, mat, "concrete", 0.010))
    # 压顶（每侧挑 0.05）
    cout = 0.31
    cthin = 0.04
    cap_boxes = [
        (x0 - cout, x1 + cout, 12.86, 12.98, z1 + 0.02 - 0.05, z1 + cout),
        (x0 - cout, x1 + cout, 12.86, 12.98, z0 - cout, z0 - 0.02 + 0.05),
        (x0 - cout, x0 - 0.02 + 0.05, 12.86, 12.98, z0 - 0.02 + 0.05, z1 + 0.02 - 0.05),
        (x1 + 0.02 - 0.05, x1 + cout, 12.86, 12.98, z0 - 0.02 + 0.05, z1 + 0.02 - 0.05),
    ]
    for i, b in enumerate(cap_boxes):
        parts.append(finish_part(box_obj(f"coping_{i}", *b), coll, mat, "concrete", 0.012))


def build_plinth(parts, bx, x0, x1, z0, z1, mat, coll):
    # 正面两段（让门洞 ±0.70）
    runs = [
        (x0, bx - 0.72, z1, z1, "front_l"),
        (bx + 0.72, x1, z1, z1, "front_r"),
    ]
    for i, (a0, a1, _z, _z2, tag) in enumerate(runs):
        parts.append(finish_part(
            box_obj(f"plinth_body_{tag}", a0 - 0.055, a1 + 0.055, 0.0, 0.44, z1, z1 + 0.055),
            coll, mat, "plinth", 0.008))
        parts.append(finish_part(
            box_obj(f"plinth_cap_{tag}", a0 - 0.085, a1 + 0.085, 0.44, 0.56, z1, z1 + 0.085),
            coll, mat, "plinth", 0.008))
    # 背面
    parts.append(finish_part(
        box_obj("plinth_body_b", x0 - 0.055, x1 + 0.055, 0.0, 0.44, z0 - 0.055, z0),
        coll, mat, "plinth", 0.008))
    parts.append(finish_part(
        box_obj("plinth_cap_b", x0 - 0.085, x1 + 0.085, 0.44, 0.56, z0 - 0.085, z0),
        coll, mat, "plinth", 0.008))
    # 左右
    for tag, a0, a1, off in (("l", x0 - 0.055, x0, -1.0), ("r", x1, x1 + 0.055, 1.0)):
        parts.append(finish_part(
            box_obj(f"plinth_body_{tag}", a0, a1, 0.0, 0.44, z0, z1),
            coll, mat, "plinth", 0.008))
    for tag, a0, a1 in (("l", x0 - 0.085, x0), ("r", x1, x1 + 0.085)):
        parts.append(finish_part(
            box_obj(f"plinth_cap_{tag}", a0, a1, 0.44, 0.56, z0, z1),
            coll, mat, "plinth", 0.008))


def build_belts(parts, x0, x1, z0, z1, mat, coll):
    for y in (3.0, 6.0, 9.0):
        for j, (out, ya, yb) in enumerate(((0.075, y - 0.08, y + 0.08),
                                            (0.035, y - 0.115, y - 0.08))):
            boxes = [
                (x0 - out, x1 + out, ya, yb, z1 - 0.04, z1 + out),
                (x0 - out, x1 + out, ya, yb, z0 - out, z0 + 0.04),
                (x0 - out, x0 + 0.04, ya, yb, z0 + 0.04, z1 - 0.04),
                (x1 - 0.04, x1 + out, ya, yb, z0 + 0.04, z1 - 0.04),
            ]
            for i, b in enumerate(boxes):
                parts.append(finish_part(
                    box_obj(f"belt_{y:.0f}_{j}_{i}", *b), coll, mat, "concrete", 0.008))


def build_corner_pilasters(parts, x0, x1, z0, z1, mat, coll):
    # 四角壁柱：包角 L 块，凸出墙面 0.06，宽 0.36
    ya, yb = 0.56, 11.72
    ext = 0.06
    w = 0.36
    corners = [
        (x0 - ext, x0 + w, z1 - w, z1 + ext, "fl"),
        (x1 - w, x1 + ext, z1 - w, z1 + ext, "fr"),
        (x0 - ext, x0 + w, z0 - ext, z0 + w, "bl"),
        (x1 - w, x1 + ext, z0 - ext, z0 + w, "br"),
    ]
    for a0, a1, c0, c1, tag in corners:
        parts.append(finish_part(
            box_obj(f"pilaster_{tag}", a0, a1, ya, yb, c0, c1),
            coll, mat, "concrete", 0.010))


def build_door_surround(parts, bx, z1, mat, coll):
    # 门洞外石质门套：两 jamb（不缩窄 1.2 净宽）+ 叠级门楣
    for tag, xa, xb in (("l", bx - 0.86, bx - 0.60), ("r", bx + 0.60, bx + 0.86)):
        parts.append(finish_part(
            box_obj(f"door_jamb_{tag}", xa, xb, 0.56, 2.62, z1 - 0.03, z1 + 0.06),
            coll, mat, "concrete", 0.008))
        parts.append(finish_part(
            box_obj(f"door_jamb_cap_{tag}", xa - 0.015, xb + 0.015, 0.56, 0.70,
                    z1 - 0.03, z1 + 0.075), coll, mat, "concrete", 0.006))
    parts.append(finish_part(
        box_obj("door_lintel", bx - 0.96, bx + 0.96, 2.60, 2.74, z1 - 0.03, z1 + 0.075),
        coll, mat, "concrete", 0.008))
    parts.append(finish_part(
        box_obj("door_lintel_cap", bx - 1.03, bx + 1.03, 2.74, 2.82, z1 - 0.03, z1 + 0.10),
        coll, mat, "concrete", 0.008))
    parts.append(finish_part(
        box_obj("door_keystone", bx - 0.10, bx + 0.10, 2.60, 2.86, z1 + 0.02, z1 + 0.115),
        coll, mat, "concrete", 0.008))


def build_threshold_and_hall_floor(parts, bx, x0, x1, z1, part_north, mat, coll):
    # 门厅前室地面薄板（顶 0.008；无碰撞）
    top = 0.008
    th = 0.06
    parts.append(finish_part(
        box_obj("hall_floor", x0 + WALL, x1 - WALL, top - th, top,
                part_north, z1 - WALL), coll, mat, "concrete", 0.004))
    parts.append(finish_part(
        box_obj("door_threshold", bx - DOOR_HALF, bx + DOOR_HALF, top - th, top,
                z1 - WALL, z1 + 0.06), coll, mat, "concrete", 0.006))


# ── 楼体 ───────────────────────────────────────────────────────────────────
def build_building(cfg, coll, mat):
    bx, bz, sx, sz = cfg["bx"], cfg["bz"], cfg["sx"], cfg["sz"]
    x0, x1 = bx - sx / 2.0, bx + sx / 2.0
    z0, z1 = bz - sz / 2.0, bz + sz / 2.0
    south_x = cfg["south_x"]
    part_north = cfg["partition_north"]
    parts = []

    south_wins = [(x, yc - WIN_H / 2.0, WIN_W, WIN_H) for x in south_x for yc in FLOOR_CENTERS]
    side_wins = [(z, yc - WIN_H / 2.0, WIN_W, WIN_H) for z in SIDE_Z for yc in FLOOR_CENTERS]
    # 对账表：洞下沿中心 (x, y, z) / 朝向
    for (x, yb, w, h) in south_wins:
        print(f"S58_WINDOW TB{cfg['name'][-1]} south x={x:.2f} y={yb:.2f} z={z1:.2f} w={w:.2f} h={h:.2f}")
    for (z, yb, w, h) in side_wins:
        print(f"S58_WINDOW TB{cfg['name'][-1]} east  z={z:.2f} y={yb:.2f} x={x1:.2f} w={w:.2f} h={h:.2f}")
        print(f"S58_WINDOW TB{cfg['name'][-1]} west  z={z:.2f} y={yb:.2f} x={x0:.2f} w={w:.2f} h={h:.2f}")
    print(f"S58_DOOR TB{cfg['name'][-1]} x={bx:.2f} y=0.00 z={z1:.2f} w={DOOR_HALF*2:.2f} h={DOOR_H:.2f}")
    print(f"S58_PARTITION TB{cfg['name'][-1]} z=[{part_north:.3f}, {z1 - 3.2:.2f}] x=[{x0+WALL:.2f}, {x1-WALL:.2f}]")

    # 1) 南墙
    solid_s = (x0 + WALL, x1 - WALL, 0.0, SHELL_TOP, z1 - WALL, z1)
    wall_s = box_obj("wall_south", *solid_s)
    cut = [(x - w / 2.0, x + w / 2.0, yb, yb + h, z1 - WALL - 0.2, z1 + 0.2)
           for (x, yb, w, h) in south_wins]
    cut.append((bx - DOOR_HALF, bx + DOOR_HALF, -0.2, DOOR_H, z1 - WALL - 0.2, z1 + 0.2))
    bool_diff(wall_s, boxes_obj("cut_s", cut))
    bevel(wall_s, CHAMFER, 2)
    openings_s = [(x, yb + h / 2.0, w, h) for (x, yb, w, h) in south_wins]
    openings_s.append((bx, DOOR_H / 2.0, DOOR_HALF * 2, DOOR_H))
    bool_diff(wall_s, boxes_obj("g_s", groove_cuts_x(solid_s, z1, True, openings_s)))
    parts.append(finish_part(wall_s, coll, mat, "wall", do_bevel=False))

    # 2) 北墙
    solid_n = (x0 + WALL, x1 - WALL, 0.0, SHELL_TOP, z0, z0 + WALL)
    wall_n = box_obj("wall_north", *solid_n)
    bevel(wall_n, CHAMFER, 2)
    bool_diff(wall_n, boxes_obj("g_n", groove_cuts_x(solid_n, z0, False, [])))
    parts.append(finish_part(wall_n, coll, mat, "wall", do_bevel=False))

    # 3) 东山墙
    solid_e = (x1 - WALL, x1, 0.0, SHELL_TOP, z0, z1)
    wall_e = box_obj("wall_east", *solid_e)
    cut = [(x1 - WALL - 0.2, x1 + 0.2, yb, yb + h, z - w / 2.0, z + w / 2.0)
           for (z, yb, w, h) in side_wins]
    bool_diff(wall_e, boxes_obj("cut_e", cut))
    bevel(wall_e, CHAMFER, 2)
    openings_e = [(z, yb + h / 2.0, w, h) for (z, yb, w, h) in side_wins]
    bool_diff(wall_e, boxes_obj("g_e", groove_cuts_side(solid_e, x1, True, openings_e)))
    parts.append(finish_part(wall_e, coll, mat, "wall", do_bevel=False))

    # 4) 西山墙
    solid_w = (x0, x0 + WALL, 0.0, SHELL_TOP, z0, z1)
    wall_w = box_obj("wall_west", *solid_w)
    cut = [(x0 - 0.2, x0 + WALL + 0.2, yb, yb + h, z - w / 2.0, z + w / 2.0)
           for (z, yb, w, h) in side_wins]
    bool_diff(wall_w, boxes_obj("cut_w", cut))
    bevel(wall_w, CHAMFER, 2)
    bool_diff(wall_w, boxes_obj("g_w", groove_cuts_side(solid_w, x0, False, openings_e)))
    parts.append(finish_part(wall_w, coll, mat, "wall", do_bevel=False))

    # 5) 门厅隔墙（全宽全高，与碰撞三角面一致；两端咬入山墙 5cm，顶咬入屋面板）
    part = box_obj("hall_partition", x0 + WALL - 0.05, x1 - WALL + 0.05, 0.0, SHELL_TOP,
                   part_north, z1 - 3.2)
    parts.append(finish_part(part, coll, mat, "wall", 0.010))

    # 6) 屋面 / 女儿墙 / 压顶
    build_roof(parts, x0, x1, 12.0, z0, z1, mat, coll)
    # 7) 勒脚 / 腰线 / 转角壁柱 / 门套 / 门厅地坪
    build_plinth(parts, bx, x0, x1, z0, z1, mat, coll)
    build_belts(parts, x0, x1, z0, z1, mat, coll)
    build_corner_pilasters(parts, x0, x1, z0, z1, mat, coll)
    build_door_surround(parts, bx, z1, mat, coll)
    build_threshold_and_hall_floor(parts, bx, x0, x1, z1, part_north, mat, coll)

    ob = join_parts(parts, cfg["name"], coll)
    print(f"S58_BUILT {cfg['name']} tris={len(ob.data.loop_triangles) if ob.data.loop_triangles else 'calc'}")
    return ob


# ── 门廊柱身（局部坐标，节点由 C# 定位到原圆柱中心）─────────────────────────
def build_pillar(name, coll, mat):
    """局部原点=旧圆柱中心 (y=2.1)：柱身世界 y 0.32..4.06 → 局部 -1.78..+1.96。"""
    def lathe(profile, sides=20):
        # profile = [(radius, y_local), ...] 绕 Y 轴（Godot 竖直）
        bm = bmesh.new()
        rings = []
        for r, y in profile:
            ring = []
            for k in range(sides):
                a = 2.0 * math.pi * k / sides
                gx, gz = r * math.cos(a), r * math.sin(a)
                ring.append(bm.verts.new(Vector(_b(gx, y, gz))))
            rings.append(ring)
        for ra, rb in zip(rings, rings[1:]):
            for k in range(sides):
                bm.faces.new((ra[k], ra[(k + 1) % sides], rb[(k + 1) % sides], rb[k]))
        bm.faces.new(rings[0][::-1])
        bm.faces.new(rings[-1])
        return mesh_from_bm("tmp", bm)

    meshes = []
    # 柱身（收分 / 微鼓腹）：18 边形
    shaft = [(-1.78, 0.250), (-1.30, 0.246), (-0.50, 0.240), (0.30, 0.234),
             (1.10, 0.227), (1.70, 0.220), (1.96, 0.228)]
    meshes.append(lathe([(r, y) for (y, r) in shaft]))
    # 上下两道箍环（线脚）— profile 为 (r, y)
    meshes.append(lathe([(0.244, -1.78), (0.266, -1.73), (0.266, -1.66),
                         (0.250, -1.61), (0.240, -1.61)]))
    meshes.append(lathe([(0.222, 1.80), (0.244, 1.83), (0.244, 1.90), (0.226, 1.94)]))
    bm = bmesh.new()
    for m in meshes:
        bm.from_mesh(m)
        bpy.data.meshes.remove(m)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    # 圆柱 UV：u 绕周 0..1，v 按世界高度 0..4.2
    uv = out.uv_layers.new(name="UVMap")
    for poly in out.polygons:
        for li in poly.loop_indices:
            co = out.vertices[out.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            ang = math.atan2(gz, gx) / (2.0 * math.pi) + 0.5
            v = (gy + 2.1) / 4.2
            uv.data[li].uv = (ang, v)
    for f in out.polygons:
        f.use_smooth = True
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    ob.location = (0.0, 0.0, 0.0)
    coll.objects.link(ob)
    return ob


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mat = new_material("teach_s58")
    coll = bpy.data.collections.new("teach_tb23_real_s58")
    scene.collection.children.link(coll)

    for key in ("2", "3"):
        cfg = BUILDINGS[key]
        build_building(cfg, coll, mat)
        for p in (-1, 0, 1):
            build_pillar(f"Pillar_{key}_{p}", coll, mat)

    # 打印三角面统计
    total = 0
    for ob in coll.objects:
        ob.data.calc_loop_triangles()
        tris = len(ob.data.loop_triangles)
        total += tris
        print(f"S58_TRIS {ob.name} {tris}")
    print(f"S58_TRIS_TOTAL {total}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S58_TEACH_TB23_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())