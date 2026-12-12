"""检查 v4 GLB 与高模 FBX 同场景下的变换/包围盒，为 HQ-02 烘焙做准备。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
FBX = ROOT / "assets/art/raw/ai_hero_v4_headed_rigged.fbx"


def world_bbox(obj):
    deps = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(deps)
    mesh = ev.to_mesh()
    pts = [obj.matrix_world @ v.co for v in mesh.vertices]
    ev.to_mesh_clear()
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi


def dump(tag):
    print("=" * 20, tag)
    for obj in bpy.context.scene.objects:
        if obj.type not in {"MESH", "ARMATURE"}:
            continue
        if obj.type == "ARMATURE":
            print(f"ARMATURE {obj.name!r} loc={tuple(round(v,4) for v in obj.location)} scale={tuple(round(v,4) for v in obj.scale)} bones={len(obj.data.bones)}")
            continue
        mesh = obj.data
        mesh.calc_loop_triangles()
        lo, hi = world_bbox(obj)
        print(
            f"MESH {obj.name!r} mesh={mesh.name!r} tris={len(mesh.loop_triangles)} verts={len(mesh.vertices)} "
            f"loc={tuple(round(v,4) for v in obj.location)} scale={tuple(round(v,4) for v in obj.scale)} "
            f"rot={tuple(round(v,4) for v in obj.rotation_euler)} "
            f"lo={tuple(round(v,4) for v in lo)} hi={tuple(round(v,4) for v in hi)} "
            f"mats={[s.material.name if s.material else None for s in obj.material_slots]}"
        )


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(GLB))
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"
bpy.context.view_layer.update()
dump("GLB_REST")
bpy.ops.import_scene.fbx(filepath=str(FBX), use_custom_props=True)
for arm in [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]:
    arm.data.pose_position = "REST"
bpy.context.view_layer.update()
dump("GLB+FBX_REST")
