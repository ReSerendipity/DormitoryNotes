# HQ-06 前片修复收口（2026-12-06）

> 范围：只处理 v4 低模身体胸前重复背包；不改头、不重生成身体、不买动作/绑骨。  
> 结论：**零积分前片修复已落地，重复背包已移除；前片为拓扑修补，不是参考款前襟，领口/肩带边缘与方正背包仍未完成。**

## 1. 根因

- `ai_hero_v4_all.glb` 的 `hero_body` 在胸前也生成了一整个背包，与背侧包体是两份独立几何；不是独立配件节点。
- 删掉前包会留下胸口大洞，洞后直接露出背侧包体；洞边界不是单环（最大环 126 边），`holes_fill` 只补出 1 个面。
- 因此不能靠“删掉再补洞”得到干净外套前片；必须补一块可控的前片。

## 2. 已判弃路线

1. 直接删前包：胸口裸洞，看到背侧包内壳。
2. 背面外套镜像补片：中心仍有背包形洞。
3. 平板前襟：白板硬边。
4. 椭圆穹顶：护甲/蛋壳。
5. 包裹式前襟：围兜。
6. 前包压扁成衣襟：仍读成白色背包。
7. 取前包贴身体的背面当胸襟：轮廓仍是背包。
8. `chest-holefill`：边界不是单环，只补 1 面。

## 3. 已落地方案

### 3.1 删除重复前包

- 按连通块筛选：`max X < -0.10`、`min X <= -0.18`、`z 0.74..1.36`、`|y| <= 0.20`。
- 删除 **8,825 顶点 / 约 15,250 tris**；保留背侧包体与外套主体。

### 3.2 弧形前片

- 10 段高度 × 16 段宽度的单面弧面，前缘在 `x≈-0.146`，两侧收在 `x≈-0.08`，下摆 0.79、领口 1.30。
- 170 顶点 / 288 tris；UV 取身体图集白布料区 `(0.6806, 0.4008)`，避免取到背包贴图。
- 权重按 `Hips/Spine/Chest/UpperChest/Neck` 渐变，随躯干骨骼形变。
- 中央加 28 顶点窄拉链条（26 tris），UV 取图集深藏青区 `(0.3344, 0.1991)`；拉链宽 9 mm。

### 3.3 背侧旧包缩比

- 选择背侧连通块 3,856 顶点（`min X > 0.18`、`max X >= 0.24`、`z 0.80..1.34`、`|y| <= 0.28`）。
- 以 `(x=0.15, z=1.30)` 为 pivot：宽/厚 ×0.85、高 ×0.80。
- 包体从“圆鼓、下坠到腰下”收到肩胛—腰线之间；未出现外套撕裂（第一版 min X>0.18 测试结论）。

## 4. 规格复核

| 项 | 结果 |
|---|---|
| 文件 | `assets/art/models/avatar/ai_hero_v4_hq.glb`，5,261,028 B（2026-12-07 动画修复后；旧 4,917,608 B 为 REST 静止动作版） |
| 身体 | 92,450 tris |
| 头部 | 11,800 tris |
| Icosphere | 80 tris（无材质，未渲染） |
| 合计 | 104,330 tris（LOD0 ≤120,000） |
| 材质 | 2（`hero_body` / `hero_head`） |
| 骨骼 | 67 |
| 动画 | 7 clip：idle / walk / run / crouch_idle / look_back / sit / sit_bench；2026-12-07 已恢复为与原始 v4 逐帧一致的骨骼动画 |
| 贴图 | 无内嵌图片；运行期身体/头 basecolor |

## 5. 证据

| 图 | 说明 |
|---|---|
| `reports/archive/hero-quality/clean-full-body.png` | 修复前：胸前完整背包 |
| `reports/hero-full-body.png` | 修复后：胸前重复背包消失，拉链前片 |
| `reports/hero-closeup-front.png` | 1 m 正脸近景：前片/拉链/领口 |
| `reports/hero-closeup-three-quarter.png` | 三分之四近景 |
| `reports/hero-closeup-side.png` | 侧脸：领口与前片边缘 |
| `reports/hero-closeup-back.png` | 背面：肩带与包体 |
| `reports/hero-backpack-closeup.png` | 旧背包缩比后近景 |
| `reports/archive/hero-quality/shirt-component-red.png` | 前片连通块红色诊断：确认前片盖住胸口洞 |
| `reports/archive/hero-quality/pack-scale-test-back.png` | 背包缩比第一版：比例改善、包底灰块 |

## 6. 仍不足 / 风险

- 前片是**拓扑修补**：能消除“胸前完整背包”，但不是参考款的干净外套前襟；领口、V 形肩带边缘仍有锯齿，近景侧后仍有一块深色阴影/侧片，需走/跑/蹲确认是否穿模或破洞。
- 背侧仍是**缩比旧软包**，不是工单要求的方正 8 件套硬壳；包底仍有轻微残留/灰块风险。
- 鞋壳、藏青立领未做；头发仍未做发片（HQ-05）。
- 身体仍只接 basecolor，不接 normal/roughness/AO；头部仍是贴图眼，不能真实眨眼/注视。
- 前片/拉链权重为近似渐变，未做 5 姿态穿模验收；极端姿势可能穿插。
- 未触发 HQ-12 付费闸门；Cowork 积分仍为 0。

## 7. 门禁

- `dotnet build`：0 错误（38 警告，均为既有 addon/站点告警）。
- `dotnet test`：605/605 通过。
- headless 3000 帧：`SPIKE_PASS built=1699 waypoints=5 walked=101.3m time=15.6s on_floor=True`。
- 近景取证：6 张 1564×1021 图全部输出；`closeup-run.log` 无着色器/材质错误。
- P1A 本轮未重跑；`--p22-stride` / `--p22-perf` 未跑。

## 8. 复现

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --python art\tools\build_hero_v4_hq_frontfix.py
```

脚本输入 `ai_hero_v4_all.glb`，输出覆盖 `ai_hero_v4_hq.glb`；干净基线保留在 `ai_hero_v4_hq_clean.glb`，修复版备份在 `ai_hero_v4_hq_frontfix.glb`。
