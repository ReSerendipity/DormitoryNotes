"""HQ-01：v4 GLB 几何/骨骼/眼球权重/贴图审计（零依赖，不修改资产）。

用法：
    python art/tools/audit_hero_v4_glb.py
输出：
    reports/archive/hero-quality/glb-audit.json
"""
from __future__ import annotations

import hashlib
import json
import struct
from pathlib import Path

from PIL import Image, ImageChops, ImageStat

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT = ROOT / "reports/archive/hero-quality/glb-audit.json"

COMPONENT = {
    5120: ("b", 1),
    5121: ("B", 1),
    5122: ("h", 2),
    5123: ("H", 2),
    5125: ("I", 4),
    5126: ("f", 4),
}
TYPE_COUNT = {
    "SCALAR": 1,
    "VEC2": 2,
    "VEC3": 3,
    "VEC4": 4,
    "MAT2": 4,
    "MAT3": 9,
    "MAT4": 16,
}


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
    assert gltf is not None, "no JSON chunk"
    return gltf, binary


def accessor_values(gltf, binary, index: int):
    accessor = gltf["accessors"][index]
    view = gltf["bufferViews"][accessor["bufferView"]]
    comp_type = accessor["componentType"]
    type_name = accessor["type"]
    fmt, comp_size = COMPONENT[comp_type]
    ncomp = TYPE_COUNT[type_name]
    count = accessor["count"]
    base = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    stride = view.get("byteStride", comp_size * ncomp)
    values = []
    for i in range(count):
        start = base + i * stride
        values.append(struct.unpack_from("<" + fmt * ncomp, binary, start))
    return values


def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def image_diff(a: Path, b: Path):
    if not a.exists() or not b.exists():
        return None
    ia = Image.open(a).convert("RGB")
    ib = Image.open(b).convert("RGB")
    size = (min(ia.width, ib.width), min(ia.height, ib.height))
    ia = ia.resize(size, Image.Resampling.LANCZOS)
    ib = ib.resize(size, Image.Resampling.LANCZOS)
    stat = ImageStat.Stat(ImageChops.difference(ia, ib))
    return {
        "size": list(size),
        "rms": [round(v, 3) for v in stat.rms],
        "mean": [round(v, 3) for v in stat.mean],
    }


def main():
    gltf, binary = load_glb(GLB)
    nodes = gltf.get("nodes", [])
    names = [n.get("name", "") for n in nodes]
    skins = gltf.get("skins", [])
    skin = skins[0] if skins else {"joints": []}
    joints = skin.get("joints", [])
    joint_names = [names[i] for i in joints]
    joint_index = {name: i for i, name in enumerate(joint_names)}

    eye_names = [n for n in ["Left_Eye", "Right_Eye"] if n in joint_index]
    eye_joint_indices = {joint_index[n] for n in eye_names}

    meshes = []
    bone_weight_totals = {name: 0.0 for name in joint_names}
    for mi, mesh in enumerate(gltf.get("meshes", [])):
        for pi, prim in enumerate(mesh.get("primitives", [])):
            attrs = prim.get("attributes", {})
            mat_index = prim.get("material")
            mat_name = gltf.get("materials", [])[mat_index].get("name", "") if mat_index is not None else ""
            item = {
                "mesh": mesh.get("name", f"mesh_{mi}"),
                "primitive": pi,
                "material": mat_name,
                "attributes": sorted(attrs.keys()),
                "position_accessor": attrs.get("POSITION"),
                "uv_accessor": attrs.get("TEXCOORD_0"),
                "has_color0": "COLOR_0" in attrs,
                "eye_weighted_vertices": 0,
                "eye_weight_sum": 0.0,
                "vertices_with_any_eye": 0,
            }
            pos = gltf["accessors"][attrs["POSITION"]] if "POSITION" in attrs else {}
            item["position_min"] = pos.get("min")
            item["position_max"] = pos.get("max")
            uv = gltf["accessors"][attrs["TEXCOORD_0"]] if "TEXCOORD_0" in attrs else {}
            item["uv_min"] = uv.get("min")
            item["uv_max"] = uv.get("max")

            if "JOINTS_0" in attrs and "WEIGHTS_0" in attrs:
                joints_v = accessor_values(gltf, binary, attrs["JOINTS_0"])
                weights_v = accessor_values(gltf, binary, attrs["WEIGHTS_0"])
                for js, ws in zip(joints_v, weights_v):
                    for j, w in zip(js, ws):
                        if w <= 1e-6:
                            continue
                        if 0 <= j < len(joint_names):
                            bone_weight_totals[joint_names[j]] += float(w)
                        if j in eye_joint_indices:
                            item["eye_weighted_vertices"] += 1
                            item["eye_weight_sum"] += float(w)
                            item["vertices_with_any_eye"] += 1
            meshes.append(item)

    images = [
        {
            "name": im.get("name", ""),
            "mimeType": im.get("mimeType"),
            "uri": im.get("uri"),
            "bufferView": im.get("bufferView"),
        }
        for im in gltf.get("images", [])
    ]
    materials = []
    for m in gltf.get("materials", []):
        pbr = m.get("pbrMetallicRoughness", {})
        materials.append({
            "name": m.get("name", ""),
            "normalTexture": "normalTexture" in m,
            "metallicRoughnessTexture": "metallicRoughnessTexture" in pbr,
            "baseColorTexture": "baseColorTexture" in pbr,
            "baseColorFactor": pbr.get("baseColorFactor"),
            "metallicFactor": pbr.get("metallicFactor"),
            "roughnessFactor": pbr.get("roughnessFactor"),
        })

    result = {
        "file": str(GLB.relative_to(ROOT)).replace("\\", "/"),
        "bytes": GLB.stat().st_size,
        "sha256": sha256(GLB),
        "asset": gltf.get("asset"),
        "nodes": len(nodes),
        "skins": [{"name": s.get("name", ""), "joints": len(s.get("joints", []))} for s in skins],
        "joint_names": joint_names,
        "eye_joints": eye_names,
        "meshes": meshes,
        "materials": materials,
        "images": images,
        "animations": [a.get("name", "") for a in gltf.get("animations", [])],
        "color0_present": any("COLOR_0" in p.get("attributes", {}) for m in gltf.get("meshes", []) for p in m.get("primitives", [])),
        "bone_weight_totals": {k: round(v, 3) for k, v in bone_weight_totals.items() if v > 0.001},
        "image_comparisons": {
            "runtime_body_vs_raw_fbm": image_diff(
                ROOT / "assets/art/models/avatar/ai_hero_v4_basecolor.jpg",
                ROOT / "assets/art/raw/ai_hero_v4_headed_rigged.fbm/tripo_model_basecolor.jpg",
            ),
            "runtime_head_vs_none": None,
        },
        "textures": {
            "body_basecolor": {
                "path": "assets/art/models/avatar/ai_hero_v4_basecolor.jpg",
                "size": list(Image.open(ROOT / "assets/art/models/avatar/ai_hero_v4_basecolor.jpg").size),
                "bytes": (ROOT / "assets/art/models/avatar/ai_hero_v4_basecolor.jpg").stat().st_size,
            },
            "head_basecolor": {
                "path": "assets/art/models/avatar/ai_hero_v4_head_basecolor.png",
                "size": list(Image.open(ROOT / "assets/art/models/avatar/ai_hero_v4_head_basecolor.png").size),
                "bytes": (ROOT / "assets/art/models/avatar/ai_hero_v4_head_basecolor.png").stat().st_size,
            },
        },
    }
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({
        "out": str(OUT),
        "meshes": meshes,
        "eye_joints": eye_names,
        "images": len(images),
        "materials": materials,
        "color0_present": result["color0_present"],
        "body_vs_raw_rms": result["image_comparisons"]["runtime_body_vs_raw_fbm"],
    }, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
