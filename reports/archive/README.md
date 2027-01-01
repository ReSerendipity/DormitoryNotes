# reports/archive/ 历史归档（2027-01-01）

> 本目录存放 2026-11～12 的**历史报告与对应取证**，仅作考据与证据存档，不作为当前布局、画风、玩法或验收依据。
> 当前权威口径见 [docs/index.md](../../docs/index.md)，全仓目录与归档分层见 [ARCHIVE-MAP.md](../../ARCHIVE-MAP.md)，reports/ 分层见 [../README.md](../README.md)。

## 目录结构

| 子目录 | 内容 | 规模 |
|---|---|---|
| `blender-migration/` | Blender 资产迁移全过程：`PIPELINE.md`、`FINAL.md`、B0–B6 代码几何真模化、S00–S44 派工与报告、V1–V8 视觉批次及取证 | 128 篇 md + 取证（约 1.9 GB） |
| `hero-quality/` | 主角 HQ 资产审计、PBR 接回、姿态动画、画质档位及取证 | 6 篇 md + 取证（约 95 MB） |
| `legacy/` | 原 `reports/` 顶层历史单篇报告（P0–P22、WO、M7、玩法剧情、质检、决策、交接等） | 83 篇 md |

## 仍留在 `reports/` 原位的内容

- 当前重排权威：`old-campus-relayout-plan-2026-12-30.md`、`relayout-coordinates-freeze-2026-12-30.md`、`relayout-baseline-2026-12-30.md`、`relayout-prompts/`、`relayout-stages/`
- 当前参考：`boot-splash-cover-impl-2026-12-31.md`、`shangyou-north-campus-research-2026-12-31.md` 等
- `reports/README.md` 与阶段取证图（`relayout-P*.png` 等）、本地忽略的 `_*.log` / `_*.py` / `_msg_*.md` 等一次性中间件

## 引用口径

- 旧路径 `reports/blender-migration/...`、`reports/hero-quality/...`、`reports/<历史报告>.md` 已失效；统一在 `reports/` 后加 `archive/`（顶层历史报告为 `archive/legacy/`）。
- 本轮已同步重写：全仓 Markdown 相对链接（含图片）、`.gitignore` 路径规则、`art/tools/` 输出路径、`devtools/P1SiteShot.cs` 取证输出路径，以及源码/CI 配置中的报告路径注释。
- 历史报告正文中的结论与证据未改写；被 2026-12-30 布局或 2027-01-01 画风取代的文档，以文首「已作废/已被取代」横幅及 [docs/index.md](../../docs/index.md) 权威顺序为准。

## 维护约定

1. 新报告按当前档位落位，**不写入本归档目录**；历史证据不删除。
2. 若结论被推翻，在原文顶部加作废横幅并指向现行权威文件，不回写旧日期内容。
3. 若需再次调整归档路径，必须同步校验相对链接、`.gitignore`、`art/tools/`、`devtools/` 与 `tools/check_local_paths.py`，保证零断链与门禁绿。
