"""生成 S17 市政/湖岸 atlas：`site_civic_{trim,orm,normal}.png`（2048²，3×3 九区）。

用法：

    python art/tools/gen_civic_textures.py

九区（与 `build_site.py` 的 CIVIC_ZONE 逐值一致）：

    bankstone  驳岸石（青灰花岗，苔点）   mud     湖底淤泥（暗褐，细波纹）
    grassedge  岸坡草（深绿，短叶）       polewood 电线杆木（暖褐，竖向木纹）
    steel      灯杆/杆件漆铁             glass   灯罩瓷（暖白，低粗糙）
    wire       电线（近黑，微反光）        paint   白漆标线
    asphalt    沥青修补块（冷黑，骨料）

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
    "bankstone": (0.02, 0.66, 0.33, 0.98),
    "mud": (0.35, 0.66, 0.66, 0.98),
    "grassedge": (0.68, 0.66, 0.98, 0.98),
    "polewood": (0.02, 0.35, 0.33, 0.65),
    "steel": (0.35, 0.35, 0.66, 0.65),
    "glass": (0.68, 0.35, 0.98, 0.65),
    "wire": (0.02, 0.02, 0.33, 0.32),
    "paint": (0.35, 0.02, 0.66, 0.32),
    "asphalt": (0.68, 0.02, 0.98, 0.32),
}


def _uv(h, w):
    u = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    return u, v


def _stretch(h, w, cells_x, cells_y, rng):
    base = rng.random((max(2, cells_y), max(2, cells_x))).astype(np.float32)
    img = Image.fromarray((base * 255).astype(np.uint8), "L").resize((w, h), Image.BICUBIC)
    return np.asarray(img, dtype=np.float32) / 255.0


def bankstone_layer(h, w, rng):
    """驳岸石：青灰花岗，凿面碎点 + 苔藓斑（低频绿），rough 0.82。"""
    u, v = _uv(h, w)
    coarse = smooth_noise(h, w, 22, rng) - 0.5
    pits = (rng.random((h, w)) > 0.955).astype(np.float32)
    lichen = np.clip((smooth_noise(h, w, 14, rng) - 0.56) * 2.4, 0.0, 1.0)
    base = np.array([0.395, 0.400, 0.392], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.16 * coarse[..., None] - 0.26 * pits[..., None])
    color[..., 1] += 0.055 * lichen
    color[..., 0] -= 0.020 * lichen
    rough = 0.82 + 0.06 * (smooth_noise(h, w, 30, rng) - 0.5) - 0.10 * lichen
    metal = np.zeros_like(rough)
    height = 0.16 * coarse - 0.30 * pits
    return color, rough, metal, height, 1.0


def mud_layer(h, w, rng):
    """湖底淤泥：暗褐绿，细波纹（各向同性低频），rough 0.62（湿）。"""
    u, v = _uv(h, w)
    wave = smooth_noise(h, w, 26, rng) - 0.5
    fine = smooth_noise(h, w, 120, rng) - 0.5
    base = np.array([0.175, 0.165, 0.128], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.30 * wave[..., None] + 0.16 * fine[..., None])
    color[..., 1] *= 1.0 + 0.10 * wave
    rough = 0.62 + 0.14 * wave
    metal = np.zeros_like(rough)
    height = 0.22 * wave + 0.06 * fine
    return color, rough, metal, height, 1.0


def grassedge_layer(h, w, rng):
    """岸坡草：深绿底 + 短叶竖纹 + 枯黄斑，rough 0.94。"""
    u, v = _uv(h, w)
    blades = _stretch(h, w, 64, 6, rng) - 0.5
    clump = smooth_noise(h, w, 20, rng) - 0.5
    dry = np.clip((smooth_noise(h, w, 16, rng) - 0.60) * 2.0, 0.0, 1.0)
    base = np.array([0.180, 0.235, 0.115], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.34 * blades[..., None] + 0.22 * clump[..., None])
    color[..., 0] += 0.115 * dry
    color[..., 1] += 0.075 * dry
    color[..., 2] -= 0.020 * dry
    rough = 0.94 + 0.04 * clump
    metal = np.zeros_like(rough)
    height = 0.30 * blades + 0.18 * clump
    return color, rough, metal, height, 1.0


def polewood_layer(h, w, rng):
    """电线杆木：暖褐 + 竖向木纹（细）+ 纵向裂缝（深），rough 0.88。"""
    u, v = _uv(h, w)
    grain = _stretch(h, w, 48, 3, rng) - 0.5
    crack = _stretch(h, w, 10, 2, rng)
    cracks = np.clip((crack - 0.72) * 3.4, 0.0, 1.0)
    base = np.array([0.300, 0.222, 0.145], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.26 * grain[..., None] - 0.42 * cracks[..., None])
    rough = 0.88 + 0.05 * grain
    metal = np.zeros_like(rough)
    height = 0.10 * grain - 0.45 * cracks
    return color, rough, metal, height, 1.0


def steel_layer(h, w, rng):
    """灯杆漆铁：中性灰 + 极细横向拉丝 + 少量锈点，metallic 0.35。"""
    u, v = _uv(h, w)
    brush = _stretch(h, w, 4, 220, rng) - 0.5
    rust = np.clip((smooth_noise(h, w, 34, rng) - 0.60) * 2.2, 0.0, 1.0)
    base = np.array([0.318, 0.322, 0.330], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.10 * brush[..., None])
    color[..., 0] += 0.075 * rust
    color[..., 1] += 0.035 * rust
    color[..., 2] -= 0.010 * rust
    rough = 0.52 + 0.08 * brush + 0.16 * rust
    metal = 0.35 - 0.14 * rust
    height = 0.05 * brush
    return color, rough, metal, height, 1.0


def glass_layer(h, w, rng):
    """灯罩瓷（暖白）：干净微斑，rough 0.28——夜里靠 C# 侧自发光材质，本区只做底。"""
    u, v = _uv(h, w)
    fine = smooth_noise(h, w, 90, rng) - 0.5
    base = np.array([0.845, 0.830, 0.795], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.045 * fine[..., None])
    rough = 0.28 + 0.05 * fine
    metal = np.zeros_like(rough)
    height = 0.03 * fine
    return color, rough, metal, height, 1.0


def wire_layer(h, w, rng):
    """电线：近黑、微反光，rough 0.44（旧漆铝线）。"""
    u, v = _uv(h, w)
    fine = smooth_noise(h, w, 60, rng) - 0.5
    base = np.array([0.085, 0.086, 0.098], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.28 * fine[..., None])
    rough = 0.44 + 0.10 * fine
    metal = 0.25
    height = 0.04 * fine
    return color, rough, metal, height, 1.0


def paint_layer(h, w, rng):
    """标线白漆：略脏的白（路面标线不会纯白），rough 0.78。"""
    u, v = _uv(h, w)
    grime = smooth_noise(h, w, 40, rng) - 0.5
    worn = np.clip((smooth_noise(h, w, 80, rng) - 0.62) * 2.0, 0.0, 1.0)
    base = np.array([0.780, 0.775, 0.745], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.06 * grime[..., None] - 0.16 * worn[..., None])
    rough = 0.78 + 0.06 * grime
    metal = np.zeros_like(rough)
    height = 0.02 * grime
    return color, rough, metal, height, 1.0


def asphalt_layer(h, w, rng):
    """沥青修补块：冷黑 + 骨料颗粒，rough 0.92（比主路略新）。"""
    u, v = _uv(h, w)
    grit = (rng.random((h, w)) > 0.62).astype(np.float32)
    coarse = smooth_noise(h, w, 60, rng) - 0.5
    base = np.array([0.145, 0.145, 0.155], dtype=np.float32)
    color = base[None, None, :] * (1.0 + 0.55 * (grit - 0.38)[..., None] + 0.18 * coarse[..., None])
    rough = 0.92 + 0.05 * coarse
    metal = np.zeros_like(rough)
    height = 0.22 * grit + 0.10 * coarse
    return color, rough, metal, height, 1.0


LAYERS = {
    "bankstone": bankstone_layer,
    "mud": mud_layer,
    "grassedge": grassedge_layer,
    "polewood": polewood_layer,
    "steel": steel_layer,
    "glass": glass_layer,
    "wire": wire_layer,
    "paint": paint_layer,
    "asphalt": asphalt_layer,
}


def main() -> int:
    rng = np.random.default_rng(20261202)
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
        path = os.path.join(OUT_DIR, f"site_civic_{suffix}.png")
        Image.fromarray(data).save(path)
        print(f"WROTE {path}")

    save(trim, "trim")
    save(orm, "orm")
    save(normal, "normal")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
