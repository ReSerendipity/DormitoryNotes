"""M7BK 取证：把多张同机位图拼成横向长条（带标签），用于展示时间轴。

用法：
  python tools/mkstrip.py <out.png> <label1> <img1> <label2> <img2> ...
  可选末参 --crop=x,y,w,h（对每张图先裁同一块）
"""
import sys
from PIL import Image, ImageDraw


def main() -> None:
    out = sys.argv[1]
    rest = sys.argv[2:]
    crop = None
    if rest and rest[-1].startswith("--crop="):
        crop = tuple(int(v) for v in rest[-1].split("=", 1)[1].split(","))
        rest = rest[:-1]
    pairs = [(rest[i], rest[i + 1]) for i in range(0, len(rest), 2)]
    tiles = []
    for label, path in pairs:
        img = Image.open(path).convert("RGB")
        if crop:
            x, y, w, h = crop
            img = img.crop((x, y, x + w, y + h))
        tiles.append((label, img))
    pad, bar = 8, 28
    w, h = tiles[0][1].size
    canvas = Image.new("RGB", (w * len(tiles) + pad * (len(tiles) + 1), h + bar + pad * 2), (22, 22, 22))
    draw = ImageDraw.Draw(canvas)
    for i, (label, img) in enumerate(tiles):
        x = pad + i * (w + pad)
        canvas.paste(img, (x, bar + pad))
        draw.text((x + 4, 9), label, fill=(255, 214, 150))
    canvas.save(out)
    print(f"strip {out} {canvas.size[0]}x{canvas.size[1]}")


if __name__ == "__main__":
    main()
