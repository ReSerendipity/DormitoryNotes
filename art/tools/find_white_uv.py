"""从身体图集找一块亮白布料 UV，用于前片平铺取色。"""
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
    x = max(0, min(w - 1, int(u * w)))
    y = max(0, min(h - 1, int(v * h)))
    i = (y * w + x) * 4
    return px[i], px[i + 1], px[i + 2]

cands = []
for poly in me.polygons:
    c = body.matrix_world @ poly.center
    if c.x < -0.14 or not (0.92 < c.z < 1.22) or not (0.10 < abs(c.y) < 0.32):
        continue
    for li in poly.loop_indices:
        u, v = uv[li].uv
        r, g, b = sample(u, v)
        mx, mn = max(r, g, b), min(r, g, b)
        if mx > 0.55 and mx - mn < 0.10:
            cands.append((mx - mn, -mx, u, v, r, g, b, tuple(round(x, 3) for x in c)))
cands.sort()
print("WHITE_UV_CANDS", len(cands))
for row in cands[:20]:
    print("  sat=%.3f neg=%.3f uv=(%.4f,%.4f) rgb=(%.3f,%.3f,%.3f) world=%s" % row)
