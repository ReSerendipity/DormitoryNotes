"""诊断：找出 v4 胸前重复生成的背包（角色朝 -X，前侧是 -X）。

3/4 与正脸截图显示胸前有一个完整背包，说明资产把背包生成了前后两份；
这里按「整块连通域最大 X < -0.10」筛前侧包，渲染红色候选与删除后的正面图。
"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT_DIR = ROOT / "reports/archive/hero-quality"


def components(mesh):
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
    return groups


def render(path):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.studio_light = "paint.sl"
    scene.display.shading.show_shadows = False
    scene.display.shading.show_cavity = True
    scene.display.shading.cavity_type = "WORLD"
    scene.display.shading.color_type = "VERTEX"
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
    target.location = Vector((-0.15, 0, 0.95))
    con = cam.constraints.new("TRACK_TO")
    con.target = target
    con.track_axis = "TRACK_NEGATIVE_Z"
    con.up_axis = "UP_Y"
    cam.location = Vector((-3.0, 0, 0.95))
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    bpy.data.objects.remove(target, do_unlink=True)
    print("RENDERED", path)


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"
bpy.context.view_layer.update()
body = bpy.data.objects["hero_body"]
mesh = body.data
groups = components(mesh)
root_by_vertex = {}
for root, verts in groups.items():
    for vi in verts:
        root_by_vertex[vi] = root

color = mesh.color_attributes.new("DiagColor", "BYTE_COLOR", "CORNER")
selected = []
sel_roots = set()
for root, verts in groups.items():
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    xs = [p.x for p in pts]
    ys = [p.y for p in pts]
    zs = [p.z for p in pts]
    if max(xs) >= -0.10:
        continue
    if min(xs) > -0.18:
        continue
    if max(zs) < 0.74 or min(zs) > 1.36:
        continue
    if max(ys) < -0.28 or min(ys) > 0.28:
        continue
    sel_roots.add(root)
    selected.append((root, len(verts), (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs))))
print("FRONT_PACK components", len(selected), "verts", sum(n for _, n, _ in selected))
for row in sorted(selected, key=lambda r: -r[1])[:30]:
    print("  ", row)
for poly in mesh.polygons:
    red = any(root_by_vertex[vi] in sel_roots for vi in poly.vertices)
    for li in poly.loop_indices:
        color.data[li].color = (0.8, 0.08, 0.06, 1.0) if red else (0.55, 0.55, 0.55, 1.0)
render(OUT_DIR / "front-pack-candidates.png")

sel_verts = set()
for root in sel_roots:
    sel_verts.update(groups[root])
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="DESELECT")
bpy.ops.object.mode_set(mode="OBJECT")
for vi in sel_verts:
    mesh.vertices[vi].select = True
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.delete(type="VERT")
bpy.ops.object.mode_set(mode="OBJECT")
print("DELETED_VERTS", len(sel_verts))
render(OUT_DIR / "front-pack-deleted.png")
