"""诊断：按「整块连通域最小 X（角色背侧）」筛旧背包，避免只按 bbox 选中外套。

角色在 Blender 局部坐标里朝 -X，背侧是 +X。旧背包整体悬在背后，
连通域 bbox 的 min_x 明显大于外套；打印并渲染 0.18/0.21/0.24 三档，
红色=候选，灰色=保留。另出「删除候选」的背面图检查破洞。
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


def render(path, cam_x=3.0, ortho=2.0):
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
    cam_data.ortho_scale = ortho
    cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    target = bpy.data.objects.new("Target", None)
    scene.collection.objects.link(target)
    target.location = Vector((0.15, 0, 0.95))
    con = cam.constraints.new("TRACK_TO")
    con.target = target
    con.track_axis = "TRACK_NEGATIVE_Z"
    con.up_axis = "UP_Y"
    cam.location = Vector((cam_x, 0, 0.95))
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
print("COMPONENTS", len(groups))

for threshold in (0.10, 0.14, 0.18, 0.21):
    color = mesh.color_attributes.get("DiagColor")
    if color is None:
        color = mesh.color_attributes.new("DiagColor", "BYTE_COLOR", "CORNER")
    # 全部灰色
    for i in range(len(color.data)):
        color.data[i].color = (0.55, 0.55, 0.55, 1.0)
    selected = []
    for root, verts in groups.items():
        pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
        xs = [p.x for p in pts]
        ys = [p.y for p in pts]
        zs = [p.z for p in pts]
        lo_x, hi_x = min(xs), max(xs)
        if lo_x <= threshold:
            continue
        if hi_x < 0.24 or (lo_x + hi_x) * 0.5 < 0.17:
            continue
        if max(zs) < 0.78 or min(zs) > 1.38:
            continue
        if max(ys) < -0.38 or min(ys) > 0.38:
            continue
        selected.append((root, len(verts), (lo_x, hi_x, min(zs), max(zs), min(ys), max(ys))))
    sel_roots = {r for r, _, _ in selected}
    print(f"THRESHOLD {threshold:.2f} components={len(selected)} verts={sum(n for _, n, _ in selected)}")
    for row in sorted(selected, key=lambda r: -r[1])[:20]:
        print("  ", row)
    for poly in mesh.polygons:
        red = any(root_by_vertex[vi] in sel_roots for vi in poly.vertices)
        for li in poly.loop_indices:
            color.data[li].color = (0.8, 0.08, 0.06, 1.0) if red else (0.55, 0.55, 0.55, 1.0)
    render(OUT_DIR / f"backpack-x-threshold-{int(threshold*100):02d}.png")

# 删除 0.10 档候选，检查外套破洞
threshold = 0.10
sel_verts = set()
for root, verts in groups.items():
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    xs = [p.x for p in pts]
    ys = [p.y for p in pts]
    zs = [p.z for p in pts]
    if min(xs) <= threshold:
        continue
    if max(xs) < 0.24 or (min(xs) + max(xs)) * 0.5 < 0.17:
        continue
    if max(zs) < 0.78 or min(zs) > 1.38:
        continue
    if max(ys) < -0.38 or min(ys) > 0.38:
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
print("DELETED_VERTS", len(sel_verts))
render(OUT_DIR / "backpack-x-deleted-010.png")
