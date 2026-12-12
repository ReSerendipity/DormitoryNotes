"""诊断：列出背包候选连通块的平均 basecolor，区分黑包/白外套/藏青袖。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
TEX = ROOT / "assets/art/models/avatar/ai_hero_v4_basecolor.jpg"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
body = bpy.data.objects["hero_body"]
mesh = body.data
mesh.calc_loop_triangles()
uv = mesh.uv_layers.active.data
img = bpy.data.images.load(str(TEX), check_existing=True)
W, H = img.size
pix = img.pixels[:]
print("IMG", W, H, len(pix))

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
name_by_index = {vg.index: vg.name for vg in body.vertex_groups}

rows = []
for root, verts in groups.items():
    weights = {}
    for vi in verts:
        v = mesh.vertices[vi]
        if not v.groups:
            continue
        g = max(v.groups, key=lambda x: x.weight)
        name = name_by_index.get(g.group, "?")
        weights[name] = weights.get(name, 0.0) + g.weight
    top = max(weights.items(), key=lambda kv: kv[1])[0] if weights else ""
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    cx, cz = (lo.x + hi.x) * 0.5, (lo.z + hi.z) * 0.5
    # 只关心背部/臀部附近
    if not (hi.x > 0.04 and lo.z < 1.34 and hi.z > 0.72 and lo.y < 0.28 and hi.y > -0.24):
        continue
    # 采样每个顶点 UV
    cols = []
    for vi in verts:
        u, v = uv[vi].uv
        x = min(W - 1, max(0, int(u * W)))
        y = min(H - 1, max(0, int(v * H)))
        idx = (y * W + x) * 4
        cols.append((pix[idx] * 255.0, pix[idx + 1] * 255.0, pix[idx + 2] * 255.0))
    if cols:
        avg = tuple(sum(c[i] for c in cols) / len(cols) for i in range(3))
        lum = 0.2126 * avg[0] + 0.7152 * avg[1] + 0.0722 * avg[2]
    else:
        avg, lum = (0, 0, 0), 0
    rows.append((lum, avg, top, root, len(verts), lo, hi))

rows.sort(key=lambda r: r[0])
for lum, avg, top, root, nverts, lo, hi in rows:
    print(
        f"root={root:6d} verts={nverts:5d} top={top:18s} "
        f"avg=({avg[0]:.0f},{avg[1]:.0f},{avg[2]:.0f}) lum={lum:6.1f} "
        f"bbox=({lo.x:.3f},{lo.y:.3f},{lo.z:.3f})-({hi.x:.3f},{hi.y:.3f},{hi.z:.3f})"
    )
