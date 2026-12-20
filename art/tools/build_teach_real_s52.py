"""F（2026-12-20）教学楼近景真模 v2：窗模块（关/内倒）+ 石质窗套 + 空调外机。

产物（4 个集合，导出到 assets/art/models/teach，--no-tex）：
- teach_window_module      窗模块（1.9×1.6 洞口，局部原点=洞口下沿中心，+Z 朝外）：
                           倒角主框+内扇+中竖挺+中横挺+执手+曲线剖面窗台；框 mesh `teach_window_module_frame`，玻璃 `glass`。
- teach_window_module_open 内倒变体：同框；两瓣玻璃绕上沿（y=1.52）内倒 15°；框 `teach_window_module_open_frame`，玻璃 `glass_open`。
                           导出前按包围盒归一（与 build_teach.normalize_pivot 同口径）：
                           关窗锚点应为 (0, 0.05, 0)，内倒锚点应为 (0, 0.05, 0.139144)。
- teach_window_surround    外挑石质窗套（同局部坐标，不归一）：主环带+珠线+11 枚牙饰+曲线剖面窗楣+拱心石+
                           剖面窗台唇+卷涡牛腿 ×2。
- teach_ac_unit            单 mesh 真模空调外机（保留原包围盒 ±0.425 / y -0.66..0.30 / z ±0.15，
                           归一后 0.86×0.96×0.30 不变）：圆角机壳+风扇罩环+百叶+铭牌+同心格栅环+十字辐条+轮毂+
                           两片三角牛腿 + 原冷凝水管。

用法：
    blender -b --factory-startup -P art/tools/build_teach_real_s52.py -- --out art/src/teach/teach_real_s52.blend
    blender -b art/src/teach/teach_real_s52.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/teach --only teach_window_module,teach_window_module_open,teach_window_surround,teach_ac_unit --no-tex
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


def G(p):
    return (p[0], -p[2], p[1])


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


def box_mesh(size, center, bevel=0.0, segs=3, taper_bot=1.0, taper_top=1.0, rot_x_deg=0.0, pivot=None):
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
        if rot_x_deg != 0.0:
            pv = Vector(G(pivot if pivot is not None else center))
            p = Matrix.Rotation(math.radians(rot_x_deg), 3, 'X') @ (p - pv) + pv
        v.co = p
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def ring_mesh(ow, oh, iw, ih, z0, z1, cx=0.0, cy=0.0, bevel=0.0, segs=3):
    bm = bmesh.new()

    def rect(w, h, z):
        pts = [(cx - w / 2, cy - h / 2), (cx + w / 2, cy - h / 2),
               (cx + w / 2, cy + h / 2), (cx - w / 2, cy + h / 2)]
        return [bm.verts.new(G((p[0], p[1], z))) for p in pts]

    of, ob = rect(ow, oh, z1), rect(ow, oh, z0)
    i_f, i_b = rect(iw, ih, z1), rect(iw, ih, z0)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((of[i], of[j], i_f[j], i_f[i]))
        bm.faces.new((ob[j], ob[i], i_b[i], i_b[j]))
        bm.faces.new((of[j], of[i], ob[i], ob[j]))
        bm.faces.new((i_f[i], i_f[j], i_b[j], i_b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def profile_mesh(profile_zy, x0, x1, bevel=0.0, segs=3):
    bm = bmesh.new()
    vs = [bm.verts.new((x0, -p[0], p[1])) for p in profile_zy]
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


def loop_ring(center, radius, tube_r, axis='z', sides=8, seg=22):
    cx, cy, cz = center
    pts = []
    for i in range(seg + 1):
        a = 2 * math.pi * i / seg
        if axis == 'z':
            pts.append((cx + radius * math.cos(a), cy + radius * math.sin(a), cz))
        elif axis == 'y':
            pts.append((cx + radius * math.cos(a), cy, cz + radius * math.sin(a)))
        else:
            pts.append((cx, cy + radius * math.cos(a), cz + radius * math.sin(a)))
    return tube_mesh(pts, tube_r, sides=sides, caps=False)


def smooth_merged(bm):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = True
    lim = math.radians(38.0)
    for e in bm.edges:
        if len(e.link_faces) == 2:
            e.smooth = e.calc_face_angle(0.0) < lim
        else:
            e.smooth = False


# teach 图集分区（与 gen_teach_textures.ZONES 逐值一致；2% 边距在 add_zone_uv 内缩）。
TEACH_ZONE = {
    "wall": (0.02, 0.52, 0.48, 0.98),
    "concrete": (0.52, 0.52, 0.98, 0.98),
    "plinth": (0.02, 0.02, 0.48, 0.48),
    "metal": (0.52, 0.02, 0.98, 0.48),
}


def add_zone_uv(mesh, zone, scale=1.5):
    """按世界尺度平铺 UV，落在图集 zone 内并留 2% 边距（避开分区黑边）。

    Blender (x,y,z) → Godot (x, z, -y)；UV 用 gx / gy 两个水平+竖直轴投影。
    """
    u0, v0, u1, v1 = zone
    mu = 0.02 * (u1 - u0)
    mv = 0.02 * (v1 - v0)
    layer = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            gx, gy = co.x, co.z
            fu = (gx / scale) % 1.0
            fv = (gy / scale) % 1.0
            layer.data[li].uv = (u0 + mu + fu * (u1 - u0 - 2 * mu),
                                 v0 + mv + fv * (v1 - v0 - 2 * mv))


def assemble(name, meshes, mat, coll, zone=None, scale=1.5):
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
    smooth_merged(b2)
    b2.to_mesh(out)
    b2.free()
    if zone is not None:
        add_zone_uv(out, TEACH_ZONE[zone], scale)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


def normalize_and_shift(obs, label):
    """与 build_teach.normalize_pivot 同口径：导出坐标 = 局部 - (xcenter, ymin, zcenter)。"""
    xs, gys, gzs = [], [], []
    for ob in obs:
        for v in ob.data.vertices:
            b = ob.matrix_world @ v.co
            xs.append(b.x)
            gys.append(b.z)      # godot y = blender z
            gzs.append(-b.y)     # godot z = -blender y
    cx = (min(xs) + max(xs)) / 2.0
    ymin = min(gys)
    zc = (min(gzs) + max(gzs)) / 2.0
    shift_g = (-cx, -ymin, -zc)
    for ob in obs:
        ob.data.transform(Matrix.Translation((shift_g[0], -shift_g[2], shift_g[1])))
    print("S52_ANCHOR %s %.6f %.6f %.6f" % (label, shift_g[0], shift_g[1], shift_g[2]))
    return shift_g


# ────────────────────────── 1. 教学楼窗模块（关 / 内倒） ──────────────────────────
WIN_W, WIN_H = 1.9, 1.6


def build_window_module(coll, mat, open_variant=False):
    w, h = WIN_W, WIN_H
    cy = h / 2.0
    stem = "teach_window_module_open" if open_variant else "teach_window_module"

    frame = []
    # 主框（0.16 宽，深 -0.095..0.10）
    frame.append(ring_mesh(w, h, w - 0.16, h - 0.16, -0.095, 0.100, cx=0.0, cy=cy, bevel=0.012, segs=3))
    # 内扇（0.06 宽，z 0.04..0.096）
    frame.append(ring_mesh(w - 0.16, h - 0.16, w - 0.28, h - 0.28, 0.040, 0.096, cx=0.0, cy=cy, bevel=0.009, segs=3))
    # 中竖挺 / 中横挺（y 0.94..1.01 → 中心 0.975）
    frame.append(box_mesh((0.070, h - 0.28, 0.054), (0.0, cy, 0.068), bevel=0.010, segs=3))
    frame.append(box_mesh((w - 0.28, 0.070, 0.054), (0.0, 0.975, 0.068), bevel=0.010, segs=3))
    # 窗执手（中竖挺 y=0.70；z 压在 ≤0.10 内保持锚点 z=0）
    frame.append(cyl_mesh((0.0, 0.70, 0.088), 0.024, 0.018, axis='z', sides=14))
    frame.append(box_mesh((0.020, 0.085, 0.014), (0.0, 0.655, 0.092), bevel=0.005, segs=2))
    # 曲线剖面窗台（x ±1.02，y -0.05..0.0，外口卷边）
    sill_prof = [(-0.10, 0.0), (0.10, 0.0), (0.10, -0.014), (0.088, -0.029),
                 (0.058, -0.038), (0.040, -0.050), (-0.10, -0.050)]
    frame.append(profile_mesh(sill_prof, -1.02, 1.02, bevel=0.006, segs=2))
    frame_ob = assemble(stem + "_frame", frame, mat, coll, zone="concrete", scale=1.2)

    glass_meshes = []
    rot = 15.0 if open_variant else 0.0
    pivot = (0.0, h - 0.08, 0.0)
    for x0, x1 in ((-w / 2 + 0.08, -0.035), (0.035, w / 2 - 0.08)):
        gx = (x0 + x1) / 2.0
        gw = x1 - x0
        if open_variant:
            glass_meshes.append(box_mesh((gw, h - 0.16, 0.012), (gx, cy, 0.0),
                                         rot_x_deg=rot, pivot=pivot))
        else:
            # 玻璃面 z=0（与旧模块同口径：锚点 (0,0.05,0)；内倒变体锚点 (0,0.05,0.139144)）
            glass_meshes.append(box_mesh((gw, h - 0.16, 0.012), (gx, cy, 0.0)))
    glass_ob = assemble("glass_open" if open_variant else "glass", glass_meshes, mat, coll)

    normalize_and_shift([frame_ob, glass_ob], stem)


# ────────────────────────── 2. 教学楼石质窗套 v2 ──────────────────────────
def build_surround(coll, mat):
    parts = []
    # 主环带（洞口 1.9×1.6 外扩 0.11；y -0.10..1.70，z 0.10..0.168）
    parts.append(ring_mesh(WIN_W + 0.22, WIN_H + 0.20, WIN_W, WIN_H, 0.100, 0.168,
                           cx=0.0, cy=0.80, bevel=0.012, segs=3))
    # 珠线压边
    parts.append(ring_mesh(WIN_W + 0.04, WIN_H + 0.04, WIN_W, WIN_H, 0.150, 0.198,
                           cx=0.0, cy=0.80, bevel=0.007, segs=2))
    # 叠级窗楣（曲线剖面，x ±1.14）
    lintel_prof = [(0.090, 1.680), (0.225, 1.680), (0.225, 1.705), (0.200, 1.725),
                   (0.200, 1.755), (0.170, 1.785), (0.090, 1.785)]
    parts.append(profile_mesh(lintel_prof, -1.14, 1.14, bevel=0.006, segs=3))
    # 牙饰 11 枚（y 1.6075..1.6625）
    for i in range(11):
        dx = -0.80 + 0.16 * i
        parts.append(box_mesh((0.075, 0.055, 0.045), (dx, 1.635, 0.176), bevel=0.006, segs=2))
    # 拱心石（收底）
    parts.append(box_mesh((0.20, 0.30, 0.14), (0.0, 1.70, 0.190), bevel=0.010, segs=3, taper_bot=0.72))
    # 剖面窗台唇（外挑到 z=0.245）
    sill_prof = [(0.090, 0.020), (0.245, 0.020), (0.245, -0.010), (0.210, -0.035),
                 (0.155, -0.052), (0.090, -0.068)]
    parts.append(profile_mesh(sill_prof, -1.13, 1.13, bevel=0.006, segs=3))
    # 卷涡牛腿 ×2（收底块 + 卷涡柱）
    for sx in (-0.80, 0.80):
        parts.append(box_mesh((0.10, 0.17, 0.15), (sx, -0.155, 0.135),
                              bevel=0.010, segs=3, taper_bot=0.55))
        parts.append(cyl_mesh((sx, -0.222, 0.168), 0.035, 0.10, axis='x', sides=14))
    assemble("teach_window_surround", parts, mat, coll, zone="concrete", scale=1.2)


# ────────────────────────── 3. 真模空调外机（单 mesh，包围盒口径不变） ──────────────────────────
def build_ac_unit(coll, mat):
    fan_c = (-0.125, 0.0)
    parts = [
        # 圆角机壳 0.85×0.60×0.22（z ±0.11）
        box_mesh((0.85, 0.60, 0.22), (0.0, 0.0, 0.0), bevel=0.028, segs=3),
        # 风扇罩环（前面 z=0.112）
        loop_ring((fan_c[0], fan_c[1], 0.114), 0.228, 0.015, axis='z', sides=10, seg=26),
        # 右侧百叶 7 片
    ]
    for i in range(7):
        parts.append(box_mesh((0.225, 0.016, 0.016), (0.30, -0.21 + 0.07 * i, 0.114),
                              bevel=0.005, segs=2))
    # 铭牌 + 底脚
    parts.append(box_mesh((0.10, 0.042, 0.012), (-0.10, -0.255, 0.113), bevel=0.005, segs=2))
    for fx in (-0.33, 0.33):
        parts.append(box_mesh((0.07, 0.040, 0.06), (fx, -0.322, 0.02), bevel=0.010, segs=2))
    # 风扇背板 + 同心格栅环 ×3 + 十字辐条 + 轮毂
    parts.append(cyl_mesh((fan_c[0], fan_c[1], 0.110), 0.214, 0.012, axis='z', sides=26))
    for rr in (0.218, 0.148, 0.076):
        parts.append(loop_ring((fan_c[0], fan_c[1], 0.126), rr, 0.008, axis='z', sides=8, seg=24))
    parts.append(box_mesh((0.430, 0.016, 0.014), (fan_c[0], fan_c[1], 0.126), bevel=0.004, segs=2))
    parts.append(box_mesh((0.016, 0.430, 0.014), (fan_c[0], fan_c[1], 0.126), bevel=0.004, segs=2))
    parts.append(cyl_mesh((fan_c[0], fan_c[1], 0.130), 0.048, 0.026, axis='z', sides=18))
    # 两片三角牛腿支架（x=±0.30，z -0.15..0.15，y -0.36..-0.12）
    prof = [(-0.15, -0.36), (0.15, -0.36), (-0.15, -0.12)]
    for bx in (-0.30, 0.30):
        parts.append(profile_mesh(prof, bx - 0.035, bx + 0.035, bevel=0.008, segs=2))
    # 冷凝水管（保持原包围盒下界 y=-0.66）
    parts.append(cyl_mesh((0.30, -0.48, -0.04), 0.010, 0.36, axis='y', sides=10))
    ob = assemble("teach_ac_unit", parts, mat, coll, zone="concrete", scale=1.0)
    normalize_and_shift([ob], "teach_ac_unit")


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    mat = bpy.data.materials.new("TeachRealS52")
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.62, 0.60, 0.565, 1.0)

    for cname, fn in (
        ("teach_window_module", lambda c, m: build_window_module(c, m, False)),
        ("teach_window_module_open", lambda c, m: build_window_module(c, m, True)),
        ("teach_window_surround", build_surround),
        ("teach_ac_unit", build_ac_unit),
    ):
        col = bpy.data.collections.new(cname)
        scene.collection.children.link(col)
        fn(col, mat)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("TEACH_REAL_S52_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())