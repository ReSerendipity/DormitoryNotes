"""S09 教学楼外壳预览：南立面正交 / 东南 45° / 仰视 三张。

用法（无头）：

    blender -b --factory-startup -P art/tools/render_teach_previews.py -- \
        --models assets/art/models/teach --out reports/archive/blender-migration/previews/S09

把 6 个 glb 按 build_teach.py 的 pivot 落回教学楼局部坐标后再渲染
（glb 坐标 = 局部坐标 − pivot；Blender 导入映射 glTF(x,y,z) → Blender(x,−z,y)）。
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy
from mathutils import Vector

PIVOT = {
    "teach_shell_south": (-14.0, 0.0, -54.146),
    "teach_shell_north": (-14.0, 0.0, -65.85),
    "teach_shell_east": (-2.146, 0.0, -60.0),
    "teach_shell_west": (-25.854, 0.0, -60.0),
    "teach_slab_edges": (-14.0, 2.99, -60.0),
    "teach_canopy": (-14.0, 0.0, -58.62),
}


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--models", required=True)
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def scene_bbox() -> tuple[Vector, Vector]:
    deps = bpy.context.evaluated_depsgraph_get()
    pts = []
    for obj in bpy.data.objects:
        if obj.type != "MESH":
            continue
        ev = obj.evaluated_get(deps)
        me = ev.to_mesh()
        for v in me.vertices:
            pts.append(ev.matrix_world @ v.co)
        ev.to_mesh_clear()
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def main() -> int:
    args = parse_args()
    models = os.path.abspath(args.models)
    out_dir = os.path.abspath(args.out)
    os.makedirs(out_dir, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    for stem, (px, py, pz) in PIVOT.items():
        before = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath=os.path.join(models, stem + ".glb"))
        new = [o for o in bpy.data.objects if o not in before]
        # glb = 局部 − pivot，且 glTF→Blender 为 (x, −z, y)：平移量 = (px, −pz, py)
        delta = Vector((px, -pz, py))
        for ob in new:
            if ob.type == "MESH":
                for v in ob.data.vertices:
                    v.co += delta
                ob.data.update()
            else:
                ob.location += delta

    mn, mx = scene_bbox()
    center = (mn + mx) / 2.0
    print(f"BBOX {mn.x:.3f},{mn.y:.3f},{mn.z:.3f} .. {mx.x:.3f},{mx.y:.3f},{mx.z:.3f}")

    scene.render.engine = "CYCLES"
    scene.cycles.samples = 64
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1600
    scene.render.resolution_y = 900
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False

    world = bpy.data.worlds.new("TeachPreviewWorld")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.68, 0.76, 1.0)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.85
    scene.world = world

    sun_data = bpy.data.lights.new("Sun", type="SUN")
    sun_data.energy = 3.2
    sun_data.angle = math.radians(3.0)
    sun = bpy.data.objects.new("Sun", sun_data)
    sun.rotation_euler = (math.radians(52), math.radians(8), math.radians(-38))
    scene.collection.objects.link(sun)

    fill_data = bpy.data.lights.new("Fill", type="SUN")
    fill_data.energy = 0.9
    fill = bpy.data.objects.new("Fill", fill_data)
    fill.rotation_euler = (math.radians(66), 0.0, math.radians(150))
    scene.collection.objects.link(fill)

    cam_data = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    def look_at(point: Vector, target: Vector) -> None:
        cam.location = point
        cam.rotation_euler = (target - point).to_track_quat("-Z", "Y").to_euler()

    def shoot(name: str) -> None:
        scene.render.filepath = os.path.join(out_dir, name + ".png")
        bpy.ops.render.render(write_still=True)
        print(f"PREVIEW {scene.render.filepath}")

    # 1) 南立面正正交（从 +z_local 一侧看，即 Blender −Y 方向）
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 32.0
    cam.rotation_mode = "XYZ"
    cam.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    cam.location = Vector((center.x, mn.y - 60.0, center.z))
    shoot("S09-south-ortho")

    # 2) 东南 45°
    cam_data.type = "PERSP"
    cam_data.lens = 52.0
    d = 46.0
    look_at(Vector((center.x + d * 0.72, mn.y - d * 0.72, center.z + 9.0)), center)
    shoot("S09-south-east-45")

    # 3) 仰视（地面附近抬头看南立面）
    cam_data.lens = 35.0
    look_at(Vector((center.x + 9.0, mn.y - 9.0, 0.7)),
            Vector((center.x - 4.0, mn.y + 8.0, 16.0)))
    shoot("S09-low-angle")

    print(f"DONE previews=3")
    return 0


if __name__ == "__main__":
    sys.exit(main())


