"""生成 cls kit 共用的 2K trim / ORM / normal atlas（S01）。

用法（系统 Python，需要 Pillow + numpy）：

    python art/tools/gen_cls_textures.py --out-dir assets/art/textures/cls

atlas 分八区（UV 不重叠，S03 起 2 行 × 4 列）：
- wood     上 1：桌面/柜体浅木
- steel    上 2：钢管腿、钢架、拉手、挂图钩
- darkwood 上 3：旧式全木桌、深木包边、讲台面、黑板木框
- lamp     上 4：吊灯吊杆/灯罩漆面（S03 新增）
- paint    下 1：桌斗、柜体灰绿漆
- board    下 2：黑板板面深墨绿（S02 新增）
- label    下 3：编号牌/标签冷白（S02 新增）
- glow     下 4：吊灯匀光板暖白（S03 新增）

输出：
- cls_trim.png   sRGB albedo
- cls_orm.png    Non-Color：R=AO / G=roughness / B=metallic
- cls_normal.png Non-Color：切线空间法线
"""
from __future__ import annotations

import argparse
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from cls_atlas import ZONE as ZONES  # noqa: E402

TEX = 2048


def smooth_noise(h: int, w: int, cells: int, rng: np.random.Generator) -> np.ndarray:
    grid = rng.random((cells + 1, cells + 1), dtype=np.float32)
    img = Image.fromarray((grid * 255).astype(np.uint8), mode="L")
    img = img.resize((w, h), Image.BICUBIC)
    return np.asarray(img, dtype=np.float32) / 255.0


def zone_slice(zone: tuple[float, float, float, float]) -> tuple[slice, slice]:
    u0, v0, u1, v1 = zone
    x0, x1 = int(u0 * TEX), int(u1 * TEX)
    y0, y1 = int((1.0 - v1) * TEX), int((1.0 - v0) * TEX)
    return slice(y0, y1), slice(x0, x1)


def wood_layer(h: int, w: int, rng: np.random.Generator, dark: bool):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    grain = (
        0.012 * np.sin(2.0 * np.pi * (v * 30.0 + 0.10 * np.sin(u * 8.0)))
        + 0.006 * np.sin(2.0 * np.pi * (v * 80.0 + 0.07 * np.sin(u * 17.0)))
        + 0.007 * (smooth_noise(h, w, 12, rng) - 0.5)
    )
    streak = np.clip(np.sin(2.0 * np.pi * (v * 46.0 + 0.30 * np.sin(u * 5.0))), 0.0, 1.0) ** 10
    base = np.array([0.36, 0.28, 0.22] if dark else [0.80, 0.68, 0.52], dtype=np.float32)
    color = base[None, None, :] * (1.0 + grain[..., None]) - 0.030 * streak[..., None]
    color = np.clip(color, 0.0, 1.0)

    rough = (0.50 if dark else 0.55) + 0.035 * (smooth_noise(h, w, 18, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.6 * np.sin(2.0 * np.pi * (v * 30.0 + 0.10 * np.sin(u * 8.0)))
    height += 0.3 * np.sin(2.0 * np.pi * (v * 80.0 + 0.07 * np.sin(u * 17.0)))
    height += 0.2 * (smooth_noise(h, w, 10, rng) - 0.5)
    return color, rough, metal, height, 1.5


def steel_layer(h: int, w: int, rng: np.random.Generator):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    brushed = 0.020 * np.sin(2.0 * np.pi * v * 160.0) + 0.012 * (
        smooth_noise(h, w, 40, rng) - 0.5
    )
    base = np.array([0.48, 0.50, 0.52], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + brushed[..., None]), 0.0, 1.0)
    rough = 0.38 + 0.04 * (smooth_noise(h, w, 24, rng) - 0.5)
    metal = 0.45 + 0.05 * (smooth_noise(h, w, 16, rng) - 0.5)
    height = 0.15 * np.sin(2.0 * np.pi * v * 160.0) + 0.05 * (
        smooth_noise(h, w, 40, rng) - 0.5
    )
    return color, rough, metal, height, 1.0


def paint_layer(h: int, w: int, rng: np.random.Generator):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    peel = 0.018 * (smooth_noise(h, w, 30, rng) - 0.5) + 0.006 * np.sin(
        2.0 * np.pi * (u * 45.0 + v * 31.0)
    )
    base = np.array([0.52, 0.56, 0.52], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + peel[..., None]), 0.0, 1.0)
    rough = 0.55 + 0.03 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.05 * (smooth_noise(h, w, 30, rng) - 0.5)
    return color, rough, metal, height, 0.3


def board_layer(h: int, w: int, rng: np.random.Generator):
    """黑板绿：深墨绿、哑光，带极轻的粉笔擦痕。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    haze = 0.010 * (smooth_noise(h, w, 10, rng) - 0.5) + 0.004 * np.sin(
        2.0 * np.pi * (u * 3.0 + v * 2.0)
    )
    base = np.array([0.10, 0.18, 0.14], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + haze[..., None]), 0.0, 1.0)
    rough = 0.68 + 0.02 * (smooth_noise(h, w, 16, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.02 * (smooth_noise(h, w, 24, rng) - 0.5)
    return color, rough, metal, height, 0.15


def label_layer(h: int, w: int, rng: np.random.Generator):
    """编号牌/标签：冷白哑光塑料。"""
    base = np.array([0.87, 0.87, 0.83], dtype=np.float32)
    grain = 0.010 * (smooth_noise(h, w, 20, rng) - 0.5)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None]), 0.0, 1.0)
    rough = 0.48 + 0.03 * (smooth_noise(h, w, 18, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.01 * (smooth_noise(h, w, 20, rng) - 0.5)
    return color, rough, metal, height, 0.1


def lamp_layer(h: int, w: int, rng: np.random.Generator):
    """吊灯吊杆/灯罩：深灰绿烤漆金属，轻微颗粒。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    grain = 0.014 * (smooth_noise(h, w, 26, rng) - 0.5) + 0.004 * np.sin(
        2.0 * np.pi * (u * 18.0 + v * 6.0)
    )
    base = np.array([0.31, 0.33, 0.32], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None]), 0.0, 1.0)
    rough = 0.46 + 0.04 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.full_like(rough, 0.18)
    height = 0.03 * (smooth_noise(h, w, 26, rng) - 0.5)
    return color, rough, metal, height, 0.35


def glow_layer(h: int, w: int, rng: np.random.Generator):
    """吊灯匀光板：暖白半透乳白，低对比。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    haze = 0.008 * (smooth_noise(h, w, 14, rng) - 0.5) + 0.003 * np.sin(
        2.0 * np.pi * (u * 4.0 + v * 3.0)
    )
    base = np.array([0.95, 0.92, 0.84], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + haze[..., None]), 0.0, 1.0)
    rough = 0.62 + 0.02 * (smooth_noise(h, w, 16, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.01 * (smooth_noise(h, w, 18, rng) - 0.5)
    return color, rough, metal, height, 0.08


def normal_from_height(height: np.ndarray, strength: float) -> np.ndarray:
    gy, gx = np.gradient(height.astype(np.float32))
    nx = -gx * strength
    ny = -gy * strength
    nz = np.ones_like(nx)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx /= length
    ny /= length
    nz /= length
    out = np.stack([nx, ny, nz], axis=-1) * 0.5 + 0.5
    return np.clip(out, 0.0, 1.0)


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--out-dir", default="assets/art/textures/cls")
    args = ap.parse_args()
    out_dir = os.path.abspath(args.out_dir)
    os.makedirs(out_dir, exist_ok=True)

    rng = np.random.default_rng(20261128)
    albedo = np.zeros((TEX, TEX, 3), dtype=np.float32)
    orm = np.zeros((TEX, TEX, 3), dtype=np.float32)
    normal = np.zeros((TEX, TEX, 3), dtype=np.float32)

    layers = {}
    for name in ("wood", "darkwood", "steel", "paint", "board", "label", "lamp", "glow"):
        ys, xs = zone_slice(ZONES[name])
        h, w = ys.stop - ys.start, xs.stop - xs.start
        if name in ("wood", "darkwood"):
            layers[name] = wood_layer(h, w, rng, dark=(name == "darkwood"))
        elif name == "steel":
            layers[name] = steel_layer(h, w, rng)
        elif name == "board":
            layers[name] = board_layer(h, w, rng)
        elif name == "label":
            layers[name] = label_layer(h, w, rng)
        elif name == "lamp":
            layers[name] = lamp_layer(h, w, rng)
        elif name == "glow":
            layers[name] = glow_layer(h, w, rng)
        else:
            layers[name] = paint_layer(h, w, rng)

    for name, (color, rough, metal, height, strength) in layers.items():
        ys, xs = zone_slice(ZONES[name])
        albedo[ys, xs] = color
        orm[ys, xs, 0] = 1.0
        orm[ys, xs, 1] = np.clip(rough, 0.0, 1.0)
        orm[ys, xs, 2] = np.clip(metal, 0.0, 1.0)
        normal[ys, xs] = normal_from_height(height, strength)

    # 区域间留 2px 透明黑边（UV 有 2% margin，正常不会采到）。
    for name, zone in ZONES.items():
        ys, xs = zone_slice(zone)
        albedo[ys.start : ys.start + 2, xs] = 0.0
        albedo[ys.stop - 2 : ys.stop, xs] = 0.0
        albedo[ys, xs.start : xs.start + 2] = 0.0
        albedo[ys, xs.stop - 2 : xs.stop] = 0.0

    def save(arr: np.ndarray, name: str):
        path = os.path.join(out_dir, name)
        Image.fromarray((np.clip(arr, 0.0, 1.0) * 255.0 + 0.5).astype(np.uint8), "RGB").save(
            path, optimize=True
        )
        print(f"TEX {path}")

    save(albedo, "cls_trim.png")
    save(orm, "cls_orm.png")
    save(normal, "cls_normal.png")
    print(f"DONE textures={out_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
