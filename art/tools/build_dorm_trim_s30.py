"""S30：宿舍 1F 门厅墙 / 2F 走廊踢脚 / 203 床覆层（纯视觉）。

把 `CampusSpike.BuildDormInterior` / `BuildRoom203` 里 7 处盒体调用收成两件：

- `dorm_hall_trim.glb`：`Dorm1F_Vestibule_N/E` 两片墙 + `CorridorSkirt_N/S`
  两条踢脚，共 4 mesh。坐标为 **Dorm2F_Interior 节点局部**（该根在原点，
  与世界坐标一致），运行时挂回原节点，节点名保持不变。
- `dorm_ext_bed_kenney.glb`：`KenneyBase/Mattress/Pillow` 3 mesh，
  局部坐标相对 `ExtBed_Kenney`（该节点 position=(21.23,3,-87.02)、
  yaw180、scale=(0.95,1,1.95) 全部保留）。

只用占位材质，导出 `--no-tex`；运行期换回原共享材质（floorMat / skirtMat /
woodMat / linenMat / ExtBedPillow），不引入新贴图。

用法：
    blender -b --factory-startup -P art/tools/build_dorm_trim_s30.py -- \
        --out art/src/dorm/dorm_s30_trim.blend
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S30 dorm hall/bed trim kit.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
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


def new_collection(scene: bpy.types.Scene, name: str) -> bpy.types.Collection:
    coll = bpy.data.collections.new(name)
    scene.collection.children.link(coll)
    return coll


def build_hall_trim(scene: bpy.types.Scene) -> None:
    coll = new_collection(scene, "dorm_hall_trim")
    wall = make_material("DormFloor", (0.72, 0.70, 0.66))
    skirt = make_material("DormSkirt", (0.55, 0.53, 0.49))

    # 1F 门厅隔墙（视觉件；*_Body 碰撞盒仍留在代码里）。
    add_box("Dorm1F_Vestibule_N", (6.9, 2.8, 0.2),
            (9.75, 1.4, -84.1), wall, coll)
    add_box("Dorm1F_Vestibule_E", (0.2, 2.8, 1.5),
            (13.3, 1.4, -83.25), wall, coll)
    # 2F 走廊踢脚：中心 y=3.06（2F 地面 3.0 + 0.06）。
    add_box("CorridorSkirt_N", (13.7, 0.12, 0.03),
            (13.45, 3.06, -83.985), skirt, coll)
    add_box("CorridorSkirt_S", (13.7, 0.12, 0.03),
            (13.45, 3.06, -82.015), skirt, coll)


def build_ext_bed(scene: bpy.types.Scene) -> None:
    coll = new_collection(scene, "dorm_ext_bed_kenney")
    wood = make_material("ExtBedWood", (0.45, 0.34, 0.24))
    linen = make_material("ExtBedLinen", (0.82, 0.80, 0.74))
    pillow = make_material("ExtBedPillow", (0.85, 0.83, 0.78))

    add_box("KenneyBase", (0.88, 0.10, 0.94), (0, 0.05, 0), wood, coll)
    add_box("KenneyMattress", (0.84, 0.16, 0.90), (0, 0.18, 0), linen, coll)
    add_box("KenneyPillow", (0.50, 0.08, 0.22), (0, 0.30, -0.32), pillow, coll)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    build_hall_trim(scene)
    build_ext_bed(scene)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S30_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
