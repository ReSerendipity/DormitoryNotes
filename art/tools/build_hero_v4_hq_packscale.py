"""HQ 背包比例修正：只缩放背侧旧包连通块（世界 min X > 0.18），导出 HQ GLB。

不删几何、不碰外套；包体宽度/厚度 ×0.85、高度 ×0.80（以 z=1.30 为顶），
把包底从腰下收到腰线。保留 67 骨 / 7 clip / 60fps / 无内嵌贴图。
"""
from __future__ import annotations

from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 60
bpy.ops.import_scene.gltf(filepath=str(GLB))
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
body = bpy.data.objects["hero_body"]
head = bpy.data.objects["hero_head"]
arm.data.pose_position = "REST"
bpy.context.view_layer.update()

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
    if min(xs) <= 0.18:
        continue
    if max(xs) < 0.24 or (min(xs) + max(xs)) * 0.5 < 0.20:
        continue
    if max(zs) < 0.80 or min(zs) > 1.34:
        continue
    if max(ys) < -0.28 or min(ys) > 0.28:
        continue
    pack_verts.update(verts)

pivot_x, pivot_z = 0.15, 1.30
sx, sy, sz = 0.85, 0.85, 0.80
for vi in pack_verts:
    v = mesh.vertices[vi]
    p = body.matrix_world @ v.co
    p.x = pivot_x + (p.x - pivot_x) * sx
    p.y *= sy
    p.z = pivot_z + (p.z - pivot_z) * sz
    v.co = body.matrix_world.inverted() @ p
mesh.update()
print("PACK_SCALE verts", len(pack_verts))

bpy.ops.object.select_all(action="DESELECT")
for obj in (arm, body, head):
    obj.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.gltf(
    filepath=str(OUT), export_format="GLB", use_selection=True,
    export_yup=True, export_apply=False, export_animations=True,
    export_animation_mode="ACTIONS", export_nla_strips=False,
    export_skins=True, export_morph=False, export_materials="EXPORT",
    export_image_format="NONE", export_texcoords=True,
    export_normals=True, export_tangents=True,
)
print("HQ_EXPORTED", OUT, OUT.stat().st_size)
