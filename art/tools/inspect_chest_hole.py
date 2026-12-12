"""打印删除胸前背包后，胸口洞边界的范围与按高度的宽度，用于贴合前片。"""
from __future__ import annotations

from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"
body = bpy.data.objects["hero_body"]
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
sel = set()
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
    sel.update(verts)
print("DEL", len(sel))
# boundary edges of remaining mesh that touch deleted verts
edge_face = {}
for p in mesh.polygons:
    for ek in p.edge_keys:
        edge_face.setdefault(ek, 0)
        edge_face[ek] += 1
boundary = set()
for ek, n in edge_face.items():
    if n == 1 and (ek[0] in sel or ek[1] in sel):
        boundary.add(ek[0]); boundary.add(ek[1])
pts = [body.matrix_world @ mesh.vertices[i].co for i in boundary]
print("BOUNDARY", len(boundary), "bbox", tuple(round(min(p[i] for p in pts), 3) for i in range(3)), tuple(round(max(p[i] for p in pts), 3) for i in range(3)))
for z0 in (0.78, 0.82, 0.86, 0.90, 0.95, 1.00, 1.05, 1.10, 1.15, 1.20, 1.25, 1.30, 1.34):
    band = [p for p in pts if abs(p.z - z0) < 0.02]
    if band:
        print("Z", z0, "n", len(band), "x", round(min(p.x for p in band), 3), round(max(p.x for p in band), 3), "y", round(min(p.y for p in band), 3), round(max(p.y for p in band), 3))
