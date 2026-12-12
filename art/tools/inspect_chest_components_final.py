"""列出最终 HQ GLB 前胸区域剩余的连通块，找是否还有第二层前背包。"""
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
rows = []
for root, verts in groups.items():
    pts = [body.matrix_world @ me.vertices[i].co for i in verts]
    lo = tuple(min(p[i] for p in pts) for i in range(3))
    hi = tuple(max(p[i] for p in pts) for i in range(3))
    if hi[0] > -0.10 or lo[0] < -0.36 or hi[2] < 0.74 or lo[2] > 1.36:
        continue
    if hi[1] < -0.28 or lo[1] > 0.28:
        continue
    rows.append((len(verts), lo, hi))
rows.sort(reverse=True, key=lambda r: r[0])
print("CHEST_COMPONENTS", len(rows))
for n, lo, hi in rows[:30]:
    print("N", n, "lo", tuple(round(x, 3) for x in lo), "hi", tuple(round(x, 3) for x in hi))
