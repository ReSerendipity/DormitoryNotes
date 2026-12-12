"""从袖子/肩部找一块均匀亮白的 UV，避免前片取到背包贴图。"""
from __future__ import annotations

from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
TEX = ROOT / "assets/art/models/avatar/ai_hero_v4_basecolor.jpg"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
body = bpy.data.objects["hero_body"]
me = body.data
img = bpy.data.images.load(str(TEX))
img.colorspace_settings.name = "sRGB"
w, h = img.size
px = list(img.pixels)
uv = me.uv_layers.active.data

def pixel(x, y):
    i = ((y % h) * w + (x % w)) * 4
    return px[i], px[i + 1], px[i + 2]

def stats(u, v):
    x, y = int(u * w), int(v * h)
    vals = []
    for dy in range(-4, 5):
        for dx in range(-4, 5):
            r, g, b = pixel(x + dx, y + dy)
            vals.append((r + g + b) / 3)
    mean = sum(vals) / len(vals)
    var = sum((q - mean) ** 2 for q in vals) / len(vals)
    return mean, var ** 0.5

cands = []
for poly in me.polygons:
    c = body.matrix_world @ poly.center
    if abs(c.y) < 0.28 or not (1.00 < c.z < 1.45):
        continue
    for li in poly.loop_indices:
        u, v = uv[li].uv
        mean, sd = stats(u, v)
        if mean > 0.55 and sd < 0.03:
            cands.append((-mean, sd, u, v, tuple(round(x, 3) for x in c)))
cands.sort()
print("SLEEVE_WHITE", len(cands))
for row in cands[:20]:
    print("  mean=%.3f sd=%.3f uv=(%.4f,%.4f) world=%s" % (-row[0], row[1], row[2], row[3], row[4]))
