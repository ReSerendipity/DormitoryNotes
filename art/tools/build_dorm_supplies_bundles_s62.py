"""S62 / B3d（2026-12-23）领被褥摊位「被褥卷 + 麻绳箍」Blender 真模套件。

产物：1 个 collection `dorm_supplies_bundles_s62`（`--no-tex`，导出到
assets/art/models/dorm/dorm_supplies_bundles_s62.glb）：
- 根坐标系 = `Campus/SceneContent/DormSuppliesStation` 局部系（组在原点，与 world 同）；
  15 个 mesh 节点名/锚点/朝向完全沿用原代码几何：
  - `DormSupplies_Bundle_0..4`：5 个被褥卷，锚点 = 原 CylinderMesh 节点 (x, y, z)，
    卷轴沿局部 X（等价原 RotationDegrees=(0, yaw, 90) 的横放圆筒）。
    旧包络：半径 0.17、长 0.60（x ±0.30）。新造型：带布褶起伏的卷筒 + 端面内凹的
    多层卷层（三层同心退台）+ 收紧压痕 + 两端束口；径向最大 0.170、轴向严格 ±0.300。
  - `DormSupplies_Bundle_<b>_Rope_0/1`：每卷两道麻绳箍，锚点 = 原 TorusMesh 节点
    (bd.x + off*cos(yaw), bd.y, bd.z - off*sin(yaw))，off=±0.16，环轴沿卷轴；
    旧包络 inner 0.172 / outer 0.186；新造型：绞股麻绳环（环向绳股起伏 + 扭绞截面），
    Rmaj 0.179 ± 0.007 = 0.172..0.186 与旧包络一致。
- 每件单材质槽（兜底色名 `DormSuppliesCotton` / `DormSuppliesSheet` / `DormSuppliesRope`），
  运行期由 CampusSpike 用 GeometryKit 共享实例（AUD-541）逐件覆盖；0 贴图 / 0 碰撞。

坐标：Godot (x,y,z) → Blender (x,-z,y)（export_kit.py 再 +Y Up 转回）。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_dorm_supplies_bundles_s62.py -- ^
        --out art/src/dorm/dorm_supplies_bundles_s62.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" ^
        -b art/src/dorm/dorm_supplies_bundles_s62.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/dorm ^
        --only dorm_supplies_bundles_s62 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

# 与 CampusSpike.BuildDormSuppliesStation 的 bundles[] 逐值一致：
# (index, x, y, z, yaw_deg, sheet)
BUNDLES = [
    (0, 20.55, 0.93, -75.70, 4.0, False),
    (1, 21.25, 0.93, -75.62, -3.0, True),
    (2, 22.05, 0.93, -75.68, 6.0, False),
    (3, 22.75, 0.93, -75.58, -5.0, True),
    (4, 20.90, 1.27, -75.65, 2.0, False),
]
ROPE_OFF = 0.16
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


def rot_yaw(x, y, z, yaw_deg):
    """绕 Godot +Y 旋转（与 Node3D RotationDegrees=(0,yaw,0) 同向）。"""
    rad = math.radians(yaw_deg)
    c, s = math.cos(rad), math.sin(rad)
    return (x * c + z * s, y, -x * s + z * c)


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


def make_material(name, rgb, rough=0.86, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


# ── 被褥卷（卷轴沿局部 X，半径 ≤0.170，长 ±0.300）──────────────────────────
def build_bundle_mesh(seed):
    """返回 (verts_godot, faces)：Godot 局部系（X=卷轴，Y=上，Z=侧）。"""
    sides = 24
    ph = seed * 1.13

    # 径向站：(x, 基础半径, 布褶起伏幅)。最大 0.168+0.002=0.170，沿轴两端收口。
    stations = [
        (-0.3000, 0.1450, 0.0000),
        (-0.2965, 0.1565, 0.0000),
        (-0.2880, 0.1635, 0.0008),
        (-0.2450, 0.1668, 0.0018),
        (-0.2050, 0.1682, 0.0020),
        (-0.1760, 0.1660, 0.0016),
        (-0.1600, 0.1595, 0.0006),   # 麻绳压痕
        (-0.1440, 0.1655, 0.0014),
        (-0.1050, 0.1680, 0.0020),
        (-0.0400, 0.1688, 0.0022),
        (0.0000, 0.1690, 0.0022),
        (0.0400, 0.1688, 0.0022),
        (0.1050, 0.1680, 0.0020),
        (0.1440, 0.1655, 0.0014),
        (0.1600, 0.1595, 0.0006),
        (0.1760, 0.1660, 0.0016),
        (0.2050, 0.1682, 0.0020),
        (0.2450, 0.1668, 0.0018),
        (0.2880, 0.1635, 0.0008),
        (0.2965, 0.1565, 0.0000),
        (0.3000, 0.1450, 0.0000),
    ]

    def radial(theta, base_r, amp, x, seed_phase):
        r = base_r + amp * math.cos(5.0 * theta + 0.7 * x + seed_phase) \
            + 0.0004 * math.cos(9.0 * theta - 1.9 * x + seed_phase * 0.5)
        return max(0.002, min(0.1700, r))

    verts = []
    outer_rings = []

    # 外表面站环
    for (x, br, amp) in stations:
        ring = []
        for j in range(sides):
            th = 2.0 * math.pi * j / sides
            r = radial(th, br, amp, x, ph)
            ring.append(len(verts))
            verts.append((x, r * math.cos(th), r * math.sin(th)))
        outer_rings.append(ring)

    def add_fixed_ring(x, rad):
        ring = []
        for j in range(sides):
            th = 2.0 * math.pi * j / sides
            ring.append(len(verts))
            verts.append((x, rad * math.cos(th), rad * math.sin(th)))
        return ring

    # +X 端面：从外沿向卷心三层退台（内凹，全部收在 x≤0.300 内）
    pos_chain = [outer_rings[-1]]
    for (x, rad) in [
        (0.3000, 0.1300), (0.2900, 0.1300),
        (0.2900, 0.1040), (0.2810, 0.1040),
        (0.2810, 0.0740), (0.2720, 0.0740),
        (0.2720, 0.0420), (0.2640, 0.0420),
    ]:
        pos_chain.append(add_fixed_ring(x, rad))
    center_pos = len(verts)
    verts.append((0.2640, 0.0, 0.0))
    pos_chain.append([center_pos])

    # -X 端面（镜像）
    neg_chain = [outer_rings[0]]
    for (x, rad) in [
        (-0.3000, 0.1300), (-0.2900, 0.1300),
        (-0.2900, 0.1040), (-0.2810, 0.1040),
        (-0.2810, 0.0740), (-0.2720, 0.0740),
        (-0.2720, 0.0420), (-0.2640, 0.0420),
    ]:
        neg_chain.append(add_fixed_ring(x, rad))
    center_neg = len(verts)
    verts.append((-0.2640, 0.0, 0.0))
    neg_chain.append([center_neg])

    def connect(chain, faces_out):
        for ri in range(len(chain) - 1):
            a, b = chain[ri], chain[ri + 1]
            if len(a) == sides and len(b) == sides:
                for j in range(sides):
                    j2 = (j + 1) % sides
                    faces_out.append((a[j], a[j2], b[j2], b[j]))
            elif len(a) == sides and len(b) == 1:
                for j in range(sides):
                    j2 = (j + 1) % sides
                    faces_out.append((a[j], a[j2], b[0]))
            elif len(a) == 1 and len(b) == sides:
                for j in range(sides):
                    j2 = (j + 1) % sides
                    faces_out.append((a[0], b[j], b[j2]))

    faces = []
    connect(outer_rings, faces)
    connect(pos_chain, faces)
    connect(neg_chain, faces)
    return verts, faces


def build_rope_mesh():
    """麻绳箍：环轴沿局部 X，Rmaj=0.179，管半径 0.007（外 0.186 / 内 0.172）。
    环向 36 段、截面 6 段；管径带绳股起伏 + 截面扭绞，读作绞股麻绳。"""
    major_sides = 36
    minor_sides = 6
    rmaj = 0.179
    verts = []
    grid = []
    for i in range(major_sides):
        phi = 2.0 * math.pi * i / major_sides
        tube_r = 0.0060 + 0.0010 * math.cos(16.0 * phi)
        twist = 2.2 * phi
        ring = []
        for j in range(minor_sides):
            psi = 2.0 * math.pi * j / minor_sides + twist
            rr = rmaj + tube_r * math.cos(psi)
            x = tube_r * math.sin(psi)
            y = rr * math.cos(phi)
            z = rr * math.sin(phi)
            ring.append(len(verts))
            verts.append((x, y, z))
        grid.append(ring)
    faces = []
    for i in range(major_sides):
        i2 = (i + 1) % major_sides
        for j in range(minor_sides):
            j2 = (j + 1) % minor_sides
            faces.append((grid[i][j], grid[i2][j], grid[i2][j2], grid[i][j2]))
    return verts, faces


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("dorm_supplies_bundles_s62")
    scene.collection.children.link(coll)

    # 单材质槽兜底色（运行期由 GeometryKit 共享实例覆盖）
    mat_cotton = make_material("DormSuppliesCotton", (0.82, 0.80, 0.72), rough=0.92)
    mat_sheet = make_material("DormSuppliesSheet", (0.74, 0.78, 0.80), rough=0.90)
    mat_rope = make_material("DormSuppliesRope", (0.42, 0.33, 0.22), rough=0.82)

    rope_verts, rope_faces = build_rope_mesh()

    total = 0
    for (idx, ax, ay, az, yaw, sheet) in BUNDLES:
        # 卷体：局部系 → yaw 旋转 → 平移锚点
        lv, lf = build_bundle_mesh(idx)
        wv = []
        for (x, y, z) in lv:
            rx, ry, rz = rot_yaw(x, y, z, yaw)
            wv.append((ax + rx, ay + ry, az + rz))
        me_body = mesh_from_pydata(f"part_DormSupplies_Bundle_{idx}", wv, lf)
        body = assemble(f"DormSupplies_Bundle_{idx}", [me_body],
                        mat_sheet if sheet else mat_cotton, coll,
                        (ax, ay, az), smooth_angle=42.0)
        body.data.calc_loop_triangles()
        tris_body = len(body.data.loop_triangles)
        total += tris_body

        # 麻绳箍 ×2（off = -0.16 / +0.16；锚点与旧代码公式逐值一致）
        rad = math.radians(yaw)
        for r in range(2):
            off = -ROPE_OFF if r == 0 else ROPE_OFF
            ox = ax + off * math.cos(rad)
            oz = az - off * math.sin(rad)
            rv = []
            for (x, y, z) in rope_verts:
                rx, ry, rz = rot_yaw(x, y, z, yaw)
                rv.append((ox + rx, ay + ry, oz + rz))
            me_rope = mesh_from_pydata(f"part_DormSupplies_Bundle_{idx}_Rope_{r}", rv, rope_faces)
            rope = assemble(f"DormSupplies_Bundle_{idx}_Rope_{r}", [me_rope], mat_rope, coll,
                            (ox, ay, oz), smooth_angle=55.0)
            rope.data.calc_loop_triangles()
            total += len(rope.data.loop_triangles)

    for ob in sorted(coll.objects, key=lambda o: o.name):
        ob.data.calc_loop_triangles()
        tris = len(ob.data.loop_triangles)
        loc = ob.location
        xs = [v.co.x for v in ob.data.vertices]
        ys = [v.co.z for v in ob.data.vertices]
        zs = [-v.co.y for v in ob.data.vertices]
        print(f"S62_BUNDLE_TRIS {ob.name} {tris} "
              f"anchor=({loc.x:.4f},{loc.z:.4f},{-loc.y:.4f}) "
              f"local_aabb=({min(xs):.4f}..{max(xs):.4f}, {min(ys):.4f}..{max(ys):.4f}, "
              f"{min(zs):.4f}..{max(zs):.4f})")
    print(f"S62_BUNDLE_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S62_BUNDLES_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())