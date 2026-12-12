"""从头部 basecolor 生成粗糙度掩码：黑发低粗糙（有丝光），皮肤高粗糙（哑光）。

不是 PBR 法线，只是把头发/皮肤分开，避免整头 0.78 把头发压成塑料黑或整头 0.55 把脸打成油光。
用法：python art/tools/make_head_roughness_mask.py
输出：assets/art/models/avatar/hero_v4_hq/head_roughness_mask.png
"""
from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "assets/art/models/avatar/hero_v4_hq/head_basecolor.png"
DST = ROOT / "assets/art/models/avatar/hero_v4_hq/head_roughness_mask.png"


def smoothstep(edge0: float, edge1: float, x: float) -> float:
    if edge0 == edge1:
        return 0.0 if x < edge0 else 1.0
    t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0)))
    return t * t * (3.0 - 2.0 * t)


def main():
    img = Image.open(SRC).convert("RGB")
    w, h = img.size
    src = img.load()
    out = Image.new("L", (w, h))
    dst = out.load()
    for y in range(h):
        for x in range(w):
            r, g, b = src[x, y]
            lum = (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255.0
            # 头发 lum < 0.30：roughness 从 0.72 平滑降到 0.40；皮肤保持 0.72。
            hair = 1.0 - smoothstep(0.08, 0.32, lum)
            rough = 0.72 - 0.32 * hair
            dst[x, y] = int(max(0, min(255, rough * 255)))
    # 轻度模糊，避免发丝边缘出现硬边高光。
    out = out.filter(ImageFilter.GaussianBlur(1.2))
    out.save(DST)
    print("SAVED", DST, out.size)


if __name__ == "__main__":
    main()
