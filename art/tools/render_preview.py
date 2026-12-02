"""GLB 预览渲染：前 / 侧 / 斜 45° 三视角 800x800（S00 起各会话通用）。

用法（无头）：

    blender -b --factory-startup -P art/tools/render_preview.py -- \
        <model.glb> <out_dir> [--yaw 0,90]

输出 out_dir/preview_{front,side,iso}.png；多 yaw 时追加 _yaw000 等后缀。
"""
from __future__ import annotations

import math
import os
import sys

import bpy
from mathutils import Vector


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if len(argv) < 2:
        raise SystemExit("用法: render_preview.py -- <model.glb> <out_dir> [--yaw 0,90]")
    yaws = [0.0]
    rest = argv[2:]
    for i, arg in enumerate(rest):
        if arg == "--yaw" and i + 1 < len(rest):
            yaws = [float(x) for x in rest[i + 1].split(",") if x.strip()]
    return argv[0], argv[1], yaws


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
    if not pts:
        return Vector((0, 0, 0)), Vector((0, 0, 0))
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def main() -> int:
    src, out_dir, yaws = parse_args()
    # 必须转绝对路径：本脚本常以 --factory-startup 运行（无打开的 blend），
    # Blender 对相对渲染路径会按 C:\ 解析，图会落到仓库外（S00 实测踩过）。
    src = os.path.abspath(src)
    out_dir = os.path.abspath(out_dir)
    os.makedirs(out_dir, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=src)
    roots = [o for o in bpy.data.objects if o.parent is None]

    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except Exception:  # noqa: BLE001
        scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 800
    scene.render.resolution_y = 800
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"

    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.72, 0.74, 0.78, 1.0)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.7
    scene.world = world

    sun_data = bpy.data.lights.new("Sun", type="SUN")
    sun_data.energy = 3.5
    sun = bpy.data.objects.new("Sun", sun_data)
    sun.rotation_euler = (math.radians(55), 0.0, math.radians(35))
    scene.collection.objects.link(sun)

    cam_data = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    # glTF 资产正面为 -Z；导入 Blender 后映射为 +Y（glTF(x,y,z)->Blender(x,-z,y)）。
    # 因此相机放在 +Y 才能看到正面（旧版放在 -Y 实际拍的是背面）。
    for yaw in yaws:
        for obj in roots:
            # glTF 导入的对象默认是 QUATERNION 模式，直接写 rotation_euler 无效。
            obj.rotation_mode = "XYZ"
            obj.rotation_euler.z = math.radians(yaw)
        bpy.context.view_layer.update()
        mn, mx = scene_bbox()
        center = (mn + mx) / 2.0
        size = max((mx - mn).x, (mx - mn).y, (mx - mn).z, 0.5)
        d = size * 2.2
        views = {
            "front": Vector((0.0, d, size * 0.25)),
            "side": Vector((d, 0.0, size * 0.25)),
            "iso": Vector((d * 0.72, d * 0.72, d * 0.55)),
        }
        suffix = "" if len(yaws) == 1 and abs(yaw) < 1e-6 else f"_yaw{int(round(yaw)):03d}"
        for name, offset in views.items():
            cam.location = center + offset
            direction = center - cam.location
            cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
            scene.render.filepath = os.path.join(
                out_dir, f"preview_{name}{suffix}.png")
            bpy.ops.render.render(write_still=True)
            print(f"PREVIEW {scene.render.filepath}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
