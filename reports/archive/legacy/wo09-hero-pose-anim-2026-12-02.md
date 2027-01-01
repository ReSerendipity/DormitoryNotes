# WO-09 主角姿态动画首轮 —— 2026-12-02

> 一句话：任务书 T20 的 7 条动作里，位移类（walk/run/sprint）已被证伪，本轮只投**姿态类**；
> 5 次 UniMate 提交（300 积分）换来 1 条合格（crouch_idle，已接入）、1 条半合格（sit）、1 条弱（look_back），
> 另 2 条报废。**§9 追加**：sit / look_back 改用零积分 Blender 派生，两条都补到合格。

## 1. 下单前的核对

| 项 | 值 |
|---|---|
| 余额 | 面板「积分」子菜单实测 **1,430**（App 内唯一读数，无需再开 dashboard） |
| 单价 | UniMate 角色动作 **60**/条；HYMotion 30/条（本轮选 UniMate，因为产物直接落在上传的骨架上，省掉重定向） |
| 输入 | 不上传本地文件，直接选资产库里的「Tripo 绑骨」产物当 `输入模型` |
| 面板路径 | 资产生成 → 编辑模型 → 生成动作 → UniMate |

选「库内资产」而不是上传的理由：`ai_hero_v4_headed_rigged.fbx` 是 59 MB，而库里的绑骨资产已经带
`https://tuanjie-ai-prd.tos-…/<hash>.fbx` 的地址，面板会自动填进 `输入模型`，省一次原生文件对话框。

## 2. 骨架对得上，不需要重定向

实测三条产物与 `ai_hero_v4_all.glb` 的骨架**完全同名同数**：

```
POSE_CLIP crouch_idle mapped=67/67     (missing=0 extra=0)
```

所以走的是「局部四元数直传」，不经过 `retarget_hero_v3_locomotion.py` 那套世界空间补偿。
新脚本 [append_hero_v4_poses.py](../../../art/tools/append_hero_v4_poses.py)：

```
blender -b --factory-startup -P art/tools/append_hero_v4_poses.py -- \
    <base.glb> <out.glb> <clipName>=<motion.fbx> ...
```

**踩到的坑（值得记）：`pose.bone.location` 是骨局部轴上的偏移，不是世界轴。**
第一版我以为 GLB 是 Z-up、FBX 是 Y-up，就把位移也乘了 `Rx(+90°)`，结果 crouch 的髋高
纹丝不动（0.893 与站姿同高）、脚却抬到 +0.39 —— 下蹲量被转到了侧向。两套骨架同轴同结构，
位移只需要按单位比例缩放：

```
gain = (base髋世界高 / mot髋世界高) × (mot对象缩放 / base对象缩放) = (0.8932/0.7444)×(1/1.7001) = 0.7057
```

旋转本来就可以直传（整体刚性旋转不改变父子相对静止朝向）。

## 3. 逐条验收（数值，不看渲染猜）

| clip | 判据 | 结果 |
|---|---|---|
| `crouch_idle` | 髋降 / 脚接地 / 膝角 | 髋 0.893→**0.533**（降 36cm），脚底 0.031~0.042（贴地），手臂 83~95°（手到膝），头 27~37° 前倾 → **合格** |
| `sit`（首轮） | 同上 | 髋只降 6cm、上身 0° → **报废**（UniMate 把「坐在椅子上」理解成站着弯了下手臂） |
| `sit`（重试，改成「坐到地上，髋落到地面」） | 同上 + 渲染复核 | 髋 0.838→**0.625**（降 21cm）、头 1.42→1.21，**下沉量到位**；但 `poses/sit_30.png` 读起来是「矮蹲 + 双臂抱在胸前」，腿没有前伸、手没撑地 → **半合格：髋对、腿臂不对** |
| `look_back`（首轮） | 头相对静止的局部旋转角 | Head **0~1°** —— 头根本没转，手臂反而 30→79° → **报废** |
| `look_back`（重试，强调「只转头、身体手臂不许动」） | 同上 | Head 3~**45°**、Neck 9~27°，手臂仍 30~87° → **弱，不合格也不报废**：有回头，但幅度只有一半、且违背「手臂不动」 |

结论：**UniMate 对「坐下」这类全身位移型姿态，靠 prompt 措辞能救回下沉量（坐椅子→坐地上，髋降 6cm→21cm），
但腿臂的构型仍然不对；对「只转头」这种局部关节动作，两次都没做对（0°→45°，且手臂乱动）。**
这两条都不该再花第三次积分——`sit` 与 `look_back` 在 Blender 里程序化派生更可控：
坐地就是「髋降到 0.45 + 大腿前伸 90° + 小腿回折 + 手撑地」，回头就是「Head/Neck 打 yaw 关键帧」，
都不需要 AI。**本轮只把 `crouch_idle` 接进玩法，`sit` / `look_back` 入库但不接线。**

## 4. 引擎侧接入

[PlayerAvatar.cs](../../../src/PlayerAvatar.cs)：

- `ResolveAiClips()` 改成**两轮扫描**：先认领 `crouch* / look* / sit*` 姿态 clip，再认 `idle/walk/run`。
  这是个真陷阱——`crouch_idle` 里含 "idle"，旧的单轮 `else if` 只要列表顺序变一次，
  站立待机就会被换成蹲姿循环。运行日志：

  ```
  WO-09: 姿态 clip idle=idle crouch=crouch_idle look_back=look_back sit=sit
  WO-08b: 主角使用 ai_hero_v4_all.glb 动作集 idle=idle walk=walk run=run
  ```

- **蹲住不动**播 `crouch_idle`，同时把程序化蹲姿让位（`_crouchClipActive` → `ApplyCrouchPose` 的
  `want` 归 0），否则 clip 的蹲 + 程序化再弯一遍会折叠成两截蹲。
- `look_back` / `sit` 本轮**只入库不接线**——它们还没有对应的玩法状态（长凳坐下交互、回头按键都不存在），
  硬接一个键位属于超出工单范围的改动。

## 8. 门禁（2026-12-02 收口，最终资产重跑一遍）

| 门 | 结果 |
|---|---|
| `dotnet build` | 0 error |
| `dotnet test` | **605 通过 / 0 失败** |
| `--headless --quit-after 120000` | **SPIKE_PASS built=1891** / **P1A_PASS checks=1094** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=216 na=1 failures=0 groups=48/48** |
| `--p22-crouch` | 蹲立：blend=0.00（程序化已让位）、膝 87.5/77.1、头 1.422→**1.082**、踝 0.083/0.113（贴地）；蹲行仍走程序化 blend=1.00 |
| `--p22-stride` | 走 4.0m/s ratio **0.44**、跑 6.5m/s **0.66**、蹲 **0.42** —— 与 §11.3 基线一字不差，位移档没被动到 |
| `--parity-shot` | 10 机位基线刷新 |
| 主角面数 | 网格未动，仍 **119,500 tris**（body 107,700 + head 11,800）；GLB 4,913,840 → **5,447,496 B**（多 3 条 clip 的通道） |
| 积分 | 本轮 **300**（5×60，其中 2 条报废）；提交前面板实测 1,430，推算余 **约 1,130** |

取证图：`reports/p22-wo09-crouch-idle.png`（引擎内真蹲姿）、`p22-wo09-crouch-stand.png`、
`p22-wo09-crouch-walk.png`；Blender 侧 `poses/crouch_idle_30.png`、`poses/sit_30.png`。

## 6. 资产完整性：本轮踩了两个会坑到下一轮的雷

**(1) `git checkout HEAD -- ai_hero_v4_all.glb` 把 WO-08d 的带头资产退回了无脸旧版。**
WO-08d 只改了工作区、没提交，HEAD 里那份 mesh 名还是 `tripo_node_3cdb30ba`（单网格、无 `hero_head`）。
我为了清掉一次误操作而回退，结果把带头基线换成了无脸基线，导出的 GLB 立刻变成 6,085,624 B 的错版本。
恢复办法（已验证可复现，产物字节数与 WO-08d 完全一致）：

```
blender -b -P art/tools/retarget_hero_v3_locomotion.py -- \
    assets/art/raw/ai_hero_v4_headed_rigged.fbx \
    assets/art/models/avatar/ai_hero_v4_all.glb 120000
# → LOCO_EXPORT 4913840 bytes tris=119500 actions=['idle','run','walk']
```

**教训：改完全链路资产要当轮提交，否则任何一次 `git checkout` 都会静默退回旧版。**
判据也写清楚：`POSE_BASE meshes=[...]` 必须出现 `hero_body` + `hero_head`，只看到
`tripo_node_…` 就是无脸基线。

**(2) GLB 的「默认动画」不可信，消费端必须显式选 clip。**
`export_animation_mode="ACTIONS"` 导出的默认 action 实测是 `crouch_idle`（脚本里把活动项设回 idle 也没用）。
而 `build_crowd_v5.py` 是「取第 1 帧当静止姿态」的写法——不显式指定就会烘出一群蹲着的人群。
已在 `build_crowd_v5.py` 里加护栏：导入后强制 `action = bpy.data.actions["idle"]`，取不到就
`CROWD5_FAIL` 直接失败，不静默用默认动画。

顺带给 `append_hero_v4_poses.py` 加了幂等保护：基线里已有同名 clip 时先删再写，
否则重跑一次就会导出两个同名 action（实测出现过 `actions=[…,'crouch_idle','look_back','sit','crouch_idle','look_back','sit']`）。

## 7. Computer Use 本轮新增的可复用结论

1. **Cowork 2.3.1 的 UIA 树比 2.2.4 完整得多**：`资产生成` 面板里的能力开关、提示词框、
   `开始生成` 都能按 `element_id` 直接点，不必再走坐标兜底。
2. **选库内资产当输入模型**：点「我的资产」里的条目会填 `输入模型`，但会把 `编辑操作` 重置成
   「骨骼绑定」（面板显示 225 积分）。必须再点一次 `生成动作` + `UniMate`，看到「消耗 60 积分」
   和「模型已就绪」才算配置对。
3. **`另存为` 对话框要单独 `list_apps` 找 HWND**，且它出现得比预期慢（3.5s 不够，实测 8~12s）；
   文件名框 `set_value` 后**用 `press_key enter` 提交**，点「保存」按钮会被别的窗口挡住
   （`TARGET_OCCLUDED … action_dispatch=not_sent`）。
4. **主窗口会被最小化**（保存对话框关闭后），此时 `get_app_state` 直接报
   `Target windowId=… is minimized`，要走 `restore_window prepare → restore`，
   且 `recovery_id` 要从 JSON 里取（正则 `recovery_id="?…` 会漏掉冒号）。
5. **Blender 5.3 API 变动**：`Action` 没有 `.fcurves`（改 slots/layers/channels）、
   `ActionSlot` 没有 `.name`（用 `.identifier`）、`Object` 没有 `.scene`、
   `render.fps` 只收 int。这几处都会把脚本跑到一半炸掉，前面的 POSE_ 日志照样打印，容易误判成功。

## 9. WO-09b 追加：`sit` / `look_back` 改零积分程序化派生（同日第二轮）

按 §7 的判断执行：不再为这两条花第三次积分，改用 Blender 直接摆。
新脚本 [derive_hero_poses.py](../../../art/tools/derive_hero_poses.py)：

```
blender -b --factory-startup -P art/tools/derive_hero_poses.py -- <in.glb> <out.glb>
```

基准姿态取 `idle` 对应帧，姿态编辑全部用「绕骨关节点的世界轴旋转 + 带子孙」的写法，
坐地高度用整套骨架刚体平移对齐到「髋关节离地 0.17 m」。

### 结果（量的是**导出后的 GLB**，不是会话里的临时姿态）

| clip | 读数 | 结论 |
|---|---|---|
| `look_back` | 头相对身体偏航 −3.2° → **65.2°** → **74.6°**(峰) → 2.5° → −3.3°；同时髋/膝/踝/头高度全程不变（0.828/0.430/0.079/1.413） | **合格**：只转头，身体不动。AI 版是 45° 且手臂乱摆 |
| `sit` | 髋 **0.170**、膝 0.427、踝 0.064、头 0.727、膝 x −0.198 / 踝 x −0.316 | **合格**：坐地、膝抬起、脚在前落地。渲染 `derived/sit.png` 复核通过 |

腿的角度是**解析**出来的，不是试出来的：髋 0.17 → 膝 0.43 要上升 0.25，骨长 ≈0.42
⇒ 大腿与水平成 36° 上扬 ⇒ 绕 +Y 绝对角 126°；膝 0.43 → 踝 0.06 下降 0.37 ⇒ 小腿绝对角 41°
⇒ `rot_chain` 是相对父骨叠加，所以传 41−126 = −85°。一次就中。

### 派生过程中踩到的 Blender 5.3 坑（三个，都是静默错）

1. **`view_layer.update()` 会冲掉手摆的姿态。** 用 `pb.matrix = 目标` 摆完再 `update()` 然后
   `keyframe_insert`，update 会按 action 重新求值——第 1 帧时 action 还是空的，
   于是写进去的是垃圾姿态（实测 sit 首帧头骨飞到 z=−2.42，而 6..48 帧全对）。
2. **`matrix_parent_inverse` 在 5.3 被从 Python API 移除**（`Bone` 和 `PoseBone` 上都没有了）。
   我改用 `parent.matrix_local⁻¹ @ bone.matrix_local` 去猜，结果整套骨架压成一团
   （髋/膝/踝/头全挤在 z≈0.86）。**正解是实测反推**：
   `pinv = (parent.matrix⁻¹ @ pb.matrix) @ pb.matrix_basis⁻¹`（在已求值的 idle 姿态上取一次）。
3. **`matrix_basis` 的分解是惰性的。** 设完 `matrix_basis` 紧接着读 `rotation_quaternion`
   拿到的是旧值，关键帧全写成静止姿态。必须显式 `decompose()` 后分别写
   `location` / `rotation_quaternion` 两条通道。

另外 `frame_set(f)` 对**同一帧是空操作**：换完 action 后场景本来就在第 1 帧，
不先跳一帧再跳回来，读到的还是换 action 之前的旧姿态。

### 顺带定论：书包在背上（WO-10c §8 那条存疑项关闭）

`derived/lb_behind.png` 是从 +X 侧（角色背面）拍的：背包完整在背上、头转向侧面。
之前 crowd 正脸图里「胸前的包」是**肩带 + 手臂**在正面视角下的重叠，不是包在胸前。
`dn_top_view.py` 的俯视判据当时把头发团当成包，结论作废——**以这次背面渲染为准**。

### WO-09b 门禁（最终资产 `ai_hero_v4_all.glb` 5,266,668 B）

| 门 | 结果 |
|---|---|
| `dotnet build` | 0 error |
| `dotnet test` | **605 通过 / 0 失败** |
| `--headless --quit-after 120000` | **SPIKE_PASS built=1891** / **P1A_PASS checks=1094** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=216 na=1 failures=0 groups=48/48** |
| `--p22-stride` | 走 **0.44** / 跑 **0.66** / 蹲 **0.42**，与基线一字不差 |
| `--p22-crouch` | 蹲立 blend=0.00、膝 87.4/76.4、头 1.422→1.081、踝 0.079/0.112 贴地 |
| `--parity-shot` | 10 机位基线全部刷新 |
| 积分 | **0**（本轮全部 Blender 派生） |

## 10. 遗留

- `sit`（坐地版）与 `look_back` 仍**没有触发点**：长凳坐下已由 §11 接通（用新派生的
  `sit_bench`），坐地版留给篝火/草地类玩法，回头留给「听见身后动静」的脚本事件。
  ——**两项均已在 §12 收口**：席地坐点 ×2、幻听触发的回头张望。
- 报废/半合格的三份 UniMate 源文件（`ai_hero_v4_look_back.fbx`、`ai_hero_v4_sit.fbx`、
  `ai_hero_v4_sit2.fbx`）留在 `assets/art/raw/` 当证据，各 73 MB；确认不需要复看后可以清。
- `crouch_idle` 首尾帧不完全一致（髋 −0.301 vs −0.2755），循环会有轻微跳；本轮按普通循环播，
  观感上可接受，要严格平滑可以做 ping-pong 或首尾对齐。
  ——**实测远不止「轻微」**（回绕瞬跳：头 27°、中指末节 72°），已在 §12.1 修掉。
- **全链路资产必须当轮提交**：WO-08d 的 `ai_hero_v4_all.glb` 没提交，本轮一次
  `git checkout HEAD --` 就把带头基线静默退回无脸版（恢复过程见 §6）。

## 11. WO-09c 追加：`sit_bench` 派生并入玩法（同日第三轮）

§9 的 `sit` 是**坐地**版（髋 0.170），长凳座面 0.45 用它会把腿穿进座板。本轮新增
`sit_bench`（长凳专用），并把「坐下 / 起身」接到园区六张长凳上——姿态类动画第一次有触发点。

### 11.1 派生（零积分，与 §9 同一脚本）

`art/tools/derive_hero_poses.py` 新增 `sit_bench` 变体，参数与解析口径：

| 量 | 值 | 依据 |
|---|---|---|
| 髋目标高 | 0.520 | 座板条顶 0.50 + 2cm（座板厚 0.06 只是碰撞盒，视觉面在 0.475+0.025） |
| 大腿 / 膝 | 64° / −64° | 让小腿落回地面（77° 时踝 0.145、趾 0.237，脚翘在空中） |
| 踝 | +10° | 把趾尖从 −0.034 拉回 **−0.016**，与站立 −0.015 同档，脚掌平放 |
| 脊柱 / 上臂 / 前臂 | 6° / 20° / 26° | 上身微前倾、手搭腿上 |
| 呼吸 | 1.2° | 48 帧循环不僵 |

实测 `DERIVE_SITB f=24`：髋 **0.520**、膝 **0.410**、踝 **0.060**、趾 −0.016、头 **1.098**；
膝 x −0.386、踝 x −0.237、髋 x −0.034。导出 `actions=[crouch_idle, idle, look_back, run,
sit, sit_bench, walk]`，GLB 5,341,380 B。

### 11.2 引擎侧接线

| 件 | 作用 |
|---|---|
| `World/BenchInteractable` | 挂 `Bench_0..5`。落点：座面中心沿坐向后移 0.034（对齐髋骨），玩家原点按**胶囊中心**换算 `y=地面+0.85`；朝向让玩家 −Z 对齐长凳 +Z |
| `FirstPersonController.MovementLocked / SetSeated` | 坐姿冻结位置、摘掉胶囊碰撞、第一人称视高下沉 0.324（坐到 1.126） |
| `PlayerAvatar.SetSeated` | 坐下播 `sit_bench` 循环，起身立刻回 `idle`（不残留一帧坐姿） |
| `InteractionSystem.ForcedTarget` | 坐姿下视点下沉、射线不再指向长凳，E 仍能起身 |
| `P1aSelfTest` | 长凳从「纯摆件零交互」名单移出，另加正向对账「六张长凳各挂一个坐下交互件」（P1A 1094→**1095**） |

### 11.3 踩到的四个坑（都是「看起来能跑」的静默错）

1. **第三人称默认机位每帧重写相机**：桌面默认 WO-01 越肩，`PlayerAvatar._Process` 每帧按
   `_camSide/_camHeight/_camDist` 重写相机位姿，探针设的俯角 0.5s 内被冲掉——现象是
   `target=Bench_0` 打印后 0.5s 就变成 `-`，E 沿永远空转。取证必须先 `SetThirdPerson(false)`。
2. **`EnableThirdPerson(false)` 的眼高陷阱**：该分支把相机设成 local **1.62**，本工程玩家原点
   在胶囊中心（0.85），眼高被顶到 **2.47m**，1.06m 处视线高度 1.81m，直接越过 0.45 的座面。
   正解是 `SetThirdPerson(false)`——它随后会 `ResetFirstPersonCamera()` 复位到 0.6。
3. **胶囊与长凳物理上必然穿插**：落点让骨盆压座面中心，站立胶囊（脚底 0）与 `SeatBody`
   （0.39~0.45）重叠，`MoveAndSlide` 会把整个人顶到胶囊中心 **1.30**（比坐姿高 0.45）。
   正解：坐姿 `CollisionShape.Disabled` + `_PhysicsProcess` 在 `MovementLocked` 时提前返回
   （否则没碰撞的身体会落穿地面），起身**先退 0.70m 再恢复碰撞**（0.35 半径 + 0.25 半深 +
   0.034 骨盆偏移 ⇒ 0.634 起步）。
4. **交互射线在第三人称下整条失效**（不只长凳）：射线从相机起算、射程 2.5m，而越肩相机在
   玩家身后 3.0m、侧向 0.85m——连玩家身前都到不了。这是 WO-01 改默认视角后遗留的全局面
   缺陷，headless 自检因为不跑 `ApplyDesktopDefaultView` 一直没暴露。修法：父节点是
   `FirstPersonController` 且 `ThirdPerson` 时，把射线起点挪到眼位
   （`root + Up*0.6 + forward*0.3`），方向仍取相机（准星）；第一人称与 P1b 迁移件探针逐值不变。

### 11.4 取证（`--p22-seat`，tag `wo09r`）

```
WO-09b seat seated  seated=True  locked=True  playerY=0.850  hip=0.495 (座面 0.450, 目标 0.520)
        knee=0.419 ankle=0.068 footL=0.068 footR=0.070 head=1.108
WO-09b seat stood   seated=False locked=False playerY=0.910  hip=0.863 ankle=0.148 head=1.482
WO-09b seat stand edge target=Bench_1 forced=Bench_1
WO-09b seat thirdperson target=Bench_1
```

判读：髋 0.495 比目标低 2.5cm（clip 呼吸帧 + M7BO 去趋势的合计偏移），仍在座板条顶
（0.50）一档、两脚 0.068/0.070 与站立 0.089 同档 ⇒ **臀压座面、脚踩地**；起身后 `locked=False`、
`head` 从 1.108 回到坐姿前量级；`playerY=0.910` 是长凳所在人行道面比长凳基点高 6cm（撞击面），
不是悬空。第三人称 `target=Bench_1` 证明 §11.3-4 的回退生效。

出图：[p22-wo09c2-seat-seated.png](../../p22-wo09c2-seat-seated.png)（左前 3/4，臀/脚两处接触）、
[p22-wo09c2-seat-stood.png](../../p22-wo09c2-seat-stood.png)（起身后站在凳前空位）。
步态/蹲姿回归同批：`p22-wo09c2-gait-*.png`、`p22-wo09c2-crouch-*.png`。

### 11.5 门禁（最终资产 5,341,380 B / 7 clip）

| 门 | 结果 |
|---|---|
| `dotnet build` | 0 error |
| `dotnet test` | **605 通过 / 0 失败** |
| `--headless --quit-after 120000` | **SPIKE_PASS built=1891** / **P1A_PASS checks=1095** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=216 na=1 failures=0 groups=48/48** |
| `--p22-seat` | 见 §11.4 |
| `--p22-stride` | 走 0.46 / 跑 0.66 / 蹲 0.44（基线 0.44/0.66/0.42，逐帧物理量测的抖动带） |
| `--p22-crouch` | 蹲立膝 87.0/77.0、头 1.082、踝 0.082/0.109 贴地，与基线一致 |
| `--parity-shot` | 10 机位基线全部刷新 |
| 积分 | **0** |

## 12. WO-09d：`crouch_idle` 接缝、`look_back` / 坐地版 `sit` 的触发点

§10 遗留的三项一起收口。全部零积分（Blender 派生 + 引擎接线，无 Cowork）。

### 12.1 `crouch_idle` 的跳帧比记载的严重得多

旧报告写的是「髋 −0.301 vs −0.2755，轻微跳」。按「回绕步长 ÷ 逐帧中位步长」重新量
（判据不能拿首末帧直接相减：循环 clip 的末帧本来就该是「回绕后的下一帧」，不是首帧）：

| clip | 逐帧中位步长 | 回绕那一步 | 比值 | 判读 |
|---|---|---|---|---|
| **crouch_idle** | 头 0.55° / 右中指末节 1.34° | **头 27.1°** / 右中指末节 **72.4°** / 右前臂 49.4° / 髋 16mm | **115×** | 蹲住不动却每 1.27s 猛抽一下 |
| idle | — | 0.26mm | 4.8× | 合格 |
| look_back / sit / sit_bench | 派生 clip，首末帧本就重合 | 0.17mm | — | 合格 |
| walk / run | 常规最快步长的一半 | 46mm / 76° | 5.5× | AI clip 固有粗糙度，**本轮不动** |

walk/run 的回绕只是常规最快步长的约 2 倍（跑步 76° 听着大，但单帧常规步长就有 35°），
观感上是「落地那一下」而不是抽搐；修它要动步幅基线（`--p22-stride` 0.44/0.66/0.42），
本轮不碰，只在报告留数。

`crouch_idle` 是静止 idle（逐帧几乎不动），27° 的头瞬跳就是缺陷。修法：
把接缝摊到末 12 帧，越接近末帧越向首帧收敛（`smooth_loop`，矩阵分解后位置线性插 + 旋转 slerp）。
结果 **72.35° → 0.03°**，每帧最多多走 2.3°，落在该骨自身的常规步长以内。

### 12.2 顺带发现的坑：重导脚本会把整批 AI clip 压成 0.8× 速

第一次重导出来的 GLB 里 `walk` 1.0s→0.8s、`idle` 1.5s→1.2s、`run` 0.533s→0.4s——
`bpy.ops.wm.read_factory_settings()` 把场景 fps 设成 **24**，而资产的动作轨按 **30fps** 采样，
导入器把键值落到 1..24 的帧号上，再按 30fps 导出就成了 0.8×。
若这批 clip 直接入库，步幅标定（`WalkClipGroundSpeedV3` 等）会全部作废，滑步比立刻反弹。

修法：`main()` 里**导入之前**设 `scene.render.fps = 30`。修后逐条对账
（`glb_anim_inventory.py`：键数/首末时间/步长）与入库资产完全一致，
7 条 clip 一条都没被截断或拉伸。

### 12.3 `look_back` 接进臆想通道

- 新事件 `DelusionWhisperEvent`：`DelusionSystem.PlayWhisper()` 在放幻听时发布，
  不带载荷（方位/音量归 AudioManager，这个事件只给观感层一个「时机」）。
- `PlayerAvatar` 订阅它 → `PlayGlance()` 开一个 1.6s 窗口，`UpdateLocomotion` 在
  「原地、未蹲、未坐」时把 clip 切到 `look_back`，窗口结束自动回 idle。
- 窗口期间玩家起步/蹲下就**就地作废**（不清窗口而继续播会把腿钉在 idle 定格帧上，
  边走边回头会立刻看出滑步）。用墙钟毫秒而不是帧累计：第一人称下 `_Process` 整段早退，
  帧累计会让窗口「冻结」成永久。

取证 `--p22-glance`（判据相对 rest 基线，不能拿绝对 0°：idle 静止时头骨就带 13.5° 偏置）：

```
WO-09d glance rest turn=13.5deg
WO-09d glance t=0.6s turn=85.6deg clip=look_back      ← 峰值前后
WO-09d glance peak=87.6deg@t=0.6s swing=74.1deg tail=13.8deg settle=0.3deg verdict=PASS
```

峰角 **74.1°**（设计 78°，头+颈+胸分摊）、窗口后回落 **0.3°**、峰值落在 0.6s（包络 0.38 处到顶）。
出图 [p22-wo09d2-glance-mid.png](../../p22-wo09d2-glance-mid.png)：侧脸可见、身体仍朝前、背包在背后。

### 12.4 坐地版 `sit` 接进玩法

`BenchInteractable` 泛化成 **`SitInteractable`**：一套状态机 + 两种坐法，
差异只有三处（clip / 第一人称视高下沉 / 骨盆是否对齐座面）。

| 坐法 | clip | 视高下沉 | 落点 | 起身后退 |
|---|---|---|---|---|
| 长凳（6 张） | `sit_bench` | 0.324（头骨 1.098） | 座面中心后 0.034，髋 0.52 | 0.70 |
| 席地（2 处） | `sit` | 0.695（头骨 0.727） | 就地，髋 0.17 | 0.90 |

席地的 0.90 是被物理逼出来的：坐点自己也有一块贴地碰撞盒（射线要能瞄上），
原地起身等于站到盒子上——实测胶囊被顶到 1.35（盒顶 0.5 + 囊心 0.85）。
长凳的 0.70 同理（半径 0.35 + 座面半深 0.25 + 骨盆 0.034 ⇒ 0.634 起步）。

落位：`SitSpot_0/1` 在两张湖岸长凳之间的步道空地 `(-2.5,0,-84)` / `(5.5,0,-84)`，面向湖。
试过挪到湖侧草坡（`-9.5,-88` / `-3,-90`），坐点本身成立（髋 0.145、踝 0.073），
但那里紧贴驳岸立面，3/4 取证机位被墙挡住半身、复核不出接触关系，已退回步道。

取证 `--p22-seat`（长凳 + 席地各一遍，中途不再挪位，第三人称回归紧跟在长凳之后）：

```
WO-09c seat bench-seated  seated=True locked=True  hip=0.495(目标0.520) ankle=0.068/0.070 head=1.108
WO-09c seat bench-stood   seated=False locked=False hip=0.863 ankle=0.148 head=1.482
WO-09c seat thirdperson   target=Bench_1
WO-09c seat ground-seated seated=True locked=True  hip=0.145(目标0.170) ankle=0.073/0.093 head=0.742
WO-09c seat ground-stood  seated=False locked=False hip=0.863 ankle=0.148 head=1.482
```

出图：[p22-wo09d2-seat-bench.png](../../p22-wo09d2-seat-bench.png)、
[p22-wo09d2-stood-bench.png](../../p22-wo09d2-stood-bench.png)、
[p22-wo09d2-seat-ground.png](../../p22-wo09d2-seat-ground.png)、
[p22-wo09d2-stood-ground.png](../../p22-wo09d2-stood-ground.png)。

### 12.5 对账口径同步

- `P1aSelfTest`：长凳 6 + 席地 2 两处正向计数（P1A 1095→**1096**）。
- `SceneWiringAudit`：新增 **AUD-527b**（席地坐点 2 处、各一块 `SitSpotBody` 贴地碰撞体），
  AUD-527 的「坐面 6」口径不变（席地碰撞体单独命名，不混进长凳坐面）。

### 12.6 门禁（最终资产 5,344,216 B / 7 clip）

| 门 | 结果 |
|---|---|
| `dotnet build` | 0 error |
| `dotnet test` | **605 通过 / 0 失败** |
| `--headless --quit-after 120000` | **SPIKE_PASS built=1893** / **P1A_PASS checks=1096** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=217 na=1 failures=0 groups=48/48** |
| `--p22-seat` | 见 §12.4（长凳 + 席地 + 第三人称回归全过） |
| `--p22-glance` | 见 §12.3（PASS） |
| `--p22-stride` | 走 0.45 / 跑 0.66 / 蹲 0.43（基线 0.44/0.66/0.42，抖动带内） |
| `--p22-crouch` | 蹲立膝 87.0/76.8、头 1.082、踝 0.081/0.110 贴地 |
| `--parity-shot` | 10 机位基线全部刷新 |
| 积分 | **0** |
