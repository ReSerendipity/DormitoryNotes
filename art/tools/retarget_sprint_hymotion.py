"""把 HYMotion 5s 动作里的冲刺段（帧 125–145，20 帧一循环）重定向到 v4 主角骨架，
追加为第 4 条 clip `sprint`，与 idle/walk/run 一起导出。

用法：
  blender -b --factory-startup -P art/tools/retarget_sprint_hymotion.py -- \
      assets/art/models/avatar/ai_hero_v4_all.glb \
      assets/art/raw/ai_hero_v4_sprint_hymotion.fbx \
      assets/art/models/avatar/ai_hero_v4_all_sprint.glb
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
RIG, SRC, OUT = argv[0], argv[1], argv[2]

FPS = 30.0
START, END = 125, 145  # 含端点：125 与 145 同为左脚在前，20 帧 = 0.667s 一循环
SPRINT_FRAMES = END - START + 1

# SMPL-H（HYMotion）→ Tripo/Unity 命名
BONE_MAP = {
    "Pelvis": "Hips",
    "Spine1": "Spine",
    "Spine2": "Chest",
    "Spine3": "UpperChest",
    "Neck": "Neck",
    "Head": "Head",
    "L_Collar": "Left_Shoulder",
    "L_Shoulder": "Left_UpperArm",
    "L_Elbow": "Left_LowerArm",
    "L_Wrist": "Left_Hand",
    "L_Hip": "Left_UpperLeg",
    "L_Knee": "Left_LowerLeg",
    "L_Ankle": "Left_Foot",
    "L_Foot": "Left_Toes",
    "R_Collar": "Right_Shoulder",
    "R_Shoulder": "Right_UpperArm",
    "R_Elbow": "Right_LowerArm",
    "R_Wrist": "Right_Hand",
    "R_Hip": "Right_UpperLeg",
    "R_Knee": "Right_LowerLeg",
    "R_Ankle": "Right_Foot",
    "R_Foot": "Right_Toes",
}


def import_new(path, kind):
    before = {o.name for o in bpy.data.objects}
    if kind == "glb":
        bpy.ops.import_scene.gltf(filepath=path)
    else:
        bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o.name not in before]


def topo_bones(arm):
    depth = {}

    def walk(bone):
        if bone.name not in depth:
            depth[bone.name] = 0 if bone.parent is None else walk(bone.parent) + 1
        return depth[bone.name]

    for b in arm.data.bones:
        walk(b)
    return sorted(arm.data.bones, key=lambda b: depth[b.name])


def rest_rel_matrix(bone):
    if bone.parent is None:
        return bone.matrix_local.copy()
    return bone.parent.matrix_local.inverted() @ bone.matrix_local


def facing(arm, toe_names, ankle_names):
    toe = next((arm.data.bones.get(n) for n in toe_names if arm.data.bones.get(n)), None)
    ankle = next((arm.data.bones.get(n) for n in ankle_names if arm.data.bones.get(n)), None)
    if toe is None or ankle is None:
        return None
    d = (arm.matrix_world @ toe.head_local) - (arm.matrix_world @ ankle.head_local)
    d.z = 0.0
    return d.normalized() if d.length > 1e-4 else None


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = int(FPS)
    scene.render.fps_base = 1.0

    tgt_objs = import_new(RIG, "glb")
    tgt = [o for o in tgt_objs if o.type == "ARMATURE"][0]
    tgt_meshes = [o for o in tgt_objs if o.type == "MESH"]
    tgt.animation_data_create()
    tgt.animation_data.use_nla = False

    src_objs = import_new(SRC, "fbx")
    src = [o for o in src_objs if o.type == "ARMATURE"][0]
    ad = src.animation_data
    ad.use_nla = False
    for tr in list(ad.nla_tracks):
        tr.mute = True
    action = ad.action
    slots = list(getattr(action, "slots", []))
    if slots:
        ad.action_slot = slots[0]
    print(f"SPRINT_SRC action={action.name} range={tuple(round(v,1) for v in action.frame_range)} bones={len(src.data.bones)}")

    ws = src.matrix_world.to_quaternion()
    wt = tgt.matrix_world.to_quaternion()
    src_face = facing(src, ("L_Foot",), ("L_Ankle",))
    tgt_face = facing(tgt, ("Left_Toes",), ("Left_Foot",))
    yaw = Quaternion()
    if src_face is not None and tgt_face is not None:
        yaw = Quaternion((0.0, 0.0, 1.0),
                         math.atan2(src_face.cross(tgt_face).z, src_face.dot(tgt_face)))
    X = wt.inverted() @ yaw @ ws
    tgt_face_sp = wt.inverted().to_matrix() @ tgt_face if tgt_face is not None else None
    if tgt_face_sp is not None:
        tgt_face_sp.z = 0.0
        tgt_face_sp.normalize()
    print(f"SPRINT_YAW deg={math.degrees(yaw.angle):.1f} src_face={tuple(round(v,2) for v in src_face)} "
          f"tgt_face={tuple(round(v,2) for v in tgt_face)}")

    # 源骨架是 Y-up 且带 -90° 对象旋转，用世界 z 量髋高会得到负值（实测 -0.191）；
    # 改用「髋→双踝中点」的骨长比例，与朝向/上轴无关。
    src_leg = ((src.matrix_world @ src.pose.bones["Pelvis"].head)
               - 0.5 * ((src.matrix_world @ src.pose.bones["L_Ankle"].head)
                        + (src.matrix_world @ src.pose.bones["R_Ankle"].head))).length
    tgt_leg = ((tgt.matrix_world @ tgt.pose.bones["Hips"].head)
               - 0.5 * ((tgt.matrix_world @ tgt.pose.bones["Left_Foot"].head)
                        + (tgt.matrix_world @ tgt.pose.bones["Right_Foot"].head))).length
    hip_scale = tgt_leg / max(src_leg, 1e-6)
    print(f"SPRINT_SCALE leg_src={src_leg:.3f} leg_tgt={tgt_leg:.3f} k={hip_scale:.3f}")

    tgt_order = topo_bones(tgt)
    tgt_rest = {b.name: b.matrix_local.copy() for b in tgt.data.bones}
    tgt_rest_q = {n: m.to_quaternion() for n, m in tgt_rest.items()}
    rel = {b.name: rest_rel_matrix(b) for b in tgt.data.bones}
    parent_of = {b.name: (b.parent.name if b.parent else None) for b in tgt.data.bones}

    align = {}
    for s_name, t_name in BONE_MAP.items():
        if src.data.bones.get(s_name) is None or tgt.data.bones.get(t_name) is None:
            raise SystemExit(f"SPRINT_FAIL bone missing {s_name}->{t_name}")
        u_s = (X @ (src.data.bones[s_name].matrix_local.to_quaternion() @ Vector((0, 1, 0)))).normalized()
        u_t = (tgt_rest_q[t_name] @ Vector((0, 1, 0))).normalized()
        align[t_name] = u_s.rotation_difference(u_t)

    # 源 FBX 的 rest 骨位与动作姿态不在同一基准（Y-up 对象旋转导致 rest 髋高 -0.19），
    # 髋位移必须用「动作首帧」作基线，不能用 rest head，否则整只角色被抬高 1.1m。
    scene.frame_set(START)
    bpy.context.view_layer.update()
    src_hip0_w = src.matrix_world @ src.pose.bones["Pelvis"].head

    frames = []
    for frame in range(START, END + 1):
        scene.frame_set(frame)
        bpy.context.view_layer.update()
        desired = {}
        for s_name, t_name in BONE_MAP.items():
            p_s = src.pose.bones[s_name].matrix.to_quaternion()
            d_arm = p_s @ src.data.bones[s_name].matrix_local.to_quaternion().inverted()
            d = X @ d_arm @ X.inverted()
            o = align[t_name]
            desired[t_name] = o @ d @ o.inverted() @ tgt_rest_q[t_name]
        hip_w = ((src.matrix_world @ src.pose.bones["Pelvis"].head) - src_hip0_w) * hip_scale
        hip_target = wt.inverted().to_matrix() @ (yaw.to_matrix() @ hip_w)
        frames.append((desired, hip_target))
    print(f"SPRINT_SAMPLED frames={len(frames)}")

    # 源动作/对象必须清掉，否则 ACTIONS 导出模式会把 SMPL 原动作也写进 GLB
    src.animation_data.action = None
    bpy.data.actions.remove(action)
    for o in src_objs:
        bpy.data.objects.remove(o, do_unlink=True)

    hips_q_rest = tgt_rest_q["Hips"]
    ankle_rest_z = min((tgt_rest["Left_Foot"] @ Vector((0, 0, 0))).z,
                       (tgt_rest["Right_Foot"] @ Vector((0, 0, 0))).z)

    def build_pose(desired, hip_loc):
        basis = {}
        mats = {}
        for bone in tgt_order:
            name = bone.name
            parent = parent_of[name]
            parent_mat = mats[parent] if parent else Matrix.Identity(4)
            parent_q = parent_mat.to_quaternion()
            if name in desired:
                rest_rel_q = parent_q @ rel[name].to_quaternion()
                basis_q = rest_rel_q.inverted() @ desired[name]
                basis[name] = basis_q
                basis_mat = basis_q.to_matrix().to_4x4()
                if name == "Hips":
                    basis_mat = Matrix.Translation(hips_q_rest.inverted() @ hip_loc) @ basis_mat
                mats[name] = parent_mat @ rel[name] @ basis_mat
            else:
                mats[name] = parent_mat @ rel[name]
        return basis, mats

    fixed = []
    for desired, hip_loc in frames:
        _, mats = build_pose(desired, hip_loc)
        low = min((mats["Left_Foot"] @ Vector((0, 0, 0))).z,
                  (mats["Right_Foot"] @ Vector((0, 0, 0))).z)
        dz = max(min(ankle_rest_z - low, 0.08), 0.0)
        fixed.append((desired, hip_loc + hips_q_rest.inverted() @ Vector((0, 0, dz))))

    seconds = (SPRINT_FRAMES - 1) / FPS
    spans_l, spans_r, lows = [], [], []
    for desired, hip_loc in fixed:
        _, mats = build_pose(desired, hip_loc)
        hips = mats["Hips"] @ Vector((0, 0, 0))
        pl = mats["Left_Foot"] @ Vector((0, 0, 0))
        pr = mats["Right_Foot"] @ Vector((0, 0, 0))
        lows.append(min(pl.z, pr.z))
        spans_l.append((pl - hips).dot(tgt_face_sp))
        spans_r.append((pr - hips).dot(tgt_face_sp))
    step_l = max(spans_l) - min(spans_l)
    step_r = max(spans_r) - min(spans_r)
    step = (step_l + step_r) * 0.5
    print(f"SPRINT_METRIC seconds={seconds:.2f} stepL={step_l:.3f} stepR={step_r:.3f} "
          f"step={step:.3f} clip_ground={2 * step / max(seconds, 1e-6):.3f} "
          f"ankle_z={min(lows):.3f}..{max(lows):.3f} (rest={ankle_rest_z:.3f})")

    for pb in tgt.pose.bones:
        pb.rotation_mode = "QUATERNION"
    tgt.animation_data.action = None
    for frame, (desired, hip_loc) in enumerate(fixed):
        basis, _ = build_pose(desired, hip_loc)
        for bone_name, q in basis.items():
            pb = tgt.pose.bones[bone_name]
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=frame + 1)
        hips = tgt.pose.bones["Hips"]
        hips.location = hips_q_rest.inverted() @ hip_loc
        hips.keyframe_insert("location", frame=frame + 1)
    act = tgt.animation_data.action
    act.name = "sprint"
    act.use_fake_user = True
    print(f"SPRINT_CLIP frames=1..{SPRINT_FRAMES}")

    for o in bpy.data.actions:
        o.use_fake_user = True
    bpy.ops.object.select_all(action="DESELECT")
    for o in tgt_objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = tgt
    tgt.animation_data.action = bpy.data.actions.get("sprint")

    scene.render.fps = int(FPS)
    scene.render.fps_base = 1.0
    scene.frame_set(1)
    print("SPRINT_ACTIONS", [(a.name, tuple(round(v, 1) for v in a.frame_range)) for a in bpy.data.actions])
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=OUT, export_format="GLB", use_selection=True,
        export_apply=False, export_yup=True, export_materials="EXPORT",
        export_animations=True, export_animation_mode="ACTIONS",
        export_nla_strips=False, export_optimize_animation_size=False,
        export_frame_range=True, export_force_sampling=True)
    print(f"SPRINT_EXPORT {OUT} {os.path.getsize(OUT)} bytes actions={[a.name for a in bpy.data.actions]}")


if __name__ == "__main__":
    main()
