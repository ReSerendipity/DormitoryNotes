"""读 GLB 的头部信息：网格/图元/材质/贴图/顶点范围，用来判断「能不能把白条画进贴图」。

用法：
  python tools/glb_probe.py <file.glb>            # 概览
  python tools/glb_probe.py <file.glb> --uv 0     # 第 0 个图元的 UV 散布图（存 reports/uv-scatter.png）
"""
import json
import struct
import sys

import numpy as np
from PIL import Image

COMPONENT = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NCOMP = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


def load_glb(path):
    with open(path, "rb") as handle:
        data = handle.read()
    magic, version, _ = struct.unpack_from("<III", data, 0)
    assert magic == 0x46546C67, "not a glb"
    offset = 12
    js, binary = None, None
    while offset < len(data):
        length, kind = struct.unpack_from("<II", data, offset)
        chunk = data[offset + 8: offset + 8 + length]
        if kind == 0x4E4F534A:
            js = json.loads(chunk.decode("utf-8"))
        elif kind == 0x004E4942:
            binary = chunk
        offset += 8 + length + ((4 - length % 4) % 4 if length % 4 else 0)
    return js, binary


def accessor(gltf, binary, index):
    acc = gltf["accessors"][index]
    view = gltf["bufferViews"][acc["bufferView"]]
    count = acc["count"]
    ncomp = NCOMP[acc["type"]]
    dtype = COMPONENT[acc["componentType"]]
    start = view.get("byteOffset", 0) + acc.get("byteOffset", 0)
    stride = view.get("byteStride") or (np.dtype(dtype).itemsize * ncomp)
    if stride == np.dtype(dtype).itemsize * ncomp:
        arr = np.frombuffer(binary, dtype=dtype, count=count * ncomp, offset=start)
    else:
        raw = np.frombuffer(binary, dtype=np.uint8, count=stride * count, offset=start)
        raw = raw.reshape(count, stride)[:, : np.dtype(dtype).itemsize * ncomp]
        arr = raw.copy().view(dtype).ravel()
    return arr.reshape(count, ncomp) if ncomp > 1 else arr


def main() -> None:
    path = sys.argv[1]
    gltf, binary = load_glb(path)
    print(f"nodes={len(gltf.get('nodes', []))} meshes={len(gltf.get('meshes', []))} "
          f"materials={len(gltf.get('materials', []))} images={len(gltf.get('images', []))}")

    print("\n-- materials --")
    for i, mat in enumerate(gltf.get("materials", [])):
        pbr = mat.get("pbrMetallicRoughness", {})
        tex = pbr.get("baseColorTexture", {}).get("index")
        print(f"[{i}] {mat.get('name')} baseColorTex={tex} alphaMode={mat.get('alphaMode', 'OPAQUE')} "
              f"doubleSided={mat.get('doubleSided', False)}")

    print("\n-- images --")
    for i, img in enumerate(gltf.get("images", [])):
        view = gltf["bufferViews"][img["bufferView"]]
        blob = binary[view.get("byteOffset", 0): view.get("byteOffset", 0) + view["byteLength"]]
        try:
            pic = Image.open(__import__("io").BytesIO(blob))
            print(f"[{i}] {img.get('name')} {img.get('mimeType')} {pic.size} {pic.mode}")
        except Exception as exc:  # noqa: BLE001
            print(f"[{i}] {img.get('name')} {img.get('mimeType')} bytes={len(blob)} ({exc})")

    print("\n-- primitives --")
    rows = []
    for mi, mesh in enumerate(gltf.get("meshes", [])):
        for pi, prim in enumerate(mesh.get("primitives", [])):
            attrs = prim["attributes"]
            pos = accessor(gltf, binary, attrs["POSITION"])
            mat = prim.get("material")
            name = gltf["materials"][mat]["name"] if mat is not None else "-"
            has_uv = "TEXCOORD_0" in attrs
            has_color = "COLOR_0" in attrs
            print(f"mesh[{mi}] {mesh.get('name')} prim[{pi}] verts={len(pos)} mat={mat}:{name} "
                  f"uv={has_uv} color={has_color} "
                  f"min={pos.min(0).round(3)} max={pos.max(0).round(3)}")
            rows.append((mi, pi, prim, pos))

    if "--legs" in sys.argv:
        # M7BM：裤侧白条要在运行期按腿面铺点，先把「腿轴 + 外缝半径」量准。
        # 轴心与窗口口径必须和 src/PlayerAvatar.AddPantsStripe 保持一致，否则条纹会浮空或陷进裤面。
        _, _, _, pos = rows[0]
        y = pos[:, 1]
        print("\n-- leg profile (surface0, axis x=±0.095 z=-0.015, seam ±0.30rad) --")
        for side, sign in (("R", 1.0), ("L", -1.0)):
            ax = sign * pos[:, 0]
            r = np.hypot(ax - 0.095, pos[:, 2] + 0.015)
            ang = np.abs(np.arctan2(pos[:, 2] + 0.015, ax - 0.095))
            sel = (y >= 0.14) & (y <= 0.70) & (ax > 0.03) & (ang <= 0.30)
            print(f"[{side}] verts={int(sel.sum())}")
            for lo in np.arange(0.14, 0.70, 0.04):
                m = sel & (y >= lo) & (y < lo + 0.04)
                if m.sum() == 0:
                    print(f"  y={lo:.2f} n=0")
                    continue
                print(f"  y={lo:.2f} n={int(m.sum()):3d} r_med={np.median(r[m]):.3f} r_min={r[m].min():.3f}")

    if "--uv" in sys.argv:
        index = int(sys.argv[sys.argv.index("--uv") + 1])
        _, _, prim, pos = rows[index]
        uv = accessor(gltf, binary, prim["attributes"]["TEXCOORD_0"])
        img = Image.new("RGB", (900, 900), (18, 18, 18))
        pix = img.load()
        step = max(1, len(uv) // 60000)
        for u, v in uv[::step]:
            x = int(np.clip(u, 0, 0.999) * 899)
            y = int(np.clip(1 - v, 0, 0.999) * 899)
            pix[x, y] = (255, 210, 140)
        img.save("reports/uv-scatter.png")
        print(f"\nuv scatter -> reports/uv-scatter.png ({len(uv)} uvs, step={step})")


if __name__ == "__main__":
    main()
