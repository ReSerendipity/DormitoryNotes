"""生成 teach kit（教学楼外壳 S09）共用的 2K trim / ORM / normal atlas。

用法（系统 Python，需要 Pillow + numpy）：

    python art/tools/gen_teach_textures.py --out-dir assets/art/textures/teach

atlas 分四区（UV 不重叠，与 build_teach.py 的 ZONE 一致）：
- wall      左上：外墙涂料（浅灰蓝，roughness 0.85，细颗粒 + 轻微雨痕）
- concrete  右上：水泥檐口/雨篷/台阶/勒脚上身（roughness 0.90，骨料斑）
- plinth    左下：勒脚深色（0.34/0.35/0.36，roughness 0.88）
- metal     右下：金属压顶（metallic 0.70 / roughness 0.35，拉丝）

输出：
- teach_trim.png   sRGB albedo
- teach_orm.png    Non-Color：R=AO(1.0) / G=roughness / B=metallic
- teach_normal.png Non-Color：切线空间法线
"""
from __future__ import annotations

import argparse
import os

import numpy as np
from PIL import Image

TEX = 2048

# (u0, v0, u1, v1) —— 与 build_teach.py ZONE 完全一致
ZONES = {
    "wall": (0.02, 0.52, 0.48, 0.98),
    "concrete": (0.52, 0.52, 0.98, 0.98),
    "plinth": (0.02, 0.02, 0.48, 0.48),
    "metal": (0.52, 0.02, 0.98, 0.48),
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


def paint_layer(h, w, rng, base, rough, metal, peel=0.010, rain=0.0):
    """涂料/水泥面：细橘皮起伏 + 可选竖向雨痕。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    mottling = (smooth_noise(h, w, 10, rng) - 0.5)[..., None]
    orange = (peel * smooth_noise(h, w, 110, rng)
              + 0.35 * peel * np.sin(2.0 * np.pi * (u * 90.0 + v * 61.0)))[..., None]
    streak = np.zeros((h, w, 1), dtype=np.float32)
    if rain > 0.0:
        # 竖向流挂：低频竖条 × 高频抖动，沿 V 拉长
        bands = np.clip(np.sin(2.0 * np.pi * (u * 26.0 + 0.15 * np.sin(v * 7.0))), 0.0, 1.0) ** 6
        streak = (rain * bands * (0.4 + 0.6 * smooth_noise(h, w, 8, rng)))[..., None]
    color = np.clip(base[None, None, :] * (1.0 + 0.045 * mottling + orange * 0.30) - streak,
                    0.0, 1.0)
    rough_a = rough + 0.05 * (smooth_noise(h, w, 14, rng) - 0.5) + 0.10 * streak[..., 0]
    metal_a = np.full_like(rough_a, metal)
    height = orange[..., 0] + 0.25 * (smooth_noise(h, w, 26, rng) - 0.5) + 0.6 * streak[..., 0]
    return color, rough_a, metal_a, height, 3.0


def metal_layer(h, w, rng):
    """拉丝金属：横向刷痕（沿 U），metallic 0.70 / roughness 0.35。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    brushed = 0.022 * np.sin(2.0 * np.pi * u * 260.0) + 0.012 * (
        smooth_noise(h, w, 80, rng) - 0.5)
    base = np.array([0.560, 0.575, 0.590], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + brushed[..., None]), 0.0, 1.0)
    rough = 0.35 + 0.05 * (smooth_noise(h, w, 20, rng) - 0.5) + 0.03 * np.sin(
        2.0 * np.pi * u * 260.0)
    metal = np.full_like(rough, 0.70)
    height = 0.10 * np.sin(2.0 * np.pi * u * 260.0) + 0.06 * (
        smooth_noise(h, w, 40, rng) - 0.5)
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
    ap.add_argument("--out-dir", default="assets/art/textures/teach")
    args = ap.parse_args()
    out_dir = os.path.abspath(args.out_dir)
    os.makedirs(out_dir, exist_ok=True)

    rng = np.random.default_rng(20261129)
    albedo = np.zeros((TEX, TEX, 3), dtype=np.float32)
    orm = np.zeros((TEX, TEX, 3), dtype=np.float32)
    normal = np.zeros((TEX, TEX, 3), dtype=np.float32)

    builders = {
        # 外墙涂料：Code BuildingWall("BuildingTeaching", 8f9698) → 浅灰蓝
        "wall": lambda h, w: paint_layer(h, w, rng, np.array([0.561, 0.588, 0.596]),
                                         0.85, 0.0, peel=0.008, rain=0.030),
        # 水泥檐口：Vis_TeachConcrete 0.62/0.60/0.565
        "concrete": lambda h, w: paint_layer(h, w, rng, np.array([0.620, 0.600, 0.565]),
                                             0.90, 0.0, peel=0.014, rain=0.0),
        # 勒脚深色：PlinthBand 0.34/0.35/0.36
        "plinth": lambda h, w: paint_layer(h, w, rng, np.array([0.340, 0.350, 0.360]),
                                           0.88, 0.0, peel=0.018, rain=0.050),
        "metal": lambda h, w: metal_layer(h, w, rng),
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

    save(albedo, "teach_trim.png")
    save(orm, "teach_orm.png")
    save(normal, "teach_normal.png")
    print(f"DONE textures={out_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
