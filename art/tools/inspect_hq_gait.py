"""量 HQ GLB 的 walk/run 脚踝行程：Blender 侧原始 clip 对照，不改资产。"""
from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
ASSETS = [
    ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb",
    ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb",
]


def sample_asset(path: Path) -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path))
    arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    print(f"\nASSET {path.name} arm={arm.name} bones={len(arm.data.bones)}")
    print("ACTIONS", sorted(a.name for a in bpy.data.actions))
    arm.animation_data_create()
    for clip_name in sorted(a.name for a in bpy.data.actions):
        action = bpy.data.actions.get(clip_name)
        if action is None:
            continue
        arm.animation_data.action = action
        start, end = action.frame_range
        print(f"CLIP {clip_name} range={start:.2f}..{end:.2f} seconds?={action.use_frame_range}")
        for bone_name in ("Left_Foot", "Right_Foot"):
            bone = arm.pose.bones.get(bone_name)
            if bone is None:
                print(f"BONE {bone_name} MISSING")
                continue
            pts: list[Vector] = []
            steps = 60
            for i in range(steps + 1):
                frame = start + (end - start) * i / steps
                bpy.context.scene.frame_set(int(round(frame)))
                bpy.context.view_layer.update()
                pts.append(bone.matrix.translation.copy())
            mins = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
            maxs = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
            rng = maxs - mins
            axis = max(range(3), key=lambda i: rng[i])
            print(f"BONE {bone_name} min={tuple(round(v,4) for v in mins)} "
                  f"max={tuple(round(v,4) for v in maxs)} range={tuple(round(v,4) for v in rng)} "
                  f"maxAxis={'XYZ'[axis]}={rng[axis]:.4f}")


for asset in ASSETS:
    sample_asset(asset)
