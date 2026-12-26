"""S61 / B3c（2026-12-23）活动点立柱（Rec_* ×4）Blender 真模套件。

产物：1 个 collection `rec_spot_post_s61`（`--no-tex`，导出到
assets/art/models/site/rec_spot_post_s61.glb）：
- 根坐标系 = 原 `Rec_*`（`RecreationSpot`）的局部系；节点原点保留原 0.3×2.0×0.3 立柱
  语义锚点 (0, 1, 0)（即 `SpotPost` StaticBody3D 的位置），运行期两件都摘到 `SpotPost`
  下（局部 0），世界位置不变：
  - `PostMesh`：原 0.3×2.0×0.3 立柱视觉（碰撞由 `SpotPost` + `PostShape` BoxShape 承担，
    不改尺寸/位置）。造型：倒角方木柱身（0.25）+ 底座箍/中箍/上箍（0.30）+ 柱头承托 +
    顶冠叠级 + 四坡攒尖柱帽 + 四面上下两段凸雕嵌板；全部落在原 0.3×2.0×0.3 包络内。
  - `SpotPost_Foot`（附加真模石墩，非旧 BoxMesh）：原立柱没有落地底座，这里补 0.36 见方
    的混凝土柱礅（y 0..0.145，两段倒角），包住柱脚；无碰撞、不改交互射线命中体
    `SpotPost`（0.3×2.0×0.3 仍由 AUD-216 / P1a 5944 锁定）。
- 多 mesh（2 件）套件，运行期 C# 以 GeometryKit 共享材质逐件覆盖：
  `RecSpotPost`（PostMesh，沿用旧共享材质）与 `RecSpotPostFoot`（SpotPost_Foot，新共享）。

坐标：Godot (x,y,z) → Blender (x,-z,y)（export_kit.py 再 +Y Up 转回）。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_rec_spot_post_s61.py -- ^
        --out art/src/site/rec_spot_post_s61.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" ^
        -b art/src/site/rec_spot_post_s61.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/site ^
        --only rec_spot_post_s61 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

# 原 SpotPost 语义锚点（Godot 局部 = RecreationSpot 局部 (0,1,0)）
POST_ANCHOR = (0.0, 1.0, 0.0)

# 木纹 UV：与 HelpSource 木柜同口径（0.55m 一格；RecSpotPost 为纯色材质，UV 只作兜底）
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


def mesh_from_bm(bm, name="tmp"):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    return me


def bevel_bm(bm, width, segs=1):
    if width <= 0.0004:
        return
    bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges), offset=width,
                    offset_type='OFFSET', segments=segs, profile=0.5,
                    affect='EDGES', clamp_overlap=True)


def box_mesh_bounds(x0, x1, y0, y1, z0, z1, bevel=0.0, segs=1):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        c = v.co
        gx = x0 + (c.x + 0.5) * (x1 - x0)
        gy = y0 + (c.y + 0.5) * (y1 - y0)
        gz = z0 + (c.z + 0.5) * (z1 - z0)
        v.co = bvec(gx, gy, gz)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def frustum_y_mesh(x0b, x1b, z0b, z1b, x0t, x1t, z0t, z1t, y0, y1,
                   bevel=0.0, segs=1):
    """Godot 轴向方台（下底矩形→上顶矩形，沿 Y 收分）。"""
    bm = bmesh.new()
    b = [(x0b, z0b), (x1b, z0b), (x1b, z1b), (x0b, z1b)]
    t = [(x0t, z0t), (x1t, z0t), (x1t, z1t), (x0t, z1t)]
    bv = [bm.verts.new(bvec(x, y0, z)) for x, z in b]
    tv = [bm.verts.new(bvec(x, y1, z)) for x, z in t]
    bm.faces.new(list(reversed(bv)))
    bm.faces.new(tv)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((bv[i], bv[j], tv[j], tv[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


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


def assemble(name, mesh_list, mat, coll, origin, do_smooth=True):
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
        smooth_shade(out, 38.0)
    ob_bl = bvec(*origin)
    for v in out.vertices:
        v.co -= ob_bl
    assign_box_uv_meters(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    ob.location = ob_bl
    coll.objects.link(ob)
    return ob


def make_material(name, rgb, rough=0.82, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


# ── 1. PostMesh：倒角木柱 + 箍环 + 叠级柱帽 + 四面凸雕嵌板（0.3×2.0×0.3）──────
def build_post(mat, coll):
    parts = []
    # 柱身：0.25 方柱，y 0.10..1.88（倒角 12mm）
    parts.append(box_mesh_bounds(-0.125, 0.125, 0.10, 1.88, -0.125, 0.125,
                                 bevel=0.012, segs=2))
    # 柱脚箍环 0.12..0.22（0.30 方，压住石礅顶面）
    parts.append(box_mesh_bounds(-0.15, 0.15, 0.12, 0.22, -0.15, 0.15,
                                 bevel=0.010, segs=2))
    # 中箍 0.72..0.76
    parts.append(box_mesh_bounds(-0.15, 0.15, 0.72, 0.76, -0.15, 0.15,
                                 bevel=0.006, segs=1))
    # 上箍 1.36..1.40
    parts.append(box_mesh_bounds(-0.15, 0.15, 1.36, 1.40, -0.15, 0.15,
                                 bevel=0.006, segs=1))
    # 柱头承托 1.80..1.86 + 顶冠 1.86..1.94（0.30 方，叠级）
    parts.append(box_mesh_bounds(-0.15, 0.15, 1.80, 1.86, -0.15, 0.15,
                                 bevel=0.008, segs=2))
    parts.append(box_mesh_bounds(-0.15, 0.15, 1.86, 1.94, -0.15, 0.15,
                                 bevel=0.010, segs=2))
    parts.append(box_mesh_bounds(-0.13, 0.13, 1.94, 1.96, -0.13, 0.13,
                                 bevel=0.006, segs=1))
    # 四坡攒尖柱帽（1.96..2.00，底 0.26 → 顶 0.11）
    parts.append(frustum_y_mesh(-0.13, 0.13, -0.13, 0.13,
                                -0.055, 0.055, -0.055, 0.055,
                                1.96, 2.00, bevel=0.004, segs=1))
    # 四面凸雕嵌板：上下两段（y 0.30..0.68 / 0.80..1.32），凸出柱面 11mm（≤0.15 包络）
    for y0, y1 in ((0.30, 0.68), (0.80, 1.32)):
        for s in (1, -1):
            z0, z1 = (0.123, 0.136) if s > 0 else (-0.136, -0.123)
            parts.append(box_mesh_bounds(-0.065, 0.065, y0, y1, z0, z1,
                                         bevel=0.004, segs=1))
            x0, x1 = (0.123, 0.136) if s > 0 else (-0.136, -0.123)
            parts.append(box_mesh_bounds(x0, x1, y0, y1, -0.065, 0.065,
                                         bevel=0.004, segs=1))
    return assemble("PostMesh", parts, mat, coll, POST_ANCHOR)


# ── 2. SpotPost_Foot：混凝土柱礅（0.36×0.145×0.36，两段倒角）──────────────────
def build_foot(mat, coll):
    parts = []
    # 下座 0.36 方，y 0..0.10
    parts.append(box_mesh_bounds(-0.18, 0.18, 0.00, 0.10, -0.18, 0.18,
                                 bevel=0.012, segs=2))
    # 上收台 0.32 方，y 0.10..0.145
    parts.append(box_mesh_bounds(-0.16, 0.16, 0.10, 0.145, -0.16, 0.16,
                                 bevel=0.010, segs=2))
    return assemble("SpotPost_Foot", parts, mat, coll, POST_ANCHOR)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("rec_spot_post_s61")
    scene.collection.children.link(coll)

    # 单材质槽（每件 1 槽）：与运行期 GeometryKit 共享材质同名/同色，仅作 GLB 兜底色
    mat_post = make_material("RecSpotPost", (0.32, 0.28, 0.22), rough=0.84)
    mat_foot = make_material("RecSpotPostFoot", (0.40, 0.39, 0.36), rough=0.90)

    build_post(mat_post, coll)
    build_foot(mat_foot, coll)

    total = 0
    for ob in sorted(coll.objects, key=lambda o: o.name):
        ob.data.calc_loop_triangles()
        tris = len(ob.data.loop_triangles)
        total += tris
        loc = ob.location
        xs = [v.co.x for v in ob.data.vertices]
        ys = [v.co.z for v in ob.data.vertices]       # Godot y
        zs = [-v.co.y for v in ob.data.vertices]      # Godot z
        print(f"S61_REC_TRIS {ob.name} {tris} "
              f"anchor=({loc.x:.4f},{loc.z:.4f},{-loc.y:.4f}) "
              f"aabb=({min(xs):.4f}..{max(xs):.4f}, {min(ys):.4f}..{max(ys):.4f}, "
              f"{min(zs):.4f}..{max(zs):.4f})")
    print(f"S61_REC_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S61_REC_SPOT_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())