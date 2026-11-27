"""M7BI 取证小工具：两张 1920x1080 截图的放大差分 + 区域均值。

用法：
  python tools/shotdiff.py diff <a.png> <b.png> <out.png> [gain]
  python tools/shotdiff.py regions <a.png> <b.png> x,y,w,h [x,y,w,h ...]
  python tools/shotdiff.py crop <a.png> <out.png> x,y,w,h [scale]

只用 numpy + PIL，不依赖引擎；diff 输出为灰度放大图，便于肉眼定位「哪里变了」。
（`reports/*.py` 在 .gitignore 里，这类一次性取证脚本放 tools/。）
"""
import sys

import numpy as np
from PIL import Image


def load(path: str) -> np.ndarray:
    return np.asarray(Image.open(path).convert("RGB"), dtype=np.int16)


def cmd_diff(a: str, b: str, out: str, gain: float = 4.0) -> None:
    ia, ib = load(a), load(b)
    if ia.shape != ib.shape:
        raise SystemExit(f"尺寸不一致: {ia.shape} vs {ib.shape}")
    d = np.abs(ia - ib).max(axis=2).astype(np.float32) * gain
    d = np.clip(d, 0, 255).astype(np.uint8)
    Image.fromarray(d, mode="L").save(out)
    changed = int((d > 8).sum())
    print(f"diff {out} changed_px={changed} ({changed / d.size * 100:.2f}%) max={d.max()}")


def cmd_regions(a: str, b: str, boxes: list[str]) -> None:
    ia, ib = load(a), load(b)
    for box in boxes:
        x, y, w, h = (int(v) for v in box.split(","))
        ma = ia[y:y + h, x:x + w].mean()
        mb = ib[y:y + h, x:x + w].mean()
        print(f"region ({x},{y},{w},{h}) before={ma:.1f} after={mb:.1f} delta={mb - ma:+.1f}")


def cmd_crop(a: str, out: str, box: str, scale: int = 3) -> None:
    x, y, w, h = (int(v) for v in box.split(","))
    im = Image.open(a).convert("RGB").crop((x, y, x + w, y + h))
    im = im.resize((w * scale, h * scale), Image.NEAREST)
    im.save(out)
    print(f"crop {out} {w}x{h} x{scale}")


if __name__ == "__main__":
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    cmd = sys.argv[1]
    if cmd == "diff":
        cmd_diff(sys.argv[2], sys.argv[3], sys.argv[4],
                 float(sys.argv[5]) if len(sys.argv) > 5 else 4.0)
    elif cmd == "regions":
        cmd_regions(sys.argv[2], sys.argv[3], sys.argv[4:])
    elif cmd == "crop":
        cmd_crop(sys.argv[2], sys.argv[3], sys.argv[4], int(sys.argv[5]) if len(sys.argv) > 5 else 3)
    else:
        raise SystemExit(__doc__)
