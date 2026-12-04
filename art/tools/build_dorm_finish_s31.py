"""S31：203 踢脚 + 水房瓷砖墙裙/门套（AUD-521 / AUD-301 按名计数）。

- `dorm_room203_skirt.glb`：SkirtN / SkirtW / SkirtE 3 件，挂在
  `Dorm2F_RoomL0_SkirtA` 根下；AUD-521 数该根下 MeshInstance3D == 3。
- `dorm_water_finish.glb`：水房瓷砖墙裙 5 件
  `Dorm2F_Water_TileBand_*` + 门套 4 件 `Dorm2F_Water_DoorTrim_0..3`。

**保留节点 translation**：AUD-301 用门套 0/1/2 的 `GlobalPosition`
反算门洞净宽 1.8 / 净高 2.4，因此这 9 件不能像 S29 那样把位置烘焙进顶点。
Blender 里只应用 scale，location 留给 glTF 节点。

坐标为宿舍 world/local（Dorm2F_Interior 与水房 room 都在原点）。
导出 `--no-tex`，运行期按 mesh 名换回 tileMat / trimMat。
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S31 dorm skirt + water finish.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    return mat


def add_box(name: str, size, center, mat, coll, bake_location: bool = True):
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    # 只应用旋转/缩放；bake_location=False 时保留 location 为 glTF 节点位移。
    bpy.ops.object.transform_apply(location=bake_location, rotation=True, scale=True)
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


def new_collection(scene: bpy.types.Scene, name: str) -> bpy.types.Collection:
    coll = bpy.data.collections.new(name)
    scene.collection.children.link(coll)
    return coll


def build_203_skirt(scene: bpy.types.Scene) -> None:
    coll = new_collection(scene, "dorm_room203_skirt")
    mat = make_material("DormSkirt", (0.55, 0.53, 0.49))

    # 203：cx=23.2 cz=-86.4 floorY=3.0 roomW=5.3 roomD=3.4。
    x0, x1 = 20.55, 25.85
    zN, zS = -88.1, -84.7
    add_box("SkirtN", (5.26, 0.08, 0.02), (23.2, 3.04, zN + 0.01), mat, coll, False)
    add_box("SkirtW", (0.02, 0.08, 3.36), (x0 + 0.01, 3.04, -86.4), mat, coll, False)
    add_box("SkirtE", (0.02, 0.08, 3.36), (x1 - 0.01, 3.04, -86.4), mat, coll, False)


def build_water_finish(scene: bpy.types.Scene) -> None:
    coll = new_collection(scene, "dorm_water_finish")
    tile = make_material("WashTile", (0.62, 0.66, 0.68))
    trim = make_material("DormDoorTrim", (0.54, 0.42, 0.31))

    x0, x1 = 20.4, 25.7
    zN, zS = -82.7, -79.3
    cx = 23.05
    open_l, open_r = cx - 0.9, cx + 0.9

    add_box("Dorm2F_Water_TileBand_Back", (5.1, 1.5, 0.04),
            (cx, 3.75, zS + 0.02), tile, coll, False)
    add_box("Dorm2F_Water_TileBand_L", (0.04, 1.5, 3.1),
            (x0 + 0.02, 3.75, -81.0), tile, coll, False)
    add_box("Dorm2F_Water_TileBand_R", (0.04, 1.5, 3.1),
            (x1 - 0.02, 3.75, -81.0), tile, coll, False)
    add_box("Dorm2F_Water_TileBand_Front_L", (open_l - x0, 1.5, 0.04),
            ((x0 + open_l) / 2, 3.75, zN + 0.02), tile, coll, False)
    add_box("Dorm2F_Water_TileBand_Front_R", (x1 - open_r, 1.5, 0.04),
            ((open_r + x1) / 2, 3.75, zN + 0.02), tile, coll, False)

    # 门套：trimZ = zN - wallT/2 = -82.75。
    trim_z = -82.75
    add_box("Dorm2F_Water_DoorTrim_0", (1.96, 0.08, 0.12),
            (cx, 5.44, trim_z), trim, coll, False)
    add_box("Dorm2F_Water_DoorTrim_1", (0.08, 2.4, 0.12),
            (cx - 0.9 - 0.04, 4.2, trim_z), trim, coll, False)
    add_box("Dorm2F_Water_DoorTrim_2", (0.08, 2.4, 0.12),
            (cx + 0.9 + 0.04, 4.2, trim_z), trim, coll, False)
    add_box("Dorm2F_Water_DoorTrim_3", (0.05, 0.08, 0.05),
            (cx + 0.9 - 0.1, 4.0, trim_z - 0.07), trim, coll, False)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    build_203_skirt(scene)
    build_water_finish(scene)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S31_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
