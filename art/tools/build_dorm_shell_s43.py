"""S43：203 房 + 水房 10 段墙壳（代码 GeometryKit.Box → GLB）。

- `dorm_room203_shell.glb`：203 房 6 段（WA/WB/WN/WS_P0/WS_P1/WS_Lintel）；
- `dorm_water_shell.glb`：水房 4 段（WA/WS_P0/WS_P1/WS_Lintel），各 1 mesh，
  节点名与代码原名逐字一致。
- **保留节点 translation**：P1a 的 `TestDorm2FRoom203Bed` 用门楣/门垛的
  `GlobalPosition` 与 AABB 反算门洞净宽 1.0 / 净高 2.1，尺寸与位置必须可从
  节点变换 + mesh AABB 复原。Blender 里只应用 scale，location 留给 glTF 节点。

坐标为宿舍 world/local（Dorm2F_Interior 下 203 与水房 room 均在原点）。
碰撞 `*_Body` 仍由代码 `GeometryKit.StaticBox` 提供，不进本资产。
导出 `--no-tex`（无新贴图），运行期按 mesh 名换回 `DormWall2F` 共享材质。

数值来自 `CampusSpike.BuildDormRoom203` / `BuildDormWaterRoom`：
203 cx=23.2 cz=-86.4 floorY=3.0 roomW=5.3 roomD=3.4 wallT=0.1 door 1.0x2.1；
水房 x0=20.4 x1=25.7 zN=-82.7 zS=-79.3 wallT=0.1 door 1.8x2.4。
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S43 dorm room + water room wall shell.")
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
    """Godot (x, y, z) → Blender (x, -z, y)；只应用旋转/缩放，保留 location。"""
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


def build_room203_shell(scene: bpy.types.Scene, mat: bpy.types.Material) -> None:
    coll = new_collection(scene, "dorm_room203_shell")

    # ── 203 房：cx=23.2 cz=-86.4 floorY=3.0 roomH=3.0 roomW=5.3 roomD=3.4 wallT=0.1
    cx, cz = 23.2, -86.4
    floor_y, room_h = 3.0, 3.0
    room_w, room_d, wall_t = 5.3, 3.4, 0.1
    door_w, door_h = 1.0, 2.1
    wall_y = floor_y + room_h / 2.0          # 4.5
    x0, x1 = cx - room_w / 2.0, cx + room_w / 2.0
    z_n, z_s = cz - room_d / 2.0, cz + room_d / 2.0

    add_box("Dorm2F_RoomL0_WA", (wall_t, room_h, room_d),
            (x0 - wall_t / 2.0, wall_y, cz), mat, coll)
    add_box("Dorm2F_RoomL0_WB", (wall_t, room_h, room_d),
            (x1 + wall_t / 2.0, wall_y, cz), mat, coll)
    add_box("Dorm2F_RoomL0_WN", (room_w + wall_t * 2.0, room_h, wall_t),
            (cx, wall_y, z_n - wall_t / 2.0), mat, coll)

    pier_y = floor_y + door_h / 2.0          # 4.05
    p0_w = (cx - door_w / 2.0) - (x0 - wall_t)
    p1_w = (x1 + wall_t) - (cx + door_w / 2.0)
    p0_x = (x0 - wall_t + (cx - door_w / 2.0)) / 2.0
    p1_x = ((cx + door_w / 2.0) + x1 + wall_t) / 2.0
    add_box("Dorm2F_RoomL0_WS_P0", (p0_w, door_h, wall_t),
            (p0_x, pier_y, z_s + wall_t / 2.0), mat, coll)
    add_box("Dorm2F_RoomL0_WS_P1", (p1_w, door_h, wall_t),
            (p1_x, pier_y, z_s + wall_t / 2.0), mat, coll)

    lintel_h = room_h - door_h               # 0.9
    add_box("Dorm2F_RoomL0_WS_Lintel", (room_w + wall_t * 2.0, lintel_h, wall_t),
            (cx, floor_y + door_h + lintel_h / 2.0, z_s + wall_t / 2.0), mat, coll)


def build_water_shell(scene: bpy.types.Scene, mat: bpy.types.Material) -> None:
    coll = new_collection(scene, "dorm_water_shell")

    # ── 水房：x0=20.4 x1=25.7 zN=-82.7 zS=-79.3 floorY=3.0 roomH=3.0 wallT=0.1
    wx0, wx1 = 20.4, 25.7
    wz_n, wz_s = -82.7, -79.3
    wcx = (wx0 + wx1) / 2.0                  # 23.05
    wcz = (wz_n + wz_s) / 2.0                # -81.0
    floor_y, room_h = 3.0, 3.0
    wall_t = 0.1
    w_door_w, w_door_h = 1.8, 2.4
    wall_y = floor_y + room_h / 2.0          # 4.5

    add_box("Dorm2F_Water_WA", (wall_t, room_h, wz_s - wz_n),
            (wx0 - wall_t / 2.0, wall_y, wcz), mat, coll)

    w_pier_y = floor_y + w_door_h / 2.0      # 4.2
    w_p0_w = (wcx - w_door_w / 2.0) - (wx0 - wall_t)
    w_p1_w = wx1 - (wcx + w_door_w / 2.0)
    w_p0_x = ((wx0 - wall_t) + (wcx - w_door_w / 2.0)) / 2.0
    w_p1_x = ((wcx + w_door_w / 2.0) + wx1) / 2.0
    add_box("Dorm2F_Water_WS_P0", (w_p0_w, w_door_h, wall_t),
            (w_p0_x, w_pier_y, wz_n - wall_t / 2.0), mat, coll)
    add_box("Dorm2F_Water_WS_P1", (w_p1_w, w_door_h, wall_t),
            (w_p1_x, w_pier_y, wz_n - wall_t / 2.0), mat, coll)

    w_lintel_h = room_h - w_door_h           # 0.6
    add_box("Dorm2F_Water_WS_Lintel",
            (wx1 - (wx0 - wall_t), w_lintel_h, wall_t),
            ((wx0 - wall_t + wx1) / 2.0, floor_y + w_door_h + w_lintel_h / 2.0,
             wz_n - wall_t / 2.0), mat, coll)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mat = make_material("DormWall", (0.78, 0.76, 0.71))
    build_room203_shell(scene, mat)
    build_water_shell(scene, mat)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S43_SHELL_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
