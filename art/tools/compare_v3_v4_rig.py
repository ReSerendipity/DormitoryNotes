"""比较 v3 与 v4 HQ 骨架的 rest pose，并测试 v3 walk 动作能否直接套到 v4。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
V4 = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"
V3 = ROOT / "assets/art/models/avatar/ai_hero_v3_all.glb"
OUT = ROOT / "reports/archive/hero-quality/v4-with-v3-walk"
OUT.mkdir(parents=True, exist_ok=True)


def import_arm(path: Path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 60
    bpy.ops.import_scene.gltf(filepath=str(path))
    arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    return arm


v4_arm = import_arm(V4)
v4_rest = {b.name: b.matrix_local.copy() for b in v4_arm.data.bones}
v4_meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
v4_pts = [o.matrix_world @ Vector(c) for o in v4_meshes for c in o.bound_box]
v4_lo = Vector((min(p.x for p in v4_pts), min(p.y for p in v4_pts), min(p.z for p in v4_pts)))
v4_hi = Vector((max(p.x for p in v4_pts), max(p.y for p in v4_pts), max(p.z for p in v4_pts)))

v3_arm = import_arm(V3)
v3_rest = {b.name: b.matrix_local.copy() for b in v3_arm.data.bones}
print("COUNTS", len(v4_rest), len(v3_rest), "SAME_NAMES", set(v4_rest) == set(v3_rest))
max_t = 0.0
max_r = 0.0
worst = ""
for name in sorted(set(v4_rest) & set(v3_rest)):
    a = v4_rest[name]
    b = v3_rest[name]
    dt = (a.translation - b.translation).length
    qa = a.to_quaternion()
    qb = b.to_quaternion()
    angle = 2.0 * __import__("math").acos(min(1.0, abs(qa.dot(qb))))
    if dt > max_t:
        max_t = dt
    if angle > max_r:
        max_r = angle
        worst = name
print(f"REST_DIFF max_translation={max_t:.6f}m max_rotation={max_r:.6f}rad worst={worst}")
print("V4_BBOX", tuple(round(v, 3) for v in v4_lo), tuple(round(v, 3) for v in v4_hi))

# 重新导入 v4，保留网格；把 v3 的 walk action 直接挂到 v4 骨架上渲染检查。
v4_arm = import_arm(V4)
v4_meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
pts = [o.matrix_world @ Vector(c) for o in v4_meshes for c in o.bound_box]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
target = (lo + hi) * 0.5
height = hi.z - lo.z

# 从 v3 文件里拿 action，再挂到 v4 armature；action 的 fcurve 只按骨名索引。
with bpy.data.libraries.load(str(V3), link=False) as (data_from, data_to):
    print("V3_ACTIONS", data_from.actions)
    data_to.actions = [name for name in data_from.actions if name == "walk"]
v3_walk = next((a for a in data_to.actions if a is not None), None)
print("LOADED_ACTION", v3_walk.name if v3_walk else None)
if v3_walk:
    v4_arm.animation_data_create()
    v4_arm.animation_data.action = v3_walk
    start, end = v3_walk.frame_range
    print("ACTION_RANGE", start, end)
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
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 55
    for i, frac in enumerate((0.0, 0.17, 0.33, 0.5, 0.67, 0.83)):
        frame = int(round(start + (end - start) * frac))
        scene.frame_set(frame)
        bpy.context.view_layer.update()
        scene.render.filepath = str(OUT / f"v3walk-on-v4-{i + 1}-f{frame}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDER", scene.render.filepath)
