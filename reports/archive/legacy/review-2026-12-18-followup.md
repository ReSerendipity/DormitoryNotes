# 2026-12-18 审查整改收口报告

依据：2026-12-18 仓库审查建议，按既定拍板逐项执行。2026-12-19 追加决策并已落地：

1. 历史体积/LFS：先配置 LFS 规则与迁移脚本；随后按追加指示在本地执行 LFS 历史迁移（重写 `main`、未 push，远端仍是旧历史）；
2. `reports/`：仅脱敏当前树 266 个已跟踪历史文件的本机路径，不改写历史；
3. 历史 DCO：本地补签重写全部历史，使当前 `main` 全部提交带 `Signed-off-by`（不改写远端、不 push）。

相关提交（LFS 历史迁移重写后的当前短哈希；均为 `git commit -s`，身份 `Doro <259081123+ReSerendipity@users.noreply.github.com>`）：

- `9b168a7` feat(world): P0-18 场景/道具资产化（13 件 GLB + P018AssetKit）
- `1c7e331` fix(save): 读档锁 + .bak 自动恢复加固
- `76c4aff` fix(ui): 全屏切换回调去掉 async void
- `7611048` refactor(devtools): 自检/截图/审计工具拆出独立 DevTools 程序集
- `8d11f01` chore(ci): DCO 门控 + 发布边界门禁 + addon 一致性测试 + 脚本路径卫生
- `d50b4ca` docs: 同步 2026-12-18 审查读数与 DevTools 拆分口径
- `aeea222` fix(appearance): 外观审查整改全量落地（角色/建筑/物品）
- `b25291b` docs: 补 2026-12-18 审查收口报告并校准 12-19 计数
- `cbc07cc` docs(report): 补 gdUnit4Net 集成轨复验读数（4/4）
- `d4c77e4` chore(privacy): 脱敏当前树 reports 历史证据中的本机路径
- `516b139` chore: 接入 Git LFS 规则、迁移预案与本机路径门控

2026-12-19 另有并行完成的外观审查批次（`aeea222`），本轮复验在包含该提交的树上进行。LFS 迁移前最后一个提交 `1ac331b` 迁移后为 `d205ff5`；执行 LFS 重写后，重写范围内的全部 617 个提交短哈希再次更新，上列为当前值。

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
11. **文档与注释同步**：README 当前读数、ARCHITECTURE §2 目录计数与 §8 发布边界、TimeManager 起始时间（05:30=330）、GameConstants 月钱口径、HudCanvasBuilder 8 天旧口径等已更新；`art/tools/check_no_code_geom.py` 白名单路径改到 `devtools/`；DCO 重写与 LFS 历史迁移后，README/ARCHITECTURE/docs/本报告中可映射的旧提交短哈希均已同步为当前哈希。
12. **`async void`**：`SettingsPanel` 全屏切换、`QaFullJourney` 入口改 `async Task` 包装并加异常保护/节点失效判断；剩余匹配仅为注释与第三方 addon 源码。
13. **Git LFS 规则与本地历史迁移（2026-12-19：先只加配置/脚本，随后按追加指示执行本地迁移）**：`.gitattributes` 将 `png/jpg/jpeg/glb/fbx/blend/wav/ogg/mp3/ttf/otf` 配为 `filter=lfs`；新增 `tools/migrate_to_lfs.ps1`（默认 dry-run；`-Analyze` 调 `python -m git_filter_repo --analyze`；`-Execute` 先 `git bundle create` 完整备份，再 `git lfs migrate import --include-ref=refs/heads/main`、`git lfs checkout` 还原工作树、`reflog expire + gc`，不 push；`-StripBigBlobsMB N` 可选先经 `git filter-repo` 删除历史大对象）。已执行 `powershell -File tools/migrate_to_lfs.ps1 -Execute`：重写 `main` 全部 617 个提交，1302 个资产文件（png 1000 / glb 202 / jpg 34 / fbx 33 / blend 33）转为 LFS 指针，实体存入 `.git/lfs/objects`（约 1.9 GiB）；`git lfs fsck` OK，工作树经 `git lfs checkout` 还原（1302/1302，约 1.9 GB），`git status` 干净；全部提交保留 `Signed-off-by`，作者/提交者/时间/标题不变（tree 因指针化按预期改变）。踩坑与修正：`git lfs migrate import` 会把所有指向被迁移提交的本地 ref 一并改写，旧版脚本预先创建的 `backup/pre-lfs-20261219-201821` 也被移到迁移后历史、不能作为备份，已删除；脚本改为迁移前生成 `.git/pre-lfs-backup-<时间戳>.bundle` 完整备份，并在迁移后自动 `git lfs checkout`。本地旧历史备份仍为 `backup/pre-dco-20261219`（`93ed155`，补签重写前旧 hash/非 LFS 历史）；远端 `origin/main` 仍指向 `9204c70` 旧历史。

## 最终复跑读数（2026-12-19，含 `aeea222` 外观批次及后续路径/LFS/DCO 收口；LFS 迁移并 `git lfs checkout` 后复跑）

- Rebuild：`dotnet build DormitoryNotesGodot.csproj -t:Rebuild` → 0 错误 / 30 条警告（全部在 `addons/dialogue_manager`；`src/` 与 `devtools/` 均 0 条）。
- xUnit：`dotnet test tests/DormitoryNotesGodot.Tests.csproj` → 772/772 通过（含 addon 双副本哈希一致性与 `.bak` 恢复测试）。
- 代码几何：`CHECK_NO_CODE_GEOM_PASS files=2 hits=44 baseline=44`。
- 本地路径门控：`CHECK_LOCAL_PATHS_PASS files=2643`（当前树已跟踪文本无本机用户目录路径；`<user>` 占位符放行）。
- Godot import：`--headless --path . --import` 退出码 0。
- headless 自检：`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4`；`P1A_PASS checks=1331`。
- 场景审计：`SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48`（na=1 为已判永久 NA 的 AUD-582）。
- gdUnit4Net 集成轨（2026-12-19 补跑）：`dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj` → 4/4 通过（1 纯逻辑 + 3 Godot 运行时冒烟）。
- DCO：当前 `main` 全部 618 个提交逐条校验均含 `Signed-off-by`（DCO 重写前旧历史仅 193/612 已签；DCO 补签后 617 个提交全部带签，LFS 历史迁移保留全部签核，加上本次文档收口提交共 618/618；`backup/pre-dco-20261219` 保留重写前引用）。

红线复核：未改碰撞三角面（碰撞仍为代码盒/胶囊）；未动教室家具与灯位；未恢复 1.25× 缩放；P1A/audit 射线断言未放宽（P1a 仅随 NPC 身高修复收紧胶囊断言，audit 新增 AUD-261）；未 push。

## 剩余事项 / 后续可选

- **远端同步未做（需人工 force push）**：【已于 2026-12-27 完成，见文末更新】`main` 已本地完成 DCO 补签 + LFS 重写；`origin/main` 仍是旧历史 `9204c70`，本地 1302 个 LFS 对象尚未上传。未来同步需 `git push --force-with-lease origin main`（随推上传 LFS 对象，或先 `git lfs push --all origin main`），并确认所有协作者重新克隆。备份分支 `backup/pre-dco-20261219` 可在验收后删除。
- **LFS 本地体积与备份**：`.git` 约 3.5 GiB（含 `.git/lfs/objects` 约 1.9 GiB，以及 `backup/pre-dco-20261219` 保留的旧历史对象）；删除旧历史备份并 `git gc --prune=now` 后可收缩。`art/src/*.blend` 与 `assets/art/raw/*.fbx` 内部的制作机绝对路径原定需重导出才能清除（非文本门控范围），**已于 2026-12-27 就地清理完成**（见文末更新）。
- **历史中的旧路径**：当前树 `reports/` 已脱敏，但 `backup/pre-dco-20261219` 旧历史对象中仍含原始本机路径（LFS 迁移不改写内容历史）。
- **旧提交哈希**：DCO 与 LFS 两次历史重写后旧哈希均不再可解析；README/ARCHITECTURE/docs/本报告已同步为当前哈希，历史报告与旧日志中的旧哈希保留为 pre-rewrite 记录。

> **2026-12-27 更新**：远端同步已完成（首次推送后 `main == origin/main == ca50ec1`；推送 1395 个 LFS 对象 / 2.2 GB；`verify` job 补 `lfs: true`、11 条 V 系列漏签提交补签重写、`check_dco.py` 对 force-push 旧 tip 不可达做回退，最新 CI run 双绿，2 条失效失败 run 已删除）；本地备份分支 `backup/pre-dco-20261219` / `backup/pre-dco-20261227` 已删除并 `git gc --prune=now`（pack 1.55→1.52 GiB；剩余体积来自合并进来的远端无 LFS 旧线与 2.0 GB LFS 对象）。原保留项 `art/src/*.blend` 与 `assets/art/raw/*.fbx` 内嵌制作机路径未清（需重导出）——**已于 2026-12-27 清理完毕**（见下条专项更新）。

> **2026-12-27 内嵌路径清理专项**：扫描命中 6 个二进制（`art/src/{cant,cls,dorm,gate,lib}/*.blend` 5 个 zstd 压缩 blend + `assets/art/raw/ai_hero_v4_headed_rigged.fbx`）。.blend 经 Blender 5.3 无头解压后，把内嵌的 3 条贴图绝对路径改为仓内相对路径（NUL 填充保持字段长度），文件浏览器目录串改为相对占位，再重压缩保存；.fbx 的 18 处 `FileName`/`Filename`/`Url` 绝对路径按原长度前缀就地改为相对 `.fbm` 路径（字节数不变）。判据：6 个文件压缩态与解压态、ASCII 与 UTF-16 扫描 `HONOR` / `/Users/` 均 **0 命中**；5 个 kit 从清理前后 blend 导出的 GLB+colliders 共 134 个文件逐字节一致；FBX 经 Blender 导入的对象/mesh/骨骼/顶点/三角面读数清理前后一致。`tools/check_local_paths.py` 保持 PASS。
