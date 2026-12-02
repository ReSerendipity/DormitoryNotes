"""S00 样板件：0.75 x 0.50 x 0.76m 倒角桌体（PIPELINE §4）。

用法（无头）：

    blender -b --factory-startup -P art/tools/build_sample.py -- \
        --out art/src/_sample/sample.blend

规格：Bevel 0.01m / 2 段 / 40°；Smooth by Angle 35°；≤300 tris；
1 个材质槽；2K trim atlas + ORM + 法线占位；pivot 底面中心、正面朝 -Z。
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy

WIDTH, DEPTH, HEIGHT = 0.75, 0.50, 0.76
BEVEL_WIDTH = 0.01
BEVEL_SEGMENTS = 2
BEVEL_ANGLE_DEG = 40.0
SMOOTH_ANGLE_DEG = 35.0
TEX = 2048


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def make_image(name: str, size: int, pixels) -> bpy.types.Image:
    img = bpy.data.images.new(name, width=size, height=size, alpha=False)
    img.pixels.foreach_set(pixels)
    img.pack()
    return img


def build_textures():
    """生成 2K 占位 trim（albedo）、ORM（R=AO/G=rough/B=metal）与平法线。"""
    n = TEX * TEX
    # albedo：浅暖木色 + 细颗粒
    albedo = [0.0] * (n * 4)
    for i in range(n):
        x = i % TEX
        y = i // TEX
        grain = 0.03 * math.sin(x * 0.11) * math.sin(y * 0.07)
        v = 0.72 + grain
        albedo[i * 4 + 0] = min(1.0, v)
        albedo[i * 4 + 1] = min(1.0, v * 0.94)
        albedo[i * 4 + 2] = min(1.0, v * 0.84)
        albedo[i * 4 + 3] = 1.0

    orm = [0.0] * (n * 4)
    normal = [0.0] * (n * 4)
    for i in range(n):
        orm[i * 4 + 0] = 1.0          # AO
        orm[i * 4 + 1] = 0.62         # roughness
        orm[i * 4 + 2] = 0.0          # metallic
        orm[i * 4 + 3] = 1.0
        normal[i * 4 + 0] = 0.5
        normal[i * 4 + 1] = 0.5
        normal[i * 4 + 2] = 1.0
        normal[i * 4 + 3] = 1.0

    return (
        make_image("sample_trim", TEX, albedo),
        make_image("sample_orm", TEX, orm),
        make_image("sample_normal", TEX, normal),
    )


def build_material(trim, orm, normal) -> bpy.types.Material:
    mat = bpy.data.materials.new("sample_body")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex_a = nt.nodes.new("ShaderNodeTexImage")
    tex_a.image = trim
    tex_o = nt.nodes.new("ShaderNodeTexImage")
    tex_o.image = orm
    tex_o.image.colorspace_settings.name = "Non-Color"
    tex_n = nt.nodes.new("ShaderNodeTexImage")
    tex_n.image = normal
    tex_n.image.colorspace_settings.name = "Non-Color"

    sep = nt.nodes.new("ShaderNodeSeparateColor")
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0

    nmap = nt.nodes.new("ShaderNodeNormalMap")

    nt.links.new(tex_a.outputs["Color"], mix.inputs["A"])
    nt.links.new(tex_o.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Red"], mix.inputs["B"])
    nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    nt.links.new(sep.outputs["Green"], bsdf.inputs["Roughness"])
    nt.links.new(sep.outputs["Blue"], bsdf.inputs["Metallic"])
    nt.links.new(tex_n.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def main() -> int:
    args = parse_args()
    out = os.path.abspath(args.out)
    os.makedirs(os.path.dirname(out), exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("sample")
    scene.collection.children.link(coll)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, HEIGHT / 2.0))
    obj = bpy.context.active_object
    obj.name = "sample"
    obj.scale = (WIDTH, DEPTH, HEIGHT)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bpy.ops.object.select_all(action="DESELECT")

    # 归入 collection
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    coll.objects.link(obj)

    bevel = obj.modifiers.new("Bevel", "BEVEL")
    bevel.width = BEVEL_WIDTH
    bevel.segments = BEVEL_SEGMENTS
    bevel.limit_method = "ANGLE"
    bevel.angle_limit = math.radians(BEVEL_ANGLE_DEG)
    bevel.harden_normals = True

    try:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(SMOOTH_ANGLE_DEG))
    except Exception as exc:  # noqa: BLE001
        print(f"[warn] shade_auto_smooth 不可用（{exc}），回退 shade_smooth")
        bpy.ops.object.shade_smooth()

    # 碰撞盒（PIPELINE §7）：与桌体同尺寸的 COL_ 立方体，只进 colliders.json、不进 glb。
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, HEIGHT / 2.0))
    col = bpy.context.active_object
    col.name = "COL_body"
    col.scale = (WIDTH, DEPTH, HEIGHT)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for c in list(col.users_collection):
        c.objects.unlink(col)
    coll.objects.link(col)

    trim, orm, normal = build_textures()
    obj.data.materials.append(build_material(trim, orm, normal))

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"SAMPLE saved {out} dims=({WIDTH},{DEPTH},{HEIGHT})")
    return 0


if __name__ == "__main__":
    sys.exit(main())
