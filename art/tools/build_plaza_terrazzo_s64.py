"""S64 / B4b (2026-12-23) + V3b (2026-12-25) plaza terrazzo three-layer disc kit.

Product: one collection `plaza_terrazzo_s64`, exported (--no-tex) to
assets/art/models/site/plaza_terrazzo_s64.glb. Three meshes keep the original
semantic node names / local anchors (node origin = old CylinderMesh centre):

  PlazaApron          : diameter 20.4 (r+1.2), height 0.040, top +0.010
  PlazaRing           : diameter 19.0 (r+0.5), height 0.045, top +0.025
  PlazaTerrazzoInner  : diameter 16.8 (r-0.6), height 0.040, top +0.035

Old envelope (local, metres, node origin at cylinder centre) — V3b keeps it
exactly (AUD-611 tolerance 0.01；本生成器实测误差 < 1e-4):
  apron min(-10.20,-0.020,-10.20) size(20.40,0.040,20.40)
  ring  min( -9.50,-0.0225,-9.50) size(19.00,0.045,19.00)
  inner min( -8.40,-0.020,-8.40) size(16.80,0.040,16.80)

V3b 改造（仍全部并入旧盒、零新增节点/表面/材质槽/碰撞）：
  ① 扇贝（花瓣）轮廓：外缘半径按 16 瓣余弦波动，瓣尖落在坐标轴上，
     x/z 极值仍等于旧半径 R（AABB 不胀），打破「三个正圆片」剪影；
  ② 放射分格：盘面按 16 扇区交替浅浮雕（odd 扇区低 4.0mm），
     与扇贝同相，读作扇形拼花而不是同心色饼；
  ③ 同心收边：外缘 0.90R..1.0R 起拱带抬回顶面，配合既有同心缩缝
     （缝深由 1.5~1.8mm 加深到 3.5~4.0mm，仍在半高内）；
  ④ 中心罗盘花：内盘 r<0.16R 区域抬回顶面成圆形 medallion（与外圈扇区分色）。

所有几何都在同一 mesh 对象内，单 surface / 单材质槽 / images=0；运行期
GeometryKit 共享材质覆盖不变。零碰撞、零交互。

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y)；导出 +Y Up。

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_plaza_terrazzo_s64.py -- \
        --out art/src/site/plaza_terrazzo_s64.blend
    blender.exe -b art/src/site/plaza_terrazzo_s64.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only plaza_terrazzo_s64 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

CHAMFER_H = 0.030
CHAMFER_V = 0.006
LOBE_N = 16          # 扇贝瓣数（可被 4 整除 → 瓣尖在坐标轴，AABB 极值不变）
SECTORS = 16         # 放射分格扇区数
BASE_Y = -0.0022     # 盘面基准下压
SECTOR_Y = -0.0040   # 奇数扇区浮雕高度

# name, R, half_h, n_theta, scallop_amp, grooves[(t_centre,t_halfwidth,depth)],
# rim_t0, hub_t, mat_name, rgb
DISCS = [
    ("PlazaApron", 10.20, 0.020, 160, 0.030,
     [(0.955, 0.018, 0.0040)], 0.90, 0.0, "PlazaApron", (0.62, 0.62, 0.60)),
    ("PlazaRing", 9.50, 0.0225, 128, 0.028,
     [(0.900, 0.020, 0.0040), (0.620, 0.020, 0.0035)], 0.86, 0.0,
     "PlazaRing", (0.55, 0.54, 0.51)),
    ("PlazaTerrazzoInner", 8.40, 0.020, 128, 0.026,
     [(0.700, 0.022, 0.0040), (0.420, 0.022, 0.0035)], 0.93, 0.16,
     "PlazaTerrazzo", (0.75, 0.74, 0.70)),
]


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def _b(x, y, z):
    """Godot local (x,y,z) -> Blender (x,-z,y)."""
    return (x, -z, y)


def scallop(theta: float, amp: float) -> float:
    """瓣尖 s=1（θ=k·2π/16，含坐标轴）→ 局部半径极值恒为 R。"""
    return 1.0 - amp + amp * math.cos(LOBE_N * theta)


def stations_for(hub_t: float, rim_t0: float,
                 grooves: list[tuple[float, float, float]]) -> list[float]:
    # 只保留特征边界（缝缘/收边起拱/中心 medallion）：面片在特征间是平面，
    # 中间站点只会白耗三角面。
    pts = {0.0, rim_t0, 1.0}
    if hub_t > 0.0:
        pts.add(hub_t)
    for (gc, hw, _d) in grooves:
        for t in (gc - hw, gc - hw * 0.55, gc + hw * 0.55, gc + hw):
            if 0.0 < t < 1.0:
                pts.add(t)
    out = sorted(pts)
    # 去掉过近站点，避免退化四边形
    kept = [out[0]]
    for t in out[1:]:
        if t - kept[-1] >= 0.008:
            kept.append(t)
    return kept


def height_at(t: float, theta: float, half_h: float, hub_t: float, rim_t0: float,
              grooves: list[tuple[float, float, float]]) -> float:
    y = half_h + BASE_Y
    if t >= rim_t0 or t <= hub_t:
        y = half_h
    for (gc, hw, depth) in grooves:
        if abs(t - gc) <= hw:
            y = half_h - depth
    if hub_t < t < rim_t0:
        sec = int((theta % (2.0 * math.pi)) / (2.0 * math.pi / SECTORS))
        if sec % 2 == 1:
            y = min(y, half_h + SECTOR_Y)
    return y


def build_disc(spec) -> tuple[str, list, list]:
    (name, radius, half_h, n, amp, grooves, rim_t0, hub_t, _mat, _rgb) = spec
    stations = stations_for(hub_t, rim_t0, grooves)
    verts: list[tuple[float, float, float]] = []
    faces: list[tuple[int, ...]] = []

    def ring_radius(t: float, theta: float) -> float:
        return t * (radius - CHAMFER_H) * scallop(theta, amp)

    # 中心顶点
    center_top = len(verts)
    verts.append((0.0, height_at(0.0, 0.0, half_h, hub_t, rim_t0, grooves), 0.0))
    rings: list[list[int]] = []
    for t in stations:
        if t <= 0.0:
            continue
        ring = []
        for j in range(n):
            th = 2.0 * math.pi * j / n
            r = ring_radius(t, th)
            ring.append(len(verts))
            verts.append((r * math.cos(th),
                          height_at(t, th, half_h, hub_t, rim_t0, grooves),
                          r * math.sin(th)))
        rings.append(ring)

    # 顶面（中心扇 + 环带）
    first = rings[0]
    for j in range(n):
        j2 = (j + 1) % n
        faces.append((center_top, first[j], first[j2]))
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        for j in range(n):
            j2 = (j + 1) % n
            faces.append((a[j], a[j2], b[j2], b[j]))

    # 外壁：顶缘倒角 → 垂直壁 → 底缘（半径用未倒角的 R·scallop，极值仍是 R）
    def wall_ring(y: float, rf: float) -> list[int]:
        out = []
        for j in range(n):
            th = 2.0 * math.pi * j / n
            r = rf * scallop(th, amp)
            out.append(len(verts))
            verts.append((r * math.cos(th), y, r * math.sin(th)))
        return out

    chamfer_ring = wall_ring(half_h - CHAMFER_V, radius)
    bottom_ring = wall_ring(-half_h, radius)
    top_ring = rings[-1]
    for j in range(n):
        j2 = (j + 1) % n
        faces.append((top_ring[j], top_ring[j2], chamfer_ring[j2], chamfer_ring[j]))
        faces.append((chamfer_ring[j], chamfer_ring[j2], bottom_ring[j2], bottom_ring[j]))
    center_bot = len(verts)
    verts.append((0.0, -half_h, 0.0))
    for j in range(n):
        j2 = (j + 1) % n
        faces.append((center_bot, bottom_ring[j2], bottom_ring[j]))
    return name, verts, faces


def mesh_from_pydata(name, verts_godot, faces):
    me = bpy.data.meshes.new(name)
    me.from_pydata([_b(*v) for v in verts_godot], [], faces)
    me.update()
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    return me


def assign_uv(me, radius: float, half_h: float):
    """Top/bottom caps: planar circle in 0..1（保持 GeometryKit.Textured 6x 平铺）；
    侧壁：柱面 u + 归一化高度 v。Blender up=+Z(=Godot +Y)，顶面按 n.z 判定。"""
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    inv = 1.0 / (2.0 * radius)
    for poly in me.polygons:
        n = poly.normal
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            if abs(n.z) > 0.5:
                u, v = 0.5 + gx * inv, 0.5 + gz * inv
            else:
                u = math.atan2(gz, gx) / (2.0 * math.pi) + 0.5
                v = (gy + half_h) / (2.0 * half_h)
            uv.data[li].uv = (u, v)


def make_material(name, rgb, rough=0.80, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("plaza_terrazzo_s64")
    scene.collection.children.link(coll)

    total = 0
    for spec in DISCS:
        (name, radius, half_h, _n, _amp, _g, _r, _h, mat_name, rgb) = spec
        _, verts, faces = build_disc(spec)
        me = mesh_from_pydata("part_" + name, verts, faces)
        assign_uv(me, radius, half_h)
        me.materials.append(make_material(mat_name, rgb))
        ob = bpy.data.objects.new(name, me)
        ob.location = (0.0, 0.0, 0.0)
        coll.objects.link(ob)
        ob.data.calc_loop_triangles()
        tris = len(ob.data.loop_triangles)
        total += tris
        xs = [v.co.x for v in ob.data.vertices]
        ys = [v.co.z for v in ob.data.vertices]
        zs = [-v.co.y for v in ob.data.vertices]
        print(f"S64_PLAZA_TRIS {ob.name} {tris} "
              f"local_aabb=({min(xs):.4f}..{max(xs):.4f}, {min(ys):.4f}..{max(ys):.4f}, "
              f"{min(zs):.4f}..{max(zs):.4f})")
    print(f"S64_PLAZA_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S64_PLAZA_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
