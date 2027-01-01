# WO-05 首轮收口：教学楼窗模块 v3 + 立面过曝修复（2026-11-30）

> 触发：[视觉对标任务书](visual-parity-taskbook-2026-11-30.md) §11。
> 范围：84 樘窗的窗内腔/窗套/材质与外墙分缝；未改窗洞尺寸、碰撞、玩法；**0 Cowork 积分**。

## 1. 本轮结论

| 项 | 结果 |
|---|---|
| 窗内腔 | 新增 `teach_window_backdrop`（1.80×1.48，玻璃后 8cm）：82 樘加深色内腔，课室两樘保留通透 |
| 窗套 | 新增 `teach_window_surround`（216 面，8cm 宽、4cm 出挑）：84 樘全部实例化，窗洞有真实进深 |
| 材质 | 窗框改冷白 0.78；窗套改石灰 0.66；中央塔身浅石 0.885→0.80 |
| 外墙 | `BuildingWall` 增加 3m 预制板分缝 + 分板色差；灰泥细节 0.10→0.16 |
| 门禁 | build 0 错 / xUnit 605 / SPIKE 1936 / P1A 1094 / audit 211·48 组全绿 |

**一句话**：84 樘窗从「一排白块」变成「深色玻璃 + 白框 + 石灰套」；
课室 G4「窗外看内」仍成立（两樘未加背板）。

## 2. 改动清单

| 文件 | 改动 |
|---|---|
| [art/tools/build_teach.py](../../../art/tools/build_teach.py) | 新增 `teach_dark` / `teach_surround` 材质；新增 `build_window_backdrop`（54 面）与 `build_window_surround`（216 面）；collection 19→20 |
| [art/tools/export_teach.py](../../../art/tools/export_teach.py) | KIT 追加两件 |
| `assets/art/models/teach/teach_window_backdrop.glb` | **11,276 B / 54 面**；纯色深腔 |
| `assets/art/models/teach/teach_window_surround.glb` | **30,120 B / 216 面**；纯色构件（原图集版 1.83MB，已去掉无用的 1.8MB 贴图） |
| [src/CampusSpike.cs](../../../src/CampusSpike.cs) | 背板批次 82（排除课室两樘）、窗套批次 84；窗框/窗套/塔身材质调整 |
| [src/Shaders/BuildingWall.gdshader](../../../src/Shaders/BuildingWall.gdshader) | 3m 预制板分缝 + 分板色差；只对教学楼/侧翼开启（食堂/宿舍默认关闭） |
| [src/GeometryKit.cs](../../../src/GeometryKit.cs) | `BuildingWall` 增加 `panelScale/panelStrength` 可选参数；灰泥细节 0.16 |

## 3. 取证

| 图 | 机位 | 观察 |
|---|---|---|
| [parity-teach-facade-0900.png](../../parity-teach-facade-0900.png) | 教学楼南立面 09:00 | 深色玻璃 + 白框 + 窗套；墙面 3m 分板可见 |
| [parity-gate-over-shoulder-dusk.png](../../parity-gate-over-shoulder-dusk.png) | 参考同构越肩 17:50 | 黄昏窗变深，不再是一排白块 |
| [p1g-g4-window-1200.png](../../p1g-g4-window-1200.png) | 课室南窗外看内 12:00 | 两樘课室窗仍能看到黑板/桌椅；其余窗为深色玻璃 |
| [parity-contact-sheet-2026-11-30.png](../../parity-contact-sheet-2026-11-30.png) | 10 机位拼版 | 全校基线同步刷新 |

dc：越肩 1924→**1930**（+6：背板/窗套批次与材质拆分），食堂 2695 仍超 2500。

## 4. 门禁

| 门 | 结果 |
|---|---|
| `dotnet build` | **0 error**（36 警告基线不变） |
| `dotnet test` | **605 通过 / 0 失败** |
| `--headless --quit-after 30000` | **SPIKE_PASS built=1936** / DORM2F 4/4 / **P1A_PASS 1094** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48** |

## 5. 观感评估

**改善**
- 窗玻璃由「半透白块」变成深蓝灰玻璃，黄昏/白天都能读出窗洞。
- 窗套外挑 4cm + 白框，近景有真实洞口进深与层次；G4 课室窗仍通透。
- 外墙有 3m 预制板分缝与分板色差，不再是整面平涂。

**仍差**
1. **中央钟塔仍是浅色平板**：缺砖/石基座、钟面边框与深窗洞；下一步做塔身分层。
2. **窗台阴影弱**：09:00 顶光下窗套投影浅；黄昏更依赖填光，需要加暗缝/滴水线。
3. **墙色偏冷**：参考是暖灰混凝土；当前 8f9698 在 AgX 下偏蓝。
4. **食堂 dc 2695** 仍超预算。
5. **AC 外机/管线**：有资产但密度与位置仍像贴片。

## 6. 下一步

1. **WO-07 树 kit v2**：3–4 树种 + LOD + 落叶/草簇，改善前庭/主干道天际线。
2. **WO-08 主角 v3**：预算无上限，按 Cowork 全链路重生成（模型/重贴图/绑骨/动画），先核对余额但不再按日额度切分。
3. **WO-05 二轮**：钟塔分层、窗台暗缝、墙色转暖。
