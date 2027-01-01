"""HQ 角色预览：HQ GLB + 运行时 basecolor，检查新背包/断口/整体比例。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"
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


def body_material():
    mat = bpy.data.materials.new("HQ_Body_Mat")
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
    base = tex_node(nt, ROOT / "assets/art/models/avatar/ai_hero_v4_basecolor.jpg", "sRGB")
    nt.links.new(uv.outputs["UV"], base.inputs["Vector"])
    nt.links.new(base.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def head_material():
    mat = bpy.data.materials.new("HQ_Head_Mat")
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


def pack_material(trim=False):
    mat = bpy.data.materials.new("HQ_Pack_Trim" if trim else "HQ_Pack_Fabric")
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (0.006, 0.007, 0.009, 1) if trim else (0.018, 0.022, 0.032, 1)
    bsdf.inputs["Roughness"].default_value = 0.52 if trim else 0.82
    bsdf.inputs["Metallic"].default_value = 0.25 if trim else 0.0
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.40 if trim else 0.25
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
    obj.rotation_euler = (Vector((0, 0, 0.95)) - obj.location).to_track_quat("-Z", "Y").to_euler()
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(GLB))
    for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
        arm.data.pose_position = "REST"
    bpy.context.view_layer.update()

    body = bpy.data.objects["hero_body"]
    head = bpy.data.objects["hero_head"]

    # 按表面材质名覆写
    for obj, mats in (
        (body, {"hero_body": body_material(), "hero_backpack": pack_material(False), "hero_backpack_trim": pack_material(True)}),
        (head, {"hero_head": head_material()}),
    ):
        for i in range(obj.data.materials.__len__()):
            pass
        # 直接按面材质槽替换
        for slot in obj.material_slots:
            name = slot.material.name if slot.material else ""
            if name in mats:
                slot.material = mats[name]
            else:
                print("UNMAPPED_MAT", name)

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 700
    scene.render.resolution_y = 1000
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.view_settings.exposure = -0.2

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 2.0
    cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    target = bpy.data.objects.new("Target", None)
    scene.collection.objects.link(target)
    target.location = Vector((0, 0, 0.85))
    con = cam.constraints.new("TRACK_TO")
    con.target = target
    con.track_axis = "TRACK_NEGATIVE_Z"
    con.up_axis = "UP_Y"

    add_area("Key", Vector((-3, -3, 3)), 500, 2.5, (1.0, 0.95, 0.9))
    add_area("Fill", Vector((-2, 3, 1.6)), 220, 2.5, (0.8, 0.87, 1.0))
    add_area("Rim", Vector((3, 2, 3)), 350, 2.0, (0.9, 0.95, 1.0))
    scene.world = bpy.data.worlds.new("W")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.055, 0.06, 0.07, 1)
    bg.inputs["Strength"].default_value = 0.5

    for name, x in {"front": -3.0, "back": 3.0}.items():
        cam.location = Vector((x, 0, 0.85))
        bpy.context.view_layer.update()
        scene.render.filepath = str(OUT / f"hero-hq-preview-{name}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDERED", scene.render.filepath)

    # 背部近景
    cam_data.type = "PERSP"
    cam_data.lens = 85
    scene.render.resolution_x = 800
    scene.render.resolution_y = 800
    target.location = Vector((0.1, 0, 1.12))
    cam.location = Vector((1.55, -0.15, 1.12))
    bpy.context.view_layer.update()
    scene.render.filepath = str(OUT / "hero-hq-preview-backpack.png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED", scene.render.filepath)


if __name__ == "__main__":
    main()
