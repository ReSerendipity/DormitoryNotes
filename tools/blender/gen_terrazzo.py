"""
P11-6 水磨石贴图生成（Blender 5.3 headless）
运行：& "<blender.exe>" -b -P tools/blender/gen_terrazzo.py

产出：assets/art/surfaces/GEN_Terrazzo_512.png（512×512，与 SurfaceTextures.Size 对齐）

与程序化版（SurfaceTextures.PaintTerrazzo）的差别：
  - 骨料更大（半径 3–9px，程序化版 1.1–4.2px）
  - 数量更少（约 1200 颗，程序化版 5200 颗 + 9000 个单像素噪点）
  - 对比更柔（骨料与基底的明度差从 ±0.25 收到 ±0.13）
目标：同一米/瓦数下不再出现“近看一片雪花点”，但仍能看出是水磨石。
"""

import os

import bpy
import numpy as np

N = 512
SEED = 20261122
OUT_DIR = "assets/art/surfaces"
OUT_NAME = "GEN_Terrazzo_512.png"

BASE = np.array([0.58, 0.57, 0.54])          # 与程序化版同基底
CHIPS = np.array([
    [0.70, 0.70, 0.68],
    [0.48, 0.48, 0.50],
    [0.64, 0.60, 0.54],
    [0.42, 0.43, 0.45],
    [0.60, 0.58, 0.56],
])
CHIP_COUNT = 1200
RADIUS_MIN, RADIUS_MAX = 3.0, 9.0


def periodic_noise(size, alpha, seed):
    rng = np.random.default_rng(seed)
    fx = np.fft.fftfreq(size).reshape(1, size)
    fy = np.fft.fftfreq(size).reshape(size, 1)
    freq = np.sqrt(fx ** 2 + fy ** 2)
    freq[0, 0] = 1.0
    amp = 1.0 / (freq ** alpha)
    amp[0, 0] = 0.0
    phase = rng.uniform(0.0, 2.0 * np.pi, (size, size))
    field = np.real(np.fft.ifft2(amp * np.exp(1j * phase)))
    field -= field.mean()
    std = field.std()
    return field / std if std > 1e-9 else field


def build(size):
    # 基底：低频斑驳 ±0.02，远看不会死板
    mottle = periodic_noise(size, 1.25, SEED) * 0.02
    img = np.clip(BASE[None, None, :] + mottle[..., None], 0.0, 1.0)

    rng = np.random.default_rng(SEED)
    yy, xx = np.mgrid[0:size, 0:size]

    for _ in range(CHIP_COUNT):
        cx = rng.uniform(0, size)
        cy = rng.uniform(0, size)
        r = rng.uniform(RADIUS_MIN, RADIUS_MAX)
        color = CHIPS[rng.integers(0, len(CHIPS))] * rng.uniform(0.96, 1.04)
        # 椭圆 + 软边（环面回绕，保证无缝）
        a = r * rng.uniform(0.8, 1.25)
        b = r * rng.uniform(0.8, 1.25)
        dx = np.minimum(np.abs(xx - cx), size - np.abs(xx - cx))
        dy = np.minimum(np.abs(yy - cy), size - np.abs(yy - cy))
        dist = (dx / a) ** 2 + (dy / b) ** 2
        mask = np.clip(1.4 - dist * 1.4, 0.0, 1.0)[..., None]
        img = img * (1.0 - mask) + color[None, None, :] * mask

    return np.clip(img, 0.0, 1.0)


def main():
    repo = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    out_path = os.path.join(repo, OUT_DIR, OUT_NAME)

    rgb = build(N)
    rgba = np.concatenate([rgb, np.ones((N, N, 1))], axis=-1)

    image = bpy.data.images.new("Terrazzo", width=N, height=N, alpha=False)
    image.colorspace_settings.name = "Non-Color"
    image.pixels.foreach_set(rgba.astype(np.float32).ravel())
    image.filepath_raw = out_path
    image.file_format = "PNG"
    image.save()

    print(f"[GEN] saved {out_path}")
    print(f"[GEN] mean={rgb.mean():.4f} std={rgb.std():.4f} "
          f"min={rgb.min():.4f} max={rgb.max():.4f}")


if __name__ == "__main__":
    main()
