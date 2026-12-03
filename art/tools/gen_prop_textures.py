"""生成 prop kit 共用的 2K trim / ORM / normal atlas（S21）。

用法（系统 Python，需要 Pillow + numpy）：

    python art/tools/gen_prop_textures.py --out-dir assets/art/textures/prop

atlas 分八区（见 prop_atlas.py）：木/铁/漆/深木/白漆/水泥/旗红/钢。
八区颜色取自旧代码 `GeometryKit.Solid` 的实色（BenchWood、BenchMetalWear、
TrashCan、LineWhite、FlagBase、FlagRed、FlagPole），换资产后色相不变，
只把「平涂」换成「有颗粒/磨损的漆面」。

输出：
- prop_trim.png   sRGB albedo
- prop_orm.png    Non-Color：R=AO / G=roughness / B=metallic
- prop_normal.png Non-Color：切线空间法线
"""
from __future__ import annotations

import argparse
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from prop_atlas import ZONE as ZONES  # noqa: E402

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


def wood_layer(h: int, w: int, rng: np.random.Generator, base, grain_scale: float, rough0: float):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    grain = (
        0.013 * np.sin(2.0 * np.pi * (v * 26.0 * grain_scale + 0.10 * np.sin(u * 7.0)))
        + 0.006 * np.sin(2.0 * np.pi * (v * 74.0 * grain_scale + 0.06 * np.sin(u * 15.0)))
        + 0.008 * (smooth_noise(h, w, 10, rng) - 0.5)
    )
    color = np.clip(np.array(base, dtype=np.float32)[None, None, :] * (1.0 + grain[..., None]), 0.0, 1.0)
    rough = rough0 + 0.04 * (smooth_noise(h, w, 16, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.5 * np.sin(2.0 * np.pi * (v * 26.0 * grain_scale)) + 0.2 * (
        smooth_noise(h, w, 10, rng) - 0.5
    )
    return color, rough, metal, height, 1.3


def iron_layer(h: int, w: int, rng: np.random.Generator):
    """深铁灰：细颗粒 + 少量擦痕，金属度中等（真正锈渍由运行时 MetalWear shader 叠）。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    scratch = np.clip(np.sin(2.0 * np.pi * (v * 120.0 + 0.4 * np.sin(u * 9.0))), 0.0, 1.0) ** 14
    grain = 0.016 * (smooth_noise(h, w, 34, rng) - 0.5) - 0.020 * scratch
    base = np.array([0.235, 0.245, 0.255], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None]), 0.0, 1.0)
    rough = 0.46 + 0.05 * (smooth_noise(h, w, 22, rng) - 0.5)
    metal = 0.42 + 0.06 * (smooth_noise(h, w, 14, rng) - 0.5)
    height = 0.06 * (smooth_noise(h, w, 34, rng) - 0.5) - 0.1 * scratch
    return color, rough, metal, height, 0.6


def paint_layer(h: int, w: int, rng: np.random.Generator):
    """墨绿漆桶身：轻微橘皮 + 雨渍压暗。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    peel = 0.014 * (smooth_noise(h, w, 26, rng) - 0.5) + 0.006 * np.sin(
        2.0 * np.pi * (u * 38.0 + v * 27.0)
    )
    stain = 0.03 * smooth_noise(h, w, 6, rng)
    base = np.array([0.25, 0.30, 0.28], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + peel[..., None]) * (1.0 - stain[..., None]), 0.0, 1.0)
    rough = 0.52 + 0.03 * (smooth_noise(h, w, 18, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.04 * (smooth_noise(h, w, 26, rng) - 0.5)
    return color, rough, metal, height, 0.25


def white_layer(h: int, w: int, rng: np.random.Generator):
    """道闸白漆：偏冷、带一点旧漆发灰。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    grain = 0.010 * (smooth_noise(h, w, 20, rng) - 0.5) + 0.004 * np.sin(
        2.0 * np.pi * (u * 12.0 + v * 5.0)
    )
    base = np.array([0.90, 0.90, 0.875], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None]), 0.0, 1.0)
    rough = 0.44 + 0.03 * (smooth_noise(h, w, 16, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.01 * (smooth_noise(h, w, 20, rng) - 0.5)
    return color, rough, metal, height, 0.06


def concrete_layer(h: int, w: int, rng: np.random.Generator):
    """水泥：骨料斑点 + 低频污渍。"""
    speck = smooth_noise(h, w, 220, rng)
    color = np.array([0.55, 0.55, 0.52], dtype=np.float32)[None, None, :] * (
        1.0 + 0.10 * (speck[..., None] - 0.5)
    )
    blot = smooth_noise(h, w, 7, rng)
    color = np.clip(color * (1.0 - 0.06 * blot[..., None]), 0.0, 1.0)
    rough = 0.86 + 0.03 * (smooth_noise(h, w, 18, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.08 * (smooth_noise(h, w, 60, rng) - 0.5)
    return color, rough, metal, height, 1.0


def red_layer(h: int, w: int, rng: np.random.Generator):
    """旗红布面：细密织纹 + 沿旗面方向的软褶皱明暗。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    weave = 0.010 * np.sin(2.0 * np.pi * (u * 260.0 + v * 260.0))
    fold = 0.030 * np.sin(2.0 * np.pi * (u * 3.0 + 0.25 * np.sin(v * 2.0)))
    base = np.array([0.70, 0.12, 0.12], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + (weave + fold)[..., None]), 0.0, 1.0)
    rough = 0.74 + 0.03 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.5 * fold + 0.15 * weave
    return color, rough, metal, height, 1.2


def steel_layer(h: int, w: int, rng: np.random.Generator):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    brushed = 0.018 * np.sin(2.0 * np.pi * v * 180.0) + 0.010 * (
        smooth_noise(h, w, 36, rng) - 0.5
    )
    base = np.array([0.66, 0.67, 0.69], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + brushed[..., None]), 0.0, 1.0)
    rough = 0.36 + 0.04 * (smooth_noise(h, w, 22, rng) - 0.5)
    metal = 0.55 + 0.05 * (smooth_noise(h, w, 14, rng) - 0.5)
    height = 0.10 * np.sin(2.0 * np.pi * v * 180.0) + 0.0 * u
    return color, rough, metal, height, 0.8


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
    ap.add_argument("--out-dir", default="assets/art/textures/prop")
    args = ap.parse_args()
    out_dir = os.path.abspath(args.out_dir)
    os.makedirs(out_dir, exist_ok=True)

    rng = np.random.default_rng(20261203)
    albedo = np.zeros((TEX, TEX, 3), dtype=np.float32)
    orm = np.zeros((TEX, TEX, 3), dtype=np.float32)
    normal = np.zeros((TEX, TEX, 3), dtype=np.float32)

    layers = {}
    for name in ZONES:
        ys, xs = zone_slice(ZONES[name])
        h, w = ys.stop - ys.start, xs.stop - xs.start
        if name == "wood":
            layers[name] = wood_layer(h, w, rng, (0.45, 0.34, 0.24), 1.0, 0.55)
        elif name == "wood_dark":
            layers[name] = wood_layer(h, w, rng, (0.32, 0.23, 0.16), 1.3, 0.58)
        elif name == "iron":
            layers[name] = iron_layer(h, w, rng)
        elif name == "paint":
            layers[name] = paint_layer(h, w, rng)
        elif name == "white":
            layers[name] = white_layer(h, w, rng)
        elif name == "concrete":
            layers[name] = concrete_layer(h, w, rng)
        elif name == "red":
            layers[name] = red_layer(h, w, rng)
        else:
            layers[name] = steel_layer(h, w, rng)

    for name, (color, rough, metal, height, strength) in layers.items():
        ys, xs = zone_slice(ZONES[name])
        albedo[ys, xs] = color
        orm[ys, xs, 0] = 1.0
        orm[ys, xs, 1] = np.clip(rough, 0.0, 1.0)
        orm[ys, xs, 2] = np.clip(metal, 0.0, 1.0)
        normal[ys, xs] = normal_from_height(height, strength)

    # 区域间留 2px 黑边（UV 有 2% margin，正常采不到）。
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

    save(albedo, "prop_trim.png")
    save(orm, "prop_orm.png")
    save(normal, "prop_normal.png")
    print(f"DONE textures={out_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
