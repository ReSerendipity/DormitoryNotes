"""HQ-02 预览：低模身体套烘焙后的 basecolor/normal/AO，头部只套 basecolor。

用法：
    blender -b --factory-startup -P art/tools/render_hero_body_bake_preview.py
输出：
    reports/archive/hero-quality/body-bake-preview-front.png
    reports/archive/hero-quality/body-bake-preview-back.png
"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
TEX = ROOT / "assets/art/models/avatar/hero_v4_hq"
OUT = ROOT / "reports/archive/hero-quality"
OUT.mkdir(parents=True, exist_ok=True)


def tex_node(nt, path: Path, colorspace="sRGB"):
    img = bpy.data.images.load(str(path), check_existing=True)
    img.colorspace_settings.name = colorspace
    node = nt.nodes.new("ShaderNodeTexImage")
    node.image = img
    node.interpolation = "Linear"
    return node


def body_material(variant="runtime"):
    mat = bpy.data.materials.new(f"HQ_Body_Preview_{variant}")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.62
    bsdf.inputs["Specular IOR Level"].default_value = 0.28
    uv = nt.nodes.new("ShaderNodeUVMap")
    uv.uv_map = "UVMap"

    # 身体 basecolor 保留运行时图集；高模烘焙图集色块会错位，已判弃。
    base = tex_node(nt, ROOT / "assets/art/models/avatar/ai_hero_v4_basecolor.jpg", "sRGB")
    nt.links.new(uv.outputs["UV"], base.inputs["Vector"])
    nt.links.new(base.outputs["Color"], bsdf.inputs["Base Color"])

    if variant in ("runtime_normal", "runtime_normal_ao"):
        normal = tex_node(nt, TEX / "body_normal_2048.png", "Non-Color")
        nt.links.new(uv.outputs["UV"], normal.inputs["Vector"])
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nm.space = "TANGENT"
        nm.uv_map = "UVMap"
        nt.links.new(normal.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])

    if variant == "runtime_normal_ao":
        ao = tex_node(nt, TEX / "body_ao_2k.png", "Non-Color")
        nt.links.new(uv.outputs["UV"], ao.inputs["Vector"])
        mix = nt.nodes.new("ShaderNodeMixRGB")
        mix.blend_type = "MULTIPLY"
        mix.inputs["Fac"].default_value = 0.35
        nt.links.new(base.outputs["Color"], mix.inputs["Color1"])
        nt.links.new(ao.outputs["Color"], mix.inputs["Color2"])
        nt.links.new(mix.outputs["Color"], bsdf.inputs["Base Color"])

    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def head_material():
    mat = bpy.data.materials.new("HQ_Head_Preview_Base")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.55
    bsdf.inputs["Specular IOR Level"].default_value = 0.25
    uv = nt.nodes.new("ShaderNodeUVMap")
    uv.uv_map = "UVMap"
    base = tex_node(nt, TEX / "head_basecolor.png", "sRGB")
    nt.links.new(uv.outputs["UV"], base.inputs["Vector"])
    nt.links.new(base.outputs["Color"], bsdf.inputs["Base Color"])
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
    direction = Vector((0, 0, 0.9)) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(GLB))
    for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
        arm.data.pose_position = "REST"
    bpy.context.view_layer.update()

    body = bpy.data.objects["hero_body"]
    head = bpy.data.objects["hero_head"]
    head.data.materials.clear()
    head.data.materials.append(head_material())

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 700
    scene.render.resolution_y = 1000
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.view_settings.exposure = -0.2

    cam_data = bpy.data.cameras.new("HQ_Body_Cam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 2.0
    cam = bpy.data.objects.new("HQ_Body_Cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    target = bpy.data.objects.new("HQ_Body_Target", None)
    scene.collection.objects.link(target)
    target.location = Vector((0, 0, 0.85))
    con = cam.constraints.new("TRACK_TO")
    con.target = target
    con.track_axis = "TRACK_NEGATIVE_Z"
    con.up_axis = "UP_Y"

    add_area("HQ_Body_Key", Vector((-3.0, -3.0, 3.0)), 500, 2.5, (1.0, 0.95, 0.9))
    add_area("HQ_Body_Fill", Vector((-2.0, 3.0, 1.6)), 220, 2.5, (0.8, 0.87, 1.0))
    add_area("HQ_Body_Rim", Vector((3.0, 2.0, 3.0)), 350, 2.0, (0.9, 0.95, 1.0))

    scene.world = bpy.data.worlds.new("HQ_Body_World")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.055, 0.06, 0.07, 1)
    bg.inputs["Strength"].default_value = 0.5

    for variant in ("runtime", "runtime_normal", "runtime_normal_ao"):
        body.data.materials.clear()
        body.data.materials.append(body_material(variant))
        for name, x in {"front": -3.0, "back": 3.0}.items():
            cam.location = Vector((x, 0, 0.85))
            bpy.context.view_layer.update()
            scene.render.filepath = str(OUT / f"body-preview-{variant}-{name}.png")
            bpy.ops.render.render(write_still=True)
            print("RENDERED", scene.render.filepath)

    # 近景：背部和外套褶子，检查法线烘焙是否有缝/脏块。
    cam_data.type = "PERSP"
    cam_data.lens = 85.0
    scene.render.resolution_x = 800
    scene.render.resolution_y = 800
    target.location = Vector((0, 0, 1.10))
    for variant in ("runtime", "runtime_normal"):
        body.data.materials.clear()
        body.data.materials.append(body_material(variant))
        for name, x in {"front": -1.55, "back": 1.55}.items():
            cam.location = Vector((x, 0, 1.10))
            bpy.context.view_layer.update()
            scene.render.filepath = str(OUT / f"body-closeup-{variant}-{name}.png")
            bpy.ops.render.render(write_still=True)
            print("RENDERED", scene.render.filepath)


if __name__ == "__main__":
    main()
