"""同机位时间轴取证的量尺：逐张给全画面均值，再给相邻两张的全画面 mean|Δ|。

用法：
  python tools/duskcurve_metric.py <img1> <img2> ...
  python tools/duskcurve_metric.py --pair <a.png> <b.png>
多张时按给定顺序连成一条时间轴（顺序即拍摄顺序，脚本不做时间排序）。
"""
import sys

import numpy as np
from PIL import Image


def load(path):
    return np.asarray(Image.open(path).convert("RGB"), dtype=np.float32)


def delta(a, b):
    diff = np.abs(load(a) - load(b))
    return diff.mean(), diff[:, :, 0].mean(), diff[:, :, 1].mean(), diff[:, :, 2].mean()


def main() -> None:
    args = sys.argv[1:]
    if not args:
        print(__doc__)
        return
    if args[0] == "--pair":
        mean, red, green, blue = delta(args[1], args[2])
        print(f"{args[1]} -> {args[2]}: mean|d|={mean:.2f} rgb=({red:.2f},{green:.2f},{blue:.2f})")
        return

    for path in args:
        mean = load(path).reshape(-1, 3).mean(0)
        print(f"{path}: mean=({mean[0]:.1f},{mean[1]:.1f},{mean[2]:.1f})")
    for before, after in zip(args, args[1:]):
        mean, red, green, blue = delta(before, after)
        print(f"{before} -> {after}: mean|d|={mean:.2f} rgb=({red:.2f},{green:.2f},{blue:.2f})")


if __name__ == "__main__":
    main()
