# HQ-02/03 阶段收口：身体/头部 PBR 接回（2026-12-06）

> 结论：**身体与头部都不接原 normal/roughness/AO。**
> 身体保留运行时图集；头部保留 basecolor + 运行期亮度着色器。
> 头部近景已可用，但颈缝/下巴竖线仍在；胸前发现「重复生成的背包」，是 HQ-06 的硬阻塞。
> 本轮未消耗 Cowork 积分。

## 1. 身体：高模→低模烘焙判弃

- 做法：以 rest pose 的 1.7001 倍缩放关系，把 1,345,622 tris 的 body 高模 selected-to-active 烘到低模 UV。
- 产物：`assets/art/models/avatar/hero_v4_hq/body_basecolor_2048.png`、`body_normal_2048.png`、`body_ao_2k.png`。
- 结果：
  - `body_basecolor_2048.png`：袖子/裤子大面积白色错块，不能当 albedo。
  - `body_normal_2048.png`：UV 缝白线/彩斑；近景 `body-closeup-runtime_normal-*` 在肩带、裤缝出现白线。
  - `body_ao_2k.png`：黑缝。
- 判定：全部弃用。身体继续用 `ai_hero_v4_basecolor.jpg` 运行时图集；`ApplyHeroV3Material()` 的 body 材质保持 AlbedoTexture + roughness 0.62。
- 备注：要接 normal/AO，必须先修低模 UV/切线并重烘，属于后续独立工单，不在本单零积分范围内硬接。

## 2. 头部：basecolor 是唯一可用层

- `head_basecolor.png` 与头部 UV 完全对齐：`head-pbr-test-base_lit.png` 可见黑发、蓝眼、刘海、肤色。
- `head_normal.png`：`head-pbr-test-base_normal.png` 面部黑斑/破洞，判弃。
- `head_roughness.png`：`head-pbr-test-base_rough.png` / `head-pbr-test-side.png` 发丝银灰斑块，判弃。
- `head_roughness_mask.png`：能改善发丝丝光，但仍按 sRGB/线性口径不稳，最终没有作为贴图接入。

### 2.1 运行期头部着色器（HQ-09 已接）

`src/PlayerAvatar.cs` 新增 `HeroHeadShaderCode`，按 basecolor 亮度拆发丝/皮肤：

- 发丝：roughness 0.55、specular 0.18、冷色偏移 22%、rim 0.10。
- 皮肤：roughness 0.70、specular 0.14。
- 不接 normal/roughness 贴图，避免已判弃素材回灌。

证据：

- `reports/hero-closeup-front.png`
- `reports/hero-closeup-three-quarter.png`
- `reports/hero-closeup-side.png`
- `reports/hero-closeup-back.png`

### 2.2 未解决

- 下巴到颈部的竖线仍在；它是头部底图/法线接缝，不是靠加领口能完全遮住的。
- 眼睛是贴图眼，`Left_Eye`/`Right_Eye` 权重为 0，当前不能做真实注视/眨眼；HQ-04 若要求“闭眼”，零积分下只能做贴片眼皮，质量风险高。
- 颈缝在当前近景仍是可见缺陷，HQ-03 的“颈缝隐藏”验收未完整达标。

## 3. 新发现：胸前重复生成的背包（HQ-06 硬阻塞）

`HeroQualityShot` 正脸/全身取证暴露：v4 资产在**胸前也生成了一个完整背包**。正脸近景中它读成黑色 V 形胸带，全身正面则是一个完整背包。

已尝试且判弃的修法：

1. 直接删胸前背包：胸洞露出背后的背包内壳，破洞无法看。
2. 背面外套镜像补片：补片中心仍带背包形状的洞，填不平。
3. 平板前襟：像一块白板，硬边明显。
4. 椭圆穹顶前襟：像护甲/蛋壳。
5. 包裹式前襟：仍像围兜。
6. 把前背包压扁成衣襟：仍读成白色背包。
7. 只取前背包贴身体的背面当胸襟：轮廓仍是背包。

结论：**胸前不是「背包盖住衣服」，而是该区域本来就没有干净的外套前片。**
零积分下继续补面只会得到围兜/护甲；正确路线是重做身体前片或重新生成身体（付费/手工建模），不能靠现有连通块硬修。

临时口径：

- 剧情近景机位收到锁骨以上，黑色 V 可读成水手领/胸带，不露包体。
- 全身正面图保留为“已知缺陷”证据，不作为通过项。
- 在用户批准前不消耗 Cowork 积分重生成身体。

## 4. 取证工具

新增 `src/HeroQualityShot.cs`，门控 `--hero-closeup-shot`：

- 固定 1.0m / 50mm 等效正脸、三分之四侧、侧脸、背面；3.1m 全身；右后上方背包近景。
- 灰底球幕 + 三点灯；隐藏校园、角色橙 rim、天空；冻结玩家控制与相机跟随，保证每次机位一致。
- 输出 `reports/hero-closeup-*.png`、`hero-full-body.png`、`hero-backpack-closeup.png`。

运行：

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet9"
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_ROLL_FORWARD="LatestMajor"
& "$env:USERPROFILE\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" `
  --path "C:\Users\<user>\repo\DormitoryNotes" -- --hero-closeup-shot
```

## 5. 门禁

| 项 | 结果 |
|---|---|
| `dotnet build DormitoryNotesGodot.csproj` | **0 error** |
| `dotnet test tests\DormitoryNotesGodot.Tests.csproj --no-build` | **605/605 通过** |
| `--headless --quit-after 3000` | **SPIKE_PASS built=1699 / waypoints=5 / walked=101.3m / on_floor=True** |
| P1A | 本轮 30000 帧内未打印完成行，未记通过；需单独跑完整断言链 |
| Cowork 积分 | **0** |

## 6. 下一步（按质量优先）

1. **HQ-06 身体前片**：这是当前最大视觉缺陷。建议单独开“身体重建/前片建模”工单；零积分只能做机位规避，不能算修好。
2. **HQ-04 面部**：先决定是否接受贴图眼（无眨眼）；若必须眨眼，走 HQ-12 只重做头，或做贴片眼皮实验并单独验收。
3. **HQ-05 头发**：当前是头盔式发壳；发片需要 Blender 新建 + Head 权重 + 1K alpha，放在前片之后做。
4. **HQ-09 收尾**：头部着色器已接；配件材质、LOD visibility_range、画质设置尚未接。
5. **HQ-02/03 不再回炉**：除非重做 UV/切线，否则不要把已判弃的 normal/roughness/AO 图接回。
