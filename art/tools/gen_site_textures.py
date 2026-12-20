"""生成 S13 两个 kit 的 2K atlas：食堂 `cant_*` 与 门卫/校门 `gate_*`。

用法（系统 Python，需要 Pillow + numpy）：

    python art/tools/gen_site_textures.py --kit cant
    python art/tools/gen_site_textures.py --kit gate

六区布局与 `build_cant.py` / `build_gate.py` 的 ZONE 完全一致（3 列 × 2 行，UV 2% 内缩）：

cant：plaster 墙内面/顶棚 · tile 地砖 · steel 台面/盆/桶/桌腿 · wood 桌面/凳面 ·
      paint 门窗框漆 · roofdark 屋面/排烟件
gate：stone 石材 · plaster 室内墙 · steel 铁件/井盖 · asphalt 沥青 ·
      tactile 黄色盲道 · roofdark 屋面/雨篷底

输出（与 lib 同口径）：`<kit>_trim.png` / `<kit>_orm.png` / `<kit>_normal.png`。
ORM：R=AO（全 1）G=roughness B=metallic。
"""
from __future__ import annotations

import argparse
import os

import numpy as np
from PIL import Image

TEX = 2048

ZONES = {
    "plaster": (0.02, 0.66, 0.33, 0.98),
    "tile": (0.35, 0.66, 0.66, 0.98),
    "steel": (0.68, 0.66, 0.98, 0.98),
    "wood": (0.02, 0.35, 0.33, 0.65),
    "paint": (0.35, 0.35, 0.66, 0.65),
    "stone": (0.68, 0.35, 0.98, 0.65),
    "asphalt": (0.02, 0.02, 0.33, 0.32),
    "tactile": (0.35, 0.02, 0.66, 0.32),
    "roofdark": (0.68, 0.02, 0.98, 0.32),
}

# kit -> 该 kit 实际使用的六个分区（顺序即绘制顺序）
LAYOUT = {
    "cant": ["plaster", "tile", "steel", "wood", "paint", "roofdark"],
    "gate": ["stone", "plaster", "steel", "asphalt", "tactile", "roofdark"],
    # 小平房（医务室/广播室/高三办公室）：外墙抹灰 · 金属件 · 木门窗/家具 · 勒脚石面 · 屋面
    "house": ["plaster", "steel", "wood", "stone", "roofdark"],
}


def zone_slice(zone):
    u0, v0, u1, v1 = zone
    x0, x1 = int(u0 * TEX), int(u1 * TEX)
    y0, y1 = int((1.0 - v1) * TEX), int((1.0 - v0) * TEX)
    return slice(y0, y1), slice(x0, x1)


def smooth_noise(h: int, w: int, cells: int, rng) -> np.ndarray:
    grid = rng.random((cells + 1, cells + 1), dtype=np.float32)
    img = Image.fromarray((grid * 255).astype(np.uint8), mode="L")
    img = img.resize((w, h), Image.BICUBIC)
    return np.asarray(img, dtype=np.float32) / 255.0


def _uv(h, w):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    return u, v


def plaster_layer(h, w, rng):
    """内墙抹灰：细腻起伏 + 轻微雨痕，rough 0.92。"""
    u, v = _uv(h, w)
    grain = 0.020 * (smooth_noise(h, w, 40, rng) - 0.5)
    mottle = 0.012 * (smooth_noise(h, w, 9, rng) - 0.5)
    base = np.array([0.80, 0.79, 0.75], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None] + mottle[..., None]),
                    0.0, 1.0)
    rough = 0.92 + 0.03 * (smooth_noise(h, w, 18, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.30 * (smooth_noise(h, w, 60, rng) - 0.5) + 0.12 * grain
    return color, rough, metal, height, 3.0


def tile_layer(h, w, rng):
    """600mm 水磨石地砖：4×4 分格 + 缝 + 骨料斑点，rough 0.72。"""
    u, v = _uv(h, w)
    cells = 4.0
    gu, gv = (u * cells) % 1.0, (v * cells) % 1.0
    joint = np.minimum(np.minimum(gu, 1.0 - gu), np.minimum(gv, 1.0 - gv))
    seam = 1.0 - np.clip(joint / 0.012, 0.0, 1.0)
    speck = (smooth_noise(h, w, 220, rng) - 0.5) * 0.10
    base = np.array([0.62, 0.60, 0.56], dtype=np.float32)
    tone = (smooth_noise(h, w, 4, rng) - 0.5) * 0.06
    color = np.clip(base[None, None, :] * (1.0 + speck[..., None] + tone[..., None])
                    * (1.0 - 0.45 * seam[..., None]), 0.0, 1.0)
    rough = np.clip(0.72 + 0.05 * (smooth_noise(h, w, 30, rng) - 0.5) - 0.10 * seam, 0.0, 1.0)
    metal = np.zeros_like(rough)
    height = 0.55 - 0.55 * seam + 0.12 * speck
    return color, rough, metal, height, 2.4


def steel_layer(h, w, rng):
    """不锈钢台面：横向拉丝 + 轻微污渍，metallic 0.85 / rough 0.28。"""
    u, v = _uv(h, w)
    brushed = 0.018 * np.sin(2.0 * np.pi * v * 260.0) + 0.010 * (
        smooth_noise(h, w, 70, rng) - 0.5)
    base = np.array([0.82, 0.83, 0.84], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + brushed[..., None]), 0.0, 1.0)
    rough = 0.28 + 0.05 * (smooth_noise(h, w, 26, rng) - 0.5)
    metal = np.full_like(rough, 0.85)
    height = 0.08 * np.sin(2.0 * np.pi * v * 260.0) + 0.04 * (
        smooth_noise(h, w, 50, rng) - 0.5)
    return color, rough, metal, height, 1.6


def wood_layer(h, w, rng):
    """桌面/凳面：暖木纹（纹理顺 U），rough 0.58。"""
    u, v = _uv(h, w)
    grain = (0.045 * np.sin(2.0 * np.pi * (u * 8.0 + 0.18 * np.sin(v * 5.0)))
             + 0.020 * np.sin(2.0 * np.pi * (u * 26.0 + 0.08 * np.sin(v * 11.0)))
             + 0.012 * (smooth_noise(h, w, 12, rng) - 0.5))
    base = np.array([0.52, 0.38, 0.26], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None]), 0.0, 1.0)
    rough = 0.58 + 0.04 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.5 * np.sin(2.0 * np.pi * (u * 8.0 + 0.18 * np.sin(v * 5.0)))
    height += 0.2 * (smooth_noise(h, w, 12, rng) - 0.5)
    return color, rough, metal, height, 5.0


def paint_layer(h, w, rng):
    """门窗框深绿漆：细橘皮 + 微磨损，rough 0.42。"""
    u, v = _uv(h, w)
    peel = 0.010 * smooth_noise(h, w, 90, rng)
    wear = np.clip(smooth_noise(h, w, 8, rng) - 0.55, 0.0, 1.0) * 0.35
    base = np.array([0.20, 0.30, 0.25], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + peel[..., None] + wear[..., None]),
                    0.0, 1.0)
    rough = 0.42 + 0.06 * (smooth_noise(h, w, 22, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = peel + 0.1 * (smooth_noise(h, w, 40, rng) - 0.5)
    return color, rough, metal, height, 2.6


def roofdark_layer(h, w, rng):
    """屋面/雨篷底：深灰蓝细颗粒，rough 0.82。"""
    grain = 0.025 * (smooth_noise(h, w, 34, rng) - 0.5)
    base = np.array([0.27, 0.30, 0.35], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + grain[..., None]), 0.0, 1.0)
    rough = 0.82 + 0.04 * (smooth_noise(h, w, 24, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.3 * (smooth_noise(h, w, 34, rng) - 0.5)
    return color, rough, metal, height, 3.0


def stone_layer(h, w, rng):
    """花岗岩：大块色差 + 密斑 + 云母亮点，rough 0.55，metallic 0.05。
    4m 级墙面要能读出石材颗粒，所以除了细斑还压一层 6 格的大块色差。"""
    u, v = _uv(h, w)
    speck = (smooth_noise(h, w, 300, rng) - 0.5) * 0.26
    cloud = (smooth_noise(h, w, 6, rng) - 0.5) * 0.20
    mica = (smooth_noise(h, w, 700, rng) > 0.93).astype(np.float32) * 0.18
    base = np.array([0.46, 0.45, 0.43], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + (speck + cloud)[..., None])
                    + mica[..., None], 0.0, 1.0)
    rough = np.clip(0.55 + 0.10 * (speck * 2.0), 0.30, 0.90)
    metal = np.full_like(rough, 0.05)
    height = 0.35 * (smooth_noise(h, w, 120, rng) - 0.5) + 0.25 * speck
    return color, rough, metal, height, 4.0


def asphalt_layer(h, w, rng):
    """沥青：粗骨料 + 轮迹微光，rough 0.88。"""
    u, v = _uv(h, w)
    agg = (smooth_noise(h, w, 260, rng) - 0.5) * 0.16
    base = np.array([0.22, 0.22, 0.23], dtype=np.float32)
    color = np.clip(base[None, None, :] * (1.0 + agg[..., None]), 0.0, 1.0)
    rough = np.clip(0.88 + 0.05 * (smooth_noise(h, w, 40, rng) - 0.5), 0.0, 1.0)
    metal = np.zeros_like(rough)
    height = 0.4 * (smooth_noise(h, w, 200, rng) - 0.5)
    return color, rough, metal, height, 3.6


def tactile_layer(h, w, rng):
    """黄色盲道砖：条状凸起 + 分砖缝，rough 0.70。"""
    u, v = _uv(h, w)
    bar = np.abs(np.sin(2.0 * np.pi * u * 6.0)) ** 0.4
    brick_u = (u * 2.0) % 1.0
    brick_v = (v * 8.0) % 1.0
    seam = 1.0 - np.clip(np.minimum(np.minimum(brick_u, 1 - brick_u),
                                    np.minimum(brick_v, 1 - brick_v)) / 0.02, 0.0, 1.0)
    base = np.array([0.82, 0.66, 0.16], dtype=np.float32)
    color = np.clip(base[None, None, :] * (0.86 + 0.18 * bar[..., None])
                    * (1.0 - 0.35 * seam[..., None]), 0.0, 1.0)
    rough = np.clip(0.70 + 0.08 * seam, 0.0, 1.0)
    metal = np.zeros_like(rough)
    height = 0.7 * bar + 0.3 * (1.0 - seam)
    return color, rough, metal, height, 5.0


LAYER_FN = {
    "plaster": plaster_layer,
    "tile": tile_layer,
    "steel": steel_layer,
    "wood": wood_layer,
    "paint": paint_layer,
    "roofdark": roofdark_layer,
    "stone": stone_layer,
    "asphalt": asphalt_layer,
    "tactile": tactile_layer,
}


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
    ap.add_argument("--kit", required=True, choices=sorted(LAYOUT))
    ap.add_argument("--out-dir", default="")
    args = ap.parse_args()

    out_dir = os.path.abspath(args.out_dir or os.path.join("assets/art/textures", args.kit))
    os.makedirs(out_dir, exist_ok=True)

    rng = np.random.default_rng(20261130)
    albedo = np.zeros((TEX, TEX, 3), dtype=np.float32)
    orm = np.zeros((TEX, TEX, 3), dtype=np.float32)
    normal = np.zeros((TEX, TEX, 3), dtype=np.float32)

    for name in LAYOUT[args.kit]:
        zone = ZONES[name]
        ys, xs = zone_slice(zone)
        h, w = ys.stop - ys.start, xs.stop - xs.start
        color, rough, metal, height, strength = LAYER_FN[name](h, w, rng)
        albedo[ys, xs] = color
        orm[ys, xs, 0] = 1.0
        orm[ys, xs, 1] = np.clip(rough, 0.0, 1.0)
        orm[ys, xs, 2] = np.clip(metal, 0.0, 1.0)
        normal[ys, xs] = normal_from_height(height, strength)
        print(f"ZONE {name} px={w}x{h}")

    for name in LAYOUT[args.kit]:
        ys, xs = zone_slice(ZONES[name])
        albedo[ys.start: ys.start + 2, xs] = 0.0
        albedo[ys.stop - 2: ys.stop, xs] = 0.0
        albedo[ys, xs.start: xs.start + 2] = 0.0
        albedo[ys, xs.stop - 2: xs.stop] = 0.0

    def save(arr: np.ndarray, fname: str):
        path = os.path.join(out_dir, fname)
        Image.fromarray((np.clip(arr, 0.0, 1.0) * 255.0 + 0.5).astype(np.uint8), "RGB").save(
            path, optimize=True)
        print(f"TEX {path}")

    kit = args.kit
    save(albedo, f"{kit}_trim.png")
    save(orm, f"{kit}_orm.png")
    save(normal, f"{kit}_normal.png")
    print(f"DONE textures={out_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

