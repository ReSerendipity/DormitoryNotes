# 2026-12-18 审查整改收口报告

依据：2026-12-18 仓库审查建议。所有决策项按既定拍板执行，未改写历史、未接 LFS、未 push。
相关提交（均为 `git commit -s`，身份 `Doro <259081123+ReSerendipity@users.noreply.github.com>`）：

- `f520300` feat(world): P0-18 场景/道具资产化（13 件 GLB + P018AssetKit）
- `6ed9a22` fix(save): 读档锁 + .bak 自动恢复加固
- `1ccdc3c` fix(ui): 全屏切换回调去掉 async void
- `bc59edd` refactor(devtools): 自检/截图/审计工具拆出独立 DevTools 程序集
- `ec5490f` chore(ci): DCO 门控 + 发布边界门禁 + addon 一致性测试 + 脚本路径卫生
- `9204c70` docs: 同步 2026-12-18 审查读数与 DevTools 拆分口径

2026-12-19 另有并行完成的外观审查批次 `9d9d7a3 fix(appearance): 外观审查整改全量落地（角色/建筑/物品）`，本轮复验在包含该提交的 HEAD 上进行。

## 逐项结果

1. **读档自动存档损坏修复**：`SaveSystem` 增加 `_restoring` 锁，读档还原期间发布的时段事件不再写自动槽（`ShouldAutoSaveOnPeriodChange` 可单测）；主档损坏/缺失时从 `.bak` 自动恢复，坏主档另存 `.corrupt-<时间戳>`，写回失败如实提示且不覆盖好备份。xUnit +2，P1a 增读档恢复流程自检。
2. **85 处新增代码盒资产化（P0-18/T7）**：新增 Blender 脚本 `art/tools/build_p0_18_assets.py`、3 个 `.blend` 源文件、13 件 GLB（含 4 件慰藉道具）；`src/World/P018AssetKit.cs` 按节点名装配并覆写共享材质，碰撞 `*_Body` / `StaticBox` 与标签灯光保持代码侧不变。代码几何基线保留 44 处 / 2 文件（`src/CampusSpike.cs` 43、`src/PlayerAvatar.cs` 1），未放宽门控。
3. **根 LICENSE**：新增专有许可（Copyright (c) 2026 ReSerendipity. All rights reserved.），文内列明第三方组件（dialogue_manager MIT、Kenney、Quaternius、CC0 贴图）仍按各自 `LICENSE-*.txt` 独立许可。
4. **DCO 门控**：`tools/check_dco.py` + `.github/workflows/ci.yml` 的 `dco` job，对 push/PR 新提交逐条校验 `Signed-off-by`，合并提交自动跳过，不回溯改写历史；本轮新提交全部带 sign-off。
5. **DevTools 拆独立工程**：74 个 QA/自检/截图/审计源文件及 `.uid` 迁至 `devtools/`，新增 `devtools/DormitoryNotesDevTools.csproj`；主 csproj 仅 Debug 构建自动带出，Release/导出不编译不复制（`export_presets.cfg` 三个预设均排除 `devtools/*`）。主程序集只留 `src/Core/DevToolLoader.cs` 反射入口；CI 与 `tools/verify.ps1` 增加 Release 发布边界门禁（Release 无 `DormitoryNotesDevTools.dll`、主 DLL 无工具类型）。
6. **CI 补齐**：`verify` job 包含 Rebuild（Debug 自动构建 DevTools）、xUnit、`python art/tools/check_no_code_geom.py`、Release 发布边界、`--headless --import`、`--audit`；修正过时注释（30 条 addon 警告口径）。不含 30000 帧走点全量自检（墙钟/时序原因维持本机链）。
7. **addon 双副本一致性**：新增 `tests/AddonParityTests.cs`，对 `addons/dialogue_manager` 与 `tests/Integration/addons/dialogue_manager` 逐文件 SHA-256 比对，当前 0 差异。
8. **硬编码本地路径清理**：`art/tools/*.py`、`tools/blender/*.py` 改 `Path(__file__).resolve().parents[2]` / `os.path` 相对定位，`tools/val04-soak.ps1` 改 `$PSScriptRoot`、`$env:ADB`、`$env:ANDROID_SERIAL`；README/docs 中本机路径改为仓内相对路径或环境变量说明。
9. **`reports/` 处理（既定决策）**：仓内被跟踪的 `reports/` 历史证据不清理、不改写历史；其中 266 个文件含本机用户名/绝对路径，属历史日志与交付留档，本轮逐条 sed/改写会破坏证据哈希，故原样保留。后续新增报告要求不再写本机绝对路径（本文件即按此口径）。
10. **`tools/verify.ps1`**：一键链路为 Rebuild（含 DevTools 产出检查）→ xUnit → 代码几何门控 → Release 发布边界 → `--import` → headless 自检 → 场景审计；`-SkipHeadless` 跳过 Godot 段。
11. **文档与注释同步**：README 当前读数、ARCHITECTURE §2 目录计数与 §8 发布边界、TimeManager 起始时间（05:30=330）、GameConstants 月钱口径、HudCanvasBuilder 8 天旧口径等已更新；`art/tools/check_no_code_geom.py` 白名单路径改到 `devtools/`。
12. **`async void`**：`SettingsPanel` 全屏切换、`QaFullJourney` 入口改 `async Task` 包装并加异常保护/节点失效判断；剩余匹配仅为注释与第三方 addon 源码。

## 最终复跑读数（2026-12-19，HEAD 含 `9d9d7a3`）

- Rebuild：`dotnet build DormitoryNotesGodot.csproj -t:Rebuild` → 0 错误 / 30 条警告（全部在 `addons/dialogue_manager`；`src/` 与 `devtools/` 均 0 条）。
- xUnit：`dotnet test tests/DormitoryNotesGodot.Tests.csproj` → 772/772 通过（含 addon 双副本哈希一致性与 `.bak` 恢复测试）。
- 代码几何：`CHECK_NO_CODE_GEOM_PASS files=2 hits=44 baseline=44`。
- Godot import：`--headless --path . --import` 退出码 0。
- headless 自检：`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4`；`P1A_PASS checks=1331`。
- 场景审计：`SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48`（na=1 为已判永久 NA 的 AUD-582）。
- gdUnit4Net 集成轨（2026-12-19 补跑）：`dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj` → 4/4 通过（1 纯逻辑 + 3 Godot 运行时冒烟）。

红线复核：未改碰撞三角面（碰撞仍为代码盒/胶囊）；未动教室家具与灯位；未恢复 1.25× 缩放；P1A/audit 射线断言未放宽（P1a 仅随 NPC 身高修复收紧胶囊断言，audit 新增 AUD-261）；未 push。

## 后续待办（本轮明确不做）

- **历史与仓库体积**：截至复验 HEAD 共 612 个提交（仅 193 个带 sign-off），`.git` 约 1597.6 MiB，工作区 `assets/` 约 1342.4 MiB；`reports/` 本地取证产物未入库部分约 8.5 GiB。建议另立决策后统一做 `git filter-repo`/BFG 清历史大文件 + LFS 迁移，并评估历史提交补签政策（只影响远端协作规范，不改写已发布历史）。
- 历史提交的 DCO 不追溯；新门禁只约束之后的 push/PR 提交。
