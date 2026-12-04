"""S33：楼名匾背板（教学楼/食堂/宿舍 + 图书馆）。

- `facade_name_plaques.glb`：NamePlaque_Teach / Canteen / Dorm，
  campus 世界坐标烘焙；运行时把 Teach 那件移到 FacadeDetailsTeach。
- `lib_name_plaque.glb`：NamePlaque_Lib，图书馆 root 局部坐标。

只替代背板盒，`PlaqueText_*` / `LibrarySign` Label3D 仍由代码创建。
导出 `--no-tex`，运行期覆盖回 `BoardFrame` 共享材质；无碰撞。
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S33 name plaque boards.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (0.30, 0.25, 0.18, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    return mat


def add_box(name: str, size, center, mat, coll) -> None:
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


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    mat = make_material("BoardFrame")

    facade = bpy.data.collections.new("facade_name_plaques")
    scene.collection.children.link(facade)
    # plaqueW = len(text)*0.52 + 0.5；z = baseZ + sizeZ/2 + 0.04。
    add_box("NamePlaque_Teach", (2.06, 0.85, 0.06), (-14.0, 3.6, -53.96), mat, facade)
    add_box("NamePlaque_Canteen", (1.54, 0.85, 0.06), (18.0, 1.6, -39.96), mat, facade)
    add_box("NamePlaque_Dorm", (2.06, 0.85, 0.06), (16.0, 5.1, -78.96), mat, facade)

    lib = bpy.data.collections.new("lib_name_plaque")
    scene.collection.children.link(lib)
    # 图书馆 root 局部：东墙 x=5.53，匾长沿 z。
    add_box("NamePlaque_Lib", (0.06, 0.85, 2.1), (5.53, 7.4, 0.0), mat, lib)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S33_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
