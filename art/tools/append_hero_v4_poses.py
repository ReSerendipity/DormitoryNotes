"""WO-09 姿态动作合入：把 UniMate 产出的动作 FBX 追加为主角 v4 的新 clip。

    blender -b --factory-startup -P art/tools/append_hero_v4_poses.py -- \
        <base.glb> <out.glb> <clipName>=<motion.fbx> [<clipName>=<motion.fbx> ...]

例：
    ... -- assets/art/models/avatar/ai_hero_v4_all.glb \
            assets/art/models/avatar/ai_hero_v4_poses.glb \
            crouch_idle=assets/art/raw/ai_hero_v4_crouch_idle.fbx \
            look_back=assets/art/raw/ai_hero_v4_look_back.fbx \
            sit=assets/art/raw/ai_hero_v4_sit.fbx

口径（实测 2026-12-02，三条 UniMate 产物都是 67 骨、与 base 骨名 100% 同名）：
- 只取骨架动画；动作 FBX 自带的整模网格删掉，不进交付。
- 旋转按**骨骼局部四元数**直传：两套骨架是同一份 Tripo 绑骨，只是整体差一个 up 轴
  旋转（GLB 是 Z-up 且对象无旋转；FBX 是 Y-up 且对象带 +90°X）。整体刚性旋转不改变
  父子相对静止朝向，所以 bone-local 旋转可以一一对应，不需要 retarget 那套世界空间补偿。
- 位移不同：Hips 的 location 是**骨架空间**偏移，两套骨架的骨架空间差那个 +90°X，
  所以要先 Rx(+90°) 转轴，再按髋高比例缩放；子骨（一般为 0）只缩放不转轴。
- clip 时长 60 帧 @30fps = 2.0s；loop 标记 UniMate 不给，由引擎侧决定。
"""
import os
import re
import sys

import bpy

raw = sys.argv[sys.argv.index("--") + 1:]
if len(raw) < 3:
    raise SystemExit("用法: blender -b -P append_hero_v4_poses.py -- <base.glb> <out.glb> <name>=<motion.fbx> ...")
# 只有路径要绝对化（Blender 无头进程的相对基准不是仓库根）；name=path 得先拆开再取 path
BASE = os.path.abspath(raw[0])
OUT = os.path.abspath(raw[1])
CLIPS = []
for spec in raw[2:]:
    name, sep, path = spec.partition("=")
    path = os.path.abspath(path)
    if not sep or not os.path.isfile(path):
        raise SystemExit(f"CLIP 参数不合法: {spec}")
    CLIPS.append((name, path))

FPS = 30.0


def norm(bone_name):
    return re.sub(r"[^a-z0-9]", "", bone_name.lower())


def objects_since(before):
    return [o for o in bpy.context.scene.objects if o.name not in before]


def bone_map(src_arm, dst_arm):
    dst_by_norm = {}
    for b in dst_arm.data.bones:
        dst_by_norm.setdefault(norm(b.name), b.name)
    mapping = {}
    for b in src_arm.data.bones:
        if b.name in dst_arm.data.bones:
            mapping[b.name] = b.name
        elif norm(b.name) in dst_by_norm:
            mapping[b.name] = dst_by_norm[norm(b.name)]
    return mapping


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    before = {o.name for o in bpy.context.scene.objects}
    bpy.ops.import_scene.gltf(filepath=BASE)
    base_objs = objects_since(before)
    dst = next((o for o in base_objs if o.type == "ARMATURE"), None)
    if dst is None:
        raise SystemExit("POSE_FAIL base glb 没有骨架")
    meshes = [o.name for o in base_objs if o.type == "MESH"]
    if dst.animation_data is None:
        dst.animation_data_create()
    dst.animation_data.use_nla = False
    keep_actions = sorted(a.name for a in bpy.data.actions)
    print(f"POSE_BASE arm={dst.name} bones={len(dst.data.bones)} meshes={meshes} "
          f"actions={keep_actions}")

    for pb in dst.pose.bones:
        pb.rotation_mode = "QUATERNION"

    for name, path in CLIPS:
        # 幂等：基线里若已有同名 clip（重跑过一次），先删掉再写，否则导出会有两个同名 action
        stale = bpy.data.actions.get(name)
        if stale is not None:
            if dst.animation_data and dst.animation_data.action == stale:
                dst.animation_data.action = None
            bpy.data.actions.remove(stale)
            keep_actions.remove(name)
        before = {o.name for o in bpy.context.scene.objects}
        bpy.ops.import_scene.fbx(filepath=path)
        added = objects_since(before)
        src = next((o for o in added if o.type == "ARMATURE"), None)
        if src is None:
            raise SystemExit(f"POSE_FAIL {name}: 动作 FBX 里没有骨架")
        act = src.animation_data.action if src.animation_data else None
        if act is None:
            act = next((a for a in bpy.data.actions if a.name not in keep_actions), None)
        if act is None:
            raise SystemExit(f"POSE_FAIL {name}: 动作 FBX 没有动画")
        src.animation_data_create()
        src.animation_data.use_nla = False
        for track in list(src.animation_data.nla_tracks):
            src.animation_data.nla_tracks.remove(track)
        src.animation_data.action = act
        slots = list(getattr(act, "slots", []))
        if slots:
            src.animation_data.action_slot = slots[0]
        lo, hi = int(round(act.frame_range[0])), int(round(act.frame_range[1]))

        mapping = bone_map(src, dst)
        print(f"POSE_CLIP {name} action={act.name} frames={lo}..{hi} "
              f"mapped={len(mapping)}/{len(src.data.bones)}")
        if len(mapping) < len(src.data.bones):
            miss = [b.name for b in src.data.bones if b.name not in mapping]
            raise SystemExit(f"POSE_FAIL {name}: 有源骨没对上目标骨 {miss[:8]}")

        # 位移增益：两套骨架同轴同结构，只差「骨架尺寸比 ÷ 对象缩放比」。
        # 用世界髋高比（与 Y-up/Z-up 无关）再除对象缩放，避免把轴约定写进公式。
        base_hips_w = (dst.matrix_world @ dst.data.bones["Hips"].matrix_local.translation).z
        mot_hips_w = (src.matrix_world @ src.data.bones["Hips"].matrix_local.translation).z
        gain = (base_hips_w / mot_hips_w) * (src.matrix_world.to_scale().x /
                                             dst.matrix_world.to_scale().x)
        print(f"POSE_CLIP {name} hips_gain={gain:.4f} "
              f"(base_hips_w {base_hips_w:.4f} / mot_hips_w {mot_hips_w:.4f})")

        dst.animation_data.action = None
        for f in range(lo, hi + 1):
            bpy.context.scene.frame_set(f)
            out_f = f - lo + 1
            for sbn, dbn in mapping.items():
                spb = src.pose.bones[sbn]
                dpb = dst.pose.bones[dbn]
                dpb.rotation_mode = "QUATERNION"
                dpb.rotation_quaternion = spb.rotation_quaternion.copy()
                dpb.keyframe_insert("rotation_quaternion", frame=out_f)
                if spb.location.length > 1e-6:
                    # pb.location 是骨局部轴上的偏移，两套骨架同轴同结构，直接按增益缩放即可；
                    # 早先乘 Rx(+90°) 转世界轴会把下蹲量转到侧向，髋高纹丝不动。
                    dpb.location = spb.location * gain
                    dpb.keyframe_insert("location", frame=out_f)
        action = dst.animation_data.action
        action.name = name
        action.use_fake_user = True
        keep_actions.append(name)

        for ob in objects_since(before):
            bpy.data.objects.remove(ob, do_unlink=True)
        print(f"POSE_CLIP {name} written frames=1..{hi - lo + 1}")

    # 动作 FBX 自带的 action 块不能留在库里，否则会被当成额外 clip 一起导出
    for a in list(bpy.data.actions):
        if a.name not in keep_actions:
            bpy.data.actions.remove(a)

    # 导出前把活动 clip 复位成 idle：GLB 的默认动画会被 build_crowd_v5.py 这类
    # 「取第 1 帧当静止姿态」的下游当成站姿，留着最后写入的 sit 会烘出一群坐地的人群。
    idle = bpy.data.actions.get("idle")
    if idle is not None:
        dst.animation_data.action = idle
        slots = list(getattr(idle, "slots", []))
        if slots:
            dst.animation_data.action_slot = slots[0]
        bpy.context.scene.frame_set(int(round(idle.frame_range[0])))

    bpy.context.scene.render.fps = int(FPS)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for nm in [dst.name] + meshes:
        o = bpy.data.objects.get(nm)
        if o:
            o.select_set(True)
    bpy.context.view_layer.objects.active = dst
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=OUT, export_format="GLB", use_selection=True,
        export_apply=False, export_yup=True, export_materials="EXPORT",
        export_animations=True, export_animation_mode="ACTIONS",
        export_nla_strips=False, export_optimize_animation_size=False,
        export_frame_range=True, export_force_sampling=True)
    print(f"POSE_EXPORT {OUT} {os.path.getsize(OUT)} bytes actions={keep_actions}")


if __name__ == "__main__":
    main()
