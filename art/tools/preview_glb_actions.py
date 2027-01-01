"""侧视预览指定 GLB 的动作；用于比较 v3 走路与 v4 现有走路。"""
from __future__ import annotations

import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = Path(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv else ROOT / "assets/art/models/avatar/ai_hero_v3_all.glb"
TAG = sys.argv[sys.argv.index("--") + 2] if "--" in sys.argv and len(sys.argv) > sys.argv.index("--") + 2 else "v3"
CLIPS = sys.argv[sys.argv.index("--") + 3].split(",") if "--" in sys.argv and len(sys.argv) > sys.argv.index("--") + 3 else ["walk", "run"]
OUT = ROOT / "reports/archive/hero-quality" / f"locomotion-{TAG}"
OUT.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 60
bpy.ops.import_scene.gltf(filepath=str(GLB))
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
target = (lo + hi) * 0.5
height = hi.z - lo.z
print("ASSET", GLB.name, "ARM", arm.name, "BONES", len(arm.data.bones), "BBOX", tuple(round(v, 3) for v in lo), tuple(round(v, 3) for v in hi))

scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.render.resolution_x = 480
scene.render.resolution_y = 720
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "MATERIAL"
scene.display.shading.show_shadows = True
scene.display.shading.show_cavity = True
if scene.world is None:
    scene.world = bpy.data.worlds.new("PreviewWorld")
scene.world.color = (0.10, 0.11, 0.13)

cam_data = bpy.data.cameras.new("SideCam")
cam = bpy.data.objects.new("SideCam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam.location = (target.x, target.y - height * 2.5, target.z + height * 0.02)
direction = target - cam.location
cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
cam.data.lens = 55

arm.animation_data_create()
for clip_name in CLIPS:
    action = bpy.data.actions.get(clip_name)
    if action is None:
        print("MISSING", clip_name, "ACTIONS", sorted(a.name for a in bpy.data.actions))
        continue
    arm.animation_data.action = action
    start, end = action.frame_range
    for i, frac in enumerate((0.0, 0.17, 0.33, 0.5, 0.67, 0.83)):
        frame = int(round(start + (end - start) * frac))
        scene.frame_set(frame)
        bpy.context.view_layer.update()
        scene.render.filepath = str(OUT / f"{clip_name}-{i + 1}-f{frame}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDER", scene.render.filepath)
