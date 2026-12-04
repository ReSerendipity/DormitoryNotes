"""S38：教室门厅壁灯的灯体 + 发光片资产化，纯视觉、零碰撞。

对应 `ClassroomPilot.AddClassroomWallLamp` 里 2 处 `GeometryKit.Box`
（灯根局部坐标，灯根名 `教学楼_门厅灯_02` 位置不变）：

- `Body`：0.16×0.12×0.30 @ 局部 (0, 0, 0)，`ClassroomLampShell`；
- `Glow`：0.03×0.06×0.26 @ 局部 (0.09, −0.03, 0)，`ClassroomLampGlow`。

红线（已核查 `DayNightLighting.cs:301-332 / 750-756`）：

- `DayNightLighting` 只按「节点名含 `教学楼` / `Lamp`」收集灯根，再递归找**精确名
  `Light` 的 `Light3D`**；灯根下的两个 mesh 不参与收集，也不会被改材质/可见性
  （改发光的是 `Lamp_*_Glass`，改可见性的是 `WGlow*`）。因此 **`Light` 绝不能进 GLB**，
  仍由代码挂在灯根下。
- 全仓无人按名/按 `BoxMesh.Size` 取灯子的 `Body`/`Glow`，两件也无碰撞。

位置烘进顶点、根留原点（与 S35/S37 同口径）；导出 `--no-tex`，运行期按 mesh 名
覆盖回两份共享 `Solid`，否则 AUD-541 会退回 glTF 导入材质判红。

用法：
    blender -b --factory-startup -P art/tools/build_classroom_wall_trim_s38.py -- \
        --out art/src/site/classroom_s38_wall_trim.blend
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S38 classroom wall lamp trim.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*rgb, 1.0)
    return mat


def add_box(name: str, size, center, mat, coll) -> None:
    # Godot (x,y,z) -> Blender (x,-z,y)，与 S35/S36/S37 同一映射。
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

    coll = bpy.data.collections.new("classroom_wall_trim")
    scene.collection.children.link(coll)

    shell = make_material("ClassroomLampShellMat", (0.30, 0.32, 0.32))
    glow = make_material("ClassroomLampGlowMat", (0.92, 0.90, 0.82))

    # 灯根局部坐标：根在原点，实例化后再摆到灯根位置。
    add_box("Body", (0.16, 0.12, 0.30), (0.0, 0.0, 0.0), shell, coll)
    add_box("Glow", (0.03, 0.06, 0.26), (0.09, -0.03, 0.0), glow, coll)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S38_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
