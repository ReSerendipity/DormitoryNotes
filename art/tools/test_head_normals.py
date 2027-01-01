"""对比头部「保留自定义法线 / 清除自定义法线」在正面近景的差异，查下巴竖线。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT = ROOT / "reports/archive/hero-quality"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
head = bpy.data.objects["hero_head"]
body = bpy.data.objects.get("hero_body")
if body:
    body.hide_render = True
for child in list(head.children):
    child.hide_render = True

# 中性灰材质，纯看几何/法线
mat = bpy.data.materials.new("FlatGray")
mat.use_nodes = True
bsdf = mat.node_tree.nodes.get("Principled BSDF")
bsdf.inputs["Base Color"].default_value = (0.62, 0.62, 0.62, 1.0)
bsdf.inputs["Roughness"].default_value = 0.55
head.data.materials.clear()
head.data.materials.append(mat)

scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.studio_light = "paint.sl"
scene.display.shading.show_shadows = True
scene.display.shading.show_cavity = True
scene.display.shading.cavity_type = "WORLD"
scene.display.shading.color_type = "MATERIAL"
scene.render.resolution_x = 900
scene.render.resolution_y = 1100
scene.render.image_settings.file_format = "PNG"
scene.view_settings.view_transform = "Standard"

cam_data = bpy.data.cameras.new("Cam")
cam_data.lens = 85
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
target = bpy.data.objects.new("Target", None)
scene.collection.objects.link(target)
target.location = Vector((-0.19, 0, 1.51))
con = cam.constraints.new("TRACK_TO")
con.target = target
con.track_axis = "TRACK_NEGATIVE_Z"
con.up_axis = "UP_Y"
cam.location = Vector((-1.0, 0, 1.53))

scene.render.filepath = str(OUT / "head-normals-custom.png")
bpy.ops.render.render(write_still=True)

# 清除自定义拆分法线并重算法线
bpy.context.view_layer.objects.active = head
head.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.customdata_custom_splitnormals_clear()
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.shade_smooth()
head.data.update()
scene.render.filepath = str(OUT / "head-normals-cleared.png")
bpy.ops.render.render(write_still=True)
print("RENDERED normal compare")
