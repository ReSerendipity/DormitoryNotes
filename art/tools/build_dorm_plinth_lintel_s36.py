"""S36：宿舍勒脚 5 段 + 门头压梁（纯视觉，零碰撞）。

对应 `CampusSpike.BuildFacadeTrim` 中 Dorm 的：

- `PlinthBand_Dorm_F1/F2/B/L/R`：高 0.6、厚 0.12，正面让 1.2m 门洞；
- `PorchLintel_Dorm`：门头压梁 12.4×0.28×0.45，中心 y=2.54。

AUD-423 按 `PlinthBand_` 前缀精确数 5，AUD-427 数 `PorchLintel_` ==2
（教学楼资产 + 本件），AUD-429 要求零碰撞，因此 **6 个节点全部保留原名**。
只应用 scale、保留 location 为 glTF 节点 translation；导出 `--no-tex`，
运行期按名覆盖回 `PlinthBand` / `Parapet` 共享材质。

用法：
    blender -b --factory-startup -P art/tools/build_dorm_plinth_lintel_s36.py -- \
        --out art/src/site/site_s36_dorm_plinth_lintel.blend
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S36 dorm plinth + lintel.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*rgb, 1.0)
    return mat


def add_box(name: str, size, center, mat, coll) -> None:
    # Godot (x,y,z) -> Blender (x,-z,y)，与 S30/S34/S35 同一映射。
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    # 只应用 scale；location 留作 glTF 节点 translation。
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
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

    coll = bpy.data.collections.new("dorm_plinth_lintel")
    scene.collection.children.link(coll)

    plinth_mat = make_material("PlinthBand", (0.34, 0.35, 0.36))
    lintel_mat = make_material("Parapet", (0.60, 0.59, 0.56))

    # 宿舍楼：中心 (16, -85)，20×12，正面 z=-79，门洞半宽 0.6。
    cx, cz = 16.0, -85.0
    size_x, size_z = 20.0, 12.0
    x0, x1 = cx - size_x / 2, cx + size_x / 2
    z0, z1 = cz - size_z / 2, cz + size_z / 2
    door_half = 0.6
    plinth_h, plinth_t = 0.6, 0.12
    by = plinth_h / 2
    front_z = z1 + plinth_t * 0.25
    side_x = size_x / 2 + plinth_t * 0.25
    seg_len = size_x / 2 - door_half
    seg_center = door_half + seg_len / 2

    add_box("PlinthBand_Dorm_F1", (seg_len, plinth_h, plinth_t),
            (cx + seg_center, by, front_z), plinth_mat, coll)
    add_box("PlinthBand_Dorm_F2", (seg_len, plinth_h, plinth_t),
            (cx - seg_center, by, front_z), plinth_mat, coll)
    add_box("PlinthBand_Dorm_B", (size_x, plinth_h, plinth_t),
            (cx, by, z0 - plinth_t * 0.25), plinth_mat, coll)
    add_box("PlinthBand_Dorm_L", (plinth_t, plinth_h, size_z),
            (cx - side_x, by, cz), plinth_mat, coll)
    add_box("PlinthBand_Dorm_R", (plinth_t, plinth_h, size_z),
            (cx + side_x, by, cz), plinth_mat, coll)

    # 门头压梁：lx0/lx1 = cx ± size.X*0.31，无窗洞切断 → 一段。
    lx0, lx1 = cx - size_x * 0.31, cx + size_x * 0.31
    add_box("PorchLintel_Dorm", (lx1 - lx0, 0.28, 0.45),
            ((lx0 + lx1) / 2, 2.54, z1 + 0.04), lintel_mat, coll)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S36_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
