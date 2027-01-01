# S08 · 学生校服三套（夏/秋/体育）· 贴壳建模 + 集成报告（2026-11-29）

## 一、结论

- Blender 贴壳建模三套校服 `uni_summer` / `uni_autumn` / `uni_pe`：**132 / 168 / 252 tris**
  （上限 3.5k），每套**单 mesh、单材质**，贴图共用 `assets/art/textures/npc/npc_uni_atlas.png`
  （2K，另有 ORM / normal）；glb **只含衣服**（不含身体、不含动画），骨骼名/层级/rest 对齐
  Kenney `character-a.fbx`。
- 集成走工单指定口径：新增 `src/NPC/UniformMeshes.cs`，实例化后把 `MeshInstance3D.Skeleton`
  指向学生**现有** `Skeleton3D`（复用 FBX 自带 walk/idle），材质为 `GeometryKit.SharedClone`
  共享实例；蒙皮件带 Skeleton 路径，天然排除静态合批（AUD-541 M7BY 口径）。
- 运行期 ribbon 路径已删（见 §五.1 的口径偏差说明）：`PlayerAvatar.AddPantsStripe` 整段
  （约 240 行）+ 调用点 + `--p22-stripe` 取证探针一并移除；白条改为几何压条
  （裤侧 1.2 cm 宽、凸出布面 2 mm；体育服肩部/裤侧双白条）。
- 四门禁全绿（开工前基线 → S08 后）：

  | 门禁 | 基线（开工前实测） | S08 后 |
  |---|---|---|
  | `dotnet build` | 0 错 / 36 警告 | **0 错 / 36 警告** |
  | `dotnet test` | 602 通过 | **605 通过**（+3 校服分配单测） |
  | `--headless` 自检 | `SPIKE_PASS built=1935` / `P1A_PASS checks=1093` | **`built=1935` / `checks=1094`**（+1 校服挂接判据） |
  | `-- --audit` | `checks=210 na=1 failures=0 groups=48/48` | **`checks=211 na=1 failures=0 groups=48/48`**（+AUD-260） |

- 取证：`reports/archive/blender-migration/previews/S08/` 两张规定近景（三室友正面/侧面）+
  走/站/起立九张逐人姿态图（`--p1i-uniform`）。逐张检查未见壳-体 / 壳-壳互穿（方法见 §四）。
- 未 commit / 未 push（工单红线：收尾停住等验收）。

## 二、新资产

源文件：`art/src/npc/npc.blend`（`_body_ref` 参考体 + `rig` 骨架 + `uni_summer/uni_autumn/uni_pe`
三个 collection）；建模/导出脚本 `art/tools/build_npc_uniforms.py`；贴图生成
`art/tools/gen_npc_textures.py`；勘察工具 `art/tools/probe_student_fbx.py` /
`probe_student_sizes.py`（Blender 侧）、`tools/probe_student_rig.gd`（Godot 侧）。

| 套 | glb | tris | 材质槽 | 构成 |
|---|---|---|---|---|
| 夏 | `assets/art/models/npc/uni_summer.glb` | 132 | 1（npc_uni_material） | 短袖衬衫 + 领口 + 袖口 + 长裤 + 腰头 + 裤侧单白条（几何） |
| 秋 | `assets/art/models/npc/uni_autumn.glb` | 168 | 1 | 长袖 + 宽松外套 + 领口 + 拉链 + 4 扣（几何）+ 长裤 + 腰头 |
| 体育 | `assets/art/models/npc/uni_pe.glb` | 252 | 1 | 短袖运动服 + 领口 + 袖口 + 肩部双白条（躯干顶 + 袖顶延续）+ 长裤 + 腰头 + 裤侧双白条 |

贴壳口径：以 character-a 各身体件（平面盒体）做**等距偏移壳**（shrinkwrap offset
0.6 cm 上衣 / 0.8 cm 裤 / 1.0 cm 外套），衣片下摆与裤腰错位 2 mm 避免共面闪面；
白条压条与裤面共面一边齐平、凸出 2 mm。UV 为盒投影映射进 atlas 子区（留 margin 防串色）。

atlas 八区：夏衫近白 / 夏裤藏青 / 秋外套深灰蓝 / 秋裤灰 / 拉链金属 / 体育蓝 / 纯白条 /
罗纹灰；布料织纹 + 轻微起绒， ORM：R=AO、G=roughness、B=metallic。

## 三、集成改动

1. **`src/NPC/UniformMeshes.cs`（新增）**
   - `Attach(studentModel, style)`：加载 `uni_*.glb` → 取出唯一 MeshInstance3D →
     `Skeleton = 学生现有 Skeleton3D.Path`（运行时按骨名重绑，复用 walk/idle）→
     挂到 `StudentModel` 下（继承模型 1.45 m 自适应缩放）→ 释放 glb 自带 Armature 空壳。
   - `SharedMaterial()`：albedo=`npc_uni_atlas` 2K、ORM（G=rough / B=metal）、normal；
     经 `GeometryKit.SharedClone("NpcUniformAtlas", …)` 进 SolidCache（AUD-541 共享口径）。
   - `StyleFor(name)`：稳定哈希 % 3 轮换款式（确定性，同名同款）。
2. **`src/CampusSpike.cs` · `BuildNamedStudent`**：真模型分支入树后挂一套校服
   （胶囊兜底分支无 Skeleton3D 自动跳过）；降级分支行为不变。
3. **`src/CampusSpike.cs` · `ComputeSubtreeAabb`/`WalkAabb`**：改为**骨架感知**——
   遇 `BoneAttachment3D` 用对应骨骼 global rest（含 head 骨 0.1 缩放的 bind pose）替代
   导入态单位阵。否则开骨骼导入后 AABB 量到 9 m、模型被缩成 0.44 m 小矮人（实测）。
4. **Kenney 12 款 FBX 导入开关**：`nodes/import_as_skeleton_bones` `false → true`
   （12 个 `.import`）。原设置把骨节点拍平成 Node3D（无 Skeleton3D、动画走节点 transform），
   工单要求的「Skeleton 指向学生现有 Skeleton3D」无从落地；打开后骨架/动画与 bind 姿态
   不变（walk/idle 仍 8 轨），门禁计数与贴图均无变化。
5. **`src/Audit/SceneWiringAudit.cs`**：新增 **AUD-260**——六名命名学生各挂 1 张
   `uni_*` MeshInstance3D 且 `Skeleton` 非空，三套款式齐全（缺失/未绑骨架判红，不 skip）。
6. **`src/P1aSelfTest.cs`**：P7 段新增一条同口径自检（挂接 6/6 + 三款 3/3）。
7. **`tests/UniformMeshesTests.cs`（新增）**：款式分配确定性、三套覆盖、六名学生当前
   落位（A=体育 / B=夏 / C=秋）钉死。
8. **`README.md`**：S08 条目 + Blender 源文件计数 4→5（新增 npc）。
9. **`src/P1iUniformShot.cs`（新增）** + `CampusSpike` 注册 `--p1i-uniform` 门控：
   相机从玩家身上解挂独立摆位（藏掉主角 avatar 与人群，避免挡镜），出 2 张近景 +
   9 张逐人姿态图。

## 四、取证与穿插检查方法

- 机位（`--p1i-uniform`，09:40 顺光）：正面 (15,1.6,-71.8)→(15,1.15,-76.8)；
  侧面 (26,1.8,-75.8)→(13,1.1,-76.6)；姿态近景每人 (x,1.5,z+3.0)→(x,0.95,z-0.2)，FOV 58。
- 姿态：直接 Seek 每名 `$NPC/Student/StudentModel/AnimationPlayer`：
  走=walk@0.34（双腿分相）、站=idle@0.25、起立=sit@0.50（坐→站中段，胯/腿壳最易互穿；
  「起立」取过程帧而非起止帧）。A 体育 / B 夏 / C 秋逐套各三张。
- 检查方法：逐张目视壳-体边界（领口/袖口/下摆/腰头/裤脚）与壳-壳交界
  （衬衫摆 vs 裤腰、外套摆 vs 裤腰、袖 vs 躯干），三套 × 三姿态均**未见互穿/闪光面**；
  白条为连续几何压条，任何姿态下不出现断带或贴图感。

## 五、偏差与遗留（重要）

1. **工单两处前提与代码事实不符（按「续推 + 记偏差」处理）**：
   - `UniformVariants.cs` 从来没有 ribbon 重建路径（M7BZ 已把它重构成顶点色重写，
     无任何 surf-4/ArrayMesh 几何重建）。真正的运行期 ribbon 是 M7BM 的
     `PlayerAvatar.AddPantsStripe`（v2 主角身体第 4 surface）。本批按「废 ribbon」
     字面执行：删除该方法 + 调用点 + `--p22-stripe` 探针。**代价**：主角 v2 校服下摆的
     裤侧白条不再显示（学生 NPC 的白条已由 Blender 几何压条承载）。若验收要求主角保留
     白条，可在 v2 身体上另建贴壳资产回补。
   - Kenney 12 款 FBX 的「骨骼」在 Godot 默认导入下不是 Skeleton3D（见 §三.4）。
     打开 `import_as_skeleton_bones` 是本批使能改动，不改善体/骨骼/动画 clip 数据
     （FBX 字节与 SHA256 未动，AUD-255 仍绿）。
2. **共用校服骨架省略「模型根骨」**：该骨名随文件变化（character-a/k/m/o/e/f…），
   无法做进一套共用资产，且校服不绑它；其余 7 骨（root/leg-left/leg-right/torso/
   arm-left/arm-right/head）名称、层级、rest 位置逐字一致。首版曾带 character-a 骨，
   绑到 character-k 时 Godot 报 `Skin bind … has no bone by that name`，故省略。
3. **人群 22 人不穿三套校服**：人群是 v2 Tripo 骨骼模型（53 关节、骨骼名不同构），
   Kenney 校服无法重绑；仍走 `UniformVariants` 顶点色变体（该文件保留，未删）。
   如需人群也穿几何校服，需为 v2 骨架另建三套（另立批次）。
4. **学生身体贴图**（S08b 已修）：12 款 FBX 引用外部 `Textures/texture-a..r.png`，仓库原先一张都没有，
   Godot 侧 body 材质 albedo 纯白——所以首轮四张图里头/手/脚是白色块。S08b 从 Kenney 官方
   （CC0，经 flockbay 镜像）取回 12 张 1024² 贴图（13–21 KB/张）放进 `assets/art/models/students/Textures/`，
   12 个 FBX 全部重导；现头/手/脚有肤色与头发，12 名学生肤色按各自贴图区分。
5. **glb 内嵌 atlas 的旁挂 PNG**：`uni_*_npc_uni_atlas.png` 是 Godot 从 glb 抽出的
   贴图副本（与 head 贴图同惯例），随资产入库；运行期共享材质直接读
   `assets/art/textures/npc/npc_uni_atlas.png`。
6. **性能**：6 名命名学生各 +1 张 ≤252 tris 蒙皮网格（合计 <1k tris），蒙皮件按
   AUD-541 口径不合批；`SPIKE built` 仍为 1935，无需改判据。

## 六、S08b 收口（2026-11-29 09:20，验收后补修）

1. **身体贴图补齐**：12 张 Kenney CC0 `texture-{a,b,d,e,f,g,j,k,m,o,q,r}.png`（1024²，13–21 KB）
   落到 `assets/art/models/students/Textures/`，删 `character-*.scn/md5` 缓存后整体重导，导入无报错。
2. **主角裤侧白条恢复**：`PlayerAvatar.AddPantsStripe` 与调用点按 HEAD 原样回滚（surf=3、
   112 verts / 108 tris、R/L 各 28 环、offset 4 mm），运行日志 `M7BM stripe surf=3 verts=112 tris=108`；
   S08 删掉的运行期路径不再算“废”，学生白条仍走 Blender 几何压条，两者并存。
3. **取证改真白天**：P1i 之前另起 `TimeManager`，而 `DayNightLighting` 读的是
   `GameManager.Instance.Time`，所以 09:40 也拍成夜里。改为先把树跑稳、再
   `GameManager.Instance.Time.RestoreTime(720)`；同时加一盏无影平行补光（0.55）+ 环境光 1.6，
   解决院子三面被楼包住正午也在楼影里的问题。11 张图全部重拍。
   实测平均亮度：74 → **120**（同口径 p1h 水房 114 / p1g 教室 134）。
4. **门禁复跑**：build 0 error；test **605**；`SPIKE_PASS built=1935`、`P1A_PASS checks=1094`；
   `SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48`。

S08_DONE
