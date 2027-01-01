"""测试：删除胸前重复背包，用「包裹式前襟」补面。

不是平板/椭圆蛋：每一层横截面是从左腋下绕到右腋下的半椭圆，
两侧边缘埋进身体（x≈-0.06），中心最靠前（x≈-0.205），
上端塞进领口、下端塞进下摆，避免任何外露硬边。
"""
from __future__ import annotations

import math
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT_DIR = ROOT / "reports/archive/hero-quality"


def make_material(name, color):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = color
    return mat


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"
body = bpy.data.objects["hero_body"]
mesh = body.data
mesh.calc_loop_triangles()

# 删除前背包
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
drop = set()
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
    drop.update(verts)
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="DESELECT")
bpy.ops.object.mode_set(mode="OBJECT")
for vi in drop:
    mesh.vertices[vi].select = True
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.delete(type="VERT")
bpy.ops.object.mode_set(mode="OBJECT")
print("FRONT_PACK_DELETED", len(drop))

# 包裹式前襟
rows, cols = 18, 20
verts, faces = [], []
for j in range(rows + 1):
    t = j / rows
    z = 0.845 + t * 0.475
    # 上窄下宽，中段最宽
    half_w = 0.145 + 0.045 * math.sin(math.pi * min(1.0, max(0.0, (t + 0.05))))
    for i in range(cols + 1):
        u = i / cols
        y = -half_w + 2 * half_w * u
        s = abs(y) / half_w
        # 中心最深；两侧收到体内
        depth = 0.145 * (math.cos(s * math.pi / 2) ** 1.25)
        x = -0.060 - depth
        # 细微纵向褶
        x += 0.004 * math.sin(9 * math.pi * u) * (1.0 - s) * math.sin(math.pi * t)
        verts.append((x, y, z))
for j in range(rows):
    for i in range(cols):
        a = j * (cols + 1) + i
        b = a + 1
        c = a + cols + 1
        d = c + 1
        faces.append((a, b, d, c))
panel_mesh = bpy.data.meshes.new("ChestWrapMesh")
panel_mesh.from_pydata(verts, [], faces)
panel_mesh.update()
panel = bpy.data.objects.new("ChestWrap", panel_mesh)
bpy.context.scene.collection.objects.link(panel)
solid = panel.modifiers.new("Solidify", "SOLIDIFY")
solid.thickness = 0.008
solid.offset = 0
bpy.context.view_layer.objects.active = panel
bpy.ops.object.modifier_apply(modifier=solid.name)
bpy.ops.object.shade_smooth()
panel.data.materials.append(make_material("WrapWhite", (0.82, 0.83, 0.86, 1.0)))

# 领口环
seg = 48
rverts = []
for z in (1.330, 1.374):
    for rr in (0.112, 0.083):
        for i in range(seg):
            a = 2 * math.pi * i / seg
            rverts.append((rr * math.cos(a), rr * math.sin(a), z))
rfaces = []
def idx(layer, ring, i):
    return ((layer * 2 + ring) * seg) + (i % seg)
for i in range(seg):
    rfaces.append((idx(0, 0, i), idx(0, 0, i + 1), idx(1, 0, i + 1), idx(1, 0, i)))
    rfaces.append((idx(0, 1, i + 1), idx(0, 1, i), idx(1, 1, i), idx(1, 1, i + 1)))
    rfaces.append((idx(1, 0, i), idx(1, 0, i + 1), idx(1, 1, i + 1), idx(1, 1, i)))
    rfaces.append((idx(0, 1, i), idx(0, 1, i + 1), idx(0, 0, i + 1), idx(0, 0, i)))
rm = bpy.data.meshes.new("CollarMesh")
rm.from_pydata(rverts, [], rfaces)
rm.update()
collar = bpy.data.objects.new("Collar", rm)
bpy.context.scene.collection.objects.link(collar)
collar.data.materials.append(make_material("CollarNavy", (0.035, 0.055, 0.11, 1.0)))
bpy.ops.object.select_all(action="DESELECT")
collar.select_set(True)
bpy.context.view_layer.objects.active = collar
bpy.ops.object.shade_smooth()

# 拉链
zip_verts, zip_faces = [], []
for j in range(14):
    t = j / 13
    z = 0.88 + t * 0.42
    # 前襟中心 x 约 -0.205；取略靠前
    x = -0.207 - 0.005 * math.sin(math.pi * t)
    for i in range(2):
        y = -0.008 + i * 0.016
        zip_verts.append((x, y, z))
for j in range(13):
    a = j * 2
    zip_faces.append((a, a + 1, a + 3, a + 2))
zm = bpy.data.meshes.new("ZipMesh")
zm.from_pydata(zip_verts, [], zip_faces)
zm.update()
zip_obj = bpy.data.objects.new("Zip", zm)
bpy.context.scene.collection.objects.link(zip_obj)
zip_obj.data.materials.append(make_material("ZipDark", (0.05, 0.06, 0.08, 1.0)))

mesh.materials[0].diffuse_color = (0.55, 0.55, 0.55, 1.0)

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
scene.render.filepath = str(OUT_DIR / "chest-wrap-test-front.png")
bpy.ops.render.render(write_still=True)
cam.location = Vector((-2.2, -2.0, 1.05))
scene.render.filepath = str(OUT_DIR / "chest-wrap-test-three-quarter.png")
bpy.ops.render.render(write_still=True)
print("RENDERED wrap tests")
