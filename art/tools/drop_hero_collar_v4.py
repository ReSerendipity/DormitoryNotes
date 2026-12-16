"""把 v4 主角的水手领上沿整体下压一点，让颈段多露出来（不动头、不动骨骼/动作）。

只改 hero_body 这个 primitive 的 POSITION/NORMAL/TANGENT，作用范围是「颈轴附近 + 领口高度带」：
  - 高度带 BLEND_LO(1.350) 以下不动，BLEND_HI(1.396) 以上压满 DROP_M；
  - 径向只作用于半径 < RADIUS_MAX(0.170) 的点，避免把肩线/袖子一起拉下去。
头顶/锁骨不变，角色总高不变（只动身体）。

用法：
  python art/tools/drop_hero_collar_v4.py --dry-run
  python art/tools/drop_hero_collar_v4.py 0.008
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

CX, CZ = -0.016, 0.013     # 颈轴
BLEND_LO = 1.350
BLEND_HI = 1.396
RADIUS_FULL = 0.150        # 半径以内全量下压
RADIUS_MAX = 0.215         # 以外不动；中间 smoothstep 过渡，避免领口沿半径方向被硬切断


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
    drop = float(sys.argv[1]) if len(sys.argv) > 1 and not sys.argv[1].startswith("-") else 0.008
    dry = "--dry-run" in sys.argv
    gltf, binc = load_glb(GLB)
    target = None
    for mi, mesh in enumerate(gltf["meshes"]):
        for pi, prim in enumerate(mesh["primitives"]):
            name = gltf["materials"][prim["material"]]["name"] if "material" in prim else ""
            if name == "hero_body":
                target = (mi, pi, prim)
    if target is None:
        raise SystemExit("COLLAR_FAIL hero_body not found")
    mi, pi, prim = target
    pos_idx = prim["attributes"]["POSITION"]
    pos = read3(gltf, binc, pos_idx)
    hit = 0
    for p in pos:
        r = math.hypot(p[0] - CX, p[2] - CZ)
        if r <= RADIUS_MAX and p[1] >= BLEND_LO:
            hit += 1
    print(f"COLLAR_SCOPE drop={drop*1000:.1f}mm verts_in_band={hit} total={len(pos)} "
          f"radius<{RADIUS_MAX} y>={BLEND_LO}")
    if dry:
        print("COLLAR_DRY_RUN ok")
        return
    new = []
    for p in pos:
        r = math.hypot(p[0] - CX, p[2] - CZ)
        t = smoothstep(BLEND_LO, BLEND_HI, p[1]) * (1.0 - smoothstep(RADIUS_FULL, RADIUS_MAX, r))
        new.append([p[0], p[1] - drop * t, p[2]])
    write3(gltf, binc, pos_idx, new)
    acc = gltf["accessors"][pos_idx]
    acc["min"] = [min(p[0] for p in new), min(p[1] for p in new), min(p[2] for p in new)]
    acc["max"] = [max(p[0] for p in new), max(p[1] for p in new), max(p[2] for p in new)]
    bak = GLB.with_suffix(".glb.bak2")
    if not bak.exists():
        shutil.copy2(GLB, bak)
    write_glb(GLB, gltf, binc)
    print(f"COLLAR_APPLIED body_top_now={acc['max'][1]:.4f} size={GLB.stat().st_size}")


if __name__ == "__main__":
    main()