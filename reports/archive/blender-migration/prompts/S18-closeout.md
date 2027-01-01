# S18 · 总收口（先读 `PIPELINE.md`）

## 目标

全部批次落地后的总验收：性能、审计总账、死代码清理、防回归护栏、文档与总览图。**不接新范围**。

## 前置

S04–S17 全部合并。开工 `git pull --rebase`，确认工作区干净。

## 要做的事

1. **性能复跑**（口径：`--p22-perf`，预热 60 帧，交替跑 3 次去漂移，取中位数）：
   - 记录：整帧 ms、draw call、三角面数、显存；
   - 与迁移前基线对比（迁移前数字从 git 历史里取同口径跑一次，不要凭记忆）；
   - 人群场景另跑 `--p22-crowdperf`（预热 180 帧，别把就绪过程当稳态）。
2. **审计总账**：`--audit` 全绿后，把本轮所有改过口径的 AUD 条目列成表（旧值→新值→原因），写进 `reports/archive/blender-migration/FINAL.md`。
3. **死代码清理**：删除 `BuildTree`、`BuildFlowerCardMesh`、`BuildGrassTuftMesh`、`UniformVariants` ribbon 路径等已无调用的方法；`grep -rn "GeometryKit.Box(" src` 的剩余项**只允许**出现在碰撞/调试工具里，逐条列出并说明。
4. **防回归护栏**：`art/tools/check_no_code_geom.py`——扫 `src/`，命中 `GeometryKit.Box(` 且不在白名单（`PropColliders.cs`、`P1aSelfTest.cs` 等）就非 0 退出；在 README 写明"提交前跑"。
5. **出图**：五机位（教室）+ 全校鸟瞰（俯视 45°）+ 校门/教学楼/宿舍/图书馆/食堂各一张，1920×1080，存 `reports/archive/blender-migration/final/`。
6. **文档**：README 的"建模政策"段更新为最终状态（资产数量、blend 数量、剩余代码几何清单）；`FINAL.md` 写清：做了什么、没做什么、还剩什么风险。

## 验收

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS / SPIKE_PASS
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
python art\tools\check_no_code_geom.py             # PASS（白名单外 0 命中）
```

## 交付

`reports/archive/blender-migration/FINAL.md`（含性能对比表、AUD 口径变更表、剩余代码几何清单、风险）、`final/` 出图、README 更新、护栏脚本。

## 禁止

- 借收口之名改玩法/改数值/加内容。
- 把性能回退归因于"引擎"而不给数据。
- 删掉仍在用的代码（删前 `grep` 调用点，写进报告）。
- 审计有红项还写"基本通过"。
