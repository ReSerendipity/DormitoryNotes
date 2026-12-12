"""HQ 基线：原样重导 v4（60fps / 切线 / 无内嵌贴图），不替换任何几何。

前面的背包替换与连通块缩放都会撕裂外套，已判弃；HQ 文件先保持 v4 几何，
运行时只换材质/加载顺序，等背包做精确部件分割后再动。
"""
from __future__ import annotations

from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 60
bpy.ops.import_scene.gltf(filepath=str(GLB))

arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
body = bpy.data.objects["hero_body"]
head = bpy.data.objects["hero_head"]

bpy.ops.object.select_all(action="DESELECT")
for obj in (arm, body, head):
    obj.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.gltf(
    filepath=str(OUT), export_format="GLB", use_selection=True,
    export_yup=True, export_apply=False, export_animations=True,
    export_animation_mode="ACTIONS", export_nla_strips=False,
    export_skins=True, export_morph=False, export_materials="EXPORT",
    export_image_format="NONE", export_texcoords=True,
    export_normals=True, export_tangents=True,
)
print("HQ_EXPORTED", OUT, OUT.stat().st_size)
