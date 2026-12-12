"""HQ 前片修复后的 GLB 规格复核：三角面/材质/骨骼/clip。"""
from __future__ import annotations

from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
total = 0
for o in bpy.context.scene.objects:
    if o.type == "MESH":
        me = o.data
        tris = sum(len(p.vertices) - 2 for p in me.polygons)
        total += tris
        print("MESH", o.name, "tris", tris, "mats", [s.material.name if s.material else None for s in o.material_slots])
    elif o.type == "ARMATURE":
        print("ARM", o.name, "bones", len(o.data.bones))
print("TOTAL_TRIS", total)
print("ACTIONS", sorted(a.name for a in bpy.data.actions))
print("MATERIALS", sorted(m.name for m in bpy.data.materials))
