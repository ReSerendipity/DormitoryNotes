"""P2-2 (2026-12-31, 校园重排) 三栋教学楼压缩外壳/立面资产源。

冻结真源：reports/relayout-coordinates-freeze-2026-12-30.md v1.1 §3.1 + §9
  HuiWen  (TeachingBuilding)  : 中心 ( 21.68, 2.51) 24.00 x 4.23  AABB x[ 9.68, 33.68] z[0.39,4.63]
  HongWen (TeachingBuilding2) : 中心 ( -4.37, 2.51) 24.43 x 4.31  AABB x[-16.58,  7.84] z[0.36,4.67]
  TengWen (TeachingBuilding3) : 中心 (-30.30, 2.51) 23.99 x 4.23  AABB x[-42.30,-18.30] z[0.39,4.63]
高度沿用 16.2 m / 5 层（主楼）/ 4 层窗（2/3 号楼）。

产出（均由 art/tools/export_kit.py --no-tex 导出覆盖同名 GLB，不内嵌贴图）：
  teach_shell_south/east/west/north, teach_slab_edges, teach_canopy  （新 pivot 底面中心）
  teach_tb23_real_s58（TeachingBuilding2/3 世界坐标壳 + 6 Pillar + 16 porch trim 子件）
  teach_facade_extra（6 mesh 精确三角数 796）
  teach_wing_facade（8 mesh 精确三角数 5892，挂主楼北墙 4.23→3.53m 深）
  teach_wing_glass_s59（69 片玻璃 828 tris）
  teach_roof_equip（1.2m 高紧凑天线，pivot 底面中心）

规则：1 unit = 1m；pivot 底面中心；正面 -Z（Godot）；无缩放节点；Godot x -> Blender x,
Godot y -> Blender z, Godot z -> Blender -y。
"""
import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

# ── 资产约定（与 art/tools/build_teach_tb23_s58.py / export_kit.py 同源）──
TEX = 1.0
UV_MARGIN = 0.02
# 图集分区矩形 (u0,v0,u1,v1) + 世界尺度 tile（1m 对应 UV 1/tile）
ZONE_RECT = {
    "wall": (0.02, 0.52, 0.48, 0.98, 3.0),
    "concrete": (0.52, 0.52, 0.98, 0.98, 1.5),
    "plinth": (0.02, 0.02, 0.48, 0.48, 1.5),
    "metal": (0.52, 0.02, 0.98, 0.48, 0.6),
    "house_wood": (0.02, 0.35, 0.33, 0.65, 1.2),
}
Z_CAP = "concrete"
Z_ROOF = "concrete"
Z_PLAIN = "wall"
Z_PLINTH = "plinth"
Z_METAL = "metal"
Z_WOOD = "wall"
Z_UPR = "wall"
HOUSE_ZONE = {"wood": "house_wood"}

# ── 冻结真源 ──
BUILDINGS = {
    "HUI": dict(name="TeachingBuilding", cx=21.68, cz=2.51, w=24.00, d=4.23,
                xmin=9.68, xmax=33.68, zmin=0.39, zmax=4.63, tb=False,
                south_off=[-10.6, -8.0, -5.4, -2.8, 0.0, 2.6, 5.4, 8.0, 10.6],
                rows=[2.4, 5.5, 8.6, 11.7, 14.8], side_w=0.72, side_cols=4),
    "HONG": dict(name="TeachingBuilding2", cx=-4.37, cz=2.51, w=24.43, d=4.31,
                 xmin=-16.58, xmax=7.84, zmin=0.36, zmax=4.67, tb=True,
                 south_off=[-3.35, 3.35],
                 rows=[2.4, 6.0, 9.6, 13.2], side_w=1.2, side_cols=2),
    "TENG": dict(name="TeachingBuilding3", cx=-30.30, cz=2.51, w=23.99, d=4.23,
                 xmin=-42.30, xmax=-18.30, zmin=0.39, zmax=4.63, tb=True,
                 south_off=[-5.45, -2.95, 2.95, 5.45],
                 rows=[2.4, 6.0, 9.6, 13.2], side_w=1.2, side_cols=2),
}

# 统一薄壳参数（视觉主体内缩；碰撞由代码用冻结全尺寸，屋面/雨棚绝不出冻结 AABB）
INSET_SIDE = 0.13
INSET_BACK = 0.16
INSET_FRONT = 0.55
WALL = 0.30
WALL_TOP = 15.92
ROOF_DECK_TOP = 16.02
PARAPET_TOP = 16.17
CAP_TOP = 16.20
ROOF_OVER = 0.10
CAP_OVER = 0.12
SILL_OUT = 0.008
SILL_TH = 0.04
SILL_DROP = 0.03
SILL_SHIFT = 0.0025
CHAMFER = 0.015
BEVEL = 0.008
DOOR_W = 1.2
DOOR_H = 2.4
WIN_W = 1.9
WIN_H = 1.6
SIDE_MARGIN_Z = 0.20

PIVOTS = {}


def body_rect(cfg):
    return (cfg["xmin"] + INSET_SIDE, cfg["xmax"] - INSET_SIDE,
            cfg["zmin"] + INSET_BACK, cfg["zmax"] - INSET_FRONT)


def _b(x, y, z):
    return Vector((x, -z, y))


def map_zone(u, v, zone):
    """u,v = Godot 世界米；zone 为 ZONE_RECT 的 key（或 (rect, tile) 元组）。"""
    if isinstance(zone, str):
        u0, v0, u1, v1, tile = ZONE_RECT[zone]
    else:
        u0, v0, u1, v1, tile = zone
    fu = (u / tile) % 1.0
    fv = (v / tile) % 1.0
    return (u0 + UV_MARGIN + fu * (u1 - u0 - 2 * UV_MARGIN),
            v0 + UV_MARGIN + fv * (v1 - v0 - 2 * UV_MARGIN))


def _godot_uv_axes(co, n):
    gx, gy, gz = co.x, co.z, -co.y  # Godot x / y(up) / z
    ng = (abs(n.x), abs(n.z), abs(n.y))  # Godot x / y / z 法线分量
    axis = max(range(3), key=lambda i: ng[i])
    if axis == 1:
        return gx, gz
    if axis == 0:
        return gz, gy
    return gx, gy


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


def assign_box_uv_godot(ob, zone=None, scale=1.0):
    """S59 口径：逐多边形 0..1 UV（v 顶=0/底=1；玻璃天光渐变 / 无图集区）。"""
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        loops = list(poly.loop_indices)
        gco = []
        for li in loops:
            co = me.vertices[me.loops[li].vertex_index].co
            gco.append((co.x, co.z, -co.y))
        n = poly.normal
        ngx, ngy, ngz = abs(n.x), abs(n.z), abs(n.y)
        gy_min = min(c[1] for c in gco)
        gy_max = max(c[1] for c in gco)
        gy_rng = max(gy_max - gy_min, 1e-6)
        vals = [c[2] for c in gco] if (ngx >= ngy and ngx >= ngz) else [c[0] for c in gco]
        v_min, v_max = min(vals), max(vals)
        v_rng = max(v_max - v_min, 1e-6)
        for idx, li in enumerate(loops):
            gx, gy, gz = gco[idx]
            horiz = gz if (ngx >= ngy and ngx >= ngz) else gx
            u = (horiz - v_min) / v_rng
            bv = (gy - gy_min) / gy_rng
            uv.data[li].uv = (u, bv)


def assign_uv(ob, zone):
    """Box projection in Godot coords -> atlas zone；逐面连续居中映射（无跨 tile 回绕接缝）。"""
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


def smooth_by_angle(ob, deg=38.0):
    me = ob.data
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    try:
        bm = bmesh.new()
        bm.from_mesh(me)
        lim = math.radians(deg)
        for e in bm.edges:
            if len(e.link_faces) == 2:
                e.smooth = e.calc_face_angle(0.0) < lim
        bm.to_mesh(me)
        bm.free()
    except Exception as exc:  # pragma: no cover - geometry remains flat if API changes
        print(f"WARN smooth_by_angle failed: {exc}")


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


def new_mesh_object(name, verts, faces, coll):
    me = bpy.data.meshes.new(name + "_mesh")
    me.from_pydata(verts, [], faces)
    me.update()
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob


def box_obj(name, x0, x1, y0, y1, z0, z1, coll=None):
    """Axis-aligned box given in Godot world coords."""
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


def box_center_size(name, center, size, coll=None):
    cx, cy, cz = center
    sx, sy, sz = size
    return box_obj(name, cx - sx / 2, cx + sx / 2, cy - sy / 2, cy + sy / 2,
                   cz - sz / 2, cz + sz / 2, coll)


def prism_x(name, xa, xb, section_zy, coll):
    verts = []
    faces = []
    n = len(section_zy)
    for x in (xa, xb):
        for i in range(n):
            z, y = section_zy[i]
            verts.append(_b(x, y, z))
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    faces.append(tuple(range(n - 1, -1, -1)))
    faces.append(tuple(range(n, 2 * n)))
    ob = new_mesh_object(name, verts, faces, coll)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def prism_z(name, za, zb, section_xy, coll):
    verts = []
    faces = []
    n = len(section_xy)
    for z in (za, zb):
        for i in range(n):
            x, y = section_xy[i]
            verts.append(_b(x, y, z))
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    faces.append(tuple(range(n - 1, -1, -1)))
    faces.append(tuple(range(n, 2 * n)))
    ob = new_mesh_object(name, verts, faces, coll)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def add_box_prim(center, size, coll, name="tmp"):
    """Local/GD box via primitive_cube; size/center in Godot coords (y up, z depth)."""
    bpy.ops.mesh.primitive_cube_add(size=1.0)
    ob = bpy.context.active_object
    ob.name = name
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    # Blender local axes: x=Godot x, y=-Godot z, z=Godot y
    ob.scale = Vector((size[0], size[2], size[1]))
    ob.location = _b(center[0], center[1], center[2])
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


def bool_diff(ob, cutters, solver="EXACT"):
    cutter = join_objects(cutters, "tmp_cutter", ob.users_collection[0])
    mod = ob.modifiers.new("cut", "BOOLEAN")
    mod.operation = "DIFFERENCE"
    mod.solver = solver
    mod.object = cutter
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    try:
        bpy.ops.object.modifier_apply(modifier=mod.name)
    except Exception as exc:
        print(f"WARN boolean failed on {ob.name}: {exc}")
        ob.modifiers.remove(mod)
    bpy.data.objects.remove(cutter, do_unlink=True)


def bevel_obj(ob, width=BEVEL, segs=1):
    if width <= 0:
        return
    mod = ob.modifiers.new("bev", "BEVEL")
    mod.width = width
    mod.segments = segs
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(40)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    try:
        bpy.ops.object.modifier_apply(modifier=mod.name)
    except Exception as exc:
        print(f"WARN bevel failed on {ob.name}: {exc}")
        ob.modifiers.remove(mod)


def normalize_pivot(ob):
    me = ob.data
    if not me.vertices:
        return (0.0, 0.0, 0.0)
    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    zs = [v.co.z for v in me.vertices]
    # Godot y = Blender z; Godot z = -Blender y
    px = (min(xs) + max(xs)) * 0.5
    pz = -(min(ys) + max(ys)) * 0.5  # center of Godot z = -center(Blender y)
    py = min(zs)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for v in me.vertices:
        v.co.x -= px
        v.co.y -= (-pz)
        v.co.z -= py
    me.update()
    return (px, py, pz)


def add_collection(name):
    coll = bpy.data.collections.get(name)
    if coll is None:
        coll = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(coll)
    return coll


def finish_single(ob, coll, mesh_name, pivot_at_bottom=False, do_smooth=False):
    if do_smooth:
        smooth_by_angle(ob)
    if pivot_at_bottom:
        piv = normalize_pivot(ob)
        PIVOTS[mesh_name] = piv
        print(f"P22_PIVOT {mesh_name} = ({piv[0]:.4f}, {piv[1]:.4f}, {piv[2]:.4f})")
    ob.name = mesh_name
    ob.data.name = mesh_name + "_mesh"
    for c in list(ob.users_collection):
        if c != coll:
            c.objects.unlink(ob)
    if ob.name not in coll.objects:
        coll.objects.link(ob)
    return ob


# ══════════════════════════════════════════════════════════════════
# 墙体/洞口/窗台石通用
# ══════════════════════════════════════════════════════════════════

def side_window_centers(cfg, z0, z1):
    depth = z1 - z0
    n = cfg["side_cols"]
    w = cfg["side_w"]
    if n == 2:
        return [z0 + SIDE_MARGIN_Z + w * 0.5, z1 - SIDE_MARGIN_Z - w * 0.5]
    gap = (depth - 2 * SIDE_MARGIN_Z - n * w) / (n - 1)
    return [z0 + SIDE_MARGIN_Z + w * 0.5 + i * (w + gap) for i in range(n)]


def south_sill(x0, x1, zf, y_center, coll, name):
    sill = y_center - WIN_H * 0.5
    z_in = zf - WALL + SILL_SHIFT
    z_out = zf + SILL_OUT
    ch = CHAMFER
    sec = [
        (z_in, sill),
        (z_out - ch, sill - SILL_DROP),
        (z_out, sill - SILL_DROP - ch),
        (z_out, sill - SILL_DROP - SILL_TH + ch),
        (z_out - ch, sill - SILL_DROP - SILL_TH),
        (z_in, sill - SILL_TH),
    ]
    return prism_x(name, x0, x1, sec, coll)


def east_sill(za, zb, xout, y_center, coll, name):
    sill = y_center - WIN_H * 0.5
    x_in = xout - WALL + SILL_SHIFT
    x_out = xout + SILL_OUT
    ch = CHAMFER
    sec = [
        (x_in, sill),
        (x_out - ch, sill - SILL_DROP),
        (x_out, sill - SILL_DROP - ch),
        (x_out, sill - SILL_DROP - SILL_TH + ch),
        (x_out - ch, sill - SILL_DROP - SILL_TH),
        (x_in, sill - SILL_TH),
    ]
    return prism_z(name, za, zb, sec, coll)


def west_sill(za, zb, xmin, y_center, coll, name):
    sill = y_center - WIN_H * 0.5
    x_in = xmin + WALL - SILL_SHIFT
    x_out = xmin - SILL_OUT
    ch = CHAMFER
    sec = [
        (x_in, sill),
        (x_out + ch, sill - SILL_DROP),
        (x_out, sill - SILL_DROP - ch),
        (x_out, sill - SILL_DROP - SILL_TH + ch),
        (x_out + ch, sill - SILL_DROP - SILL_TH),
        (x_in, sill - SILL_TH),
    ]
    return prism_z(name, za, zb, sec, coll)


def hole_box(name, x0, x1, y0, y1, z0, z1, coll):
    return box_obj(name, x0, x1, y0, y1, z0, z1, coll)


# ══════════════════════════════════════════════════════════════════
# 1) 主楼 6 件外壳（pivot 底面中心，网格局部坐标；由 C# CampusLayout 派生落位）
# ══════════════════════════════════════════════════════════════════

def build_main_shell(cfg, mats):
    x0, x1, z0, z1 = body_rect(cfg)
    cx = cfg["cx"]
    zf = z1
    zc = (z0 + z1) * 0.5

    # --- south wall ---
    coll = add_collection("teach_shell_south")
    wall = box_obj("wall", x0 + WALL, x1 - WALL, 0.0, WALL_TOP, zf - WALL, zf, coll)
    cutters = []
    for off in cfg["south_off"]:
        wx = cx + off
        for ri, y in enumerate(cfg["rows"]):
            if abs(off) < 1e-4 and ri == 0:
                continue  # 1F 中柱让给大门（主楼门洞 1.2×2.4）
            cutters.append(hole_box("h", wx - WIN_W / 2, wx + WIN_W / 2, y - WIN_H / 2, y + WIN_H / 2,
                                    zf - WALL - 0.12, zf + 0.12, coll))
    cutters.append(hole_box("door", cx - DOOR_W / 2, cx + DOOR_W / 2, -0.20, DOOR_H,
                            zf - WALL - 0.12, zf + 0.12, coll))
    bool_diff(wall, cutters)
    bevel_obj(wall, BEVEL, 1)
    finishes = [finish_part(wall, mats["wall"], Z_PLAIN)]
    for off in cfg["south_off"]:
        wx = cx + off
        for ri, y in enumerate(cfg["rows"]):
            if abs(off) < 1e-4 and ri == 0:
                continue
            sill = south_sill(wx - WIN_W / 2 - 0.06, wx + WIN_W / 2 + 0.06, zf, y, coll, "sill")
            finishes.append(finish_part(sill, mats["concrete"], Z_CAP))
    # door surround (stone) 3 boxes + threshold
    ds = []
    ds.append(box_obj("dl", cx - DOOR_W / 2 - 0.18, cx - DOOR_W / 2, 0.0, DOOR_H + 0.18, zf - 0.06, zf + 0.055, coll))
    ds.append(box_obj("dr", cx + DOOR_W / 2, cx + DOOR_W / 2 + 0.18, 0.0, DOOR_H + 0.18, zf - 0.06, zf + 0.055, coll))
    ds.append(box_obj("dt", cx - DOOR_W / 2 - 0.18, cx + DOOR_W / 2 + 0.18, DOOR_H, DOOR_H + 0.18, zf - 0.06, zf + 0.075, coll))
    for d in ds:
        bevel_obj(d, 0.008, 1)
        finishes.append(finish_part(d, mats["concrete"], Z_CAP))
    south = join_objects(finishes, "teach_shell_south", coll)
    finish_single(south, coll, "teach_shell_south", pivot_at_bottom=True)

    # --- east wall ---
    coll = add_collection("teach_shell_east")
    wall = box_obj("wall", x1 - WALL, x1, 0.0, WALL_TOP, z0, z1, coll)
    cutters = []
    side_z = side_window_centers(cfg, z0, z1)
    for zc_w in side_z:
        for y in cfg["rows"]:
            cutters.append(hole_box("h", x1 - WALL - 0.12, x1 + 0.12, y - WIN_H / 2, y + WIN_H / 2,
                                    zc_w - cfg["side_w"] / 2, zc_w + cfg["side_w"] / 2, coll))
    bool_diff(wall, cutters)
    bevel_obj(wall, BEVEL, 1)
    finishes = [finish_part(wall, mats["wall"], Z_PLAIN)]
    for zc_w in side_z:
        for y in cfg["rows"]:
            sill = east_sill(zc_w - cfg["side_w"] / 2 - 0.05, zc_w + cfg["side_w"] / 2 + 0.05, x1, y, coll, "sill")
            finishes.append(finish_part(sill, mats["concrete"], Z_CAP))
    east = join_objects(finishes, "teach_shell_east", coll)
    finish_single(east, coll, "teach_shell_east", pivot_at_bottom=True)

    # --- west wall ---
    coll = add_collection("teach_shell_west")
    wall = box_obj("wall", x0, x0 + WALL, 0.0, WALL_TOP, z0, z1, coll)
    cutters = []
    for zc_w in side_z:
        for y in cfg["rows"]:
            cutters.append(hole_box("h", x0 - 0.12, x0 + WALL + 0.12, y - WIN_H / 2, y + WIN_H / 2,
                                    zc_w - cfg["side_w"] / 2, zc_w + cfg["side_w"] / 2, coll))
    bool_diff(wall, cutters)
    bevel_obj(wall, BEVEL, 1)
    finishes = [finish_part(wall, mats["wall"], Z_PLAIN)]
    for zc_w in side_z:
        for y in cfg["rows"]:
            sill = west_sill(zc_w - cfg["side_w"] / 2 - 0.05, zc_w + cfg["side_w"] / 2 + 0.05, x0, y, coll, "sill")
            finishes.append(finish_part(sill, mats["concrete"], Z_CAP))
    west = join_objects(finishes, "teach_shell_west", coll)
    finish_single(west, coll, "teach_shell_west", pivot_at_bottom=True)

    # --- north wall (solid; wing facade overlay attaches here) ---
    coll = add_collection("teach_shell_north")
    wall = box_obj("wall", x0 + WALL, x1 - WALL, 0.0, WALL_TOP, z0, z0 + WALL, coll)
    bevel_obj(wall, BEVEL, 1)
    finish_part(wall, mats["wall"], Z_PLAIN)
    finish_single(wall, coll, "teach_shell_north", pivot_at_bottom=True)

    # --- slab edges: 5 floor edge beams + roof deck + parapet + metal cap ---
    coll = add_collection("teach_slab_edges")
    parts = []
    floor_tops = [3.10, 6.20, 9.30, 12.40, 15.50]
    for i, ft in enumerate(floor_tops):
        y0b, y1b = ft - 0.25, ft
        ex = 0.018 if i > 0 else 0.030
        # beams protrude ex outside body on all sides, inside wall inner face
        beams = [
            box_obj("bf", x0 - ex, x1 + ex, y0b, y1b, z1 - 0.24, z1 + ex, coll),
            box_obj("bb", x0 - ex, x1 + ex, y0b, y1b, z0 - ex, z0 + 0.24, coll),
            box_obj("bl", x0 - ex, x0 + 0.24, y0b, y1b, z0 - ex, z1 + ex, coll),
            box_obj("br", x1 - 0.24, x1 + ex, y0b, y1b, z0 - ex, z1 + ex, coll),
        ]
        for b in beams:
            bevel_obj(b, 0.012, 1)
            parts.append(finish_part(b, mats["concrete"], Z_CAP if i == 0 else Z_PLAIN))
    # roof deck
    deck = box_obj("deck", x0 - ROOF_OVER, x1 + ROOF_OVER, WALL_TOP, ROOF_DECK_TOP,
                   z0 - ROOF_OVER, z1 + ROOF_OVER, coll)
    bevel_obj(deck, 0.012, 1)
    parts.append(finish_part(deck, mats["concrete"], Z_ROOF))
    # parapet ring (outer body+0.10, thickness 0.18)
    po = ROOF_OVER
    pt = 0.18
    par = [
        box_obj("pf", x0 - po, x1 + po, ROOF_DECK_TOP, PARAPET_TOP, z1 + po - pt, z1 + po, coll),
        box_obj("pb", x0 - po, x1 + po, ROOF_DECK_TOP, PARAPET_TOP, z0 - po, z0 - po + pt, coll),
        box_obj("pl", x0 - po, x0 - po + pt, ROOF_DECK_TOP, PARAPET_TOP, z0 - po + pt, z1 + po - pt, coll),
        box_obj("pr", x1 + po - pt, x1 + po, ROOF_DECK_TOP, PARAPET_TOP, z0 - po + pt, z1 + po - pt, coll),
    ]
    for b in par:
        bevel_obj(b, 0.012, 1)
        parts.append(finish_part(b, mats["wall"], Z_PLAIN))
    # metal cap ring (outer body+0.12, thickness 0.24, y16.17..16.20)
    co = CAP_OVER
    ct = 0.24
    caps = [
        box_obj("cf", x0 - co, x1 + co, PARAPET_TOP, CAP_TOP, z1 + po - 0.04, z1 + co, coll),
        box_obj("cb", x0 - co, x1 + co, PARAPET_TOP, CAP_TOP, z0 - co, z0 - po + 0.04, coll),
        box_obj("cl", x0 - co, x0 - po + 0.04, PARAPET_TOP, CAP_TOP, z0 - po + 0.04, z1 + po - 0.04, coll),
        box_obj("cr", x1 + po - 0.04, x1 + co, PARAPET_TOP, CAP_TOP, z0 - po + 0.04, z1 + po - 0.04, coll),
    ]
    for b in caps:
        bevel_obj(b, 0.008, 1)
        parts.append(finish_part(b, mats["metal"], Z_METAL))
    slab = join_objects(parts, "teach_slab_edges", coll)
    finish_single(slab, coll, "teach_slab_edges", pivot_at_bottom=True)

    # --- canopy: plinth ring + shallow front canopy + two corbels + 2 low steps ---
    coll = add_collection("teach_canopy")
    parts = []
    # plinth strips around body: outer protrude 0.085 (inside side/back margins)
    po_pl = 0.085
    # front plinth split around door ±(0.6+0.16)
    dgap = DOOR_W * 0.5 + 0.16
    plinth_parts = [
        ("plF_L", x0 - po_pl, cx - dgap, z1, z1 + po_pl),
        ("plF_R", cx + dgap, x1 + po_pl, z1, z1 + po_pl),
        ("plB", x0 - po_pl, x1 + po_pl, z0 - po_pl, z0),
        ("plL", x0 - po_pl, x0, z0, z1),
        ("plR", x1, x1 + po_pl, z0, z1),
    ]
    for nm, ax0, ax1, az0, az1 in plinth_parts:
        b = box_obj(nm, ax0, ax1, 0.0, 0.56, az0, az1, coll)
        bevel_obj(b, 0.015, 1)
        parts.append(finish_part(b, mats["plinth"], Z_PLINTH))
    # front shallow canopy slab: width = 2*dgap + 0.96, depth from wall z1-0.06 to z1+0.52
    cw = 2 * dgap + 0.96
    cx0, cx1 = cx - cw / 2, cx + cw / 2
    cz0, cz1 = z1 - 0.06, z1 + 0.52
    can = box_obj("can", cx0, cx1, 2.78, 3.04, cz0, cz1, coll)
    bevel_obj(can, 0.018, 1)
    parts.append(finish_part(can, mats["concrete"], Z_CAP))
    # drip trim at front lip (stays below frozen z max)
    lip = box_obj("lip", cx0 - 0.02, cx1 + 0.02, 3.04, 3.105, cz1 - 0.06, cz1 + 0.02, coll)
    bevel_obj(lip, 0.01, 1)
    parts.append(finish_part(lip, mats["concrete"], Z_CAP))
    # two corbels
    for sx in (-1, 1):
        bx = cx + sx * (dgap + 0.12)
        cor = box_obj("cor", bx - 0.11, bx + 0.11, 2.30, 2.80, z1 - 0.02, z1 + 0.46, coll)
        # simple wedge top bevel look: add a smaller lower block
        bevel_obj(cor, 0.02, 1)
        parts.append(finish_part(cor, mats["concrete"], Z_CAP))
    # two low steps on frozen ground in front of door (no collision; y 0..0.035/0.065)
    for i, (dz0, dz1, top) in enumerate([(z1 + 0.42, z1 + 0.505, 0.065), (z1 + 0.505, z1 + 0.54, 0.035)]):
        st = box_obj("step", cx - DOOR_W / 2 - 0.34, cx + DOOR_W / 2 + 0.34, 0.0, top, dz0, dz1, coll)
        parts.append(finish_part(st, mats["concrete"], Z_CAP))
    canopy = join_objects(parts, "teach_canopy", coll)
    finish_single(canopy, coll, "teach_canopy", pivot_at_bottom=True)


# ══════════════════════════════════════════════════════════════════
# 2) 2/3 号楼单壳（世界坐标烘死，挂 TeachingBuilding2/3）
# ══════════════════════════════════════════════════════════════════

def build_tb_shell(cfg, mat_s58, coll):
    x0, x1, z0, z1 = body_rect(cfg)
    cx = cfg["cx"]
    zf = z1
    parts = []

    def add(ob, zone, bev=0.0):
        if bev > 0:
            bevel_obj(ob, bev, 1)
        finish_part(ob, mat_s58, zone)
        parts.append(ob)

    # south wall with 4 rows windows + door
    wall = box_obj("s", x0 + WALL, x1 - WALL, 0.0, WALL_TOP, zf - WALL, zf, coll)
    cutters = []
    for off in cfg["south_off"]:
        wx = cx + off
        for y in cfg["rows"]:
            cutters.append(hole_box("h", wx - WIN_W / 2, wx + WIN_W / 2, y - WIN_H / 2, y + WIN_H / 2,
                                    zf - WALL - 0.12, zf + 0.12, coll))
    cutters.append(hole_box("door", cx - DOOR_W / 2, cx + DOOR_W / 2, -0.20, DOOR_H,
                            zf - WALL - 0.12, zf + 0.12, coll))
    bool_diff(wall, cutters)
    add(wall, Z_PLAIN, BEVEL)
    for off in cfg["south_off"]:
        wx = cx + off
        for y in cfg["rows"]:
            add(south_sill(wx - WIN_W / 2 - 0.06, wx + WIN_W / 2 + 0.06, zf, y, coll, "sill"), Z_CAP)

    # side walls
    side_z = side_window_centers(cfg, z0, z1)
    for sx, is_east in ((x1, True), (x0, False)):
        hx0, hx1 = (sx - WALL, sx) if is_east else (sx, sx + WALL)
        wall = box_obj("s", hx0, hx1, 0.0, WALL_TOP, z0, z1, coll)
        cutters = []
        for zc_w in side_z:
            for y in cfg["rows"]:
                cutters.append(hole_box("h", hx0 - 0.12, hx1 + 0.12, y - WIN_H / 2, y + WIN_H / 2,
                                        zc_w - cfg["side_w"] / 2, zc_w + cfg["side_w"] / 2, coll))
        bool_diff(wall, cutters)
        add(wall, Z_PLAIN, BEVEL)
        for zc_w in side_z:
            for y in cfg["rows"]:
                if is_east:
                    add(east_sill(zc_w - cfg["side_w"] / 2 - 0.05, zc_w + cfg["side_w"] / 2 + 0.05, x1, y, coll, "sill"), Z_CAP)
                else:
                    add(west_sill(zc_w - cfg["side_w"] / 2 - 0.05, zc_w + cfg["side_w"] / 2 + 0.05, x0, y, coll, "sill"), Z_CAP)

    # north wall
    wall = box_obj("n", x0 + WALL, x1 - WALL, 0.0, WALL_TOP, z0, z0 + WALL, coll)
    add(wall, Z_PLAIN, BEVEL)

    # interior floor slab (character shell)
    floor = box_obj("floor", x0 + WALL, x1 - WALL, 0.0, 0.008, z0 + WALL, zf - WALL, coll)
    add(floor, Z_PLINTH)

    # plinth ring protrude 0.085 (front split around door)
    po = 0.085
    dgap = DOOR_W * 0.5 + 0.16
    for nm, ax0, ax1, az0, az1 in [
        ("plF_L", x0 - po, cx - dgap, zf, zf + po), ("plF_R", cx + dgap, x1 + po, zf, zf + po),
        ("plB", x0 - po, x1 + po, z0 - po, z0), ("plL", x0 - po, x0, z0, zf), ("plR", x1, x1 + po, z0, zf)]:
        add(box_obj(nm, ax0, ax1, 0.0, 0.56, az0, az1, coll), Z_PLINTH, 0.015)

    # two belts (floor-line) y 3.1, 6.2, 9.3, 12.4 around body (protrude 0.075)
    for ft in (3.10, 6.20, 9.30, 12.40):
        ex = 0.075
        y0b, y1b = ft - 0.18, ft
        add(box_obj("bf", x0 - ex, x1 + ex, y0b, y1b, zf - 0.16, zf + ex, coll), Z_CAP, 0.008)
        add(box_obj("bb", x0 - ex, x1 + ex, y0b, y1b, z0 - ex, z0 + 0.16, coll), Z_PLAIN, 0.008)
        add(box_obj("bl", x0 - ex, x0 + 0.16, y0b, y1b, z0, zf, coll), Z_PLAIN, 0.008)
        add(box_obj("br", x1 - 0.16, x1 + ex, y0b, y1b, z0, zf, coll), Z_PLAIN, 0.008)

    # corner pilasters: 4 corners, protrude 0.06, 0.28 width, y0.56..15.74 (corner L)
    cp = 0.06
    cw = 0.28
    for ax0, ax1 in ((x0 - cp, x0 - cp + cw), (x1 + cp - cw, x1 + cp)):
        for az0, az1 in ((z0 - cp, z0 - cp + cw), (zf + cp - cw, zf + cp)):
            add(box_obj("pil", ax0, ax1, 0.56, 15.74, az0, az1, coll), Z_PLAIN, 0.008)

    # door surround (stone) + keystone + threshold
    ds = []
    ds.append(box_obj("dl", cx - DOOR_W / 2 - 0.18, cx - DOOR_W / 2, 0.0, DOOR_H + 0.18, zf - 0.06, zf + 0.055, coll))
    ds.append(box_obj("dr", cx + DOOR_W / 2, cx + DOOR_W / 2 + 0.18, 0.0, DOOR_H + 0.18, zf - 0.06, zf + 0.055, coll))
    ds.append(box_obj("dt", cx - DOOR_W / 2 - 0.18, cx + DOOR_W / 2 + 0.18, DOOR_H, DOOR_H + 0.18, zf - 0.06, zf + 0.075, coll))
    for d in ds:
        add(d, Z_CAP, 0.008)
    key = box_obj("key", cx - 0.16, cx + 0.16, DOOR_H + 0.06, DOOR_H + 0.30, zf, zf + 0.10, coll)
    add(key, Z_CAP, 0.01)
    th = box_obj("thr", cx - DOOR_W / 2 - 0.02, cx + DOOR_W / 2 + 0.02, 0.0, 0.02, zf - WALL, zf + 0.03, coll)
    add(th, Z_PLINTH)

    # roof deck + parapet + cap (same as main, slightly lower wall uses WALL_TOP)
    po_r = ROOF_OVER
    pt = 0.18
    add(box_obj("deck", x0 - po_r, x1 + po_r, WALL_TOP, ROOF_DECK_TOP, z0 - po_r, z1 + po_r, coll), Z_ROOF, 0.012)
    for nm, ax0, ax1, az0, az1 in [
        ("pf", x0 - po_r, x1 + po_r, z1 + po_r - pt, z1 + po_r),
        ("pb", x0 - po_r, x1 + po_r, z0 - po_r, z0 - po_r + pt),
        ("pl", x0 - po_r, x0 - po_r + pt, z0 - po_r + pt, z1 + po_r - pt),
        ("pr", x1 + po_r - pt, x1 + po_r, z0 - po_r + pt, z1 + po_r - pt)]:
        add(box_obj(nm, ax0, ax1, ROOF_DECK_TOP, PARAPET_TOP, az0, az1, coll), Z_PLAIN, 0.012)
    co = CAP_OVER
    for nm, ax0, ax1, az0, az1 in [
        ("cf", x0 - co, x1 + co, z1 + po_r - 0.04, z1 + co),
        ("cb", x0 - co, x1 + co, z0 - co, z0 - po_r + 0.04),
        ("cl", x0 - co, x0 - po_r + 0.04, z0 - po_r + 0.04, z1 + po_r - 0.04),
        ("cr", x1 + po_r - 0.04, x1 + co, z0 - po_r + 0.04, z1 + po_r - 0.04)]:
        add(box_obj(nm, ax0, ax1, PARAPET_TOP, CAP_TOP, az0, az1, coll), Z_CAP, 0.006)

    shell = join_objects(parts, cfg["name"], coll)
    finish_single(shell, coll, cfg["name"], pivot_at_bottom=False)
    return shell


def lathe_y_mesh(profile, sides=14, centre=(0, 0, 0)):
    cx, cy, cz = centre
    n = len(profile)
    verts = []
    for r, y in profile:
        for k in range(sides):
            a = 2 * math.pi * k / sides
            verts.append(_b(cx + r * math.cos(a), cy + y, cz + r * math.sin(a)))
    faces = []
    for i in range(n - 1):
        for k in range(sides):
            k2 = (k + 1) % sides
            faces.append((i * sides + k, i * sides + k2, (i + 1) * sides + k2, (i + 1) * sides + k))
    return verts, faces


def build_pillar(index, p, mat, coll):
    prof = [
        (0.255, -1.78), (0.255, -1.72), (0.225, -1.62), (0.215, -1.45),
        (0.195, -0.30), (0.182, 0.80), (0.172, 1.62), (0.190, 1.70),
        (0.215, 1.74), (0.215, 1.82), (0.205, 1.86), (0.185, 1.90),
        (0.160, 1.92), (0.140, 1.96),
    ]
    verts, faces = lathe_y_mesh(prof, 14)
    cb = new_mesh_object(f"Pillar_{index}_{p}", verts, faces, coll)
    # cap faces
    bm = bmesh.new()
    bm.from_mesh(cb.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(cb.data)
    bm.free()
    finish_part(cb, mat, Z_PLAIN)
    smooth_by_angle(cb, 38.0)
    cb.name = f"Pillar_{index}_{p}"
    cb.data.name = f"Pillar_{index}_{p}_mesh"
    return cb


def build_porch_mesh(name, boxes, mat, zone, coll, bevel=0.008):
    """boxes: list of (center, size) in local Godot coords."""
    parts = []
    for i, (center, size) in enumerate(boxes):
        ob = add_box_prim(center, size, coll, name + "_b")
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        bevel_obj(ob, bevel, 1)
        finish_part(ob, mat, zone)
        parts.append(ob)
    ob = join_objects(parts, name, coll)
    ob.name = name
    ob.data.name = name + "_mesh"
    return ob


# ══════════════════════════════════════════════════════════════════
# 3) teach_facade_extra (6 mesh, exact 796 tris)
# ══════════════════════════════════════════════════════════════════

def build_facade_extra(mats):
    cfg = BUILDINGS["HUI"]
    x0, x1, z0, z1 = body_rect(cfg)
    cx = cfg["cx"]
    zf = z1
    coll = add_collection("teach_facade_extra")
    by_mat = {}

    def add_box(mat_name, name, center, size, bevel=0.0):
        ob = add_box_prim(center, size, coll, name)
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        bpy.context.view_layer.update()
        bpy.ops.object.select_all(action="DESELECT")
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
        # move vertices to world Godot coords by applying loc (uses Blender location)
        # object location = _b(center); transform_apply(location=True) bakes into mesh
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        if bevel > 0:
            bevel_obj(ob, bevel, 1)
        assign_uv(ob, Z_PLAIN)
        by_mat.setdefault(mat_name, []).append(ob)

    def add_cyl(mat_name, name, center, radius, height, verts=12):
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=height)
        ob = bpy.context.active_object
        for c in list(ob.users_collection):
            c.objects.unlink(ob)
        coll.objects.link(ob)
        ob.location = _b(center[0], center[1], center[2])
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        assign_uv(ob, Z_PLAIN)
        by_mat.setdefault(mat_name, []).append(ob)

    # 1) Parapet: 1 box = 12 tris (AUD-807: Parapet+Concrete+AntennaIron = 60 面不变)
    add_box("Vis_TeachParapet", "p1", (cx, 15.96, zf - 0.04), (23.60, 0.24, 0.16))
    # 2) ParapetShadow: 1 box = 12 tris
    add_box("Vis_TeachParapetShadow", "ps1", (cx, 15.72, zf + 0.02), (23.60, 0.16, 0.05))
    # 3) BrickBase: 4 boxes (=48 tris)
    add_box("Vis_TeachBrickBase", "bb1", (cx - 6.45, 0.575, zf + 0.045), (10.90, 1.15, 0.09))
    add_box("Vis_TeachBrickBase", "bb2", (cx + 6.45, 0.575, zf + 0.045), (10.90, 1.15, 0.09))
    add_box("Vis_TeachBrickBase", "bb3", (cx - 0.71, 1.15, zf + 0.03), (0.22, 2.30, 0.06))
    add_box("Vis_TeachBrickBase", "bb4", (cx + 0.71, 1.15, zf + 0.03), (0.22, 2.30, 0.06))
    # 4) Concrete: 1 box (=12 tris) canopy drip
    add_box("Vis_TeachConcrete", "c1", (cx, 2.82, zf + 0.47), (8.40, 0.20, 0.08))
    # 5) AntennaIron: 3 boxes (=36 tris) compact top <=16.2, z <= frozen max
    add_box("Vis_TeachAntennaIron", "a1", (cx - 8.8, 15.65, zf + 0.055), (0.10, 1.08, 0.06))
    add_box("Vis_TeachAntennaIron", "a2", (cx - 8.8, 15.84, zf + 0.055), (0.86, 0.06, 0.05))
    add_box("Vis_TeachAntennaIron", "a3", (cx - 8.8, 15.48, zf + 0.055), (0.56, 0.05, 0.05))
    # 6) TowerStone: 49 boxes + 2 x 12-gon pipes = 49*12 + 2*44 = 676 tris
    old_cx = -14.0
    old_zf = -54.0
    zscale = 0.29

    def tx(x):
        return x + (cx - old_cx)

    def tz(z):
        return zf + (z - old_zf) * zscale

    ts_count = 0

    def ts_box(name, center, size, bevel=0.0):
        nonlocal ts_count
        c = (tx(center[0]), center[1], tz(center[2]))
        s = (size[0], size[1], size[2] * zscale)
        add_box("Vis_TeachTowerStone", name, c, s, bevel)
        ts_count += 1

    # 1 top cornice base + 2 corner columns + 2 caps + 2 cornice bars = 7
    ts_box("ts1", (-14, 15.0, -53.75), (23.6, 0.2, 0.5))
    for sx in (-1, 1):
        ts_box("ts2", (old_cx + sx * 11.55, 7.5, -53.95), (0.50, 15.0, 0.35))
        ts_box("ts3", (old_cx + sx * 11.55, 14.9, -53.92), (0.65, 0.35, 0.42))
    ts_box("ts4", (-14, 15.15, -53.95), (13.0, 0.3, 0.3))
    ts_box("ts5", (-14, 15.15, -53.95), (14.6, 0.2, 0.2))
    # 4 vertical strips = 11
    for x in (-22.0, -19.0, -9.0, -6.0):
        ts_box("ts6", (x, 10.6, -53.92), (0.50, 8.8, 0.14))
    # 8 window bands (4 columns x top/bottom) = 19
    for x in (-22.0, -19.0, -9.0, -6.0):
        ts_box("ts7", (x, 4.40, -53.95), (2.40, 0.12, 0.10))
        ts_box("ts8", (x, 13.40, -53.95), (2.40, 0.12, 0.10))
    # clock bands 2 = 21
    ts_box("ts11", (-14, 3.65, -53.97), (2.8, 0.18, 0.12))
    ts_box("ts12", (-14, 3.85, -53.97), (2.8, 0.18, 0.12))
    # door pilasters 2 = 23
    ts_box("ts13", (-14.71, 1.55, -53.95), (0.22, 2.90, 0.10))
    ts_box("ts14", (-13.29, 1.55, -53.95), (0.22, 2.90, 0.10))
    # sign 5 = 28
    ts_box("ts15", (-14, 3.20, -53.90), (2.30, 2.00, 0.14))
    ts_box("ts16", (-14, 3.55, -53.80), (2.05, 0.12, 0.08))
    ts_box("ts17", (-14, 3.10, -53.80), (2.05, 0.12, 0.08))
    ts_box("ts18", (-14.98, 3.33, -53.80), (0.10, 0.65, 0.08))
    ts_box("ts19", (-13.02, 3.33, -53.80), (0.10, 0.65, 0.08))
    # guide plaques 5 = 33
    ts_box("ts20", (-20.0, 6.0, -53.92), (1.0, 0.5, 0.12))
    ts_box("ts21", (-8.0, 6.0, -53.92), (1.0, 0.5, 0.12))
    ts_box("ts22", (-20.0, 9.3, -53.92), (1.0, 0.5, 0.12))
    ts_box("ts23", (-8.0, 9.3, -53.92), (1.0, 0.5, 0.12))
    ts_box("ts24", (-14.0, 11.4, -53.92), (1.6, 0.6, 0.12))
    # wall lamps 4 = 37
    for lx in (-17.8, -10.2):
        ts_box("ts25", (lx, 5.20, -53.88), (0.22, 0.38, 0.16))
        ts_box("ts26", (lx, 4.95, -53.92), (0.12, 0.30, 0.12))
    # cable strips 2 = 39
    ts_box("ts27", (-21.0, 7.5, -53.92), (0.12, 11.5, 0.10))
    ts_box("ts28", (-7.0, 7.5, -53.92), (0.12, 11.5, 0.10))
    # pipe hoppers / bases 4 = 43
    for hx in (-22.6, -5.4):
        ts_box("ts29", (hx, 15.0, -53.80), (0.42, 0.42, 0.30))
        ts_box("ts30", (hx, 1.05, -53.80), (0.42, 0.42, 0.30))
    # extra 6 trims: 2 roof blocks + 2 corner accents + 2 spandrel brackets = 49
    for sx in (-1, 1):
        ts_box("ts31", (old_cx + sx * 5.0, 15.10, -53.90), (0.80, 0.25, 0.35))
        ts_box("ts32", (old_cx + sx * 11.25, 2.20, -53.90), (0.25, 0.90, 0.20))
        ts_box("ts33", (old_cx + sx * 2.0, 14.40, -53.90), (0.40, 0.30, 0.18))
    add_cyl("Vis_TeachTowerStone", "pipeL", (tx(-22.6), 8.42, tz(-53.86)), 0.11, 14.55)
    add_cyl("Vis_TeachTowerStone", "pipeR", (tx(-5.4), 8.42, tz(-53.86)), 0.11, 14.55)
    print(f"P22_EXTRA TowerStone boxes={ts_count} cyl=2 tris_expect={ts_count * 12 + 88}")
    assert ts_count == 49, ts_count

    extra_mat = new_material("teach_facade_extra_tmp", (0.6, 0.6, 0.58))
    for mat_name, objs in by_mat.items():
        for o in objs:
            o.data.materials.clear()
            o.data.materials.append(extra_mat)
        ob = join_objects(objs, mat_name, coll)
        ob.name = mat_name
        ob.data.name = f"{mat_name}_mesh"
    return coll


# ══════════════════════════════════════════════════════════════════
# 4) teach_wing_facade (8 mesh, exact 5892 tris) + teach_wing_glass_s59 (828 tris)
# ══════════════════════════════════════════════════════════════════

WING_ROWS = [2.6, 6.2, 9.8, 13.4]
WING_COL_OFF = [0.75, 2.30, 3.85, 5.40, 6.95, 8.50, 10.05]
WING_W = 1.05
WING_H = 1.8


def wing_window_positions():
    cfg = BUILDINGS["HUI"]
    cx = cfg["cx"]
    starts = [cx - 11.4, cx + 0.5]
    out = []
    for start in starts:
        for off in WING_COL_OFF:
            for y in WING_ROWS:
                out.append((start + off, y))
    return out


def build_wing_facade(mats, coll):
    cfg = BUILDINGS["HUI"]
    x0, x1, z0, z1 = body_rect(cfg)
    cx = cfg["cx"]
    zN = z0  # north wall outer face (0.55)
    wins = wing_window_positions()
    assert len(wins) == 56

    # helper to create grouped boxes
    grouped = {k: [] for k in ["LinkDeck", "WingAc", "WingBand", "WingFrame", "WingPier", "WingSeam", "WingSill", "WingWall"]}

    def add(g, center, size):
        grouped[g].append((center, size))

    # Wall (2)
    for start in [cx - 11.4, cx + 0.5]:
        add("WingWall", (start + 5.45, 7.60, zN - 0.015), (10.90, 15.20, 0.030))

    # Band (17): 2 top caps + 2 base bands + 3 belts/wing (6) + 2 full-width + 5 center lintels
    for start in [cx - 11.4, cx + 0.5]:
        add("WingBand", (start + 5.45, 15.30, zN - 0.08), (11.20, 0.22, 0.12))
        add("WingBand", (start + 5.45, 0.27, zN - 0.07), (10.90, 0.50, 0.10))
        for by in (4.40, 8.00, 11.60):
            add("WingBand", (start + 5.45, by, zN - 0.065), (10.82, 0.12, 0.09))
    for by in (4.40, 11.60):
        add("WingBand", (cx, by, zN - 0.10), (0.96, 0.12, 0.08))
    for i, ly in enumerate((8.0, 8.55, 9.1, 12.0, 12.55)):
        add("WingBand", (cx, ly, zN - 0.10), (0.96, 0.16, 0.08))

    # Pier (19): 12 between columns + 4 outer edge + 2 inner edge + 1 center post
    for start in [cx - 11.4, cx + 0.5]:
        cols = [start + o for o in WING_COL_OFF]
        for a, b in zip(cols[:-1], cols[1:]):
            add("WingPier", ((a + b) * 0.5, 7.75, zN - 0.08), (0.26, 14.50, 0.10))
        add("WingPier", (start + 0.10, 7.6, zN - 0.08), (0.22, 15.0, 0.12))
        add("WingPier", (start + 10.80, 7.6, zN - 0.08), (0.22, 15.0, 0.12))
        inner_x = start + 0.5 if start < cx else start + 10.4
        add("WingPier", (inner_x, 7.6, zN - 0.08), (0.14, 15.0, 0.10))
    add("WingPier", (cx, 7.60, zN - 0.09), (0.30, 15.20, 0.10))

    # Frame (284): 5 per window =280 + 4 corner strips
    for (wx, wy) in wins:
        add("WingFrame", (wx - 0.52, wy, zN - 0.075), (0.09, 1.86, 0.06))
        add("WingFrame", (wx + 0.52, wy, zN - 0.075), (0.09, 1.86, 0.06))
        add("WingFrame", (wx, wy + 0.845, zN - 0.075), (1.13, 0.09, 0.06))
        add("WingFrame", (wx, wy - 0.845, zN - 0.075), (1.13, 0.09, 0.06))
        add("WingFrame", (wx, wy + 0.94, zN - 0.085), (1.28, 0.12, 0.07))
    for sx in [cx - 11.15, cx - 0.75, cx + 0.75, cx + 11.15]:
        add("WingFrame", (sx, 7.6, zN - 0.075), (0.06, 14.80, 0.05))

    # Sill (64): 56 sills + 8 extra ledges
    for (wx, wy) in wins:
        add("WingSill", (wx, wy - 0.90, zN - 0.095), (1.25, 0.10, 0.10))
    for i, (wx, wy) in enumerate(wins[:8]):
        add("WingSill", (wx, wy + 1.02, zN - 0.08), (1.20, 0.08, 0.08))

    # Seam (78): 56 dark panes + 15 vertical seam strips + 7 horizontal
    for (wx, wy) in wins:
        add("WingSeam", (wx, wy, zN - 0.045), (0.95, 1.70, 0.02))
    vertical_x = [cx - 11.28, cx - 0.62, cx + 0.62, cx + 11.28]
    for start in [cx - 11.4, cx + 0.5]:
        cols = [start + o for o in WING_COL_OFF]
        for a, b in zip(cols[:-1], cols[1:]):
            vertical_x.append((a + b) * 0.5)
    vertical_x = vertical_x[:15]
    assert len(vertical_x) == 15
    for sx in vertical_x:
        add("WingSeam", (sx, 7.6, zN - 0.055), (0.04, 14.80, 0.02))
    for by in (4.40, 5.2, 8.0, 8.8, 10.4, 11.6, 14.6):
        add("WingSeam", (cx, by, zN - 0.055), (0.96 if abs(by - 8.8) < 0.1 or abs(by - 10.4) < 0.1 else 22.8, 0.04, 0.02))

    # Ac (23): 8 units under bottom windows + 6 louvers + 4 pipes/hoppers + 5 vents
    for start in [cx - 11.4, cx + 0.5]:
        for col_i in (0, 2, 4, 6):
            wx = start + WING_COL_OFF[col_i]
            add("WingAc", (wx, 1.15, zN - 0.07), (0.78, 0.50, 0.16))
    for i in range(6):
        add("WingAc", (cx, 8.25 + i * 0.11, zN - 0.075), (0.60, 0.05, 0.05))
    for sx in (cx - 11.32, cx + 11.32):
        add("WingAc", (sx, 7.5, zN - 0.06), (0.10, 14.60, 0.08))
    for sx in (cx - 10.95, cx + 10.95):
        add("WingAc", (sx, 14.80, zN - 0.075), (0.18, 0.25, 0.12))
    for i, (vx, vy) in enumerate([(cx - 6.2, 1.15), (cx + 6.2, 1.15), (cx - 10.3, 9.4), (cx + 10.3, 9.4), (cx, 14.7)]):
        add("WingAc", (vx, vy, zN - 0.07), (0.50, 0.70, 0.08))

    # LinkDeck (4): center medallion frame
    add("LinkDeck", (cx, 12.35, zN - 0.075), (0.85, 0.18, 0.10))
    add("LinkDeck", (cx, 8.55, zN - 0.075), (0.85, 0.18, 0.10))
    add("LinkDeck", (cx - 0.36, 10.45, zN - 0.075), (0.16, 2.0, 0.10))
    add("LinkDeck", (cx + 0.36, 10.45, zN - 0.075), (0.16, 2.0, 0.10))

    expect = {"LinkDeck": 4, "WingAc": 23, "WingBand": 17, "WingFrame": 284,
              "WingPier": 19, "WingSeam": 78, "WingSill": 64, "WingWall": 2}
    for k, v in expect.items():
        got = len(grouped[k])
        print(f"P22_WING {k} boxes={got} expect={v}")
        assert got == v, f"{k} boxes {got} != {v}"

    for g, boxes in grouped.items():
        mat_name = "Vis_TeachLinkDeck" if g == "LinkDeck" else f"Vis_{g}"
        objs = []
        for i, (center, size) in enumerate(boxes):
            ob = add_box_prim(center, size, coll, f"{mat_name}_{i}")
            bpy.context.view_layer.objects.active = ob
            bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
            objs.append(ob)
        ob = join_objects(objs, mat_name, coll)
        ob.data.materials.clear()
        ob.data.materials.append(mats[g])
        ob.name = mat_name
        ob.data.name = f"{mat_name}_mesh"


def build_wing_glass(mat_glass, coll):
    cfg = BUILDINGS["HUI"]
    x0, x1, z0, z1 = body_rect(cfg)
    cx = cfg["cx"]
    zN = z0
    wins = wing_window_positions()
    boxes = []
    for (wx, wy) in wins:
        boxes.append(((wx, wy, zN - 0.065), (0.92, 1.64, 0.02)))
    # 12 small accent panes under bottom-row alternate windows (6 per wing)
    for start in [cx - 11.4, cx + 0.5]:
        for i, col_i in enumerate((1, 3, 5)):
            wx = start + WING_COL_OFF[col_i]
            boxes.append(((wx, 1.18, zN - 0.065), (0.30, 0.40, 0.02)))
        for i, col_i in enumerate((1, 3, 5)):
            wx = start + WING_COL_OFF[col_i]
            boxes.append(((wx, 0.75, zN - 0.065), (0.30, 0.40, 0.02)))
    # 1 center medallion pane
    boxes.append(((cx, 10.45, zN - 0.065), (0.56, 1.60, 0.02)))
    assert len(boxes) == 69, len(boxes)
    objs = []
    for i, (center, size) in enumerate(boxes):
        ob = add_box_prim(center, size, coll, f"glass_{i}")
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        assign_box_uv_godot(ob, Z_PLAIN)
        ob.data.materials.clear()
        ob.data.materials.append(mat_glass)
        objs.append(ob)
    ob = join_objects(objs, "teach_wing_glass_s59", coll)
    ob.data.materials.clear()
    ob.data.materials.append(mat_glass)
    ob.name = "teach_wing_glass_s59"
    ob.data.name = "teach_wing_glass_s59_mesh"
    print("P22_GLASS boxes=69")


# ══════════════════════════════════════════════════════════════════
# 5) teach_roof_equip (compact 1.2m, pivot bottom centre)
# ══════════════════════════════════════════════════════════════════

def build_roof_equip(mats):
    coll = add_collection("teach_roof_equip")
    parts = []
    # base block at y0..0.14
    base = box_center_size("rb", (0, 0.07, 0), (0.36, 0.14, 0.28), coll)
    bevel_obj(base, 0.015, 1)
    parts.append(finish_part(base, mats["metal"], Z_METAL))
    # mast y0.14..1.10
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.035, depth=0.96)
    mast = bpy.context.active_object
    for c in list(mast.users_collection):
        c.objects.unlink(mast)
    coll.objects.link(mast)
    mast.location = _b(0, 0.62, 0)
    bpy.context.view_layer.objects.active = mast
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    parts.append(finish_part(mast, mats["metal"], Z_METAL))
    # 3 crossbars within top 1.2
    for y, w in ((1.04, 0.80), (0.88, 0.60), (0.72, 0.44)):
        bar = box_center_size("bar", (0, y, 0), (w, 0.035, 0.035), coll)
        parts.append(finish_part(bar, mats["metal"], Z_METAL))
    ob = join_objects(parts, "teach_roof_equip", coll)
    finish_single(ob, coll, "teach_roof_equip", pivot_at_bottom=True)
    return ob


# ══════════════════════════════════════════════════════════════════
# main
# ══════════════════════════════════════════════════════════════════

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
        "plinth": new_material("teach_plinth", (0.40, 0.40, 0.39)),
        "metal": new_material("teach_metal", (0.45, 0.43, 0.40)),
        "s58": new_material("teach_s58", (0.72, 0.68, 0.60)),
    }
    solid_colors = {
        "LinkDeck": (0.42, 0.43, 0.45), "WingAc": (0.68, 0.68, 0.66),
        "WingBand": (0.66, 0.63, 0.58), "WingFrame": (0.48, 0.46, 0.42),
        "WingPier": (0.74, 0.72, 0.67), "WingSeam": (0.16, 0.18, 0.22),
        "WingSill": (0.70, 0.68, 0.63), "WingWall": (0.78, 0.75, 0.70),
    }
    for k, c in solid_colors.items():
        mats[k] = new_material(f"teach_wing_{k}", c)
    mats["glass"] = new_material("b2_facade_s59_glass", (0.40, 0.55, 0.68))

    # main shell
    build_main_shell(BUILDINGS["HUI"], mats)

    # TB23 kit
    tb_coll = add_collection("teach_tb23_real_s58")
    build_tb_shell(BUILDINGS["HONG"], mats["s58"], tb_coll)
    build_tb_shell(BUILDINGS["TENG"], mats["s58"], tb_coll)
    for index, key in ((2, "HONG"), (3, "TENG")):
        for p in (-1, 0, 1):
            build_pillar(index, p, mats["s58"], tb_coll)
    # 16 porch trim meshes (8 per building: 3 ColBase, 3 ColCap, 1 PorchRoof, 1 NamePlaque)
    trim_material = new_material("teach_porch_trim_p22", (0.60, 0.58, 0.54))
    for index in (2, 3):
        for p in (-1, 0, 1):
            build_porch_mesh(f"ColBase_{index}_{p}", [((0, 0.17, 0), (0.72, 0.34, 0.72))],
                             trim_material, Z_PLINTH, tb_coll, 0.012)
            build_porch_mesh(f"ColCap_{index}_{p}", [((0, 0.09, 0), (0.65, 0.18, 0.65))],
                             trim_material, Z_CAP, tb_coll, 0.010)
        roof_boxes = [
            ((0, 0.19, 0), (8.40, 0.22, 0.65)),
            ((0, 0.07, 0), (8.20, 0.14, 0.55)),
            ((0, 0.27, -0.10), (8.60, 0.06, 0.42)),
        ]
        build_porch_mesh(f"PorchRoof_{index}", roof_boxes, trim_material, Z_CAP, tb_coll, 0.010)
        build_porch_mesh(f"NamePlaque_TB{index}", [((0, 0.425, 0), (2.10, 0.85, 0.06))],
                         trim_material, HOUSE_ZONE["wood"], tb_coll, 0.008)

    # facade extra, wing facade, wing glass, roof equip
    build_facade_extra(mats)
    wing_coll = add_collection("teach_wing_facade")
    build_wing_facade(mats, wing_coll)
    glass_coll = add_collection("teach_wing_glass_s59")
    build_wing_glass(mats["glass"], glass_coll)
    build_roof_equip(mats)

    # 所有导出网格先三角化，避免 glTF 导出缺切线（法线贴图/共享图集需要切线）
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
    print("P22_BLEND_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    sys.exit(main())
