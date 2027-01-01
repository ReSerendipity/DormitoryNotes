"""测试：删除胸前重复背包后，直接沿洞口边界补面（不另加平板/穹顶）。

洞口边界本来就在外套表面；补面 + 轻微细分/平滑，能得到连续的前襟，
再只给补面一层白材质。先看形状是否成立。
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

bm = bmesh.new()
bm.from_mesh(mesh)
boundary = []
for e in bm.edges:
    if len(e.link_faces) != 1:
        continue
    mid = body.matrix_world @ ((e.verts[0].co + e.verts[1].co) * 0.5)
    if mid.x < -0.11 and 0.82 < mid.z < 1.34 and abs(mid.y) < 0.30:
        boundary.append(e)
print("BOUNDARY_EDGES", len(boundary))
# 按顶点连通性把边界拆成环，取最大的一圈（胸前大洞）
unvisited = set(boundary)
loops = []
while unvisited:
    seed = unvisited.pop()
    loop = [seed]
    stack = [seed]
    while stack:
        e = stack.pop()
        for v in e.verts:
            for e2 in v.link_edges:
                if e2 in unvisited and len(e2.link_faces) == 1:
                    unvisited.remove(e2)
                    loop.append(e2)
                    stack.append(e2)
    loops.append(loop)
loops.sort(key=len, reverse=True)
for i, loop in enumerate(loops[:8]):
    pts = [body.matrix_world @ v.co for e in loop for v in e.verts]
    print(f"LOOP {i} edges={len(loop)} bbox=({min(p.x for p in pts):.2f}..{max(p.x for p in pts):.2f},"
          f"{min(p.y for p in pts):.2f}..{max(p.y for p in pts):.2f},"
          f"{min(p.z for p in pts):.2f}..{max(p.z for p in pts):.2f})")
# 只填最大环
res = bmesh.ops.holes_fill(bm, edges=loops[0], sides=0)
new_faces = res.get("faces", [])
print("NEW_FACES", len(new_faces))
# 细分一次并平滑
new_edges = set()
for f in new_faces:
    new_edges.update(f.edges)
sub = bmesh.ops.subdivide_edges(bm, edges=list(new_edges), cuts=1, use_grid_fill=True)
new_faces += [g for g in sub.get("geom", []) if isinstance(g, bmesh.types.BMFace)]
# 平滑补片顶点，让它鼓出一点
patch_verts = set()
for f in new_faces:
    patch_verts.update(f.verts)
for _ in range(3):
    bmesh.ops.smooth_vert(bm, verts=list(patch_verts), factor=0.35,
                          use_axis_x=True, use_axis_y=True, use_axis_z=True)
bm.to_mesh(mesh)
bm.free()
mesh.update()
print("PATCH_VERTS", len(patch_verts), "PATCH_FACES", len(new_faces))

# 新材质 slot，补面给白色
white = bpy.data.materials.new("ChestFillWhite")
white.diffuse_color = (0.82, 0.83, 0.86, 1.0)
mesh.materials.append(white)
slot = len(mesh.materials) - 1
for poly in mesh.polygons:
    if all(any(v.index == pv.index for pv in patch_verts) for v in []):
        pass
# 按面中心是否在补片区域判定（补片 x<-0.10, z 0.82..1.34）
for poly in mesh.polygons:
    c = body.matrix_world @ poly.center
    if c.x < -0.12 and 0.82 < c.z < 1.34 and abs(c.y) < 0.30:
        poly.material_index = slot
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
scene.render.filepath = str(OUT_DIR / "chest-holefill-test-front.png")
bpy.ops.render.render(write_still=True)
cam.location = Vector((-2.2, -2.0, 1.05))
scene.render.filepath = str(OUT_DIR / "chest-holefill-test-three-quarter.png")
bpy.ops.render.render(write_still=True)
print("RENDERED holefill tests")
