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
