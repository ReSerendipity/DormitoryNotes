"""S24：教学楼立面附加件（钟塔/檐口/砖基座/天线）单件 kit。

16 处 `Vis_Teach*` 静态盒体从 `CampusSpike.BuildTeachingFacadeProps` 收进一件 GLB：
- 全部轴对齐、无旋转，尺寸/中心逐值照抄代码；
- 按 6 种既有共享 Solid 材质分组合并（檐口压顶/压顶暗线/砖基座/钟塔石/混凝土/钟表指针），
  mesh 名 = 材质名，运行期按名换回 `GeometryKit.Solid` 同一实例（AUD-541）；
- pivot = 世界原点，glb 内坐标即校园世界坐标（Godot X/Y/Z ↔ Blender X/-Z/Y）。

用法：
    blender -b --factory-startup -P art/tools/build_teach_extra.py -- \
        --out art/src/teach/teach_extra.blend
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy
from mathutils import Vector

MATS = {
    "Vis_TeachParapet": (0.80, 0.78, 0.72),
    "Vis_TeachParapetShadow": (0.30, 0.29, 0.275),
    "Vis_TeachBrickBase": (0.405, 0.235, 0.185),
    "Vis_TeachTowerStone": (0.800, 0.785, 0.745),
    "Vis_TeachConcrete": (0.62, 0.60, 0.565),
    "Vis_TeachAntennaIron": (0.12, 0.115, 0.105),
}

# (材质名, 尺寸 XYZ, 中心 XYZ) —— 与 CampusSpike.BuildTeachingFacadeProps 逐值一致
SPECS = [
    ("Vis_TeachParapet", (24.4, 0.34, 0.50), (-14.0, 16.37, -53.95)),
    ("Vis_TeachParapetShadow", (24.4, 0.035, 0.50), (-14.0, 16.185, -53.95)),
    ("Vis_TeachBrickBase", (11.0, 1.15, 0.30), (-20.5, 0.575, -53.85)),
    ("Vis_TeachBrickBase", (11.0, 1.15, 0.30), (-7.5, 0.575, -53.85)),
    ("Vis_TeachConcrete", (8.6, 0.30, 0.16), (-14.0, 2.80, -51.92)),
    ("Vis_TeachTowerStone", (8.9, 1.46, 0.20), (-14.0, 3.95, -53.86)),
    ("Vis_TeachTowerStone", (8.9, 1.46, 0.20), (-14.0, 7.05, -53.86)),
    ("Vis_TeachTowerStone", (8.9, 1.46, 0.20), (-14.0, 10.15, -53.86)),
    ("Vis_TeachTowerStone", (2.37, 1.46, 0.20), (-17.165, 13.25, -53.86)),
    ("Vis_TeachTowerStone", (2.37, 1.46, 0.20), (-10.835, 13.25, -53.86)),
    ("Vis_TeachTowerStone", (8.9, 0.50, 0.20), (-14.0, 1.38, -53.86)),
    ("Vis_TeachTowerStone", (8.9, 0.62, 0.20), (-14.0, 15.90, -53.86)),
    ("Vis_TeachTowerStone", (8.9, 0.36, 0.54), (-14.0, 16.37, -53.93)),
    ("Vis_TeachAntennaIron", (0.07, 3.6, 0.07), (-14.0, 22.0, -54.0)),
    ("Vis_TeachAntennaIron", (1.30, 0.05, 0.05), (-14.0, 22.6, -54.0)),
    ("Vis_TeachAntennaIron", (0.10, 0.10, 0.10), (-14.0, 23.8, -54.0)),
]


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S24 teach facade extras kit.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 1.0
    bsdf.inputs["Metallic"].default_value = 0.0
    return mat


def add_box(name: str, size, center, mat) -> bpy.types.Object:
    # Godot (X, Y, Z) -> Blender (X, -Z, Y)
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("teach_facade_extra")
    scene.collection.children.link(coll)

    mats = {name: make_material(name, rgb) for name, rgb in MATS.items()}
    by_mat: dict[str, list[bpy.types.Object]] = {name: [] for name in MATS}
    for i, (mat_name, size, center) in enumerate(SPECS):
        ob = add_box(f"Vis_TeachExtra_{i:02d}", size, center, mats[mat_name])
        for c in list(ob.users_collection):
            c.objects.unlink(ob)
        coll.objects.link(ob)
        by_mat[mat_name].append(ob)

    # 同材质合并成一个 mesh，mesh 名 = 材质名（运行期按名换共享 Solid）
    for mat_name, obs in by_mat.items():
        if not obs:
            continue
        bpy.ops.object.select_all(action="DESELECT")
        for ob in obs:
            ob.select_set(True)
        bpy.context.view_layer.objects.active = obs[0]
        bpy.ops.object.join()
        joined = bpy.context.object
        joined.name = mat_name
        joined.data.name = mat_name + "_mesh"

    total_v = sum(len(o.data.vertices) for o in coll.objects)
    total_t = sum(len(o.data.loop_triangles) for o in coll.objects)
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for ob in coll.objects:
        for corner in ob.bound_box:
            w = ob.matrix_world @ Vector(corner)
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    print(f"S24_EXTRA meshes={len(coll.objects)} verts={total_v} tris={total_t} "
          f"aabb_min=({lo.x:.3f},{lo.y:.3f},{lo.z:.3f}) "
          f"aabb_max=({hi.x:.3f},{hi.y:.3f},{hi.z:.3f})")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S24_EXTRA_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
