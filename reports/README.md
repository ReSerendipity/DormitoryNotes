# reports/ 报告目录说明（整理于 2027-01-01）

> 本目录顶层存放**当前校园重排执行材料**，2026-11～12 月的历史迁移/视觉/玩法报告已物理归档至 [`archive/`](archive/README.md)。**只有下列「当前有效」文件可作规范依据**，其余仅作考古与证据存档；历史报告里出现的旧布局（南门主轴、未名湖、停车场、旧尺寸）与旧「风格化低模」画风一律不再执行。完整权威顺序见 [`docs/index.md`](../docs/index.md)，全仓目录与归档分层见 [`ARCHIVE-MAP.md`](../ARCHIVE-MAP.md)。

## 当前有效（校园重排）

- `old-campus-relayout-plan-2026-12-30.md` — 校园重排唯一计划（v1.3；P2-4R 增补后实际 39 子阶段）
- `relayout-coordinates-freeze-2026-12-30.md` — 数值唯一真源（v1.1 口径，§9 裁决 U1–U7）
- `relayout-baseline-2026-12-30.md` — P0 基线实测
- `relayout-map-src-2026-12-30.png` / `relayout-coordinates-overlay-2026-12-30.png` — 北校区唯一蓝本图与叠图（图片，非 md）
- `relayout-prompts/00-index.md` — 39 子阶段总表、状态、派单/验收日志
- `relayout-prompts/ACCEPTANCE.md` — MainAgent 验收流程与硬红线
- `relayout-prompts/P*.md` — 各子阶段提示词（已完成阶段保留作历史原文；未完成阶段的「执行交接」为准）
- `relayout-stages/P*.md` — 各子阶段执行报告与 MainAgent 独立验收结论（当前最新：`P3-1.md`）

## 当前参考（画风/调研）

- `boot-splash-cover-impl-2026-12-31.md` — 启动画面/主菜单封面最终实现报告；当前画风基准的两张图（`assets/boot/splash_hero.png`、`assets/boot/menu_bg.png`）出自此处 §1.8；早期废弃路线仅过程记录
- `boot-splash-cover-review-2026-12-31.md` — 启动画面旧状态评估（历史过程）
- `shangyou-north-campus-research-2026-12-31.md` — 北校区素材/参考调研（只含北校区；其中旧建议以 `docs/north-campus-only.md` 与当前计划为准）
- `boot-splash-gui.png` 等截图 — 启动画面取证（图片）

## 历史存档（仅考据，不作当前依据）

- `archive/blender-migration/**`（含 `FINAL.md`、B0–B6、Sxx 报告与 prompt）— 资产迁移历史；布局/画风/坐标曾被 2026-12-30 重排与 2027-01-01 画风指令覆盖
- `archive/hero-quality/**` — 历史角色质量批次；`reports/char/` 为本地忽略的未归档角色取证目录
- `archive/legacy/p*.md`、`archive/legacy/M*.md`、`archive/legacy/wo*.md`、`archive/legacy/review-*.md`、`archive/legacy/acceptance-*.md`、`archive/legacy/TODO-*.md`、`archive/legacy/NEXT-SESSION-PROMPT-*.md` 等 — 2026-11～12 月历史工作记录（原 `reports/` 顶层 83 篇）
- 其中 `p11-art-direction-2026-11-21.md` 的「风格化低模（C 方案）」与 `p13-art-acceptance-2026-11-21.md` 的低模验收基线**已于 2027-01-01 作废**，画风一律以 `docs/art-style.md` 为准（启动画面/启动动画的电影感写实 3D 夜景校园）；2027-01-01 逻辑归档另为 `p10-lighting-test-plan-2026-11-21.md`、`p10-lighting-test-closeout-2026-11-21.md`、`p11-closeout-2026-11-21.md`、`p19-release-candidate-2026-11-22.md`（仅美术口径）、`visual-parity-taskbook-2026-11-30.md` 补标作废横幅，正文证据原样保留，明细见 [`ARCHIVE-MAP.md`](../ARCHIVE-MAP.md) §4
- `reports/relayout-P2-7-library*.png`、`relayout-P3-1-road*.png` 等阶段取证图仍为对应阶段有效证据

## 命名与维护约定

- 子阶段报告：`relayout-stages/<ID>.md`；截图：`relayout-<ID>-<name>.png`；提示词：`relayout-prompts/<ID>-<name>.md`（`<ID>` 含 `P2-4R` 等修订号）。
- 新报告勿覆盖旧阶段证据；历史报告不删除；若结论被推翻，在原文顶部加「已作废/已被取代，见 XXX」横幅。
- 仅当前有效文件进入 `docs/index.md` §3 与 `00-index.md` 的状态表；派单/验收日志统一记在 `relayout-prompts/00-index.md` 文末。
