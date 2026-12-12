"""打印 GLB 的网格/材质/动画/蒙皮摘要。用法：python inspect_glb_summary.py <glb>"""
from __future__ import annotations

import json
import struct
import sys
from pathlib import Path


def load_glb(path: Path):
    data = path.read_bytes()
    magic, version, total = struct.unpack_from("<III", data, 0)
    assert magic == 0x46546C67, "not a GLB"
    offset = 12
    gltf = None
    binary = b""
    while offset < total:
        length, ctype = struct.unpack_from("<II", data, offset)
        offset += 8
        chunk = data[offset:offset + length]
        offset += length
        if ctype == 0x4E4F534A:
            gltf = json.loads(chunk.decode("utf-8"))
        elif ctype == 0x004E4942:
            binary = chunk
    return gltf, binary


def main():
    path = Path(sys.argv[1])
    gltf, binary = load_glb(path)
    nodes = gltf.get("nodes", [])
    meshes = gltf.get("meshes", [])
    materials = gltf.get("materials", [])
    animations = gltf.get("animations", [])
    skins = gltf.get("skins", [])
    print("FILE", path, path.stat().st_size)
    print("NODES", len(nodes), "MESHES", len(meshes), "MATERIALS", len(materials),
          "ANIMATIONS", len(animations), "SKINS", len(skins), "IMAGES", len(gltf.get("images", [])))
    for i, mesh in enumerate(meshes):
        for j, prim in enumerate(mesh.get("primitives", [])):
            attrs = prim.get("attributes", {})
            mat = prim.get("material")
            mat_name = materials[mat].get("name", "") if mat is not None and mat < len(materials) else ""
            print(f"MESH#{i} {mesh.get('name','')} prim#{j} mat={mat_name!r} attrs={sorted(attrs)}")
    for i, anim in enumerate(animations):
        channels = anim.get("channels", [])
        samplers = anim.get("samplers", [])
        max_time = 0.0
        for s in samplers:
            acc = gltf["accessors"][s["input"]]
            max_time = max(max_time, float(acc.get("max", [0])[0]))
        print(f"ANIM#{i} {anim.get('name','')!r} channels={len(channels)} duration={max_time:.3f}")
    for i, skin in enumerate(skins):
        print(f"SKIN#{i} joints={len(skin.get('joints', []))} skeleton={skin.get('skeleton')}")
    print("MATERIAL_NAMES", [m.get("name", "") for m in materials])
    print("NODE_NAMES", [n.get("name", "") for n in nodes[:80]])


if __name__ == "__main__":
    main()
