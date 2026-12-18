"""诊断 HQ 手臂骨骼方向与 idle 姿态，寻找自然下垂的修正轴。"""
from pathlib import Path
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
p = ROOT / "assets" / "art" / "models" / "avatar" / "ai_hero_v4_hq.glb"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 60
bpy.ops.import_scene.gltf(filepath=str(p))
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
arm.animation_data_create()
arm.animation_data.action = bpy.data.actions.get("idle")
bpy.context.scene.frame_set(17)
bpy.context.view_layer.update()
for name in ("Left_Shoulder", "Left_UpperArm", "Left_LowerArm", "Left_Hand",
             "Right_Shoulder", "Right_UpperArm", "Right_LowerArm", "Right_Hand"):
    b = arm.data.bones.get(name)
    pb = arm.pose.bones.get(name)
    if b is None or pb is None:
        print("MISSING", name)
        continue
    h = b.head_local
    t = b.tail_local
    ph = pb.head
    pt = pb.tail
    print("BONE", name, "REST_HEAD", tuple(round(v,3) for v in h), "REST_TAIL", tuple(round(v,3) for v in t),
          "REST_DIR", tuple(round(v,3) for v in (t-h).normalized()),
          "POSE_HEAD", tuple(round(v,3) for v in ph), "POSE_TAIL", tuple(round(v,3) for v in pt),
          "POSE_DIR", tuple(round(v,3) for v in (pt-ph).normalized()))
