"""检查导出 GLB 里前片连通块的法线方向与材质双面设置。"""
from __future__ import annotations

from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
body = bpy.data.objects["hero_body"]
me = body.data
parent = list(range(len(me.vertices)))
def find(x):
    while parent[x] != x:
        parent[x] = parent[parent[x]]
        x = parent[x]
    return x
def union(a, b):
    ra, rb = find(a), find(b)
    if ra != rb:
        parent[rb] = ra
for e in me.edges:
    union(e.vertices[0], e.vertices[1])
groups = {}
for v in me.vertices:
    groups.setdefault(find(v.index), []).append(v.index)
for root, verts in groups.items():
    if 150 < len(verts) < 200:
        pts = [body.matrix_world @ me.vertices[i].co for i in verts]
        zlo, zhi = min(p.z for p in pts), max(p.z for p in pts)
        if zhi > 1.2 and zlo < 0.9:
            nx = sum(me.polygons[p.index].normal.x for p in me.polygons if any(vi in verts for vi in p.vertices)) / max(1, len(me.polygons))
            print("SHIRT", len(verts), "z", round(zlo, 2), round(zhi, 2), "avg_normal_x", round(nx, 3))
            for slot in body.material_slots:
                m = slot.material
                print("MAT", m.name if m else None, "cull", m.use_backface_culling if m else None)
