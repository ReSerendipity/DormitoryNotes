"""S44：灯泡发光体（代码 GeometryKit.Box → GLB）。

`prop_bulb_globe.glb`：1 mesh，0.16×0.22×0.16，网格中心在原点。
代码里 3 个调用点（宿舍 F1 门厅 / 宿舍 F2 走廊 / 教学楼 5 盏）各建在本层灯节点内的
(0,-0.1,0)，运行时把实例化根放到同一偏移，几何/材质语义一字不改。

导出 `--no-tex`（无贴图），运行期按 mesh 名换回共享 `InteriorBulb`
（Glow 1.0，色 (1,0.93,0.72)）。数值来自 `CampusSpike.BuildLightingProps`。

边界（S44 实测）：宿舍南立面亮窗片 WGlowD_0/1 **不能**进 GLB——AUD-412 要求
`WGlowD_0/1` 与 `WGlowT_0/1` 的 `Mesh` 必须是 `BoxMesh`（发光材质语义判据），
换成 GLB 即为 ArrayMesh，审计直接红。故本脚本只产灯泡一件。
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S44 bulb globe.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.85
    return mat


def add_box(name: str, size, center, mat, coll):
    """Godot (x, y, z) → Blender (x, -z, y)；只应用缩放，location 留给 glTF 节点。"""
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.data.name = name
    ob.scale = (size[0], size[2], size[1])
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


def new_collection(scene: bpy.types.Scene, name: str) -> bpy.types.Collection:
    coll = bpy.data.collections.new(name)
    scene.collection.children.link(coll)
    return coll


def build_bulb_globe(scene: bpy.types.Scene, mat: bpy.types.Material) -> None:
    coll = new_collection(scene, "prop_bulb_globe")
    # 0.16×0.22×0.16，居中；代码里灯节点内的偏移 (0,-0.1,0) 由实例根承担。
    add_box("BulbGlobe", (0.16, 0.22, 0.16), (0.0, 0.0, 0.0), mat, coll)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mat = make_material("S44BulbGlow", (1.0, 0.93, 0.72))
    build_bulb_globe(scene, mat)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S44_BULB_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
