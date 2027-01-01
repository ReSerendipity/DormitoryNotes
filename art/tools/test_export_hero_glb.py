"""测试：把 v4 GLB 原样导入再导出，检查骨骼/动画/材质能否保留。"""
from __future__ import annotations

from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT = ROOT / "reports/archive/hero-quality/_test_export.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 60
bpy.ops.import_scene.gltf(filepath=str(GLB))
print("ACTIONS", [a.name for a in bpy.data.actions])
print("OBJECTS", [(o.name, o.type) for o in bpy.context.scene.objects])

# 只选骨架和两个角色网格
bpy.ops.object.select_all(action="DESELECT")
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
arm.select_set(True)
for name in ("hero_body", "hero_head"):
    obj = bpy.data.objects.get(name)
    if obj:
        obj.select_set(True)
bpy.context.view_layer.objects.active = arm

bpy.ops.export_scene.gltf(
    filepath=str(OUT),
    export_format="GLB",
    use_selection=True,
    export_yup=True,
    export_apply=False,
    export_animations=True,
    export_animation_mode="ACTIONS",
    export_nla_strips=False,
    export_skins=True,
    export_morph=False,
    export_materials="EXPORT",
    export_image_format="NONE",
    export_texcoords=True,
    export_normals=True,
    export_tangents=True,
)
print("EXPORTED", OUT, OUT.stat().st_size)
