"""测试：删除胸前重复背包，补一块白外套前片 + 藏青领口，渲染正面/三分之四。

只做几何验证，不导出正式 GLB；前片用网格曲面，顶点色区分白身/藏青领口。
"""
from __future__ import annotations

import math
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

# 删除胸前重复背包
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
print("FRONT_PACK_DELETED", len(sel_verts))

# 白外套前片（世界坐标，identity object）
cols, rows = 10, 14
verts = []
faces = []
for j in range(rows + 1):
    t = j / rows
    z = 0.835 + t * 0.50
    half_w = 0.175 - 0.018 * t
    for i in range(cols + 1):
        u = i / cols
        y = -half_w + 2 * half_w * u
        # 胸前弧度：中间更靠前（-X），两侧收进
        bulge = 0.030 * math.sqrt(max(0.0, 1.0 - (y / half_w) ** 2))
        x = -0.145 - bulge
        # 下摆略微内收
        x += 0.010 * max(0.0, (0.90 - z)) / 0.06
        verts.append((x, y, z))
for j in range(rows):
    for i in range(cols):
        a = j * (cols + 1) + i
        b = a + 1
        c = a + cols + 1
        d = c + 1
        faces.append((a, b, d, c))
chest_mesh = bpy.data.meshes.new("HeroChestMesh")
chest_mesh.from_pydata(verts, [], faces)
chest_mesh.update()
chest = bpy.data.objects.new("HeroChest", chest_mesh)
bpy.context.scene.collection.objects.link(chest)
# 加厚
solid = chest.modifiers.new("Solidify", "SOLIDIFY")
solid.thickness = 0.012
solid.offset = 0
bpy.context.view_layer.objects.active = chest
bpy.ops.object.modifier_apply(modifier=solid.name)
bpy.ops.object.shade_smooth()
white = bpy.data.materials.new("ChestWhite")
white.diffuse_color = (0.82, 0.83, 0.86, 1.0)
chest.data.materials.append(white)

# 拉链：细长条，深灰
zip_verts = []
zip_faces = []
for k in range(2):
    x = -0.181 - k * 0.004
    for j in range(2):
        z = 0.88 + j * 0.40
        for i in range(2):
            y = -0.008 + i * 0.016
            zip_verts.append((x, y, z))
for j in range(1):
    for i in range(1):
        a = 0
        b = 1
        c = 3
        d = 2
        zip_faces.append((a, b, c, d))
zip_mesh = bpy.data.meshes.new("HeroZipperMesh")
zip_mesh.from_pydata(zip_verts, [], zip_faces)
zip_mesh.update()
zipper = bpy.data.objects.new("HeroZipper", zip_mesh)
bpy.context.scene.collection.objects.link(zipper)
dark = bpy.data.materials.new("ZipDark")
dark.diffuse_color = (0.05, 0.06, 0.08, 1.0)
zipper.data.materials.append(dark)

# 藏青领口：短圆筒壳，包住颈缝
seg = 48
r_out, r_in = 0.112, 0.083
z0, z1 = 1.330, 1.372
col_verts = []
for z in (z0, z1):
    for r in (r_out, r_in):
        for i in range(seg):
            a = 2 * math.pi * i / seg
            col_verts.append((0.0 + r * math.cos(a), 0.0 + r * math.sin(a), z))
# 环带四组面：外壁、内壁、顶、底
col_faces = []
def idx(layer, ring, i):
    return ((layer * 2 + ring) * seg) + (i % seg)
for i in range(seg):
    # layer0=bottom, layer1=top; ring0=out, ring1=in
    col_faces.append((idx(0, 0, i), idx(0, 0, i + 1), idx(1, 0, i + 1), idx(1, 0, i)))
    col_faces.append((idx(0, 1, i + 1), idx(0, 1, i), idx(1, 1, i), idx(1, 1, i + 1)))
    col_faces.append((idx(1, 0, i), idx(1, 0, i + 1), idx(1, 1, i + 1), idx(1, 1, i)))
    col_faces.append((idx(0, 1, i), idx(0, 1, i + 1), idx(0, 0, i + 1), idx(0, 0, i)))
col_mesh = bpy.data.meshes.new("HeroCollarMesh")
col_mesh.from_pydata(col_verts, [], col_faces)
col_mesh.update()
collar = bpy.data.objects.new("HeroCollar", col_mesh)
bpy.context.scene.collection.objects.link(collar)
navy = bpy.data.materials.new("CollarNavy")
navy.diffuse_color = (0.035, 0.055, 0.11, 1.0)
collar.data.materials.append(navy)
bpy.ops.object.select_all(action="DESELECT")
collar.select_set(True)
bpy.context.view_layer.objects.active = collar
bpy.ops.object.shade_smooth()

# 渲染正面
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
scene.render.filepath = str(OUT_DIR / "chest-panel-test-front.png")
bpy.ops.render.render(write_still=True)
cam.location = Vector((-2.2, -2.0, 1.05))
scene.render.filepath = str(OUT_DIR / "chest-panel-test-three-quarter.png")
bpy.ops.render.render(write_still=True)
print("RENDERED chest panel tests")
