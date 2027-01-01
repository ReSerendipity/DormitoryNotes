"""测试：取胸前重复背包的「贴 body 的背面」当胸襟。

前背包的外表面有口袋/拉链（压扁后仍读成包），但贴身体的那一面是光滑大面。
把它单独取出、翻法线、前移 2cm，正好补住胸洞，且轮廓来自原资产。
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

# 前背包顶点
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
front_verts = set()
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
    front_verts.update(verts)
print("FRONT_VERTS", len(front_verts))

# 复制 body，仅保留前背包
panel_mesh = mesh.copy()
panel = bpy.data.objects.new("ChestBackPanelDiag", panel_mesh)
bpy.context.scene.collection.objects.link(panel)
panel.matrix_world = body.matrix_world.copy()
bm = bmesh.new()
bm.from_mesh(panel_mesh)
bm.verts.ensure_lookup_table()
bm.faces.ensure_lookup_table()
bm.verts.index_update()
keep_faces = [f for f in bm.faces if all(v.index in front_verts for v in f.verts)]
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f not in set(keep_faces)], context="FACES")
# 只留朝 +X（贴 body）的背面，并且只取贴近胸平面的那一层（去掉包体侧壁/口袋）
bm.normal_update()
back_faces = [f for f in bm.faces
              if f.normal.x > 0.15
              and all((panel.matrix_world @ v.co).x > -0.205 for v in f.verts)]
print("BACK_FACES", len(back_faces), "OF", len(bm.faces))
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f not in set(back_faces)], context="FACES")
# 翻法线，朝 -X（镜头/身体外侧）
bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
# 前移 2cm（世界）
for v in bm.verts:
    v.co.x -= 0.02 / 1.7001
bm.to_mesh(panel_mesh)
bm.free()
panel_mesh.update()
print("PANEL verts", len(panel_mesh.vertices), "faces", len(panel_mesh.polygons))
pts = [panel.matrix_world @ v.co for v in panel_mesh.vertices]
print("PANEL bbox", (min(p.x for p in pts), max(p.x for p in pts)),
      (min(p.y for p in pts), max(p.y for p in pts)),
      (min(p.z for p in pts), max(p.z for p in pts)))
white = bpy.data.materials.new("ChestPanelWhite")
white.diffuse_color = (0.82, 0.83, 0.86, 1.0)
panel.data.materials.clear()
panel.data.materials.append(white)
bpy.context.view_layer.objects.active = panel
bpy.ops.object.shade_smooth()
body.data.materials[0].diffuse_color = (0.55, 0.55, 0.55, 1.0)

# 从身体上删掉原前背包，只留复制出来的背面补片
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="DESELECT")
bpy.ops.object.mode_set(mode="OBJECT")
for vi in front_verts:
    body.data.vertices[vi].select = True
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.delete(type="VERT")
bpy.ops.object.mode_set(mode="OBJECT")
print("BODY_FRONT_PACK_DELETED", len(front_verts))

# 渲染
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
scene.render.filepath = str(OUT_DIR / "chest-backpanel-test-front.png")
bpy.ops.render.render(write_still=True)
cam.location = Vector((-2.2, -2.0, 1.05))
scene.render.filepath = str(OUT_DIR / "chest-backpanel-test-three-quarter.png")
bpy.ops.render.render(write_still=True)
print("RENDERED backpanel tests")
