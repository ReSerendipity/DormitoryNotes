"""M7BI 取证拼图：把改动前/改动后两张图并排+标签，存进 reports/（入库用）。

用法：
  python tools/mkpair.py <before.png> <after.png> <out.png> <left_label> <right_label> [crop]
  crop 形如 x,y,w,h，省略则整图。
"""
import sys

from PIL import Image, ImageDraw


def main() -> None:
    before, after, out, llabel, rlabel = sys.argv[1:6]
    crop = sys.argv[6] if len(sys.argv) > 6 else None
    a = Image.open(before).convert("RGB")
    b = Image.open(after).convert("RGB")
    if crop:
        box = tuple(int(v) for v in crop.split(","))
        x, y, w, h = box
        a = a.crop((x, y, x + w, y + h))
        b = b.crop((x, y, x + w, y + h))
    pad, bar = 12, 34
    w, h = a.size
    canvas = Image.new("RGB", (w * 2 + pad * 3, h + bar + pad * 2), (24, 24, 24))
    canvas.paste(a, (pad, bar + pad))
    canvas.paste(b, (w + pad * 2, bar + pad))
    draw = ImageDraw.Draw(canvas)
    draw.text((pad + 6, 11), llabel, fill=(255, 210, 140))
    draw.text((w + pad * 2 + 6, 11), rlabel, fill=(150, 230, 180))
    canvas.save(out)
    print(f"pair {out} {canvas.size[0]}x{canvas.size[1]}")


if __name__ == "__main__":
    main()
