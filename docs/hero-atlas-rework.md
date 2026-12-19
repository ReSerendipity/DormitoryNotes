# 主角身体图集上衣区重绘（2026-12-19 外观审查 P2「背包色块锯齿」资产级返工）

## 问题

`hero_body` 图元（92,450 三角）的白/藏青补丁是 Tripo 从 `assets/art/models/avatar/ai_hero_v4_basecolor.jpg`（2048²）
生成的拼贴色块；补丁边沿 UV 岛界 / 三角边走，第三人称背影读作「白/深蓝锯齿补丁」（袖子楔形、肩带斜条、胸口花斑）。
纹理侧高斯柔化实测无效（sigma 9 / 18 的 masked blur 只让阶梯边略圆），因为边界是 UV 岛界硬边。

## 处理

脚本：`art/tools/rework_hero_blouse_atlas.py`（纯 Python 复跑；输出与仓库内图集 **逐字节一致**，md5 `f804fa3f697f0b135931520dd3702889`）

```bash
# 原始图集可从 git 历史取回：
git show 9204c70:assets/art/models/avatar/ai_hero_v4_basecolor.jpg > orig.jpg
python art/tools/rework_hero_blouse_atlas.py --src orig.jpg          # 默认 --out 覆盖仓库图集
```

1. **3D 光栅化回图集**：UV 跨 0/1 先按最短弧 unwrap，得到每像素 3D 位置（覆盖率 57.8%）。
   同一像素被不同分类三角形覆盖记 conflict（7.5%，Tripo 图集存在跨部件 texel 复用），不重绘。
2. **分类**：
   - K 保留带：前襟拉链中线（`x<-0.03` 且 `|z-CZ+0.01|<=0.012`，y∈[0.80,1.30)）→ 保留原藏青细线；
   - G 上衣区：`0.77 <= y <= 1.43`；
   - N 其余：裤 / 鞋 / 腰（y<0.77）→ 不碰；
   - 背包主体：顶点索引并查集的连通分量（219 个）中位 x≥0.115 且排除肩部小块（中位 y≥1.20 且中位 x<0.16，
     即肩带 / 带扣，随上衣一起刷白）→ 保护 48 个分量 / 19,434 三角。
3. **重绘**：G 内 `lum<0.55` 的深/中色像素 → `white_ref * clamp(lum/L0, 0.62, 1.12)`，
   `white_ref≈[192,212,240]`（上衣区白色像素 RGB 中位数）、`L0≈0.153`（深色像素明度中位数），保留褶皱明暗；
   保护分类边界 8px 内不重绘（防图集相邻岛经双线性 / mip 串色）。
4. **缝隙补齐**：未光栅化到的岛内缝隙按 4 邻域多数外扩 ≤6px。
5. 导出 JPEG quality=95 / subsampling=0。

## 结果

- 上衣 / 袖子变干净白色；前襟保留藏青拉链中线，领口下留细藏青边；裤子 / 鞋完好；背包主体藏青保留。
- 共用同一图集的具名 NPC 制服（`NpcRiggedVisual` 乘色）也随之变干净（此前白/藏青补丁会被乘色成脏花）。
- **已知残留**（图集 texel 跨部件复用，未重 UV 无法彻底消除）：背包接缝零星白点、包右下小块藏青残片；
  肩带整体变白（与白上衣一致）。

## 验证

- `--hero-closeup-shot`（6 张：front / three-quarter / side / back / backpack / full-body）
- `--p2w-shot`（NPC 制服）、`--p9-shot`、`--parity-shot`、`--s21-shot`、`--p1lib-shot` 全套复拍
- 全量回归：SPIKE_PASS / DORM2F_WALK 4/4 / P1A_PASS checks=1331 / SCENE_AUDIT_PASS 221·0 / xUnit 772 / CHECK_NO_CODE_GEOM 44·44