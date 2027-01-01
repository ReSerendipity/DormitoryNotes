"""P2-3 (2026-12-31, 校园重排) 三栋教学楼 1F 室内专用资产源（汇文楼薄壳内教室 + 门厅）。

冻结真源：reports/relayout-coordinates-freeze-2026-12-30.md v1.1 §3.1 + §9
  HuiWen: 中心 (21.68, 2.51) 24.00 x 4.23；视觉主体 TeachingBodyBounds = x[9.81,33.55] z[0.55,4.08]
  （P2-2 薄壳：墙厚 0.30 → 1F 净空 x[10.11,33.25] z[0.85,3.78] = 23.14 x 2.93；2F 楼面 3.10，梁底 2.85）

本脚本产出（全部由 art/tools/export_kit.py --no-tex 导出，不内嵌贴图）：
  teach_partition      —— 1F 门厅隔墙（贴南墙内侧居中：净 2.0×0.9，隔墙厚 0.2，北墙开 1.0×2.1 门洞）
                          坐标 = 教室锚点局部（room-local，原点 = 教室锚点 (21.68, 0, 2.315)）
  teach_hall_ceiling   —— 门厅吊顶板（2.0×0.13×0.9，底面 y=0，贴门厅净空顶 2.62）
  teach_floor_1f       —— 1F 教室薄地板（23.14×0.10×2.93，中心原点；运行期换 T_Terrazzo 共享材质）
  classroom_shell_trim —— 教室吊顶(含两道横梁)/墙裙/南墙内衬/门槛石 4 mesh（room-local；前 3 个 mesh 名与旧件一致，
                          第 4 个 ClassroomThreshold 为 P2-3 新增：门洞 1.2 宽 × 0.84 深门槛，顶 0.01）
  classroom_props      —— 教案本 / 黑板下粉笔灰带 2 mesh（room-local；mesh 名与旧件一致）

旧资产（P2-2 前，旧 24×12 主楼坐标系）作废：teach_partition 22.8×16.2×11.4、teach_stairs 6.18×4.47×1.5、
teach_hall_ceiling 14.8×0.24×11.7 均放不进 4.23m 薄壳；teach_stairs 不再实例化（P2-3 报告登记），
另两件按本脚本重导为薄壳内尺寸，classroom_shell_trim / classroom_props 改为 room-local 重导。
"""
import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

# ── 与 art/src/teach/build_teach_compact_p22.py 同源的图集分区（teach_trim 2×2 图集）──
UV_MARGIN = 0.02
ZONE_RECT = {
    "wall": (0.02, 0.52, 0.48, 0.98, 3.0),
    "concrete": (0.52, 0.52, 0.98, 0.98, 1.5),
    "plinth": (0.02, 0.02, 0.48, 0.48, 1.5),
    "metal": (0.52, 0.02, 0.98, 0.48, 0.6),
}

# ── 冻结真源（HuiWen 1F 净空 / 门厅，单位 m）──
BODY_X0, BODY_X1 = 9.81, 33.55
BODY_Z0, BODY_Z1 = 0.55, 4.08
WALL = 0.30
IX0, IX1 = BODY_X0 + WALL, BODY_X1 - WALL      # 10.11 .. 33.25
IZ0, IZ1 = BODY_Z0 + WALL, BODY_Z1 - WALL      # 0.85 .. 3.78
CX = 21.68
ANCHOR_Z = (IZ0 + IZ1) * 0.5                   # 2.315
CEIL_BOT, CEIL_TOP = 2.85, 3.10

HW = IX1 - CX                                  # 11.57（局部半宽 = 局部半深同值）
HD = (IZ1 - IZ0) * 0.5                         # 1.465

HALL_HALF = 1.0                                # 门厅净宽 2.0
HALL_DEPTH = 0.9                               # 门厅净深 0.9
HALL_WALL = 0.2                                # 隔墙厚 0.2
DOOR_W, DOOR_H = 1.0, 2.1
OUTER_DOOR_W = 1.2                             # 楼壳南立面 1.2×2.4 大门洞（BuildingWithDoor doorHalf 0.6）

# 主楼南立面 1F 窗（世界 x，中心 ±0.95；1F 中柱 offset=0 让给 1.2 大门）
WIN_OFFS = [-10.6, -8.0, -5.4, -2.8, 2.6, 5.4, 8.0, 10.6]
WIN_HALF = 0.95
WIN_SILL, WIN_HEAD = 1.6, 3.2
DOOR_HALF = 0.6


def rx(x):
    """世界 x → 教室锚点局部 x。"""
    return x - CX


def rz(z):
    """世界 z → 教室锚点局部 z。"""
    return z - ANCHOR_Z


# ── 基础工具（与 build_teach_compact_p22.py 同口径）──
def _b(x, y, z):
    return Vector((x, -z, y))


def new_material(name, rgb):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
            bsdf.inputs["Roughness"].default_value = 0.8
    return mat


def _godot_uv_axes(co, n):
    gx, gy, gz = co.x, co.z, -co.y
    ng = (abs(n.x), abs(n.z), abs(n.y))
    axis = max(range(3), key=lambda i: ng[i])
    if axis == 1:
        return gx, gz
    if axis == 0:
        return gz, gy
    return gx, gy


def assign_uv(ob, zone):
    """逐面连续居中的盒投影 → teach 图集分区（与 P2-2 脚本 assign_uv 同源）。"""
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    if isinstance(zone, str):
        u0, v0, u1, v1, tile = ZONE_RECT[zone]
    else:
        u0, v0, u1, v1, tile = zone
    m = UV_MARGIN
    for p in me.polygons:
        loops = list(p.loop_indices)
        raw = []
        for li in loops:
            co = me.vertices[me.loops[li].vertex_index].co
            raw.append(_godot_uv_axes(co, p.normal))
        us = [r[0] for r in raw]
        vs = [r[1] for r in raw]
        uc, vc = (min(us) + max(us)) * 0.5, (min(vs) + max(vs)) * 0.5
        du = max(max(us) - min(us), tile)
        dv = max(max(vs) - min(vs), tile)
        for li, (ru, rv) in zip(loops, raw):
            fu = 0.5 + (ru - uc) / du
            fv = 0.5 + (rv - vc) / dv
            uv.data[li].uv = (u0 + m + fu * (u1 - u0 - 2 * m),
                              v0 + m + fv * (v1 - v0 - 2 * m))


def new_mesh_object(name, verts, faces, coll):
    me = bpy.data.meshes.new(name + "_mesh")
    me.from_pydata(verts, [], faces)
    me.update()
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob


def box_obj(name, x0, x1, y0, y1, z0, z1, coll):
    """Godot 坐标（y 上 / z 深）的轴对齐盒；坐标为局部（room-local）或世界由调用方决定。"""
    a, b, c, d = _b(x0, y0, z0), _b(x0, y0, z1), _b(x1, y0, z1), _b(x1, y0, z0)
    e, f, g, h = _b(x0, y1, z0), _b(x0, y1, z1), _b(x1, y1, z1), _b(x1, y1, z0)
    verts = [a, b, c, d, e, f, g, h]
    faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    ob = new_mesh_object(name, verts, faces, coll)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def finish_part(ob, mat, zone):
    ob.data.materials.clear()
    ob.data.materials.append(mat)
    assign_uv(ob, zone)
    try:
        bpy.context.view_layer.objects.active = ob
        ob.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    except Exception:
        pass
    return ob


def join_objects(objs, name, coll):
    if not objs:
        raise ValueError(f"join_objects {name}: empty")
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = bpy.context.active_object
    ob.name = name
    ob.data.name = name + "_mesh"
    return ob


def add_collection(name):
    coll = bpy.data.collections.get(name)
    if coll is None:
        coll = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(coll)
    return coll


def add_cube_uvbox(name, size, center, mat, coll, uv_scale=None):
    """primitive_cube 版盒（与旧 S35/S37/S40 脚本同口径：默认 UV、按 Godot 尺寸缩放并 apply）。"""
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ob.data.materials.clear()
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


# ── 1) teach_partition：1F 门厅隔墙（room-local）──
def build_partition(coll, mats):
    hx = HALL_HALF + HALL_WALL          # 1.2
    zs = HD                              # 1.465（南墙内皮）
    zn0 = HD - HALL_DEPTH - HALL_WALL    # 0.365（北隔墙外皮）
    zn1 = HD - HALL_DEPTH                # 0.565（北隔墙内皮 = 门厅净空北缘）
    dh = DOOR_W * 0.5                    # 0.5
    parts = []
    # 两侧墙（贴南墙内皮的短隔墙）
    parts.append(finish_part(box_obj("room_wall_w", -hx, -HALL_HALF, 0.0, CEIL_BOT, zn0, zs, coll),
                             mats["wall"], "wall"))
    parts.append(finish_part(box_obj("room_wall_e", HALL_HALF, hx, 0.0, CEIL_BOT, zn0, zs, coll),
                             mats["wall"], "wall"))
    # 北隔墙：门洞 1.0×2.1 两侧门垛 + 门楣
    parts.append(finish_part(box_obj("room_wall_n_w", -hx, -dh, 0.0, CEIL_BOT, zn0, zn1, coll),
                             mats["wall"], "wall"))
    parts.append(finish_part(box_obj("room_wall_n_e", dh, hx, 0.0, CEIL_BOT, zn0, zn1, coll),
                             mats["wall"], "wall"))
    parts.append(finish_part(box_obj("room_wall_n_lintel", -dh, dh, DOOR_H, CEIL_BOT, zn0, zn1, coll),
                             mats["concrete"], "concrete"))
    ob = join_objects(parts, "teach_partition", coll)
    for c in list(ob.users_collection):
        if c != coll:
            c.objects.unlink(ob)
    if ob.name not in coll.objects:
        coll.objects.link(ob)
    return ob


# ── 2) teach_hall_ceiling：门厅吊顶板（底面 y=0，贴门厅顶 2.62）──
def build_hall_ceiling(coll, mats):
    t = 0.13
    ob = box_obj("teach_hall_ceiling", -HALL_HALF, HALL_HALF, 0.0, t,
                 -(HALL_DEPTH * 0.5), HALL_DEPTH * 0.5, coll)
    finish_part(ob, mats["concrete"], "concrete")
    return ob


# ── 3) teach_floor_1f：1F 薄地板（中心原点，23.14×0.10×2.93）──
def build_floor_1f(coll):
    mat = new_material("teach_floor1f", (0.78, 0.76, 0.70))
    t = 0.10
    ob = box_obj("teach_floor_1f", -HW, HW, -t * 0.5, t * 0.5, -HD, HD, coll)
    ob.data.materials.clear()
    ob.data.materials.append(mat)
    try:
        bpy.context.view_layer.objects.active = ob
        ob.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    except Exception:
        pass
    return ob


# ── 4) classroom_shell_trim：吊顶/墙裙/南墙内衬（room-local）──
def rects_minus(x0, x1, holes):
    segs = []
    cur = x0
    for a, b in sorted(holes):
        if a > cur + 1e-6:
            segs.append((cur, a))
        cur = max(cur, b)
    if x1 > cur + 1e-6:
        segs.append((cur, x1))
    return segs


def build_classroom_shell_trim(coll):
    ceiling_mat = new_material("ClassroomCeilingMat", (0.97, 0.96, 0.92))
    green_mat = new_material("ClassroomGreenPaintMat", (0.86, 0.92, 0.85))
    plaster_mat = new_material("ClassroomPlasterMat", (0.95, 0.93, 0.88))

    # 吊顶：整间 23.14×0.25×2.93 @ y[2.85,3.10] + 两道横梁（0.24×0.28，底 2.57）
    parts = [
        add_cube_uvbox("ClassroomCeiling_slab", (2 * HW, CEIL_TOP - CEIL_BOT, 2 * HD),
                       (0.0, (CEIL_BOT + CEIL_TOP) * 0.5, 0.0), ceiling_mat, coll),
    ]
    for i, bx in enumerate((-5.8, 5.8)):
        parts.append(add_cube_uvbox(f"ClassroomCeilingBeam{i}", (0.24, 0.28, 2 * HD),
                                    (bx, CEIL_BOT - 0.14, 0.0), ceiling_mat, coll))
    join_objects(parts, "ClassroomCeiling", coll)

    # 墙裙：南墙窗下带 0..1.6（门洞 x±0.6 断开）+ 西/东墙 0..1.1 + 北墙 0..1.1
    ws = []
    for i, (xa, xb) in enumerate([(-HW, -DOOR_HALF), (DOOR_HALF, HW)]):
        ws.append(add_cube_uvbox(f"ClassroomWainscotS{i}", (xb - xa, 1.6, 0.02),
                                 ((xa + xb) * 0.5, 0.8, HD - 0.012), green_mat, coll))
    ws.append(add_cube_uvbox("ClassroomWainscotW", (0.02, 1.1, 2 * HD),
                             (-HW + 0.012, 0.55, 0.0), green_mat, coll))
    ws.append(add_cube_uvbox("ClassroomWainscotE", (0.02, 1.1, 2 * HD),
                             (HW - 0.012, 0.55, 0.0), green_mat, coll))
    ws.append(add_cube_uvbox("ClassroomWainscotN", (2 * HW, 1.1, 0.02),
                             (0.0, 0.55, -HD + 0.012), green_mat, coll))
    join_objects(ws, "ClassroomWainscot", coll)

    # 南墙内衬：y 1.6..2.4（避 8 窗洞 + 门洞）与 y 2.4..2.85（避 8 窗洞）两带，贴南墙内皮下 18mm
    liner_z = HD - 0.018 + 0.018 * 0.5   # 中心 = 1.465-0.009
    liner_t = 0.018
    win_holes = [(o - WIN_HALF, o + WIN_HALF) for o in WIN_OFFS]
    door_hole = [(-DOOR_HALF, DOOR_HALF)]
    ls = []
    for i, (xa, xb) in enumerate(rects_minus(-HW, HW, win_holes + door_hole)):
        ls.append(add_cube_uvbox(f"ClassroomSouthLinerA{i}", (xb - xa, 0.8, liner_t),
                                 ((xa + xb) * 0.5, 2.0, liner_z), plaster_mat, coll))
    for i, (xa, xb) in enumerate(rects_minus(-HW, HW, win_holes)):
        ls.append(add_cube_uvbox(f"ClassroomSouthLinerB{i}", (xb - xa, 0.45, liner_t),
                                 ((xa + xb) * 0.5, 2.625, liner_z), plaster_mat, coll))
    join_objects(ls, "ClassroomSouthLiner", coll)

    # 门槛石：1.2 宽南大门穿过 0.30 外墙厚 + 外门斗 0.54（local z 1.465..2.305 = 世界 3.78..4.62，
    # 仍在汇文楼冻结 AABB maxZ 4.63 内）的过渡地面，顶面 0.01 与室内水磨石地板齐平。
    threshold_mat = new_material("ClassroomThresholdMat", (0.80, 0.78, 0.72))
    add_cube_uvbox("ClassroomThreshold", (OUTER_DOOR_W, 0.10, 0.84),
                   (0.0, 0.01 - 0.05, HD + 0.42), threshold_mat, coll)


# ── 5) classroom_props：教案本 / 粉笔灰带（room-local）──
def build_classroom_props(coll):
    paper = new_material("ClassroomPaperMat", (0.93, 0.91, 0.84))
    dust = new_material("ClassroomDustMat", (0.80, 0.80, 0.76))
    # 讲台世界 (21.68, 0, 1.35)：教案本在台面 (−0.15, 0.985, +0.04)
    add_cube_uvbox("ClassroomLessonPlan", (0.30, 0.03, 0.22),
                   (rx(21.68) - 0.15, 0.985, rz(1.35) + 0.04), paper, coll)
    # 黑板下粉笔灰带：世界 (21.68−0.2, 0.012, 0.85+0.28)
    add_cube_uvbox("ClassroomChalkDust", (1.5, 0.004, 0.22),
                   (rx(21.68) - 0.2, 0.012, rz(IZ0 + 0.28)), dust, coll)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    args = ap.parse_args(argv)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mats = {
        "wall": new_material("teach_wall", (0.72, 0.70, 0.66)),
        "concrete": new_material("teach_concrete", (0.52, 0.52, 0.50)),
    }

    build_partition(add_collection("teach_partition"), mats)
    build_hall_ceiling(add_collection("teach_hall_ceiling"), mats)
    build_floor_1f(add_collection("teach_floor_1f"))
    build_classroom_shell_trim(add_collection("classroom_shell_trim"))
    build_classroom_props(add_collection("classroom_props"))

    # 全部导出网格先三角化（与 P2-2 同口径，保证切线）
    for ob in list(bpy.data.objects):
        if ob.type != "MESH":
            continue
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.select_all(action="DESELECT")
        ob.select_set(True)
        mod = ob.modifiers.new("tri_export", "TRIANGULATE")
        try:
            bpy.ops.object.modifier_apply(modifier=mod.name)
        except Exception as exc:
            print(f"WARN triangulate failed {ob.name}: {exc}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("P23_INTERIOR_BLEND_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    sys.exit(main())
