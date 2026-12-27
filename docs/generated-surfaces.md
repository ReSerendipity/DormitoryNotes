# 自生成表面贴图（Blender）

P11-5 起，墙面细节不再只靠 shader 噪声，改由 Blender headless 生成可平铺贴图。
与 `docs/cc0-surfaces.md` 分开记：那边是外部 CC0 素材（字节/SHA 冻结、AUD-402 逐张核对），
这边是本项目自己生成的资产，**不进 AUD-402 账**，但必须能一条命令复现。

## 1. 资产清单

| 文件 | 用途 | 规格 |
|---|---|---|
| `assets/art/surfaces/GEN_PlasterDetail_1024.png` | 教学楼/食堂/宿舍外墙的灰泥细节（乘法层） | 1024×1024、灰度偏暖、均值 0.500、标准差 0.090 |

## 2. 生成方式

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b -P tools/blender/gen_wall_detail.py
& "<godot>" --headless --path <repo> --import   # 生成 .import / .ctex
```

脚本要点（`tools/blender/gen_wall_detail.py`）：

- 频域生成：1/f^alpha 频谱 + 随机相位，逆变换即天然环面周期，**不用处理后处理接缝**。
- 两个频带：细砂（alpha 1.9，权重 0.62）+ 中频斑驳（alpha 1.15，权重 0.38）。
- 结果归一化到均值 0.5、标准差 0.09：作为**乘法细节层**，不改整体明度。
- 随机种子写死（20261121），参数改了就换种子重跑，保证可复现。

## 3. 接入方式

`src/Shaders/BuildingWall.gdshader` 新增三个 uniform：

| uniform | 值 | 说明 |
|---|---|---|
| `detail_tex` | 上述 PNG | 世界空间采样（u = x+z，v = y），不吃 UV，24m 墙不会拉伸 |
| `detail_scale` | 0.8 | 每米 0.8 次 → 一张图铺约 1.25m |
| `detail_strength` | 0.35 | 乘法起伏幅度；贴图缺省时为 0（等价关闭） |

**采样口径坑（首版踩过）**：`detail_tex` 不能加 `source_color`。这张图是数据图
（0.5 = 乘 1.0），若按 sRGB 解码，0.5 会变成 0.21，整面墙会暗一档并显脏。
第一版 5 张对比图（`reports/p10-wall-*.png`）就是这个错误的样子，可作对照。

## 4. 实测

| 指标 | 接入前（`p10-g3f-*`） | 接入后（`p10-wall2-*`） |
|---|---|---|
| 平均亮度（s2-1200） | 119.5 | 119.5 |
| 对比度 sd（s2-1200） | 43.8 | 43.9 |
| 平均亮度（s3-1200） | 131.2 | 131.2 |
| 高档帧率 | 46.6 / 49.5 / 47.1 | **46.0 / 45.7** |

亮度与对比全局不变（乘法层均值 1.0 的设计成立），画面里墙面从“纯色平涂”变成“有灰泥颗粒与斑驳”；帧率余量收窄约 1–3 fps，仍在 ≥45 红线内。

## 5. 水磨石地面（P11-6）

程序化版 `SurfaceTextures.PaintTerrazzo` 是 5200 颗骨料（半径 1.1–4.2px）+ **9000 个单像素噪点**，在 2m/瓦的铺贴密度下近看就是满屏雪花。

改用 Blender 生成 `assets/art/surfaces/GEN_Terrazzo_512.png`（512²，与 `SurfaceTextures.Size` 对齐）：

| 参数 | 程序化版 | Blender 版 |
|---|---|---|
| 骨料半径 | 1.1–4.2 px | 3.0–9.0 px |
| 骨料数量 | 5200 颗 | 1200 颗 |
| 单像素噪点 | 9000 个 | 无 |
| 基底斑驳 | Fbm ±0.05 | 频域 1/f^1.25，±0.02 |

生成命令：`& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b -P tools/blender/gen_terrazzo.py`（种子 20261122，均值 0.562 / 标准差 0.052）。

接入走 `SurfaceTextures` 的 `FileOverrides` 表（`T_Terrazzo → res://assets/art/surfaces/GEN_Terrazzo_512.png`）：命中则跳过程序化画笔直接读 PNG，尺寸不等于 `Size` 时自动回落程序化，`MetresPerTile` 与 UV 口径不动。读入后同样 `GenerateMipmaps()`，远端闪烁表现与程序化路径一致。

实测（每 24px 采样均值，1920×1080）：

| 机位 | 接入前 | 接入后 |
|---|---|---|
| s2-1200 主路 | 121.3 | 121.3 |
| s3-1200 教学楼 | 132.1 | 132.2 |
| s3-1730 逆光 | 120.6 | 121.2 |
| 夜景 s4-dorm 走廊近景 | 62.8 | 63.5 |

亮度差在 ±0.7 内，说明这张图按 albedo 口径（sRGB 解码）读入后与程序化版同档，没有出现墙面那种“整片变暗”的坑。走廊近景的雪花点消失，骨料肉眼可辨。

## 6. 2026-12-27 更新：水磨石改为 ambientCG CC0

按 `docs/external-assets.md` 外部素材规则，`GEN_Terrazzo_512.png` 已被 ambientCG CC0 的
`assets/art/surfaces/AC_Terrazzo011_Diffuse.jpg` 取代：1K Color 下采样到 512×512（对齐 `SurfaceTextures.Size`），
并按旧 GEN 的 RGB 均值 (0.577, 0.567, 0.543) / 标准差 (0.054, 0.051, 0.042) 逐通道调平
（成品均值/标准差与旧图一致）。`SurfaceTextures.FileOverrides` 的 `T_Terrazzo` 改指新文件；
旧 PNG 与 `.import` 已删（历史从 git 取），`tools/blender/gen_terrazzo.py` 仅留作历史生成脚本。
`GEN_PlasterDetail_1024.png`（均值 0.5 的乘法数据图）仍为自生成，未换。

同构建同窗口 A/B（`--p10-shot`，每 24px 采样均值，旧 GEN → AC Terrazzo011）：
s2-0710 114.1→113.9（−0.2）、s2-1200 118.1→118.0（−0.1）、s3-1200 110.5→110.5（+0.1）、
s3-1730 74.4→74.4（−0.1）、s1-0540 52.8→50.9（−1.9，破晓暗场）。
