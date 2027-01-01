"""近距离多机位预览 HQ walk 单周期，检查腿是否交叉/打结；只读。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"
OUT = ROOT / "reports/archive/hero-quality/walk-detail"
OUT.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 60
bpy.ops.import_scene.gltf(filepath=str(GLB))
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
all_pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
lo = Vector((min(p.x for p in all_pts), min(p.y for p in all_pts), min(p.z for p in all_pts)))
hi = Vector((max(p.x for p in all_pts), max(p.y for p in all_pts), max(p.z for p in all_pts)))
target = (lo + hi) * 0.5
height = hi.z - lo.z
print("BBOX", tuple(round(v, 4) for v in lo), tuple(round(v, 4) for v in hi), "HEIGHT", round(height, 4))

scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.render.resolution_x = 540
scene.render.resolution_y = 720
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "MATERIAL"
scene.display.shading.show_shadows = True
scene.display.shading.show_cavity = True
if scene.world is None:
    scene.world = bpy.data.worlds.new("PreviewWorld")
scene.world.color = (0.10, 0.11, 0.13)

cam_data = bpy.data.cameras.new("DetailCam")
cam = bpy.data.objects.new("DetailCam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam.data.lens = 55

# 机位：side(-Y 拍右脸)、back(+Y)、face(-X 正对角色正面)、q34 前侧。
views = {
    "side": Vector((0.0, -height * 2.2, height * 0.03)),
    "back": Vector((0.0, height * 2.2, height * 0.03)),
    "face": Vector((-height * 2.2, 0.0, height * 0.03)),
    "q34": Vector((-height * 1.55, -height * 1.55, height * 0.05)),
}

arm.animation_data_create()
action = bpy.data.actions.get("walk")
if action is None:
    raise SystemExit("MISSING walk")
arm.animation_data.action = action
start, end = action.frame_range
print("WALK_RANGE", start, end)
for view_name, offset in views.items():
    cam.location = Vector((target.x, target.y, 0.0)) + offset
    cam.location.z = target.z + offset.z
    direction = target - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    for i in range(12):
        frac = i / 12.0
        frame = int(round(start + (end - start) * frac))
        scene.frame_set(frame)
        bpy.context.view_layer.update()
        scene.render.filepath = str(OUT / f"walk-{view_name}-{i:02d}-f{frame}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDER", scene.render.filepath)
