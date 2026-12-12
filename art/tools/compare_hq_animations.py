"""逐帧对比 HQ 与原始 v4 的全部骨骼姿态，确认 7 条动作未被改坏。"""
from __future__ import annotations

from pathlib import Path
import math

import bpy

ROOT = Path(__file__).resolve().parents[2]
HQ = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"
V4 = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"


def load_pose_data(path: Path) -> dict:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path))
    arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    arm.animation_data_create()
    data = {"bones": [b.name for b in arm.pose.bones], "actions": {}}
    for action in sorted(bpy.data.actions, key=lambda a: a.name):
        arm.animation_data.action = action
        start, end = action.frame_range
        frames = list(range(int(round(start)), int(round(end)) + 1))
        samples = {}
        for frame in frames:
            bpy.context.scene.frame_set(frame)
            bpy.context.view_layer.update()
            samples[frame] = {
                b.name: b.matrix.copy()
                for b in arm.pose.bones
            }
        data["actions"][action.name] = samples
    return data


hq = load_pose_data(HQ)
v4 = load_pose_data(V4)
print("BONES", len(hq["bones"]), len(v4["bones"]), "SAME", hq["bones"] == v4["bones"])
print("ACTIONS", sorted(hq["actions"]), sorted(v4["actions"]))
all_max_t = 0.0
all_max_r = 0.0
for action_name in sorted(hq["actions"]):
    hq_frames = hq["actions"][action_name]
    v4_frames = v4["actions"][action_name]
    common = sorted(set(hq_frames) & set(v4_frames))
    max_t = 0.0
    max_r = 0.0
    worst_bone = ""
    for frame in common:
        for bone_name in hq["bones"]:
            a = hq_frames[frame][bone_name]
            b = v4_frames[frame][bone_name]
            dt = (a.translation - b.translation).length
            qa = a.to_quaternion()
            qb = b.to_quaternion()
            dot = min(1.0, abs(qa.dot(qb)))
            angle = 2.0 * math.acos(dot)
            if dt > max_t or angle > max_r:
                if dt > max_t:
                    max_t = dt
                if angle > max_r:
                    max_r = angle
                    worst_bone = bone_name
    all_max_t = max(all_max_t, max_t)
    all_max_r = max(all_max_r, max_r)
    print(
        f"ACTION {action_name} frames={len(common)} "
        f"max_translation={max_t:.8f}m max_rotation={max_r:.8f}rad worst_bone={worst_bone}"
    )
print(f"TOTAL max_translation={all_max_t:.8f}m max_rotation={all_max_r:.8f}rad")
