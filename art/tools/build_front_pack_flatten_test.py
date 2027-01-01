"""测试：把胸前重复背包压扁成「棉服前片」，不删洞、不补平板。

思路：前侧背包是独立连通域，保留主体 3 个大块，沿 X 压到 25% 厚度，
换白色材质；背带/提手/小袋等碎件删除。先看正面/三分之四是否读成外套前襟。
"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT_DIR = ROOT / "reports/archive/hero-quality"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"
body = bpy.data.objects["hero_body"]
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

front = []
for verts in groups.values():
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    xs = [p.x for p in pts]
    ys = [p.y for p in pts]
    zs = [p.z for p in pts]
    if max(xs) >= -0.10 or min(xs) > -0.18:
        continue
    if max(zs) < 0.74 or min(zs) > 1.36:
        continue
    if max(ys) < -0.28 or min(ys) > 0.28:
        continue
    front.append((len(verts), verts, (min(xs), max(xs))))
front.sort(reverse=True)
print("FRONT components", len(front))
for row in front[:10]:
    print("  ", row[0], row[2])

# 保留 >=500 顶点的主壳/侧片；其余背带/提手/小袋删除
keep_roots = {id(v) for n, v, _ in front if n >= 500}
keep_verts = set()
drop_verts = set()
for n, verts, _ in front:
    (keep_verts if n >= 500 else drop_verts).update(verts)
print("KEEP", len(keep_verts), "DROP", len(drop_verts))

# 删除碎件
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="DESELECT")
bpy.ops.object.mode_set(mode="OBJECT")
for vi in drop_verts:
    mesh.vertices[vi].select = True
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.delete(type="VERT")
bpy.ops.object.mode_set(mode="OBJECT")
mesh = body.data
# 重新算 keep（删除后索引变了）：按位置 x<-0.10 且 z 范围筛所有顶点
keep_verts = set()
for v in mesh.vertices:
    p = body.matrix_world @ v.co
    if p.x < -0.10 and 0.74 < p.z < 1.36 and abs(p.y) < 0.28:
        keep_verts.add(v.index)
print("AFTER_DELETE_KEEP", len(keep_verts))

# 压扁到 25% 厚度，pivot 取胸平面
pivot_world = -0.145
pivot_local = pivot_world / 1.7001
for vi in keep_verts:
    v = mesh.vertices[vi]
    v.co.x = pivot_local + (v.co.x - pivot_local) * 0.25

# 换白色材质：新建 slot，把这些顶点所在面赋给 slot
white = bpy.data.materials.new("ChestWhite")
white.diffuse_color = (0.82, 0.83, 0.86, 1.0)
body.data.materials.append(white)
slot = len(body.data.materials) - 1
for poly in mesh.polygons:
    if all(vi in keep_verts for vi in poly.vertices):
        poly.material_index = slot

# 身体其余部分给灰色（Workbench MATERIAL 色）
body.data.materials[0].diffuse_color = (0.55, 0.55, 0.55, 1.0)

scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.studio_light = "paint.sl"
scene.display.shading.show_shadows = False
scene.display.shading.show_cavity = True
scene.display.shading.cavity_type = "WORLD"
scene.display.shading.color_type = "MATERIAL"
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
target.location = Vector((-0.05, 0, 0.95))
con = cam.constraints.new("TRACK_TO")
con.target = target
con.track_axis = "TRACK_NEGATIVE_Z"
con.up_axis = "UP_Y"
cam.location = Vector((-3.0, 0, 0.95))
scene.render.filepath = str(OUT_DIR / "front-pack-flatten-front.png")
bpy.ops.render.render(write_still=True)
cam.location = Vector((-2.2, -2.0, 1.05))
scene.render.filepath = str(OUT_DIR / "front-pack-flatten-three-quarter.png")
bpy.ops.render.render(write_still=True)
print("RENDERED flatten tests")
