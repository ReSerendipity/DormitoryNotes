# S32 — 删除教学楼重复勒脚（修 S11 遗留的 else-if 分支）

> 批次：P1-2 第 32 批（S31 后续）
> 日期：2026-12-04
> 基线：`776a57e`（S31）

## 一、问题

`BuildFacadeTrim` 的勒脚段有两条路径：

```csharp
if (hasPlinth && !visualFromAsset) { /* 正面拆 F1/F2 + B/L/R，共 5 */ }
else if (hasPlinth)                { /* 整段 F/B/L/R，共 4 */ }
```

教学楼调用 `hasPlinth=true, visualFromAsset=true`，于是 **else-if 仍然执行**：
S11 已把 5 段勒脚做进 `teach_canopy.glb`，代码又补了 4 段，且正面那段
横跨整个门洞（旧注释却写着「代码不再重复建」）。

实测审计树：`PlinthBand_*` = **Teach_F/B/L/R 4 + Dorm_F1/F2/B/L/R 5 = 9**，
与 AUD-423 旧文案「宿舍 5 + 食堂 4」并不一致（食堂实际 `hasPlinth=false`）。

## 二、修改

- `src/CampusSpike.cs`：删除整个 `else if (hasPlinth)` 分支；
  `visualFromAsset=true` 时不再生成任何代码勒脚。宿舍 5 段路径不变。
- `src/Audit/SceneWiringAudit.cs` **AUD-423 改判**：
  - 旧：`CountByPrefix("PlinthBand_") == 9`；
  - 新：代码段 `== 5`（宿舍）**且** `Teach1F_ShellCanopy` 在位
    （教学楼勒脚由资产承担）。
  - 与 AUD-421/422/430 对教学楼女儿墙/压顶的改判同口径，不是放宽。

## 三、数字与门禁

- `CampusSpike.cs`：91 → **87**；全局 codegeom：103 → **99**
  （`CampusSpike 87 / ClassroomPilot 11 / PlayerAvatar 1`）。
- 教学楼门洞前不再有一道代码勒脚；`teach_canopy` 的 F1/F2 分段保留。
- `dotnet build` 0 error；`dotnet test` 605/605；
  `SPIKE_PASS built=1713`、`DORM2F_WALK 4/4`、`P1A_PASS checks=1096`；
  `--audit` `checks=219 na=1 failures=0 groups=48/48`；
  `check_no_code_geom` `hits=99 baseline=99`。

## 四、风险 / 备注

1. **视觉变化**：教学楼正面门洞处少了一道横跨的代码条，属于去重/修正；
   资产勒脚的位置（`teach_canopy` plinth F1/F2）与宿舍口径一致。
2. **未做像素 A/B**：该件在教学楼正面贴地、被台阶/门廊遮挡，且属于删除
   重复件；以资产网格存在性 + 审计改判 + P1a 行走作为验收。
3. 排查时临时加过 `AUD423_DEBUG` 打印，已还原，未入库。
