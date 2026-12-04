"""S37：教室小件（教案本 / 粉笔灰带）资产化，纯视觉、零碰撞。

对应 `ClassroomPilot.BuildClassroomPilot` 里 2 处 `GeometryKit.Box`：

- `ClassroomLessonPlan`：0.30×0.03×0.22 @ (cx−2.35, 0.985, −64.58)，`ClassroomPaper`；
- `ClassroomChalkDust`：1.5×0.004×0.22 @ (cx−0.2, 0.012, ClassroomNorthZ+0.28)，`ClassroomDust`。

两件都不被 `SceneWiringAudit` / `P1aSelfTest` / 单元测试按节点名、路径或
`BoxMesh` 尺寸取用（已 grep 全仓确认），因此位置直接烘进顶点、根在原点，
与 S35 `classroom_shell_trim.glb` 同口径。导出 `--no-tex`，运行期按 mesh 名
覆盖回两份共享 Solid 材质；不引新贴图。

用法：
    blender -b --factory-startup -P art/tools/build_classroom_props_s37.py -- \
        --out art/src/site/classroom_s37_props.blend
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S37 classroom small props.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*rgb, 1.0)
    return mat


def add_box(name: str, size, center, mat, coll) -> None:
    # Godot (x,y,z) -> Blender (x,-z,y)，与 S30/S34/S35/S36 同一映射。
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    # 无人读这两件的节点位移：位置一并烘焙，根留在原点。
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

    coll = bpy.data.collections.new("classroom_props")
    scene.collection.children.link(coll)

    paper = make_material("ClassroomPaperMat", (0.93, 0.91, 0.84))
    dust = make_material("ClassroomDustMat", (0.80, 0.80, 0.76))

    cx = (-24.6 + -16.8) / 2.0  # ClassroomWestX / ClassroomEastX
    north_z = -65.5             # ClassroomNorthZ

    add_box("ClassroomLessonPlan", (0.30, 0.03, 0.22),
            (cx - 2.35, 0.985, -64.58), paper, coll)
    add_box("ClassroomChalkDust", (1.5, 0.004, 0.22),
            (cx - 0.2, 0.012, north_z + 0.28), dust, coll)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S37_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
