"""主角身体图集「上衣区重绘」（资产级返工，2026-12-19 外观审查 P2）：

    python art/tools/rework_hero_blouse_atlas.py --src <原始 ai_hero_v4_basecolor.jpg> [--out <输出 jpg>]

背景：
- `hero_body` 图元（92,450 三角）的白/藏青补丁是从图集 `ai_hero_v4_basecolor.jpg`(2048²) 上
  Tripo 生成出来的拼贴色块，边缘沿 UV 岛界/三角边走，第三人称背影读作「白/深蓝锯齿补丁」；
- 纹理侧高斯柔化无效（边界是 UV 岛界硬边），只能按 3D 位置整块重绘。

做法：
1. 把 hero_body 全部三角形光栅化回图集空间（UV 跨 0/1 先按最短弧 unwrap），得到每像素 3D 位置；
   同一像素被「不同分类」的三角形覆盖记 conflict（Tripo 图集存在跨部件 texel 复用），不重绘。
2. 分类：
   - K 保留带：前襟拉链中线（x<-0.03 且 |z-CZ+0.01|<=0.012，y∈[0.80,1.30)），保留原藏青细线；
   - G 上衣区：0.77 <= y <= 1.43；
   - N 其余：裤/鞋/腰（y<0.77），不碰；
   - 背包分量：按顶点索引并查集求连通分量（219 个），中位 x >= 0.115 且排除肩部
     (中位 y>=1.20 且中位 x<0.16) 的小块（肩带/带扣，随上衣一起刷白）→ 保护不动。
3. 重绘 G 中明度 <0.55 的深/中色像素：新色 = white_ref * clamp(lum/L0, 0.62, 1.12)，
   white_ref = 上衣区白色像素 RGB 中位数（≈[192,212,240]），L0 = 深色像素明度中位数（≈0.153），
   保留褶皱明暗；保护分类边界 8px 内的 G 像素不重绘（防图集相邻岛串色）。
4. 未光栅化到的岛内缝隙：把「重绘/不重绘」决策按 4 邻域多数外扩 <=6px 补齐。
5. JPEG quality=95, subsampling=0 写回。

已知残留（图集 texel 跨部件复用，未重 UV 无法消除）：
- 背包接缝零星白点、包右下小块藏青残片；肩带整体变白（与白上衣一致）。
原图可 `git show <rework 前的提交>:assets/art/models/avatar/ai_hero_v4_basecolor.jpg` 取回。
"""
import argparse
import json
import struct
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent.parent
GLB = ROOT / "assets" / "art" / "models" / "avatar" / "ai_hero_v4_hq.glb"
TEX = ROOT / "assets" / "art" / "models" / "avatar" / "ai_hero_v4_basecolor.jpg"

CZ = 0.013
Y_HEM = 0.77
Y_TOP = 1.43
L_WHITE = 0.55
L_REPAINT_DARK = 0.35
L_WHITE_KEEP = 0.62


def rd(j, b, ai):
    a = j["accessors"][ai]
    bv = j["bufferViews"][a["bufferView"]]
    off = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    n = a["count"]
    nc = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    ct = {5126: "f", 5123: "H", 5125: "I", 5121: "B", 5120: "b"}[a["componentType"]]
    sz = struct.calcsize(ct)
    st = bv.get("byteStride", sz * nc)
    return np.array([struct.unpack_from("<" + ct * nc, b, off + i * st) for i in range(n)])


def tri_class(c):
    x, y, z = c
    if 0.80 <= y < 1.30 and x < -0.03 and abs(z - CZ + 0.01) <= 0.012:
        return 2
    if Y_HEM <= y <= Y_TOP:
        return 1
    return 0


def unwrap(a, b, c):
    def d(x, ref):
        return x + np.round((ref - x))
    return a, d(b, a), d(c, a)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--glb", default=str(GLB))
    ap.add_argument("--src", default=str(TEX), help="输入图集（应是重绘前的原始版本）")
    ap.add_argument("--out", default=str(TEX), help="输出图集路径（默认覆盖仓库内图集）")
    ap.add_argument("--debug-dir", default="", help="可选：输出调试图（绿=重绘 红=冲突 蓝=保护）的目录")
    args = ap.parse_args()

    d = Path(args.glb).read_bytes()
    clen, _ = struct.unpack("<II", d[12:20])
    j = json.loads(d[20:20 + clen])
    boff = 20 + clen
    blen, _ = struct.unpack("<II", d[boff:boff + 8])
    b = d[boff + 8:boff + 8 + blen]
    for m in j["meshes"]:
        for pr in m["primitives"]:
            if j["materials"][pr["material"]]["name"] != "hero_body":
                continue
            P = rd(j, b, pr["attributes"]["POSITION"]).astype(np.float32)
            UV = rd(j, b, pr["attributes"]["TEXCOORD_0"]).astype(np.float32)
            I = rd(j, b, pr["indices"]).astype(np.int64).reshape(-1, 3)

    # ---- 连通分量（按顶点索引并查集）：识别背包主体并保护 ----
    nv = len(P)
    parent = np.arange(nv)

    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a

    for t in I:
        r0, r1, r2 = find(int(t[0])), find(int(t[1])), find(int(t[2]))
        if r1 != r0:
            parent[r1] = r0
        r2 = find(int(t[2]))
        r0 = find(int(t[0]))
        if r2 != r0:
            parent[r2] = r0
    roots = np.array([find(i) for i in range(nv)])
    tr_root = roots[I[:, 0]]
    prot_roots = set()
    for r in np.unique(tr_root):
        s = tr_root == r
        Pc0 = P[I[s]].reshape(-1, 3)
        medx = float(np.median(Pc0[:, 0]))
        medy = float(np.median(Pc0[:, 1]))
        if medx >= 0.115 and not (medy >= 1.20 and medx < 0.16):
            prot_roots.add(r)
    tri_prot = np.isin(tr_root, list(prot_roots))
    print("components %d, protected(backpack) %d tris %d" % (
        len(np.unique(tr_root)), len(prot_roots), int(tri_prot.sum())))

    im = Image.open(args.src).convert("RGB")
    W, H = im.size
    orig = np.asarray(im).astype(np.float32)

    cls = np.full((H, W), -1, np.int8)
    conflict = np.zeros((H, W), bool)
    for t in range(len(I)):
        i0, i1, i2 = I[t]
        k = 0 if tri_prot[t] else tri_class(P[I[t]].mean(0))
        ux0, ux1, ux2 = unwrap(float(UV[i0, 0]), float(UV[i1, 0]), float(UV[i2, 0]))
        vy0, vy1, vy2 = unwrap(float(UV[i0, 1]), float(UV[i1, 1]), float(UV[i2, 1]))
        x0, x1, x2 = ux0 * W, ux1 * W, ux2 * W
        y0, y1, y2 = vy0 * H, vy1 * H, vy2 * H
        den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        if abs(den) < 1e-9:
            continue
        xmin = int(np.floor(min(x0, x1, x2)))
        xmax = int(np.ceil(max(x0, x1, x2)))
        ymin = int(np.floor(min(y0, y1, y2)))
        ymax = int(np.ceil(max(y0, y1, y2)))
        if xmax - xmin > W // 2 or ymax - ymin > H // 2:
            continue
        gx = np.arange(xmin, xmax + 1) + 0.5
        gy = np.arange(ymin, ymax + 1) + 0.5
        XX, YY = np.meshgrid(gx, gy)
        w0 = ((y1 - y2) * (XX - x2) + (x2 - x1) * (YY - y2)) / den
        w1 = ((y2 - y0) * (XX - x2) + (x0 - x2) * (YY - y2)) / den
        w2 = 1.0 - w0 - w1
        ins = (w0 >= -0.02) & (w1 >= -0.02) & (w2 >= -0.02)
        if not ins.any():
            continue
        ix = (np.arange(xmin, xmax + 1) % W).astype(int)
        iy = (np.arange(ymin, ymax + 1) % H).astype(int)
        sl = np.ix_(iy, ix)
        sub = cls[sl]
        conf = conflict[sl]
        prev = sub[ins]
        sub[ins] = np.where((prev == -1) | (prev == k), k, prev).astype(np.int8)
        conf[ins] = conf[ins] | ((prev != -1) & (prev != k))
        cls[sl] = sub
        conflict[sl] = conf

    covered = cls >= 0
    print("covered %.4f  conflict %.4f" % (covered.mean(), conflict.mean()))

    lum = orig.mean(2) / 255.0
    # 保护带边界 8px 内不重绘：避免图集里背包岛边上被重绘的相邻 texel 经双线性/mip 渗进背包缝隙
    prot_px = ((cls == 0) & ~conflict).astype(np.int16)
    near_prot = np.zeros((H, W), bool)
    for _ in range(8):
        acc = np.zeros((H, W), np.int16)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            acc += np.roll(prot_px, (dy, dx), axis=(0, 1))
        near_prot |= acc > 0
        prot_px = prot_px | (acc > 0).astype(np.int16)
    g_ok = (cls == 1) & ~conflict & ~near_prot
    wref = np.median(orig[g_ok & (lum > L_WHITE_KEEP)], axis=0)
    L0 = float(np.median(lum[g_ok & (lum < L_REPAINT_DARK)]))
    print("white_ref", wref.round(1).tolist(), "L0 %.3f" % L0)

    out = orig.copy()
    repaint = g_ok & (lum < L_WHITE)
    print("repaint px (covered only) %d (%.1f%% atlas)" % (repaint.sum(), 100.0 * repaint.mean()))

    # 未光栅化到的岛内缝隙：按 4 邻域多数把「重绘/不重绘」决策外扩 <=6px（需 3 面以上支持）
    decided = covered.copy()
    paint_all = repaint.copy()
    for _ in range(6):
        cnt1 = np.zeros((H, W), np.int16)
        cnt0 = np.zeros((H, W), np.int16)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            cnt1 += np.roll(paint_all, (dy, dx), axis=(0, 1))
            cnt0 += np.roll(decided & ~paint_all, (dy, dx), axis=(0, 1))
        und = ~decided
        g1 = und & (cnt1 >= 3) & (cnt1 >= cnt0)
        g0 = und & (cnt0 > 0) & ~g1
        paint_all |= g1
        decided |= g1 | g0
    print("grown px", int(paint_all.sum() - repaint.sum()))

    s = np.clip(lum / L0, 0.62, 1.12)
    out[paint_all] = np.clip(wref[None, :] * s[paint_all, None], 0, 255)
    repaint = paint_all

    res = Image.fromarray(np.clip(out + 0.5, 0, 255).astype(np.uint8), "RGB")
    res.save(args.out, quality=95, subsampling=0)
    print("REWORK_WRITTEN", args.out)

    if args.debug_dir:
        dd = Path(args.debug_dir)
        dd.mkdir(parents=True, exist_ok=True)
        dbg = (orig * 0.25).astype(np.uint8)
        dbg[repaint] = [0, 220, 0]
        dbg[(cls == 1) & conflict & (lum < L_WHITE)] = [255, 0, 0]
        dbg[(cls == 0) & ~conflict & covered] = (
            dbg[(cls == 0) & ~conflict & covered] * 0.5 + np.array([0, 0, 120])).astype(np.uint8)
        Image.fromarray(dbg).resize((900, 900)).save(dd / "hero_atlas_rework_debug.png")
        print("debug written")


if __name__ == "__main__":
    main()