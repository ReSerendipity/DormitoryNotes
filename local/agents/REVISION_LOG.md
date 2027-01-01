# REVISION LOG（治理修订记录）

<!-- governance:local-agents-revision-log v1 -->

本文件按 `.gitignore` 白名单入库（§13.1 / ADR-0019 四段式之「纯历史」）。
只记治理/口径级变更（规则、例外、目录结构、提交政策），不记功能开发——
功能历史看 `git log` 与 `reports/`。倒序追加，新条目写最上面。

## 2026-11-29

- **补建 `local/agents/` 双文档**：`GOTCHAS.md` 与 `REVISION_LOG.md` 自白名单建立以来
  从未创建（`.gitignore` 的 `!` 例外悬空），本次按 §13.1 四段式口径落地。
- **恢复 Cowork 指南与 v2 报告**（提交 `c033a18`，初版 `af0f737` 漏 DCO 后 amend 补签）：
  `c40d07d`（11-27）清理团结引擎资料时
  误删团结 Cowork 工具链文档；指南已按 11-29 仓库现状复核（中性改名表、加载顺序、
  Tripo H3.1 部件级路线、积分到期提醒），3 份报告随 `58c9c42` 惯例改名
  `reports/ai_avatar_v2_*_report.json`。
- **DCO 补签**：审查发现恢复提交初版漏 `-s`，未推送窗口内 amend 为 `c033a18`。
- **ARCHITECTURE.md 对齐建模政策**：补「视觉几何一律 Blender」一节，指向 README
  2026-11-28 硬约束与 `reports/archive/legacy/modeling-audit-2026-11-28.md`。
- **审查修正**：早前审查误判「取证口径不闭合」——实际 M7AU（11-25）已把
  `reports/**` 图像/日志整体 ignore、留档走 `git add -f`；本次未改 `.gitignore`。

## 2026-11-25

- **M7AU 仓库整理**：`reports/` 3.3GB 迭代截图整体入 `.gitignore`，确立
  「默认不入库、逐条 `-f` 留档」的取证口径；`builds/`、`assets/art/raw/` 加 `.gdignore`。

## 2026-11-27

- **`c40d07d` 误删事件**（教训已入 GOTCHAS §1）：以「旧品牌」名义删除的 4 个文件全部
  属于团结 Cowork 工具链而非团结引擎；同日 `58c9c42` 将 v2 资产中性改名
  `tuanjie_avatar_v2_* → ai_avatar_v2_*`，此后旧前缀只允许出现在历史叙述。

## 2026-11-28

- **建模政策生效**：README 增「建模政策（2026-11-28 起，硬约束）」——视觉几何一律
  Blender 建模入 `assets/art/models/<category>/`，源 `.blend` 入库 `art/src/`，
  C# 只保留碰撞/语义/锚点/合批/灯光；迁移执行见 `reports/archive/blender-migration/`
  （M7CG 会话进行中，截至 11-29 其产物尚未提交）。
