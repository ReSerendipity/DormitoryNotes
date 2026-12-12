"""打印 body 的材质槽、顶点组与前侧 X 分布，供前片蒙皮/UV 使用。"""
from __future__ import annotations

from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
body = bpy.data.objects["hero_body"]
print("MATS", [s.material.name if s.material else None for s in body.material_slots])
print("VGROUPS", [g.name for g in body.vertex_groups])
print("UVS", [uv.name for uv in body.data.uv_layers])
print("OBJ_MATRIX", [round(x, 4) for x in body.matrix_world.to_translation()], [round(x, 4) for x in body.matrix_world.to_scale()])
