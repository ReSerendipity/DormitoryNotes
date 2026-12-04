"""S41：空调外机（Body/Fan/Bracket）收进 ac_unit.glb，保留 6 台实例与零碰撞。

`CampusSpike.BuildFacadeEquipment` 的局部函数 `Ac()` 原本每台建 3 件代码几何：
- Body：0.85×0.62×0.34，中心 (0,0,0)
- Fan：直径 0.44、厚 0.02 的圆盘，中心 (0,0,0.18)，轴沿 +z
- Bracket：0.92×0.06×0.52，中心 (0,-0.36,0.06)
Godot 坐标映射 Blender `(x,-z,y)`；网格保留局部坐标，实例根继续承担墙面位置与 yaw。
导出 `--no-tex`，运行期按 mesh 名换回 Vis_AcBody/Vis_AcGrille/Vis_AcBracket 共享材质。

用法：
    blender -b --factory-startup -P art/tools/build_ac_unit_s41.py -- \
        --out art/src/site/ac_unit_s41.blend
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S41 outdoor AC unit kit.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb, roughness: float) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    return mat


def add_box(name: str, size, center, mat, coll) -> bpy.types.Object:
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


def add_disc(name: str, radius: float, thickness: float, center, mat, coll) -> bpy.types.Object:
    # Godot 圆盘轴 +z → Blender 轴 -y；默认圆柱轴 +z，绕 X 转 90°。
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=24, radius=radius, depth=thickness, location=loc,
        rotation=(math.radians(90.0), 0.0, 0.0))
    ob = bpy.context.object
    ob.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("ac_unit")
    scene.collection.children.link(coll)

    body_mat = make_material("AcBodyMat", (0.70, 0.71, 0.70), 0.72)
    grille_mat = make_material("AcGrilleMat", (0.16, 0.17, 0.18), 0.55)
    bracket_mat = make_material("AcBracketMat", (0.28, 0.29, 0.30), 0.65)

    add_box("AcBody", (0.85, 0.62, 0.34), (0.0, 0.0, 0.0), body_mat, coll)
    add_disc("AcFan", 0.22, 0.02, (0.0, 0.0, 0.18), grille_mat, coll)
    add_box("AcBracket", (0.92, 0.06, 0.52), (0.0, -0.36, 0.06), bracket_mat, coll)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S41_AC_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
