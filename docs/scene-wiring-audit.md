# 场景接线审计（Godot headless 等价物）

Unity 源仓 `Assets/Scripts/Editor/SceneWiringAudit.cs` 的 Godot 等价物。
分组与 Unity `AuditXxx()` **1:1 同名（42 组）**；判定只落在 Godot 可判真伪的事实上，
不可等价项显式记 `NA`，不伪造 PASS。

## 运行

```
godot --headless --path <repo> --quit-after 30000 -- --audit
```

- `-- --audit` 为**用户参数**门控（与 `--p2w-shot` 同款），不影响默认 headless 自检。
- 审计模式不跑 `P1A`/`SPIKE` 自检（避免单例互扰）；默认 headless 仍跑原有两条基线。
- 退出码：`0` 全过（允许 NA）；`1` 存在 FAIL。CI 可直接按码判定。

## 输出

```
SCENE_AUDIT_NA   AUD-203 电话亭实例（…）        # 显式不适用，计入 na，不算失败
SCENE_AUDIT_FAIL AUD-432 主干道路灯 4 盏         # 失败，计 failures
SCENE_AUDIT_PASS checks=<pass> na=<na> failures=<fail> groups=<已落地>/42 unimplemented=<差>
```

`checks` 只统计 PASS 项；`na` 单列，用于区分「迁移进度/引擎差异」与「接线错误」。

## 失败码

| 段 | 范围 | 内容 |
|---|---|---|
| 1xx | 100–174 | 内容/数据资产与系统单例（跑腿、社交事件、Duty/Curfew/Money/Academic/Diary/Info） |
| 2xx | 201–312 | 电话/活动/食堂窗/NPC/任务/背包/对话/床位/盥洗/结局 |
| 3xx | 401–611 | 窗光/道具/区域体积/道路/门净空/主菜单/光照/音频/雾粒子等几何与观感 |

## 判定口径

| 类别 | Godot 判据 |
|---|---|
| 存在性 | `FindNodeByName` / 类型递归查找 |
| 唯一性 | `CountByType<T>() == 1` |
| 数值钉 | `GameConstants` / 规则静态类现值（改数值即红） |
| 数据真源 | `ContentLibrary` 条数、id 唯一、文案非空、交叉引用可解析 |
| 几何 | 节点名/尺寸/位置（BoxMesh.Size、节点在树） |
| 资源在盘 | 未引美术/音频资源时记 NA（见下） |

## NA 政策（用户拍板口径）

- **未迁移系统**：记 `NA(skipped)`，不算失败（例：spike 未摆电话亭/活动点/床位）。
- **Unity 专属资产**（TMP 字体、GPUFog、PostFx Volume Profile、StaticBatching、
  `.meta` 导入规格）：采用「Godot 等价判据 + 显式 NA」，不引资源、不做 1:1 复刻。
- **P0 自定布局简化**：已由「场景几何复刻批（2026-11-04）」按 Unity 源仓数值补齐并转为
  真判据：立面细件（AUD-421~429）、墙外环带（AUD-601~607）、墙外电线杆（AUD-561~564）、
  广场水磨石分层（AUD-611~614）；另按源仓补了门卫室（AUD-433/434）与教学楼前步道
  （AUD-452/453），落在既有 OutdoorProps / RoadClearance 组内。

## 铁律

- 审计**独立计数**：不改 `SPIKE_PASS` / `P1A_PASS` 的语义、门控与断言；
- 绝不为让审计通过而放宽判据或改写既有断言；任何放宽须先改 Unity 真源基线并单独报备。

## 分组落地情况（42/42）

- 批 1（8 组）：ErrandManager / SocialEvents / Duty / Curfew / Money / Academic / Diary / Info
- 批 2（12 组）：Phone / Recreation / CanteenWindow / NamedNpc / QuestManager / Inventory /
  DialoguePanel / DialogueAsset / PlayerBed / ExternalBed / Washroom / Ending
- 批 3（23 组）：SurfaceTextures / WindowGlow / FacadeDetails / OutdoorProps / ContentVolume /
  RoadClearance / DoorClearance / ItemIcons / MainMenuLayout / Lighting / IndoorGuardClearance /
  Audio / Props / Streetlights / StaticBatching / AssetImport / UtilityPoles /
  BakedChineseFont / PostFx / FogParticles / OutsideRing / PlazaTerrazzo / Lake

当前基线：`checks=89 na=16 failures=0 groups=43/43`（2026-11-04 水面批后；此前 83/16（屋顶薄板批后）、82/16、54/20）。

水面批（AUD-701~706，源仓 `CampusBuilder.cs:307-417`）：湖心 (-6,-102)、`LakeRadius=13`；水面 r=14/顶 0.35、
驳岸 r=15.6、16 段石圈、3 汀步/10 散石/6×3 芦苇/3 级台阶全部无碰撞；阻挡盒 22×3×22 与湖心同心；
LakeZone 以 Area3D **r=11** 挂载（=阻挡盒半宽，**区域边=实体盒面**，玩家到盒面才入区，不再提前 2m 被冲回）。
主路北端由 -102 收到 -87（岸前 1m）。

AUD-451 口径（用户 2026-11-04 拍板确认）：原判据为「主路长度 ≥100m」，该值是**未搬湖时的代理值**
（湖未落到 -102 前主路可一路贯通到旧终点）。搬湖后改为按源仓 `:98-100` 的真实收岸关系核对——
南端接南门 z=+2、北端收在湖岸前（长度 ≥85m），并由 AUD-704 校验北端与水面南缘的真实间距（≤2m）。
这不是放宽阈值，而是判据从「代理长度」换成「真实几何关系」；长度数字随之由 104→89。


## 郊外带帧时基线（2026-11-04，GUI 窗口模式，vsync 关闭）

同机位 A/B（西侧郊外带视野，仅切 `OutsideRing` 可见性；60 帧均值）：

| 分辨率 | 带可见 | 带隐藏 | 带增量 | 绘制调用（带可见/隐藏） |
| --- | --- | --- | --- | --- |
| 1280×720 | 4.61–4.63 ms | 4.40–4.42 ms | +0.20 ms（约 4%） | 121 / 43 |
| 1920×1080 | 8.06 ms | 7.30 ms | +0.76 ms（约 10%） | 121 / 43 |

参考机位（沿主干道向北，带在视野外）：720p 5.38 ms（453 draws）、1080p 8.47 ms（453 draws）。

结论：郊外带未造成掉帧（720p 217 fps / 1080p 124 fps），不做合批。曾试把 360 瓣草与
60 碎石改为 4 个 `MultiMeshInstance3D`（几何/位置/外观不变，无碰撞），实测同机位带增量反而
升至 720p +2.4 ms、1080p +2.8 ms（全环实例 AABB 失去逐实例视锥/阴影裁剪，实例化收益被抵消），
已回退，节点数与 `built=754` 保持原状。
