"""诊断：从身体背面复制一块外套壳，镜像到胸前，补掉「胸前重复背包」删除后的洞。

角色朝 -X，背侧 +X。取背侧 x∈[0.05,0.14]、|y|<0.20、z∈[0.80,1.34] 且法线朝 +X
的外套面，镜像到 x'=-x-0.05，作为胸前补片；先只渲染候选面，不改正式资产。
"""
from __future__ import annotations

from pathlib import Path

import bpy
import bmesh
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

# 先删除胸前重复背包（同 diagnose_front_pack_by_x.py 口径）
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
sel_verts = set()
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
    sel_verts.update(verts)
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="DESELECT")
bpy.ops.object.mode_set(mode="OBJECT")
for vi in sel_verts:
    mesh.vertices[vi].select = True
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.delete(type="VERT")
bpy.ops.object.mode_set(mode="OBJECT")
mesh = body.data
mesh.calc_loop_triangles()
print("FRONT_PACK_DELETED", len(sel_verts))

selected = []
for poly in mesh.polygons:
    c = poly.center
    n = poly.normal
    # 网格对象带 1.7001 缩放的 matrix_world；这里用局部坐标阈值（世界/1.7001）。
    if 0.059 < c.x < 0.138 and abs(c.y) < 0.129 and 0.471 < c.z < 0.791 and n.x > 0.10:
        selected.append(poly.index)
print("BACK_PATCH faces", len(selected))
pts = [mesh.vertices[vi].co for pi in selected for vi in mesh.polygons[pi].vertices]
if pts:
    print("BACK_PATCH bbox",
          (min(p.x for p in pts), max(p.x for p in pts)),
          (min(p.y for p in pts), max(p.y for p in pts)),
          (min(p.z for p in pts), max(p.z for p in pts)))

# 复制一份补片对象
patch_mesh = mesh.copy()
patch = bpy.data.objects.new("ChestPatchDiag", patch_mesh)
bpy.context.scene.collection.objects.link(patch)
patch.matrix_world = body.matrix_world.copy()
bm = bmesh.new()
bm.from_mesh(patch_mesh)
bm.faces.ensure_lookup_table()
keep = set(selected)
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in keep], context="FACES")
bm.to_mesh(patch_mesh)
bm.free()
# 镜像 X 并前移
for v in patch_mesh.vertices:
    v.co.x = -v.co.x - 0.055 / 1.7001
# 翻转法线（镜像会翻面）
bm = bmesh.new()
bm.from_mesh(patch_mesh)
bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
bm.to_mesh(patch_mesh)
bm.free()
patch_mesh.update()
print("PATCH verts", len(patch_mesh.vertices), "faces", len(patch_mesh.polygons))

# 材质：补片给红色，身体灰色，看覆盖范围
red = bpy.data.materials.new("PatchRed")
red.diffuse_color = (0.8, 0.08, 0.06, 1.0)
patch.data.materials.clear()
patch.data.materials.append(red)
body.color = (0.55, 0.55, 0.55, 1.0)
# Workbench 用材质色
bpy.context.scene.display.shading.color_type = "MATERIAL"

cam_data = bpy.data.cameras.new("Cam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 2.0
cam = bpy.data.objects.new("Cam", cam_data)
bpy.context.scene.collection.objects.link(cam)
bpy.context.scene.camera = cam
target = bpy.data.objects.new("Target", None)
bpy.context.scene.collection.objects.link(target)
target.location = Vector((-0.05, 0, 0.95))
con = cam.constraints.new("TRACK_TO")
con.target = target
con.track_axis = "TRACK_NEGATIVE_Z"
con.up_axis = "UP_Y"
cam.location = Vector((-3.0, 0, 0.95))
bpy.context.scene.render.engine = "BLENDER_WORKBENCH"
bpy.context.scene.display.shading.light = "STUDIO"
bpy.context.scene.display.shading.studio_light = "paint.sl"
bpy.context.scene.display.shading.show_shadows = False
bpy.context.scene.display.shading.show_cavity = True
bpy.context.scene.display.shading.cavity_type = "WORLD"
bpy.context.scene.render.resolution_x = 700
bpy.context.scene.render.resolution_y = 1000
bpy.context.scene.render.image_settings.file_format = "PNG"
bpy.context.scene.view_settings.view_transform = "Standard"
bpy.context.scene.render.filepath = str(OUT_DIR / "chest-patch-candidate.png")
bpy.ops.render.render(write_still=True)
print("RENDERED", OUT_DIR / "chest-patch-candidate.png")
