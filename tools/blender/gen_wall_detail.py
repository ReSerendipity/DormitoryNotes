"""
P11-5 墙面细节贴图生成（Blender 5.3 headless）
运行：& "<blender.exe>" -b -P tools/blender/gen_wall_detail.py

产出：assets/art/surfaces/GEN_PlasterDetail_1024.png
  - 1024×1024、无缝（频域生成，天然周期）
  - 灰度细节图：均值 0.5、标准差约 0.09，只做“表面起伏/斑驳”乘法细节，
    不承担任何颜色，颜色仍由 shader 的 base_color 决定
  - 随机种子写死在脚本里，可复现

为什么用频域：值噪声要手动处理块边界才能无缝，FFT 频谱本身就是环面周期，
天然可平铺。alpha 越小平缓（大斑块），越大细碎（砂粒感）。
"""

import os
import sys

import bpy
import numpy as np

N = 1024
SEED = 20261121
OUT_DIR = "assets/art/surfaces"
OUT_NAME = "GEN_PlasterDetail_1024.png"

# 两个频带：细砂（alpha 1.9，权重 0.62）+ 中频斑驳（alpha 1.15，权重 0.38）
BANDS = ((1.9, 0.62), (1.15, 0.38))


def periodic_noise(size, alpha, seed):
    """环面周期的 1/f^alpha 噪声，返回均值 0、标准差 1 的数组。"""
    rng = np.random.default_rng(seed)
    fx = np.fft.fftfreq(size).reshape(1, size)
    fy = np.fft.fftfreq(size).reshape(size, 1)
    freq = np.sqrt(fx ** 2 + fy ** 2)
    freq[0, 0] = 1.0
    amp = 1.0 / (freq ** alpha)
    amp[0, 0] = 0.0  # 去掉直流分量，保证可平铺且无整体偏移
    phase = rng.uniform(0.0, 2.0 * np.pi, (size, size))
    spectrum = amp * np.exp(1j * phase)
    spectrum[0, 0] = 0.0
    field = np.real(np.fft.ifft2(spectrum))
    field -= field.mean()
    std = field.std()
    if std > 1e-9:
        field /= std
    return field


def build_mask(size):
    combined = np.zeros((size, size), dtype=np.float64)
    for i, (alpha, weight) in enumerate(BANDS):
        combined += weight * periodic_noise(size, alpha, SEED + i * 977)
    combined -= combined.mean()
    combined /= (combined.std() + 1e-9)

    # 目标标准差 0.09，均值 0.5：仅乘法细节，不改整体明度
    value = 0.5 + combined * 0.09
    return np.clip(value, 0.02, 0.98)


def main():
    repo = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    out_dir = os.path.join(repo, OUT_DIR)
    os.makedirs(out_dir, exist_ok=True)
    out_path = os.path.join(out_dir, OUT_NAME)

    mask = build_mask(N)

    # 轻微暖灰偏色，避免纯灰度让墙面细节发青
    rgb = np.stack([mask * 1.0, mask * 0.985, mask * 0.955], axis=-1)
    rgba = np.concatenate([rgb, np.ones((N, N, 1))], axis=-1)

    image = bpy.data.images.new("PlasterDetail", width=N, height=N, alpha=False)
    image.colorspace_settings.name = "Non-Color"
    image.pixels.foreach_set(rgba.astype(np.float32).ravel())
    image.filepath_raw = out_path
    image.file_format = "PNG"
    image.save()

    print(f"[GEN] saved {out_path}")
    print(f"[GEN] mean={mask.mean():.4f} std={mask.std():.4f} "
          f"min={mask.min():.4f} max={mask.max():.4f}")


if __name__ == "__main__":
    main()
