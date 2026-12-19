"""C 近景细作：宿舍楼正立面（z=-79 朝 +Z）外露管线 / 入口台阶 / 入口两侧扶手栏杆。

世界坐标（campus 根 0 偏移，与 facade_name_plaques.glb 同口径）；节点名 DormDress_*，
运行期 CampusSpike.BuildDormDressing 按名前缀换回 GeometryKit 共享材质（零碰撞纯视觉）。

用法：
    blender -b --factory-startup -P art/tools/build_site_dressing.py -- --out art/src/site/site_dressing.blend
    blender -b art/src/site/site_dressing.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only dorm_dressing --no-tex
（另需写 assets/art/models/site/dorm_dressing.colliders.json：{"units":"m","boxes":[]}）
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build dorm dressing GLB source kit.")
    ap.add_argument("--out", required=True, help="output .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.85
    return mat


def add_box(name, size, center, mat, coll) -> bpy.types.Object:
    """Godot box -> Blender (x,-z,y)；location 留在节点，scale 烘进网格。"""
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


def build(scene):
    coll = bpy.data.collections.new("dorm_dressing")
    scene.collection.children.link(coll)
    mat = make_material("DormDress", (0.45, 0.45, 0.44))
    z_wall = -79.0

    # ── 1. 入口台阶（门洞 x∈[7.4,8.6] 中心 x=8；广场地面顶 ≈0.03）──
    # 上层平台顶 y=0.13（z -78.975..-78.425），下层踏步顶 y=0.075（z -78.425..-78.125）
    add_box("DormDress_Step_Landing", (1.70, 0.10, 0.55), (8.0, 0.08, -78.70), mat, coll)
    add_box("DormDress_Step_Lower", (2.00, 0.06, 0.30), (8.0, 0.045, -78.275), mat, coll)

    # ── 2. 入口两侧扶手栏杆（x=7.15 / 8.85；z -78.85..-76.85）──
    for side, x in (("L", 7.15), ("R", 8.85)):
        for i, z in enumerate((-78.85, -77.85, -76.85)):
            add_box(f"DormDress_Rail_{side}_Post_{i}", (0.045, 0.92, 0.045), (x, 0.46, z), mat, coll)
        add_box(f"DormDress_Rail_{side}_Top", (0.06, 0.06, 2.16), (x, 0.95, -77.85), mat, coll)
        add_box(f"DormDress_Rail_{side}_Mid", (0.04, 0.04, 2.06), (x, 0.55, -77.85), mat, coll)

    # ── 3. 南立面外露管线：线槽沿墙 y≈1.30（墙裙上、1F 窗台 1.54 下）──
    zc = z_wall + 0.045  # 贴墙外凸 0.07 深线槽的中心
    add_box("DormDress_Trunk_H", (16.6, 0.065, 0.05), (17.3, 1.30, zc), mat, coll)       # x 9.0..25.6
    add_box("DormDress_Trunk_H2", (16.6, 0.045, 0.04), (17.3, 1.38, zc), mat, coll)      # 第二根细管
    add_box("DormDress_Trunk_V", (0.065, 1.18, 0.05), (25.55, 0.71, zc), mat, coll)      # 转角下地竖槽 y 0.12..1.30
    add_box("DormDress_Trunk_V2", (0.065, 2.20, 0.05), (9.05, 2.42, zc), mat, coll)      # 左端上行竖槽到 1F 窗顶上方
    # 接线盒（横跨线槽，略外凸）
    add_box("DormDress_Junc_A", (0.30, 0.38, 0.11), (13.0, 1.32, z_wall + 0.075), mat, coll)
    add_box("DormDress_Junc_B", (0.30, 0.38, 0.11), (21.0, 1.32, z_wall + 0.075), mat, coll)
    # 电表箱（稍大，挂 1F 窗间墙 z 面）
    add_box("DormDress_Meter", (0.42, 0.55, 0.14), (18.6, 1.42, z_wall + 0.08), mat, coll)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    build(scene)
    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("SITE_DRESSING_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())