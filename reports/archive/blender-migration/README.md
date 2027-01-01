# Blender 迁移 · 会话拆分与派工包

> 依据：[建模资产审查](../legacy/modeling-audit-2026-11-28.md)（436 处代码调用点 / 1979 mesh）、[管线规范](PIPELINE.md)。
> 用法：新开一个对话，把 `prompts/` 里对应那份 md 全文贴给 Agent，并附一句"先读 `reports/archive/blender-migration/PIPELINE.md`"。每份提示词自带范围、规格、验收与禁止项，不依赖本对话上下文。

## 1. 工作量结论

**主线 19 个会话**（S00–S18，每个会话 = 一个新对话 = 一个独立 Agent 任务），按经验留 **4 个返工会话**余量，合计 **约 23 个对话**。
主线工时约 **49 小时**（逐会话估算见下表），含返工 **57–62 小时**。返工主要来自两处：Blender 导出到 Godot 的材质/pivot 偏差（S00 之后基本收敛），以及资产化后审计计数与合批口径的重对。

## 2. 会话清单

| # | 会话 | 产出 | 依赖 | 估时 |
|---|---|---|---|---|
| S00 | 管线奠基 | `art/tools/{export_kit,check_glb}.py`、`PropColliders.cs`、样板件跑通 | — | 2h |
| S01 | 教室·桌椅 | 学生桌×2 变体、学生椅、教师桌/椅 | S00 | 2.5h |
| S02 | 教室·讲台/黑板/柜 | 讲台、黑板+粉笔槽、书包柜/教师柜/清扫柜 | S00 | 2h |
| S03 | 教室·门/窗/吊灯 | 门扇+门套、窗（框/扇/玻璃分材质）、吊灯 | S00 | 2.5h |
| S04 | 教室·集成与门禁 | 替换教室全部盒体、碰撞转 `PropColliders`、五机位重渲 | S01–S03 | 2h |
| S05 | 宿舍203·家具 A | 床、书桌、椅、床头柜 | S00 | 2.5h |
| S06 | 宿舍203·家具 B + 集成 | 衣柜、书架、杂物、房门；整间替换 | S05 | 2.5h |
| S07 | 水房 + 门厅走廊小件 + 集成 | 水池/龙头/管、公告栏、信箱、消防栓 | S00 | 2.5h |
| S08 | 学生校服（废 ribbon） | 夏/秋/体育 3 套，贴壳蒙皮，替换 `UniformVariants` | S00 | 3.5h |
| S09 | 教学楼外壳 A | 外墙、楼板、屋面、雨篷（局部 x −26…−2 / z −66…−54 / y 0…16.2） | S00 | 3h |
| S10 | 教学楼外壳 B + 集成 | 内隔墙、楼梯、门厅；视觉换 GLB，碰撞留代码 | S09 | 3h |
| S11 | 立面窗阵 + 装饰 | 窗模块（替 MultiMesh 109/666/111）、压梁/腰线/壁柱/钟/设备 | S10 | 3h |
| S12 | 图书馆 + 集成 | 书架/台/窗/门 | S00 | 3h |
| S13 | 食堂 + 门卫 + 校门剩余 + 集成 | 三处单体与小件 | S00 | 3h |
| S14 | 植被 | 3 种校园树 + 花/草卡片，替 FBX 与 `ArrayMesh` 卡片 | S00 | 2.5h |
| S15 | 场地地面/道路/广场/湿地 | 地面、路、广场、湿地前庭 | S00 | 2.5h |
| S16 | 围墙/操场/停车场 | 围墙段、操场、停车场 | S15 | 2.5h |
| S17 | 湖/市政 | 湖岸、路灯、电线杆、标线 | S15 | 2.5h |
| S18 | 总收口 | 性能复跑、审计总账、README、鸟瞰/五机位总图 | S04–S17 | 2h |

## 3. 依赖与并行

```
S00 ──┬─ S01 ─ S02 ─ S03 ─ S04
      ├─ S05 ─ S06
      ├─ S07
      ├─ S08
      ├─ S09 ─ S10 ─ S11
      ├─ S12
      ├─ S13
      ├─ S14
      └─ S15 ─┬─ S16
              └─ S17
S04…S17 ───────────────── S18
```

- **可并行**：S01/S02/S03、S05/S07/S08、S09/S12/S13/S14/S15 都只新增 `art/`+`assets/` 文件，最多同时开 3 个分支。
- **必须串行**：一切改 C# 与审计的集成会话（S04、S06、S07、S10、S11、S12、S13、S15、S16、S17、S18）。同一 kit 的 `.blend` 也不许两人同时改（S05→S06、S09→S10）。
- 每个集成会话开工先 `git pull --rebase`，跑一遍门禁确认基线未被别人改动，再动手。

## 4. 建议节奏

1. 先跑 **S00 → S01 → S02 → S03 → S04**，把教室闭环做完，拿到"代码盒 vs Blender 资产"的同机位对比图——这是一次性说服力最强的验收，也顺带把管线所有坑踩完。
2. 教室通过后，**S05/S06 + S07 + S08** 收室内线，**S09–S11** 收建筑线，两条线可交替派。
3. 场地线（S15–S17）最后铺，因为改动面最大、审计计数最碎。
4. S18 只做收口，不接新范围。

## 5. 派工模板

```
【任务】按 reports/archive/blender-migration/prompts/S0X-xxx.md 执行。
【前置】先读 reports/archive/blender-migration/PIPELINE.md 与 reports/archive/legacy/modeling-audit-2026-11-28.md。
【要求】只做该提示词范围内的事；门禁全绿再报完成；计数变了按实测改判据并说明。
```

## 6. 提示词文件

- [S00 管线奠基](prompts/S00-pipeline.md)
- [S01 教室·桌椅](prompts/S01-classroom-desks.md)
- [S02 教室·讲台黑板柜](prompts/S02-classroom-podium-board.md)
- [S03 教室·门窗吊灯](prompts/S03-classroom-door-window-lamp.md)
- [S04 教室·集成与门禁](prompts/S04-classroom-integration.md)
- [S05 宿舍203·家具 A](prompts/S05-dorm203-a.md)
- [S06 宿舍203·家具 B + 集成](prompts/S06-dorm203-b.md)
- [S07 水房 + 门厅走廊 + 集成](prompts/S07-waterroom-hall.md)
- [S08 学生校服](prompts/S08-student-uniform.md)
- [S09 教学楼外壳 A](prompts/S09-teach-shell-a.md)
- [S10 教学楼外壳 B + 集成](prompts/S10-teach-shell-b.md)
- [S11 立面窗阵 + 装饰](prompts/S11-facade-windows-trim.md)
- [S12 图书馆 + 集成](prompts/S12-library.md)
- [S13 食堂 + 门卫 + 校门剩余](prompts/S13-canteen-gatehouse-gate.md)
- [S14 植被](prompts/S14-vegetation.md)
- [S15 场地地面/道路/广场](prompts/S15-ground-road.md)
- [S16 围墙/操场/停车场](prompts/S16-walls-playground-parking.md)
- [S17 湖/市政](prompts/S17-lake-utilities.md)
- [S18 总收口](prompts/S18-closeout.md)
