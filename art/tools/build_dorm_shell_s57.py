"""S57 / B1（2026-12-22）宿舍垂直切片：外壳 + 2F 楼板/踏步 + 1F 地板 Blender 真模。

把仍由代码几何生成的宿舍件迁成 Blender 真模 GLB（--no-tex，运行期按名覆写共享材质）：

A. dorm_shell_real_s57（2 mesh，world / 节点 translation）：
   - DormitoryBuilding：20×12×12 外墙（墙厚 0.3）+ 正面 1.2×2.4 门洞（x∈[15.4,16.6]、y∈[0,2.4]，
     中心 x=16）+ 顶板（y∈[11.7,12]）+ 门厅隔墙（z∈[-82.5,-82.2]，1F 门洞 x∈[7.4,8.6]×y<2.4，
     2F 以上开口 x∈[20.3,25.8]）。局部 mesh AABB 精确 20×12×12（原点在 campus，顶点即世界坐标，
     AUD-731 用 GetAabb()+GlobalPosition 算湖岸净空）。
   - DormitoryBuilding_RoofTrim：21.6×0.6×13.6 屋面板（体块 21.52 + 檐口线 21.6 + 顶面台 21.6，
     y∈[-0.3,0.3]）；节点 translation (16,12.3,-85)，板顶世界 y=12.6 与 facade_parapets 底齐平。

B. dorm_floor_stairs_real_s57（17 mesh，局部坐标以旧盒中心为原点，节点 translation=旧盒心）：
   - Dorm2F_Slab_N/S/W/E：19.4×0.2×6.7 / 19.4×0.2×3.3 / 3.3×0.2×1.4 / 13.02×0.2×1.4；
     板体倒角 + 周边收边压条 + 内嵌 2m 分格板缝（AABB 精确等于旧盒尺寸，AUD-282/284/286）。
   - Step_1..11：实心踏步体 + 悬挑圆鼻踏板 + 防滑条（run 0.28 / 宽 1.2，AABB 精确 0.28×h×1.2）。
   - Dorm1F_Floor 19.4×0.1×11.4 @ (16,-0.04,-85)、Teach1F_Floor 23.4×0.1×11.4 @ (-14,-0.04,-60)：
     0.1m 薄板 + 收边边框 + 2m 分格拼缝。

UV：楼板/踏步/1F 地板按世界尺度 2m 一铺（与水磨石 T_Terrazzo MetresPerTile=2 一致；顶面相位
对齐旧 BoxMesh + Uv1Scale 的 (world-min)/2，运行期材质 Uv1Scale=1）。外壳/屋面板走通用盒投影。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_dorm_shell_s57.py -- --out art/src/dorm/dorm_shell_real_s57.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b art/src/dorm/dorm_shell_real_s57.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/dorm --only dorm_shell_real_s57,dorm_floor_stairs_real_s57 --no-tex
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


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.88
    return mat


def box_mesh(size, center=(0.0, 0.0, 0.0), bevel=0.0, segs=2):
    """Godot 局部坐标盒体：局部 (lx, ly, lz) → Blender (lx, -lz, ly)。"""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    cx, cy, cz = center
    for v in bm.verts:
        c = v.co
        lx = c.x * sx + cx
        ly = c.y * sy + cy
        lz = c.z * sz + cz
        v.co = Vector((lx, -lz, ly))
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges), offset=bevel,
                        offset_type='OFFSET', segments=segs, profile=0.5,
                        affect='EDGES', clamp_overlap=True)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("tmp")
    bm.to_mesh(me)
    bm.free()
    return me


def make_world_uv(tile=2.0):
    """通用盒投影 UV（局部 Godot x/y/z 米/tile；外壳/屋面板/踏步用，材质不采样或纯色）。"""
    def fn(mesh):
        layer = mesh.uv_layers.new(name="UVMap")
        for poly in mesh.polygons:
            n = poly.normal
            nx, ny_up, nz = abs(n.x), abs(n.z), abs(n.y)
            for li in poly.loop_indices:
                co = mesh.vertices[mesh.loops[li].vertex_index].co
                gx, gy, gz = co.x, co.z, -co.y
                if ny_up >= nx and ny_up >= nz:
                    a, b = gx, gz
                elif nx >= ny_up and nx >= nz:
                    a, b = gz, gy
                else:
                    a, b = gx, gy
                layer.data[li].uv = (a / tile, b / tile)
    return fn


def make_floor_uv(center, size, tile=2.0):
    """水磨石地板世界尺度 UV：顶面相位对齐旧 BoxMesh + Uv1Scale 的 (world-min)/2。"""
    cx, cy, cz = center
    sx, sy, sz = size
    ox, oy, oz = cx - sx / 2.0, cy - sy / 2.0, cz - sz / 2.0

    def fn(mesh):
        layer = mesh.uv_layers.new(name="UVMap")
        for poly in mesh.polygons:
            n = poly.normal
            nx, ny_up, nz = abs(n.x), abs(n.z), abs(n.y)
            for li in poly.loop_indices:
                co = mesh.vertices[mesh.loops[li].vertex_index].co
                gx, gy, gz = cx + co.x, cy + co.z, cz - co.y
                if ny_up >= nx and ny_up >= nz:       # 水平面（Godot ±Y）
                    u, v = (gx - ox) / tile, (gz - oz) / tile
                elif nx >= ny_up and nx >= nz:        # 朝 ±X 立面
                    u, v = (gz - oz) / tile, (gy - oy) / tile
                else:                                 # 朝 ±Z 立面
                    u, v = (gx - ox) / tile, (gy - oy) / tile
                layer.data[li].uv = (u, v)
    return fn


def assemble(name, meshes, mat, coll, loc_godot, uv_fn):
    bm = bmesh.new()
    for me in meshes:
        bm.from_mesh(me)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for me in meshes:
        bpy.data.meshes.remove(me)
    # 锐边阈值平滑（38°）：大面硬法线、倒角/圆鼻窄带平滑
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
    uv_fn(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    ob.location = (loc_godot[0], -loc_godot[2], loc_godot[1])
    coll.objects.link(ob)
    return ob


def new_collection(scene, name):
    coll = bpy.data.collections.new(name)
    scene.collection.children.link(coll)
    return coll


# ══════════════════════ A. dorm_shell_real_s57（2 mesh）══════════════════════
def build_shell(scene, mat):
    coll = new_collection(scene, "dorm_shell_real_s57")

    # ── A1. DormitoryBuilding：20×12×12 墙壳（顶点=世界坐标，节点在原点）──
    parts = []
    # 东西山墙（x∈[6,6.3] / [25.7,26]，z 通长 -91..-79）
    parts.append(box_mesh((0.3, 12.0, 12.0), (6.15, 6.0, -85.0)))
    parts.append(box_mesh((0.3, 12.0, 12.0), (25.85, 6.0, -85.0)))
    # 南立面（z∈[-79.3,-79]，x∈[6.3,25.7]）：门洞 x∈[15.4,16.6]、y∈[0,2.4]（中心 x=16）
    parts.append(box_mesh((9.1, 12.0, 0.3), (10.85, 6.0, -79.15)))     # 左段 x 6.3..15.4
    parts.append(box_mesh((9.1, 12.0, 0.3), (21.15, 6.0, -79.15)))     # 右段 x 16.6..25.7
    parts.append(box_mesh((1.2, 9.6, 0.3), (16.0, 7.2, -79.15)))       # 门楣 y 2.4..12
    # 北墙（z∈[-91,-90.7]）
    parts.append(box_mesh((19.4, 12.0, 0.3), (16.0, 6.0, -90.85)))
    # 顶板（y∈[11.7,12]，四边各咬入墙体 0.1 避免共面接触）
    parts.append(box_mesh((19.6, 0.3, 11.6), (16.0, 11.85, -85.0)))
    # 门厅隔墙 z∈[-82.5,-82.2]（hallDepth=3.2 + wall=0.3；东西两端各咬入山墙 0.1）
    parts.append(box_mesh((1.2, 2.4, 0.3), (6.8, 1.2, -82.35)))        # 1F 左垛 x 6.2..7.4
    parts.append(box_mesh((17.2, 2.4, 0.3), (17.2, 1.2, -82.35)))      # 1F 右垛 x 8.6..25.8
    parts.append(box_mesh((19.6, 0.6, 0.3), (16.0, 2.7, -82.35)))      # 1F 门楣 y 2.4..3.0
    # 2F 以上左段 x 6.2..20.35（上层开口 x∈[20.3,25.8]；东端咬入水房 WA 墙 20.30..20.40 5cm 收口；
    # 顶到 11.75 咬入顶板 11.7..12 5cm）
    parts.append(box_mesh((14.15, 8.75, 0.3), (13.275, 7.375, -82.35)))
    assemble("DormitoryBuilding", parts, mat, coll, (0.0, 0.0, 0.0), make_world_uv(2.0))

    # ── A2. DormitoryBuilding_RoofTrim：21.6×0.6×13.6 屋面板（节点 translation 12.3）──
    roof_parts = [
        box_mesh((21.52, 0.44, 13.52), (0.0, -0.08, 0.0), bevel=0.010, segs=2),   # 板体 y -0.30..0.14
        box_mesh((21.6, 0.14, 13.6), (0.0, 0.13, 0.0), bevel=0.010, segs=2),      # 檐口线 y 0.06..0.20
        box_mesh((21.6, 0.10, 13.6), (0.0, 0.25, 0.0), bevel=0.008, segs=2),      # 顶面台 y 0.20..0.30
    ]
    assemble("DormitoryBuilding_RoofTrim", roof_parts, mat, coll, (16.0, 12.3, -85.0),
             make_world_uv(2.0))


# ══════════════════════ B. dorm_floor_stairs_real_s57（17 mesh）══════════════════════
def slab_parts(sx, sy, sz, top_h, border_w, gap, gap_depth,
               body_bevel, border_bevel, panel_bevel, margin=0.004):
    """楼板：倒角板体 + 周边收边压条（顶=+sy/2）+ 内嵌 2m 分格板面（顶低 gap_depth）。"""
    parts = []
    body_h = sy - top_h
    body_cy = -sy / 2.0 + body_h / 2.0
    parts.append(box_mesh((sx, body_h, sz), (0.0, body_cy, 0.0), bevel=body_bevel, segs=2))
    y_top = sy / 2.0
    bcy = y_top - top_h / 2.0
    # 周边收边压条（前后通长，左右夹在中间，不重叠）
    parts.append(box_mesh((sx, top_h, border_w), (0.0, bcy, -sz / 2.0 + border_w / 2.0),
                          bevel=border_bevel, segs=2))
    parts.append(box_mesh((sx, top_h, border_w), (0.0, bcy, sz / 2.0 - border_w / 2.0),
                          bevel=border_bevel, segs=2))
    parts.append(box_mesh((border_w, top_h, sz - 2.0 * border_w),
                          (-sx / 2.0 + border_w / 2.0, bcy, 0.0), bevel=border_bevel, segs=2))
    parts.append(box_mesh((border_w, top_h, sz - 2.0 * border_w),
                          (sx / 2.0 - border_w / 2.0, bcy, 0.0), bevel=border_bevel, segs=2))
    # 内嵌分格板面（约 2m 一格，缝宽 gap，缝底露出板体顶面）
    ix = sx - 2.0 * border_w - 2.0 * margin
    iz = sz - 2.0 * border_w - 2.0 * margin
    nx = max(1, int(round(ix / 2.0)))
    nz = max(1, int(round(iz / 2.0)))
    px = (ix - (nx - 1) * gap) / nx
    pz = (iz - (nz - 1) * gap) / nz
    ph = top_h - gap_depth
    pcy = y_top - top_h + ph / 2.0
    for xi in range(nx):
        x0 = -ix / 2.0 + xi * (px + gap) + px / 2.0
        for zi in range(nz):
            z0 = -iz / 2.0 + zi * (pz + gap) + pz / 2.0
            parts.append(box_mesh((px, ph, pz), (x0, pcy, z0), bevel=panel_bevel, segs=1))
    return parts


def build_floor_stairs(scene, mat):
    coll = new_collection(scene, "dorm_floor_stairs_real_s57")

    # 2F 四块楼板：局部原点 = 旧盒心，AABB 精确等于旧盒尺寸
    slabs = [
        ("Dorm2F_Slab_N", (19.4, 0.2, 6.7), (16.0, 2.9, -87.35)),
        ("Dorm2F_Slab_S", (19.4, 0.2, 3.3), (16.0, 2.9, -80.95)),
        ("Dorm2F_Slab_W", (3.3, 0.2, 1.4), (7.95, 2.9, -83.3)),
        ("Dorm2F_Slab_E", (13.02, 0.2, 1.4), (19.19, 2.9, -83.3)),
    ]
    for name, size, center in slabs:
        parts = slab_parts(*size, top_h=0.016, border_w=0.10, gap=0.008, gap_depth=0.004,
                           body_bevel=0.012, border_bevel=0.005, panel_bevel=0.003)
        assemble(name, parts, mat, coll, center, make_floor_uv(center, size))

    # 2F 直跑楼梯 11 级：实心踏步体 + 悬挑圆鼻踏板 + 双防滑条（局部原点 = 旧盒心）
    step_run, step_rise, stair_x0, stair_z, stair_w = 0.28, 0.25, 9.6, -83.3, 1.2
    for i in range(1, 12):
        h = step_rise * i
        cx = stair_x0 + (i - 0.5) * step_run
        cy = h / 2.0
        parts = [
            # 踢面体：前口退 1cm（x -0.13..0.14）形成踏板下阴影线，y -h/2..h/2-0.03
            box_mesh((0.27, h - 0.03, stair_w), (0.005, -0.015, 0.0),
                     bevel=0.008, segs=2),
            # 悬挑踏板：x -0.14..0.14，y h/2-0.03..h/2-0.005（圆鼻倒角 3 段）
            box_mesh((0.28, 0.025, stair_w), (0.0, h / 2.0 - 0.0175, 0.0),
                     bevel=0.010, segs=3),
            # 防滑条 ×2：顶面齐 h/2（AABB 顶 = 旧盒顶）
            box_mesh((0.028, 0.005, 1.08), (-0.105, h / 2.0 - 0.0025, 0.0),
                     bevel=0.0015, segs=1),
            box_mesh((0.028, 0.005, 1.08), (-0.055, h / 2.0 - 0.0025, 0.0),
                     bevel=0.0015, segs=1),
        ]
        assemble(f"Step_{i}", parts, mat, coll, (cx, cy, stair_z), make_world_uv(2.0))

    # 1F 地板：薄板 + 收边 + 2m 拼缝（局部原点 = 旧盒心）
    floors = [
        ("Dorm1F_Floor", (19.4, 0.1, 11.4), (16.0, -0.04, -85.0)),
        ("Teach1F_Floor", (23.4, 0.1, 11.4), (-14.0, -0.04, -60.0)),
    ]
    for name, size, center in floors:
        parts = slab_parts(*size, top_h=0.010, border_w=0.12, gap=0.008, gap_depth=0.004,
                           body_bevel=0.008, border_bevel=0.003, panel_bevel=0.0018)
        assemble(name, parts, mat, coll, center, make_floor_uv(center, size))


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    # 运行期按名覆写共享材质（外壳→BuildingDormitory shader / 楼板→Terrazzo / 踏步→DormStair /
    # 1F 地板→Dorm1FFloor/Teach1FFloor）；GLB 只留兜底色，导出 --no-tex。
    mat_shell = make_material("DormShellS57", (0.75, 0.66, 0.62))
    mat_floor = make_material("DormFloorS57", (0.72, 0.70, 0.66))

    build_shell(scene, mat_shell)
    build_floor_stairs(scene, mat_floor)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S57_DORM_SHELL_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())