"""打印 v4 骨架关键骨位与身体包围盒，供 HQ-06 配件定位。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"
    print("ARMATURE", arm.name, "matrix", tuple(round(v, 4) for v in arm.matrix_world.translation))
    for b in arm.data.bones:
        if any(k in b.name for k in ("Foot", "Toe", "Chest", "Spine", "Neck", "Head", "Shoulder", "UpperArm", "Hips")):
            h = arm.matrix_world @ b.head_local
            t = arm.matrix_world @ b.tail_local
            print(f"BONE {b.name:24s} head=({h.x:.4f},{h.y:.4f},{h.z:.4f}) tail=({t.x:.4f},{t.y:.4f},{t.z:.4f})")
for name in ("hero_body", "hero_head"):
    obj = bpy.data.objects[name]
    pts = [obj.matrix_world @ v.co for v in obj.data.vertices]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    print(f"BBOX {name} lo=({lo.x:.4f},{lo.y:.4f},{lo.z:.4f}) hi=({hi.x:.4f},{hi.y:.4f},{hi.z:.4f})")
