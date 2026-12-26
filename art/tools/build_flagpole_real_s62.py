"""S62 / B3d（2026-12-23）旗杆「杆身 / 顶球 / 旗绳」Blender 真模套件。

产物：1 个 collection `flagpole_real_s62`（`--no-tex`，导出到
assets/art/models/prop/flagpole_real_s62.glb）：
- 根坐标系 = 原 `Flagpole` 节点局部系（(-17.5,0,-30) 处，+Y 向上，1 unit = 1m）。
  保留 3 个原语义节点名/锚点：
  - `Pole`：锚点 (0, 5.5, 0)；旧 CylinderMesh r0.16 × h11（y 0..11）→ 真模锥形旗杆：
    基座法兰/护套（r0.16，藏在 prop_flag_base 钢护圈内）+ 20 边锥形杆身（r0.150→0.062）+
    三道节段箍环 + 杆顶承托/颈帽 + 顶部旗绳滑轮组（轴/护板/吊臂）+ 下部系绳羊角 +
    检修口盖板。包络严格 0.32×11×0.32（x/z ±0.16，y 0..11），与旧碰撞 r0.16×h11 等价。
  - `FlagBall`：锚点 (0, 11.1, 0)；旧 SphereMesh r0.12 → 真模顶球：
    球体（r0.108）+ 赤道凸带（外 0.12）+ 顶端珠（顶 +0.12）+ 底颈箍（底 -0.12），
    包络 0.24³ 与旧球等价。
  - `FlagRope`：锚点 (-0.11, 5.45, 0)；旧 CylinderMesh r0.02 × h10.9 →
    绞股旗绳：8 边细管沿 y -5.45..+5.45（长 10.9），截面半径随螺旋相位 0.013..0.020 起伏，
    读作麻/尼龙绞绳；径向 ≤0.02。
- 每件单材质槽（兜底色名 `FlagPole` = 旧共享 Solid 名/色），运行期 C# 以 GeometryKit
  共享实例（AUD-541）覆盖；0 贴图 / 0 碰撞（碰撞仍由 `FlagPoleBody` CylinderShape3D 承担）。
- `FlagBaseMesh`（prop_flag_base）与 `FlagCloth`（prop_flag）不在本套件内（既有 prop 资产不动）。

坐标：Godot (x,y,z) → Blender (x,-z,y)（export_kit.py 再 +Y Up 转回）。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_flagpole_real_s62.py -- ^
        --out art/src/prop/flagpole_real_s62.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" ^
        -b art/src/prop/flagpole_real_s62.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/prop ^
        --only flagpole_real_s62 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

POLE_ANCHOR = (0.0, 5.5, 0.0)
BALL_ANCHOR = (0.0, 11.1, 0.0)
ROPE_ANCHOR = (-0.11, 5.45, 0.0)
UV_WORLD_SCALE = 1.0 / 0.55


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


# ── 坐标 / bmesh 基础件 ──────────────────────────────────────────────────────
def _b(x, y, z):
    """Godot 局部 (x,y,z) → Blender (x,-z,y)。"""
    return (x, -z, y)


def bvec(x, y, z):
    return Vector(_b(x, y, z))


def mesh_from_pydata(name, verts_godot, faces):
    me = bpy.data.meshes.new(name)
    me.from_pydata([_b(*v) for v in verts_godot], [], faces)
    me.update()
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    return me


def smooth_shade(me, angle_deg=38.0):
    bm = bmesh.new()
    bm.from_mesh(me)
    lim = math.radians(angle_deg)
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) == 2:
            e.smooth = e.calc_face_angle(0.0) < lim
        else:
            e.smooth = False
    bm.to_mesh(me)
    bm.free()


def assign_box_uv_meters(me):
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        loops = list(poly.loop_indices)
        n = poly.normal
        ngx, ngy, ngz = abs(n.x), abs(n.z), abs(n.y)
        for li in loops:
            co = me.vertices[me.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            if ngx >= ngy and ngx >= ngz:
                u, v = gz, gy
            elif ngy >= ngx and ngy >= ngz:
                u, v = gx, gz
            else:
                u, v = gx, gy
            uv.data[li].uv = (u * UV_WORLD_SCALE, v * UV_WORLD_SCALE)


def assemble(name, mesh_list, mat, coll, origin, do_smooth=True, smooth_angle=38.0):
    bm = bmesh.new()
    for m in mesh_list:
        bm.from_mesh(m)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for m in mesh_list:
        bpy.data.meshes.remove(m)
    if do_smooth:
        smooth_shade(out, smooth_angle)
    ob_bl = bvec(*origin)
    for v in out.vertices:
        v.co -= ob_bl
    assign_box_uv_meters(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    ob.location = ob_bl
    coll.objects.link(ob)
    return ob


def make_material(name, rgb, rough=0.55, metallic=0.45):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


# ── 几何生成（Godot 坐标：X 右 / Y 上 / Z）──────────────────────────────────
def lathe_y(profile, sides=20):
    """绕 Y 轴旋转：profile = [(y, r), ...]；r≈0 塌成单点。"""
    verts = []
    faces = []
    rings = []
    for (y, r) in profile:
        if r <= 1e-6:
            rings.append([len(verts)])
            verts.append((0.0, y, 0.0))
        else:
            ring = []
            for j in range(sides):
                th = 2.0 * math.pi * j / sides
                ring.append(len(verts))
                verts.append((r * math.cos(th), y, r * math.sin(th)))
            rings.append(ring)
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        if len(a) > 1 and len(b) > 1:
            for j in range(sides):
                j2 = (j + 1) % sides
                faces.append((a[j], a[j2], b[j2], b[j]))
        elif len(a) > 1 and len(b) == 1:
            for j in range(sides):
                j2 = (j + 1) % sides
                faces.append((a[j], a[j2], b[0]))
        elif len(a) == 1 and len(b) > 1:
            for j in range(sides):
                j2 = (j + 1) % sides
                faces.append((a[0], b[j], b[j2]))
    return verts, faces


def cylinder_axis(axis, center, radius, length, sides=16, r_top=None):
    """闭合圆柱（axis='x'|'y'|'z'），可带半径收分。"""
    if r_top is None:
        r_top = radius
    cx, cy, cz = center
    h = length * 0.5
    verts = []
    faces = []

    def point(u, v, w, r, ang):
        ca, sa = math.cos(ang), math.sin(ang)
        if axis == "x":
            return (u, r * ca, r * sa)
        if axis == "y":
            return (r * ca, u, r * sa)
        return (r * ca, r * sa, u)

    rings = []
    for (u, r) in ((-h, radius), (h, r_top)):
        ring = []
        for j in range(sides):
            ang = 2.0 * math.pi * j / sides
            px, py, pz = point(u, 0, 0, r, ang)
            ring.append(len(verts))
            verts.append((cx + px, cy + py, cz + pz))
        rings.append(ring)
    # caps centers
    c0 = len(verts)
    p0 = point(-h, 0, 0, 0, 0)
    verts.append((cx + p0[0], cy + p0[1], cz + p0[2]))
    c1 = len(verts)
    p1 = point(h, 0, 0, 0, 0)
    verts.append((cx + p1[0], cy + p1[1], cz + p1[2]))
    a, b = rings
    for j in range(sides):
        j2 = (j + 1) % sides
        faces.append((a[j], a[j2], b[j2], b[j]))
        faces.append((c0, a[j2], a[j]))
        faces.append((c1, b[j], b[j2]))
    return verts, faces


def uv_sphere(center, radius, segs=24, rings=12):
    cx, cy, cz = center
    verts = []
    faces = []
    cols = []
    # 顶部
    top = len(verts)
    verts.append((cx, cy + radius, cz))
    for i in range(1, rings):
        lat = math.pi * i / rings
        r = radius * math.sin(lat)
        y = cy + radius * math.cos(lat)
        row = []
        for j in range(segs):
            th = 2.0 * math.pi * j / segs
            row.append(len(verts))
            verts.append((cx + r * math.cos(th), y, cz + r * math.sin(th)))
        cols.append(row)
    bot = len(verts)
    verts.append((cx, cy - radius, cz))
    for j in range(segs):
        j2 = (j + 1) % segs
        faces.append((top, cols[0][j], cols[0][j2]))
        faces.append((bot, cols[-1][j2], cols[-1][j]))
    for i in range(len(cols) - 1):
        a, b = cols[i], cols[i + 1]
        for j in range(segs):
            j2 = (j + 1) % segs
            faces.append((a[j], b[j], b[j2], a[j2]))
    return verts, faces


def torus_y(center, rmaj, rmin, major_sides=24, minor_sides=6):
    """绕 Y 轴的圆环（用于顶球赤道箍）。"""
    cx, cy, cz = center
    verts = []
    grid = []
    for i in range(major_sides):
        phi = 2.0 * math.pi * i / major_sides
        ring = []
        for j in range(minor_sides):
            psi = 2.0 * math.pi * j / minor_sides
            rr = rmaj + rmin * math.cos(psi)
            x = rr * math.cos(phi)
            z = rr * math.sin(phi)
            y = rmin * math.sin(psi)
            ring.append(len(verts))
            verts.append((cx + x, cy + y, cz + z))
        grid.append(ring)
    faces = []
    for i in range(major_sides):
        i2 = (i + 1) % major_sides
        for j in range(minor_sides):
            j2 = (j + 1) % minor_sides
            faces.append((grid[i][j], grid[i2][j], grid[i2][j2], grid[i][j2]))
    return verts, faces


def box_godot(x0, x1, y0, y1, z0, z1):
    verts = [
        (x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
        (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1),
    ]
    faces = [
        (0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
        (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7),
    ]
    return verts, faces


def merge_parts(parts):
    verts = []
    faces = []
    for (pv, pf) in parts:
        base = len(verts)
        verts.extend(pv)
        for f in pf:
            faces.append(tuple(base + i for i in f))
    return verts, faces


def shaft_radius(y):
    """杆身半径：y=0.44 r0.150 → y=10.86 r0.062 线性收分。"""
    t = (y - 0.44) / (10.86 - 0.44)
    t = max(0.0, min(1.0, t))
    return 0.150 + (0.062 - 0.150) * t


# ── 1. Pole（杆身，含基座法兰 / 箍环 / 杆顶 / 滑轮 / 羊角 / 检修口）────────────
def build_pole(mat, coll):
    parts = []

    # 基座法兰/护套：y 0..0.44，r 0.16（藏在 prop_flag_base 钢护圈 r0.19/0.24 内；给足旧 AABB ±0.16）
    parts.append(lathe_y([(0.000, 0.0), (0.000, 0.160), (0.440, 0.160), (0.440, 0.0)], 20))

    # 护圈顶过渡环：0.46..0.56（r0.158→0.150，盖住旧钢护圈顶 y=0.46 与杆身接缝）
    parts.append(lathe_y([
        (0.460, 0.0), (0.460, 0.158), (0.500, 0.158),
        (0.525, 0.154), (0.560, 0.150), (0.560, 0.0),
    ], 20))

    # 锥形杆身：0.44..10.86（12 段）
    shaft = [(0.440, 0.0)]
    for i in range(13):
        t = i / 12.0
        y = 0.44 + (10.86 - 0.44) * t
        shaft.append((y, shaft_radius(y)))
    shaft.append((10.86, 0.0))
    parts.append(lathe_y(shaft, 20))

    # V5c：节段箍环加密到 7 道（y 1.60/2.75/4.10/5.40/6.70/8.05/9.40；r = 杆身 + 0.006）
    for yc in (1.60, 2.75, 4.10, 5.40, 6.70, 8.05, 9.40):
        rb = shaft_radius(yc) + 0.006
        parts.append(lathe_y([
            (yc - 0.070, 0.0), (yc - 0.070, shaft_radius(yc - 0.07) + 0.001),
            (yc - 0.052, rb), (yc + 0.052, rb),
            (yc + 0.070, shaft_radius(yc + 0.07) + 0.001), (yc + 0.070, 0.0),
        ], 20))

    # 杆顶承托/颈帽：10.80..11.00（顶 y=11.00 收进顶球；保持旧包络高度）
    parts.append(lathe_y([
        (10.800, 0.0), (10.800, 0.070), (10.830, 0.076),
        (10.920, 0.074), (10.950, 0.066), (10.950, 0.048),
        (10.990, 0.044), (11.000, 0.040), (11.000, 0.0),
    ], 20))

    # 顶部滑轮组（-X 侧，与旗绳 x=-0.11 对齐）：吊臂 + 护板 ×2 + 滑轮（轴沿 Z）
    parts.append(box_godot(-0.120, -0.058, 10.700, 10.800, -0.012, 0.012))
    parts.append(box_godot(-0.145, -0.078, 10.712, 10.788, -0.024, -0.016))
    parts.append(box_godot(-0.145, -0.078, 10.712, 10.788, 0.016, 0.024))
    parts.append(cylinder_axis("z", (-0.110, 10.750, 0.0), 0.042, 0.028, sides=16))
    # 轮轴销
    parts.append(cylinder_axis("z", (-0.110, 10.750, 0.0), 0.012, 0.060, sides=10))

    # 下部系绳羊角（y≈1.38，-X 侧；贴杆面凸 1.5cm，最大 |x|=0.158）
    parts.append(box_godot(-0.154, -0.133, 1.320, 1.440, -0.020, 0.020))
    parts.append(cylinder_axis("z", (-0.146, 1.380, 0.0), 0.011, 0.140, sides=10))
    parts.append(uv_sphere((-0.146, 1.380, -0.068), 0.011, segs=8, rings=4))
    parts.append(uv_sphere((-0.146, 1.380, 0.068), 0.011, segs=8, rings=4))

    # V5c：额外的系绳羊角一对（y 0.90 / 2.05，-X 侧；最大 |x|≤0.158）
    for yc in (0.90, 2.05):
        parts.append(box_godot(-0.154, -0.133, yc - 0.060, yc + 0.060, -0.020, 0.020))
        parts.append(cylinder_axis("z", (-0.146, yc, 0.0), 0.011, 0.140, sides=10))
        parts.append(uv_sphere((-0.146, yc, -0.068), 0.011, segs=8, rings=4))
        parts.append(uv_sphere((-0.146, yc, 0.068), 0.011, segs=8, rings=4))

    # V5c：顶部旗绳导环（y 10.20，绕杆小环；落在 ±0.16 包络内）
    parts.append(torus_y((0.0, 10.200, 0.0), 0.078, 0.008, major_sides=20, minor_sides=5))

    # 检修口盖板（y 0.62..0.96，-X 侧，外表面 x=-0.154）
    parts.append(box_godot(-0.154, -0.136, 0.620, 0.960, -0.040, 0.040))
    # 盖板上下铰链轴
    parts.append(cylinder_axis("z", (-0.152, 0.650, 0.0), 0.008, 0.100, sides=8))
    parts.append(cylinder_axis("z", (-0.152, 0.930, 0.0), 0.008, 0.100, sides=8))

    verts, faces = merge_parts(parts)
    me = mesh_from_pydata("part_Pole", verts, faces)
    return assemble("Pole", [me], mat, coll, POLE_ANCHOR, smooth_angle=34.0)


# ── 2. FlagBall（顶球，包络 ±0.12）──────────────────────────────────────────
def build_ball(mat, coll):
    parts = []
    # 主球 r0.108（顶/底留 0.012 给珠/颈箍）
    parts.append(uv_sphere((0.0, 0.0, 0.0), 0.108, segs=24, rings=12))
    # 赤道凸带（外径 0.12：rmaj 0.112 + rmin 0.008）
    parts.append(torus_y((0.0, 0.0, 0.0), 0.112, 0.008, major_sides=24, minor_sides=6))
    # 顶端珠（顶 +0.120）
    parts.append(uv_sphere((0.0, 0.092, 0.0), 0.028, segs=12, rings=6))
    # 底颈箍（底 -0.120，r0.042；外翻小环）
    parts.append(lathe_y([
        (-0.120, 0.0), (-0.120, 0.036), (-0.112, 0.042),
        (-0.088, 0.040), (-0.082, 0.032), (-0.082, 0.0),
    ], 16))
    parts.append(torus_y((0.0, -0.094, 0.0), 0.044, 0.006, major_sides=20, minor_sides=6))
    # V5c：顶端吊环（顶珠根部小环）+ 底颈第二道箍
    parts.append(torus_y((0.0, 0.092, 0.0), 0.030, 0.008, major_sides=20, minor_sides=5))
    parts.append(torus_y((0.0, -0.075, 0.0), 0.050, 0.006, major_sides=20, minor_sides=5))

    verts, faces = merge_parts(parts)
    ax, ay, az = BALL_ANCHOR
    wverts = [(x + ax, y + ay, z + az) for (x, y, z) in verts]
    me = mesh_from_pydata("part_FlagBall", wverts, faces)
    return assemble("FlagBall", [me], mat, coll, BALL_ANCHOR, smooth_angle=42.0)


# ── 3. FlagRope（绞股旗绳，y ±5.45，径向 ≤0.02）───────────────────────────────
def build_rope(mat, coll):
    sides = 8
    segs = 96
    length = 10.9
    half = length * 0.5
    verts = []
    rows = []
    for iy in range(segs + 1):
        y = -half + length * iy / segs
        row = []
        for j in range(sides):
            th = 2.0 * math.pi * j / sides
            r = 0.0165 + 0.0035 * math.sin(2.0 * th + 2.0 * math.pi * y / 0.36 + 0.8)
            r = max(0.0125, min(0.0200, r))
            row.append(len(verts))
            verts.append((r * math.cos(th), y, r * math.sin(th)))
        rows.append(row)
    faces = []
    for i in range(segs):
        a, b = rows[i], rows[i + 1]
        for j in range(sides):
            j2 = (j + 1) % sides
            faces.append((a[j], a[j2], b[j2], b[j]))
    # 两端封口
    c0 = len(verts)
    verts.append((0.0, -half, 0.0))
    c1 = len(verts)
    verts.append((0.0, half, 0.0))
    for j in range(sides):
        j2 = (j + 1) % sides
        faces.append((c0, rows[0][j2], rows[0][j]))
        faces.append((c1, rows[-1][j], rows[-1][j2]))
    ax, ay, az = ROPE_ANCHOR
    wverts = [(x + ax, y + ay, z + az) for (x, y, z) in verts]
    me = mesh_from_pydata("part_FlagRope", wverts, faces)
    return assemble("FlagRope", [me], mat, coll, ROPE_ANCHOR, smooth_angle=48.0)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("flagpole_real_s62")
    scene.collection.children.link(coll)

    mat = make_material("FlagPole", (0.75, 0.76, 0.78), rough=0.5, metallic=0.5)

    build_pole(mat, coll)
    build_ball(mat, coll)
    build_rope(mat, coll)

    total = 0
    for ob in sorted(coll.objects, key=lambda o: o.name):
        ob.data.calc_loop_triangles()
        tris = len(ob.data.loop_triangles)
        total += tris
        loc = ob.location
        xs = [v.co.x for v in ob.data.vertices]
        ys = [v.co.z for v in ob.data.vertices]
        zs = [-v.co.y for v in ob.data.vertices]
        print(f"S62_FLAG_TRIS {ob.name} {tris} "
              f"anchor=({loc.x:.4f},{loc.z:.4f},{-loc.y:.4f}) "
              f"local_aabb=({min(xs):.4f}..{max(xs):.4f}, {min(ys):.4f}..{max(ys):.4f}, "
              f"{min(zs):.4f}..{max(zs):.4f})")
    print(f"S62_FLAG_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S62_FLAGPOLE_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())