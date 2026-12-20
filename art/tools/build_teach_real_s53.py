"""S53（2026-12-20）教学楼 1F 门廊两件资产 Blender 真模升级：teach_canopy + teach_porch_trim。

产物（2 个集合，导出到既有 GLB 路径，--no-tex）：

- teach_canopy（assets/art/models/teach/teach_canopy.glb，局部原点 = 锚点
  (-14.0, 0.0, -58.62)，世界包围盒口径不变：x[-26.09,-1.91] / y[0,3.07] / z[-66.09,-51.15]）：
  混凝土件（材质槽 teach_concrete）：雨棚板 + 前檐口滴水线 + 檐沟圆管 + 底板 + 3 道底板檩条 +
  双柱（柱础/线脚座/收分柱身/柱颈/挑出柱帽/三角牛腿）+ 3 级台阶（圆鼻踏面）+ 两侧台阶颊墙；
  勒脚件（材质槽 teach_plinth）：正面两段 + 背面一段 + 两侧山墙段，叠级线脚（下脚条 + 上压条）。
- teach_porch_trim（assets/art/models/site/teach_porch_trim.glb，campus 世界坐标，根节点原点）：
  二/三号教学楼门廊 16 个 mesh，节点名保持不变：
  ColBase_<2|3>_{-1,0,1}（座盘/线脚座/鼓身/顶环）、ColCap_<2|3>_{-1,0,1}（颈环/线脚/挑出块）、
  PorchRoof_<2|3>（屋面板/前后檐口线脚/滴水线/底板檩条）、NamePlaque_TB<2|3>（背板/边框/压顶条/底座条）。

建模手段：bmesh 3 段倒角、闭合剖面沿 X 挤出（线脚/滴水条/牛腿）、圆管/圆环扫掠（檐沟/圆鼻）、
锐边阈值平滑着色（面 smooth + 边 sharp 38°）。坐标：Godot (x,y,z) → Blender (x,-z,y)。

UV：命中 teach 图集的材质（teach_concrete / teach_plinth）按世界尺度平铺投影，落到对应 ZONE
（沿用 build_teach.py 的分区/2% 边距/1.5m 平铺；纯色材质 DoorDark/BoardFrame/TBRoof2/3 不采样图集，
不生成 UV 层）。--no-tex 不内嵌贴图，图集在运行期由 ApplySharedTeachMaterial 挂上。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_teach_real_s53.py -- --out art/src/teach/teach_real_s53.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b art/src/teach/teach_real_s53.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/teach --only teach_canopy --no-tex
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b art/src/teach/teach_real_s53.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/site --only teach_porch_trim --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


# ── 坐标换算（Godot 世界 → Blender；canopy 叠加锚点 pivot，porch 为原点）──────────────
PIVOT = (0.0, 0.0, 0.0)


def set_pivot(px: float, py: float, pz: float) -> None:
    global PIVOT
    PIVOT = (px, py, pz)


def G(p):
    """Godot (x, y, z) -> Blender (x, -(z-pz), y-py)，再减 px。"""
    return (p[0] - PIVOT[0], -(p[2] - PIVOT[2]), p[1] - PIVOT[1])


# ── teach 图集分区（与 build_teach.py / gen_teach_textures.py 一致）──────────
ZONE = {
    "wall": (0.02, 0.52, 0.48, 0.98),
    "concrete": (0.52, 0.52, 0.98, 0.98),
    "plinth": (0.02, 0.02, 0.48, 0.48),
    "metal": (0.52, 0.02, 0.98, 0.48),
}
# house 图集分区（gen_site_textures.LAYOUT["house"] 实际填充：plaster/steel/wood/stone/roofdark）
HOUSE_ZONE = {
    "plaster": (0.02, 0.66, 0.33, 0.98),
    "steel": (0.68, 0.66, 0.98, 0.98),
    "wood": (0.02, 0.35, 0.33, 0.65),
    "stone": (0.68, 0.35, 0.98, 0.65),
    "roofdark": (0.68, 0.02, 0.98, 0.32),
}
UV_MARGIN = 0.02
TILE = {"wall": 3.0, "concrete": 1.5, "plinth": 1.5, "metal": 0.6,
        "wood": 1.2, "stone": 1.4}
ZONE_OF_MAT = {
    "teach_concrete": "concrete",
    "teach_plinth": "plinth",
}


def map_zone(u: float, v: float, zone: str, table: dict) -> tuple[float, float]:
    """世界尺度平铺进图集分区：fu/fv 按 TILE 取模，2% 边距内不跨区（沿用旧口径）。"""
    u0, v0, u1, v1 = table[zone]
    m = UV_MARGIN
    fu = (u / TILE.get(zone, 1.5)) % 1.0
    fv = (v / TILE.get(zone, 1.5)) % 1.0
    return (u0 + m + fu * (u1 - u0 - 2 * m), v0 + m + fv * (v1 - v0 - 2 * m))


def local_coord(co: Vector) -> tuple[float, float, float]:
    """Blender baked (x=local x, y=-local z, z=local y) → Godot 世界局部坐标。"""
    return (co.x + PIVOT[0], co.z + PIVOT[1], -co.y + PIVOT[2])


def assign_uv(me: bpy.types.Mesh, zone: str | None, table: dict) -> None:
    """按面法向做盒投影，UV 用世界局部坐标映射进图集分区；zone 为空不建 UV 层。"""
    if zone is None:
        return
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        a, b = [i for i in range(3) if i != axis]
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            lc = local_coord(co)
            uv.data[li].uv = map_zone(lc[a], lc[b], zone, table)


def mesh_from_bm(bm, smooth=True, sharp_deg=38.0):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if smooth:
        lim = math.radians(sharp_deg)
        for f in bm.faces:
            f.smooth = True
        for e in bm.edges:
            if len(e.link_faces) == 2:
                e.smooth = e.calc_face_angle(0.0) < lim
            else:
                e.smooth = False
    me = bpy.data.meshes.new("tmp")
    bm.to_mesh(me)
    bm.free()
    return me


def bevel_bm(bm, width, segs=3):
    if width <= 0:
        return
    bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges), offset=width,
                    offset_type='OFFSET', segments=segs, profile=0.5,
                    affect='EDGES', clamp_overlap=True)


def box_mesh(size, center, bevel=0.0, segs=3, taper_bot=1.0, taper_top=1.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    ce = Vector(G(center))
    for v in bm.verts:
        c = v.co
        fx = fy = 1.0
        if c.z > 0:
            fx = fy = taper_top
        elif c.z < 0:
            fx = fy = taper_bot
        gx, gy, gz = c.x * sx * fx, c.y * sy * fy, c.z * sz
        p = Vector((gx, -gz, gy)) + ce
        v.co = p
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def profile_mesh(profile_zy, x0, x1, bevel=0.0, segs=3):
    """Godot (z,y) 闭合剖面沿 X 从 x0 挤到 x1（世界坐标，按 PIVOT 换算）。"""
    bm = bmesh.new()
    vs = [bm.verts.new((x0 - PIVOT[0], -(p[0] - PIVOT[2]), p[1] - PIVOT[1])) for p in profile_zy]
    f = bm.faces.new(vs)
    ret = bmesh.ops.extrude_face_region(bm, geom=[f])
    ev = [e for e in ret['geom'] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=ev, vec=(x1 - x0, 0.0, 0.0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def tube_mesh(points_godot, radius, sides=12, caps=True):
    pts = []
    for p in points_godot:
        v = Vector(G(p))
        if not pts or (v - pts[-1]).length > 1e-5:
            pts.append(v)
    bm = bmesh.new()
    rings = []
    prev_n = None
    for i, p in enumerate(pts):
        if i == 0:
            t = (pts[1] - p).normalized()
        elif i == len(pts) - 1:
            t = (p - pts[i - 1]).normalized()
        else:
            t = ((pts[i] - pts[i - 1]).normalized() + (pts[i + 1] - pts[i]).normalized()).normalized()
        if prev_n is None:
            n = t.cross(Vector((0, 0, 1)))
            if n.length < 1e-4:
                n = t.cross(Vector((1, 0, 0)))
            n.normalize()
        else:
            n = (prev_n - t * prev_n.dot(t)).normalized()
        prev_n = n
        b = t.cross(n).normalized()
        ring = []
        for k in range(sides):
            a = 2 * math.pi * k / sides
            ring.append(bm.verts.new(p + n * (math.cos(a) * radius) + b * (math.sin(a) * radius)))
        rings.append(ring)
    for ra, rb in zip(rings, rings[1:]):
        for k in range(sides):
            bm.faces.new((ra[k], ra[(k + 1) % sides], rb[(k + 1) % sides], rb[k]))
    if caps:
        bm.faces.new(rings[0][::-1])
        bm.faces.new(rings[-1])
    return mesh_from_bm(bm)


def cyl_mesh(center, radius, depth, axis='z', sides=16):
    cx, cy, cz = center
    h = depth / 2
    if axis == 'x':
        a, b = (cx - h, cy, cz), (cx + h, cy, cz)
    elif axis == 'y':
        a, b = (cx, cy - h, cz), (cx, cy + h, cz)
    else:
        a, b = (cx, cy, cz - h), (cx, cy, cz + h)
    return tube_mesh([a, b], radius, sides=sides)


def assemble(name, meshes, mat, coll, zone=None, table=None):
    bm = bmesh.new()
    for me in meshes:
        bm.from_mesh(me)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for me in meshes:
        bpy.data.meshes.remove(me)
    b2 = bmesh.new()
    b2.from_mesh(out)
    for f in b2.faces:
        f.smooth = True
    lim = math.radians(38.0)
    for e in b2.edges:
        if len(e.link_faces) == 2:
            e.smooth = e.calc_face_angle(0.0) < lim
        else:
            e.smooth = False
    b2.to_mesh(out)
    b2.free()
    assign_uv(out, zone, table if table is not None else ZONE)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


def _assign_two_mats(me: bpy.types.Mesh, mat_names: list[str]) -> None:
    zones = [ZONE_OF_MAT.get(n) for n in mat_names]
    if not any(zones):
        return
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        zone = zones[poly.material_index]
        if zone is None:
            continue
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        a, b = [i for i in range(3) if i != axis]
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            lc = local_coord(co)
            uv.data[li].uv = map_zone(lc[a], lc[b], zone, ZONE)


def assemble_two_mats(name, meshes_a, meshes_b, mat_a, mat_b, coll):
    """两件材质合进一个 mesh：A 组面 material_index=0，B 组面=1（沿用旧 canopy 双槽口径）。"""
    bm = bmesh.new()
    for me in meshes_a:
        bm.from_mesh(me)
    n_a = len(bm.faces)
    for me in meshes_b:
        bm.from_mesh(me)
    for i, f in enumerate(bm.faces):
        f.material_index = 0 if i < n_a else 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = True
    lim = math.radians(38.0)
    for e in bm.edges:
        if len(e.link_faces) == 2:
            e.smooth = e.calc_face_angle(0.0) < lim
        else:
            e.smooth = False
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for me in meshes_a + meshes_b:
        bpy.data.meshes.remove(me)
    out.materials.append(mat_a)
    out.materials.append(mat_b)
    _assign_two_mats(out, [mat_a.name, mat_b.name])
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


# ────────────────────────── 1. teach_canopy（锚点 -14, 0, -58.62） ──────────────────────────
CANOPY_PIVOT = (-14.0, 0.0, -58.62)


def build_canopy(coll, mat_concrete, mat_plinth):
    set_pivot(*CANOPY_PIVOT)
    concrete: list = []

    # 雨棚板（x[-18.2,-9.8]，y[2.80,3.07]，z[-54.06,-51.90]）
    concrete.append(box_mesh((8.4, 0.27, 2.16), (-14.0, 2.935, -52.98), bevel=0.010, segs=2))
    # 前檐口滴水线（剖面沿 X 挤出，外口卷边）
    drip_prof = [(-51.90, 2.80), (-51.76, 2.80), (-51.76, 2.88),
                 (-51.82, 2.95), (-51.90, 2.95)]
    concrete.append(profile_mesh(drip_prof, -18.2, -9.8, bevel=0.006, segs=2))
    # 檐沟圆管（前口通长）
    concrete.append(tube_mesh([(-18.2, 2.99, -51.86), (-9.8, 2.99, -51.86)], 0.045, sides=12))
    # 底板（soffit）
    concrete.append(box_mesh((8.32, 0.03, 2.08), (-14.0, 2.785, -52.98), bevel=0.006, segs=2))
    # 底板檩条 ×3（沿 Z 向，压住底板与板底）
    for px in (-17.5, -14.0, -10.5):
        concrete.append(box_mesh((0.05, 0.04, 1.00), (px, 2.755, -52.99), bevel=0.005, segs=2))

    # 双柱：柱础 / 收分柱身 / 挑出柱帽 / 三角牛腿
    for cx in (-17.5, -10.5):
        zc = -52.95
        concrete.append(box_mesh((0.54, 0.22, 0.54), (cx, 0.11, zc), bevel=0.010, segs=2))
        concrete.append(box_mesh((0.34, 2.44, 0.34), (cx, 1.52, zc),
                                 bevel=0.008, segs=2, taper_bot=0.90))
        concrete.append(box_mesh((0.46, 0.10, 0.46), (cx, 2.81, zc), bevel=0.010, segs=2))
        # 三角牛腿（剖面在 z-y 平面，沿 X 挤出）
        corbel_prof = [(zc - 0.17, 2.52), (zc + 0.17, 2.52), (zc - 0.17, 2.78)]
        concrete.append(profile_mesh(corbel_prof, cx - 0.13, cx + 0.13, bevel=0.006, segs=2))

    # 3 级台阶（保留原踏面/踢面范围）+ 圆鼻踏面
    steps = [
        ((8.4, 0.18, 1.10), (-14.0, 0.09, -52.45), -51.90, 0.18),
        ((8.4, 0.18, 1.45), (-14.0, 0.27, -52.27), -51.69, 0.36),
        ((8.4, 0.18, 1.80), (-14.0, 0.45, -52.09), -51.48, 0.54),
    ]
    for size, center, front_z, top_y in steps:
        concrete.append(box_mesh(size, center, bevel=0.012, segs=2))
        concrete.append(cyl_mesh((-14.0, top_y, front_z), 0.022, 8.4, axis='x', sides=12))

    # 两侧台阶颊墙（原断面不变：z[-53.05,-51.15]，y[0,0.82]）
    cheek_prof = [(-53.05, 0.0), (-51.15, 0.0), (-51.15, 0.28), (-53.05, 0.82)]
    concrete.append(profile_mesh(cheek_prof, -18.4, -18.2, bevel=0.008, segs=2))
    concrete.append(profile_mesh(cheek_prof, -9.8, -9.6, bevel=0.008, segs=2))

    # 勒脚 5 段（位置/包围盒沿用旧口径；叠级：下脚条 + 上压条）
    plinth: list = []
    bands = [
        # (x0, x1, z0, z1)
        (-26.0, -14.6, -54.03, -53.91),   # F1 正面左段
        (-13.4, -2.0, -54.03, -53.91),    # F2 正面右段
        (-26.0, -2.0, -66.09, -65.97),    # B 背面段
        (-26.09, -25.97, -65.97, -54.03), # L 西山墙段
        (-2.03, -1.91, -65.97, -54.03),   # R 东山墙段
    ]
    for x0, x1, z0, z1 in bands:
        cx, cz = (x0 + x1) / 2.0, (z0 + z1) / 2.0
        sx, sz = x1 - x0, z1 - z0
        plinth.append(box_mesh((sx, 0.60, sz), (cx, 0.30, cz), bevel=0.008, segs=2))
        # 上压条（叠级线脚， footprint 不超出原勒脚轮廓）
        plinth.append(box_mesh((sx, 0.12, sz), (cx, 0.54, cz), bevel=0.006, segs=2))
        # 下脚条
        plinth.append(box_mesh((sx, 0.08, sz), (cx, 0.04, cz), bevel=0.006, segs=2))

    assemble_two_mats("teach_canopy", concrete, plinth, mat_concrete, mat_plinth, coll)


# ────────────────────────── 2. teach_porch_trim（campus 世界坐标） ──────────────────────────
PORCH_Z = -67.1


def build_col_base(name, px, mat, coll):
    parts = [
        box_mesh((0.72, 0.12, 0.72), (px, 0.06, PORCH_Z), bevel=0.010, segs=2),  # 座盘
        box_mesh((0.54, 0.22, 0.54), (px, 0.23, PORCH_Z), bevel=0.008, segs=1,
                 taper_top=0.84),                                                  # 鼓身收分
        box_mesh((0.58, 0.06, 0.58), (px, 0.31, PORCH_Z), bevel=0.006, segs=1),  # 顶环
    ]
    assemble(name, parts, mat, coll, zone="plinth", table=ZONE)


def build_col_cap(name, px, mat, coll):
    parts = [
        box_mesh((0.42, 0.08, 0.42), (px, 4.08, PORCH_Z), bevel=0.006, segs=1),  # 颈环
        box_mesh((0.65, 0.12, 0.65), (px, 4.16, PORCH_Z), bevel=0.010, segs=2),  # 挑出块
    ]
    assemble(name, parts, mat, coll, zone="plinth", table=ZONE)


def build_porch_roof(name, cx, width, purlin_xs, mat, coll):
    parts = [
        box_mesh((width, 0.35, 3.00), (cx, 4.40, PORCH_Z), bevel=0.012, segs=3),  # 屋面板
    ]
    # 前檐口线脚（朝南，z 不超出屋面板前缘 -65.60）
    front_prof = [(-65.60, 4.225), (-65.56, 4.225), (-65.56, 4.30),
                  (-65.58, 4.36), (-65.60, 4.36)]
    parts.append(profile_mesh(front_prof, cx - width / 2.0, cx + width / 2.0,
                               bevel=0.006, segs=2))
    # 后檐口线脚（z 不超出屋面板后缘 -68.60）
    back_prof = [(-68.60, 4.225), (-68.56, 4.225), (-68.56, 4.30),
                 (-68.58, 4.36), (-68.60, 4.36)]
    parts.append(profile_mesh(back_prof, cx - width / 2.0, cx + width / 2.0,
                               bevel=0.006, segs=2))
    # 前口滴水线（收在板底内）
    parts.append(tube_mesh([(cx - width / 2.0, 4.255, -65.59),
                            (cx + width / 2.0, 4.255, -65.59)], 0.025, sides=12))
    # 底板檩条（沿 Z 向，收在板底内）
    for px in purlin_xs:
        parts.append(box_mesh((0.06, 0.03, 2.60), (px, 4.255, PORCH_Z),
                              bevel=0.005, segs=1))
    assemble(name, parts, mat, coll)


def build_plaque(name, cx, mat, coll):
    parts = [
        box_mesh((2.10, 0.85, 0.06), (cx, 5.60, -68.10), bevel=0.008, segs=2),  # 背板
        # 上下边框（正面收在背板 z[-68.13,-68.07] 内）
        box_mesh((2.00, 0.09, 0.03), (cx, 5.92, -68.085), bevel=0.005, segs=1),
        box_mesh((2.00, 0.09, 0.03), (cx, 5.28, -68.085), bevel=0.005, segs=1),
        # 压顶条 + 底座条（ footprint 不超出背板轮廓）
        box_mesh((2.10, 0.07, 0.06), (cx, 5.99, -68.10), bevel=0.006, segs=1),
        box_mesh((2.10, 0.07, 0.06), (cx, 5.21, -68.10), bevel=0.006, segs=1),
    ]
    assemble(name, parts, mat, coll, zone="wood", table=HOUSE_ZONE)


def build_porch_trim(coll, mat_dark, mat_board, mat_roof2, mat_roof3):
    set_pivot(0.0, 0.0, 0.0)
    # 二号楼（size 13，base x=-14，柱列 x=-17.25/-14.0/-10.75）
    for p, px in ((-1, -17.25), (0, -14.0), (1, -10.75)):
        build_col_base(f"ColBase_2_{p}", px, mat_dark, coll)
        build_col_cap(f"ColCap_2_{p}", px, mat_dark, coll)
    build_porch_roof("PorchRoof_2", -14.0, 13.0 * 0.72, (-17.25, -14.0, -10.75),
                     mat_roof2, coll)
    build_plaque("NamePlaque_TB2", -14.0, mat_board, coll)

    # 三号楼（size 16，base x=-40，柱列 x=-44.0/-40.0/-36.0）
    for p, px in ((-1, -44.0), (0, -40.0), (1, -36.0)):
        build_col_base(f"ColBase_3_{p}", px, mat_dark, coll)
        build_col_cap(f"ColCap_3_{p}", px, mat_dark, coll)
    build_porch_roof("PorchRoof_3", -40.0, 16.0 * 0.72, (-44.0, -40.0, -36.0),
                     mat_roof3, coll)
    build_plaque("NamePlaque_TB3", -40.0, mat_board, coll)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    return mat


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mat_concrete = make_material("teach_concrete", (0.62, 0.60, 0.565))
    mat_plinth = make_material("teach_plinth", (0.46, 0.30, 0.27))
    mat_dark = make_material("DoorDark", (0.03, 0.03, 0.04))
    mat_board = make_material("BoardFrame", (0.30, 0.25, 0.18))
    mat_roof2 = make_material("TBRoof2", (0.34, 0.17, 0.12))
    mat_roof3 = make_material("TBRoof3", (0.34, 0.17, 0.12))

    col_canopy = bpy.data.collections.new("teach_canopy")
    scene.collection.children.link(col_canopy)
    build_canopy(col_canopy, mat_concrete, mat_plinth)

    col_porch = bpy.data.collections.new("teach_porch_trim")
    scene.collection.children.link(col_porch)
    build_porch_trim(col_porch, mat_dark, mat_board, mat_roof2, mat_roof3)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("TEACH_REAL_S53_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
