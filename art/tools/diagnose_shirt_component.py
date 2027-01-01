"""把新增前片连通块涂红，渲染正面，确认黑色背包是几何还是前片贴图。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"
OUT = ROOT / "reports/archive/hero-quality/shirt-component-red.png"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"
body = bpy.data.objects["hero_body"]
mesh = body.data
parent = list(range(len(mesh.vertices)))
def find(x):
    while parent[x] != x:
        parent[x] = parent[parent[x]]
        x = parent[x]
    return x
def union(a, b):
    ra, rb = find(a), find(b)
    if ra != rb:
        parent[rb] = ra
for e in mesh.edges:
    union(e.vertices[0], e.vertices[1])
groups = {}
for v in mesh.vertices:
    groups.setdefault(find(v.index), []).append(v.index)
print("COMPONENTS", len(groups))
shirt_root = None
for root, verts in groups.items():
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    lo = tuple(min(p[i] for p in pts) for i in range(3))
    hi = tuple(max(p[i] for p in pts) for i in range(3))
    if len(verts) < 400 and hi[2] > 1.2 and lo[2] < 0.9:
        print("CAND", len(verts), tuple(round(x, 3) for x in lo), tuple(round(x, 3) for x in hi))
        shirt_root = root
print("SHIRT_ROOT", shirt_root)
if shirt_root is None:
    raise SystemExit("no shirt component")
shirt = set(groups[shirt_root])
root_by_vertex = {}
for root, verts in groups.items():
    for vi in verts:
        root_by_vertex[vi] = root
color = mesh.color_attributes.new("DiagColor", "BYTE_COLOR", "CORNER")
for poly in mesh.polygons:
    red = any(root_by_vertex[vi] == shirt_root for vi in poly.vertices)
    for li in poly.loop_indices:
        color.data[li].color = (0.9, 0.05, 0.03, 1.0) if red else (0.55, 0.55, 0.55, 1.0)
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "VERTEX"
scene.display.shading.show_shadows = False
scene.render.resolution_x = 700
scene.render.resolution_y = 1000
scene.view_settings.view_transform = "Standard"
cam_data = bpy.data.cameras.new("Cam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 2.0
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
target = bpy.data.objects.new("Target", None)
scene.collection.objects.link(target)
target.location = Vector((-0.15, 0, 0.95))
con = cam.constraints.new("TRACK_TO")
con.target = target
con.track_axis = "TRACK_NEGATIVE_Z"
con.up_axis = "UP_Y"
cam.location = Vector((-3.0, 0, 0.95))
scene.render.filepath = str(OUT)
bpy.ops.render.render(write_still=True)
print("RENDERED", OUT)
