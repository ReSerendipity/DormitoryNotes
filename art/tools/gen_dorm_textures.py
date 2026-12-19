"""生成 dorm kit 共用的 2K trim / ORM / normal atlas（S05）。

用法（系统 Python，需要 Pillow + numpy）：

    python art/tools/gen_dorm_textures.py --out-dir assets/art/textures/dorm

atlas 分五区（UV 不重叠，与 build_dorm.py 的 ZONE 一致）：
- wood     左上：书桌/凳/床头柜的暖木
- iron     右上：床架、护栏、床头/尾板、桌抽屉拉手（深灰金属）
- linen    左下：床垫、枕头（米白织物）
- quilt    下中：被褥（蓝灰织物）
- darkwood 右下：桌斗/抽屉面、床下储物箱（深木）

木纹沿 U 方向（build_dorm 的 UV 把 U 对齐每个面的长边，即「纹理沿长边、UV 不旋转」）。

输出：
- dorm_trim.png   sRGB albedo
- dorm_orm.png    Non-Color：R=AO / G=roughness / B=metallic
- dorm_normal.png Non-Color：切线空间法线
"""
from __future__ import annotations

import argparse
import os

import numpy as np
from PIL import Image

TEX = 2048

# (u0, v0, u1, v1) —— 与 build_dorm.py ZONE 完全一致
ZONES = {
    "wood": (0.02, 0.52, 0.48, 0.98),
    "iron": (0.52, 0.52, 0.98, 0.98),
    "linen": (0.02, 0.02, 0.34, 0.48),
    "quilt": (0.35, 0.02, 0.66, 0.48),
    "darkwood": (0.67, 0.02, 0.98, 0.48),
}


def zone_pixels(zone):
    u0, v0, u1, v1 = zone
    x0, x1 = int(u0 * TEX), int(u1 * TEX)
    y0, y1 = int((1.0 - v1) * TEX), int((1.0 - v0) * TEX)
    return (y1 - y0, x1 - x0)


def zone_slice(zone):
    u0, v0, u1, v1 = zone
    x0, x1 = int(u0 * TEX), int(u1 * TEX)
    y0, y1 = int((1.0 - v1) * TEX), int((1.0 - v0) * TEX)
    return slice(y0, y1), slice(x0, x1)


def smooth_noise(h: int, w: int, cells: int, rng: np.random.Generator) -> np.ndarray:
    grid = rng.random((cells + 1, cells + 1), dtype=np.float32)
    img = Image.fromarray((grid * 255).astype(np.uint8), mode="L")
    img = img.resize((w, h), Image.BICUBIC)
    return np.asarray(img, dtype=np.float32) / 255.0


def wood_layer(h: int, w: int, rng: np.random.Generator, dark: bool):
    """木纹沿 U 方向：颜色只随 V 变化（平行于 U 的纹线）。

    2026-12-19 外观审查「衣柜木纹斑马」：原来是 12/34 道等高对比正弦带 + 21 道窄 streak，
    衣柜门 UV 一铺开就是一条条竖直亮暗条纹（像斑马/灯芯绒）。改成低对比 + 长波 +
    横向摆动（wobble）+ 低频斑驳，读成木纹而不是条纹；色相/base 不变。
    """
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    wobble = smooth_noise(h, w, 4, rng) - 0.5
    grain = (
        0.022 * np.sin(2.0 * np.pi * (v * 3.0 + 0.30 * np.sin(u * 3.3) + 0.60 * wobble))
        + 0.010 * np.sin(2.0 * np.pi * (v * 9.0 + 0.20 * np.sin(u * 6.0)))
        + 0.006 * np.sin(2.0 * np.pi * (v * 26.0 + 0.12 * np.sin(u * 13.0)))
        + 0.020 * (smooth_noise(h, w, 8, rng) - 0.5)
    )
    streak = np.clip(np.sin(2.0 * np.pi * (v * 4.0 + 0.30 * np.sin(u * 2.7) + 0.4 * wobble)), 0.0, 1.0) ** 4
    base = np.array([0.36, 0.27, 0.20] if dark else [0.78, 0.65, 0.48], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None]) - 0.028 * streak[..., None], 0.0, 1.0)

    rough = (0.52 if dark else 0.56) + 0.035 * (smooth_noise(h, w, 18, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.35 * np.sin(2.0 * np.pi * (v * 3.0 + 0.30 * np.sin(u * 3.3) + 0.60 * wobble))
    height += 0.16 * np.sin(2.0 * np.pi * (v * 9.0 + 0.20 * np.sin(u * 6.0)))
    height += 0.25 * (smooth_noise(h, w, 8, rng) - 0.5)
    return color, rough, metal, height, 5.0


def iron_layer(h: int, w: int, rng: np.random.Generator):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    brushed = 0.018 * np.sin(2.0 * np.pi * u * 170.0) + 0.012 * (
        smooth_noise(h, w, 40, rng) - 0.5
    )
    base = np.array([0.29, 0.30, 0.32], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + brushed[..., None]), 0.0, 1.0)
    rough = 0.44 + 0.05 * (smooth_noise(h, w, 24, rng) - 0.5)
    metal = 0.50 + 0.05 * (smooth_noise(h, w, 16, rng) - 0.5)
    height = 0.12 * np.sin(2.0 * np.pi * u * 170.0) + 0.04 * (
        smooth_noise(h, w, 40, rng) - 0.5
    )
    return color, rough, metal, height, 2.0


def linen_layer(h: int, w: int, rng: np.random.Generator):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    weave = (
        0.020 * np.sin(2.0 * np.pi * u * 150.0)
        + 0.020 * np.sin(2.0 * np.pi * v * 150.0)
        + 0.015 * (smooth_noise(h, w, 26, rng) - 0.5)
    )
    base = np.array([0.92, 0.89, 0.82], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + weave[..., None]), 0.0, 1.0)
    rough = 0.82 + 0.04 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.5 * np.sin(2.0 * np.pi * u * 150.0) + 0.5 * np.sin(2.0 * np.pi * v * 150.0)
    height += 0.2 * (smooth_noise(h, w, 20, rng) - 0.5)
    return color, rough, metal, height, 3.0


def quilt_layer(h: int, w: int, rng: np.random.Generator):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    # 45° 菱形绗缝：两条对角线方向的浅沟
    diag = np.sin(2.0 * np.pi * (u + v) * 7.0) + np.sin(2.0 * np.pi * (u - v) * 7.0)
    seam = np.clip(0.5 + 0.5 * diag, 0.0, 1.0) ** 6
    weave = 0.016 * np.sin(2.0 * np.pi * u * 120.0) + 0.016 * np.sin(
        2.0 * np.pi * v * 120.0
    )
    base = np.array([0.35, 0.47, 0.55], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + weave[..., None]) - 0.045 * seam[..., None], 0.0, 1.0)
    rough = 0.86 + 0.03 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.4 * diag + 0.2 * weave + 0.2 * (smooth_noise(h, w, 16, rng) - 0.5)
    return color, rough, metal, height, 3.0


def normal_from_height(height: np.ndarray, strength: float) -> np.ndarray:
    gy, gx = np.gradient(height.astype(np.float32))
    nx = -gx * strength
    ny = -gy * strength
    nz = np.ones_like(nx)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx /= length
    ny /= length
    nz /= length
    return np.clip(np.stack([nx, ny, nz], axis=-1) * 0.5 + 0.5, 0.0, 1.0)


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--out-dir", default="assets/art/textures/dorm")
    args = ap.parse_args()
    out_dir = os.path.abspath(args.out_dir)
    os.makedirs(out_dir, exist_ok=True)

    rng = np.random.default_rng(20261128)
    albedo = np.zeros((TEX, TEX, 3), dtype=np.float32)
    orm = np.zeros((TEX, TEX, 3), dtype=np.float32)
    normal = np.zeros((TEX, TEX, 3), dtype=np.float32)

    builders = {
        "wood": lambda h, w: wood_layer(h, w, rng, dark=False),
        "iron": lambda h, w: iron_layer(h, w, rng),
        "linen": lambda h, w: linen_layer(h, w, rng),
        "quilt": lambda h, w: quilt_layer(h, w, rng),
        "darkwood": lambda h, w: wood_layer(h, w, rng, dark=True),
    }

    for name, zone in ZONES.items():
        h, w = zone_pixels(zone)
        color, rough, metal, height, strength = builders[name](h, w)
        ys, xs = zone_slice(zone)
        albedo[ys, xs] = color
        orm[ys, xs, 0] = 1.0
        orm[ys, xs, 1] = np.clip(rough, 0.0, 1.0)
        orm[ys, xs, 2] = np.clip(metal, 0.0, 1.0)
        normal[ys, xs] = normal_from_height(height, strength)
        print(f"ZONE {name} px={w}x{h}")

    # 区域间留 2px 黑边（UV 有 2% margin，正常不会采到）。
    for zone in ZONES.values():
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

    save(albedo, "dorm_trim.png")
    save(orm, "dorm_orm.png")
    save(normal, "dorm_normal.png")
    print(f"DONE textures={out_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
