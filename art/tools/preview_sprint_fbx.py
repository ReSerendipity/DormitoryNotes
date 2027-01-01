"""预览 v4 sprint FBX 的姿态与包围盒；只读，不改资产。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
FBX = ROOT / "assets/art/raw/ai_hero_v4_sprint.fbx"
OUT = ROOT / "reports/archive/hero-quality/sprint-fbx-preview"
OUT.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 60
bpy.ops.import_scene.fbx(filepath=str(FBX), automatic_bone_orientation=True)
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
print("ARM", arm.name, "MESHES", [(o.name, len(o.data.vertices), len(o.data.polygons)) for o in meshes])
all_pts = []
for o in meshes:
    for corner in o.bound_box:
        all_pts.append(o.matrix_world @ Vector(corner))
lo = Vector((min(p.x for p in all_pts), min(p.y for p in all_pts), min(p.z for p in all_pts)))
hi = Vector((max(p.x for p in all_pts), max(p.y for p in all_pts), max(p.z for p in all_pts)))
print("BBOX", tuple(round(v, 4) for v in lo), tuple(round(v, 4) for v in hi), "SIZE", tuple(round(v, 4) for v in (hi - lo)))

action = bpy.data.actions[0]
arm.animation_data_create()
arm.animation_data.action = action
start, end = action.frame_range
print("ACTION", action.name, start, end)
for bone_name in ("Hips", "Spine", "Left_Foot", "Right_Foot", "Left_Toes", "Right_Toes"):
    bone = arm.pose.bones.get(bone_name)
    if bone is None:
        print("MISSING", bone_name)
        continue
    pts = []
    for i in range(61):
        frame = start + (end - start) * i / 60
        bpy.context.scene.frame_set(int(round(frame)))
        bpy.context.view_layer.update()
        pts.append(bone.matrix.translation.copy())
    mins = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    maxs = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    print("BONE", bone_name, "MIN", tuple(round(v, 4) for v in mins), "MAX", tuple(round(v, 4) for v in maxs), "RANGE", tuple(round(v, 4) for v in (maxs - mins)))

scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.render.resolution_x = 540
scene.render.resolution_y = 720
scene.render.film_transparent = False
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "MATERIAL"
scene.display.shading.show_shadows = True
scene.display.shading.show_cavity = True
if scene.world is None:
    scene.world = bpy.data.worlds.new("SprintWorld")
scene.world.color = (0.12, 0.13, 0.15)

cam_data = bpy.data.cameras.new("SprintCam")
cam = bpy.data.objects.new("SprintCam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
target = (lo + hi) * 0.5
height = hi.z - lo.z
cam.location = (target.x - height * 2.4, target.y + 0.2, target.z + height * 0.08)
direction = target - cam.location
cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
cam.data.lens = 55

for idx, frac in enumerate((0.0, 0.16, 0.33, 0.5, 0.66, 0.83)):
    frame = int(round(start + (end - start) * frac))
    scene.frame_set(frame)
    bpy.context.view_layer.update()
    scene.render.filepath = str(OUT / f"sprint-{idx + 1}-f{frame}.png")
    bpy.ops.render.render(write_still=True)
    print("RENDER", scene.render.filepath)
