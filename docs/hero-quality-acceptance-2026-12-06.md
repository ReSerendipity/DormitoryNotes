# 主角质量验收清单（HQ / 2026-12-06）

> 对应工单：[hero-quality-workorder-2026-12-06.md](hero-quality-workorder-2026-12-06.md)
> 规则：每一项必须有证据；**没有证据 = 未通过**；一票否决项不得豁免，不得用“基本可以”代替。
> 验收对象：`ai_hero_v4_hq.glb` 及配套贴图、LOD、运行时材质与画质设置。

## 0. 结论表

| 模块 | 结论（通过/不通过/未测） | 证据 | 备注 |
|---|---|---|---|
| 资产与几何 | 部分通过 | `reports/archive/hero-quality/hq06-frontfix-closeout.md` | 104,330 tris、2 材质、67 骨、7 clip；LOD1/2 未测 |
| 身体/头部 PBR | 部分通过 | `hq02-03-closeout.md` | 只保留 basecolor；头部亮度着色器；normal/ORM 判弃 |
| 1 米近景脸 | 部分通过 | `reports/hero-closeup-front.png` | 五官可读；下巴竖线/贴图眼仍在 |
| 头发/背包/鞋/领口 | 部分通过 | `reports/hero-full-body.png`、`hero-backpack-closeup.png` | 胸前重复背包已移除；领口/肩带边缘、方正背包、鞋/藏青领口未完成 |
| 动作与步态 | 部分通过 | `reports/archive/hero-quality/hq07b-locomotion-walk-jump-closeout.md` | 正常 W 已改播 walk、Shift 播 run；walk/run/crouch 0.01/0.12/0.04；跳跃补空中收腿；代价是走速降至 2.0、冲刺 3.2 |
| LOD 与性能 | 部分通过 | `reports/archive/hero-quality/hq07-posefix-perf-medium.log` | Medium 18.66 ms / 53.6 fps；LOD1/2 未做，Low/High 两轮未跑 |
| 运行时与画质设置 | 部分通过 | `src/PlayerAvatar.cs`、`reports/p1e-settings-screenshot.png` | HQ GLB 首选 + 头部着色器；HQ-10 画质按钮/持久化已接；配件/LOD 未接 |
| 回归与交付 | 部分通过 | `reports/archive/hero-quality/hq07b-headless-final3.log` | 构建 0 错误、613/613、P1A_PASS checks=1130、SPIKE_PASS built=1699；LOD 未做 |

## 1. 一票否决（任一不过，整单不交付）

- [ ] `ai_hero_v4_hq.glb` 能被加载，日志明确打印实际资产名；不得静默回退到 v3/v2。
- [ ] LOD0 ≤120,000 tris；材质数 ≤4；无缺失贴图、无黑脸、无蒙皮爆炸。
- [ ] 1 米近景：眼睛、鼻子、嘴可读；不是黑眼窝、不是塑料脸、颈缝不明显。
- [x] `--p22-stride`：现用速度 2.0 m/s 滑步比 **0.01**、3.2 m/s **0.12**、蹲姿 **0.04**，均达标；4.0/6.5 m/s 只在未下调速度时需要。
- [x] 7 条 clip 全部保留；idle/crouch_idle/look_back/sit/sit_bench 未被改坏（HQ 与 v4 逐帧最大差 0.00033 m / 0.00276 rad）。
- [x] `dotnet build` 0 错误；`dotnet test` 全通过；P1A PASS。
- [x] 画质档默认 Medium，玩家可切 High/Low；自动调档只提示、不覆盖玩家选择。
- [ ] 未发生未经批准的 Cowork 消耗；未重生成全身、未购买动作。

## 2. 资产与几何

- [ ] `ai_hero_v4_hq.glb` 存在；`check_glb.py` 全 PASS，日志留档。
- [ ] 身高 1.70 m，脚底原点，scale=1；朝向仍按 v4 的 270° 约定，没有二次旋转。
- [ ] LOD0 ≤120,000 tris；身体+头 119,500，新增配件 ≤8,000；如减身体，记录减到多少、为什么。
- [ ] LOD1 55,000–60,000 tris；LOD2 18,000–20,000 tris。
- [ ] 67 骨保留；左右手五指、`Left_Eye`/`Right_Eye` 仍在；新增骨/形态键有命名清单。
- [ ] 无未加权顶点；蒙皮 AABB 正常；脚底不悬空、不穿地。
- [ ] 材质数 ≤4；身体/头/头发/配件的表面名与代码分流一致。
- [ ] 配件没有把原背包/鞋/头发切出破洞；覆盖件与原网格没有明显 z-fight。

## 3. 材质与贴图

### 身体

- [ ] `body_basecolor` 2K（或 4K 超分）存在，颜色分界与参考一致：白身、藏青袖、藏青裤、白鞋。
- [ ] `body_normal` 4K 存在；布料褶皱、接缝、口袋边缘在侧光下可见。
- [ ] `body_orm` 2K 存在；R=AO、G=roughness、B=metallic；metallic 全 0。
- [ ] body/head normal 与 ORM 均按 Non-Color 导入；绿通道方向正确，没有“凹陷变凸起”的反向光照。
- [ ] 没有把 v3 的 2K normal 直接套到 v4；如使用，必须证明 UV 对齐。
- [ ] 没有按面拆 5–6 个材质槽；身体仍是一个材质。

### 头部

- [ ] `head_basecolor` 4K 存在；眼周、唇、鼻翼有手修，不是纯超分糊图。
- [ ] `head_normal` 4K 存在；皮肤毛孔/细纹在 1 米可见，但不是噪点。
- [ ] `head_roughness` 2K 存在；皮肤 0.55–0.68、唇 0.35–0.45、眉毛/发际 0.5–0.6。
- [ ] 头部贴图是 PNG，不是 JPEG；Godot 导入后有 `.ctex`，不是只剩 `.md5`。
- [ ] 颈部肤色与身体一致；颈缝没有一圈亮线或色差带。

### 头发/配件

- [ ] 发色是冷黑，不偏红棕；黄昏 17:50 机位下仍读作黑发。
- [ ] 发片 alpha 边缘干净，无白边、无排序闪烁。
- [ ] 背包/鞋/领口 atlas 2K 存在；皮革/帆布/橡胶 roughness 有区分。
- [ ] 运行期贴图总量 ≤100 MB；4K 只用于 PC；没有 8K 运行期贴图。

## 4. 1 米近景脸

- [ ] `closeup-1m.png` 已拍：1.0 m、50 mm 等效、1080p、脸占画面高度 ≥25%。
- [ ] 眼睛有高光但不死白；瞳孔、眼白、睫毛可读；没有黑眼窝。
- [ ] 鼻子有鼻翼/鼻头结构；嘴有唇线，不是一条贴图缝。
- [ ] 皮肤不是塑料：高光被 roughness/normal 打散；额头、鼻梁、颧骨没有连续镜面。
- [ ] 眨眼：`Blink` 0.15–0.2 s，眼睑闭合自然，无穿模。
- [ ] 下颌：`JawOpen` 8–12°，下巴/嘴角不拉裂。
- [ ] 注视：`Left_Eye`/`Right_Eye` 可转到 ±8°，眼球不脱眶。
- [ ] 发际线没有秃块；刘海不遮眼；鬓角与脸衔接自然。
- [ ] 颈部/衣领衔接干净；低头/抬头 15° 不露缝。

## 5. 头发/背包/鞋/领口

- [ ] 头发 3 层发片，≤4,000 tris；正面/侧面/背面三视图都有体积。
- [ ] 参考图对比：发尾齐、侧面饱满；不是“头盔”也不是“稀疏发丝”。
- [ ] 背包 8 件套齐全：主壳、前袋、两条肩带、提手、扣件、侧袋、反光条。
- [ ] 背包位置：顶边接近肩胛，底边不低于腰线；不再下坠到臀部。
- [ ] 背包宽度不超过躯干 1.05×；肩带贴肩，不外浮。
- [ ] 5 姿态不穿模：idle、walk、run、crouch、sit；肩带/背包/手臂不互穿。
- [ ] 鞋：白色低帮，鞋底接地；走/跑时脚不穿地、不悬空；黄昏下白色不过曝。
- [ ] 领口：藏青内领可见；没有和外套领口叠成双层厚边。

## 6. 动作与步态

- [x] 7 条 clip 仍在：`idle`、`walk`、`run`、`crouch_idle`、`look_back`、`sit`、`sit_bench`。
- [x] 姿态类 5 条未被重做/覆盖；HQ 与原始 v4 逐帧对比，67 骨全 clip 最大平移 0.00033 m、最大旋转 0.00276 rad。
- [x] walk/run 循环无停帧、无 T-pose、无 root motion；walk 播 walk、Shift 播 run。sprint 仍复用 run，无独立冲刺 clip。
- [x] `--p22-stride` 日志留档；现用 2.0 m/s `ratio` **0.01**、3.2 m/s **0.12**、蹲姿 **0.04**，均达标（`hq07b-stride-walkrun2.log`）。
- [x] 脚底接触：walk 接触相滑步 0.01、run 0.12；`p22-walk2-walk-0.png` 支撑脚接地。
- [ ] idle→walk→run→sprint 过渡无跳变；跨档瞬间的 0.18s 混合仍可能有轻微脚底修正。
- [ ] 冲刺有腾空相和摆臂，不是加速走路；现有 run clip 在 3.2 m/s 下是慢跑，不是真冲刺。
- [x] 跳跃不再播 idle/run 飘起：空中以 walk passing 为底、叠对称收腿，落地回 locomotion（`p22-jumpfinal2-jump-1.png`）。
- [ ] 蹲姿、坐下、长凳坐、回头四个触发点仍正常；脚/臀/手不穿模。

## 7. LOD 与性能

- [ ] LOD0/1/2 三档都存在；8 m / 20 m 切换无可见跳变、无黑块、无蒙皮爆炸。
- [ ] LOD2 关闭面部 morph；远景不出现“脸在动”的诡异效果。
- [ ] LOD1/LOD2 的头发、背包、鞋没有丢件；阴影 LOD 稳定。
- [ ] `--p22-perf` 已跑：预热 60 帧，Low/Medium/High 交替至少两轮，取稳定值。当前仅 Medium 单轮 18.66 ms / 53.6 fps。
- [ ] 本机 Arc 集显 1080p Medium ≥35 fps（可玩线，相对 v4 基线下降 ≤10%）；RTX 3060 级 1080p High 60 fps 为目标。
- [ ] 60 秒连续跑图无 >50 ms 卡顿；没有因 4K 贴图导致的显存尖峰。
- [ ] 阴影、SSAO、体积雾在 Medium/High 下正常；Low 仍保留 2 级联近景阴影。

## 8. 运行时与画质设置

- [ ] `PlayerAvatar.TryLoadAiModel()` 顺序为 `ai_hero_v4_hq.glb` → `ai_hero_v4_all.glb` → v3 → v2；日志打印实际文件。
- [ ] `ai_hero_v4_hq_lod1.glb` / `_lod2.glb` 已挂到同骨架，`visibility_range` 为 8 m / 20 m；LOD2 面部 morph 关闭。
- [ ] 身体/头按表面材质名分流；没有节点级 `MaterialOverride` 把两张贴图压成一张。
- [ ] `AddPantsStripe` 白条仍正常，没有被新材质覆盖。
- [x] `VisualQualitySettings.Current` 默认 Medium；High/Low 可切换并立即生效。
- [x] `SettingsPanel` 画质按钮可点击，显示当前档；没有“后续版本”灰字。
- [x] `UiSettings` 持久化 `quality` 到 `user://ui_settings.cfg`；重启后保持；不改存档结构。
- [x] `VisualQualityAutoTuner` 不再写 `Current`；低帧只提示一次，不强制降档。
- [x] `SaveSettingsRules.IsSettingSupported(Quality)` 为 true；`UnsupportedSettingLabel` 只用于音量。
- [x] `P1aSelfTest` 的旧“画质档：后续版本”断言已更新；新增画质循环/持久化单测通过。
- [x] 150% 字号 + 高对比下设置面板不溢出；`--p1e-shot` 截图留档。

## 9. 回归与交付

- [ ] `dotnet build DormitoryNotesGodot.csproj` 0 错误、0 新警告。
- [ ] `dotnet test tests\DormitoryNotesGodot.Tests.csproj` 全通过；记录总用例数。
- [ ] headless P1A PASS；记录 `checks=` 数量；真实 `save_auto.json` 的 SHA256 与验收前一致。
- [ ] P1e 主菜单/HUD/设置/背包截图无黑屏、无空胶囊、无按钮出屏。
- [ ] 主菜单默认画质为 Medium；设置里切 High 后进游戏生效；切回 Low 也生效。
- [ ] README 当前阶段、`ARCHITECTURE.md` §7、AUD-255～260 / AUD-541、任务书 P3 状态已同步。
- [ ] `git status` 只含本单改动；新资产、`.import`、Blender 源、报告都在；没有临时垃圾文件。
- [ ] 没有未批准的 Cowork 任务；没有全身重生成；没有动作购买记录。

## 10. 证据包

放在 `reports/archive/hero-quality/`：

- `asset-audit.md`：GLB 解析、贴图尺寸、骨骼清单、UV 对齐结论
- `compare-front.png`、`compare-side.png`、`compare-back.png`：参考 vs 游戏内
- `closeup-1m.png`、`closeup-blink.png`、`closeup-jaw.png`、`closeup-gaze.png`
- `over-shoulder-dusk.png`、`backpack-side.png`、`shoes-contact.png`、`collar.png`
- `gait.log`：`--p22-stride` 原始输出
- `perf-medium.log`、`perf-high.log`：`--p22-perf` 原始输出
- `lod0.png`、`lod1.png`、`lod2.png`
- `settings-quality.png`、`ui-panels-150.png`
- `p1a.log`、`build.txt`、`test.txt`、`check_glb.txt`

## 11. 复验命令

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet9"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_ROLL_FORWARD = "LatestMajor"

dotnet build DormitoryNotesGodot.csproj
dotnet test tests\DormitoryNotesGodot.Tests.csproj

# 按本机 Godot 路径替换 <godot> / <godot-console>
& "<godot-console>" --headless --path .
& "<godot>" --path . -- --ui-panels-shot
& "<godot>" --path . -- --p1e-shot
& "<godot>" --path . -- --p22-stride
& "<godot>" --path . -- --p22-perf
& "<godot>" --path . -- --hero-closeup-shot
```

> `--hero-closeup-shot` 在 HQ-11 新增；如果还没实现，先用 P1e 截图流程临时拍 1 米机位。
> 不要同时启动两个 Godot 实例；性能采样前按 `--p22-perf` 口径预热 60 帧并交替跑。

## 12. 签署

| 角色 | 负责人 | 日期 | 结论 |
|---|---|---|---|
| Blender/资产 |  |  |  |
| Code/接入 |  |  |  |
| QA/验收 |  |  |  |
| 产品/方向 |  |  |  |

未通过项必须写清：哪一项、证据路径、修复单号/负责人、复验日期。不能只写“基本可以”。
