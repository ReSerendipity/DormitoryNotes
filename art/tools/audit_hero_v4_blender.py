"""HQ-01：Blender 侧审计 v4 GLB 与原始 headed_rigged.FBX 的 UV/材质/骨骼。

用法：
    blender -b --factory-startup -P art/tools/audit_hero_v4_blender.py
输出：
    reports/archive/hero-quality/blender-audit.json
"""
from __future__ import annotations

import json
import math
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
FBX = ROOT / "assets/art/raw/ai_hero_v4_headed_rigged.fbx"
OUT = ROOT / "reports/archive/hero-quality/blender-audit.json"
HIST = 64


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def uv_histogram(obj, bins: int = HIST):
    mesh = obj.data
    mesh.calc_loop_triangles()
    uv_layer = mesh.uv_layers.active
    if uv_layer is None:
        return None
    data = uv_layer.data
    hist = [[0.0] * bins for _ in range(bins)]
    total = 0.0
    for tri in mesh.loop_triangles:
        try:
            uvs = [data[i].uv for i in tri.loops]
        except Exception:
            continue
        area = abs((uvs[1].x - uvs[0].x) * (uvs[2].y - uvs[0].y)
                   - (uvs[2].x - uvs[0].x) * (uvs[1].y - uvs[0].y)) * 0.5
        if area <= 1e-10:
            continue
        cx = sum(u.x for u in uvs) / 3.0
        cy = sum(u.y for u in uvs) / 3.0
        ix = min(bins - 1, max(0, int(cx * bins)))
        iy = min(bins - 1, max(0, int(cy * bins)))
        hist[iy][ix] += area
        total += area
    if total > 0:
        for y in range(bins):
            for x in range(bins):
                hist[y][x] /= total
    return {
        "bins": bins,
        "total_uv_area": total,
        "hist": hist,
        "uv_bbox": [
            min(data[i].uv.x for i in range(len(data))),
            min(data[i].uv.y for i in range(len(data))),
            max(data[i].uv.x for i in range(len(data))),
            max(data[i].uv.y for i in range(len(data))),
        ],
    }


def compare_hist(a, b):
    if not a or not b:
        return None
    ha = [v for row in a["hist"] for v in row]
    hb = [v for row in b["hist"] for v in row]
    dot = sum(x * y for x, y in zip(ha, hb))
    na = math.sqrt(sum(x * x for x in ha))
    nb = math.sqrt(sum(y * y for y in hb))
    cosine = dot / max(na * nb, 1e-12)
    l1 = sum(abs(x - y) for x, y in zip(ha, hb))
    return {"cosine": round(cosine, 5), "l1": round(l1, 5)}


def material_info(mat):
    images = []
    if mat and mat.use_nodes and mat.node_tree:
        for node in mat.node_tree.nodes:
            if node.type == "TEX_IMAGE" and node.image:
                img = node.image
                images.append({
                    "node": node.name,
                    "image": img.name,
                    "size": list(img.size),
                    "filepath": img.filepath,
                    "packed": bool(img.packed_file),
                    "colorspace": img.colorspace_settings.name,
                })
    return {"name": mat.name if mat else "", "images": images}


def collect(label, path, kind):
    reset()
    if kind == "glb":
        bpy.ops.import_scene.gltf(filepath=str(path))
    else:
        bpy.ops.import_scene.fbx(filepath=str(path), use_custom_props=True)

    objects = []
    body = None
    head = None
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH":
            continue
        mats = [slot.material for slot in obj.material_slots if slot.material]
        mat_names = [m.name for m in mats]
        mesh = obj.data
        mesh.calc_loop_triangles()
        entry = {
            "object": obj.name,
            "mesh": mesh.name,
            "tris": len(mesh.loop_triangles),
            "verts": len(mesh.vertices),
            "dimensions": [round(v, 4) for v in obj.dimensions],
            "materials": [material_info(m) for m in mats],
            "uv_layers": [uv.name for uv in mesh.uv_layers],
            "vertex_groups": [vg.name for vg in obj.vertex_groups],
            "hist": None,
        }
        entry["hist"] = uv_histogram(obj)
        objects.append(entry)
        joined = " ".join(mat_names + [obj.name, mesh.name]).lower()
        if "hero_body" in joined or "body" in joined:
            body = entry
        if "hero_head" in joined or "head" in joined:
            head = entry

    armatures = []
    for obj in bpy.context.scene.objects:
        if obj.type == "ARMATURE":
            armatures.append({
                "object": obj.name,
                "bones": [b.name for b in obj.data.bones],
            })

    # 眼球/面部权重：FBX/GLB 的顶点组或骨骼名可能不同，统一扫一遍。
    face_weights = {}
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH":
            continue
        groups = {vg.index: vg.name for vg in obj.vertex_groups}
        sums = {}
        counts = {}
        for v in obj.data.vertices:
            for g in v.groups:
                name = groups.get(g.group, "")
                if any(k in name.lower() for k in ["eye", "jaw", "eyelid", "brow", "lip"]):
                    sums[name] = sums.get(name, 0.0) + float(g.weight)
                    counts[name] = counts.get(name, 0) + 1
        if sums:
            face_weights[obj.name] = {
                "sum": {k: round(v, 4) for k, v in sums.items()},
                "verts": counts,
            }

    images = []
    for img in bpy.data.images:
        if img.name == "Render Result":
            continue
        images.append({
            "name": img.name,
            "size": list(img.size),
            "filepath": img.filepath,
            "packed": bool(img.packed_file),
            "colorspace": img.colorspace_settings.name,
        })

    return {
        "label": label,
        "path": str(path.relative_to(ROOT)).replace("\\", "/"),
        "bytes": path.stat().st_size,
        "objects": objects,
        "body": body,
        "head": head,
        "armatures": armatures,
        "face_weights": face_weights,
        "images": images,
    }


def main():
    glb = collect("glb", GLB, "glb")
    fbx = collect("fbx", FBX, "fbx")
    result = {
        "glb": glb,
        "fbx": fbx,
        "compare": {},
    }
    for key in ["body", "head"]:
        a = glb.get(key)
        b = fbx.get(key)
        if a and b:
            result["compare"][key] = {
                "tris_glb": a["tris"],
                "tris_fbx": b["tris"],
                "uv_hist": compare_hist(a.get("hist"), b.get("hist")),
                "glb_uv_bbox": a.get("hist", {}).get("uv_bbox") if a.get("hist") else None,
                "fbx_uv_bbox": b.get("hist", {}).get("uv_bbox") if b.get("hist") else None,
            }
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print("BLENDER_AUDIT_OUT", OUT)
    print(json.dumps({
        "glb_objects": [o["object"] for o in glb["objects"]],
        "fbx_objects": [o["object"] for o in fbx["objects"]],
        "compare": result["compare"],
        "glb_face_weights": glb["face_weights"],
        "fbx_face_weights": fbx["face_weights"],
    }, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
