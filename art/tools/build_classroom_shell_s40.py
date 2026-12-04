"""S40：在 S35 教室吊顶/横梁/墙裙资产上补南墙内衬（纯视觉，零碰撞）。

把 `ClassroomPilot.BuildClassroomPilot` 里南墙内衬 1 处源码调用（运行时 4 个盒）并进
`classroom_shell_trim.glb`，新增第三个 mesh：

- `ClassroomSouthLiner`：西段 + 窗间段 + 东段 + 窗上通长段，合并为单 mesh（同一 plaster）。

坐标为教室世界坐标（`Teach1F_ClassroomPilot` 根在原点，局部=世界）。
导出 `--no-tex`，运行期按 mesh 名覆盖回 `ClassroomPlaster` 共享材质；不引新贴图。
S35 的两个 mesh 名与几何保持不变。

用法：
    blender -b --factory-startup -P art/tools/build_classroom_shell_s40.py -- \
        --out art/src/site/classroom_s40_shell.blend
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S40 classroom shell trim + south liner kit.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.82
    return mat


def add_box(name: str, size, center, mat, coll) -> bpy.types.Object:
    # Godot (x,y,z) -> Blender (x,-z,y)，与 S30/S34/S35 同一映射。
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


def join_objects(objs, name: str) -> bpy.types.Object:
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    joined = bpy.context.object
    joined.name = name
    return joined


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("classroom_shell_trim")
    scene.collection.children.link(coll)

    ceiling_mat = make_material("ClassroomCeilingMat", (0.97, 0.96, 0.92))
    green_mat = make_material("ClassroomGreenPaintMat", (0.86, 0.92, 0.85))
    plaster_mat = make_material("ClassroomPlasterMat", (0.95, 0.93, 0.88))

    # 教室边界（与 ClassroomPilot.cs 常量一致）
    wx0, wx1 = -24.6, -16.8
    south_z, north_z = -54.3, -65.5
    ceil = 3.6
    cx = (wx0 + wx1) / 2.0
    wall_len_x = wx1 - wx0
    wall_len_z = south_z - north_z
    wall_mid_z = (south_z + north_z) / 2.0
    wall_t = 0.2

    ceiling = add_box(
        "ClassroomCeiling_part",
        (wall_len_x + wall_t, 0.15, wall_len_z + wall_t),
        (cx, ceil + 0.075, wall_mid_z), ceiling_mat, coll)
    beam0 = add_box(
        "ClassroomCeilingBeam0_part",
        (wall_len_x, 0.28, 0.24),
        (cx, ceil - 0.14, -61.0), ceiling_mat, coll)
    beam1 = add_box(
        "ClassroomCeilingBeam1_part",
        (wall_len_x, 0.28, 0.24),
        (cx, ceil - 0.14, -57.0), ceiling_mat, coll)
    join_objects([ceiling, beam0, beam1], "ClassroomCeiling")

    ws_s = add_box(
        "ClassroomWainscotS_part",
        (wall_len_x, 1.6 - 0.85, 0.02),
        (cx, 0.85 + (1.6 - 0.85) / 2.0, south_z - 0.012),
        green_mat, coll)
    ws_w = add_box(
        "ClassroomWainscotW_part",
        (0.02, 1.1, wall_len_z),
        (wx0 + 0.012, 0.55, wall_mid_z), green_mat, coll)
    ws_e = add_box(
        "ClassroomWainscotE_part",
        (0.02, 1.1, wall_len_z),
        (wx1 - 0.012, 0.55, wall_mid_z), green_mat, coll)
    join_objects([ws_s, ws_w, ws_e], "ClassroomWainscot")

    # S40：南墙内衬 4 段（窗洞两侧 + 窗间 + 窗上通长），与代码原值逐项一致。
    half_w = 1.9 / 2.0
    w0l, w0r = -22.0 - half_w, -22.0 + half_w
    w1l, w1r = -19.4 - half_w, -19.4 + half_w
    liner_y0, liner_y1 = 1.6, ceil
    liner_z = south_z - 0.025
    liner_t = 0.03

    def liner_part(name: str, xa: float, xb: float, ya: float, yb: float):
        return add_box(
            name,
            (xb - xa, yb - ya, liner_t),
            ((xa + xb) / 2.0, (ya + yb) / 2.0, liner_z),
            plaster_mat, coll)

    lw = liner_part("ClassroomSouthLinerW_part", wx0, w0l, liner_y0, liner_y1)
    lm = liner_part("ClassroomSouthLinerM_part", w0r, w1l, liner_y0, liner_y1)
    le = liner_part("ClassroomSouthLinerE_part", w1r, wx1, liner_y0, liner_y1)
    lt = liner_part("ClassroomSouthLinerTop_part", w0l, w1r,
                    1.6 + 1.6, liner_y1)
    join_objects([lw, lm, le, lt], "ClassroomSouthLiner")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S40_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
