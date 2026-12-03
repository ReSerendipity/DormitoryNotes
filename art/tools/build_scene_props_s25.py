"""S25：校园前区三件静态道具（停车场轿车 / 公告栏 / 单杠）。

把 `CampusSpike.BuildSceneContent` 里 19 处 `GeometryKit.Box` 收成 3 件 GLB：
- `site_car`：7 台同款车共用一件，车身 mesh 独立（运行期按 CarBody{i} 换色）；
- `site_board`：公告栏（面/框/三张纸）；
- `site_bars`：单杠（两柱一横杆，单 mesh）。

坐标：全部按 Godot (X, Y, Z) 书写，写入 Blender 时转 (X, -Z, Y)；pivot 在落地中心。
材质：每件 mesh 单材质，名字 = 运行期共享 Solid 名（AUD-541 靠 MaterialOverride 换回缓存实例）。

用法：
    blender -b --factory-startup -P art/tools/build_scene_props_s25.py -- \
        --out art/src/site/site_scene_props.blend
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy
from mathutils import Vector

MATS = {
    "CarBody": (0.50, 0.48, 0.45),
    "CarGlass": (0.10, 0.12, 0.15),
    "CarTrim": (0.06, 0.06, 0.07),
    "CarPlate": (0.92, 0.92, 0.90),
    "BoardFace": (0.16, 0.20, 0.24),
    "BoardFrame": (0.30, 0.25, 0.18),
    "BoardPaperWhite": (0.93, 0.92, 0.88),
    "BoardPaperAged": (0.87, 0.83, 0.70),
    "BarsMetal": (0.36, 0.38, 0.40),
}


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S25 scene prop kit.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    bsdf.inputs["Metallic"].default_value = 0.0
    return mat


def finish(ob: bpy.types.Object, coll: bpy.types.Collection, mat,
           bevel: float = 0.0) -> bpy.types.Object:
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if bevel > 0.0:
        mod = ob.modifiers.new("bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 1
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


def add_box(name: str, size, center, mat, coll, bevel: float = 0.0,
            rot_x: float = 0.0) -> bpy.types.Object:
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    ob.rotation_euler = (rot_x, 0.0, 0.0)
    return finish(ob, coll, mat, bevel)


def add_cyl_x(name: str, radius: float, depth: float, center, mat,
              coll) -> bpy.types.Object:
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=radius, depth=depth,
                                        location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.rotation_euler = (0.0, math.radians(90.0), 0.0)
    return finish(ob, coll, mat)


def join_as(objs, name: str) -> bpy.types.Object:
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    joined = bpy.context.object
    joined.name = name
    joined.data.name = name + "_mesh"
    return joined


def build_car(scene: bpy.types.Scene) -> None:
    coll = bpy.data.collections.new("site_car")
    scene.collection.children.link(coll)
    mats = {n: make_material(n, MATS[n]) for n in
            ("CarBody", "CarGlass", "CarTrim", "CarPlate")}

    body = [
        add_box("body_lower", (1.82, 0.58, 4.15), (0, 0.60, 0), mats["CarBody"], coll, 0.06),
        add_box("body_cabin", (1.58, 0.58, 2.05), (0, 1.17, -0.18), mats["CarBody"], coll, 0.10),
    ]
    join_as(body, "CarBody")

    glass = [
        add_box("glass_front", (1.40, 0.52, 0.05), (0, 1.17, 0.86), mats["CarGlass"], coll,
                rot_x=math.radians(-24)),
        add_box("glass_rear", (1.40, 0.46, 0.05), (0, 1.17, -1.18), mats["CarGlass"], coll,
                rot_x=math.radians(24)),
        add_box("glass_side_l", (0.03, 0.40, 1.40), (-0.795, 1.18, -0.18), mats["CarGlass"], coll),
        add_box("glass_side_r", (0.03, 0.40, 1.40), (0.795, 1.18, -0.18), mats["CarGlass"], coll),
    ]
    join_as(glass, "CarGlass")

    trim = []
    for x in (-0.90, 0.90):
        for z in (-1.38, 1.38):
            trim.append(add_cyl_x(f"wheel_{x:+.0f}_{z:+.0f}", 0.30, 0.22,
                                  (x, 0.30, z), mats["CarTrim"], coll))
        trim.append(add_box(f"door_seam_{x:+.0f}", (0.012, 0.48, 0.03),
                            (x * 1.01, 0.60, -0.15), mats["CarTrim"], coll))
        trim.append(add_box(f"mirror_{x:+.0f}", (0.18, 0.08, 0.10),
                            (x * 1.10, 1.02, 0.62), mats["CarTrim"], coll))
    join_as(trim, "CarTrim")

    plate = add_box("plate", (0.55, 0.16, 0.03), (0, 0.50, -2.09),
                    mats["CarPlate"], coll)
    join_as([plate], "CarPlate")


def build_board(scene: bpy.types.Scene) -> None:
    coll = bpy.data.collections.new("site_board")
    scene.collection.children.link(coll)
    mats = {n: make_material(n, MATS[n]) for n in
            ("BoardFace", "BoardFrame", "BoardPaperWhite", "BoardPaperAged")}

    face = add_box("face", (4.4, 2.2, 0.25), (0, 1.8, 0.05), mats["BoardFace"], coll, 0.02)
    join_as([face], "BoardFace")

    frame = [
        add_box("frame", (4.7, 2.5, 0.20), (0, 1.8, 0), mats["BoardFrame"], coll, 0.02),
        add_box("roof", (5.0, 0.15, 0.80), (0, 3.15, 0.20), mats["BoardFrame"], coll, 0.02),
        add_box("post_l", (0.20, 1.20, 0.20), (-1.8, 0.60, 0), mats["BoardFrame"], coll),
        add_box("post_r", (0.20, 1.20, 0.20), (1.8, 0.60, 0), mats["BoardFrame"], coll),
    ]
    join_as(frame, "BoardFrame")

    white = [
        add_box("paper_0", (0.60, 0.80, 0.02), (-1.2, 1.9, 0.19), mats["BoardPaperWhite"], coll),
        add_box("paper_2", (0.60, 0.80, 0.02), (1.2, 1.9, 0.19), mats["BoardPaperWhite"], coll),
    ]
    join_as(white, "BoardPaperWhite")
    aged = add_box("paper_1", (0.60, 0.80, 0.02), (0, 1.9, 0.19),
                   mats["BoardPaperAged"], coll)
    join_as([aged], "BoardPaperAged")


def build_bars(scene: bpy.types.Scene) -> None:
    coll = bpy.data.collections.new("site_bars")
    scene.collection.children.link(coll)
    mat = make_material("BarsMetal", MATS["BarsMetal"])
    parts = [
        add_box("post_l", (0.12, 1.50, 0.12), (-0.4, 0.75, 0), mat, coll),
        add_box("post_r", (0.12, 1.50, 0.12), (0.4, 0.75, 0), mat, coll),
        add_box("bar", (1.50, 0.09, 0.09), (0, 1.50, 0), mat, coll),
    ]
    join_as(parts, "BarsMetal")


def print_stats(scene: bpy.types.Scene, name: str) -> None:
    coll = bpy.data.collections[name]
    total_v = sum(len(o.data.vertices) for o in coll.objects)
    total_t = sum(len(o.data.loop_triangles) for o in coll.objects)
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for ob in coll.objects:
        for corner in ob.bound_box:
            w = ob.matrix_world @ Vector(corner)
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    print(f"S25_PROP {name} meshes={len(coll.objects)} verts={total_v} tris={total_t} "
          f"aabb_min=({lo.x:.3f},{lo.y:.3f},{lo.z:.3f}) "
          f"aabb_max=({hi.x:.3f},{hi.y:.3f},{hi.z:.3f})")


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    build_car(scene)
    build_board(scene)
    build_bars(scene)
    for name in ("site_car", "site_board", "site_bars"):
        print_stats(scene, name)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S25_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
