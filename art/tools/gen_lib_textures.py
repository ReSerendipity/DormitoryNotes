"""生成 lib kit 共用的 2K trim / ORM / normal atlas（S12 图书馆资产段）。

用法（系统 Python，需要 Pillow + numpy）：

    python art/tools/gen_lib_textures.py --out-dir assets/art/textures/lib

atlas 分六区（UV 不重叠，与 build_lib.py 的 ZONE 一致）：
- wood   左上：书架/阅览桌/借阅台/门扇木纹（暖木，rough 0.55）
- book   中上：低模书脊条彩条（多色竖条 + 局部明暗，rough 0.62）
- steel  右上：把手/灯杆/桌腿拉丝钢（metallic 0.9 / rough 0.25）
- shade  左下：吊灯罩漆面（米白偏暖，rough 0.45）
- concrete 右下外段（S12b 新增）：外壳墙/基座/楼板/女儿墙水泥（浅灰，rough 0.90）
- roofdark 右下内段（S12b 新增）：屋面板/压顶/落水管深灰蓝（rough 0.80）

玻璃件走独立半透明材质（lib_glass），匀光板走自发光材质（lib_lamp_glow，底色取 shade 区）。

输出：
- lib_trim.png   sRGB albedo
- lib_orm.png    Non-Color：R=AO / G=roughness / B=metallic
- lib_normal.png Non-Color：切线空间法线
"""
from __future__ import annotations

import argparse
import os

import numpy as np
from PIL import Image

TEX = 2048

# (u0, v0, u1, v1) —— 与 build_lib.py ZONE 完全一致
ZONES = {
    "wood": (0.02, 0.52, 0.34, 0.98),
    "book": (0.36, 0.52, 0.68, 0.98),
    "steel": (0.70, 0.52, 0.98, 0.98),
    "shade": (0.02, 0.02, 0.40, 0.48),
    "concrete": (0.42, 0.02, 0.70, 0.48),
    "roofdark": (0.72, 0.02, 0.98, 0.48),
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


def wood_layer(h, w, rng):
    """暖木纹：纹理沿 V 向起伏（build 的 UV 把 U 对齐长边 → 木纹顺长边）。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    grain = (
        0.050 * np.sin(2.0 * np.pi * (v * 9.0 + 0.20 * np.sin(u * 6.0)))
        + 0.022 * np.sin(2.0 * np.pi * (v * 27.0 + 0.10 * np.sin(u * 13.0)))
        + 0.012 * (smooth_noise(h, w, 10, rng) - 0.5)
    )
    streak = np.clip(np.sin(2.0 * np.pi * (v * 15.0 + 0.25 * np.sin(u * 4.0))), 0.0, 1.0) ** 10
    base = np.array([0.46, 0.34, 0.24], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None]) - 0.045 * streak[..., None],
                    0.0, 1.0)
    rough = 0.55 + 0.04 * (smooth_noise(h, w, 18, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.6 * np.sin(2.0 * np.pi * (v * 9.0 + 0.20 * np.sin(u * 6.0)))
    height += 0.2 * (smooth_noise(h, w, 10, rng) - 0.5)
    return color, rough, metal, height, 7.0


def book_layer(h, w, rng):
    """低模书脊条：竖向彩条（每本书一条），带细微明暗与底部标签带。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]

    # 竖条分界：随机宽度 6–18 px，逐条给一个沉着的书脊色
    palette = np.array(
        [
            [0.42, 0.16, 0.12], [0.20, 0.30, 0.18], [0.16, 0.24, 0.38],
            [0.48, 0.34, 0.16], [0.30, 0.18, 0.30], [0.55, 0.48, 0.36],
            [0.22, 0.36, 0.34], [0.40, 0.22, 0.26], [0.28, 0.28, 0.30],
            [0.50, 0.40, 0.22], [0.24, 0.20, 0.16], [0.34, 0.38, 0.24],
        ],
        dtype=np.float32,
    )
    edges = [0.0]
    while edges[-1] < 1.0:
        edges.append(min(1.0, edges[-1] + float(rng.uniform(6.0, 18.0) / w)))
    color = np.zeros((h, w, 3), dtype=np.float32)
    for i in range(len(edges) - 1):
        c = palette[int(rng.integers(0, len(palette)))]
        bright = float(rng.uniform(0.82, 1.12))
        band = np.broadcast_to((u >= edges[i]) & (u < edges[i + 1]), (h, w))
        color[band] = c[None, :] * bright
    # 书脊布面颗粒 + 顶部/底部轻微阴影
    weave = 0.020 * np.sin(2.0 * np.pi * u * 260.0) + 0.015 * (
        smooth_noise(h, w, 26, rng) - 0.5)
    color *= (1.0 + weave[..., None])
    shade_top = np.clip(v / 0.10, 0.0, 1.0) * np.clip((1.0 - v) / 0.08, 0.0, 1.0)
    color *= (0.82 + 0.18 * shade_top)[..., None]
    rough = 0.62 + 0.05 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.25 * weave + 0.15 * (smooth_noise(h, w, 22, rng) - 0.5)
    return color, rough, metal, height, 3.0


def steel_layer(h, w, rng):
    """拉丝钢：竖向拉丝（沿 V），metallic 0.9 / roughness 0.25。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    brushed = 0.020 * np.sin(2.0 * np.pi * u * 220.0) + 0.010 * (
        smooth_noise(h, w, 60, rng) - 0.5)
    base = np.array([0.84, 0.85, 0.87], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + brushed[..., None]), 0.0, 1.0)
    rough = 0.25 + 0.06 * (smooth_noise(h, w, 24, rng) - 0.5) + 0.03 * np.sin(
        2.0 * np.pi * u * 220.0)
    metal = np.full_like(rough, 0.9)
    height = 0.10 * np.sin(2.0 * np.pi * u * 220.0) + 0.05 * (
        smooth_noise(h, w, 40, rng) - 0.5)
    return color, rough, metal, height, 2.0


def shade_layer(h, w, rng):
    """灯罩漆面：米白偏暖，细密橘皮。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    mottling = (smooth_noise(h, w, 14, rng) - 0.5)[..., None]
    peel = 0.010 * smooth_noise(h, w, 80, rng)
    base = np.array([0.90, 0.87, 0.79], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + 0.04 * mottling + peel[..., None] * 0.4),
                    0.0, 1.0)
    rough = 0.45 + 0.05 * (smooth_noise(h, w, 16, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = peel + 0.15 * (smooth_noise(h, w, 20, rng) - 0.5)
    return color, rough, metal, height, 3.0


def concrete_layer(h, w, rng):
    """水泥：浅灰细颗粒 + 微弱竖向雨痕，rough 0.90。"""
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    grain = 0.030 * (smooth_noise(h, w, 24, rng) - 0.5)
    streak = 0.018 * np.sin(2.0 * np.pi * (u * 7.0 + 0.3 * np.sin(v * 3.0)))
    base = np.array([0.62, 0.64, 0.66], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None] + streak[..., None]), 0.0, 1.0)
    rough = 0.90 + 0.03 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.35 * (smooth_noise(h, w, 24, rng) - 0.5) + 0.10 * streak
    return color, rough, metal, height, 4.0


def roofdark_layer(h, w, rng):
    """屋面深灰蓝：细颗粒，rough 0.80。"""
    grain = 0.025 * (smooth_noise(h, w, 30, rng) - 0.5)
    base = np.array([0.26, 0.30, 0.36], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None]), 0.0, 1.0)
    rough = 0.80 + 0.04 * (smooth_noise(h, w, 22, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.3 * (smooth_noise(h, w, 30, rng) - 0.5)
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
    ap.add_argument("--out-dir", default="assets/art/textures/lib")
    args = ap.parse_args()
    out_dir = os.path.abspath(args.out_dir)
    os.makedirs(out_dir, exist_ok=True)

    rng = np.random.default_rng(20261129)
    albedo = np.zeros((TEX, TEX, 3), dtype=np.float32)
    orm = np.zeros((TEX, TEX, 3), dtype=np.float32)
    normal = np.zeros((TEX, TEX, 3), dtype=np.float32)

    builders = {
        "wood": lambda h, w: wood_layer(h, w, rng),
        "book": lambda h, w: book_layer(h, w, rng),
        "steel": lambda h, w: steel_layer(h, w, rng),
        "shade": lambda h, w: shade_layer(h, w, rng),
        "concrete": lambda h, w: concrete_layer(h, w, rng),
        "roofdark": lambda h, w: roofdark_layer(h, w, rng),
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

    save(albedo, "lib_trim.png")
    save(orm, "lib_orm.png")
    save(normal, "lib_normal.png")
    print(f"DONE textures={out_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
