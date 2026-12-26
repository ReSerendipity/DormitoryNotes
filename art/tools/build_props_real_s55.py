"""S55（2026-12-20）室外道具组 8 件 Blender 真模升级。

把旧版占位盒体/粗模（build_prop.py / build_site.py / build_scene_props_s25.py）
替换为带真实结构的真模，节点名 / mesh 名 / pivot / 包围盒口径逐字保留，
运行期按名覆写材质（AUD-541 口径不变）。

产物（8 个集合，导出到既有 GLB 路径，--no-tex，images=0）：

prop/ 目录（PropAtlas 图集分区 UV，运行期 PropAtlas 覆盖）：
- prop_trashcan：桶身收分/上口外扩/桶盖/投口/两道箍/底座踏环/踏杆（CanBody / CanTrim）。
- prop_flag_base：台座三级叠级/压顶/前台阶/旗杆底座护圈（FlagBase / Collar）。
- prop_clothesline：立柱/斜撑/顶横杆/绳/绳扣 + 搭布（LineRig / LineCloth）。
- prop_laundry_tub：回转盆壳/翻边/提耳/盆塞/盆内底（单 mesh TubBody）。

site/ 目录（共享 Solid / MetalWear / CC0 覆盖；P1-3 起灯头壳接 site_props 图集 board 分区）：
- site_street_lamp：柱础/收分杆身/装饰环/弯臂/接线盒/灯头壳/灯帽/灯罩（Post/Arm/Head/Cap/Glass）。
  Head 走 SP_ZONE board（SitePropsAtlas）；Post/Arm=MetalWear（AUD-716）、Cap=PaintedMetal003
  （AUD-402/552）、Glass=LampEnamel 发光（P1a）各自由审计钉住，不动。
- site_board：立柱/柱脚/背板/边框压条/雨檐/角饰/三张纸（BoardFace/BoardFrame/BoardPaperWhite/BoardPaperAged）。
- site_bars：立柱/法兰盘/螺栓/横杆/接头套箍/柱帽（单 mesh）。
- site_car：车身轮廓/车顶/车窗/车轮/轮毂/保险杠/车灯/后视镜/车牌/门缝（CarBody/CarGlass/CarTrim/CarPlate）。

建模手段：bmesh 3 段倒角、闭合剖面挤出、圆管/圆环扫掠、回转体（lathe）、
锐边阈值平滑着色（大面硬法线、倒角窄带平滑）。坐标：Godot (x,y,z) → Blender (x,-z,y)。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_props_real_s55.py -- --out art/src/prop/props_real_s55.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b art/src/prop/props_real_s55.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/prop --only prop_trashcan,prop_flag_base,prop_clothesline,prop_laundry_tub --no-tex
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b art/src/prop/props_real_s55.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/site --only site_street_lamp,site_board,site_bars,site_car --no-tex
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
from prop_atlas import ZONE, UV_MARGIN, map_zone  # noqa: E402


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


# ── 坐标换算（Godot 世界 → Blender）─────────────────────────────────────────
def G(p):
    """Godot (x, y, z) -> Blender (x, -z, y)."""
    return (p[0], -p[2], p[1])


# ── bmesh 基础件 ────────────────────────────────────────────────────────────
AREA_HARD = 0.006


def finalize_bm(bm, main_set=None, round=False):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if round:
        for f in bm.faces:
            f.smooth = True
        for e in bm.edges:
            e.smooth = len(e.link_faces) == 2
    else:
        if main_set is None:
            main_set = {f for f in bm.faces if f.calc_area() >= AREA_HARD}
        main_set = set(main_set)
        for f in bm.faces:
            f.smooth = f not in main_set
        for e in bm.edges:
            if len(e.link_faces) == 2:
                e.smooth = (e.link_faces[0] not in main_set and
                            e.link_faces[1] not in main_set)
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


def box_mesh(size, center, bevel=0.0, segs=2, taper_bot=1.0, taper_top=1.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    for v in bm.verts:
        c = v.co
        fx = fy = 1.0
        if c.z > 0:
            fx = fy = taper_top
        elif c.z < 0:
            fx = fy = taper_bot
        gx, gy, gz = c.x * sx * fx, c.y * sy * fy, c.z * sz
        v.co = Vector((gx, -gz, gy))
    off = Vector(G(center))
    for v in bm.verts:
        v.co += off
    main = set(bm.faces)
    bevel_bm(bm, bevel, segs)
    return finalize_bm(bm, main)


def profile_mesh(profile_zy, x0, x1, bevel=0.0, segs=2):
    """闭合剖面 (z,y) 沿 X 从 x0 挤到 x1（Godot 坐标）。"""
    bm = bmesh.new()
    n = len(profile_zy)
    r0 = [bm.verts.new((x0, -p[0], p[1])) for p in profile_zy]
    r1 = [bm.verts.new((x1, -p[0], p[1])) for p in profile_zy]
    bm.faces.new(list(reversed(r0)))
    bm.faces.new(r1)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    main = set(bm.faces)
    bevel_bm(bm, bevel, segs)
    return finalize_bm(bm, main)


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
            t = ((pts[i] - pts[i - 1]).normalized() +
                 (pts[i + 1] - pts[i]).normalized()).normalized()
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
            ring.append(bm.verts.new(p + n * (math.cos(a) * radius) +
                                     b * (math.sin(a) * radius)))
        rings.append(ring)
    for ra, rb in zip(rings, rings[1:]):
        for k in range(sides):
            bm.faces.new((ra[k], ra[(k + 1) % sides],
                          rb[(k + 1) % sides], rb[k]))
    if caps:
        bm.faces.new(rings[0][::-1])
        bm.faces.new(rings[-1])
    return finalize_bm(bm, round=True)


def cyl_mesh(center, radius, depth, axis='y', sides=16, r_top=None):
    cx, cy, cz = center
    h = depth / 2
    rt = r_top if r_top is not None else radius
    if axis == 'x':
        a, b = (cx - h, cy, cz), (cx + h, cy, cz)
    elif axis == 'z':
        a, b = (cx, cy, cz - h), (cx, cy, cz + h)
    else:
        a, b = (cx, cy - h, cz), (cx, cy + h, cz)
    if rt == radius:
        return tube_mesh([a, b], radius, sides=sides)
    # 锥形竖柱：绕 Y 轴回转（非竖轴场景当前未使用锥形）
    return lathe_mesh([(radius, cy - h), (rt, cy + h)], sides)


def lathe_mesh(profile_ry, segments, round=True):
    """回转体：闭合截面 [(r, y), ...] 绕 Godot Y 轴旋成封闭壳。"""
    bm = bmesh.new()
    rings = []
    for r, y in profile_ry:
        if r <= 1e-6:
            rings.append([bm.verts.new((0.0, 0.0, y))])
        else:
            ring = []
            for i in range(segments):
                a = 2 * math.pi * i / segments
                ring.append(bm.verts.new((r * math.cos(a), r * math.sin(a), y)))
            rings.append(ring)
    for ra, rb in zip(rings, rings[1:]):
        if len(ra) == 1 and len(rb) == 1:
            continue
        for i in range(segments):
            j = (i + 1) % segments
            if len(ra) == 1:
                bm.faces.new((ra[0], rb[i], rb[j]))
            elif len(rb) == 1:
                bm.faces.new((ra[i], ra[j], rb[0]))
            else:
                bm.faces.new((ra[i], ra[j], rb[j], rb[i]))
    return finalize_bm(bm, round=round)


def torus_mesh(center, major, minor, major_sides=20, minor_sides=8, axis='y'):
    """圆环扫掠：axis='y' 绕 Godot Y（竖环，Blender Z 轴）；axis='x' 绕 Godot X。"""
    bm = bmesh.new()
    gc = G(center)
    rings = []
    for i in range(major_sides):
        a = 2 * math.pi * i / major_sides
        ca, sa = math.cos(a), math.sin(a)
        if axis == 'x':
            # 绕 Godot X（Blender X）：环在 Blender YZ 平面
            center_pt = Vector((gc[0], gc[1] + major * ca, gc[2] + major * sa))
            radial = Vector((0.0, ca, sa))
            up = Vector((1.0, 0.0, 0.0))
        else:
            # 绕 Godot Y（Blender Z）：环在 Blender XY 平面
            center_pt = Vector((gc[0] + major * ca, gc[1] + major * sa, gc[2]))
            radial = Vector((ca, sa, 0.0))
            up = Vector((0.0, 0.0, 1.0))
        ring = []
        for k in range(minor_sides):
            b = 2 * math.pi * k / minor_sides
            pt = center_pt + radial * (math.cos(b) * minor) + up * (math.sin(b) * minor)
            ring.append(bm.verts.new(pt))
        rings.append(ring)
    for ra, rb in zip(rings, rings[1:]):
        for k in range(minor_sides):
            bm.faces.new((ra[k], ra[(k + 1) % minor_sides],
                          rb[(k + 1) % minor_sides], rb[k]))
    return finalize_bm(bm, round=True)


# ── 组装 / UV ────────────────────────────────────────────────────────────────
def _world(co):
    """Blender 烘焙坐标 (x,-z,y) → Godot 世界 (x,y,z)。"""
    return (co.x, co.z, -co.y)


def _fallback_uv(me):
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    coords = [_world(v.co) for v in me.vertices]
    mn = [min(c[i] for c in coords) for i in range(3)]
    mx = [max(c[i] for c in coords) for i in range(3)]
    size = [max(mx[i] - mn[i], 1e-5) for i in range(3)]
    for poly in me.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        a, b = [i for i in range(3) if i != axis]
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            wc = _world(co)
            u = (wc[a] - mn[a]) / size[a]
            v = (wc[b] - mn[b]) / size[b]
            uv.data[li].uv = (u, v)


def assemble(name, parts, mat, coll, zone=None, table=None):
    bm = bmesh.new()
    for me in parts:
        bm.from_mesh(me)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for me in parts:
        bpy.data.meshes.remove(me)
    b2 = bmesh.new()
    b2.from_mesh(out)
    finalize_bm(b2)
    out.materials.append(mat)
    if zone:
        _assign_zone_uv_box(out, zone, table if table is not None else ZONE)
    else:
        _fallback_uv(out)
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


# site_props 图集九区（gen_props_textures.ZONES，与 site_props_trim.png 逐值一致）
SP_ZONE = {
    "wall": (0.02, 0.66, 0.33, 0.98),
    "cap": (0.35, 0.66, 0.66, 0.98),
    "brick": (0.68, 0.66, 0.98, 0.98),
    "granite": (0.02, 0.35, 0.33, 0.65),
    "steel": (0.35, 0.35, 0.66, 0.65),
    "board": (0.68, 0.35, 0.98, 0.65),
    "paint": (0.02, 0.02, 0.33, 0.32),
    "rubber": (0.35, 0.02, 0.66, 0.32),
    "stone": (0.68, 0.02, 0.98, 0.32),
}


def _assign_zone_uv_box(me, zone: str, table: dict):
    coords = [_world(v.co) for v in me.vertices]
    mn = [min(c[i] for c in coords) for i in range(3)]
    mx = [max(c[i] for c in coords) for i in range(3)]
    size = [max(mx[i] - mn[i], 1e-5) for i in range(3)]
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    u0, v0, u1, v1 = table[zone]
    m = UV_MARGIN
    for poly in me.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        a, b = [i for i in range(3) if i != axis]
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            wc = _world(co)
            u = (wc[a] - mn[a]) / size[a]
            v = (wc[b] - mn[b]) / size[b]
            uv.data[li].uv = (u0 + m + max(0.0, min(1.0, u)) * (u1 - u0 - 2 * m),
                              v0 + m + max(0.0, min(1.0, v)) * (v1 - v0 - 2 * m))


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.85
    return mat


# ═══════════════════════════════════════════════════════════════════════════
# 1. prop_trashcan（CanBody / CanTrim）
# ═══════════════════════════════════════════════════════════════════════════
def build_trashcan(coll, mat):
    body_profile = [
        (0.000, 0.000), (0.185, 0.000), (0.200, 0.030), (0.210, 0.160),
        (0.218, 0.500), (0.224, 0.760), (0.226, 0.820), (0.206, 0.820),
        (0.200, 0.160), (0.000, 0.055),
    ]
    lid_profile = [
        (0.000, 0.815), (0.240, 0.815), (0.255, 0.830), (0.250, 0.855),
        (0.210, 0.875), (0.000, 0.875),
    ]
    body = [
        lathe_mesh(body_profile, 20),
        lathe_mesh(lid_profile, 20),
        torus_mesh((0, 0.035, 0), 0.185, 0.018, major_sides=20, minor_sides=8),
        box_mesh((0.16, 0.035, 0.09), (0, 0.055, -0.195), bevel=0.006, segs=2),
    ]
    # V5c：桶身环筋两道（半径随桶身收分，外沿不超旧包络）
    for ry, rr in ((0.30, 0.212), (0.52, 0.218)):
        body.append(torus_mesh((0, ry, 0), rr, 0.010, major_sides=20, minor_sides=5))
    # V5c：投口翻边（盖顶卷边，落在 CanBody 顶面内）
    body.append(torus_mesh((0, 0.864, 0), 0.205, 0.010, major_sides=20, minor_sides=5))
    # V5c：底座内收圈（比桶底略小，读出内收台阶）
    body.append(cyl_mesh((0, 0.018, 0), 0.170, 0.036, axis='y', sides=20))
    assemble("CanBody", body, mat, coll, "paint")

    trim = [
        box_mesh((0.22, 0.05, 0.018), (0, 0.855, -0.235), bevel=0.003, segs=1),
        torus_mesh((0, 0.18, 0), 0.210, 0.012, major_sides=20, minor_sides=6),
        torus_mesh((0, 0.64, 0), 0.220, 0.012, major_sides=20, minor_sides=6),
    ]
    assemble("CanTrim", trim, mat, coll, "iron")


# ═══════════════════════════════════════════════════════════════════════════
# 2. prop_flag_base（FlagBase / Collar）
# ═══════════════════════════════════════════════════════════════════════════
def build_flag_base(coll, mat):
    base = [
        box_mesh((1.40, 0.14, 1.40), (0, 0.07, 0), bevel=0.012, segs=2),
        box_mesh((1.16, 0.12, 1.16), (0, 0.20, 0), bevel=0.010, segs=2),
        box_mesh((1.00, 0.06, 1.00), (0, 0.29, 0), bevel=0.008, segs=2),
        box_mesh((0.70, 0.10, 0.30), (0, 0.05, 0.72), bevel=0.008, segs=2),
    ]
    assemble("FlagBase", base, mat, coll, "concrete")

    collar = [
        cyl_mesh((0, 0.34, 0), 0.24, 0.04, axis='y', sides=20),
        cyl_mesh((0, 0.41, 0), 0.19, 0.10, axis='y', sides=20),
    ]
    assemble("Collar", collar, mat, coll, "steel")


# ═══════════════════════════════════════════════════════════════════════════
# 3. prop_clothesline（LineRig / LineCloth）
# ═══════════════════════════════════════════════════════════════════════════
def build_clothesline(coll, mat):
    rig = [
        cyl_mesh((0, 0.80, -0.55), 0.035, 1.60, axis='y', sides=12),
        cyl_mesh((0, 0.80, 0.55), 0.035, 1.60, axis='y', sides=12),
        # 斜撑：每柱两根（前后向）
        tube_mesh([(0, 0.85, -0.55), (0, 0.05, -0.75)], 0.018, sides=10),
        tube_mesh([(0, 0.85, -0.55), (0, 0.05, -0.35)], 0.018, sides=10),
        tube_mesh([(0, 0.85, 0.55), (0, 0.05, 0.75)], 0.018, sides=10),
        tube_mesh([(0, 0.85, 0.55), (0, 0.05, 0.35)], 0.018, sides=10),
        cyl_mesh((0, 1.585, 0), 0.025, 1.10, axis='z', sides=12),
        tube_mesh([(0, 1.55, -0.55), (0, 1.55, 0.55)], 0.008, sides=8),
        torus_mesh((0, 1.55, -0.55), 0.020, 0.006, major_sides=12, minor_sides=6),
        torus_mesh((0, 1.55, 0.55), 0.020, 0.006, major_sides=12, minor_sides=6),
    ]
    assemble("Dorm2F_Water_LineRig", rig, mat, coll, "steel")

    cloth = [
        box_mesh((0.50, 0.60, 0.012), (0, 1.25, -0.013), bevel=0.004, segs=1),
        box_mesh((0.50, 0.58, 0.012), (0, 1.26, 0.013), bevel=0.004, segs=1),
        box_mesh((0.50, 0.03, 0.022), (0, 1.549, 0), bevel=0.004, segs=1),
    ]
    assemble("Dorm2F_Water_LineCloth", cloth, mat, coll, "white")


# ═══════════════════════════════════════════════════════════════════════════
# 4. prop_laundry_tub（单 mesh）
# ═══════════════════════════════════════════════════════════════════════════
def build_laundry_tub(coll, mat):
    shell_profile = [
        (0.000, 0.000), (0.360, 0.000), (0.405, 0.030), (0.430, 0.100),
        (0.435, 0.300), (0.455, 0.380), (0.455, 0.405), (0.425, 0.415),
        (0.420, 0.380), (0.410, 0.100), (0.360, 0.060), (0.000, 0.060),
    ]
    parts = [
        lathe_mesh(shell_profile, 24),
        cyl_mesh((0, 0.062, 0), 0.360, 0.010, axis='y', sides=24),
        cyl_mesh((0, 0.067, 0), 0.035, 0.014, axis='y', sides=14),
        torus_mesh((-0.455, 0.36, 0), 0.055, 0.014, major_sides=16, minor_sides=6, axis='x'),
        torus_mesh((0.455, 0.36, 0), 0.055, 0.014, major_sides=16, minor_sides=6, axis='x'),
    ]
    assemble("TubBody", parts, mat, coll, "white")


# ═══════════════════════════════════════════════════════════════════════════
# 5. site_street_lamp（Post / Arm / Head / Cap / Glass）
# ═══════════════════════════════════════════════════════════════════════════
def build_street_lamp(coll, mat):
    post = [
        box_mesh((0.36, 0.06, 0.36), (0, 0.03, 0), bevel=0.008, segs=2),
        box_mesh((0.29, 0.06, 0.29), (0, 0.09, 0), bevel=0.008, segs=2),
        cyl_mesh((0, 0.16, 0), 0.105, 0.10, axis='y', sides=16),
        cyl_mesh((0, 2.18, 0), 0.105, 4.00, axis='y', sides=16, r_top=0.070),
        cyl_mesh((0, 0.55, 0), 0.080, 0.035, axis='y', sides=16),
        cyl_mesh((0, 3.85, 0), 0.075, 0.035, axis='y', sides=16),
        box_mesh((0.13, 0.26, 0.02), (0, 0.95, -0.100), bevel=0.004, segs=1),
        box_mesh((0.03, 0.05, 0.024), (0, 0.95, -0.108), bevel=0.002, segs=1),
        box_mesh((0.16, 0.12, 0.12), (0, 4.02, -0.02), bevel=0.006, segs=1),
    ]
    # V5c：法兰螺栓 ×6（贴基座外沿，落在 Post 包络内）
    for k in range(6):
        ang = math.radians(60.0 * k)
        post.append(cyl_mesh((0.150 * math.cos(ang), 0.075, 0.150 * math.sin(ang)),
                             0.012, 0.020, axis='y', sides=6))
    # V5c：杆身检修线槽（贴杆面，落在 Post 包络内）
    post.append(box_mesh((0.030, 3.30, 0.030), (0.075, 1.90, -0.075),
                         bevel=0.003, segs=1))
    assemble("Post", post, mat, coll)

    arm = [
        tube_mesh([(0.04, 4.16, 0), (0.12, 4.22, 0), (0.40, 4.22, 0)],
                  0.042, sides=12),
        box_mesh((0.10, 0.16, 0.06), (0.05, 4.10, 0), bevel=0.006, segs=1),
    ]
    # V5c：灯臂斜撑（根端到臂中，落在 Arm 包络内）
    arm.append(tube_mesh([(0.06, 4.04, 0.0), (0.30, 4.22, 0.0)], 0.018, sides=8))
    arm.append(box_mesh((0.10, 0.05, 0.05), (0.24, 4.19, 0.0), bevel=0.004, segs=1))
    assemble("Arm", arm, mat, coll)

    head = [
        box_mesh((0.50, 0.26, 0.44), (0.40, 4.34, 0), bevel=0.020, segs=2),
        box_mesh((0.46, 0.05, 0.40), (0.40, 4.215, 0), bevel=0.010, segs=1),
    ]
    # V5c：灯头散热筋 ×5（顶面薄鳍片，落在 Head 包络内）
    for k in range(5):
        hz = -0.16 + 0.08 * k
        head.append(box_mesh((0.44, 0.020, 0.030), (0.40, 4.460, hz),
                             bevel=0.002, segs=1))
    # P1-3：灯头壳由纯色 Solid(LampShell) 改走 site_props 图集 board 分区（亮白漆面）——
    # 与 BoardFace/Paper 同一分区；Post/Arm（MetalWear shader，AUD-716）、
    # Cap（CC0 PaintedMetal003，AUD-402/552）、Glass（LampEnamel 发光，P1a）保持原样。
    assemble("Head", head, mat, coll, "board", SP_ZONE)

    cap = [
        box_mesh((0.56, 0.06, 0.36), (0.40, 4.53, 0), bevel=0.012, segs=2),
        tube_mesh([(0.15, 4.50, -0.18), (0.65, 4.50, -0.18)], 0.015, sides=10),
    ]
    assemble("Cap", cap, mat, coll)

    glass = [
        box_mesh((0.42, 0.03, 0.36), (0.40, 4.215, 0), bevel=0.010, segs=1),
    ]
    assemble("Glass", glass, mat, coll)


# ═══════════════════════════════════════════════════════════════════════════
# 6. site_board（BoardFrame / BoardFace / BoardPaperWhite / BoardPaperAged）
# ═══════════════════════════════════════════════════════════════════════════
def build_board(coll, mat):
    frame = [
        box_mesh((0.16, 3.00, 0.16), (-1.95, 1.50, 0), bevel=0.008, segs=2),
        box_mesh((0.16, 3.00, 0.16), (1.95, 1.50, 0), bevel=0.008, segs=2),
        box_mesh((0.30, 0.05, 0.30), (-1.95, 0.025, 0), bevel=0.006, segs=1),
        box_mesh((0.30, 0.05, 0.30), (1.95, 0.025, 0), bevel=0.006, segs=1),
        box_mesh((4.06, 0.14, 0.14), (0, 2.92, 0), bevel=0.008, segs=2),
        box_mesh((4.06, 0.12, 0.12), (0, 0.78, 0), bevel=0.008, segs=2),
        box_mesh((5.00, 0.07, 0.86), (0, 3.06, 0.08), bevel=0.010, segs=2),
        tube_mesh([(-2.50, 3.02, -0.32), (2.50, 3.02, -0.32)], 0.018, sides=10),
        # 角饰：立柱与顶梁交接处斜撑
        box_mesh((0.10, 0.22, 0.10), (-1.86, 2.78, 0), bevel=0.005, segs=1),
        box_mesh((0.10, 0.22, 0.10), (1.86, 2.78, 0), bevel=0.005, segs=1),
    ]
    assemble("BoardFrame", frame, mat, coll, "steel", SP_ZONE)

    face = [
        box_mesh((4.30, 2.06, 0.05), (0, 1.86, 0.04), bevel=0.006, segs=1),
    ]
    assemble("BoardFace", face, mat, coll, "board", SP_ZONE)

    white = [
        box_mesh((0.62, 0.82, 0.012), (-1.15, 1.86, 0.085), bevel=0.003, segs=1),
        box_mesh((0.62, 0.82, 0.012), (1.15, 1.86, 0.085), bevel=0.003, segs=1),
    ]
    assemble("BoardPaperWhite", white, mat, coll, "board", SP_ZONE)

    aged = [
        box_mesh((0.62, 0.82, 0.012), (0, 1.86, 0.085), bevel=0.003, segs=1),
    ]
    assemble("BoardPaperAged", aged, mat, coll, "board", SP_ZONE)


# ═══════════════════════════════════════════════════════════════════════════
# 7. site_bars（单 mesh）
# ═══════════════════════════════════════════════════════════════════════════
def build_bars(coll, mat):
    parts = [
        cyl_mesh((-0.42, 0.75, 0), 0.055, 1.50, axis='y', sides=14, r_top=0.050),
        cyl_mesh((0.42, 0.75, 0), 0.055, 1.50, axis='y', sides=14, r_top=0.050),
        box_mesh((0.26, 0.05, 0.26), (-0.42, 0.025, 0), bevel=0.006, segs=1),
        box_mesh((0.26, 0.05, 0.26), (0.42, 0.025, 0), bevel=0.006, segs=1),
        cyl_mesh((0, 1.50, 0), 0.045, 1.50, axis='x', sides=14),
        cyl_mesh((-0.42, 1.50, 0), 0.065, 0.10, axis='x', sides=14),
        cyl_mesh((0.42, 1.50, 0), 0.065, 0.10, axis='x', sides=14),
    ]
    # 法兰螺栓 ×8（每盘 4 颗）
    for fx in (-0.42, 0.42):
        for dz in (-0.09, 0.09):
            for dx in (-0.09, 0.09):
                parts.append(cyl_mesh((fx + dx, 0.055, dz), 0.018, 0.02,
                                      axis='y', sides=10))
    # 柱帽
    parts.append(cyl_mesh((-0.42, 1.52, 0), 0.050, 0.04, axis='y', sides=14))
    parts.append(cyl_mesh((0.42, 1.52, 0), 0.050, 0.04, axis='y', sides=14))
    assemble("BarsMetal", parts, mat, coll, "steel", SP_ZONE)


# ═══════════════════════════════════════════════════════════════════════════
# 8. site_car（CarBody / CarGlass / CarTrim / CarPlate）
# ═══════════════════════════════════════════════════════════════════════════
def build_car(coll, mat):
    body = [
        box_mesh((1.82, 0.42, 4.15), (0, 0.55, 0), bevel=0.060, segs=3),
        box_mesh((1.70, 0.16, 0.90), (0, 0.80, 1.55), bevel=0.040, segs=2),
        box_mesh((1.70, 0.16, 0.80), (0, 0.80, -1.60), bevel=0.040, segs=2),
        box_mesh((1.58, 0.52, 2.05), (0, 1.17, -0.18), bevel=0.100, segs=3),
        box_mesh((1.50, 0.08, 1.70), (0, 1.46, -0.18), bevel=0.030, segs=2),
    ]
    assemble("CarBody", body, mat, coll, "paint", SP_ZONE)

    glass = [
        box_mesh((1.40, 0.50, 0.05), (0, 1.17, 0.86), bevel=0.010, segs=1),
        box_mesh((1.40, 0.44, 0.05), (0, 1.17, -1.18), bevel=0.010, segs=1),
        box_mesh((0.03, 0.40, 1.40), (-0.795, 1.18, -0.18), bevel=0.006, segs=1),
        box_mesh((0.03, 0.40, 1.40), (0.795, 1.18, -0.18), bevel=0.006, segs=1),
    ]
    assemble("CarGlass", glass, mat, coll)

    trim = []
    for wx in (-0.90, 0.90):
        for wz in (-1.38, 1.38):
            trim.append(cyl_mesh((wx, 0.30, wz), 0.30, 0.22, axis='x', sides=18))
            trim.append(cyl_mesh((wx, 0.30, wz), 0.12, 0.23, axis='x', sides=14))
    trim += [
        box_mesh((1.78, 0.16, 0.18), (0, 0.42, 2.00), bevel=0.020, segs=2),
        box_mesh((1.78, 0.16, 0.18), (0, 0.42, -2.00), bevel=0.020, segs=2),
        box_mesh((0.16, 0.08, 0.10), (-1.02, 1.02, 0.62), bevel=0.008, segs=1),
        box_mesh((0.16, 0.08, 0.10), (1.02, 1.02, 0.62), bevel=0.008, segs=1),
        box_mesh((0.012, 0.48, 0.03), (-0.915, 0.60, -0.15), bevel=0.002, segs=1),
        box_mesh((0.012, 0.48, 0.03), (0.915, 0.60, -0.15), bevel=0.002, segs=1),
        box_mesh((0.30, 0.12, 0.05), (-0.55, 0.62, 2.08), bevel=0.006, segs=1),
        box_mesh((0.30, 0.12, 0.05), (0.55, 0.62, 2.08), bevel=0.006, segs=1),
        box_mesh((0.30, 0.12, 0.05), (-0.55, 0.62, -2.08), bevel=0.006, segs=1),
        box_mesh((0.30, 0.12, 0.05), (0.55, 0.62, -2.08), bevel=0.006, segs=1),
    ]
    assemble("CarTrim", trim, mat, coll)

    plate = [
        box_mesh((0.55, 0.16, 0.03), (0, 0.50, 2.10), bevel=0.004, segs=1),
        box_mesh((0.55, 0.16, 0.03), (0, 0.50, -2.10), bevel=0.004, segs=1),
    ]
    assemble("CarPlate", plate, mat, coll, "board", SP_ZONE)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    prop_mat = make_material("prop_kit", (0.72, 0.70, 0.66))
    site_mat = make_material("SiteReal", (0.78, 0.76, 0.71))

    specs = [
        ("prop_trashcan", build_trashcan, prop_mat),
        ("prop_flag_base", build_flag_base, prop_mat),
        ("prop_clothesline", build_clothesline, prop_mat),
        ("prop_laundry_tub", build_laundry_tub, prop_mat),
        ("site_street_lamp", build_street_lamp, site_mat),
        ("site_board", build_board, site_mat),
        ("site_bars", build_bars, site_mat),
        ("site_car", build_car, site_mat),
    ]
    for name, fn, mat in specs:
        coll = bpy.data.collections.new(name)
        scene.collection.children.link(coll)
        fn(coll, mat)
        objs = list(coll.objects)
        verts = sum(len(o.data.vertices) for o in objs)
        tris = sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons)
        print(f"BUILD {name} parts={len(objs)} verts={verts} tris~{tris}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("PROPS_REAL_S55_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
