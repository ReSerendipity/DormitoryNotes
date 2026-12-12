"""从裤子/袖口找一块深藏青 UV，用于前片拉链。"""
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

def sample(u, v):
    i = (max(0, min(h - 1, int(v * h))) * w + max(0, min(w - 1, int(u * w)))) * 4
    return px[i], px[i + 1], px[i + 2]

cands = []
for poly in me.polygons:
    c = body.matrix_world @ poly.center
    if not (0.10 < c.z < 0.85) or abs(c.y) > 0.30:
        continue
    for li in poly.loop_indices:
        u, v = uv[li].uv
        r, g, b = sample(u, v)
        mean = (r + g + b) / 3
        if mean < 0.22 and b >= r:
            cands.append((mean, -b, u, v, r, g, b, tuple(round(x, 3) for x in c)))
cands.sort()
print("DARK_UV", len(cands))
for row in cands[:12]:
    print("  mean=%.4f b=%.3f uv=(%.4f,%.4f) rgb=(%.3f,%.3f,%.3f) world=%s" % (row[0], -row[1], row[2], row[3], row[4], row[5], row[6], row[7]))
