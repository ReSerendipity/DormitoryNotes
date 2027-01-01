"""测试：只缩小背侧旧背包连通块（最小 X > 0.18），不碰外套。

目标：把包体从「圆鼓、下坠到腰下」收到肩胛到腰线，宽度/厚度各收 15%，
高度从 z=1.30 往下压 20%。先看背视是否撕裂外套、包底是否还拖。
"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT = ROOT / "reports/archive/hero-quality"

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
pack_verts = set()
for verts in groups.values():
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    xs = [p.x for p in pts]
    ys = [p.y for p in pts]
    zs = [p.z for p in pts]
    if min(xs) <= 0.10:
        continue
    if max(xs) < 0.20 or (min(xs) + max(xs)) * 0.5 < 0.16:
        continue
    if min(zs) < 0.86 or max(zs) > 1.30:
        continue
    if max(ys) < -0.28 or min(ys) > 0.28:
        continue
    pack_verts.update(verts)
print("PACK_VERTS", len(pack_verts))
pts = [body.matrix_world @ mesh.vertices[i].co for i in pack_verts]
print("PACK_BBOX", (min(p.x for p in pts), max(p.x for p in pts)),
      (min(p.y for p in pts), max(p.y for p in pts)),
      (min(p.z for p in pts), max(p.z for p in pts)))

# 世界口径变换，再写回局部
pivot_x, pivot_z = 0.15, 1.30
sx, sy, sz = 0.85, 0.85, 0.80
for vi in pack_verts:
    v = mesh.vertices[vi]
    p = body.matrix_world @ v.co
    p.x = pivot_x + (p.x - pivot_x) * sx
    p.y = p.y * sy
    p.z = pivot_z + (p.z - pivot_z) * sz
    v.co = body.matrix_world.inverted() @ p
mesh.update()

# 渲染背/右后
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.studio_light = "paint.sl"
scene.display.shading.show_shadows = False
scene.display.shading.show_cavity = True
scene.display.shading.cavity_type = "WORLD"
scene.display.shading.color_type = "MATERIAL"
body.data.materials[0].diffuse_color = (0.55, 0.55, 0.55, 1.0)
scene.render.resolution_x = 700
scene.render.resolution_y = 1000
scene.render.image_settings.file_format = "PNG"
scene.view_settings.view_transform = "Standard"
cam_data = bpy.data.cameras.new("Cam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 2.0
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
target = bpy.data.objects.new("Target", None)
scene.collection.objects.link(target)
target.location = Vector((0.10, 0, 0.95))
con = cam.constraints.new("TRACK_TO")
con.target = target
con.track_axis = "TRACK_NEGATIVE_Z"
con.up_axis = "UP_Y"
cam.location = Vector((3.0, 0, 0.95))
scene.render.filepath = str(OUT / "pack-scale-test-back.png")
bpy.ops.render.render(write_still=True)
cam.location = Vector((2.3, -1.8, 1.15))
scene.render.filepath = str(OUT / "pack-scale-test-three-quarter.png")
bpy.ops.render.render(write_still=True)
print("RENDERED pack scale tests")
