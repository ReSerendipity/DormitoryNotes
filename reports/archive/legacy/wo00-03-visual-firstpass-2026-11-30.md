# WO-00～WO-03 首轮收口（2026-11-30）

> 触发：[视觉对标任务书](visual-parity-taskbook-2026-11-30.md) §11。
> 范围：只做零积分四件（基线探针 / 越肩相机 / 天空光照 / 后期链）；未动玩法、剧情、存档、碰撞语义；**未消耗 Cowork 积分**。

## 1. 本轮结论

| 项 | 结果 |
|---|---|
| WO-00 基线 | 新增 `--parity-shot` 10 机位探针，一次出图并打印 dc/prims；拼版 `parity-contact-sheet-2026-11-30.png` |
| WO-01 相机 | PC 默认越肩第三人称，V 键切第一人称；机位 1.72m/34° → **3.0m/40°**，头/肩/背包完整入画 |
| WO-02 天空/光照 | 黄昏云量/烟柱/暖填光第一轮；新增校门广场暖填光与角色轮廓光 |
| WO-03 后期 | 新增全屏 `PostGrade`（冷阴影/暖高光/暗角/颗粒/色差）+ 轻远景 DOF；HUD 不受影响 |
| 门禁 | build 0 错 / xUnit 605 / SPIKE 1936 / P1A 1094 / audit 211·48 组全绿 |

**一句话**：构图与氛围已能对照参考图，**资产层（建筑/地面/校门/人物）仍是下一阶段的主战场**，本轮没有假装它已经达到参考级。

## 2. 改动清单

| 文件 | 改动 |
|---|---|
| [src/FirstPersonController.cs](../../../src/FirstPersonController.cs) | PC 默认越肩；V 键切换；`SetThirdPerson` / `ResetFirstPersonCamera`；移动端路径不变 |
| [src/PlayerAvatar.cs](../../../src/PlayerAvatar.cs) | 越肩常量改 0.85 / 0.45 / 3.00 / 40° / 0.02；新增 `CharacterRim` 角色轮廓光（只照第 3 视觉层） |
| [src/CampusSpike.cs](../../../src/CampusSpike.cs) | 挂 `PostGradeOverlay`；相机 `CameraAttributesPractical` 远景 DOF；新增 `DuskPlazaFill` 广场暖填光 |
| [src/World/PostGradeOverlay.cs](../../../src/World/PostGradeOverlay.cs) | 新增：CanvasLayer 0 全屏后期层（HUD 在 1，不受影响） |
| [src/Shaders/PostGrade.gdshader](../../../src/Shaders/PostGrade.gdshader) | 新增：分级/暗角/颗粒/色差 |
| [src/Shaders/Sky.gdshader](../../../src/Shaders/Sky.gdshader) | 烟柱加宽/去块状；流星头抬高到楼顶上方并加光晕；云底提亮、边缘暖光收敛 |
| [src/World/DayNightLighting.cs](../../../src/World/DayNightLighting.cs) | 黄昏立面暖填光 0.95→1.45；广场暖填光 0.35；云量/风暴上限微调 |
| [devtools/ParityBaselineShot.cs](../../../devtools/ParityBaselineShot.cs) | 新增：10 机位基线探针（`--parity-shot`） |
| [reports/archive/legacy/visual-parity-taskbook-2026-11-30.md](visual-parity-taskbook-2026-11-30.md) | 7 项拍板落表；WO-00～03 标为开工 |

## 3. 取证

拼版：[parity-contact-sheet-2026-11-30.png](../../parity-contact-sheet-2026-11-30.png)

| 图 | 机位 | dc | prims | 备注 |
|---|---|---|---|---|
| `parity-gate-over-shoulder-dusk.png` | 校门越肩 17:50 | 1924 | 1,661,227 | 参考同构；角色约 2/3 屏高 |
| `parity-gate-front-0900.png` | 校门正视 09:00 | 2222 | 2,163,424 | 右柱「第一中学」可读 |
| `parity-main-road-dusk.png` | 主干道 17:50 | 2206 | 2,196,138 | 广场填光后前景可读 |
| `parity-teach-facade-0900.png` | 教学楼南立面 09:00 | 1941 | 1,721,840 | 与 S11 基线一致 |
| `parity-classroom-0914.png` | 教室后排 09:14 | 1325 | 1,513,368 | 室内未退步 |
| `parity-dorm-203-0900.png` | 宿舍 203 09:00 | 1065 | 1,792,589 | 室内未退步 |
| `parity-canteen-window-1200.png` | 食堂窗口 12:00 | **2689** | 2,414,477 | **超 2500 dc 预算**，待合批 |
| `parity-playground-1730.png` | 操场 17:30 | 1697 | 2,017,443 | — |
| `parity-lake-1730.png` | 湖面 17:30 | 756 | 1,805,440 | — |
| `parity-night-gate-2100.png` | 夜景校门 21:00 | 2222 | 2,163,424 | 门灯/窗光可读 |

## 4. 门禁

| 门 | 结果 |
|---|---|
| `dotnet build DormitoryNotesGodot.csproj` | **0 error / 36 警告**（与基线同） |
| `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **605 通过 / 0 失败** |
| `godot --headless --quit-after 30000` | **SPIKE_PASS built=1936**（基线 1935，**+1 = DuskPlazaFill 一盏灯**）/ DORM2F 4/4 / **P1A_PASS checks=1094** |
| `godot --headless -- --audit` | **SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48** |

## 5. 观感评估（对照参考图）

**改善**
- 越肩构图成立：角色头/肩/背包完整，门柱在右、教学楼在中，和参考同构。
- 黄昏有暖橙破口与压城暗云；校门广场不再全黑；角色背部有暖轮廓光。
- 后期有暗角/颗粒/色差，画面不再像"引擎默认渲染"。

**仍差（按差距排序）**
1. **建筑/地面/校门材质**：窗阵、墙面、广场铺装仍是低模+程序化噪声；参考的石材/混凝土/湿反光没有。→ WO-04/05/06。
2. **人物**：角色写实度、衣褶、发束、背包结构不足；只有一个 walk clip。→ WO-08/09。
3. **天空**：烟柱仍读成"一串深色烟团"，云层细节低；流星头已到楼顶上方，但还不够连续。→ 继续调 shader 或改 ribbon/粒子。
4. **HUD**：PC 仍显示移动端动作圆钮（T44 未做）；参考是右下三键。→ P7。
5. **食堂 dc 2689** 超预算；需要在 WO-06/合批批处理。
6. **校门横匾**仍有一面写「实验中学」；参考同侧竖碑是「第一中学」。→ WO-04 一并收口。

## 6. 下一步

1. **WO-04 校门 v3**：石材 PBR、刻字加深、横匾/校名牌统一「第一中学」、铁门加粗。
2. **WO-05 教学楼窗模块 v3**：洞口进深/窗台/滴水/内扇；替换 84 樘。
3. **WO-06 广场地面 kit**：铺装分格/路缘/排水沟/井盖/湿痕/落叶；顺手把食堂 dc 压回 2500 以内。
4. **WO-07 树 kit v2**：3–4 树种 + LOD + 落叶/草簇。
5. **WO-08 主角 v3**：先开 `https://codely.tuanjie.cn/dashboard/usage` 核对余额与到期日，再按 435 + 300 积分切日执行。
6. **快速调参（零积分）**：`CamDist` 3.0→2.8 让角色再大一点；烟柱再做一轮"去块状"；HUD 动作钮按 T44 隐藏。

## 7. 结论

WO-00～WO-03 首轮达到「可对照、可迭代」：基线、相机、光照、后期四条腿已经立起来；
但**没有达到参考图**，剩余差距主要在资产与人物，按 WO-04～WO-10 继续。
