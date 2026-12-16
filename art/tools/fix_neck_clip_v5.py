"""修 v5 颈部穿模：把新头「领口以下」的颈柱径向收细，让它缩进身体领口内缘（r=0.065）里。

只动 hero_head，且只动 r<0.105 的颈柱（发丝在 r>0.105，完全不动），
收细量随高度在 1.388（满）→1.430（零）之间过渡，所以露在领口外的脖子形状不变。

用法：
  python art/tools/fix_neck_clip_v5.py --dry-run
  python art/tools/fix_neck_clip_v5.py 0.26
"""
from __future__ import annotations

import json
import math
import shutil
import struct
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"

CX, CZ = -0.016, 0.013
Y_FULL = 1.388     # 这个高度以下收满
Y_ZERO = 1.430     # 这个高度以上不动
R_CORE = 0.075     # 颈柱：以下全收
R_EDGE = 0.105     # 发丝：以上不动


def load(path: Path):
    d = path.read_bytes()
    ln = struct.unpack_from("<I", d, 8)[0]
    off = 12
    js = bn = None
    while off < ln:
        cl, ct = struct.unpack_from("<II", d, off)
        if ct == 0x4E4F534A:
            js = json.loads(d[off + 8:off + 8 + cl].decode("utf-8"))
        elif ct == 0x004E4942:
            bn = bytearray(d[off + 8:off + 8 + cl])
        off += 8 + cl
    return js, bn


def write(path: Path, gltf, binc):
    js = json.dumps(gltf, separators=(",", ":")).encode("utf-8")
    js += b" " * ((4 - len(js) % 4) % 4)
    bc = bytes(binc) + b"\x00" * ((4 - len(binc) % 4) % 4)
    total = 12 + 8 + len(js) + 8 + len(bc)
    out = bytearray()
    out += struct.pack("<III", 0x46546C67, 2, total)
    out += struct.pack("<II", len(js), 0x4E4F534A) + js
    out += struct.pack("<II", len(bc), 0x004E4942) + bc
    path.write_bytes(out)


def view(g, b, idx):
    a = g["accessors"][idx]
    bv = g["bufferViews"][a["bufferView"]]
    st = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    nc = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    fmt = {5126: "f", 5123: "H", 5125: "I", 5121: "B"}[a["componentType"]]
    size = struct.calcsize(fmt)
    stride = bv.get("byteStride") or size * nc
    return st, a["count"], nc, fmt, size, stride


def read3(g, b, idx):
    st, n, nc, fmt, sz, stride = view(g, b, idx)
    return [list(struct.unpack_from("<" + fmt * nc, b, st + i * stride)) for i in range(n)]


def write3(g, b, idx, vals):
    st, n, nc, fmt, sz, stride = view(g, b, idx)
    for i, v in enumerate(vals):
        struct.pack_into("<" + fmt * nc, b, st + i * stride, *v)


def ss(a, b, x):
    if x <= a:
        return 0.0
    if x >= b:
        return 1.0
    t = (x - a) / (b - a)
    return t * t * (3 - 2 * t)


def main():
    k = 0.26
    for a in sys.argv[1:]:
        if not a.startswith("-"):
            k = float(a)
    dry = "--dry-run" in sys.argv
    g, b = load(GLB)
    prim = None
    for mesh in g["meshes"]:
        for p in mesh["primitives"]:
            if g["materials"][p["material"]]["name"] == "hero_head":
                prim = p
    pos_idx = prim["attributes"]["POSITION"]
    pos = read3(g, b, pos_idx)

    before = {}
    for y0 in (1.37, 1.38, 1.39, 1.40, 1.41):
        sel = [p for p in pos if abs(p[1] - y0) < 0.005 and math.hypot(p[0] - CX, p[2] - CZ) < 0.105]
        if sel:
            rs = sorted(math.hypot(p[0] - CX, p[2] - CZ) for p in sel)
            before[y0] = (len(sel), rs[len(rs) // 2], rs[-1])
    print("NECK_CLIP before " + " ".join(f"{y}:n={v[0]},med={v[1]:.4f},max={v[2]:.4f}" for y, v in before.items()))
    hit = 0
    for p in pos:
        r = math.hypot(p[0] - CX, p[2] - CZ)
        if r < R_EDGE:
            ty = 1.0 - ss(Y_FULL, Y_ZERO, p[1])
            tr = 1.0 - ss(R_CORE, R_EDGE, r)
            if ty * tr > 0.02:
                hit += 1
    print(f"NECK_CLIP scope k={k:.2f} verts={hit}/{len(pos)}")
    if dry:
        return
    new = []
    for p in pos:
        r = math.hypot(p[0] - CX, p[2] - CZ)
        ty = 1.0 - ss(Y_FULL, Y_ZERO, p[1])
        tr = 1.0 - ss(R_CORE, R_EDGE, r)
        f = 1.0 - k * ty * tr
        new.append([CX + (p[0] - CX) * f, p[1], CZ + (p[2] - CZ) * f])
    write3(g, b, pos_idx, new)

    if "NORMAL" in prim["attributes"]:
        nrm = read3(g, b, prim["attributes"]["NORMAL"])
        out = []
        for i, n in enumerate(nrm):
            r = math.hypot(pos[i][0] - CX, pos[i][2] - CZ)
            ty = 1.0 - ss(Y_FULL, Y_ZERO, pos[i][1])
            tr = 1.0 - ss(R_CORE, R_EDGE, r)
            f = 1.0 - k * ty * tr
            nx, nz = n[0] / max(f, 1e-3), n[2] / max(f, 1e-3)
            ln = math.sqrt(nx * nx + n[1] * n[1] + nz * nz) or 1.0
            out.append([nx / ln, n[1] / ln, nz / ln])
        write3(g, b, prim["attributes"]["NORMAL"], out)

    acc = g["accessors"][pos_idx]
    acc["min"] = [min(p[0] for p in new), min(p[1] for p in new), min(p[2] for p in new)]
    acc["max"] = [max(p[0] for p in new), max(p[1] for p in new), max(p[2] for p in new)]
    bak = GLB.with_suffix(".glb.bakneck")
    if not bak.exists():
        shutil.copy2(GLB, bak)
    write(GLB, g, b)
    after = {}
    for y0 in (1.37, 1.38, 1.39, 1.40, 1.41):
        sel = [p for p in new if abs(p[1] - y0) < 0.005 and math.hypot(p[0] - CX, p[2] - CZ) < 0.105]
        if sel:
            rs = sorted(math.hypot(p[0] - CX, p[2] - CZ) for p in sel)
            after[y0] = (len(sel), rs[len(rs) // 2], rs[-1])
    print("NECK_CLIP after  " + " ".join(f"{y}:n={v[0]},med={v[1]:.4f},max={v[2]:.4f}" for y, v in after.items()))


if __name__ == "__main__":
    main()