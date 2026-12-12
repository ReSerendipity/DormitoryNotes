"""打印躯干区域面片中心/法线的 X 分布，定位胸前洞与背后外套面。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
body = bpy.data.objects["hero_body"]
print("MATRIX", body.matrix_world)
mesh = body.data
mesh.calc_loop_triangles()
bins = {}
for poly in mesh.polygons:
    c = body.matrix_world @ poly.center
    n = (body.matrix_world.to_3x3() @ poly.normal).normalized()
    if not (0.80 < c.z < 1.35 and abs(c.y) < 0.23):
        continue
    if abs(n.y) > 0.5 or abs(n.z) > 0.8:
        continue
    key = round(c.x * 20) / 20
    b = bins.setdefault(key, [0, 0, 0, 0])
    b[0] += 1
    b[1] = min(b[1], c.z) if b[1] else c.z
    b[2] = max(b[2], c.z)
    b[3] += poly.area
for x in sorted(bins):
    n, zlo, zhi, area = bins[x]
    print(f"X {x:+.2f} faces={n:5d} z=({zlo:.2f}..{zhi:.2f}) area={area:.4f}")

# 打印 x 最小/最大的几块
rows = []
for poly in mesh.polygons:
    c = body.matrix_world @ poly.center
    n = (body.matrix_world.to_3x3() @ poly.normal).normalized()
    if 0.80 < c.z < 1.35 and abs(c.y) < 0.23 and abs(n.y) < 0.5:
        rows.append((c.x, c.y, c.z, n.x, n.y, n.z, poly.area))
rows.sort()
print("MIN_X")
for r in rows[:10]:
    print(" ", tuple(round(v, 3) for v in r))
print("MAX_X")
for r in rows[-10:]:
    print(" ", tuple(round(v, 3) for v in r))
