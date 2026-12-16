"""把 v4 主角头部表面的「两侧发量」收窄，脸中线不动（让颈段和下颌露出来、脑袋不再显大）。

只动 hero_head：按 |z|（左右方向）做 smoothstep 权重，越靠外收得越多；
脸中线附近（|z| < Z_FULL）完全不动，所以五官不变形。

用法：
  python art/tools/slim_hero_hair_v4.py --dry-run
  python art/tools/slim_hero_hair_v4.py 0.12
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

Z_FULL = 0.070     # |z| 以内不动
Z_MAX = 0.126      # |z| 以外收满
CZ = 0.0005        # 头轴 z 中心


def load_glb(path: Path):
    data = path.read_bytes()
    _, _, length = struct.unpack_from("<III", data, 0)
    off = 12
    js = bn = None
    while off < length:
        clen, ctype = struct.unpack_from("<II", data, off)
        payload = data[off + 8:off + 8 + clen]
        if ctype == 0x4E4F534A:
            js = json.loads(payload.decode("utf-8"))
        elif ctype == 0x004E4942:
            bn = bytearray(payload)
        off += 8 + clen
    return js, bn


def write_glb(path: Path, gltf: dict, binc: bytes):
    js = json.dumps(gltf, separators=(",", ":")).encode("utf-8")
    js += b" " * ((4 - len(js) % 4) % 4)
    bc = bytes(binc) + b"\x00" * ((4 - len(binc) % 4) % 4)
    total = 12 + 8 + len(js) + 8 + len(bc)
    out = bytearray()
    out += struct.pack("<III", 0x46546C67, 2, total)
    out += struct.pack("<II", len(js), 0x4E4F534A) + js
    out += struct.pack("<II", len(bc), 0x004E4942) + bc
    path.write_bytes(out)


def view(gltf, binc, idx):
    a = gltf["accessors"][idx]
    bv = gltf["bufferViews"][a["bufferView"]]
    start = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    ncomp = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    fmt = {5126: "f", 5123: "H", 5125: "I", 5121: "B"}[a["componentType"]]
    size = struct.calcsize(fmt)
    stride = bv.get("byteStride") or size * ncomp
    return start, a["count"], ncomp, fmt, size, stride


def read3(gltf, binc, idx):
    s, n, nc, fmt, sz, st = view(gltf, binc, idx)
    return [list(struct.unpack_from("<" + fmt * nc, binc, s + i * st)) for i in range(n)]


def write3(gltf, binc, idx, vals):
    s, n, nc, fmt, sz, st = view(gltf, binc, idx)
    for i, v in enumerate(vals):
        struct.pack_into("<" + fmt * nc, binc, s + i * st, *v)


def smoothstep(a, b, x):
    if x <= a:
        return 0.0
    if x >= b:
        return 1.0
    t = (x - a) / (b - a)
    return t * t * (3.0 - 2.0 * t)


def main():
    k = 0.12
    for a in sys.argv[1:]:
        if not a.startswith("-"):
            k = float(a)
    dry = "--dry-run" in sys.argv
    gltf, binc = load_glb(GLB)
    prim = None
    for mesh in gltf["meshes"]:
        for p in mesh["primitives"]:
            name = gltf["materials"][p["material"]]["name"] if "material" in p else ""
            if name == "hero_head":
                prim = p
    if prim is None:
        raise SystemExit("SLIM_FAIL hero_head not found")
    pos_idx = prim["attributes"]["POSITION"]
    pos = read3(gltf, binc, pos_idx)

    widths = {}
    for y0 in (1.44, 1.47, 1.50, 1.53):
        sel = [p for p in pos if abs(p[1] - y0) < 0.012]
        if sel:
            widths[y0] = max(p[2] for p in sel) - min(p[2] for p in sel)
    hit = sum(1 for p in pos if abs(p[2] - CZ) > Z_FULL)
    print(f"SLIM_SCOPE k={k:.3f} verts_outside={hit}/{len(pos)}")
    print(f"SLIM_WIDTH_BEFORE " + " ".join(f"{y}:{w:.3f}" for y, w in widths.items()))
    if dry:
        print("SLIM_DRY_RUN ok")
        return

    new = []
    for p in pos:
        d = abs(p[2] - CZ)
        t = smoothstep(Z_FULL, Z_MAX, d)
        f = 1.0 - k * t
        z = CZ + (p[2] - CZ) * f
        new.append([p[0], p[1], z])
    write3(gltf, binc, pos_idx, new)

    if "NORMAL" in prim["attributes"]:
        nrm = read3(gltf, binc, prim["attributes"]["NORMAL"])
        out = []
        for i, n in enumerate(nrm):
            d = abs(pos[i][2] - CZ)
            t = smoothstep(Z_FULL, Z_MAX, d)
            f = 1.0 - k * t
            nz = n[2] / max(f, 1e-3)
            ln = math.sqrt(n[0] ** 2 + n[1] ** 2 + nz ** 2) or 1.0
            out.append([n[0] / ln, n[1] / ln, nz / ln])
        write3(gltf, binc, prim["attributes"]["NORMAL"], out)

    acc = gltf["accessors"][pos_idx]
    acc["min"] = [min(p[0] for p in new), min(p[1] for p in new), min(p[2] for p in new)]
    acc["max"] = [max(p[0] for p in new), max(p[1] for p in new), max(p[2] for p in new)]
    bak = GLB.with_suffix(".glb.bak3")
    if not bak.exists():
        shutil.copy2(GLB, bak)
    write_glb(GLB, gltf, binc)
    after = {}
    for y0 in (1.44, 1.47, 1.50, 1.53):
        sel = [p for p in new if abs(p[1] - y0) < 0.012]
        if sel:
            after[y0] = max(p[2] for p in sel) - min(p[2] for p in sel)
    print(f"SLIM_WIDTH_AFTER  " + " ".join(f"{y}:{w:.3f}" for y, w in after.items()))
    print(f"SLIM_APPLIED size={GLB.stat().st_size}")


if __name__ == "__main__":
    main()
