"""生成 hall kit 共用的 2K trim / ORM / normal atlas（S07 水房 + 门厅走廊）。

用法（系统 Python，需要 Pillow + numpy）：

    python art/tools/gen_hall_textures.py --out-dir assets/art/textures/hall

atlas 分五区（UV 不重叠，与 build_hall.py 的 ZONE 一致）：
- red     左上：消防栓箱红漆（roughness 0.55）
- chrome  中上：龙头/水槽/管路/扶手/信箱门镀铬（metallic 0.9 / roughness 0.25）
- wood    右上：公告栏木框（暖木）
- paper   左下：告示纸面 / 标识条
- steel   中下：信箱壳体灰钢

纹理方向：U 沿件长边（build_hall 的 UV 把 U 对齐每个面的长边）。

输出：
- hall_trim.png   sRGB albedo
- hall_orm.png    Non-Color：R=AO / G=roughness / B=metallic
- hall_normal.png Non-Color：切线空间法线
"""
from __future__ import annotations

import argparse
import os

import numpy as np
from PIL import Image

TEX = 2048

# (u0, v0, u1, v1) —— 与 build_hall.py ZONE 完全一致
ZONES = {
    "red": (0.02, 0.52, 0.34, 0.98),
    "chrome": (0.36, 0.52, 0.68, 0.98),
    "wood": (0.70, 0.52, 0.98, 0.98),
    "paper": (0.02, 0.02, 0.40, 0.48),
    "steel": (0.42, 0.02, 0.72, 0.48),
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


def paint_layer(h, w, rng, base, rough, metal, peel=0.012):
    """喷漆面：细密橘皮起伏，颜色基本均匀。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    mottling = (smooth_noise(h, w, 12, rng) - 0.5)[..., None]
    orange = (peel * smooth_noise(h, w, 90, rng)
              + 0.4 * peel * np.sin(2.0 * np.pi * (u * 60.0 + v * 47.0)))[..., None]
    color = np.clip(base[None, None, :] * (1.0 + 0.05 * mottling + orange * 0.35), 0.0, 1.0)
    rough_a = rough + 0.05 * (smooth_noise(h, w, 16, rng) - 0.5)
    metal_a = np.full_like(rough_a, metal)
    height = orange[..., 0] + 0.2 * (smooth_noise(h, w, 24, rng) - 0.5)
    return color, rough_a, metal_a, height, 3.0


def chrome_layer(h, w, rng):
    """镀铬：竖向拉丝（沿 V），metallic 0.9 / roughness 0.25。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    brushed = 0.020 * np.sin(2.0 * np.pi * u * 220.0) + 0.010 * (
        smooth_noise(h, w, 60, rng) - 0.5)
    base = np.array([0.86, 0.87, 0.90], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + brushed[..., None]), 0.0, 1.0)
    rough = 0.25 + 0.06 * (smooth_noise(h, w, 24, rng) - 0.5) + 0.03 * np.sin(
        2.0 * np.pi * u * 220.0)
    metal = np.full_like(rough, 0.9)
    height = 0.10 * np.sin(2.0 * np.pi * u * 220.0) + 0.05 * (
        smooth_noise(h, w, 40, rng) - 0.5)
    return color, rough, metal, height, 2.0


def wood_layer(h, w, rng):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    grain = (
        0.050 * np.sin(2.0 * np.pi * (v * 9.0 + 0.20 * np.sin(u * 6.0)))
        + 0.022 * np.sin(2.0 * np.pi * (v * 27.0 + 0.10 * np.sin(u * 13.0)))
        + 0.012 * (smooth_noise(h, w, 10, rng) - 0.5)
    )
    streak = np.clip(np.sin(2.0 * np.pi * (v * 15.0 + 0.25 * np.sin(u * 4.0))), 0.0, 1.0) ** 10
    base = np.array([0.44, 0.33, 0.24], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None]) - 0.045 * streak[..., None],
                    0.0, 1.0)
    rough = 0.55 + 0.04 * (smooth_noise(h, w, 18, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.6 * np.sin(2.0 * np.pi * (v * 9.0 + 0.20 * np.sin(u * 6.0)))
    height += 0.2 * (smooth_noise(h, w, 10, rng) - 0.5)
    return color, rough, metal, height, 7.0


def paper_layer(h, w, rng):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    weave = 0.012 * np.sin(2.0 * np.pi * u * 140.0) + 0.012 * np.sin(
        2.0 * np.pi * v * 140.0) + 0.010 * (smooth_noise(h, w, 22, rng) - 0.5)
    base = np.array([0.90, 0.88, 0.80], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + weave[..., None]), 0.0, 1.0)
    rough = 0.90 + 0.03 * (smooth_noise(h, w, 18, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.3 * weave + 0.2 * (smooth_noise(h, w, 18, rng) - 0.5)
    return color, rough, metal, height, 2.0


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
    ap.add_argument("--out-dir", default="assets/art/textures/hall")
    args = ap.parse_args()
    out_dir = os.path.abspath(args.out_dir)
    os.makedirs(out_dir, exist_ok=True)

    rng = np.random.default_rng(20261129)
    albedo = np.zeros((TEX, TEX, 3), dtype=np.float32)
    orm = np.zeros((TEX, TEX, 3), dtype=np.float32)
    normal = np.zeros((TEX, TEX, 3), dtype=np.float32)

    builders = {
        "red": lambda h, w: paint_layer(h, w, rng, np.array([0.60, 0.07, 0.06]), 0.55, 0.0),
        "chrome": lambda h, w: chrome_layer(h, w, rng),
        "wood": lambda h, w: wood_layer(h, w, rng),
        "paper": lambda h, w: paper_layer(h, w, rng),
        "steel": lambda h, w: paint_layer(h, w, rng, np.array([0.42, 0.45, 0.48]), 0.45, 0.35,
                                          peel=0.008),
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
        albedo[ys.start: ys.start + 2, xs] = 0.0
        albedo[ys.stop - 2: ys.stop, xs] = 0.0
        albedo[ys, xs.start: xs.start + 2] = 0.0
        albedo[ys, xs.stop - 2: xs.stop] = 0.0

    def save(arr: np.ndarray, name: str):
        path = os.path.join(out_dir, name)
        Image.fromarray((np.clip(arr, 0.0, 1.0) * 255.0 + 0.5).astype(np.uint8), "RGB").save(
            path, optimize=True)
        print(f"TEX {path}")

    save(albedo, "hall_trim.png")
    save(orm, "hall_orm.png")
    save(normal, "hall_normal.png")
    print(f"DONE textures={out_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
