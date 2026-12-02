"""S09 教学楼外壳资产验收：窗洞坐标（资产 vs 代码）+ 包围盒合成（工单口径）。

用法（系统 Python，纯解析 GLB，不需要 Blender）：

    python art/tools/verify_teach.py \
        --models assets/art/models/teach \
        --openings art/src/teach/teach_openings.json

做三件事：
1. 逐个开洞在 glb 里**射线实测**：洞中心沿墙法向打进去必须空；
   洞边外 6 cm 四个点必须命中墙体（证明洞在该坐标、该尺寸真存在）；
2. 用各件的 pivot（= build_teach.py 的落位偏移）把 glb 包围盒换回教学楼局部坐标，
   合成四面墙包络，对 x[-26,-2] / z[-66,-54] / y[0,16.2] ±1 cm；
3. 打印可贴进 S09-report.md 的窗口坐标表与结论行。
"""
from __future__ import annotations

import argparse
import json
import os
import struct
import sys

import numpy as np

# 各 glb 的 pivot（build_teach.py set_pivot 的同一组数，单位 m，教学楼局部坐标）
PIVOT = {
    "teach_shell_south": (-14.0, 0.0, -54.146),
    "teach_shell_north": (-14.0, 0.0, -65.85),
    "teach_shell_east": (-2.146, 0.0, -60.0),
    "teach_shell_west": (-25.854, 0.0, -60.0),
    "teach_slab_edges": (-14.0, 2.99, -60.0),
    "teach_canopy": (-14.0, 0.0, -58.62),
}

# 墙法向（局部坐标单位向量）、外包方向、墙厚区间
WALL_AXIS = {
    "south": (2, +1.0, (-54.3, -54.0)),
    "north": (2, -1.0, (-66.0, -65.7)),
    "east": (0, +1.0, (-2.3, -2.0)),
    "west": (0, -1.0, (-26.0, -25.7)),
}

ENVELOPE = (-26.0, -2.0, 0.0, 16.2, -66.0, -54.0)   # x0,x1,y0,y1,z0,z1


def load_glb(path: str):
    with open(path, "rb") as fh:
        data = fh.read()
    if struct.unpack("<I", data[:4])[0] != 0x46546C67:
        raise ValueError("不是 GLB")
    off, gltf, bin_chunk = 12, None, b""
    while off + 8 <= len(data):
        clen, ctype = struct.unpack("<II", data[off:off + 8])
        off += 8
        chunk = data[off:off + clen]
        off += clen
        if ctype == 0x4E4F534A:
            gltf = json.loads(chunk.decode("utf-8"))
        elif ctype == 0x004E4942:
            bin_chunk = chunk
    return gltf, bin_chunk


def read_accessor(gltf, bin_chunk, idx):
    acc = gltf["accessors"][idx]
    bv = gltf["bufferViews"][acc["bufferView"]]
    start = bv.get("byteOffset", 0) + acc.get("byteOffset", 0)
    ncomp = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[acc["type"]]
    dtype = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[acc["componentType"]]
    count = acc["count"]
    arr = np.frombuffer(bin_chunk, dtype=dtype, count=count * ncomp, offset=start)
    return arr.reshape(count, ncomp) if ncomp > 1 else arr


def mesh_triangles(gltf, bin_chunk):
    """返回 (tri (T,3,3) float64, bbox min/max)，合并所有 primitive。"""
    root = gltf["scenes"][gltf.get("scene", 0)]["nodes"][0]
    node = gltf["nodes"][root]
    mesh = gltf["meshes"][node["mesh"]]
    tris, los, his = [], [], []
    for prim in mesh["primitives"]:
        pos = read_accessor(gltf, bin_chunk, prim["attributes"]["POSITION"]).astype(np.float64)
        if "indices" in prim:
            idx = read_accessor(gltf, bin_chunk, prim["indices"]).astype(np.int64)
        else:
            idx = np.arange(len(pos), dtype=np.int64)
        tris.append(pos[idx].reshape(-1, 3, 3))
        los.append(pos.min(axis=0))
        his.append(pos.max(axis=0))
    return np.concatenate(tris, axis=0), np.min(los, axis=0), np.max(his, axis=0)


def ray_hits(tri, origin, direction, t_max=2.0):
    """Möller–Trumbore，返回命中次数（t<=t_max）。"""
    v0, v1, v2 = tri[:, 0], tri[:, 1], tri[:, 2]
    e1 = v1 - v0
    e2 = v2 - v0
    p = np.cross(direction, e2)
    det = np.einsum("ij,ij->i", e1, p)
    ok = np.abs(det) > 1e-12
    inv = np.zeros_like(det)
    inv[ok] = 1.0 / det[ok]
    tvec = origin - v0
    u = np.einsum("ij,ij->i", tvec, p) * inv
    q = np.cross(tvec, e1)
    v = (q @ direction) * inv
    t = np.einsum("ij,ij->i", e2, q) * inv
    hit = ok & (u >= 0.0) & (v >= 0.0) & (u + v <= 1.0) & (t > 1e-6) & (t <= t_max)
    return int(hit.sum())


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--models", required=True)
    ap.add_argument("--openings", required=True)
    args = ap.parse_args()

    with open(args.openings, encoding="utf-8") as fh:
        openings = json.load(fh)["openings"]

    tris = {}
    for stem in PIVOT:
        g, b = load_glb(os.path.join(args.models, stem + ".glb"))
        t, mn, mx = mesh_triangles(g, b)
        tris[stem] = (t, mn, mx)

    fails = []
    rows = []
    edge_off = 0.06
    for op in openings:
        stem = "teach_shell_" + op["wall"]
        t, mn, mx = tris[stem]
        px, py, pz = PIVOT[stem]
        wall = op["wall"]
        if wall == "south":
            axis, out = 2, +1.0
            local = np.array([op["cx"], op["cy"], -54.0])
            u_ax, v_ax = 0, 1
        elif wall == "north":
            axis, out = 2, -1.0
            local = np.array([op["cx"], op["cy"], -66.0])
            u_ax, v_ax = 0, 1
        elif wall == "east":
            axis, out = 0, +1.0
            local = np.array([-2.0, op["cy"], op["cx"]])
            u_ax, v_ax = 2, 1
        else:  # west
            axis, out = 0, -1.0
            local = np.array([-26.0, op["cy"], op["cx"]])
            u_ax, v_ax = 2, 1
        n = np.zeros(3)
        n[axis] = out
        c = local - np.array([px, py, pz])
        half = (op["w"] / 2, op["h"] / 2)

        def cast(point):
            return ray_hits(t, point + n * 1.0, -n)

        center_hits = cast(c)
        probes = []
        for du, dv in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = c.copy()
            q[u_ax] += du * (half[0] + edge_off)
            q[v_ax] += dv * (half[1] + edge_off)
            # 探针必须还落在墙面范围内（窗洞贴角时外侧探针会打空）
            ql = q + np.array([px, py, pz])
            if wall in ("east", "west"):
                if not (-66.0 <= ql[2] <= -54.0):
                    continue
            else:
                if not (-26.0 <= ql[0] <= -2.0):
                    continue
            if not (0.0 <= ql[1] <= 16.2):
                continue
            probes.append(cast(q))
        ok = center_hits == 0 and len(probes) >= 3 and all(h >= 1 for h in probes)
        rows.append((op, center_hits, probes, ok))
        if not ok:
            fails.append((op, center_hits, probes))

    # ── 包围盒合成 ────────────────────────────────────────────────
    lo = np.full(3, np.inf)
    hi = np.full(3, -np.inf)
    for stem in ("teach_shell_south", "teach_shell_east", "teach_shell_west", "teach_shell_north"):
        _, mn, mx = tris[stem]
        p = np.array(PIVOT[stem])
        lo = np.minimum(lo, mn + p)
        hi = np.maximum(hi, mx + p)
    ex = np.array(ENVELOPE, dtype=float)
    env_lo, env_hi = ex[[0, 2, 4]], ex[[1, 3, 5]]
    dev = np.maximum(np.abs(lo - env_lo), np.abs(hi - env_hi))
    env_ok = bool(np.all(dev <= 0.01))

    # ── 输出 ─────────────────────────────────────────────────────
    print("== 窗洞射线实测（资产 glb vs 代码坐标）==")
    by_wall = {}
    for op, ch, pr, ok in rows:
        by_wall.setdefault(op["wall"], []).append((op, ch, pr, ok))
    for wall in ("south", "east", "west"):
        items = by_wall.get(wall, [])
        bad = [r for r in items if not r[3]]
        print(f"{wall}: n={len(items)} 洞心命中={sum(r[1] for r in items)} "
              f"边界探针命中={sum(sum(r[2]) for r in items)} 失败={len(bad)}")
    door = [r for r in rows if r[0]["kind"] == "door"]
    print(f"door: n={len(door)} 失败={sum(1 for r in door if not r[3])}")

    print("\n== 南立面窗阵坐标（局部 m，代码 teachSouthX × teachFloors）==")
    print("| 列 x | " + " | ".join(f"{y:g}" for y in (2.4, 5.5, 8.6, 11.7, 14.8)) + " |")
    print("|---|---|---|---|---|---|")
    for x in (-24.6, -22, -19.4, -16.8, -14, -11.4, -8.6, -6, -3.4):
        cells = []
        for y in (2.4, 5.5, 8.6, 11.7, 14.8):
            if abs(x + 14) < 0.01 and abs(y - 2.4) < 0.01:
                cells.append("门洞")
            else:
                cells.append(f"({x:g}, {y:g})")
        print(f"| {x:g} | " + " | ".join(cells) + " |")

    print("\n== 包围盒合成（四面墙，局部 m）==")
    print(f"实测 x[{lo[0]:.4f},{hi[0]:.4f}] y[{lo[1]:.4f},{hi[1]:.4f}] z[{lo[2]:.4f},{hi[2]:.4f}]")
    print(f"设计 x[-26,-2] y[0,16.2] z[-66,-54]  最大偏差 {dev.max() * 1000:.1f} mm  "
          f"{'PASS' if env_ok else 'FAIL'}")

    print("\n== 结论 ==")
    print(f"开窗 FAIL={len(fails)}  包络 FAIL={'0' if env_ok else '1'}")
    if fails:
        for op, ch, pr in fails[:10]:
            print("  FAIL", op, "center_hits", ch, "probes", pr)
    print("VERIFY_RESULT " + ("PASS" if (not fails and env_ok) else "FAIL"))
    return 0 if (not fails and env_ok) else 1


if __name__ == "__main__":
    sys.exit(main())
