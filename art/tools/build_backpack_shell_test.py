"""测试：HQ-06 背包硬壳。保留旧包作内衬，外面加一个能完全包住旧包的圆角箱体。

旧包世界 bbox 约 x 0.12..0.336、y -0.19..0.19、z 0.82..1.28；
新壳做 x 0.115..0.375、y -0.205..0.205、z 0.805..1.325，前袋/顶盖/提手/拉链。
"""
from __future__ import annotations

import math
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT_DIR = ROOT / "reports/archive/hero-quality"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"


def box(name, center, size, bevel=0.02, mat=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = (size[0], size[1], size[2])
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        m = obj.modifiers.new("Bevel", "BEVEL")
        m.width = bevel
        m.segments = 3
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.shade_smooth()
    if mat:
        obj.data.materials.append(mat)
    return obj


dark = bpy.data.materials.new("PackNavy")
dark.diffuse_color = (0.028, 0.036, 0.055, 1.0)
light = bpy.data.materials.new("ZipGray")
light.diffuse_color = (0.35, 0.37, 0.40, 1.0)

parts = []
parts.append(box("PackMain", (0.245, 0.0, 1.065), (0.260, 0.400, 0.520), 0.035, dark))
parts.append(box("PackFrontPocket", (0.383, 0.0, 0.985), (0.045, 0.280, 0.180), 0.018, dark))
parts.append(box("PackLid", (0.250, 0.0, 1.330), (0.275, 0.410, 0.045), 0.015, dark))
parts.append(box("PackZipMain", (0.383, 0.0, 1.135), (0.008, 0.300, 0.010), 0.002, light))
parts.append(box("PackZipPocket", (0.408, 0.0, 1.070), (0.008, 0.240, 0.010), 0.002, light))
parts.append(box("PackSideL", (0.250, -0.208, 0.985), (0.160, 0.035, 0.160), 0.014, dark))
parts.append(box("PackSideR", (0.250, 0.208, 0.985), (0.160, 0.035, 0.160), 0.014, dark))
# 提手：半个环用 torus 旋转成 YZ 平面
bpy.ops.mesh.primitive_torus_add(major_radius=0.052, minor_radius=0.009,
                                 major_segments=28, minor_segments=8,
                                 location=(0.255, 0.0, 1.355),
                                 rotation=(0.0, math.pi / 2, 0.0))
handle = bpy.context.object
handle.name = "PackHandle"
handle.data.materials.append(dark)
bpy.ops.object.shade_smooth()
parts.append(handle)

# 合并所有件，便于导出一个配件对象
bpy.ops.object.select_all(action="DESELECT")
for obj in parts:
    obj.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
pack = bpy.context.object
pack.name = "HeroPackShell"

# 渲染背面/四分之三
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.studio_light = "paint.sl"
scene.display.shading.show_shadows = False
scene.display.shading.show_cavity = True
scene.display.shading.cavity_type = "WORLD"
scene.display.shading.color_type = "MATERIAL"
scene.render.resolution_x = 700
scene.render.resolution_y = 1000
scene.render.image_settings.file_format = "PNG"
scene.view_settings.view_transform = "Standard"
cam_data = bpy.data.cameras.new("Cam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 2.0
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
target = bpy.data.objects.new("Target", None)
scene.collection.objects.link(target)
target.location = Vector((0.15, 0, 0.95))
con = cam.constraints.new("TRACK_TO")
con.target = target
con.track_axis = "TRACK_NEGATIVE_Z"
con.up_axis = "UP_Y"
cam.location = Vector((3.0, 0, 0.95))
scene.render.filepath = str(OUT_DIR / "backpack-shell-test-back.png")
bpy.ops.render.render(write_still=True)
cam.location = Vector((2.3, -1.8, 1.15))
scene.render.filepath = str(OUT_DIR / "backpack-shell-test-three-quarter.png")
bpy.ops.render.render(write_still=True)
print("RENDERED backpack shell tests")
