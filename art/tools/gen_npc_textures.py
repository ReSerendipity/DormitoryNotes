"""生成 npc kit 共用的 2K 校服 atlas / ORM / normal（S08 学生校服）。

用法（系统 Python，需要 Pillow + numpy）：

    python art/tools/gen_npc_textures.py --out-dir assets/art/textures/npc

atlas 分八区（UV 不重叠，与 build_npc_uniforms.py 的 ZONES 完全一致）：
- summer_top    近白衬衫（夏）
- summer_pants  藏青裤（夏/秋）
- autumn_jacket 深灰蓝外套（秋）
- autumn_pants  灰裤（秋）
- zipper_metal  拉链/纽扣金属
- pe_blue       运动蓝（体育）
- stripe_white  纯白条（几何白条的贴色）
- cuff_gray     罗纹袖口/腰头

输出：
- npc_uni_atlas.png  sRGB albedo
- npc_uni_orm.png    Non-Color：R=AO / G=roughness / B=metallic
- npc_uni_normal.png Non-Color：切线空间法线
"""
from __future__ import annotations

import argparse
import os

import numpy as np
from PIL import Image

TEX = 2048

# (u0, v0, u1, v1) —— 与 build_npc_uniforms.py ZONES 完全一致
ZONES = {
    "summer_top": (0.02, 0.78, 0.24, 0.98),
    "summer_pants": (0.26, 0.78, 0.48, 0.98),
    "autumn_jacket": (0.50, 0.78, 0.72, 0.98),
    "autumn_pants": (0.74, 0.78, 0.96, 0.98),
    "zipper_metal": (0.02, 0.54, 0.10, 0.74),
    "pe_blue": (0.12, 0.54, 0.34, 0.74),
    "stripe_white": (0.36, 0.54, 0.44, 0.74),
    "cuff_gray": (0.46, 0.54, 0.54, 0.74),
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


def cloth_layer(h, w, rng, base, rough, metal, weave=0.010):
    """布料：细密织纹 + 轻微起绒，颜色基本均匀。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    fabric = (weave * np.sin(2.0 * np.pi * u * 260.0)
              + weave * np.sin(2.0 * np.pi * v * 260.0)
              + 0.5 * weave * np.sin(2.0 * np.pi * (u + v) * 130.0))
    mottling = 0.05 * (smooth_noise(h, w, 14, rng) - 0.5)
    color = np.clip(base[None, None, :] * (1.0 + fabric[..., None] + mottling[..., None]),
                    0.0, 1.0)
    rough_a = rough + 0.06 * (smooth_noise(h, w, 18, rng) - 0.5)
    metal_a = np.full_like(rough_a, metal)
    height = 0.7 * fabric + 0.2 * (smooth_noise(h, w, 26, rng) - 0.5)
    return color, rough_a, metal_a, height, 2.5


def metal_layer(h, w, rng):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    brushed = 0.018 * np.sin(2.0 * np.pi * u * 240.0) + 0.008 * (
        smooth_noise(h, w, 60, rng) - 0.5)
    base = np.array([0.78, 0.79, 0.82], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + brushed[..., None]), 0.0, 1.0)
    rough = 0.30 + 0.05 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.full_like(rough, 0.9)
    # 竖向拉丝只沿 U 变化，也要广播成 (h, w)，否则法线梯度在 V 向退化解错。
    height = np.broadcast_to(0.6 * np.sin(2.0 * np.pi * u * 240.0), (h, w)).copy()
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
    ap.add_argument("--out-dir", default="assets/art/textures/npc")
    args = ap.parse_args()
    out_dir = os.path.abspath(args.out_dir)
    os.makedirs(out_dir, exist_ok=True)

    rng = np.random.default_rng(20261129)
    albedo = np.zeros((TEX, TEX, 3), dtype=np.float32)
    orm = np.zeros((TEX, TEX, 3), dtype=np.float32)
    normal = np.zeros((TEX, TEX, 3), dtype=np.float32)

    builders = {
        "summer_top": lambda h, w: cloth_layer(h, w, rng, np.array([0.90, 0.91, 0.94]), 0.85, 0.0),
        "summer_pants": lambda h, w: cloth_layer(h, w, rng, np.array([0.16, 0.22, 0.38]), 0.82, 0.0),
        "autumn_jacket": lambda h, w: cloth_layer(h, w, rng, np.array([0.20, 0.24, 0.30]), 0.80, 0.0),
        "autumn_pants": lambda h, w: cloth_layer(h, w, rng, np.array([0.45, 0.47, 0.50]), 0.84, 0.0),
        "zipper_metal": lambda h, w: metal_layer(h, w, rng),
        "pe_blue": lambda h, w: cloth_layer(h, w, rng, np.array([0.12, 0.35, 0.70]), 0.78, 0.0),
        "stripe_white": lambda h, w: cloth_layer(h, w, rng, np.array([0.95, 0.95, 0.95]), 0.80, 0.0,
                                          weave=0.006),
        "cuff_gray": lambda h, w: cloth_layer(h, w, rng, np.array([0.35, 0.37, 0.40]), 0.86, 0.0,
                                        weave=0.016),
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

    # 区域间留 2px 黑边（UV 有 margin，正常不会采到）。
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

    save(albedo, "npc_uni_atlas.png")
    save(orm, "npc_uni_orm.png")
    save(normal, "npc_uni_normal.png")
    print(f"DONE textures={out_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
