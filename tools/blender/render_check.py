"""快速渲染：检查 Tripo 重贴图 FBX 在 Blender 里的姿态是否正常。

blender -b --factory-startup --python tools/blender/render_check.py -- <fbx> <out_dir> [frame]
"""
import os
import sys

import bpy
from mathutils import Vector

argv = sys.argv
argv = argv[argv.index("--") + 1 :] if "--" in argv else []
in_fbx, out_dir = argv[0], argv[1]
frame = int(argv[2]) if len(argv) > 2 else 1

bpy.ops.wm.read_factory_settings(use_empty=True)
if in_fbx.lower().endswith((".glb", ".gltf")):
    bpy.ops.import_scene.gltf(filepath=in_fbx)
else:
    bpy.ops.import_scene.fbx(filepath=in_fbx)
os.makedirs(out_dir, exist_ok=True)

scene = bpy.context.scene
scene.frame_set(frame)

# 场景尺度
depsgraph = bpy.context.evaluated_depsgraph_get()
pts = []
for obj in bpy.data.objects:
    if obj.type != "MESH":
        continue
    ev = obj.evaluated_get(depsgraph)
    me = ev.to_mesh()
    for v in me.vertices:
        pts.append(ev.matrix_world @ v.co)
    ev.to_mesh_clear()
if pts:
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    print("EVAL_BBOX min=", tuple(round(x, 3) for x in mn), "max=", tuple(round(x, 3) for x in mx))
    center = (mn + mx) / 2
    size = max((mx - mn).x, (mx - mn).y, (mx - mn).z)
else:
    center = Vector((0, 0, 0))
    size = 1.0

cam_data = bpy.data.cameras.new("Cam")
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam

sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", type="SUN"))
sun.data.energy = 3.0
sun.rotation_euler = (0.9, 0.0, 0.6)
scene.collection.objects.link(sun)
scene.world = bpy.data.worlds.new("W")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.6

scene.render.resolution_x = 480
scene.render.resolution_y = 640
scene.render.film_transparent = False

views = {"front": (0, -1), "side": (1, 0), "back": (0, 1)}
for name, (dx, dy) in views.items():
    cam.location = center + Vector((dx * size * 1.6, dy * size * 1.6, size * 0.05))
    direction = center - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(out_dir, f"check_{name}.png")
    bpy.ops.render.render(write_still=True)
    print("RENDER", scene.render.filepath)
