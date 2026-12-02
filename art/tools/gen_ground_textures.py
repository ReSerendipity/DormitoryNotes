"""生成 S15 场地 kit 的 2K atlas：`site_ground_{trim,orm,normal}.png`。

用法（系统 Python，需要 Pillow + numpy）：

    python art/tools/gen_ground_textures.py

3 列 × 3 行九区，UV 2% 内缩，与 `build_site.py` 的 ZONE 完全一致：

    brick    透水砖      terrazzo 水磨石      granite  花岗岩
    iron     铸铁篦子    asphalt  沥青        concrete 混凝土
    joint    勾缝砂      wetstone 湿石        turf     草皮

ORM：R=AO（全 1）G=roughness B=metallic；normal 由各区高度场求梯度。
"""
from __future__ import annotations

import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from gen_site_textures import smooth_noise, zone_slice  # noqa: E402

TEX = 2048

ZONES = {
    "brick": (0.02, 0.66, 0.33, 0.98),
    "terrazzo": (0.35, 0.66, 0.66, 0.98),
    "granite": (0.68, 0.66, 0.98, 0.98),
    "iron": (0.02, 0.35, 0.33, 0.65),
    "asphalt": (0.35, 0.35, 0.66, 0.65),
    "concrete": (0.68, 0.35, 0.98, 0.65),
    "joint": (0.02, 0.02, 0.33, 0.32),
    "wetstone": (0.35, 0.02, 0.66, 0.32),
    "turf": (0.68, 0.02, 0.98, 0.32),
}

OUT_DIR = "assets/art/textures/site"


def _uv(h, w):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    return u, v


def brick_layer(h, w, rng):
    """透水砖：0.2×0.1 错缝砖 + 深缝，rough 0.88。"""
    u, v = _uv(h, w)
    rows, cols = 10.0, 10.0          # 2.0m 区内 20cm×20cm 砖
    yy = v * rows
    xx = (u + 0.5 * (np.floor(yy).astype(np.int32) % 2)) * cols
    fx, fy = xx % 1.0, yy % 1.0
    mortar = np.minimum(np.minimum(fx, 1.0 - fx), np.minimum(fy, 1.0 - fy))
    seam = np.clip((0.045 - mortar) / 0.045, 0.0, 1.0)
    tint = 0.5 + 0.5 * smooth_noise(h, w, 90, rng)
    base = np.array([0.655, 0.640, 0.605], dtype=np.float32)
    color = base[None, None, :] * (0.86 + 0.28 * tint[..., None])
    color *= (1.0 - 0.34 * seam[..., None])
    rough = 0.88 + 0.04 * (smooth_noise(h, w, 24, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.55 * (1.0 - seam) + 0.10 * (smooth_noise(h, w, 70, rng) - 0.5)
    return color, rough, metal, height, 1.0


def terrazzo_layer(h, w, rng):
    """水磨石：浅灰底 + 石粒，rough 0.45（湿前庭另走 wetstone）。"""
    u, v = _uv(h, w)
    grain = smooth_noise(h, w, 160, rng) - 0.5
    chips = (rng.random((h // 4, w // 4)) > 0.90).astype(np.float32)
    chips = np.asarray(Image.fromarray((chips * 255).astype(np.uint8), "L")
                       .resize((w, h), Image.NEAREST), dtype=np.float32) / 255.0
    base = np.array([0.705, 0.700, 0.680], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.10 * grain[..., None])
    color = color * (1.0 - 0.16 * chips[..., None]) + chips[..., None] * np.array(
        [0.30, 0.30, 0.315], dtype=np.float32)[None, None, :]
    rough = 0.45 + 0.05 * (smooth_noise(h, w, 30, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.08 * grain - 0.18 * chips
    return color, rough, metal, height, 1.0


def granite_layer(h, w, rng):
    """花岗岩：中灰 + 细麻点，rough 0.62。"""
    u, v = _uv(h, w)
    fine = smooth_noise(h, w, 220, rng) - 0.5
    speck = (rng.random((h, w)) > 0.986).astype(np.float32)
    base = np.array([0.565, 0.565, 0.575], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.12 * fine[..., None])
    color = color * (1.0 - 0.30 * speck[..., None])
    rough = 0.62 + 0.06 * (smooth_noise(h, w, 40, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.14 * fine - 0.25 * speck
    return color, rough, metal, height, 1.0


def iron_layer(h, w, rng):
    """铸铁：近黑 + 锈斑，rough 0.72，meta 0.35。"""
    u, v = _uv(h, w)
    rust = smooth_noise(h, w, 46, rng)
    rust = np.clip((rust - 0.62) * 2.4, 0.0, 0.55)
    base = np.array([0.105, 0.100, 0.098], dtype=np.float32)
    color = base[None, None, :] + rust[..., None] * np.array(
        [0.24, 0.13, 0.06], dtype=np.float32)[None, None, :]
    rough = 0.72 - 0.10 * rust
    metal = np.full_like(rough, 0.35) - 0.20 * rust
    height = 0.10 * (smooth_noise(h, w, 60, rng) - 0.5)
    return color, rough, metal, height, 1.0


def asphalt_layer(h, w, rng):
    """沥青：深灰粗骨料，rough 0.93。"""
    u, v = _uv(h, w)
    coarse = smooth_noise(h, w, 40, rng) - 0.5
    grit = (rng.random((h, w)) > 0.972).astype(np.float32)
    base = np.array([0.205, 0.205, 0.210], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.22 * coarse[..., None] + 0.35 * grit[..., None])
    rough = 0.93 + 0.03 * (smooth_noise(h, w, 20, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.12 * coarse + 0.25 * grit
    return color, rough, metal, height, 1.0


def concrete_layer(h, w, rng):
    """混凝土：浅灰细孔，rough 0.90。"""
    u, v = _uv(h, w)
    grain = smooth_noise(h, w, 120, rng) - 0.5
    pits = (rng.random((h, w)) > 0.990).astype(np.float32)
    base = np.array([0.735, 0.730, 0.715], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.10 * grain[..., None] - 0.18 * pits[..., None])
    rough = 0.90 + 0.03 * (smooth_noise(h, w, 26, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.10 * grain - 0.20 * pits
    return color, rough, metal, height, 1.0


def joint_layer(h, w, rng):
    """勾缝砂：中灰细砂，rough 0.95。"""
    u, v = _uv(h, w)
    grain = smooth_noise(h, w, 200, rng) - 0.5
    base = np.array([0.40, 0.395, 0.38], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.18 * grain[..., None])
    rough = np.full((h, w), 0.95, dtype=np.float32)
    metal = np.zeros_like(rough)
    height = 0.20 * grain
    return color, rough, metal, height, 1.0


def wetstone_layer(h, w, rng):
    """湿石板：深一档中灰 + 中频水痕 + 细麻点，rough 0.32（S15 湿前庭）。

    注意：低频斑（上一版 12 格）在 2m 模块上会被读成「糊掉的水洼」，且平铺
    周期肉眼可数；这里把斑块收到 70 格（≈3cm 尺度）+ 细麻点，整片石板靠
    MultiMesh 逐件明度微差（SiteTiles.Field colorJitter）破重复。
    """
    u, v = _uv(h, w)
    mottle = smooth_noise(h, w, 70, rng) - 0.5
    grain = smooth_noise(h, w, 300, rng) - 0.5
    speck = (rng.random((h, w)) > 0.988).astype(np.float32)
    base = np.array([0.315, 0.315, 0.320], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.14 * mottle[..., None] + 0.07 * grain[..., None])
    color = color * (1.0 - 0.26 * speck[..., None])
    rough = 0.32 + 0.10 * (smooth_noise(h, w, 45, rng) - 0.5)
    metal = np.zeros_like(rough)
    height = 0.10 * mottle + 0.06 * grain - 0.22 * speck
    return color, rough, metal, height, 1.0


def turf_layer(h, w, rng):
    """草皮：冷绿粗噪（备用区，主地面仍走 world-space 草地 shader）。"""
    u, v = _uv(h, w)
    n1 = smooth_noise(h, w, 70, rng)
    n2 = smooth_noise(h, w, 200, rng)
    color = np.stack([
        0.155 + 0.08 * n1 + 0.03 * n2,
        0.245 + 0.11 * n1 + 0.04 * n2,
        0.115 + 0.06 * n1 + 0.02 * n2,
    ], axis=-1).astype(np.float32)
    rough = np.full((h, w), 0.95, dtype=np.float32)
    metal = np.zeros_like(rough)
    height = 0.4 * n1 + 0.2 * n2
    return color, rough, metal, height, 1.0


LAYERS = {
    "brick": brick_layer,
    "terrazzo": terrazzo_layer,
    "granite": granite_layer,
    "iron": iron_layer,
    "asphalt": asphalt_layer,
    "concrete": concrete_layer,
    "joint": joint_layer,
    "wetstone": wetstone_layer,
    "turf": turf_layer,
}


def main() -> int:
    rng = np.random.default_rng(20261130)
    trim = np.zeros((TEX, TEX, 3), dtype=np.float32)
    orm = np.ones((TEX, TEX, 3), dtype=np.float32)
    height = np.zeros((TEX, TEX), dtype=np.float32)

    for name, zone in ZONES.items():
        ys, xs = zone_slice(zone)
        h, w = ys.stop - ys.start, xs.stop - xs.start
        color, rough, metal, hgt, _tiles = LAYERS[name](h, w, rng)
        trim[ys, xs] = np.clip(color, 0.0, 1.0)
        orm[ys, xs, 1] = np.clip(rough, 0.0, 1.0)
        orm[ys, xs, 2] = np.clip(metal, 0.0, 1.0)
        height[ys, xs] = hgt

    # 高度 → 法线（Sobel；强度按 2K 尺度收一点，避免砖缝过深）
    gx = np.zeros_like(height)
    gy = np.zeros_like(height)
    gx[:, 1:-1] = (height[:, 2:] - height[:, :-2]) * 0.5
    gy[1:-1, :] = (height[2:, :] - height[:-2, :]) * 0.5
    strength = 2.2
    nx = -gx * strength
    ny = gy * strength
    nz = np.ones_like(height)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    normal = np.stack([nx / ln, ny / ln, nz / ln], axis=-1) * 0.5 + 0.5

    os.makedirs(OUT_DIR, exist_ok=True)

    def save(arr, suffix, srgb):
        data = (np.clip(arr, 0.0, 1.0) * 255.0 + 0.5).astype(np.uint8)
        img = Image.fromarray(data, "RGB")
        path = os.path.join(OUT_DIR, f"site_ground_{suffix}.png")
        img.save(path)
        print(f"WROTE {path}")

    save(trim, "trim", True)
    save(orm, "orm", False)
    save(normal, "normal", False)
    print("DONE zones=%d tex=%d" % (len(ZONES), TEX))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
