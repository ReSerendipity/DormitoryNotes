# 2026-12-18 审查整改收口报告

依据：2026-12-18 仓库审查建议，按既定拍板逐项执行。2026-12-19 追加三项决策并已落地：

1. 历史体积/LFS：仅加 LFS 规则与迁移预案，不改写体积历史、不 push；
2. `reports/`：仅脱敏当前树 266 个已跟踪历史文件的本机路径，不改写历史；
3. 历史 DCO：本地补签重写全部历史，使当前 `main` 全部提交带 `Signed-off-by`（不改写远端、不 push）。

相关提交（重写后短哈希；均为 `git commit -s`，身份 `Doro <259081123+ReSerendipity@users.noreply.github.com>`）：

- `a57b6ac` feat(world): P0-18 场景/道具资产化（13 件 GLB + P018AssetKit）
- `9a52b1f` fix(save): 读档锁 + .bak 自动恢复加固
- `3a9e388` fix(ui): 全屏切换回调去掉 async void
- `dfcbca7` refactor(devtools): 自检/截图/审计工具拆出独立 DevTools 程序集
- `84fb645` chore(ci): DCO 门控 + 发布边界门禁 + addon 一致性测试 + 脚本路径卫生
- `9ca5136` docs: 同步 2026-12-18 审查读数与 DevTools 拆分口径
- `1f36f87` fix(appearance): 外观审查整改全量落地（角色/建筑/物品）
- `5ec059b` docs: 补 2026-12-18 审查收口报告并校准 12-19 计数
- `740f762` docs(report): 补 gdUnit4Net 集成轨复验读数（4/4）
- `a9740df` chore(privacy): 脱敏当前树 reports 历史证据中的本机路径
- `893840e` chore: 接入 Git LFS 规则、迁移预案与本机路径门控

2026-12-19 另有并行完成的外观审查批次（`1f36f87`），本轮复验在包含该提交的树上进行。

## 逐项结果

1. **读档自动存档损坏修复**：`SaveSystem` 增加 `_restoring` 锁，读档还原期间发布的时段事件不再写自动槽（`ShouldAutoSaveOnPeriodChange` 可单测）；主档损坏/缺失时从 `.bak` 自动恢复，坏主档另存 `.corrupt-<时间戳>`，写回失败如实提示且不覆盖好备份。xUnit +2，P1a 增读档恢复流程自检。
2. **85 处新增代码盒资产化（P0-18/T7）**：新增 Blender 脚本 `art/tools/build_p0_18_assets.py`、3 个 `.blend` 源文件、13 件 GLB（含 4 件慰藉道具）；`src/World/P018AssetKit.cs` 按节点名装配并覆写共享材质，碰撞 `*_Body` / `StaticBox` 与标签灯光保持代码侧不变。代码几何基线保留 44 处 / 2 文件（`src/CampusSpike.cs` 43、`src/PlayerAvatar.cs` 1），未放宽门控。
3. **根 LICENSE**：新增专有许可（Copyright (c) 2026 ReSerendipity. All rights reserved.），文内列明第三方组件（dialogue_manager MIT、Kenney、Quaternius、CC0 贴图）仍按各自 `LICENSE-*.txt` 独立许可。
4. **DCO 门控与历史补签**：`tools/check_dco.py` + `.github/workflows/ci.yml` 的 `dco` job，对 push/PR 新提交逐条校验 `Signed-off-by`（合并提交自动跳过）。按 2026-12-19 决策在本地以 `git filter-repo` + message callback 为全部历史提交补齐 sign-off：当前 `main` 全部提交均带 `Signed-off-by`，作者/提交者/时间/树/标题逐条比对无漂移；原历史保留在本地备份分支 `backup/pre-dco-20261219`；未 push（远端 `origin/main` 仍是旧历史，后续同步需人工 force push）。
5. **DevTools 拆独立工程**：74 个 QA/自检/截图/审计源文件及 `.uid` 迁至 `devtools/`，新增 `devtools/DormitoryNotesDevTools.csproj`；主 csproj 仅 Debug 构建自动带出，Release/导出不编译不复制（`export_presets.cfg` 三个预设均排除 `devtools/*`）。主程序集只留 `src/Core/DevToolLoader.cs` 反射入口；CI 与 `tools/verify.ps1` 增加 Release 发布边界门禁（Release 无 `DormitoryNotesDevTools.dll`、主 DLL 无工具类型）。
6. **CI 补齐**：`verify` job 包含 Rebuild（Debug 自动构建 DevTools）、xUnit、`python art/tools/check_no_code_geom.py`、`python tools/check_local_paths.py`、Release 发布边界、`--headless --import`、`--audit`；修正过时注释（30 条 addon 警告口径）。不含 30000 帧走点全量自检（墙钟/时序原因维持本机链）。
7. **addon 双副本一致性**：新增 `tests/AddonParityTests.cs`，对 `addons/dialogue_manager` 与 `tests/Integration/addons/dialogue_manager` 逐文件 SHA-256 比对，当前 0 差异。
8. **硬编码本地路径清理**：`art/tools/*.py`、`tools/blender/*.py` 改 `Path(__file__).resolve().parents[2]` / `os.path` 相对定位，`tools/val04-soak.ps1` 改 `$PSScriptRoot`、`$env:ADB`、`$env:ANDROID_SERIAL`；README/docs 中本机路径改为仓内相对路径或环境变量说明。
9. **`reports/` 处理（2026-12-19 更新决策：仅脱敏当前树）**：对 266 个已跟踪 `reports/` 文本文件中的本机用户目录路径共 16895 处替换为占位符 `C:\Users\<user>`（`user`/`HONOR` 两种写法、反斜杠/正斜杠/JSON 双反斜杠形态），不改写历史（旧值仍存在于历史对象中）。新增 `tools/check_local_paths.py` 并在 CI 与 `tools/verify.ps1` 接入门控，防止之后新增的已跟踪文本再写入本机用户目录路径。
10. **`tools/verify.ps1`**：一键链路为 Rebuild（含 DevTools 产出检查）→ xUnit → 代码几何门控 → 本地路径门控 → Release 发布边界 → `--import` → headless 自检 → 场景审计；`-SkipHeadless` 跳过 Godot 段。
11. **文档与注释同步**：README 当前读数、ARCHITECTURE §2 目录计数与 §8 发布边界、TimeManager 起始时间（05:30=330）、GameConstants 月钱口径、HudCanvasBuilder 8 天旧口径等已更新；`art/tools/check_no_code_geom.py` 白名单路径改到 `devtools/`；DCO 重写后 README/docs/本报告中可映射的旧提交短哈希已同步为新哈希。
12. **`async void`**：`SettingsPanel` 全屏切换、`QaFullJourney` 入口改 `async Task` 包装并加异常保护/节点失效判断；剩余匹配仅为注释与第三方 addon 源码。
13. **Git LFS 规则与迁移预案（2026-12-19 决策：只加配置/脚本）**：`.gitattributes` 将 `png/jpg/jpeg/glb/fbx/blend/wav/ogg/mp3/ttf/otf` 配为 `filter=lfs`（未来新增/再次提交的资产大二进制走 LFS）；既有历史未迁移。新增 `tools/migrate_to_lfs.ps1`：默认 dry-run；`-Analyze` 调 `python -m git_filter_repo --analyze`；`-Execute` 先建 `backup/pre-lfs-<时间戳>` 再执行 `git lfs migrate import --everything` + 本地 `gc`（不 push）；`-StripBigBlobsMB N` 可选先经 `git filter-repo` 删除历史大对象。脚本 dry-run 退出码 0 已验证，未执行重写。

## 最终复跑读数（2026-12-19，含 `1f36f87` 外观批次及后续路径/LFS/DCO 收口）

- Rebuild：`dotnet build DormitoryNotesGodot.csproj -t:Rebuild` → 0 错误 / 30 条警告（全部在 `addons/dialogue_manager`；`src/` 与 `devtools/` 均 0 条）。
- xUnit：`dotnet test tests/DormitoryNotesGodot.Tests.csproj` → 772/772 通过（含 addon 双副本哈希一致性与 `.bak` 恢复测试）。
- 代码几何：`CHECK_NO_CODE_GEOM_PASS files=2 hits=44 baseline=44`。
- 本地路径门控：`CHECK_LOCAL_PATHS_PASS files=2643`（当前树已跟踪文本无本机用户目录路径；`<user>` 占位符放行）。
- Godot import：`--headless --path . --import` 退出码 0。
- headless 自检：`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4`；`P1A_PASS checks=1331`。
- 场景审计：`SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48`（na=1 为已判永久 NA 的 AUD-582）。
- gdUnit4Net 集成轨（2026-12-19 补跑）：`dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj` → 4/4 通过（1 纯逻辑 + 3 Godot 运行时冒烟）。
- DCO：当前 `main` 全部 616 个提交逐条校验均含 `Signed-off-by`（重写前旧历史仅 193/612 已签、本轮 3 个新提交已签共 196/615，其余已本地补齐；`backup/pre-dco-20261219` 保留重写前引用）。

红线复核：未改碰撞三角面（碰撞仍为代码盒/胶囊）；未动教室家具与灯位；未恢复 1.25× 缩放；P1A/audit 射线断言未放宽（P1a 仅随 NPC 身高修复收紧胶囊断言，audit 新增 AUD-261）；未 push。

## 剩余事项 / 后续可选

- **LFS 历史迁移未执行**：按 2026-12-19 决策仅加规则与预案；未来需要时运行 `powershell -File tools/migrate_to_lfs.ps1 -Execute`（会改写全部历史）并手工 force push + 协作者重新克隆。
- **本地历史重写后的远端同步未做**：`main` 已补签重写、`origin/main` 仍是旧历史；未来推送需 `git push --force-with-lease origin main`，并确认协作者重新克隆。备份分支 `backup/pre-dco-20261219` 可在验收后删除。
- **历史中的旧路径**：当前树 `reports/` 已脱敏，但旧提交对象中仍含原始本机路径（未重写历史）；二进制资产 `art/src/*.blend` 与 `assets/art/raw/*.fbx` 内部嵌有制作机路径（非文本门控范围，需重导出才能清除，本轮未动）。
- **旧提交哈希**：历史重写后旧哈希全部变化；README/docs/本报告已同步可映射的哈希，历史报告与旧日志中的旧哈希保留为 pre-rewrite 记录。
