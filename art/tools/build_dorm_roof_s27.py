"""S27：宿舍屋顶水箱 + 门头雨棚（纯视觉固定件）。

把 `CampusSpike.BuildFacadeTrim` 里仅宿舍用到的 9 件屋顶水箱和 3 件门头雨棚
收成两件 GLB：
- `site_dorm_roof_tank`：箱体 / 两条腿 / 底板泛水 / 爬梯 / 三级踏棍 / 出水嘴，
  共 9 个 mesh，节点名保持 `RoofTank*`（AUD-425 按前缀计 9）；
- `site_dorm_door_canopy`：顶板 + 左右斜撑，共 3 个 mesh，节点名保持
  `DoorCanopy_*`（AUD-427 按前缀计 3）。

坐标：Godot (X, Y, Z) → Blender (X, -Z, Y)；pivot 分别是水箱落地中心 /
雨棚顶板中心，运行时按原世界点落位。材质只用 `RoofEquip` / `Parapet`，
运行期按 mesh 统一覆盖共享 Solid 实例（AUD-541）。

用法：
    blender -b --factory-startup -P art/tools/build_dorm_roof_s27.py -- \
        --out art/src/site/site_dorm_roof.blend
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy
from mathutils import Vector

MATS = {
    "RoofEquip": (0.30, 0.31, 0.33),
    "Parapet": (0.60, 0.59, 0.56),
}


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S27 dorm roof/canopy kit.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    bsdf.inputs["Metallic"].default_value = 0.0
    return mat


def finish(ob: bpy.types.Object, coll: bpy.types.Collection, mat) -> bpy.types.Object:
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


def add_box(name: str, size, center, mat, coll) -> bpy.types.Object:
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    return finish(ob, coll, mat)


def add_cyl_y(name: str, radius: float, depth: float, center, mat,
              coll) -> bpy.types.Object:
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=radius, depth=depth,
                                        location=loc)
    ob = bpy.context.object
    ob.name = name
    return finish(ob, coll, mat)


def build_roof_tank(scene: bpy.types.Scene) -> None:
    coll = bpy.data.collections.new("site_dorm_roof_tank")
    scene.collection.children.link(coll)
    mat = make_material("RoofEquip", MATS["RoofEquip"])

    # 原 BuildFacadeTrim：TankW=2.4 / TankH=1.5 / TankD=1.7 / LegH=0.5。
    # pivot = 水箱落地中心（原 tx, roofTop, cz）。
    add_box("RoofTank_Dorm", (2.4, 1.5, 1.7), (0.0, 1.25, 0.0), mat, coll)
    add_box("RoofTankLeg_Dorm_1", (0.14, 0.5, 1.53), (-0.84, 0.25, 0.0), mat, coll)
    add_box("RoofTankLeg_Dorm_2", (0.14, 0.5, 1.53), (0.84, 0.25, 0.0), mat, coll)
    add_box("RoofTankFlash_Dorm", (2.9, 0.1, 2.2), (0.0, 0.06, 0.0), mat, coll)
    add_box("RoofTankLadder_Dorm", (0.16, 1.6, 0.05), (0.0, 1.25, 0.885), mat, coll)
    for rung in range(1, 4):
        add_box(f"RoofTankRung_Dorm_{rung}", (0.22, 0.04, 0.04),
                (0.0, 0.75 + (rung - 1) * 0.5, 0.93), mat, coll)
    # 原 Cylinder 0.5f 高 / 0.08 半径，中心 (tx+1.08, roofTop+0.27, cz+0.51)。
    add_cyl_y("RoofTankSpout_Dorm", 0.08, 0.5, (1.08, 0.27, 0.51), mat, coll)


def build_door_canopy(scene: bpy.types.Scene) -> None:
    coll = bpy.data.collections.new("site_dorm_door_canopy")
    scene.collection.children.link(coll)
    mat = make_material("Parapet", MATS["Parapet"])

    # 原 code：Top (3.0,0.14,1.1) @ y=2.78；Brace ±1.35, y=2.55, z=canopyZ-0.05。
    # pivot = 顶板中心，故 brace 局部 y=-0.23、z=-0.05。
    add_box("DoorCanopy_Top", (3.0, 0.14, 1.1), (0.0, 0.0, 0.0), mat, coll)
    add_box("DoorCanopy_Brace_L", (0.10, 0.35, 0.9), (-1.35, -0.23, -0.05), mat, coll)
    add_box("DoorCanopy_Brace_R", (0.10, 0.35, 0.9), (1.35, -0.23, -0.05), mat, coll)


def print_stats(scene: bpy.types.Scene, name: str) -> None:
    coll = bpy.data.collections[name]
    total_v = sum(len(o.data.vertices) for o in coll.objects)
    total_t = sum(len(o.data.loop_triangles) for o in coll.objects)
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for ob in coll.objects:
        for corner in ob.bound_box:
            w = ob.matrix_world @ Vector(corner)
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    print(f"S27_PROP {name} meshes={len(coll.objects)} verts={total_v} tris={total_t} "
          f"aabb_min=({lo.x:.3f},{lo.y:.3f},{lo.z:.3f}) "
          f"aabb_max=({hi.x:.3f},{hi.y:.3f},{hi.z:.3f})")


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    build_roof_tank(scene)
    build_door_canopy(scene)
    for name in ("site_dorm_roof_tank", "site_dorm_door_canopy"):
        print_stats(scene, name)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S27_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
