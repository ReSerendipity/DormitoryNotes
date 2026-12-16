"""给 v4 主角的 hero_head 表面做「抬头 + 抬颈」微调（不动身体/骨骼/动作/贴图）。

背景：v4 的 head 表面（Tripo 头颈半身像，11,800 tris）烘进了一个约 10° 的低头角，
且整颗头坐得过低（下巴压在领口上，脖子几乎看不见）。本脚本直接改写 GLB 里
hero_head 这个 primitive 的 POSITION/NORMAL/TANGENT：
  - 绕颈轴（枢轴取颈段截面质心）把头上仰 TILT_DEG；
  - 抬 LIFT_M 并把头往身后挪 BACK_M，让颈段露出来；
  - 两者都按高度做 smoothstep 过渡，颈根不动，避免和身体领口撕裂。

其余字节（骨骼、7 条 clip、材质、贴图、背包子网格）原样保留。

用法：
  python art/tools/tilt_hero_head_v4.py --dry-run       # 只打印分段统计
  python art/tools/tilt_hero_head_v4.py                 # 写回（自动备份 .bak.glb）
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

TILT_DEG = -8.5     # 绕 +Z 负向 = 抬头（脸朝 -X）
LIFT_M = 0.008      # 整体上抬
BACK_M = 0.006      # 往身后挪，缓解「头往前雕」
BLEND_LO = 1.408    # 完全不动的高度（颈段 1.390~1.420 保持原位）
BLEND_HI = 1.450    # 完全生效的高度（下颌 1.420~1.450 半程过渡）


def load_glb(path: Path):
    data = path.read_bytes()
    magic, version, length = struct.unpack_from("<III", data, 0)
    assert magic == 0x46546C67, "not a glb"
    off = 12
    json_chunk = None
    bin_chunk = None
    while off < length:
        clen, ctype = struct.unpack_from("<II", data, off)
        payload = data[off + 8:off + 8 + clen]
        if ctype == 0x4E4F534A:
            json_chunk = payload
        elif ctype == 0x004E4942:
            bin_chunk = payload
        off += 8 + clen
    return json.loads(json_chunk.decode("utf-8")), bytearray(bin_chunk)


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


def accessor_view(gltf, binc, idx):
    a = gltf["accessors"][idx]
    bv = gltf["bufferViews"][a["bufferView"]]
    start = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    n = a["count"]
    t = a["type"]
    ncomp = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[t]
    fmt = {5126: "f", 5123: "H", 5125: "I", 5121: "B", 5122: "h", 5120: "b"}[a["componentType"]]
    size = struct.calcsize(fmt)
    stride = bv.get("byteStride") or (size * ncomp)
    return start, n, ncomp, fmt, size, stride


def read_vec3(gltf, binc, idx):
    start, n, ncomp, fmt, size, stride = accessor_view(gltf, binc, idx)
    return [list(struct.unpack_from("<" + fmt * ncomp, binc, start + i * stride)) for i in range(n)]


def write_vec3(gltf, binc, idx, values):
    start, n, ncomp, fmt, size, stride = accessor_view(gltf, binc, idx)
    for i, v in enumerate(values):
        struct.pack_into("<" + fmt * ncomp, binc, start + i * stride, *v)


def find_head_prim(gltf):
    for mi, mesh in enumerate(gltf["meshes"]):
        for pi, prim in enumerate(mesh["primitives"]):
            mat = gltf["materials"][prim["material"]] if "material" in prim else {}
            name = (mat.get("name") or "") + "|" + (mesh.get("name") or "")
            if "head" in name.lower():
                return mi, pi
    raise SystemExit("TILT_FAIL hero_head primitive not found")


def smoothstep(a, b, x):
    if b <= a:
        return 1.0 if x >= b else 0.0
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def main():
    dry = "--dry-run" in sys.argv
    gltf, binc = load_glb(GLB)
    mi, pi = find_head_prim(gltf)
    prim = gltf["meshes"][mi]["primitives"][pi]
    pos_idx = prim["attributes"]["POSITION"]
    pos = read_vec3(gltf, binc, pos_idx)
    ys = [p[1] for p in pos]
    ymin, ymax = min(ys), max(ys)

    # 颈段质心做枢轴：取最低 4cm 内的点
    neck = [p for p in pos if p[1] <= ymin + 0.04]
    px = sum(p[0] for p in neck) / len(neck)
    pz = sum(p[2] for p in neck) / len(neck)
    py = ymin + 0.058
    print(f"TILT_HEAD prim=mesh{mi}/prim{pi} verts={len(pos)} y=[{ymin:.3f},{ymax:.3f}]")
    print(f"TILT_PIVOT ({px:+.4f},{py:+.4f},{pz:+.4f}) neck_pts={len(neck)}")

    # 分段统计，确认过渡带没有切在脸上
    for lo, hi in [(ymin, 1.39), (1.39, 1.42), (1.42, 1.45), (1.45, 1.50), (1.50, ymax)]:
        sel = [p for p in pos if lo <= p[1] < hi]
        if sel:
            print(f"TILT_BAND y[{lo:.3f},{hi:.3f}) n={len(sel)} "
                  f"x[{min(p[0] for p in sel):+.3f},{max(p[0] for p in sel):+.3f}] "
                  f"z[{min(p[2] for p in sel):+.3f},{max(p[2] for p in sel):+.3f}]")
    if dry:
        print("TILT_DRY_RUN ok")
        return

    th = math.radians(TILT_DEG)
    ct, st = math.cos(th), math.sin(th)
    new_pos = []
    moved = 0
    for p in pos:
        t = smoothstep(BLEND_LO, BLEND_HI, p[1])
        if t <= 0.0:
            new_pos.append(p)
            continue
        moved += 1
        a = th * t
        ca, sa = math.cos(a), math.sin(a)
        dx, dy, dz = p[0] - px, p[1] - py, p[2] - pz
        x = px + dx * ca - dy * sa + BACK_M * t
        y = py + dx * sa + dy * ca + LIFT_M * t
        new_pos.append([x, y, dz + pz])
    write_vec3(gltf, binc, pos_idx, new_pos)

    if "NORMAL" in prim["attributes"]:
        nrm = read_vec3(gltf, binc, prim["attributes"]["NORMAL"])
        out = []
        for i, n in enumerate(nrm):
            t = smoothstep(BLEND_LO, BLEND_HI, pos[i][1])
            a = th * t
            ca, sa = math.cos(a), math.sin(a)
            out.append([n[0] * ca - n[1] * sa, n[0] * sa + n[1] * ca, n[2]])
        write_vec3(gltf, binc, prim["attributes"]["NORMAL"], out)
    if "TANGENT" in prim["attributes"]:
        tan_idx = prim["attributes"]["TANGENT"]
        start, n, ncomp, fmt, size, stride = accessor_view(gltf, binc, tan_idx)
        vals = [list(struct.unpack_from("<" + fmt * ncomp, binc, start + i * stride)) for i in range(n)]
        for i, v in enumerate(vals):
            t = smoothstep(BLEND_LO, BLEND_HI, pos[i][1])
            a = th * t
            ca, sa = math.cos(a), math.sin(a)
            x = v[0] * ca - v[1] * sa
            y = v[0] * sa + v[1] * ca
            struct.pack_into("<" + fmt * ncomp, binc, start + i * stride, x, y, v[2], v[3])

    # 重算 position 的 min/max，避免导入器按旧包围裁掉
    acc = gltf["accessors"][pos_idx]
    acc["min"] = [min(p[0] for p in new_pos), min(p[1] for p in new_pos), min(p[2] for p in new_pos)]
    acc["max"] = [max(p[0] for p in new_pos), max(p[1] for p in new_pos), max(p[2] for p in new_pos)]

    bak = GLB.with_suffix(".glb.bak")
    if not bak.exists():
        shutil.copy2(GLB, bak)
        print(f"TILT_BACKUP {bak}")
    write_glb(GLB, gltf, binc)
    print(f"TILT_APPLIED tilt={TILT_DEG}deg lift={LIFT_M} back={BACK_M} moved={moved}/{len(pos)} "
          f"size={GLB.stat().st_size}")
    print(f"TILT_BOUNDS y[{acc['min'][1]:.3f},{acc['max'][1]:.3f}]")


if __name__ == "__main__":
    main()
