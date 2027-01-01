# 外部素材引入规则（2026-12-27 起）

> 决策来源：2026-12-27 用户指示「更改规则，因为很多素材可以拿现成的使用，避免重复造轮子」。
> 本文件取代旧口径「不引外部美术/音频资源」与 D16「只从自家 Unity 源仓只读复制 CC0」的限制。
> 历史已入库资产（D16 六张贴图、Kenney BlockyCharacters 12 款、Quaternius Nature 18 文件）及其
> AUD-402 / AUD-255 / AUD-718 哈希判据不回退，继续有效。

## 1. 总则

- **先查现成，缺了再自建**：美术（模型 / 贴图 / 材质 / 天空 / 动画）、音频（音效 / 环境声 / 音乐）、
  字体、UI 图标等，优先从许可清晰的现成素材里选（Godot Asset Library、Godot Asset Store、CC0 素材站等）；
  确实没有合适的，再进 Blender 自建。
- **画风匹配（2027-01-01 起）**：所有外部素材须同时符合 [`docs/art-style.md`](art-style.md) 的画风基准——启动画面/启动动画的电影感写实 3D 夜景校园（深蓝夜空、暖金灯光、湿路面反光、写实 PBR 材质）。旧「风格化低模」方向作废；欧美卡通、日式校园、低模平涂、奇幻/像素类不得作为北校区建筑/场景/道具外观依据（通用工具/道具可按许可收编并登记）。启动画面只作画风参考，不作布局/建筑形制依据。
- 外部素材与自建素材同等对待：进仓即受本仓建模口径、性能预算与审计判据约束。
- **范围（2026-12-31 补充）**：学校相关参考/素材/调研**仅限上犹中学北校区（老校区）**；禁止以南校区（迎宾大道 199 号/2022 新校区）任何图片、航拍、平面图、楼名或数据作为参考、对照或调研依据；只描绘南校区的专属素材不采用，无法确认是北校区的“上犹中学”素材不采用。详见 `docs/north-campus-only.md`。
- 不再逐件「单独拍板」；改为**先登记后入库**（见 §4 台账），登记完整即视为合规。

## 2. 许可口径

| 档位 | 许可 | 处理 |
|---|---|---|
| 直接用 | CC0 / Public Domain；MIT / BSD / Apache-2.0 / ISC 等宽松许可；OFL 字体 | 登记即可 |
| 留档可用 | CC-BY 3.0/4.0（需署名）；专有但免费可商用（royalty-free EULA 等） | 登记 + 许可原文或链接入台账；需署名的写进游戏 credits |
| 不收 | GPL / AGPL / LGPL 等传染性许可；NC / ND；无许可文件或来源不明 | 不引入；已引入即回退 |

## 3. 落点与收编口径

- **贴图**：`assets/art/surfaces/` 或 `assets/art/textures/`，许可原文同目录 `LICENSE-<来源>.txt`。
  导入规格沿用既有口径：最大边 ≤1.5m 用 1024²、>1.5m 用 2048²（`export_kit.py --tex-max`）；
  VRAM 压缩（BC7，法线 BC5）；`AC_*` 六张 CC0 地面图保持无损（AUD-551）。
- **3D 模型（仍走 Blender 收编）**：外部 GLB / FBX / OBJ 先导入 Blender 整理——1 unit = 1 m、
  pivot 底面中心、正面朝 -Z、禁止非均匀缩放、单件 ≤2 材质槽、单 mesh 单材质优先——`.blend` 源文件入库
  `art/src/<category>/`，再经 `export_kit.py --no-tex` 导出 GLB 到 `assets/art/models/<category>/`。
  C# 仍只保留碰撞体、语义区、锚点、合批与灯光；`check_no_code_geom.py` 护栏不变。
- **音频**：入 `assets/audio/<category>/`（ogg / wav，走 Git LFS）；`ProceduralAudio` 保留，可按需替换或兜底。
- **字体 / UI 图标**：入 `assets/ui/`（或对应资源目录），台账记录来源与许可。
- **插件（addons）**：装 `addons/<name>/`；台账记录来源、版本、许可与平台支持（需同时覆盖 Windows + Android，
  或为纯 GDScript / C#）；不改 `src/` 依赖方向。

## 4. 收编清单（入库前逐项过）

1. 台账登记（§5）：名称 / 类型 / 来源 URL / 作者 / 许可 / 版本或获取日期 / SHA256 / 落点 / 用途。
2. 许可原文或链接存档（同目录 `LICENSE-<来源>.txt` 或台账内 URL）。
3. 大二进制走 Git LFS（png / jpg / glb / fbx / blend / wav / ogg / mp3 / ttf / otf；2026-12-27 起含 `*.dll` / `*.so`）。
4. 性能账：计入 dc / prim / VRAM / 移动端预算（真机 RMX5010 实测不得低于现有基线）。
5. 审计：同一批补 AUD 判据（在盘 + SHA256 + 许可 + 实际被使用），并入 xUnit / P1A / 场景审计；
   不得只落盘不用；合批与共享材质（AUD-541）口径不变。
6. 跑 `tools/verify.ps1` 全绿（或按变更范围说明未跑的项）。

## 5. 台账

| 日期 | 名称 | 类型 | 来源 URL | 作者 | 许可 | 版本/获取日 | SHA256 | 落点 | 用途 |
|---|---|---|---|---|---|---|---|---|---|
| 2026-12-27 | Gamepad Glyphs | 插件（GDScript） | https://godotengine.org/asset-library/asset/5688 | jeffrey-nz | MIT | v1.0.0 / 2026-12-27 | 源包 `230D71E8…F45F`；逐文件见 `addons/gamepad_glyphs/SHA256SUMS.txt` | `addons/gamepad_glyphs/` | 手柄按键图标（代码绘制，自动识别 Xbox / PlayStation / Switch）；已接入操作说明面板 `GamepadGlyphStrip`（EXT-01 · AUD-822）与运行期提示：HUD 手柄键位条 `KeyHintsPad`（A/X/B/Y）+ `[E]` 交互提示图标 + 对话继续提示（EXT-01 续 · AUD-824） |
| 2026-12-27 | Debug Draw 3D (4.4.1+) | 插件（C++ GDExtension） | https://godotengine.org/asset-library/asset/1766 | DmitriySalnikov | MIT | v1.7.3 / 2026-12-27 | 源包 `E16C7E1B…4C70`；逐文件见 `addons/debug_draw_3d/SHA256SUMS.txt` | `addons/debug_draw_3d/`（裁剪：仅 Win 编辑器 dll + Android arm64 调试/发布 so） | devtools 3D 调试绘制（仅开发期；导出预设已排除）；GDExtension 已注册（`DebugDraw3D` · AUD-822）；已接入 devtools：`--dd3d-shot` 取证工具（`Dd3dProbeShot`） |
| 2026-12-27 | Playful Inputs UI Kit | 2D UI 图标（SVG） | https://store.godotengine.org/asset/head-quarters/playful-inputs-ui-kit/ | Amaury Hauler x Head Quarters | CC0 1.0 | 1.0（2026-10-30）/ 2026-12-27 | 源包 `2824DEC7…E312`；逐文件见 `assets/ui/input_icons/SHA256SUMS.txt` | `assets/ui/input_icons/playful_keyboard_dark_svg/`（Dark Theme · Keyboard & Mouse · SVG 子集 102 个） | PC 键位图标（键帽 + 鼠标）；已接入操作说明 `KeyGrid` 19 枚键帽（AUD-823）；HUD `KeyHints`（Shift / C / V 三枚 + 文案 · AUD-822）自 2026-12-28 起桌面键鼠默认隐藏不占屏（节点保留作审计/资产挂载），仅手柄激活时显示 `KeyHintsPad` |
| 2026-12-27 | OpenGameArt CC0 音频（全量 12 槽） | 音频（OGG） | https://opengameart.org/content/ambient-bird-sounds · /crickets-ambient-noise-loopable · /fantozzis-footsteps-grasssand-stone · /jump-landing · /jump-landing-sound · /menu-choice · /completion-sound · /plingy-coin · /heartbeat-single-sound · /ghost-breath | isaiah658；Wolfgang_；qubodup（Fantozzi 原录）；Macro；qubodup；Sudocolon；HaelDB（双许可取 CC0）；Fupi；qubodup；qubodup | CC0 1.0 | 2026-12-27 | 逐文件见 `assets/audio/SHA256SUMS.txt`（12 条）；来源/处理见 `assets/audio/LICENSE-opengameart-cc0.txt` | `assets/audio/ambience/amb_day_campus.ogg`、`amb_night_campus.ogg`；`assets/audio/sfx/sfx_{step,step_run,jump,land,confirm,notify,quest,pickup,heartbeat,whisper}.ogg` | 全量 12 槽：白昼鸟鸣 / 夜晚虫鸣环境声 + 走 / 跑 / 跳 / 落 + 确认 / 通知 / 任务 / 拾取 / 心跳 / 低语气声；已接入 `ProceduralAudio.FileOverrides`（文件优先、缺失回落程序化；AUD-512/825） |
| 2026-12-27 | Terrazzo 011 | 贴图（JPG，Color 通道） | https://ambientcg.com/view?id=Terrazzo011 | ambientCG | CC0 1.0 | 1K-JPG / 2026-12-27 | 源包 `Terrazzo011_1K-JPG.zip`；Color 1024→512 LANCZOS + 按旧 GEN 的 RGB 均值/标准差调平；逐文件见 `assets/art/surfaces/SHA256SUMS.txt` | `assets/art/surfaces/AC_Terrazzo011_Diffuse.jpg`（512×512，62 KB） | 替换自生成 `GEN_Terrazzo_512.png`，`T_Terrazzo` 水磨石（SurfaceTextures 覆盖表 · AUD-826）；`GEN_Terrazzo_512.png` 与 `.import` 已删（历史从 git 取） |
| 2026-12-27 | Noto Sans SC（variable） | 字体（TTF） | https://github.com/google/fonts/tree/main/ofl/notosanssc | Google · Adobe（Noto CJK） | SIL OFL 1.1 | `NotoSansSC[wght].ttf`（17,772,300 B）/ 2026-12-27 | 逐文件见 `assets/ui/fonts/SHA256SUMS.txt`；许可原文 `assets/ui/fonts/OFL.txt` | `assets/ui/fonts/NotoSansSC-VF.ttf` | UI 正文字体：`HudTheme.CreateUiFont()` 优先返回该 FontFile（缺失回落 SystemFont；AUD-571 字符覆盖仍过 · AUD-827） |
| 2026-12-27 | Noto Serif SC（variable） | 字体（TTF） | https://github.com/google/fonts/tree/main/ofl/notoserifsc | Google · Adobe（Noto CJK） | SIL OFL 1.1 | `NotoSerifSC[wght].ttf`（25,125,512 B）/ 2026-12-27 | 逐文件见 `assets/ui/fonts/SHA256SUMS.txt`；许可原文 `assets/ui/fonts/OFL-NotoSerifSC.txt` | `assets/ui/fonts/NotoSerifSC-VF.ttf` | 展示字体（boot 标题 / 结局面板标题与数值）：`HudTheme.CreateDisplayFont()` 优先返回该 FontFile（缺失回落 SystemFont 衬线链；AUD-828） |

（历史批次不重登，见 `docs/cc0-surfaces.md`、`docs/cc0-nature.md`。）

### 5.1 首批收编明细（2026-12-27）

- **Gamepad Glyphs**：全量 6 文件（`gamepad_glyph.gd` / `gamepad_kind.gd` + `.uid`、`LICENSE`、`README.md`）；
  无 `plugin.cfg`，靠 `class_name` 全局可用，无须改 `project.godot`。
- **Debug Draw 3D**：上游 zip 含 `examples_dd3d/` 与全平台库（addon 约 43 MB）；本仓只收 11 文件（约 4.1 MB）：
  gdextension + `.uid`、`LICENSE`、`README.md`、`libs/.gdignore` + `.gitignore`、Windows 编辑器 dll ×1、
  Android arm64 调试 / 发布 so 各 1、`native_api/`（hpp + cs）；其余平台/架构库与示例未收。
  导入后 Godot 为 cs 生成一枚 `.uid`（随源文件入库，不入 SHA256SUMS 清单）。
  配套改动：三个导出预设 `exclude_filter` 增加 `addons/debug_draw_3d/*`；主 csproj `DefaultItemExcludes`
  增加 `addons\debug_draw_3d\**`（生成的 C# API 不编进主 / Release 程序集）；devtools 工程
  `devtools/DormitoryNotesDevTools.csproj` 单独把 `native_api/cs/dd3d_cs_api.generated.cs` 编进 DevTools 程序集
  （已接入 `--dd3d-shot`，实测 Release 主 DLL 不含 `DebugDraw3D` / `InternalDD3DApiLoaderUtils` 符号）；
  `.gitattributes` 的 `*.so` / `*.dll` 由 `binary` 改为 LFS。
- **Playful Inputs UI Kit**：源包 4492 项 / 25.7 MB（Dark + Light 两主题 × 8 类 × 5 档 PNG + SVG）；
  本批只收 Dark Theme · Keyboard & Mouse · SVG（107 个中 5 个源包文件名损坏重名 `Keyboard_<U+FFFD>_vector.svg`，
  Windows 无法落盘，未收；实收 102 个）+ 许可与说明原文（`LICENSE-playful-inputs.txt`、`README-playful-inputs.txt`）。
- **状态**：
  - 2026-12-27 入库批：三件完成 §4 第 1–3 项（台账 / 许可 / LFS）并入库。
  - 2026-12-27 接入批（EXT-01）：**Gamepad Glyphs** → 操作说明面板 `GamepadGlyphStrip`
    （`src/UI/GamepadGlyphStrip.cs`，C# 经 `GDScript.Call` 调 `size_of` / `paint`；面板高 760 → 850 让位）；
    **Playful Inputs** → HUD 右下 `KeyHints`（`HBoxContainer`：Shift / C / V 三枚键帽 + 冲刺 / 蹲伏 / 视角）
    + 操作说明「电脑」键位表 `KeyGrid` 键帽化（19 枚键帽，鼠标格保留文字；`src/UI/HelpPanel.cs`）；
    **Debug Draw 3D** → GDExtension 注册（`ClassDB.ClassExists("DebugDraw3D")`）+ devtools 接入：
    `devtools/Dd3dProbeShot.cs`（`--dd3d-shot` 窗口取证：盒 / 球 / 胶囊线框 + 箭头 + 折线 + 3D 文字，
    存图并打印 `DD3D_SHOT_SAVED`；C# API `native_api/cs/dd3d_cs_api.generated.cs` 仅由 devtools 工程编译）。
  - 2026-12-27 运行期提示批（EXT-01 续）：**Gamepad Glyphs** 从说明面板走进运行期——
    `src/Core/GamepadHands.cs`（桥接 `GamepadKind`：`HUDManager._Input` 把每个输入事件转 `note(e)`，
    键鼠态鼠标移动与键盘回声直接跳过；`Changed` 广播键鼠 ↔ 手柄切换；`SetPad` / `Reset` 供自检与实拍）；
    `src/UI/GamepadGlyphView.cs`（单枚图标控件，家族自适应）；
    HUD 右下新增 `KeyHintsPad`（A 跳跃 / X 交互 / B 蹲伏 / Y 视角，键鼠态隐藏；2026-12-28 起键鼠 `KeyHints` 默认隐藏，仅手柄激活时显示 `KeyHintsPad`）；
    `InteractionPrompt` 由 builder 预建 `PromptGlyph`（Token X）：手柄时 `[E] 文案` → 图标 + 文案，键鼠原样；
    `DialoguePanel.HintText`：手柄时「点击 / A 继续」（选项句「点击选项 / 方向键选择」），切换时实时改写；
    devtools `--gp-shot`（`devtools/GamepadPromptShot.cs`）实拍 `_gp-hud.png` / `_gp-dialogue.png`。
    （手柄没有冲刺绑定：`KeyHintsPad` 只列 A/X/B/Y 四枚面键，冲刺仍为键盘 Shift。）
  - 审计：AUD-821（3 份 SHA256SUMS 清单哈希钉死 + 121 文件逐条重算 + 三份许可原文）、
    AUD-822（键帽接入 + 手柄图标条在树/可调 + DebugDraw3D 注册）、AUD-823（操作说明 KeyGrid 19 枚键帽）、
    AUD-824（运行期手柄提示：KeyHintsPad 4 枚图标 + 文案、键鼠态 KeyHints/KeyHintsPad 均默认隐藏、切手柄显示 KeyHintsPad / 交互提示换图标、复位、
    对话提示改写）落 `devtools/Audit/SceneWiringAudit.cs`；P1a 增 EXT-01 九条（1332 → 1341）。
  - 性能账（§4 第 4 项）：Debug Draw 3D 只在 Debug devtools 程序集编译（主 / Release 程序集排除、
    导出预设排除），主线不挂任何节点或自动加载，Release 零开销；Playful Inputs 当前实际挂图 19 种键帽
    （HUD 3 枚 + 操作说明 19 枚，含 Shift/C/V 重复；均 CompressedTexture2D），不进世界合批 / 共享材质账
    （AUD-541 口径不变）；运行期提示新增 5 个 `GamepadGlyphView`（KeyHintsPad 4 + PromptGlyph 1，键鼠态隐藏、
    仅切换或提示刷新时重绘），纯代码 draw rect，零贴图、零额外材质。
  - 2026-12-27 第二批（盘点后收编，§6.3 的 1–3 项）：
    **音频 CC0 全量批** → `ProceduralAudio.FileOverrides`（12 槽全量）。先试水 6 槽：`AmbDay` / `AmbNight` /
    `SfxStep` / `SfxStepRun` / `SfxJump` / `SfxLand`；同日补齐其余 6 槽：`SfxConfirm` ← Sudocolon「Menu Choice」、
    `SfxNotify` ← HaelDB「Completion sound」gmae.wav、`SfxQuest` ← HaelDB「Completion sound」completetask_0.mp3、
    `SfxPickup` ← Fupi「Plingy Coin」、`SfxHeartbeat` ← qubodup「Heartbeat (single sound)」、
    `SfxWhisper` ← qubodup「Ghost breath」。全部转单声道 44.1kHz OGG 并按槽位裁切/淡入淡出/电平归一（逐条处理见
    `assets/audio/LICENSE-opengameart-cc0.txt`）；命中且可载入用 `AudioStreamOggVorbis`（循环槽 `Loop = def.Loop`），
    缺失/失败回落程序化 `Build`（AUD-825 验证兜底仍可用）。来源：isaiah658「Ambient Bird Sounds」（+4.5dB）、Wolfgang_「Crickets Ambient Noise -
    loopable」（+13.5dB）、qubodup 上传的 Fantozzi 石面脚步 StoneL1 / StoneR1（走 / 跑，−3.8 / −2.8dB）、
    Macro「Jump Landing」Jump 3 取 0–0.30s 起跳段（−1.1dB，尾 70ms 淡出）、qubodup「Jump Landing Sound」
    jumpland.wav 作落地（−0.7dB，尾 45ms 淡出）；许可与处理详见 `assets/audio/LICENSE-opengameart-cc0.txt`。
    **Terrazzo** → `T_Terrazzo` 覆盖改指 `AC_Terrazzo011_Diffuse.jpg`：ambientCG 1K Color 下采样 512
    （对齐 `SurfaceTextures.Size`），并按旧 `GEN_Terrazzo_512` 的 RGB 均值 (0.577,0.567,0.543) 与标准差
    (0.054,0.051,0.042) 逐通道调平（成品均值/标准差与旧图一致，RGB 均值 0.577/0.567/0.543、亮度 0.568/0.051）；
    旧 `GEN_Terrazzo_512.png` 与 `.import` 删除（`tools/blender/gen_terrazzo.py` 留作历史生成脚本）。
    **字体** → 正文 `assets/ui/fonts/NotoSansSC-VF.ttf`（+ `OFL.txt`）、展示 `assets/ui/fonts/NotoSerifSC-VF.ttf`
    （+ `OFL-NotoSerifSC.txt`）；`HudTheme.CreateUiFont()` / `CreateDisplayFont()` 首次调用加载
    FontFile 并各自缓存单实例，资源缺失回落原 SystemFont 链（正文黑体链 / 展示宋体链）。
    **Debug Draw 3D 常规调试叠加** → `devtools/Dd3dDebugOverlay.cs`（`--dd3d-debug` 常驻，`--dd3d-debug-shot`
    稳定 4s 后存 `dd3d-debug.png` 并退出）：DispatchGui 先 `mountRuntimeSystems()` 再挂叠加，自动开新局、跳过
    BootSplash、告辞序章对话；每帧（0.1s hold）画玩家胶囊（青色 + PLAYER）、相机交互射线 2.5m + 当前目标
    （品红 TARGET）、自检走点路线（`CampusSpike.Waypoints` 5 点橙色球 + WP 编号 + 连线）、语义区
    （Area3D 下 BoxShape3D 线框，名以 `Area_` 开头或含 `Zone`，实拍 14 个 Box；绿色 + 区名）。
    亮度回归（同构建同窗口 A/B：`--p10-shot --p10-tag=gen`（旧 GEN）vs `terra`（AC），每 24px 采样均值）：
    s2-0710 114.1→113.9（−0.2）、s2-1200 118.1→118.0（−0.1）、s3-1200 110.5→110.5（+0.1）、
    s3-1730 74.4→74.4（−0.1）、s1-0540 52.8→50.9（−1.9，破晓暗场）。
  - 审计（第二批 + 展示字体增补）：AUD-821 清单账扩到 6 份 SHA256SUMS / 138 文件 / 许可 MIT×2 + CC0×3 + OFL×2；
    AUD-512 改口径「12 槽 CC0 OGG 覆盖（循环随 def）逐槽核对」；
    新增 AUD-825（音频 12 槽 OGG 覆盖在用 + 程序化兜底 `Build` 仍可用）、AUD-826（`T_Terrazzo` 走覆盖且 512² 非纯色）、
    AUD-827（`CreateUiFont()` 返回 Noto Sans FontFile）、AUD-828（`CreateDisplayFont()` 返回 Noto Serif FontFile 且常用字覆盖）；
    P1a 增 4 条（1341 → 1345）。
    性能账：12 个 OGG 合计约 500 KB（磁盘）/ 解码由引擎原生 OGG 完成，替代 12 槽内存合成（省运行期合成开销）；
    `AC_Terrazzo011_Diffuse.jpg` 62 KB 替代原 `GEN_Terrazzo_512.png` 332 KB（同 512²）；字体 17 MB + 25 MB 走 LFS，
    仅 UI 字体加载（`CreateUiFont` / `CreateDisplayFont` 各缓存单实例），无运行时每帧开销。

## 6. 候选评估与自建资产盘点（2026-12-27）

> 按 §1「先查现成，缺了再自建」做的第一轮盘点：先评估上轮检索到、当时没细看的候选插件，
> 再按类别看现有自建资产里还有哪些现成替换空间。本节只记结论与候选，**未收编的候选不进 §5 台账**；
> 真要收时按 §4 清单走（台账 / 许可原文 / LFS / 性能账 / AUD 判据 / 门禁）。

### 6.1 候选插件逐项评估（2026-12-27，Asset Library API 4.7 实查）

| 候选 | 版本 · 许可 · 引擎 | 结论 | 理由 |
|---|---|---|---|
| MeshAnvil StaticBatch（5683） | v1.0.0 · MIT（Free Core）· Godot 4.7+ .NET | 不收 | 运行时按材质 + 4m XZ 网格合并静态网格（官方 480 prop 基准 971→491 dc，-49%）；本仓性能账已定位「立面合批后 dc 1860、GPU 不降 → 瓶颈在图元/着色」，dc 不是瓶颈；且它在运行期替换叶 `MeshInstance3D` 节点，会撞按名钉节点 / 路径的审计（AUD-282/283/521 等），收益低风险高 |
| Blendot（5504） | v0.1.2 · MIT · Godot 4.4+ / Blender 4.2+ | 暂不收 | 编辑器内一键 Blender 打开并回写 `.glb` / `.fbx`；会绕开 §3 的「`art/src/<category>/*.blend` 源入库 → `export_kit.py --no-tex` → `models/`」收编管线（无 `.blend` 源、无导出校验）。属个人效率插件，可自装不入仓 |
| Blender Dock（5629） | v0.9.0 · GDExtension MIT + Blender 侧脚本 `godot_link.py` **GPL-3.0-or-later** · Godot 4.7 · 仅 Windows | 不收 | Blender 侧脚本是 GPL（§2 传染性许可不收）；另要求 Blender 5.1、仅 Windows 编辑器 |
| Kenney Input Prompts（2655） | v1.1 · CC0 · Godot 4.2 | 不收 | 输入提示图标与已收 Playful Inputs（102 键帽 SVG）+ Gamepad Glyphs（手柄图标）重叠 |
| FrameGauge | — | 移出候选池 | Asset Library（4.7 筛选 + 关键字）与网页检索均查无此插件，划掉 |

### 6.2 自建资产盘点（按类别，2026-12-27 在盘口径）

| 类别 | 现状 | 现成可替换候选 | 结论 / 优先级 |
|---|---|---|---|
| **音频** | **零音频文件**：`ProceduralAudio` 12 槽全程序化合成（`AmbDay` / `AmbNight` 8s 循环 ×2；`SfxConfirm/Notify/Quest/Pickup/Whisper/Heartbeat/Step/StepRun/Jump/Land` 0.11–1.1s ×10），无 BGM | CC0 / 免费商用录音：校园环境声（白昼鸟鸣人声底噪、夜晚虫鸣风声）、水泥/室内脚步、拾取 / 确认 / 任务提示短音效 | **最高优先（最大「重复造轮子」）**：写实画面配合成音效违和。接入走 `FileOverrides` 式覆盖表（命中读 `assets/audio/<category>/`，否则回落程序化）；须改现有「12 槽全部绑定程序化合成流」审计判据，并按 §4 收编（台账 / LFS / AUD） |
| 贴图·表面 | `assets/art/surfaces/`：6 张 CC0 `AC_*`（AUD-402 冻结）+ 2 张自生成 `GEN_*` | `GEN_Terrazzo_512`（水磨石 albedo）→ ambientCG CC0 Terrazzo 材质（Terrazzo004/005/011/013/018 等 albedo，1K 起）；`GEN_PlasterDetail_1024` 是均值 0.5 的乘法数据图，现成 albedo 不适配 | 中：Terrazzo 可换（需重跑亮度对照与 AUD-551/552 规格）；Plaster 保留自建 |
| 贴图·模型配套 | `assets/art/textures/` 12 目录 / 41 PNG（另 41 个 `.import`），与 GLB 一一绑定 | 不单独替换（跟模型走） | — |
| 模型 | `assets/art/models/` 228 GLB（190.6 MB）+ 18 FBX + 350 PNG + 207 JSON；`art/src` 65 个 `.blend` 源。外部 CC0 已有：Quaternius Nature 5 FBX + 12 贴图、Kenney BlockyCharacters 12 款（students） | 校园建筑 / 道具 / 人物为写实校园风，现成 CC0 库以 low-poly / 奇幻 / 像素为主，风格不搭；同源 Quaternius 包内仅剩 `CommonTree_3` 等少量未收项 | 低：继续自建；除非出现写实校园道具 / 建筑包 |
| 字体 | 正文 Noto Sans SC、展示 Noto Serif SC 均已 OFL 收编（`assets/ui/fonts/`，AUD-827/828）；缺失时回落 SystemFont | OFL 中文字体 | 已完成（2026-12-27）：`CreateUiFont` / `CreateDisplayFont` 优先返回 FontFile，固定桌面与 Android 字形 |
| UI 图标 | HUD 7 种线性图标（背包 / 本子 / 地图 / 设置 / 跑 / 蹲 / 体力）与安卓触屏 6 键（跳 / 交互 / 蹲 / 跑 / 视角 / 暂停）+ 摇杆 move 标记均已为**自绘 SVG**（`assets/ui/hud_icons/`，12 枚 96×96，24×24 viewBox，项目自有）；`HudGlyph` 读 SVG，`MobileControls` 由单字改贴 SVG 图标（2026-12-28）；键帽 / 手柄图标已外部；boot 3 张 PNG | 现成线性图标库（Lucide ISC / Tabler MIT / game-icons CC-BY） | 外部库仍不替换（参考图 alignment / parity 风险保留）；自绘补齐已落地：`HudGlyph` 7 枚 + `MobileControls` 6 枚圆键 + move 标记，AUD-829 / P1a EXT-01 核对（见 `assets/ui/hud_icons/README.md`）。Playful Inputs 其余主题 / 类别（Light 主题、Joysticks 摇杆图形、PNG 档）经核对不适用：Light 与暗色 HUD 冲突、Joysticks 与 Gamepad Glyphs 重复，按「不得只落盘不用」不收 |

### 6.3 建议下一步（2026-12-27 当日已执行：① 音频 12 槽全量（先试水 6 槽、同日补齐 6 槽）、② Terrazzo011 换 CC0、③ Noto Sans SC OFL 收编接入，见 §5.1 第二批；后续又补收 Noto Serif SC 展示字体（AUD-828）；HUD 图标已于 2026-12-28 自绘 SVG 补齐，见 §6.2 UI 图标行）

1. **音频试水批**：先挑 2 条环境声（白昼 / 夜晚）+ 4 条脚步（走 / 跑 / 跳 / 落），做 `FileOverrides` 覆盖 + 程序化兜底与审计判据，再扩到全部 12 槽。
2. **Terrazzo 替换**：ambientCG 选一张 CC0 Terrazzo albedo 替换 `GEN_Terrazzo_512`，重跑亮度对照与 AUD-551/552。
3. OFL 字体、HUD 图标替换为可选加分项，优先级最低。

## 7. 历史文件说明

- `docs/cc0-surfaces.md`、`docs/cc0-nature.md`：记录 2026-11 旧口径下两批资产的来源与哈希边界，继续有效。
- 其他 `reports/` 下提到「不引外部美术/音频」的段落均为当时历史记录，不再作为规则引用。