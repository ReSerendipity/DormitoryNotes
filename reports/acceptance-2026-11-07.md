# 交付前验收报告（2026-11-07）

- **对象**：DormitoryNotes-Godot（Godot 4.7.2 mono + C#，P0 spike）
- **验收起点**：`837644f`（试玩报告基于此 HEAD）
- **验收收口**：`76cc55b`
- **构建口径**：`DOTNET_ROOT=%USERPROFILE%\.dotnet`，`dotnet build DormitoryNotesGodot.csproj -t:Rebuild`（D11）
- **试玩证据**：`C:\Users\user\TODO\reports\playtest-2026-11-07\report.md` + `shots/`（112 张）

## 一、四条基线（HEAD 76cc55b，2026-11-07 实测）

| 基线 | 结果 |
| --- | --- |
| Rebuild | 0 个警告 / 0 个错误 |
| `dotnet test` | 526 通过 / 0 失败 / 0 跳过 |
| headless 自检 | `SPIKE_PASS built=871 waypoints=5/5 walked=101.3m time=15.6s on_floor=True`；`P1A_PASS checks=922` |
| 场景审计 | `SCENE_AUDIT_PASS checks=150 na=6 failures=0 groups=43/43 unimplemented=0` |

复核（HEAD `41a0432`，其后仅 docs 变更，同日实测）：四条基线数值一致——Rebuild 0 警 0 错、
`dotnet test tests/DormitoryNotesGodot.Tests.csproj` 526/526、`SPIKE_PASS built=871 waypoints=5/5
walked=101.3m on_floor=True` + `P1A_PASS checks=922`、`--audit checks=150 na=6 failures=0 groups=43/43`。
单测命令显式指定 tests 项目：裸跑 `dotnet test` 会用空 slnx 空构建并以 0 退出，存在假绿风险。

判据只增不减：P1A 断言 906 → 922（新增 16 条，全部为运行时角色存档/旧档/边界/全屏/底板断言）；
审计 NA 保持 6（AUD-571 字体、AUD-582 三档后处理等既有 NA），failures 保持 0。

## 二、试玩缺陷处理

| # | 缺陷 | 结论 | 提交 |
| --- | --- | --- | --- |
| 1 | 读档不还原玩家坐标 | 已修 | `ef2e598`（运行时角色接存档/读档复位 + 2 条回归断言）；`202580a`（旧档缺坐标时保持当前位置 + 单测） |
| 2 | 首次切全屏不缩放（1280×720 画在左上） | 已修 | `155a154`（切模式后强制窗口尺寸同步 + 3 条断言） |
| 3 | 校园南侧无边界，可走进虚空 | 已修 | `5e85f9c`（南带外沿不可见 StaticBody3D，P1g 断言） |
| 4 | 调试键 B（床位传送）失效 | 已修 | `08fc767`（同帧只取一次键沿，性能开关与床位传送共用） |
| 5 | 设置/存读档面板透出暂停文字 | 已修 | `c41ba09`（两面板底板改不透明，源仓 96% 语义的可见性修正） |
| 6 | 清晨直射光过曝、Bloom 偏强 | 已修 | `76cc55b`（05:00–07:00 太阳强度改 `t²` 缓升，07:00 连续白天 1.0；06:00 立面均亮 58.6→52.4，D6 Bloom 原样） |
| 7 | 贴墙整屏纯色 | **不修（复核）** | 见 D13；源仓 capsule radius / 近裁剪 / FOV 语义一致，属正常贴墙观感，未改相机与碰撞 |
| 8 | DEBUG 覆盖层与任务弹窗叠字 | 已修 | `2e16100`（覆盖层 y=110 → 230，弹窗底缘 208 之后；仅调试显示） |

## 三、主缺陷 1 根因（值得记录）

运行时角色是 spike 的 `FirstPersonController`，P1b 迁出的 `PlayerController` 并未挂载。
`FirstPersonController` 此前没有订阅 `CollectSaveEvent` / `ApplySaveEvent`，导致：

- 存档里 `PlayerPosition` 恒为 `(0,0,0)`（实测 save_2/save_3 的 JSON）；
- 读档无任何节点接收 `ApplySaveEvent`，人自然留在原地；
- 床位交互只认 `PlayerController` 类型，同一根因下「床边 E」也静默无效。

修法：运行时角色按 `PlayerController` 同口径补订阅；睡醒复位改按 `ISaveTeleportTarget`
能力接口判定（不引入 Player→Spike 反向依赖）。旧档（无坐标）由 `202580a` 保持当前位置，
v10 schema 不升版本。

## 四、未验证项（下一轮 GUI 复测清单）

| 项 | 本轮状态 | 复测建议 |
| --- | --- | --- |
| 睡觉到次日 | 未验证 | 缺陷 4 已修，`B` 可直达床位；在床上按 E，核对「次日 + 体力/宿舍分」 |
| 早餐时段食堂取餐 | 部分（只到达 07:00，未对准窗口） | 用已修好的存档（位置会被还原）定时读档，先对准窗口再 E |
| 上教学楼内部 | 部分（整屏纯色，无法判断贴墙/穿模） | 与缺陷 7 的受控贴墙复测合并做 |
| 宿舍 2F 走廊/203/水房 | 无有效视觉证据 | `B` 到床位后走 2F，补 203 房与三台盥洗柜截图 |
| 回到宿舍收尾 | 未验证 | 同「早餐」路径，验证存档位置还原后的返程 |

## 五、下一步

1. **backlog 2 已完成**：`SpikeSelfTest.P1aWaitLimitSec` 30 → 120s，依据实测 31.9s × 3.76
   （README「自检与运行」写明数值来源）；只改夹具超时，未改任何判据（`2f9b0b9`）。
2. **backlog 3 即本报告** + README 验收段 + 待拍板 D12/D13（D12 已由 `76cc55b` 结案、
   D13 复核为源仓语义一致不修，记录保留）。
3. **backlog 4（P5 视觉批）**：路灯灯位与数量、雾密度与颜色、水面、建筑内部置景。
   四项均需改审计判据或既有拍板值（路灯 AUD-432、雾 D6、水面 AUD-701~706、室内布点），
   已登记 [D14](open-decisions-2026-11-04.md) 待拍板；本轮未动任何场景/材质/光照代码。
