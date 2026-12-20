"""D（2026-12-20）宿舍近景样板：Blender 真模（非拼方盒）。
- dorm_window_real：真窗模块（窗套线脚 + 框 + 扇 + 十字梃 + 剖面窗台 + 牛腿 + 叠级窗楣 + 拱心石 + 玻璃）
  局部原点=窗洞中心墙面，+Z 朝外，按 1.6×1.4 尺寸建；两个 mesh：DormWin_Frame / DormWin_Glass。
- dorm_dressing：入口石材门套（门柱/柱础/柱头/门楣/檐口/拱心石）+ 倒角台阶 +
  圆管弯头扶手（顶管/中管/立柱/墙面法兰）+ 圆管线槽（横管/竖管/弯头/管卡）+ 倒角接线盒/电表箱。
  入口中心 x=16.0（楼体中心，正面真门洞 x∈[15.4,16.6]）；线槽绕开门洞分左右两段。
- site_dorm_door_canopy：真模雨棚（斜挑板+檐口滴水条 + 两侧圆钢拉杆+墙面法兰），3 个节点 DoorCanopy_*。

建模手段：bmesh 倒角（bevel segments 2~3）、闭合剖面沿 X 挤出（线脚/窗台/挑板）、
圆截面沿圆角折线扫掠（圆管/扶手/拉杆）。全部烘焙世界/局部坐标，导出 --no-tex，运行期换共享材质。

用法：
    blender -b --factory-startup -P art/tools/build_dorm_real_s51.py -- --out art/src/site/dorm_real_s51.blend
    blender -b art/src/site/dorm_real_s51.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only dorm_window_real,dorm_dressing,site_dorm_door_canopy --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


# Godot (x, y, z) -> Blender (x, -z, y)
def G(p):
    return (p[0], -p[2], p[1])


def mesh_from_bm(bm):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("tmp")
    bm.to_mesh(me)
    bm.free()
    return me


def bevel_bm(bm, width, segs=2):
    if width <= 0:
        return
    bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges), offset=width,
                    offset_type='OFFSET', segments=segs, profile=0.5,
                    affect='EDGES', clamp_overlap=True)


def box_mesh(size, center, bevel=0.0, segs=2, taper_bot=1.0, taper_top=1.0):
    """Godot size/center；taper_bot/top 对顶/底 XZ 截面等比收缩（牛腿/拱心石）。"""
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
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def ring_mesh(ow, oh, iw, ih, z0, z1, cx=0.0, cy=0.0, bevel=0.0, segs=2):
    """Godot XY 平面矩形环（外 ow×oh、内 iw×ih）沿 Z 从 z0 挤到 z1。"""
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


def profile_mesh(profile_zy, x0, x1, bevel=0.0, segs=2):
    """Godot (z,y) 闭合剖面沿 X 从 x0 挤到 x1（线脚/窗台/挑板）。"""
    bm = bmesh.new()
    vs = [bm.verts.new((x0, -p[0], p[1])) for p in profile_zy]
    f = bm.faces.new(vs)
    ret = bmesh.ops.extrude_face_region(bm, geom=[f])
    ev = [e for e in ret['geom'] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=ev, vec=(x1 - x0, 0.0, 0.0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def fillet_path(pts, radius, steps=6):
    """Godot 折线 -> 内角圆角路径（逐点采样二次贝塞尔）。"""
    if len(pts) < 3:
        return [tuple(p) for p in pts]
    out = [tuple(pts[0])]
    for i in range(1, len(pts) - 1):
        p0, p1, p2 = Vector(pts[i - 1]), Vector(pts[i]), Vector(pts[i + 1])
        d1, d2 = p0 - p1, p2 - p1
        l1, l2 = d1.length, d2.length
        if l1 < 1e-6 or l2 < 1e-6:
            continue
        r = min(radius, l1 * 0.45, l2 * 0.45)
        a = p1 + d1.normalized() * r
        b = p1 + d2.normalized() * r
        for s in range(steps + 1):
            t = s / steps
            q = a * (1 - t) ** 2 + p1 * 2 * (1 - t) * t + b * t ** 2
            out.append(tuple(q))
    out.append(tuple(pts[-1]))
    return out


def tube_mesh(points_godot, radius, sides=10, caps=True):
    """圆截面沿折线扫掠（平行输运标架）。"""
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


def cyl_mesh(center, radius, depth, axis='z', sides=14):
    cx, cy, cz = center
    h = depth / 2
    if axis == 'x':
        a, b = (cx - h, cy, cz), (cx + h, cy, cz)
    elif axis == 'y':
        a, b = (cx, cy - h, cz), (cx, cy + h, cz)
    else:
        a, b = (cx, cy, cz - h), (cx, cy, cz + h)
    return tube_mesh([a, b], radius, sides=sides)


def assemble(name, meshes, mat, coll):
    bm = bmesh.new()
    for me in meshes:
        bm.from_mesh(me)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for me in meshes:
        bpy.data.meshes.remove(me)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


# ────────────────────────── 1. 真窗模块 ──────────────────────────
def build_window(coll, mat):
    W, H = 1.6, 1.4
    frame = []
    frame.append(ring_mesh(W + 0.26, H + 0.26, W, H, -0.02, 0.045, bevel=0.010, segs=2))
    frame.append(ring_mesh(W, H, W - 0.24, H - 0.24, -0.02, 0.085, bevel=0.010, segs=2))
    frame.append(ring_mesh(W - 0.24, H - 0.24, W - 0.34, H - 0.34, 0.05, 0.11, bevel=0.007, segs=2))
    frame.append(box_mesh((0.055, H - 0.34, 0.055), (0.0, 0.0, 0.082), bevel=0.007))
    frame.append(box_mesh((W - 0.34, 0.046, 0.055), (0.0, 0.0, 0.082), bevel=0.007))
    sill_prof = [(-0.02, -0.84), (0.24, -0.84), (0.24, -0.878), (0.20, -0.925), (-0.02, -0.925)]
    frame.append(profile_mesh(sill_prof, -(W / 2 + 0.17), W / 2 + 0.17, bevel=0.008, segs=2))
    frame.append(box_mesh((W + 0.30, 0.035, 0.03), (0.0, -0.947, 0.165), bevel=0.006))
    for sx in (-0.64, 0.64):
        frame.append(box_mesh((0.085, 0.13, 0.145), (sx, -0.985, 0.075),
                              bevel=0.008, taper_bot=0.6))
    lintel_prof = [(-0.015, 0.835), (0.115, 0.835), (0.115, 0.875), (0.085, 0.905),
                   (0.085, 0.93), (0.05, 0.955), (-0.015, 0.955)]
    frame.append(profile_mesh(lintel_prof, -(W / 2 + 0.19), W / 2 + 0.19, bevel=0.005, segs=2))
    frame.append(box_mesh((0.20, 0.24, 0.12), (0.0, 0.905, 0.065),
                          bevel=0.008, taper_bot=0.74))
    assemble("DormWin_Frame", frame, mat, coll)
    glass = box_mesh((W - 0.19, H - 0.19, 0.004), (0.0, 0.0, 0.066))
    assemble("DormWin_Glass", [glass], mat, coll)


# ────────────────────────── 2. 入口真模（世界坐标，入口中心 x=16.0） ──────────────────────────
def build_dressing(coll, mat):
    zw = -79.0
    cx = 16.0

    # 台阶：平台 + 下级踏步（倒角 3 段）
    steps = [
        box_mesh((1.86, 0.10, 0.62), (cx, 0.075, -78.68), bevel=0.018, segs=3),
        box_mesh((2.10, 0.06, 0.34), (cx, 0.045, -78.20), bevel=0.016, segs=3),
    ]
    # 石材门套：门柱 / 柱础 / 柱头 / 门楣 / 檐口 / 拱心石（门洞 x∈[15.4,16.6]）
    for x in (cx - 0.67, cx + 0.67):
        steps.append(box_mesh((0.14, 2.40, 0.11), (x, 1.30, zw + 0.055), bevel=0.012))
        steps.append(box_mesh((0.19, 0.34, 0.15), (x, 0.17, zw + 0.075), bevel=0.012))
        steps.append(box_mesh((0.19, 0.10, 0.15), (x, 2.47, zw + 0.075), bevel=0.010))
    steps.append(box_mesh((1.86, 0.15, 0.16), (cx, 2.525, zw + 0.08), bevel=0.012))
    steps.append(box_mesh((1.98, 0.055, 0.22), (cx, 2.635, zw + 0.11), bevel=0.010))
    steps.append(box_mesh((0.20, 0.26, 0.14), (cx, 2.56, zw + 0.10), bevel=0.008, taper_bot=0.74))
    assemble("DormDress_Step", steps, mat, coll)

    # 扶手栏杆（两侧）：圆管顶扶手（弯头下地）+ 中横管 + 立柱 + 墙/地法兰
    for side, x in (("L", cx - 0.83), ("R", cx + 0.83)):
        parts = []
        top_path = fillet_path([(x, 0.95, zw + 0.03), (x, 0.95, -76.86), (x, 0.045, -76.86)], 0.09)
        parts.append(tube_mesh(top_path, 0.028, sides=12))
        parts.append(tube_mesh([(x, 0.56, zw + 0.03), (x, 0.56, -76.86)], 0.017, sides=10))
        parts.append(tube_mesh([(x, 0.04, -77.86), (x, 0.935, -77.86)], 0.024, sides=12))
        parts.append(cyl_mesh((x, 0.95, zw + 0.012), 0.050, 0.024, axis='z'))
        parts.append(cyl_mesh((x, 0.56, zw + 0.012), 0.044, 0.024, axis='z'))
        parts.append(cyl_mesh((x, 0.035, -76.86), 0.050, 0.03, axis='y'))
        parts.append(cyl_mesh((x, 0.035, -77.86), 0.050, 0.03, axis='y'))
        assemble(f"DormDress_Rail_{side}", parts, mat, coll)

    # 外露圆管线槽（世界）：主横管 y=1.20 绕开门洞分左右两段（左 9.05..15.18，右 17.05..25.53 弯头下地）；
    # 细管 y=1.42 进电表箱顶；左端竖管上行；管卡若干
    zp = zw + 0.075
    pipes = []
    pipes.append(tube_mesh([(9.05, 1.20, zp), (15.18, 1.20, zp)], 0.030, sides=12))
    pipes.append(tube_mesh(fillet_path([(17.05, 1.20, zp), (25.53, 1.20, zp), (25.53, 0.04, zp)], 0.12),
                           0.030, sides=12))
    pipes.append(cyl_mesh((9.05, 1.20, zw + 0.025), 0.052, 0.05, axis='z'))
    pipes.append(cyl_mesh((15.18, 1.20, zw + 0.025), 0.052, 0.05, axis='z'))
    pipes.append(cyl_mesh((17.05, 1.20, zw + 0.025), 0.052, 0.05, axis='z'))
    pipes.append(cyl_mesh((25.53, 0.03, zp), 0.050, 0.035, axis='y'))
    thin_path = fillet_path([(9.05, 1.42, zp - 0.01), (17.4, 1.42, zp - 0.01), (17.4, 1.74, zp - 0.01)], 0.08)
    pipes.append(tube_mesh(thin_path, 0.019, sides=10))
    pipes.append(cyl_mesh((9.05, 1.42, zw + 0.025), 0.038, 0.05, axis='z'))
    pipes.append(tube_mesh([(9.05, 1.18, zp), (9.05, 3.62, zp)], 0.030, sides=12))
    pipes.append(cyl_mesh((9.05, 3.62, zw + 0.02), 0.050, 0.05, axis='z'))
    pipes.append(cyl_mesh((9.05, 1.20, zp), 0.042, 0.05, axis='y'))
    for cxp in (11.3, 14.2, 18.3, 20.0, 23.0):
        pipes.append(cyl_mesh((cxp, 1.20, zp), 0.043, 0.03, axis='x'))
    for cyp in (2.45, 3.20):
        pipes.append(cyl_mesh((9.05, cyp, zp), 0.043, 0.03, axis='y'))
    pipes.append(tube_mesh([(17.4, 1.15, zp), (17.4, 0.04, zp)], 0.018, sides=10))
    assemble("DormDress_Trunk", pipes, mat, coll)

    # 接线盒 ×2（倒角箱体 + 盖板 + 四角螺钉；位于窗间空白墙 x=13.4 / 21.0）
    for tag, jx in (("A", 13.4), ("B", 21.0)):
        parts = [
            box_mesh((0.28, 0.36, 0.09), (jx, 1.20, zw + 0.055), bevel=0.012),
            box_mesh((0.23, 0.31, 0.025), (jx, 1.20, zw + 0.108), bevel=0.008),
        ]
        for dx in (-0.085, 0.085):
            for dy in (-0.12, 0.12):
                parts.append(cyl_mesh((jx + dx, 1.20 + dy, zw + 0.122), 0.010, 0.012, axis='z', sides=8))
        assemble(f"DormDress_Junc_{tag}", parts, mat, coll)

    # 电表箱（倒角箱 + 表门 + 表盘窗框 + 表盘 + 旋钮 + 合页；门楣与窗 19 之间 x=17.4）
    mx, my = 17.4, 1.42
    meter = [
        box_mesh((0.42, 0.54, 0.10), (mx, my, zw + 0.06), bevel=0.014),
        box_mesh((0.34, 0.44, 0.03), (mx, my, zw + 0.122), bevel=0.010),
        ring_mesh(0.20, 0.16, 0.16, 0.12, zw + 0.135, zw + 0.155, cx=mx, cy=my + 0.08, bevel=0.004),
        cyl_mesh((mx, my + 0.08, zw + 0.142), 0.052, 0.012, axis='z', sides=16),
        cyl_mesh((mx + 0.16, my - 0.12, zw + 0.126), 0.014, 0.04, axis='z', sides=10),
    ]
    for hy in (my - 0.14, my + 0.14):
        meter.append(cyl_mesh((mx - 0.175, hy, zw + 0.118), 0.012, 0.06, axis='y', sides=8))
    assemble("DormDress_Meter", meter, mat, coll)


# ────────────────────────── 3. 门头雨棚真模（局部坐标） ──────────────────────────
def build_canopy(coll, mat):
    slab = [
        profile_mesh([(-0.56, -0.065), (0.55, -0.065), (0.55, 0.025), (-0.56, 0.075)],
                     -1.50, 1.50, bevel=0.012, segs=2),
        profile_mesh([(0.50, -0.095), (0.575, -0.095), (0.575, 0.012), (0.55, 0.03), (0.50, 0.02)],
                     -1.52, 1.52, bevel=0.006),
    ]
    assemble("DoorCanopy_Slab", slab, mat, coll)
    for side, x in (("L", -1.30), ("R", 1.30)):
        brace = [
            tube_mesh([(x, -0.70, -0.56), (x, -0.075, 0.40)], 0.022, sides=10),
            cyl_mesh((x, -0.70, -0.555), 0.050, 0.03, axis='z'),
            cyl_mesh((x, -0.075, 0.40), 0.034, 0.02, axis='z'),
        ]
        assemble(f"DoorCanopy_Brace_{side}", brace, mat, coll)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    mat = bpy.data.materials.new("DormRealS51")
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.62, 0.60, 0.56, 1.0)

    c_win = bpy.data.collections.new("dorm_window_real")
    scene.collection.children.link(c_win)
    build_window(c_win, mat)

    c_dress = bpy.data.collections.new("dorm_dressing")
    scene.collection.children.link(c_dress)
    build_dressing(c_dress, mat)

    c_canopy = bpy.data.collections.new("site_dorm_door_canopy")
    scene.collection.children.link(c_canopy)
    build_canopy(c_canopy, mat)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("DORM_REAL_S51_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())