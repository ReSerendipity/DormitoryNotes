# 架构 — DormitoryNotes-Godot

> 治理定位：`delivery=service`、`lifecycle=active`（`governance/desired-state.json`）。
> 本文按 2026-11-03 的实际目录结构生成；数据流与边界须由维护者在实现变更时同步复核。

## 1. 定位

《住校手记》Godot 引擎迁移线。立项依据与长线计划见 Unity 仓 `docs/GodotMigration-Plan.md`（拍板结果 §8：P0 先行 / 全量后冻结 Unity 线 / 不要求旧档兼容 / 独立仓库）。

## 2. 组件与依赖方向

```text
应用层：src/ (238)
测试层：tests/ (46)
支撑层：.github/ (1)、docs/ (1)
根级层：根级文件 (6)
```

| 组件 | 目录 | 文件数 | 代表文件 |
|---|---|---|---|
| `src` | `src/` | 238 | `src/CampusSpike.cs`, `src/CampusSpike.cs.uid`, `src/Core/AcademicSystem.cs` |
| `tests` | `tests/` | 46 | `tests/AreaStackTests.cs`, `tests/AreaStackTests.cs.uid`, `tests/AudioRulesTests.cs` |
| 根级文件 | `/` | 6 | `.editorconfig`, `.gitignore`, `DormitoryNotesGodot.csproj` |
| `docs` | `docs/` | 1 | `docs/agent-contract.md` |

依赖方向：入口层（应用 / 页面）调用领域层（业务模块），领域层依赖基础设施层（脚本、配置、模型资产）；反向引用不允许。

## 3. 数据流

Godot 引擎加载场景与剧本资源 → 运行时按存档分支推进对话 → 写回本地存档。

## 4. 外部依赖

| 依赖 | 用途 | 不可用时 |
|---|---|---|
| Godot 引擎 | 运行本体 | 无法启动 |

## 5. 边界与非目标

- 不承担其他仓的职责；跨仓协作只走文档与接口约定。
- 运行时不把密钥写入仓库或日志。
- 不入库：密钥 / token / 口令 / 连接串、本机绝对路径、`local/` 与 `AGENTS.md`、构建产物。
- 治理正文只在 `ReSerendipity/.github/governance`，本仓不复制规则正文。

## 6. 变更影响面

| 改什么 | 必须同步 | 由谁校验 |
|---|---|---|
| 目录结构 / 入口 | 本文「组件与依赖方向」与「数据流」 | 维护者 |
| CI 与门禁 | 本仓 `README.md` 的测试命令；治理仓 §20 远端载体口径 | `audit-drift.py` |
| 依赖清单 | 锁文件与 `.github/dependabot.yml` 的生态段 | Dependabot / `lock-consistency` |
| README 展示图 | §8.1 真实性红线（图必须来自真实运行） | 治理仓 `readme-image-provenance` |
