"""测试：删除胸前重复背包后，用椭圆穹顶补前襟（不是平板）。

穹顶边界埋进身体（x 收到胸平面内侧），中心向 -X 鼓出 6.5cm；
边界处深度趋 0，避免出现一块方板的硬边。先看轮廓与光影。
"""
from __future__ import annotations

import math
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

# 删前背包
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

# 椭圆穹顶：中心 (y=0,z=1.075)，半径 (0.185,0.245)
seg, rings = 56, 10
cy, cz = 0.0, 1.075
ry, rz = 0.185, 0.245
verts = [( -0.205, cy, cz )]
faces = []
for r in range(1, rings + 1):
    t = r / rings
    for i in range(seg):
        a = 2 * math.pi * i / seg
        y = cy + ry * t * math.cos(a)
        z = cz + rz * t * math.sin(a)
        # t=1 时 x=-0.135（埋进胸平面），中心 -0.205
        x = -0.135 - 0.070 * math.sqrt(max(0.0, 1.0 - t * t))
        # 下摆略收，避免鼓到裤腰外
        if z < 0.94:
            x += (0.94 - z) * 0.20
        verts.append((x, y, z))
# 中心扇形
for i in range(seg):
    faces.append((0, 1 + i, 1 + (i + 1) % seg))
# 环带
for r in range(rings - 1):
    base0 = 1 + r * seg
    base1 = base0 + seg
    for i in range(seg):
        a = base0 + i
        b = base0 + (i + 1) % seg
        c = base1 + (i + 1) % seg
        d = base1 + i
        faces.append((a, b, c, d))
cap_mesh = bpy.data.meshes.new("ChestCapMesh")
cap_mesh.from_pydata(verts, [], faces)
cap_mesh.update()
cap = bpy.data.objects.new("ChestCap", cap_mesh)
bpy.context.scene.collection.objects.link(cap)
cap.data.materials.append(bpy.data.materials.new("CapWhite"))
cap.data.materials[0].diffuse_color = (0.82, 0.83, 0.86, 1.0)
bpy.ops.object.select_all(action="DESELECT")
cap.select_set(True)
bpy.context.view_layer.objects.active = cap
bpy.ops.object.shade_smooth()

# 拉链条：沿中心线，稍贴前
zip_verts = []
zip_faces = []
for j in range(12):
    z = 0.87 + j * 0.035
    x = -0.207 - 0.006 * math.sin(math.pi * (z - 0.87) / 0.42)
    for i in range(2):
        y = -0.008 + i * 0.016
        zip_verts.append((x, y, z))
for j in range(11):
    a = j * 2
    b = a + 1
    c = a + 3
    d = a + 2
    zip_faces.append((a, b, c, d))
zm = bpy.data.meshes.new("ZipMesh")
zm.from_pydata(zip_verts, [], zip_faces)
zm.update()
zip_obj = bpy.data.objects.new("Zip", zm)
bpy.context.scene.collection.objects.link(zip_obj)
zip_obj.data.materials.append(bpy.data.materials.new("ZipDark"))
zip_obj.data.materials[0].diffuse_color = (0.05, 0.06, 0.08, 1.0)

# 藏青领口环
seg2 = 48
ring_verts = []
for z in (1.330, 1.372):
    for rr in (0.112, 0.083):
        for i in range(seg2):
            a = 2 * math.pi * i / seg2
            ring_verts.append((rr * math.cos(a), rr * math.sin(a), z))
ring_faces = []
def idx(layer, ring, i):
    return ((layer * 2 + ring) * seg2) + (i % seg2)
for i in range(seg2):
    ring_faces.append((idx(0, 0, i), idx(0, 0, i + 1), idx(1, 0, i + 1), idx(1, 0, i)))
    ring_faces.append((idx(0, 1, i + 1), idx(0, 1, i), idx(1, 1, i), idx(1, 1, i + 1)))
    ring_faces.append((idx(1, 0, i), idx(1, 0, i + 1), idx(1, 1, i + 1), idx(1, 1, i)))
    ring_faces.append((idx(0, 1, i), idx(0, 1, i + 1), idx(0, 0, i + 1), idx(0, 0, i)))
rm = bpy.data.meshes.new("CollarMesh")
rm.from_pydata(ring_verts, [], ring_faces)
rm.update()
collar = bpy.data.objects.new("Collar", rm)
bpy.context.scene.collection.objects.link(collar)
collar.data.materials.append(bpy.data.materials.new("CollarNavy"))
collar.data.materials[0].diffuse_color = (0.035, 0.055, 0.11, 1.0)
bpy.ops.object.select_all(action="DESELECT")
collar.select_set(True)
bpy.context.view_layer.objects.active = collar
bpy.ops.object.shade_smooth()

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
body.data.materials[0].diffuse_color = (0.55, 0.55, 0.55, 1.0)
cam.location = Vector((-3.0, 0, 0.95))
scene.render.filepath = str(OUT_DIR / "chest-cap-test-front.png")
bpy.ops.render.render(write_still=True)
cam.location = Vector((-2.2, -2.0, 1.05))
scene.render.filepath = str(OUT_DIR / "chest-cap-test-three-quarter.png")
bpy.ops.render.render(write_still=True)
print("RENDERED cap tests")
