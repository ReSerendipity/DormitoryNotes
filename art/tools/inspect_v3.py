"""快速审计 v3：对象/三角面/材质/包围盒，判断是否有独立背包与干净前片。"""
from __future__ import annotations

from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v3_all.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"
bpy.context.view_layer.update()
for o in bpy.context.scene.objects:
    if o.type == "MESH":
        me = o.data
        tris = sum(len(p.vertices) - 2 for p in me.polygons)
        pts = [o.matrix_world @ v.co for v in me.vertices]
        lo = tuple(round(min(p[i] for p in pts), 3) for i in range(3))
        hi = tuple(round(max(p[i] for p in pts), 3) for i in range(3))
        print("MESH", o.name, "verts", len(me.vertices), "tris", tris, "mats", [s.material.name if s.material else None for s in o.material_slots], "bbox", lo, hi)
    elif o.type == "ARMATURE":
        print("ARM", o.name, "bones", len(o.data.bones))
print("ACTIONS", [a.name for a in bpy.data.actions])
