"""检查 v4 sprint FBX 的骨架、动作长度和脚踝行程；只读取，不改资产。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
ASSETS = [
    ROOT / "assets/art/raw/ai_hero_v4_sprint.fbx",
    ROOT / "assets/art/raw/ai_hero_v4_sprint_hymotion.fbx",
    ROOT / "assets/art/raw/ai_hero_v3_walk.fbx",
]


def sample_asset(path: Path) -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), automatic_bone_orientation=True)
    arms = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    if not arms:
        print(f"\nASSET {path.name} NO_ARMATURE")
        return
    arm = arms[0]
    print(f"\nASSET {path.name} arm={arm.name} bones={len(arm.data.bones)}")
    print("BONES", sorted(b.name for b in arm.data.bones))
    print("ACTIONS", sorted(a.name for a in bpy.data.actions))
    arm.animation_data_create()
    for action in sorted(bpy.data.actions, key=lambda a: a.name):
        arm.animation_data.action = action
        start, end = action.frame_range
        print(f"CLIP {action.name} range={start:.2f}..{end:.2f}")
        for bone_name in ("Left_Foot", "Right_Foot", "Left_Toe", "Right_Toe"):
            bone = arm.pose.bones.get(bone_name)
            if bone is None:
                print(f"BONE {bone_name} MISSING")
                continue
            pts: list[Vector] = []
            for i in range(61):
                frame = start + (end - start) * i / 60
                bpy.context.scene.frame_set(int(round(frame)))
                bpy.context.view_layer.update()
                pts.append(bone.matrix.translation.copy())
            mins = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
            maxs = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
            rng = maxs - mins
            axis = max(range(3), key=lambda i: rng[i])
            print(f"BONE {bone_name} range={tuple(round(v,4) for v in rng)} "
                  f"maxAxis={'XYZ'[axis]}={rng[axis]:.4f}")


for asset in ASSETS:
    sample_asset(asset)
