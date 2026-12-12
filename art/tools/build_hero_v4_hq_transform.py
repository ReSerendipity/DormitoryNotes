"""HQ-06：不换旧包网格，只把旧背包整体缩小/上移/压薄，保留原有软包褶皱与口袋。

这比用方块重建更接近参考图的软质书包；先验证比例，再决定是否加方形前片。
用法：
    blender -b --factory-startup -P art/tools/build_hero_v4_hq_transform.py
输出：
    assets/art/models/avatar/ai_hero_v4_hq.glb
"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT_GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"

# 目标包围盒（世界米）：参考图背包约 0.32 宽 × 0.36 高 × 0.18 厚，包底 0.95、包顶 1.31。
TARGET_MIN = Vector((0.120, -0.140, 0.950))
TARGET_MAX = Vector((0.300, 0.180, 1.310))


def selected_backpack_roots(body):
    mesh = body.data
    parent = list(range(len(mesh.vertices)))
    def find(x):
        while parent[x] != x:
            parent[x] = parent[parent[x]]
            x = parent[x]
        return x
    def union(a, b):
        ra, rb = find(a), find(b)
        if ra != rb:
            parent[rb] = ra
    for e in mesh.edges:
        union(e.vertices[0], e.vertices[1])

    groups = {}
    for v in mesh.vertices:
        groups.setdefault(find(v.index), []).append(v.index)
    name_by_index = {vg.index: vg.name for vg in body.vertex_groups}

    roots = set()
    for root, verts in groups.items():
        weights = {}
        for vi in verts:
            v = mesh.vertices[vi]
            if not v.groups:
                continue
            g = max(v.groups, key=lambda x: x.weight)
            name = name_by_index.get(g.group, "?")
            weights[name] = weights.get(name, 0.0) + g.weight
        if not weights:
            continue
        top = max(weights.items(), key=lambda kv: kv[1])[0]
        pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        cx = (lo.x + hi.x) * 0.5
        cz = (lo.z + hi.z) * 0.5
        if top in {"Hips", "Spine", "Chest"} and cx > 0.04 and 0.80 < cz < 1.34:
            roots.add(root)
        elif (top in {"Hips", "Spine", "Chest", "Left_UpperLeg", "Right_UpperLeg"}
              and 0.05 < lo.x and hi.x < 0.36 and -0.20 < lo.y and hi.y < 0.25
              and 0.74 < lo.z and hi.z < 1.34 and (hi.z - lo.z) < 0.18):
            roots.add(root)
    return find, roots


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 60
    bpy.ops.import_scene.gltf(filepath=str(GLB))
    for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
        arm.data.pose_position = "REST"
    bpy.context.view_layer.update()

    body = bpy.data.objects["hero_body"]
    head = bpy.data.objects["hero_head"]
    arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    mesh = body.data
    find, roots = selected_backpack_roots(body)

    verts = [v.index for v in mesh.vertices if find(v.index) in roots]
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    cur_min = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    cur_max = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    cur_center = (cur_min + cur_max) * 0.5
    tgt_center = (TARGET_MIN + TARGET_MAX) * 0.5
    scale = Vector((
        (TARGET_MAX.x - TARGET_MIN.x) / max(cur_max.x - cur_min.x, 1e-6),
        (TARGET_MAX.y - TARGET_MIN.y) / max(cur_max.y - cur_min.y, 1e-6),
        (TARGET_MAX.z - TARGET_MIN.z) / max(cur_max.z - cur_min.z, 1e-6),
    ))
    print("PACK_CUR", tuple(round(v, 3) for v in cur_min), tuple(round(v, 3) for v in cur_max))
    print("PACK_TGT", tuple(round(v, 3) for v in TARGET_MIN), tuple(round(v, 3) for v in TARGET_MAX))
    print("PACK_SCALE", tuple(round(v, 3) for v in scale), "VERTS", len(verts))

    mw = body.matrix_world.copy()
    inv = mw.inverted()
    for vi in verts:
        world = mw @ mesh.vertices[vi].co
        world = tgt_center + Vector((
            (world.x - cur_center.x) * scale.x,
            (world.y - cur_center.y) * scale.y,
            (world.z - cur_center.z) * scale.z,
        ))
        mesh.vertices[vi].co = inv @ world
    mesh.update()

    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    body.select_set(True)
    head.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.gltf(
        filepath=str(OUT_GLB), export_format="GLB", use_selection=True,
        export_yup=True, export_apply=False, export_animations=True,
        export_animation_mode="ACTIONS", export_nla_strips=False,
        export_skins=True, export_morph=False, export_materials="EXPORT",
        export_image_format="NONE", export_texcoords=True,
        export_normals=True, export_tangents=True,
    )
    print("HQ_EXPORTED", OUT_GLB, OUT_GLB.stat().st_size)


if __name__ == "__main__":
    main()
