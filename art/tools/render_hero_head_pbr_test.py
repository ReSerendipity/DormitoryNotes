"""HQ-03 前置：用已提取的头部 PBR 贴图给 v4 低模头做 1 米测试渲染。

用法：
    blender -b --factory-startup -P art/tools/render_hero_head_pbr_test.py
输出：
    reports/archive/hero-quality/head-pbr-test-front.png / back.png / side.png
"""
from __future__ import annotations

import math
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
TEX = ROOT / "assets/art/models/avatar/hero_v4_hq"
OUT = ROOT / "reports/archive/hero-quality"
OUT.mkdir(parents=True, exist_ok=True)


def load_tex(nodes, path: Path, colorspace: str):
    img = bpy.data.images.load(str(path), check_existing=True)
    img.colorspace_settings.name = colorspace
    node = nodes.new("ShaderNodeTexImage")
    node.image = img
    node.interpolation = "Linear"
    node.extension = "REPEAT"
    return node


def make_head_material(variant="full"):
    mat = bpy.data.materials.new(f"HQ_Head_{variant}")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["IOR"].default_value = 1.45
    bsdf.inputs["Subsurface Weight"].default_value = 0.015
    bsdf.inputs["Roughness"].default_value = 0.6
    uv = nt.nodes.new("ShaderNodeUVMap")
    uv.uv_map = "UVMap"

    base = load_tex(nt.nodes, TEX / "head_basecolor.png", "sRGB")
    nt.links.new(uv.outputs["UV"], base.inputs["Vector"])
    nt.links.new(base.outputs["Color"], bsdf.inputs["Base Color"])

    if variant in ("base_normal", "full"):
        normal = load_tex(nt.nodes, TEX / "head_normal.png", "Non-Color")
        nt.links.new(uv.outputs["UV"], normal.inputs["Vector"])
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nm.space = "TANGENT"
        nm.uv_map = "UVMap"
        nt.links.new(normal.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])

    if variant in ("base_rough", "full"):
        rough = load_tex(nt.nodes, TEX / "head_roughness.png", "Non-Color")
        nt.links.new(uv.outputs["UV"], rough.inputs["Vector"])
        nt.links.new(rough.outputs["Color"], bsdf.inputs["Roughness"])

    if variant in ("base_roughmask", "full_roughmask"):
        rough = load_tex(nt.nodes, TEX / "head_roughness_mask.png", "Non-Color")
        nt.links.new(uv.outputs["UV"], rough.inputs["Vector"])
        nt.links.new(rough.outputs["Color"], bsdf.inputs["Roughness"])

    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def add_area(name, loc, energy, size, color=(1, 1, 1)):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy
    data.shape = "DISK"
    data.size = size
    data.color = color
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = loc
    direction = Vector((0, 0, 1.5)) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(GLB))

    head = bpy.data.objects.get("hero_head")
    body = bpy.data.objects.get("hero_body")
    if head is None:
        raise SystemExit("hero_head missing")
    if body:
        body.hide_render = True

    # 头部世界空间包围盒
    deps = bpy.context.evaluated_depsgraph_get()
    ev = head.evaluated_get(deps)
    mesh = ev.to_mesh()
    pts = [head.matrix_world @ v.co for v in mesh.vertices]
    ev.to_mesh_clear()
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    center = (lo + hi) * 0.5
    print("HEAD_BBOX", tuple(round(v, 4) for v in lo), tuple(round(v, 4) for v in hi), "center", tuple(round(v, 4) for v in center))

    # 相机
    cam_data = bpy.data.cameras.new("HQ_Head_Cam")
    cam_data.lens = 85.0
    cam_data.sensor_width = 36.0
    cam = bpy.data.objects.new("HQ_Head_Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    bpy.context.scene.camera = cam

    target = bpy.data.objects.new("HQ_Head_Target", None)
    bpy.context.scene.collection.objects.link(target)
    target.location = center + Vector((0, 0, 0.02))
    con = cam.constraints.new("TRACK_TO")
    con.target = target
    con.track_axis = "TRACK_NEGATIVE_Z"
    con.up_axis = "UP_Y"

    add_area("HQ_Key", center + Vector((0.9, -1.2, 0.9)), 450, 1.2, (1.0, 0.93, 0.85))
    add_area("HQ_Fill", center + Vector((-0.9, -0.8, 0.4)), 180, 1.4, (0.75, 0.82, 1.0))
    add_area("HQ_Rim", center + Vector((0.2, 1.0, 1.0)), 350, 0.8, (0.85, 0.92, 1.0))

    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("HQ_World")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.025, 0.028, 0.035, 1)
    bg.inputs["Strength"].default_value = 0.35

    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 768
    scene.render.resolution_y = 768
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"

    # v4 角色正面朝 -X（报告已记录）；-X 机位为正脸，-Y 为侧面，+X 为背面。
    front = center + Vector((-0.80, 0.0, 0.04))
    side = center + Vector((0.0, -0.80, 0.04))
    back = center + Vector((0.80, 0.0, 0.04))

    variants = ["base", "base_normal", "base_rough", "base_roughmask", "full"]
    for variant in variants:
        mat = make_head_material(variant)
        head.data.materials.clear()
        head.data.materials.append(mat)
        cam.location = front
        bpy.context.view_layer.update()
        scene.render.filepath = str(OUT / f"head-pbr-test-{variant}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDERED", scene.render.filepath)

    for name, loc in {"side": side, "back": back}.items():
        cam.location = loc
        bpy.context.view_layer.update()
        scene.render.filepath = str(OUT / f"head-pbr-test-{name}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDERED", scene.render.filepath)

    # 曝光校准：当前 450/180/350W 对 1 米头部过曝，压低灯光后只看 basecolor。
    for obj_name, energy in {"HQ_Key": 220, "HQ_Fill": 80, "HQ_Rim": 150}.items():
        bpy.data.objects[obj_name].data.energy = energy
    bg.inputs["Strength"].default_value = 0.18
    scene.view_settings.exposure = -0.4
    mat = make_head_material("base")
    head.data.materials.clear()
    head.data.materials.append(mat)
    cam.location = front
    bpy.context.view_layer.update()
    scene.render.filepath = str(OUT / "head-pbr-test-base_lit.png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED", scene.render.filepath)

    mat = make_head_material("base_roughmask")
    head.data.materials.clear()
    head.data.materials.append(mat)
    scene.render.filepath = str(OUT / "head-pbr-test-base_roughmask_lit.png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED", scene.render.filepath)


if __name__ == "__main__":
    main()
