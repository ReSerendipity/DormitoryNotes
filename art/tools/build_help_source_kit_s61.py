"""S61 / B3c（2026-12-23）取物点（HelpSource ×5）Blender 真模套件。

产物：1 个 collection `help_source_kit_s61`（`--no-tex`，导出到
assets/art/models/site/help_source_kit_s61.glb）：
- 根坐标系 = 原 `HelpSource_*`（`ErrandItemSource`）的局部系；节点原点保留原 3 个语义件
  的原局部锚点（Godot 局部坐标，1 unit = 1m），运行期逐件摘到同名的 `Post` StaticBody /
  `HelpSource_*` 根下，世界位置不变：
  - `PostMesh`：锚点 (0, 0.9, 0)，原 0.3×1.8×0.3 柱体（父 `Post` StaticBody 的碰撞盒不动）。
  - `Cab_Skirt`：锚点 (0, 0.5, 0)，原 0.55×1.0×0.55 木柜下裙板（无碰撞）。
  - `Cab_Cap`：锚点 (0, 1.85, 0)，原 0.6×0.08×0.6 顶台面板（无碰撞）。
- 造型：钢柱做倒角柱身 + 上下箍环 + 四面凸雕嵌板；木柜做踢脚台座/底压条/四角立柱/
  四面框架-退芯板-凸芯板（上下两段）+ 正面拉手与锁牌 + 顶部叠级檐口；台面板做圆角板身 +
  顶面围边浅槽 + 与柱顶衔接的方颈箍（1.79..1.825，桥接原 1.8 柱顶与 1.81 板底 1cm 缝）。
- 全部几何落在原 BoxMesh 包络内（仅 `Cab_Cap` 方颈箍向下延伸 2cm 接柱顶）；每件单材质槽，
  运行期 C# 以 GeometryKit 共享材质逐件覆盖（`HelpSource_<name>Frame` / `CabWood`）。

坐标：Godot (x,y,z) → Blender (x,-z,y)（export_kit.py 再 +Y Up 转回）。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_help_source_kit_s61.py -- ^
        --out art/src/site/help_source_kit_s61.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" ^
        -b art/src/site/help_source_kit_s61.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/site ^
        --only help_source_kit_s61 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

# 原 HelpSource 局部锚点（Godot 局部，与 CampusSpike.BuildOneHelpSource 对齐）
POST_ORIGIN = (0.0, 0.9, 0.0)
SKIRT_ORIGIN = (0.0, 0.5, 0.0)
CAP_ORIGIN = (0.0, 1.85, 0.0)

# 木柜贴图（CabWood Uv1Scale=(2,2,1)）：UV 以 0.55m 为一格，逼近旧 BoxMesh 面 0..1 观感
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
    """Godot 轴向包围盒 → mesh（倒角以世界米计）。"""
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
    """按 Godot 轴向盒投影 UV（相对对象原点，以 0.55m 为一格；木纹连续平铺）。"""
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
    # 顶点从 HelpSource 局部移到对象局部（锚点 = 原语义节点位置）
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


# ── 1. PostMesh：倒角钢柱 + 箍环 + 四面凸雕嵌板（0.3×1.8×0.3）────────────────
def build_post(mat, coll):
    parts = []
    # 柱身：0.24 方柱，通高 0.02..1.80（倒角 12mm）
    parts.append(box_mesh_bounds(-0.12, 0.12, 0.02, 1.80, -0.12, 0.12,
                                 bevel=0.012, segs=2))
    # 柱脚底座：0.30 方，0..0.10（藏于木柜内，保证低视角不穿帮）
    parts.append(box_mesh_bounds(-0.15, 0.15, 0.00, 0.10, -0.15, 0.15,
                                 bevel=0.010, segs=2))
    # 柜顶箍环：1.00..1.06（盖住木柜顶口与柱身接缝）
    parts.append(box_mesh_bounds(-0.15, 0.15, 1.00, 1.06, -0.15, 0.15,
                                 bevel=0.008, segs=2))
    # 中段箍环 1.38..1.43
    parts.append(box_mesh_bounds(-0.15, 0.15, 1.38, 1.43, -0.15, 0.15,
                                 bevel=0.006, segs=1))
    # 上段箍环 1.66..1.71
    parts.append(box_mesh_bounds(-0.15, 0.15, 1.66, 1.71, -0.15, 0.15,
                                 bevel=0.006, segs=1))
    # 柱头承托 1.72..1.80（0.28 方，托住 Cab_Cap 方颈箍）
    parts.append(box_mesh_bounds(-0.14, 0.14, 1.72, 1.80, -0.14, 0.14,
                                 bevel=0.008, segs=2))
    # 四面凸雕嵌板：上下两段（y 1.10..1.35 / 1.47..1.62），凸出柱面 11mm（≤0.15 包络）
    for y0, y1 in ((1.10, 1.35), (1.47, 1.62)):
        for s in (1, -1):
            z0, z1 = (0.118, 0.131) if s > 0 else (-0.131, -0.118)
            parts.append(box_mesh_bounds(-0.060, 0.060, y0, y1, z0, z1,
                                         bevel=0.004, segs=1))
            x0, x1 = (0.118, 0.131) if s > 0 else (-0.131, -0.118)
            parts.append(box_mesh_bounds(x0, x1, y0, y1, -0.060, 0.060,
                                         bevel=0.004, segs=1))
    return assemble("PostMesh", parts, mat, coll, POST_ORIGIN)


# ── 2. Cab_Skirt：框架-退芯板-凸芯板木柜（0.55×1.0×0.55）────────────────────
def build_skirt(mat, coll):
    parts = []

    # 踢脚台座 + 底压条（y 0..0.115，内收 2.5cm 形成踢脚阴影）
    parts.append(box_mesh_bounds(-0.250, 0.250, 0.000, 0.085, -0.250, 0.250,
                                 bevel=0.010, segs=2))
    parts.append(box_mesh_bounds(-0.262, 0.262, 0.085, 0.115, -0.262, 0.262,
                                 bevel=0.006, segs=1))

    # 四角立柱（0.075 方，外面到 ±0.275）
    for sx in (1, -1):
        for sz in (1, -1):
            x0, x1 = (0.200, 0.275) if sx > 0 else (-0.275, -0.200)
            z0, z1 = (0.200, 0.275) if sz > 0 else (-0.275, -0.200)
            parts.append(box_mesh_bounds(x0, x1, 0.115, 0.905, z0, z1,
                                         bevel=0.006, segs=1))

    # 四面框架横档（下/中/上）+ 退芯板 + 凸芯板（上下两段）
    rail_ranges = ((0.115, 0.185), (0.575, 0.625), (0.835, 0.905))
    panel_ranges = ((0.185, 0.575), (0.625, 0.835))
    for s in (1, -1):
        # ±Z 面（x -0.20..0.20）
        for y0, y1 in rail_ranges:
            z0, z1 = (0.242, 0.275) if s > 0 else (-0.275, -0.242)
            parts.append(box_mesh_bounds(-0.200, 0.200, y0, y1, z0, z1,
                                         bevel=0.005, segs=1))
        for y0, y1 in panel_ranges:
            z0, z1 = (0.244, 0.258) if s > 0 else (-0.258, -0.244)
            parts.append(box_mesh_bounds(-0.200, 0.200, y0, y1, z0, z1,
                                         bevel=0.002, segs=1))
            zf0, zf1 = (0.258, 0.268) if s > 0 else (-0.268, -0.258)
            parts.append(box_mesh_bounds(-0.145, 0.145, y0 + 0.040, y1 - 0.040,
                                         zf0, zf1, bevel=0.006, segs=2))
        # ±X 面（z -0.20..0.20）
        for y0, y1 in rail_ranges:
            x0, x1 = (0.242, 0.275) if s > 0 else (-0.275, -0.242)
            parts.append(box_mesh_bounds(x0, x1, y0, y1, -0.200, 0.200,
                                         bevel=0.005, segs=1))
        for y0, y1 in panel_ranges:
            x0, x1 = (0.244, 0.258) if s > 0 else (-0.258, -0.244)
            parts.append(box_mesh_bounds(x0, x1, y0, y1, -0.200, 0.200,
                                         bevel=0.002, segs=1))
            xf0, xf1 = (0.258, 0.268) if s > 0 else (-0.268, -0.258)
            parts.append(box_mesh_bounds(xf0, xf1, y0 + 0.040, y1 - 0.040,
                                         -0.145, 0.145, bevel=0.006, segs=2))

    # 正面（+Z）五金：拉手横杆 + 锁牌（贴在退芯板上、凸出 ≤ 原 0.275 外皮 6mm）
    parts.append(box_mesh_bounds(-0.060, 0.060, 0.505, 0.528, 0.266, 0.274,
                                 bevel=0.004, segs=1))
    parts.append(box_mesh_bounds(-0.015, 0.015, 0.440, 0.492, 0.266, 0.273,
                                 bevel=0.003, segs=1))

    # 顶部叠级檐口：下带内收 + 上唇外挑到 0.55，顶面 y=1.0
    parts.append(box_mesh_bounds(-0.262, 0.262, 0.905, 0.945, -0.262, 0.262,
                                 bevel=0.006, segs=1))
    parts.append(box_mesh_bounds(-0.275, 0.275, 0.945, 1.000, -0.275, 0.275,
                                 bevel=0.008, segs=2))
    return assemble("Cab_Skirt", parts, mat, coll, SKIRT_ORIGIN)


# ── 3. Cab_Cap：圆角台面板 + 顶面围边 + 接柱方颈箍（0.6×0.08×0.6）─────────────
def build_cap(mat, coll):
    parts = []
    # 方颈箍：1.79..1.825（向下 2cm 桥接原 1.8 柱顶与 1.81 台面底缝）
    parts.append(box_mesh_bounds(-0.170, 0.170, 1.790, 1.825, -0.170, 0.170,
                                 bevel=0.006, segs=1))
    # 台面下托板（内收 15mm）
    parts.append(box_mesh_bounds(-0.285, 0.285, 1.825, 1.848, -0.285, 0.285,
                                 bevel=0.008, segs=1))
    # 主板：0.6×0.6，顶面 1.884（倒角 12mm）
    parts.append(box_mesh_bounds(-0.300, 0.300, 1.848, 1.884, -0.300, 0.300,
                                 bevel=0.012, segs=2))
    # 顶面围边压条（四边，高 6mm 到 1.890，中间留浅槽）
    for sz in (1, -1):
        z0, z1 = (0.258, 0.300) if sz > 0 else (-0.300, -0.258)
        parts.append(box_mesh_bounds(-0.300, 0.300, 1.884, 1.890, z0, z1,
                                     bevel=0.003, segs=1))
    for sx in (1, -1):
        x0, x1 = (0.258, 0.300) if sx > 0 else (-0.300, -0.258)
        parts.append(box_mesh_bounds(x0, x1, 1.884, 1.890, -0.258, 0.258,
                                     bevel=0.003, segs=1))
    return assemble("Cab_Cap", parts, mat, coll, CAP_ORIGIN)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("help_source_kit_s61")
    scene.collection.children.link(coll)

    # 单材质槽：与运行期 GeometryKit 共享材质同名/同色，仅作 GLB 兜底色
    mat_post = make_material("HelpPostFrame", (0.50, 0.52, 0.55), rough=0.55, metallic=0.35)
    mat_cab = make_material("CabWood", (0.42, 0.31, 0.20), rough=0.80)

    build_post(mat_post, coll)
    build_skirt(mat_cab, coll)
    build_cap(mat_cab, coll)

    total = 0
    for ob in sorted(coll.objects, key=lambda o: o.name):
        ob.data.calc_loop_triangles()
        tris = len(ob.data.loop_triangles)
        total += tris
        loc = ob.location
        xs = [v.co.x for v in ob.data.vertices]
        ys = [v.co.z for v in ob.data.vertices]       # Godot y
        zs = [-v.co.y for v in ob.data.vertices]      # Godot z
        print(f"S61_HELP_TRIS {ob.name} {tris} "
              f"anchor=({loc.x:.4f},{loc.z:.4f},{-loc.y:.4f}) "
              f"aabb=({min(xs):.4f}..{max(xs):.4f}, {min(ys):.4f}..{max(ys):.4f}, "
              f"{min(zs):.4f}..{max(zs):.4f})")
    print(f"S61_HELP_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S61_HELP_SOURCE_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())