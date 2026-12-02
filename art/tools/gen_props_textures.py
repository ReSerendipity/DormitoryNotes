"""生成 S16 场地小件 atlas：`site_props_{trim,orm,normal}.png`（2048²，3×3 九区）。

用法：

    python art/tools/gen_props_textures.py

九区（与 `build_site.py` 的 PROP_ZONE 逐值一致）：

    wall     墙身抹灰     cap      压顶/勒脚深灰   brick    露砖断面
    granite  花岗岩勒脚   steel    漆铁件          board    篮板白
    paint    白漆标线     rubber   胶面跑道红      stone    碎石/混凝土

ORM：R=AO（全 1）G=roughness B=metallic；normal 由高度场 Sobel 求梯度。
"""
from __future__ import annotations

import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from gen_site_textures import smooth_noise, zone_slice  # noqa: E402

TEX = 2048
OUT_DIR = "assets/art/textures/site"

ZONES = {
    "wall": (0.02, 0.66, 0.33, 0.98),
    "cap": (0.35, 0.66, 0.66, 0.98),
    "brick": (0.68, 0.66, 0.98, 0.98),
    "granite": (0.02, 0.35, 0.33, 0.65),
    "steel": (0.35, 0.35, 0.66, 0.65),
    "board": (0.68, 0.35, 0.98, 0.65),
    "paint": (0.02, 0.02, 0.33, 0.32),
    "rubber": (0.35, 0.02, 0.66, 0.32),
    "stone": (0.68, 0.02, 0.98, 0.32),
}


def _uv(h, w):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    return u, v


def _stretch_noise(h, w, cells_x, cells_y, rng):
    """竖条纹噪声：横向 cells_x 格、纵向 cells_y 格（墙身雨痕用）。"""
    small = smooth_noise(cells_y, cells_x, 1.0, rng) if False else None
    base = rng.random((max(2, cells_y), max(2, cells_x))).astype(np.float32)
    img = Image.fromarray((base * 255).astype(np.uint8), "L").resize((w, h), Image.BICUBIC)
    return np.asarray(img, dtype=np.float32) / 255.0


def wall_layer(h, w, rng):
    """墙身：浅暖灰抹灰 + 极淡竖向雨痕 + 细砂眼 + 3 道抹灰分格，rough 0.90。

    雨痕只留 7% 调幅（前一版 16% 在 3m 模块上成"垂帘"，逐模块重复太显眼）；
    分格线（每 ~0.9m 一道）打断纵向重复，让墙身读成抹灰面而不是布幔。
    """
    u, v = _uv(h, w)
    grain = smooth_noise(h, w, 240, rng) - 0.5
    streaks = _stretch_noise(h, w, 72, 2, rng)
    mottle = smooth_noise(h, w, 18, rng) - 0.5
    stains = np.clip((smooth_noise(h, w, 30, rng) - 0.55) * 1.4, 0.0, 1.0)
    # 横向抹灰分格：3 道，1px 软边
    forms = np.zeros((h, w), dtype=np.float32)
    for frac in (0.25, 0.52, 0.78):
        y = int(frac * h)
        forms[max(0, y - 1):y + 2, :] = 1.0
    base = np.array([0.615, 0.600, 0.565], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.10 * grain[..., None] + 0.08 * mottle[..., None]
                                  - 0.02 * streaks[..., None])
    color *= (1.0 - 0.20 * stains[..., None])
    color *= (1.0 - 0.10 * forms[..., None])
    rough = 0.90 + 0.04 * (smooth_noise(h, w, 40, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.04 * grain - 0.01 * streaks - 0.30 * forms
    return color, rough, metal, height, 1.0


def cap_layer(h, w, rng):
    """压顶/勒脚：深暖灰石，rough 0.55。"""
    u, v = _uv(h, w)
    grain = smooth_noise(h, w, 200, rng) - 0.5
    pits = (rng.random((h, w)) > 0.988).astype(np.float32)
    base = np.array([0.395, 0.378, 0.348], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.12 * grain[..., None] - 0.18 * pits[..., None])
    rough = 0.55 + 0.06 * (smooth_noise(h, w, 34, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.12 * grain - 0.20 * pits
    return color, rough, metal, height, 1.0


def brick_layer(h, w, rng):
    """露砖断面：红棕砖 0.24×0.06m 错缝 + 灰浆，rough 0.92。"""
    u, v = _uv(h, w)
    rows, cols = 9.0, 5.0
    yy = v * rows
    xx = (u + 0.5 * (np.floor(yy).astype(np.int32) % 2)) * cols
    fx, fy = xx % 1.0, yy % 1.0
    mortar = np.minimum(np.minimum(fx, 1.0 - fx), np.minimum(fy, 1.0 - fy))
    seam = np.clip((0.06 - mortar) / 0.06, 0.0, 1.0)
    tint = 0.5 + 0.5 * smooth_noise(h, w, 70, rng)
    base = np.array([0.455, 0.245, 0.170], dtype=np.float32)
    color = base[None, None, :] * (0.82 + 0.34 * tint[..., None])
    color *= (1.0 - 0.38 * seam[..., None])
    color += seam[..., None] * np.array([0.30, 0.285, 0.265], dtype=np.float32)[None, None, :] * 0.6
    rough = 0.92 + 0.03 * (smooth_noise(h, w, 24, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.5 * (1.0 - seam) - 0.10 * (smooth_noise(h, w, 60, rng) - 0.5)
    return color, rough, metal, height, 1.0


def granite_layer(h, w, rng):
    """花岗岩勒脚：中灰细麻点，rough 0.62。"""
    u, v = _uv(h, w)
    fine = smooth_noise(h, w, 220, rng) - 0.5
    speck = (rng.random((h, w)) > 0.986).astype(np.float32)
    base = np.array([0.545, 0.545, 0.555], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.12 * fine[..., None])
    color = color * (1.0 - 0.30 * speck[..., None])
    rough = 0.62 + 0.06 * (smooth_noise(h, w, 40, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.14 * fine - 0.25 * speck
    return color, rough, metal, height, 1.0


def steel_layer(h, w, rng):
    """漆铁件：深蓝灰漆膜 + 一点掉漆，rough 0.45，metal 0.30。"""
    u, v = _uv(h, w)
    grime = smooth_noise(h, w, 90, rng) - 0.5
    chips = (rng.random((h, w)) > 0.994).astype(np.float32)
    base = np.array([0.205, 0.225, 0.250], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.16 * grime[..., None])
    color += chips[..., None] * np.array([0.16, 0.15, 0.14], dtype=np.float32)[None, None, :]
    rough = 0.45 + 0.08 * (smooth_noise(h, w, 50, rng) - 0.5)
    metal = np.full_like(rough, 0.30)
    height = 0.06 * grime - 0.10 * chips
    return color, rough, metal, height, 1.0


def board_layer(h, w, rng):
    """篮板：亮白漆 + 极淡污渍，rough 0.35。"""
    u, v = _uv(h, w)
    grain = smooth_noise(h, w, 160, rng) - 0.5
    dirt = np.clip((smooth_noise(h, w, 24, rng) - 0.62) * 2.0, 0.0, 1.0)
    base = np.array([0.885, 0.895, 0.905], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.05 * grain[..., None] - 0.10 * dirt[..., None])
    rough = 0.35 + 0.05 * dirt
    metal = np.zeros_like(rough)
    height = 0.04 * grain
    return color, rough, metal, height, 1.0


def paint_layer(h, w, rng):
    """白漆标线：高亮白 + 磨砂颗粒，rough 0.55。"""
    u, v = _uv(h, w)
    grain = smooth_noise(h, w, 260, rng) - 0.5
    wear = np.clip((smooth_noise(h, w, 40, rng) - 0.58) * 1.6, 0.0, 1.0)
    base = np.array([0.885, 0.885, 0.870], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.05 * grain[..., None] - 0.22 * wear[..., None])
    rough = 0.55 + 0.10 * wear
    metal = np.zeros_like(rough)
    height = 0.08 * grain
    return color, rough, metal, height, 1.0


def rubber_layer(h, w, rng):
    """胶面跑道红：细橡胶颗粒，rough 0.95。"""
    u, v = _uv(h, w)
    grit = (rng.random((h, w)) > 0.955).astype(np.float32)
    coarse = smooth_noise(h, w, 60, rng) - 0.5
    base = np.array([0.475, 0.135, 0.115], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.10 * coarse[..., None] + 0.22 * grit[..., None])
    rough = 0.95 + 0.02 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.10 * grit + 0.06 * coarse
    return color, rough, metal, height, 1.0


def stone_layer(h, w, rng):
    """碎石/混凝土：中性灰粗骨料，rough 0.90。"""
    u, v = _uv(h, w)
    coarse = smooth_noise(h, w, 80, rng) - 0.5
    grit = (rng.random((h, w)) > 0.965).astype(np.float32)
    base = np.array([0.415, 0.405, 0.390], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.18 * coarse[..., None] + 0.20 * grit[..., None])
    rough = 0.90 + 0.03 * (smooth_noise(h, w, 24, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.14 * grit + 0.10 * coarse
    return color, rough, metal, height, 1.0


LAYERS = {
    "wall": wall_layer,
    "cap": cap_layer,
    "brick": brick_layer,
    "granite": granite_layer,
    "steel": steel_layer,
    "board": board_layer,
    "paint": paint_layer,
    "rubber": rubber_layer,
    "stone": stone_layer,
}


def main() -> int:
    rng = np.random.default_rng(20261201)
    trim = np.zeros((TEX, TEX, 3), dtype=np.float32)
    orm = np.ones((TEX, TEX, 3), dtype=np.float32)
    height = np.zeros((TEX, TEX), dtype=np.float32)

    for name, zone in ZONES.items():
        ys, xs = zone_slice(zone)
        h, w = ys.stop - ys.start, xs.stop - xs.start
        color, rough, metal, hgt, _ = LAYERS[name](h, w, rng)
        trim[ys, xs] = np.clip(color, 0.0, 1.0)
        orm[ys, xs, 1] = np.clip(rough, 0.0, 1.0)
        orm[ys, xs, 2] = np.clip(metal, 0.0, 1.0)
        height[ys, xs] = hgt

    gx = np.zeros_like(height)
    gy = np.zeros_like(height)
    gx[:, 1:-1] = (height[:, 2:] - height[:, :-2]) * 0.5
    gy[1:-1, :] = (height[2:, :] - height[:-2, :]) * 0.5
    strength = 2.2
    nx, ny = -gx * strength, gy * strength
    nz = np.ones_like(height)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    normal = np.stack([nx / ln, ny / ln, nz / ln], axis=-1) * 0.5 + 0.5

    os.makedirs(OUT_DIR, exist_ok=True)

    def save(arr, suffix):
        data = (np.clip(arr, 0.0, 1.0) * 255.0 + 0.5).astype(np.uint8)
        path = os.path.join(OUT_DIR, f"site_props_{suffix}.png")
        Image.fromarray(data, "RGB").save(path)
        print(f"WROTE {path}")

    save(trim, "trim")
    save(orm, "orm")
    save(normal, "normal")
    print("DONE zones=%d tex=%d" % (len(ZONES), TEX))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
