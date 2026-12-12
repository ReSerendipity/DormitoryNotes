"""检查头部下巴中线是否有重合顶点/法线分裂（近景竖线的可能根因）。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
head = bpy.data.objects["hero_head"]
head.data.calc_loop_triangles()
pts = []
for v in head.data.vertices:
    p = head.matrix_world @ v.co
    if p.x < -0.12 and abs(p.y) < 0.035 and 1.335 < p.z < 1.43:
        pts.append((v.index, p, v.normal.copy()))
print("CHIN_VERTS", len(pts))
for row in pts[:40]:
    print("  ", row[0], tuple(round(c, 4) for c in row[1]), "n", tuple(round(c, 3) for c in row[2]))

# 近重合顶点对
pairs = []
for i in range(len(pts)):
    for j in range(i + 1, len(pts)):
        d = (pts[i][1] - pts[j][1]).length
        if d < 0.0015:
            pairs.append((pts[i][0], pts[j][0], d, pts[i][1], pts[i][2], pts[j][2]))
print("DUP_PAIRS", len(pairs))
for p in pairs[:20]:
    print("  ", p)
print("HAS_CUSTOM_NORMALS", head.data.has_custom_normals)
print("POLYS", len(head.data.polygons), "SMOOTH", sum(1 for p in head.data.polygons if p.use_smooth))
