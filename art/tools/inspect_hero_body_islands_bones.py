"""列出 hero_body 连通块的支配骨骼，辅助定位背包/衣身/鞋。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
body = bpy.data.objects["hero_body"]
mesh = body.data
mesh.calc_loop_triangles()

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

comp_faces = {}
for tri in mesh.loop_triangles:
    r = find(tri.vertices[0])
    comp_faces[r] = comp_faces.get(r, 0) + 1

name_by_index = {vg.index: vg.name for vg in body.vertex_groups}
rows = []
for root, verts in groups.items():
    # 支配骨骼：按该组件所有顶点的最大权重累计
    weights = {}
    for vi in verts:
        v = mesh.vertices[vi]
        if not v.groups:
            continue
        g = max(v.groups, key=lambda x: x.weight)
        name = name_by_index.get(g.group, "?")
        weights[name] = weights.get(name, 0.0) + g.weight
    top = sorted(weights.items(), key=lambda kv: kv[1], reverse=True)[:3]
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    rows.append((comp_faces.get(root, 0), len(verts), lo, hi, top))
rows.sort(reverse=True, key=lambda r: r[0])
for i, (faces, nverts, lo, hi, top) in enumerate(rows[:40]):
    print(
        f"#{i:02d} faces={faces} verts={nverts} "
        f"lo=({lo.x:.3f},{lo.y:.3f},{lo.z:.3f}) hi=({hi.x:.3f},{hi.y:.3f},{hi.z:.3f}) "
        f"bones={[(n, round(w,1)) for n,w in top]}"
    )
