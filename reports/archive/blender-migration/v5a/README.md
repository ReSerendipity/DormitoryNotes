# V5a 英雄资产侦察 · 证据目录

> 批次：V5a（只读侦察 + 提案）｜日期：2026-12-26｜仓库 `C:/Users/<user>/repo/DormitoryNotes`｜分支 `main`
> 开工基线 HEAD `a10c541285b3492c0f59cdaa9e6aa8414bb607fd`（`a10c541`），开工 `git status --porcelain` = 0 行（干净）。
> 本目录只放 V5a 证据，不含任何产品代码 / 资产 / 审计 / 测试改动。

## 证据文件

| 文件 | 内容 | 生成方式 |
|---|---|---|
| `glb-inventory.log` | 33 个相关 GLB 的逐 mesh tris / 材质 / local·world AABB / COLOR_0 / UV / images 计数 | 一次性只读解析脚本（ASCII，跑完已删） |
| `audit-locks.log` | 与英雄资产相关的 AUD-2xx/4xx/5xx/6xx/7xx/8xx 判据原文片段 | 对 `devtools/Audit/SceneWiringAudit.cs` 只读提取（脚本跑完已删） |

## 只读口径

- 未改任何产品代码 / 资产 / 审计断言 / 测试 / 既有报告；未新建临时 devtools 脚本（因此 `devtools/DevToolsEntry.cs` 未触碰，`git diff` 0 行）。
- 未重拍截图；视觉证据全部引用既有归档图（`final-tour/`、`v4d/after/`、`v2b/after/`、`v2c/after/`、`v1c/after/`、`b4d/after/`、`b5abc/after/`）。
- 未执行 `--audit` / 性能测试（本批不改产品，无回归可测）；性能数字引用 V4d 收口实测。
