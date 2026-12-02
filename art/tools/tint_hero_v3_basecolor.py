"""WO-08b 主角 v3 贴图提亮：basecolor 亮度 ×1.20、对比 ×1.03 → *_v2.jpg。

python art/tools/tint_hero_v3_basecolor.py

参考图外套是浅灰白身 + 藏青袖，Tripo 原贴图在黄昏光下读成整体深灰；
只做全局亮度/对比微调（不改色相、不动 UV），并打印亮度均值供回归对比。
"""
from __future__ import annotations

import os

from PIL import Image, ImageEnhance, ImageStat

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v3_basecolor.jpg")
OUT = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v3_basecolor_v2.jpg")
BRIGHTNESS = 1.20
CONTRAST = 1.03


def main() -> int:
    image = Image.open(SRC).convert("RGB")
    before = ImageStat.Stat(image).mean
    image = ImageEnhance.Brightness(image).enhance(BRIGHTNESS)
    image = ImageEnhance.Contrast(image).enhance(CONTRAST)
    after = ImageStat.Stat(image).mean
    image.save(OUT, quality=93, subsampling=1, optimize=True)
    print(f"TINT src={image.size[0]}x{image.size[1]} "
          f"mean {tuple(round(v, 1) for v in before)} -> {tuple(round(v, 1) for v in after)}")
    print(f"TINT out={OUT} {os.path.getsize(OUT)} bytes")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
