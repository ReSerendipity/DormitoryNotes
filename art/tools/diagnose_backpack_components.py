"""诊断：把 +X 背部、Hips/Chest/Spine 支配的连通块标红，确认背包范围。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT = ROOT / "reports/archive/hero-quality/backpack-components.png"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"
bpy.context.view_layer.update()

body = bpy.data.objects["hero_body"]
head = bpy.data.objects["hero_head"]
head.hide_render = True
mesh = body.data
mesh.calc_loop_triangles()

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
name_by_index = {vg.index: vg.name for vg in body.vertex_groups}

selected_roots = set()
for root, verts in groups.items():
    weights = {}
    for vi in verts:
        v = mesh.vertices[vi]
        if not v.groups:
            continue
        g = max(v.groups, key=lambda x: x.weight)
        name = name_by_index.get(g.group, "?")
        weights[name] = weights.get(name, 0.0) + g.weight
    top = max(weights.items(), key=lambda kv: kv[1])[0] if weights else ""
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    cx = (lo.x + hi.x) * 0.5
    cz = (lo.z + hi.z) * 0.5
    if top in {"Hips", "Spine", "Chest"} and cx > 0.04 and 0.80 < cz < 1.34:
        selected_roots.add(root)
        print(f"SELECT root={root} faces? verts={len(verts)} top={top} bbox=({lo.x:.3f},{lo.y:.3f},{lo.z:.3f})-({hi.x:.3f},{hi.y:.3f},{hi.z:.3f})")

# 生成两张材质：灰体 + 红色背包
body.data.materials.clear()
gray = bpy.data.materials.new("Diag_Gray")
gray.use_nodes = True
gray.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.18, 0.18, 0.18, 1)
red = bpy.data.materials.new("Diag_Red")
red.use_nodes = True
bsdf = red.node_tree.nodes["Principled BSDF"]
bsdf.inputs["Base Color"].default_value = (0.8, 0.02, 0.02, 1)
bsdf.inputs["Emission Color"].default_value = (0.5, 0.0, 0.0, 1)
bsdf.inputs["Emission Strength"].default_value = 0.5
body.data.materials.append(gray)
body.data.materials.append(red)

# 每个三角按 root 设置材质索引
for tri in mesh.loop_triangles:
    r = find(tri.vertices[0])
    mesh.polygons[tri.polygon_index].material_index = 1 if r in selected_roots else 0

# 相机：背面 +X
cam_data = bpy.data.cameras.new("Cam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 1.9
cam = bpy.data.objects.new("Cam", cam_data)
bpy.context.scene.collection.objects.link(cam)
bpy.context.scene.camera = cam
target = bpy.data.objects.new("Target", None)
bpy.context.scene.collection.objects.link(target)
target.location = Vector((0, 0, 0.9))
con = cam.constraints.new("TRACK_TO")
con.target = target
con.track_axis = "TRACK_NEGATIVE_Z"
con.up_axis = "UP_Y"
cam.location = Vector((3.0, 0, 0.9))

scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 700
scene.render.resolution_y = 900
scene.render.image_settings.file_format = "PNG"
scene.view_settings.view_transform = "Standard"
scene.world = bpy.data.worlds.new("W")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.05, 0.05, 0.05, 1)
scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 1.0

for name, loc, energy in [("K", (-3, -3, 3), 400), ("F", (3, -2, 2), 200)]:
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy
    data.size = 3
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = Vector(loc)
    obj.rotation_euler = (Vector((0, 0, 0.9)) - obj.location).to_track_quat("-Z", "Y").to_euler()

scene.render.filepath = str(OUT)
bpy.ops.render.render(write_still=True)
print("RENDERED", OUT, "selected", len(selected_roots))
