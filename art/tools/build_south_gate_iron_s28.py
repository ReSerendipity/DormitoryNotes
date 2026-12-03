"""S28：南门铁栅（单 mesh，纯视觉）。

把 `CampusSpike.BuildCampus` 的 11 根立杆 + 上下横挡共 13 个盒体合成一件
`site_south_gate_iron.glb`。原节点是 `SouthGate_IronPanel` 下的
`IronBar_0..10 / IronRailTop / IronRailMid`，无审计/路径依赖；合并后只保留
一个 mesh，运行时用共享 `SouthGateIron` 材质覆盖。

局部坐标（pivot = 原 `SouthGate_IronPanel` 位置）：
- 立杆 11 根：x = −1.2 + i*0.24，尺寸 0.045×1.95×0.045，y=0.98；
- 上横挡：2.55×0.055×0.06，y=1.88；
- 下横挡：2.55×0.055×0.06，y=0.36。

用法：
    blender -b --factory-startup -P art/tools/build_south_gate_iron_s28.py -- \
        --out art/src/site/site_south_gate_iron.blend
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy
from mathutils import Vector

MAT = (0.11, 0.12, 0.13)


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S28 south gate iron panel.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def finish(ob: bpy.types.Object, mat) -> None:
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ob.data.materials.append(mat)


def add_box(name: str, size, center, mat) -> bpy.types.Object:
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    finish(ob, mat)
    return ob


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mat = bpy.data.materials.new("SouthGateIron")
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*MAT, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.52
    bsdf.inputs["Metallic"].default_value = 0.72

    parts = []
    for i in range(11):
        parts.append(add_box(f"IronBar_{i}", (0.045, 1.95, 0.045),
                             (-1.2 + i * 0.24, 0.98, 0.0), mat))
    parts.append(add_box("IronRailTop", (2.55, 0.055, 0.06), (0.0, 1.88, 0.0), mat))
    parts.append(add_box("IronRailMid", (2.55, 0.055, 0.06), (0.0, 0.36, 0.0), mat))

    bpy.ops.object.select_all(action="DESELECT")
    for ob in parts:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    gate = bpy.context.object
    gate.name = "SouthGateIron"

    coll = bpy.data.collections.new("site_south_gate_iron")
    scene.collection.children.link(coll)
    for old in list(gate.users_collection):
        old.objects.unlink(gate)
    coll.objects.link(gate)

    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for corner in gate.bound_box:
        w = gate.matrix_world @ Vector(corner)
        lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
        hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    print(f"S28_IRON meshes=1 verts={len(gate.data.vertices)} "
          f"tris={len(gate.data.loop_triangles)} "
          f"aabb_min=({lo.x:.3f},{lo.y:.3f},{lo.z:.3f}) "
          f"aabb_max=({hi.x:.3f},{hi.y:.3f},{hi.z:.3f})")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S28_IRON_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
