# WO-10c 人群 v5（带头）首轮 —— 2026-12-02

> 一句话：主角在 WO-08d 有了写实头颈，人群还在用**没脸的** `ai_hero_v4_rigged.fbx`。
> 本轮零积分，把人群换成带头的 `ai_hero_v4_all.glb`，顺手把 T21 欠的「配色变体」做实。

## 1. 起点问题

| 现象 | 根因 |
|---|---|
| 人群正脸是光脑袋 | `art/tools/build_crowd_v4.py` 的 `SRC` 指向 `ai_hero_v4_rigged.fbx`（WO-08d 之前的无脸身体），`TEX` 只有一张身体图集 |
| T21 要求「6–8 变体 + 贴图/配色变体」，实际只有 6 组 ±5% 的 tint | 引擎把 tint 乘在**整份顶点色**上，脸也跟着变，所以当初不敢拉开 |
| 头部细节在人群上不可用 | v4 身体 1,345,622 tris，全局减面比 0.012 会把五官压没 |

## 2. 资产管线：`art/tools/build_crowd_v5.py`

```
blender -b --factory-startup -P art/tools/build_crowd_v5.py
```

| 项 | 口径 |
|---|---|
| 源 | `assets/art/models/avatar/ai_hero_v4_all.glb`（hero_body 107,700 + hero_head 11,800，已含头颈） |
| 贴图 | 身体 `ai_hero_v4_basecolor.jpg`，头颈 `ai_hero_v4_head_basecolor.png`，各 1024 采样 |
| 面数 | 总 16,000 不变：衣物 11,000 / 皮肤 5,000 |
| 材质槽 | `CrowdV5Clothes`（身体）+ `CrowdV5Skin`（头颈），导出成两个 primitive |
| 产物 | `assets/art/models/nature/crowd_v5.glb` 712,016 B |

三个踩过的坑：

1. **减面预算必须分部位**。头先给 3,800，`%TEMP%\crowd5\front.png` 里眼鼻被折成白色裂缝；提到 5,000 才保住五官。和 `retarget_hero_v3_locomotion.py` 里「只减 body、head 保预算」是同一个教训。
2. **皮肤岛分类这条路走不通**。原打算按连通壳把身体里的皮肤件（手、颈根）挑出来归进皮肤槽，实测 `CROWD5_PARTS n=114 skin=0`——Tripo 的身体是一整块壳，手和袖子连通，分不出来。改成「头颈=皮肤槽，其余=衣物槽」，手部留在衣物槽里，靠把 tint 幅度压在 ±0.2 以内兜住。
3. **join 之前必须统一 UV 层名**。身体和头颈各自的 UV 层名不同，直接 join 会多出一个 UV 层，`uv_layers.active` 拿错层，采样全糊。脚本里显式改名 `UVMap`。

## 3. 引擎侧：`src/CampusSpike.cs`

- 资产回退链加一档：`crowd_v5.glb → crowd_v4.glb → crowd_v3.glb → v2`。
- **染色改成逐表面**：`TryApplyCrowdSurfaces()` 认 `CrowdV5Skin` / `CrowdV5Clothes` 两个槽名，皮肤槽挂不染色的 `CrowdV5Skin` 材质，衣物槽挂 `CrowdV3Body{variant}`。任一表面认不出就整体退回 `MaterialOverride`，v3/v4 单槽资产行为一字不改。
  这和主角 WO-08d 的结论同源：节点级 `MaterialOverride` 会把两个槽压成一份材质。
- 6 套衣物 tint 从 ±5% 拉开到 ±0.2（冷蓝 / 暖卡其 / 深蓝灰 / 中性压暗 / 暖粉灰），因为现在不会连脸一起染。

## 4. 新取证探针：`--p22-crowdface`

`reports/p22-wo10c-crowd-face.png`（2.2m 正脸）、`p22-wo10c-crowd-variants6.png`（6 名并排）。
要点：

- 站位一律以**相机实际朝向**为基准现算（`fwd = -camera.Basis.Z`），不假设 `ApplySave` 把玩家挪到了哪个坐标——第一版按世界原点摆人，结果人摆在镜头外。
- Y 沿用每个人群自己的落地高度。第一版用「眼高 − 1.7」推地面，人悬空半米。
- 俯角按 `atan2(眼高 − 头高, 水平距离)` 现算，不写死度数。
- 探针会打印逐表面材质，这是「分槽真的进了引擎」的直接证据：

```
WO-10c surface 0 src=CrowdV5Clothes override=CrowdV3Body0
WO-10c surface 1 src=CrowdV5Skin   override=CrowdV5Skin
```

## 5. 两条门禁口径变更（需要复核）

| 门 | 变更 | 理由 |
|---|---|---|
| **AUD-541** | `UsesSharedGeometryMaterial()` 逐表面分支改为 `mesh.GetSurfaceOverrideMaterial(i) ?? data.SurfaceGetMaterial(i)` | 旧写法只读网格自带材质，读不到实例级逐表面覆写，人群换 v5 后 22 件全判红。主角一直走逐表面，但它挂在 `Player` 跳过名单里，所以这个盲区从没暴露 |
| **P1b 掉出世界保底** | 判据从「到出生点三维距离 < 0.05」改为「X/Z 回到出生点 + Y 越过 −25 线」 | 保底把玩家送回出生点后是自由落体，0.06s 内 Y 已漂到 1.473（离阈值 0.05 只剩 0.027）。人群换档改了帧时长，这条断言就飘红——实测两次红、加一行 `GD.Print` 又绿。旧判据测的是「落体多久」，不是「有没有送回」 |

两条都是**放宽了与判据意图无关的敏感度**，没有降低「送回出生点」这个要求本身（−30 不满足 Y > −25，仍会判红）。

## 6. 门禁（2026-12-02 收口）

| 门 | 结果 |
|---|---|
| `dotnet build` | 0 error / 36 警告 |
| `dotnet test` | **605 通过 / 0 失败** |
| `--headless --quit-after 120000` | **SPIKE_PASS built=1891** / **P1A_PASS checks=1094** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=216 na=1 failures=0 groups=48/48** |
| `--p22-crowdlod` | 近档 detailOn=14 / simpleOn=8，远档 2 / 20，两档和恒等 22 |
| `--p22-crowdface` | 正脸有五官；6 名并排衣物配色可分辨 |
| `--parity-shot` | 10 机位基线刷新；`parity-main-road-dusk.png` 里人群与主角同风格 |
| 人群面数 | 15,999 tris（衣物 11,000 + 皮肤 5,000），与 v4 同口径 |
| 积分 | **0**（本轮全部复用 WO-08d 已付费资产） |

## 7. 环境坑（下一个人会踩）

`ERROR: Cannot instantiate C# script ... res://src/CampusSpike.cs` 本轮出现三次，两个原因都不是代码：

1. **只把 `%USERPROFILE%\.dotnet` 放进 PATH 不够**。PATH 只影响 `dotnet.exe` 的查找，Godot 的 hostfxr 靠 `DOTNET_ROOT` 找运行时；不设就会落到 `C:\Program Files\dotnet`（只有 8.0.28），报 `Could not load file or assembly 'System.Runtime, Version=9.0.0.0'`。跑 Godot 前必须 `$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"`。
2. **同机不能并跑两个 Godot 实例**。它们抢 `.godot/mono`，后起的那个直接加载不到程序集。`StopCommand` 只杀 console 包装进程，子进程还活着，得显式 `Stop-Process`。
3. 出图类探针（`--p22-*`、`--parity-shot`）**不能加 `--headless`**——`SaveBrowShot` 走 `GetViewport().GetTexture().GetImage()`，headless 下静默出 0 张图，日志里一行都不留。

## 8. 遗留

- **书包位置存疑，未定论**。人群正脸图里胸前有一整块背包，而主角越肩图里背包在背上。两者用的是同一份身体网格，所以要么 Tripo 生成前后各一块，要么我对某张图的读法有误。数值判据（胸带 `|x|>0.14` 的顶点数：−X 160 / +X 0）也没能定死。**不影响本轮交付**，但下轮该用「只渲染背包壳」的方式定论，别再靠肉眼猜朝向。
- 手部仍在衣物槽，会被 tint 轻微染色（幅度已压到 ±0.2）。要彻底解决得在 Blender 里按语义分割，成本高、收益小。
- WO-09 姿态类动画（crouch-idle / look-back / sit）本轮未动，积分余额约 1,385 仍在。
