"""HQ-02：把 v4 高模身体的 basecolor/normal/AO 烘到低模身体 UV。

前置事实（HQ-01）：
- 低模 hero_body 107,700 tris，UV 与高模 FBX 不一致；
- 高模 hero_body 1,345,622 tris，rest pose 下 bbox 恰好是低模的 1/1.7001；
- 因此必须走 selected-to-active 烘焙，不能直接复用 .fbm 贴图。

用法：
    blender -b --factory-startup -P art/tools/bake_hero_body_pbr.py -- --res 2048
输出：
    assets/art/models/avatar/hero_v4_hq/body_basecolor_{res}.png
    assets/art/models/avatar/hero_v4_hq/body_normal_{res}.png
    assets/art/models/avatar/hero_v4_hq/body_ao_2k.png
    assets/art/models/avatar/hero_v4_hq/body_orm_2k.png
    reports/archive/hero-quality/body-bake-preview-front.png / back.png
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
FBX = ROOT / "assets/art/raw/ai_hero_v4_headed_rigged.fbx"
TEX = ROOT / "assets/art/models/avatar/hero_v4_hq"
OUT = ROOT / "reports/archive/hero-quality"
TEX.mkdir(parents=True, exist_ok=True)
OUT.mkdir(parents=True, exist_ok=True)

FBX_SCALE = 1.7001


def parse_res() -> int:
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1:]
    parser = argparse.ArgumentParser()
    parser.add_argument("--res", type=int, default=2048)
    return parser.parse_args(argv).res


def new_image(name: str, size: int, color, colorspace: str = "sRGB", alpha: bool = False):
    img = bpy.data.images.new(name, width=size, height=size, alpha=alpha)
    img.generated_color = color
    img.colorspace_settings.name = colorspace
    return img


def bake_target_material(name: str):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat, tex


def assign_bake_target(obj, mat, img):
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    tex = next(n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE")
    tex.image = img
    tex.select = True
    mat.node_tree.nodes.active = tex
    return tex


def select_only(objs):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objs:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objs[-1]


def save_image(img, path: Path):
    path.parent.mkdir(parents=True, exist_ok=True)
    img.filepath_raw = str(path)
    img.file_format = "PNG"
    img.save()
    print("SAVED", path)


def world_bbox(obj):
    deps = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(deps)
    mesh = ev.to_mesh()
    pts = [obj.matrix_world @ v.co for v in mesh.vertices]
    ev.to_mesh_clear()
    return (
        min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts),
        max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts),
    )


def main():
    res = parse_res()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(GLB))

    low_body = bpy.data.objects.get("hero_body")
    low_head = bpy.data.objects.get("hero_head")
    if low_body is None:
        raise SystemExit("low hero_body missing")

    # 所有骨架强制 rest pose，避免 GLB 当前帧姿态与 FBX rest pose 错位。
    for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
        arm.data.pose_position = "REST"
    bpy.context.view_layer.update()

    bpy.ops.import_scene.fbx(filepath=str(FBX), use_custom_props=True)
    for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
        arm.data.pose_position = "REST"
    fbx_arms = [o for o in bpy.context.scene.objects if o.type == "ARMATURE" and o.name.endswith(".001")]
    if not fbx_arms:
        raise SystemExit("FBX armature missing")
    fbx_arm = fbx_arms[0]
    fbx_arm.scale = (FBX_SCALE, FBX_SCALE, FBX_SCALE)
    bpy.context.view_layer.update()

    high_body = bpy.data.objects.get("hero_body.001")
    if high_body is None:
        raise SystemExit("high hero_body.001 missing")

    print("LOW_BBOX", tuple(round(v, 4) for v in world_bbox(low_body)))
    print("HIGH_BBOX", tuple(round(v, 4) for v in world_bbox(high_body)))
    print("HIGH_TRIS", len(high_body.data.loop_triangles) if high_body.data.loop_triangles else "not-calculated")

    # 清理：只保留被烘的低模身体和高模身体。
    for obj in bpy.context.scene.objects:
        if obj.type == "MESH" and obj not in {low_body, high_body}:
            obj.hide_render = True
            obj.hide_viewport = True
    low_head.hide_render = True
    low_head.hide_viewport = True

    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 1
    scene.cycles.use_denoising = False
    scene.render.bake.margin = 16
    scene.render.bake.use_clear = True
    scene.render.bake.use_selected_to_active = True
    scene.render.bake.cage_extrusion = 0.02
    scene.render.bake.max_ray_distance = 0.08

    # 低模烘焙材质：一个 Principled + 一个目标图节点。
    mat, _ = bake_target_material("HQ_Body_Bake")
    low_body.data.materials.clear()
    low_body.data.materials.append(mat)

    # 1) basecolor
    base_img = new_image(f"body_basecolor_{res}", res, (0.5, 0.5, 0.5, 1.0), "sRGB", False)
    assign_bake_target(low_body, mat, base_img)
    select_only([high_body, low_body])
    bpy.context.view_layer.objects.active = low_body
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, margin=16, use_clear=True,
                        use_selected_to_active=True, cage_extrusion=0.02)
    save_image(base_img, TEX / f"body_basecolor_{res}.png")

    # 2) normal
    normal_img = new_image(f"body_normal_{res}", res, (0.5, 0.5, 1.0, 1.0), "Non-Color", False)
    assign_bake_target(low_body, mat, normal_img)
    select_only([high_body, low_body])
    bpy.context.view_layer.objects.active = low_body
    bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT", margin=16, use_clear=True,
                        use_selected_to_active=True, cage_extrusion=0.02)
    save_image(normal_img, TEX / f"body_normal_{res}.png")

    # 3) AO（只烘低模自身，避免高模遮挡）
    high_body.hide_render = True
    high_body.hide_viewport = True
    ao_res = 2048
    ao_img = new_image("body_ao_2k", ao_res, (1.0, 1.0, 1.0, 1.0), "Non-Color", False)
    assign_bake_target(low_body, mat, ao_img)
    select_only([low_body])
    scene.cycles.samples = 32
    scene.world = bpy.data.worlds.new("HQ_Bake_World")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.8, 0.8, 0.8, 1)
    bg.inputs["Strength"].default_value = 0.8
    scene.world.light_settings.distance = 0.25
    bpy.ops.object.bake(type="AO", margin=16, use_clear=True, use_selected_to_active=False)
    save_image(ao_img, TEX / "body_ao_2k.png")

    # 4) ORM：R=AO, G=roughness(0.60), B=0
    print("AO_BAKED", ao_img.size[:])


if __name__ == "__main__":
    main()
