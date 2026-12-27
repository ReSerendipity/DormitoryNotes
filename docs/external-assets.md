# 外部素材引入规则（2026-12-27 起）

> 决策来源：2026-12-27 用户指示「更改规则，因为很多素材可以拿现成的使用，避免重复造轮子」。
> 本文件取代旧口径「不引外部美术/音频资源」与 D16「只从自家 Unity 源仓只读复制 CC0」的限制。
> 历史已入库资产（D16 六张贴图、Kenney BlockyCharacters 12 款、Quaternius Nature 18 文件）及其
> AUD-402 / AUD-255 / AUD-718 哈希判据不回退，继续有效。

## 1. 总则

- **先查现成，缺了再自建**：美术（模型 / 贴图 / 材质 / 天空 / 动画）、音频（音效 / 环境声 / 音乐）、
  字体、UI 图标等，优先从许可清晰的现成素材里选（Godot Asset Library、Godot Asset Store、CC0 素材站等）；
  确实没有合适的，再进 Blender 自建。
- 外部素材与自建素材同等对待：进仓即受本仓建模口径、性能预算与审计判据约束。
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
| 2026-12-27 | Playful Inputs UI Kit | 2D UI 图标（SVG） | https://store.godotengine.org/asset/head-quarters/playful-inputs-ui-kit/ | Amaury Hauler x Head Quarters | CC0 1.0 | 1.0（2026-10-30）/ 2026-12-27 | 源包 `2824DEC7…E312`；逐文件见 `assets/ui/input_icons/SHA256SUMS.txt` | `assets/ui/input_icons/playful_keyboard_dark_svg/`（Dark Theme · Keyboard & Mouse · SVG 子集 102 个） | PC 键位图标（键帽 + 鼠标）；已接入 HUD 右下 `KeyHints`（Shift / C / V 三枚 + 文案 · AUD-822）与操作说明 `KeyGrid` 19 枚键帽（AUD-823） |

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
    HUD 右下新增 `KeyHintsPad`（A 跳跃 / X 交互 / B 蹲伏 / Y 视角，键鼠态隐藏，与 `KeyHints` 二选一）；
    `InteractionPrompt` 由 builder 预建 `PromptGlyph`（Token X）：手柄时 `[E] 文案` → 图标 + 文案，键鼠原样；
    `DialoguePanel.HintText`：手柄时「点击 / A 继续」（选项句「点击选项 / 方向键选择」），切换时实时改写；
    devtools `--gp-shot`（`devtools/GamepadPromptShot.cs`）实拍 `_gp-hud.png` / `_gp-dialogue.png`。
    （手柄没有冲刺绑定：`KeyHintsPad` 只列 A/X/B/Y 四枚面键，冲刺仍为键盘 Shift。）
  - 审计：AUD-821（3 份 SHA256SUMS 清单哈希钉死 + 121 文件逐条重算 + 三份许可原文）、
    AUD-822（键帽接入 + 手柄图标条在树/可调 + DebugDraw3D 注册）、AUD-823（操作说明 KeyGrid 19 枚键帽）、
    AUD-824（运行期手柄提示：KeyHintsPad 4 枚图标 + 文案、键鼠态默认、切手柄翻面 / 交互提示换图标、复位、
    对话提示改写）落 `devtools/Audit/SceneWiringAudit.cs`；P1a 增 EXT-01 九条（1332 → 1341）。
  - 性能账（§4 第 4 项）：Debug Draw 3D 只在 Debug devtools 程序集编译（主 / Release 程序集排除、
    导出预设排除），主线不挂任何节点或自动加载，Release 零开销；Playful Inputs 当前实际挂图 19 种键帽
    （HUD 3 枚 + 操作说明 19 枚，含 Shift/C/V 重复；均 CompressedTexture2D），不进世界合批 / 共享材质账
    （AUD-541 口径不变）；运行期提示新增 5 个 `GamepadGlyphView`（KeyHintsPad 4 + PromptGlyph 1，键鼠态隐藏、
    仅切换或提示刷新时重绘），纯代码 draw rect，零贴图、零额外材质。

## 6. 历史文件说明

- `docs/cc0-surfaces.md`、`docs/cc0-nature.md`：记录 2026-11 旧口径下两批资产的来源与哈希边界，继续有效。
- 其他 `reports/` 下提到「不引外部美术/音频」的段落均为当时历史记录，不再作为规则引用。