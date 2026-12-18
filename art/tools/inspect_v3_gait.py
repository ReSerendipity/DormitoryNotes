"""检查 v3 GLB 的 walk/run 手脚行程。"""
from pathlib import Path
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
p = ROOT / "assets" / "art" / "models" / "avatar" / "ai_hero_v3_all.glb"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(p))
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
print("BONES", len(arm.data.bones))
arm.animation_data_create()
for name in ("walk", "run"):
    a = bpy.data.actions.get(name)
    if not a:
        print("MISSING", name)
        continue
    arm.animation_data.action = a
    s, e = a.frame_range
    print("CLIP", name, s, e)
    for bn in ("Left_Foot", "Right_Foot", "Left_Hand", "Right_Hand"):
        b = arm.pose.bones.get(bn)
        if not b:
            print("MISSING", bn)
            continue
        pts = []
        for i in range(61):
            f = s + (e - s) * i / 60
            bpy.context.scene.frame_set(int(round(f)))
            bpy.context.view_layer.update()
            pts.append(b.matrix.translation.copy())
        mn = Vector((min(q.x for q in pts), min(q.y for q in pts), min(q.z for q in pts)))
        mx = Vector((max(q.x for q in pts), max(q.y for q in pts), max(q.z for q in pts)))
        r = mx - mn
        print("BONE", bn, "RANGE", tuple(round(v, 3) for v in r))
