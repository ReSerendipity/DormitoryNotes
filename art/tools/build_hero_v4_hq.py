"""HQ-06 第一刀：删掉 v4 旧背包连通块，换成方形 8 件套背包，导出 ai_hero_v4_hq.glb。

只改背包几何，不碰身体/头部 UV；动画按 60fps 原样导出。
用法：
    blender -b --factory-startup -P art/tools/build_hero_v4_hq.py
输出：
    assets/art/models/avatar/ai_hero_v4_hq.glb
    assets/art/models/avatar/hero_v4_hq/hero_backpack_hq.glb
    reports/archive/hero-quality/hero-hq-backpack-preview-*.png
"""
from __future__ import annotations

import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT_GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"
PACK_GLB = ROOT / "assets/art/models/avatar/hero_v4_hq/hero_backpack_hq.glb"
OUT = ROOT / "reports/archive/hero-quality"
OUT.mkdir(parents=True, exist_ok=True)
PACK_GLB.parent.mkdir(parents=True, exist_ok=True)


def make_material(name: str, color, roughness: float, metallic: float = 0.0, specular: float = 0.3):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = specular
    return mat


def bevel_cube(name: str, center, dims, bevel: float, mat, segments: int = 2, wrinkle: float = 0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = segments
        mod.limit_method = "ANGLE"
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if wrinkle > 0:
        tex = bpy.data.textures.new(f"{name}_Wrinkle", "CLOUDS")
        tex.noise_scale = 0.07
        tex.noise_depth = 2
        mod = obj.modifiers.new("Wrinkle", "DISPLACE")
        mod.texture = tex
        mod.strength = wrinkle
        mod.mid_level = 0.5
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    obj.data.materials.append(mat)
    # 平面硬边 + 倒角：平直着色更干净，不额外加高模。
    return obj


def torus(name: str, center, major: float, minor: float, mat):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major, minor_radius=minor,
        major_segments=20, minor_segments=8,
        location=center, rotation=(math.radians(90), 0, 0),
    )
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(mat)
    return obj


def delete_backpack_components(body):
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

    selected_roots = set()
    for root, verts in groups.items():
        weights = {}
        for vi in verts:
            v = mesh.vertices[vi]
            if not v.groups:
                continue
            g = max(v.groups, key=lambda x: x.weight)
            weights[name_by_index.get(g.group, "?")] = weights.get(name_by_index.get(g.group, "?"), 0.0) + g.weight
        if not weights:
            continue
        top = max(weights.items(), key=lambda kv: kv[1])[0]
        pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        cx = (lo.x + hi.x) * 0.5
        cz = (lo.z + hi.z) * 0.5
        if top in {"Hips", "Spine", "Chest"} and cx > 0.04 and 0.80 < cz < 1.34:
            selected_roots.add(root)
        # 旧包底托是水平薄片，Tripo 把它权重挂到了 Right_UpperLeg；只补这一块。
        elif (top in {"Hips", "Spine", "Chest", "Right_UpperLeg"}
              and 0.05 < lo.x and hi.x < 0.36 and -0.20 < lo.y and hi.y < 0.25
              and 0.74 < lo.z and hi.z < 1.34 and (hi.z - lo.z) < 0.18):
            selected_roots.add(root)

    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.faces.ensure_lookup_table()
    dead = []
    for f in bm.faces:
        if find(f.verts[0].index) in selected_roots:
            dead.append(f)
    bmesh.ops.delete(bm, geom=dead, context="FACES")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    print("DELETED_BACKPACK_FACES", len(dead), "ROOTS", len(selected_roots))


def build_pack(fabric, trim):
    parts = []
    # 主袋：宽 0.30 / 高 0.36 / 厚 0.14，包底 0.95，包顶 1.31。
    parts.append(bevel_cube("Pack_Main", (0.235, 0.02, 1.13), (0.14, 0.30, 0.36), 0.045, fabric, 3, 0.004))
    # 前袋（+X 侧）
    parts.append(bevel_cube("Pack_FrontPocket", (0.318, 0.02, 1.035), (0.060, 0.235, 0.155), 0.030, fabric, 3, 0.004))
    parts.append(bevel_cube("Pack_FrontFlap", (0.322, 0.02, 1.118), (0.066, 0.245, 0.038), 0.014, trim, 2))
    # 顶盖
    parts.append(bevel_cube("Pack_TopFlap", (0.235, 0.02, 1.305), (0.15, 0.305, 0.050), 0.020, trim, 2))
    # 底托
    parts.append(bevel_cube("Pack_Bottom", (0.235, 0.02, 0.955), (0.145, 0.305, 0.030), 0.010, trim, 2))
    # 左右侧袋
    for side, y in (("L", -0.155), ("R", 0.155)):
        parts.append(bevel_cube(f"Pack_SidePocket_{side}", (0.235, y, 1.02), (0.10, 0.045, 0.14), 0.020, fabric, 3, 0.003))
        parts.append(bevel_cube(f"Pack_SideStrap_{side}", (0.235, y * 1.10, 1.075), (0.115, 0.010, 0.026), 0.004, trim, 2))
    # 前袋拉链 / 主袋顶拉链
    parts.append(bevel_cube("Pack_FrontZip", (0.350, 0.02, 1.092), (0.008, 0.205, 0.010), 0.003, trim, 2))
    parts.append(bevel_cube("Pack_TopZip", (0.308, 0.02, 1.255), (0.010, 0.26, 0.010), 0.003, trim, 2))
    # 前袋两个小扣
    for side, y in (("L", -0.082), ("R", 0.082)):
        parts.append(bevel_cube(f"Pack_Buckle_{side}", (0.351, y, 1.042), (0.012, 0.028, 0.034), 0.004, trim, 2))
    # 顶部提手
    parts.append(torus("Pack_Handle", (0.235, 0.02, 1.342), 0.045, 0.007, trim))
    # 肩带顶部锚点（旧肩带留在身体上，这里只补方包连接件）
    for side, y in (("L", -0.110), ("R", 0.110)):
        parts.append(bevel_cube(f"Pack_Anchor_{side}", (0.190, y, 1.295), (0.040, 0.040, 0.050), 0.008, trim, 2))

    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    pack = bpy.context.object
    pack.name = "HeroBackpack"
    pack.data.name = "HeroBackpack"
    return pack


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

    delete_backpack_components(body)

    fabric = make_material("hero_backpack", (0.018, 0.022, 0.032), 0.82, 0.0, 0.25)
    trim = make_material("hero_backpack_trim", (0.006, 0.007, 0.009), 0.52, 0.25, 0.40)
    pack = build_pack(fabric, trim)

    # 蒙皮：整包刚性跟随 Hips，和旧包一致。
    vg = pack.vertex_groups.new(name="Hips")
    vg.add(list(range(len(pack.data.vertices))), 1.0, "REPLACE")

    # 独立背包资产（无骨架，供后续复用/审计）
    bpy.ops.object.select_all(action="DESELECT")
    pack.select_set(True)
    bpy.context.view_layer.objects.active = pack
    bpy.ops.export_scene.gltf(
        filepath=str(PACK_GLB), export_format="GLB", use_selection=True,
        export_yup=True, export_animations=False, export_materials="EXPORT",
        export_image_format="NONE", export_texcoords=True, export_normals=True,
    )
    print("PACK_EXPORTED", PACK_GLB, PACK_GLB.stat().st_size)

    # 合入 hero_body：保留 body 的蒙皮与 UV，新增两个材质槽。
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    pack.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    body = bpy.context.object
    body.name = "hero_body"
    print("BODY_TRIS_AFTER", len(body.data.loop_triangles))
    print("BODY_MATERIALS", [m.name if m else None for m in body.data.materials])

    # 导出成品 GLB：只选骨架 + 身体 + 头，不含 Icosphere。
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
