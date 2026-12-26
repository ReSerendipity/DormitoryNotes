"""S62 / B3d（2026-12-23）电池拾取件「Body_Mesh」Blender 真模套件。

产物：1 个 collection `battery_real_s62`（`--no-tex`，导出到
assets/art/models/site/battery_real_s62.glb）：
- 1 个 mesh `Body_Mesh`，锚点 (0, 0.2, 0)（= 旧 Battery_*_Body_Mesh 节点局部 Position），
  轴沿局部 X 横放（等价原 CylinderMesh RotationDegrees=(0,0,90)）。
  旧包络：高 0.4（x ±0.20）× 直径 0.24（y/z ±0.12）。新造型：带三道环槽的标签套筒 +
  两端金属箍/端盖 + 正极台阶与极柱 + 负极凹环与中心触点；包络严格 0.40×0.24×0.24，
  与旧横放圆柱等价，无碰撞（碰撞为 `Battery_*_Body` BoxShape3D 0.6³，不动）。
- 单材质槽（兜底色名 `BatteryMetal` = 旧共享 Solid 名/色），运行期 C# 以 GeometryKit
  共享实例覆盖（AUD-541）；0 贴图 / 0 碰撞。

坐标：Godot (x,y,z) → Blender (x,-z,y)（export_kit.py 再 +Y Up 转回）。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_battery_real_s62.py -- ^
        --out art/src/site/battery_real_s62.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" ^
        -b art/src/site/battery_real_s62.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/site ^
        --only battery_real_s62 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

BODY_ANCHOR = (0.0, 0.2, 0.0)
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


def make_material(name, rgb, rough=0.40, metallic=0.65):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


# ── 几何生成（Godot 坐标：X = 电池轴 / Y 上 / Z）────────────────────────────
def lathe_x(profile, sides=20):
    """绕 X 轴旋转：profile = [(x, r), ...]；r≈0 塌成单点。"""
    verts = []
    faces = []
    rings = []
    for (x, r) in profile:
        if r <= 1e-6:
            rings.append([len(verts)])
            verts.append((x, 0.0, 0.0))
        else:
            ring = []
            for j in range(sides):
                th = 2.0 * math.pi * j / sides
                ring.append(len(verts))
                verts.append((x, r * math.cos(th), r * math.sin(th)))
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


def merge_parts(parts):
    verts = []
    faces = []
    for (pv, pf) in parts:
        base = len(verts)
        verts.extend(pv)
        for f in pf:
            faces.append(tuple(base + i for i in f))
    return verts, faces


def build_body(mat, coll):
    parts = []

    # 1) 主钢筒：x -0.18..+0.18，r 0.112（被套筒/端盖包住，只露 ±0.105..0.135 段）
    parts.append(lathe_x([
        (-0.180, 0.0), (-0.180, 0.111), (-0.172, 0.112), (0.172, 0.112),
        (0.180, 0.111), (0.180, 0.0),
    ], 20))

    # 2) 标签套筒：x -0.105..+0.105，r 0.119，三道环槽（槽底 0.1155）
    sleeve = [
        (-0.105, 0.0), (-0.105, 0.112), (-0.098, 0.1185), (-0.090, 0.1190),
        (-0.058, 0.1190), (-0.057, 0.1155), (-0.043, 0.1155), (-0.042, 0.1190),
        (-0.008, 0.1190), (-0.007, 0.1155), (0.007, 0.1155), (0.008, 0.1190),
        (0.042, 0.1190), (0.043, 0.1155), (0.057, 0.1155), (0.058, 0.1190),
        (0.090, 0.1190), (0.098, 0.1185), (0.105, 0.112), (0.105, 0.0),
    ]
    parts.append(lathe_x(sleeve, 20))

    # 3) 两道金属箍（r 0.120，端部倒角）
    for (x0, x1) in ((-0.126, -0.108), (0.108, 0.126)):
        parts.append(lathe_x([
            (x0, 0.0), (x0, 0.116), (x0 + 0.004, 0.120),
            (x1 - 0.004, 0.120), (x1, 0.116), (x1, 0.0),
        ], 20))

    # 4) 正极端盖（+X）：外箍 r0.120 → 肩面 → 台阶 → 极柱（顶 x=+0.200）
    parts.append(lathe_x([
        (0.132, 0.0), (0.132, 0.112), (0.138, 0.118), (0.146, 0.120),
        (0.168, 0.120), (0.175, 0.113), (0.175, 0.072),
        (0.184, 0.068), (0.184, 0.040), (0.193, 0.034),
        (0.200, 0.030), (0.200, 0.0),
    ], 20))

    # 5) 负极端盖（-X）：外箍 r0.120 → 端面凹环（x=-0.196）→ 中心触点（x=-0.200）
    parts.append(lathe_x([
        (-0.200, 0.0), (-0.200, 0.045), (-0.196, 0.048),
        (-0.196, 0.075), (-0.200, 0.078), (-0.200, 0.108),
        (-0.193, 0.116), (-0.186, 0.120), (-0.146, 0.120),
        (-0.138, 0.118), (-0.132, 0.112), (-0.132, 0.0),
    ], 20))

    verts, faces = merge_parts(parts)
    ax, ay, az = BODY_ANCHOR
    wverts = [(x + ax, y + ay, z + az) for (x, y, z) in verts]
    me = mesh_from_pydata("part_Body_Mesh", wverts, faces)
    return assemble("Body_Mesh", [me], mat, coll, BODY_ANCHOR, smooth_angle=36.0)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("battery_real_s62")
    scene.collection.children.link(coll)

    mat = make_material("BatteryMetal", (0.70, 0.72, 0.75), rough=0.40, metallic=0.65)
    ob = build_body(mat, coll)

    ob.data.calc_loop_triangles()
    tris = len(ob.data.loop_triangles)
    loc = ob.location
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.z for v in ob.data.vertices]
    zs = [-v.co.y for v in ob.data.vertices]
    print(f"S62_BATTERY_TRIS {ob.name} {tris} "
          f"anchor=({loc.x:.4f},{loc.z:.4f},{-loc.y:.4f}) "
          f"local_aabb=({min(xs):.4f}..{max(xs):.4f}, {min(ys):.4f}..{max(ys):.4f}, "
          f"{min(zs):.4f}..{max(zs):.4f})")
    print(f"S62_BATTERY_TRIS_TOTAL {tris} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S62_BATTERY_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())