"""WO-08b 主角 v3 动作集：v2 真走路 → 重定向到 v3 骨架，再派生 idle / run + 12 万减面。

blender -b --factory-startup -P art/tools/retarget_hero_v3_locomotion.py

背景：UniMate 的「walk」产物实测是近似静止的微晃（踝行程 1cm），不能当走路用；
v2 资产里有真实 2s 步行动作，这里把它重定向到 v3 的 67 骨（Unity 命名）。

- 重定向口径：逐骨「骨架空间旋转增量」，先用两套骨骼的静止朝向做最短弧对齐
  （O·D·O⁻¹），再按父子链反解 pose 的基旋转；髋位移按髋高比例缩放。
- idle：全周期平均姿态 + 脊柱呼吸（3.0s）；run：摆幅 ×RUN_SWING_GAIN、
  周期 ×RUN_TIME_SCALE、脊柱前倾 RUN_LEAN_DEG（1.4s）。
- 减面：Decimate(collapse) 到 ≤120,000 tris，保留顶点组/蒙皮权重。
- 贴图不塞 GLB（引擎独立加载 basecolor）；打印每条 clip 的踝行程与髋高。
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC_WALK = os.path.join(ROOT, "assets", "art", "ai_avatar_v2_walk.glb")
RIG = os.path.join(ROOT, "assets", "art", "raw", "ai_hero_v3_rigged.fbx")
OUT = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v3_all.glb")
TARGET_TRIS = 120_000
TARGET_HEIGHT = 1.70

# 可选参数（复用同一管线做 v4 等新资产）：-- <rigged.fbx> <out.glb> [target_tris]
if "--" in sys.argv:
    _argv = sys.argv[sys.argv.index("--") + 1:]
    if len(_argv) >= 2:
        RIG = _argv[0]
        OUT = _argv[1]
    else:
        raise SystemExit("用法: blender -b -P retarget_hero_v3_locomotion.py -- <rigged.fbx> <out.glb> [tris]")
    if len(_argv) >= 3:
        TARGET_TRIS = int(_argv[2])
WALK_FRAMES = 61          # 2.0s @ 30fps，末帧=首帧
IDLE_FRAMES = 91          # 3.0s
# run 只能「温和地」从走路派生。实测教训（同一管线，看渲染图判姿态）：
#   gain 2.15 + 髋起伏×1.7 → 大腿 ±30°、髋上下 7cm，整个人劈叉腾空，像跳远不像跑。
#   gain 1.45 + 只放大水平髋位移 → 大腿 ±20°、有前倾、脚不离地太多，才是轻跑。
# 真要把 6.5m/s 的冲刺跑写实，得换一条大步幅冲刺 clip（UniMate/HYMotion），不是继续加增益。
RUN_FRAMES = 34           # 1.1s @ 30fps
RUN_SWING_GAIN = 1.45
RUN_LEAN_DEG = 12.0
RUN_HIP_FWD_GAIN = 1.35   # 只放大前后位移
RUN_HIP_VERT_GAIN = 0.85  # 垂直起伏反而压一点，避免腾空
IDLE_BREATH_RAD = 0.013

# v2（Mixamo 命名）→ v3（Unity 命名）
BONE_MAP = {
    "Hips": "Hips",
    "Spine": "Spine",
    "Spine1": "Chest",
    "Spine2": "UpperChest",
    "Neck": "Neck",
    "Head": "Head",
    "LeftShoulder": "Left_Shoulder",
    "LeftArm": "Left_UpperArm",
    "LeftForeArm": "Left_LowerArm",
    "LeftHand": "Left_Hand",
    "LeftUpLeg": "Left_UpperLeg",
    "LeftLeg": "Left_LowerLeg",
    "LeftFoot": "Left_Foot",
    "LeftToeBase": "Left_Toes",
    "RightShoulder": "Right_Shoulder",
    "RightArm": "Right_UpperArm",
    "RightForeArm": "Right_LowerArm",
    "RightHand": "Right_Hand",
    "RightUpLeg": "Right_UpperLeg",
    "RightLeg": "Right_LowerLeg",
    "RightFoot": "Right_Foot",
    "RightToeBase": "Right_Toes",
}
TORS0 = ("Spine", "Chest", "UpperChest")
BREATH_BONES = ("Spine", "Chest", "UpperChest")
# 静止朝向判据用脚趾/踝（两套命名都试一遍）
TOE_BONES = ("Left_Toes", "LeftToeBase", "Left_ToesEnd")
ANKLE_BONES = ("Left_Foot", "LeftFoot")
HEAD_BONES = ("Neck", "Head")


def import_new(path, kind):
    before = {o.name for o in bpy.data.objects}
    if kind == "glb":
        bpy.ops.import_scene.gltf(filepath=path)
    else:
        bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o.name not in before]


def world_bounds(objs):
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            mn.x, mn.y, mn.z = min(mn.x, p.x), min(mn.y, p.y), min(mn.z, p.z)
            mx.x, mx.y, mx.z = max(mx.x, p.x), max(mx.y, p.y), max(mx.z, p.z)
    return mn, mx


def count_tris(meshes):
    total = 0
    for o in meshes:
        o.data.calc_loop_triangles()
        total += len(o.data.loop_triangles)
    return total


def decimate(meshes):
    """减面到 ≤TARGET_TRIS。

    名字含 head 的网格（WO-08d 合并进来的写实头颈）不参与全局减面：
    它已经在 merge_hero_head_v4.py 里按自己的预算减好（约 1.2 万），
    若跟着 130 万→12 万的全局比例（0.08）走会被压到 1 千面，五官直接糊掉。
    所以这里只减身体，把头部面数从总预算里先扣掉。
    """
    head = [o for o in meshes if "head" in o.name.lower()]
    body = [o for o in meshes if o not in head]
    head_tris = count_tris(head)
    before = count_tris(body)
    print(f"LOCO_TRIS body_before={before} head_keep={head_tris}")
    budget = max(TARGET_TRIS - head_tris, 1_000)
    if before <= budget:
        return before + head_tris
    ratio = (budget - 500) / float(before)
    for o in body:
        mod = o.modifiers.new("HeroDecimate", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = ratio
        mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = o
        while o.modifiers.find(mod.name) > 0:
            bpy.ops.object.modifier_move_up(modifier=mod.name)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    after = count_tris(meshes)
    print(f"LOCO_TRIS after={after} ratio={ratio:.4f} head_keep={head_tris}")
    return after


def topo_bones(arm):
    depth = {}

    def walk(bone):
        if bone.name not in depth:
            depth[bone.name] = 0 if bone.parent is None else walk(bone.parent) + 1
        return depth[bone.name]

    for b in arm.data.bones:
        walk(b)
    return sorted(arm.data.bones, key=lambda b: depth[b.name])


def rest_rel_matrix(arm, bone):
    if bone.parent is None:
        return bone.matrix_local.copy()
    return bone.parent.matrix_local.inverted() @ bone.matrix_local


def q_amp(base, q, gain):
    """以 base 为基准把 q 的偏转放大 gain 倍（轴角，跨 ±π 折回）。"""
    dev = base.inverted() @ q
    angle = dev.angle
    if angle > math.pi:
        angle -= 2.0 * math.pi
    if abs(angle) < 1e-6:
        return base.copy()
    return base @ Quaternion(dev.axis, angle * gain)


def q_align(ref, q):
    return Quaternion((-q.w, -q.x, -q.y, -q.z)) if ref.dot(q) < 0 else q.copy()


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    fps = 30.0
    scene.render.fps = int(fps)
    scene.render.fps_base = 1.0

    tgt_objs = import_new(RIG, "fbx")
    tgt_arms = [o for o in tgt_objs if o.type == "ARMATURE"]
    tgt_meshes = [o for o in tgt_objs if o.type == "MESH"]
    if not tgt_arms or not tgt_meshes:
        raise SystemExit("LOCO_FAIL target rig missing")
    tgt = tgt_arms[0]

    mn, mx = world_bounds(tgt_meshes)
    scale = TARGET_HEIGHT / max(mx.z - mn.z, 1e-6)
    center = Vector(((mn.x + mx.x) * 0.5, (mn.y + mx.y) * 0.5, mn.z))
    for o in tgt_objs:
        if o.parent is None:
            o.location = (o.location - center) * scale
            o.scale = o.scale * scale
    bpy.context.view_layer.update()
    mn, mx = world_bounds(tgt_meshes)
    print(f"LOCO_TARGET height={(mx - mn).z:.3f} bones={len(tgt.data.bones)} "
          f"world_rot={tuple(round(v, 3) for v in tgt.matrix_world.to_euler())} "
          f"world_scale={tuple(round(v, 3) for v in tgt.matrix_world.to_scale())}")

    src_objs = import_new(SRC_WALK, "glb")
    src_arms = [o for o in src_objs if o.type == "ARMATURE"]
    if not src_arms:
        raise SystemExit("LOCO_FAIL source rig missing")
    src = src_arms[0]
    src_action = src.animation_data.action if src.animation_data and src.animation_data.action else bpy.data.actions[0]
    if src.animation_data is None:
        src.animation_data_create()
    src.animation_data.use_nla = False
    for track in list(src.animation_data.nla_tracks):
        track.mute = True
    src.animation_data.action = src_action
    slots = list(getattr(src_action, "slots", []))
    if slots:
        src.animation_data.action_slot = slots[0]
    lo, hi = src_action.frame_range
    print(f"LOCO_SOURCE action={src_action.name} frames={lo:.1f}..{hi:.1f} "
          f"world_rot={tuple(round(v, 3) for v in src.matrix_world.to_euler())} "
          f"world_scale={tuple(round(v, 3) for v in src.matrix_world.to_scale())}")

    ws = src.matrix_world.to_quaternion()
    wt = tgt.matrix_world.to_quaternion()

    # 朝向补偿必须在**世界空间**判定：源 GLB 的骨架空间是 Y-up（glTF 导入器把 Y-up→Z-up
    # 的补偿放在对象旋转上），目标 FBX 的骨架空间是 Z-up，两边各自「水平」的平面不一样，
    # 直接在骨架空间取水平分量会把「向下」当成「向前」。
    # 少了这个补偿，摆腿会落到目标的侧向（v3_all 实测偏 41°、v4 偏 90°，走成劈叉）。
    def rest_facing_world(arm_obj):
        toe = next((arm_obj.data.bones.get(n) for n in TOE_BONES if arm_obj.data.bones.get(n)), None)
        ankle = next((arm_obj.data.bones.get(n) for n in ANKLE_BONES if arm_obj.data.bones.get(n)), None)
        if toe is None or ankle is None:
            return None
        d = (arm_obj.matrix_world @ toe.head_local) - (arm_obj.matrix_world @ ankle.head_local)
        d.z = 0.0
        return d.normalized() if d.length > 1e-4 else None

    src_face_w = rest_facing_world(src)
    tgt_face_w = rest_facing_world(tgt)
    yaw = Quaternion()
    if src_face_w is not None and tgt_face_w is not None:
        yaw = Quaternion((0.0, 0.0, 1.0),
                         math.atan2(src_face_w.cross(tgt_face_w).z, src_face_w.dot(tgt_face_w)))
    X = wt.inverted() @ yaw @ ws
    # 目标骨架空间的前进轴（目标 FBX 世界旋转≈单位，故骨架空间即世界空间）
    tgt_face = wt.inverted().to_matrix() @ tgt_face_w if tgt_face_w is not None else None
    if tgt_face is not None:
        tgt_face.z = 0.0
        tgt_face.normalize()
    print(f"LOCO_YAW deg={math.degrees(yaw.angle):.1f} src_face_w="
          f"{None if src_face_w is None else tuple(round(v, 2) for v in src_face_w)} tgt_face_w="
          f"{None if tgt_face_w is None else tuple(round(v, 2) for v in tgt_face_w)}")

    # 髋高比例：用世界高度（两边世界空间都是 Z-up，骨架空间的 up 轴不一致）
    src_hip_z = (src.matrix_world @ src.data.bones["Hips"].head_local).z
    tgt_hip_z = (tgt.matrix_world @ tgt.data.bones["Hips"].head_local).z
    hip_scale = tgt_hip_z / max(src_hip_z, 1e-6)
    print(f"LOCO_SCALE hip_src={src_hip_z:.3f} hip_tgt={tgt_hip_z:.3f} k={hip_scale:.3f}")

    tgt_order = topo_bones(tgt)
    tgt_rest = {b.name: b.matrix_local.copy() for b in tgt.data.bones}
    tgt_rest_q = {name: m.to_quaternion() for name, m in tgt_rest.items()}
    rel = {b.name: rest_rel_matrix(tgt, b) for b in tgt.data.bones}
    parent_of = {b.name: (b.parent.name if b.parent else None) for b in tgt.data.bones}

    align = {}
    for s_name, t_name in BONE_MAP.items():
        if src.data.bones.get(s_name) is None or tgt.data.bones.get(t_name) is None:
            raise SystemExit(f"LOCO_FAIL bone missing {s_name}->{t_name}")
        u_s = (X @ (src.data.bones[s_name].matrix_local.to_quaternion() @ Vector((0, 1, 0)))).normalized()
        u_t = (tgt_rest_q[t_name] @ Vector((0, 1, 0))).normalized()
        align[t_name] = u_s.rotation_difference(u_t)

    # ── 采样源走路：每帧每骨的骨架空间「目标旋转」+ 髋位移 ──
    frames = []
    for i in range(WALK_FRAMES):
        frame = lo + (hi - lo) * i / (WALK_FRAMES - 1)
        scene.frame_set(int(math.floor(frame)), subframe=frame - math.floor(frame))
        bpy.context.view_layer.update()
        desired = {}
        for s_name, t_name in BONE_MAP.items():
            p_s = src.pose.bones[s_name].matrix.to_quaternion()
            d_arm = p_s @ src.data.bones[s_name].matrix_local.to_quaternion().inverted()
            d = X @ d_arm @ X.inverted()
            o = align[t_name]
            desired[t_name] = o @ d @ o.inverted() @ tgt_rest_q[t_name]
        # 髋位移：世界空间增量 → 偏航补偿 → 目标骨架空间
        hip_w = ((src.matrix_world @ src.pose.bones["Hips"].head)
                 - (src.matrix_world @ src.data.bones["Hips"].head_local)) * hip_scale
        hip_target = wt.inverted().to_matrix() @ (yaw.to_matrix() @ hip_w)
        frames.append((desired, hip_target))
    src.animation_data.action = None
    bpy.data.actions.remove(src_action)
    for o in src_objs:
        bpy.data.objects.remove(o, do_unlink=True)
    print(f"LOCO_SAMPLED walk_frames={len(frames)} bones={len(BONE_MAP)}")

    hips_q_rest = tgt_rest_q["Hips"]
    ankle_rest_z = min((tgt_rest["Left_Foot"] @ Vector((0, 0, 0))).z,
                       (tgt_rest["Right_Foot"] @ Vector((0, 0, 0))).z)

    def build_pose(desired, hip_loc):
        """desired 骨架空间旋转 + 髋基位移 → 每骨基旋转与骨架空间矩阵。"""
        basis = {}
        mats = {}
        for bone in tgt_order:
            name = bone.name
            parent = parent_of[name]
            parent_mat = mats[parent] if parent else Matrix.Identity(4)
            parent_q = parent_mat.to_quaternion()
            if name in desired:
                rest_rel_q = (parent_q @ rel[name].to_quaternion())
                basis_q = rest_rel_q.inverted() @ desired[name]
                basis[name] = basis_q
                basis_mat = basis_q.to_matrix().to_4x4()
                if name == "Hips":
                    basis_mat = Matrix.Translation(hips_q_rest.inverted() @ hip_loc) @ basis_mat
                mats[name] = parent_mat @ rel[name] @ basis_mat
            else:
                mats[name] = parent_mat @ rel[name]
        return basis, mats

    # 前进轴实测：脚相对髋部在水平面内行程最大的那个轴。
    # 不能拿骨骼局部 Y 轴投影当朝向——Tripo 的脚骨 Y 轴指向脚尖，
    # v3/v4 两套骨架的脚骨朝向差 90°，用它反推会把前倾/呼吸转到错误的轴上。
    # 前进轴以「静止脚趾方向」为准（骨骼几何，权威）；再用踝行程做一次交叉校验，
    # 两者不一致说明重定向把摆动映射到了侧向——正是之前踩的坑。
    def axis_span(axis):
        vals = []
        for desired, hip_loc in frames:
            _, mats = build_pose(desired, hip_loc)
            hips = mats["Hips"] @ Vector((0, 0, 0))
            for foot in ("Left_Foot", "Right_Foot"):
                vals.append((mats[foot] @ Vector((0, 0, 0)) - hips).dot(axis))
        return max(vals) - min(vals)

    span_x = axis_span(Vector((1.0, 0.0, 0.0)))
    span_y = axis_span(Vector((0.0, 1.0, 0.0)))
    swing_axis = Vector((1.0, 0.0, 0.0)) if span_x >= span_y else Vector((0.0, 1.0, 0.0))
    forward = tgt_face if tgt_face is not None else swing_axis
    angle_off = math.degrees(forward.angle(swing_axis))
    if angle_off > 90.0:
        swing_axis = -swing_axis
        angle_off = math.degrees(forward.angle(swing_axis))
    print(f"LOCO_FORWARD facing={tuple(round(v, 2) for v in forward)} "
          f"swing={tuple(round(v, 2) for v in swing_axis)} spanX={span_x:.3f} spanY={span_y:.3f} "
          f"off={angle_off:.1f}deg {'OK' if angle_off <= 25 else 'MISMATCH'}")
    lateral = Vector((0.0, 0.0, 1.0)).cross(forward).normalized()
    lean_world = Quaternion(lateral, math.radians(RUN_LEAN_DEG))

    def measure(frameset, label, seconds):
        lows = []
        spans_l, spans_r = [], []
        for desired, hip_loc in frameset:
            _, mats = build_pose(desired, hip_loc)
            hips = mats["Hips"] @ Vector((0, 0, 0))
            pl = mats["Left_Foot"] @ Vector((0, 0, 0))
            pr = mats["Right_Foot"] @ Vector((0, 0, 0))
            lows.append(min(pl.z, pr.z))
            spans_l.append((pl - hips).dot(forward))
            spans_r.append((pr - hips).dot(forward))
        step_l = max(spans_l) - min(spans_l)
        step_r = max(spans_r) - min(spans_r)
        step = (step_l + step_r) * 0.5
        # 一个周期两步 → clip 自带地速 = 2 × 单脚步幅 / 周期秒
        print(f"LOCO_METRIC {label} seconds={seconds:.2f} stepL={step_l:.3f} stepR={step_r:.3f} "
              f"step={step:.3f} clip_ground={2 * step / max(seconds, 1e-6):.3f} "
              f"ankle_z={min(lows):.3f}..{max(lows):.3f} (rest={ankle_rest_z:.3f})")
        return min(lows)

    # 走：落地吸附（把整帧最低踝拉回静止踝高），先量再补
    ground_fix = []
    for desired, hip_loc in frames:
        _, mats = build_pose(desired, hip_loc)
        low = min((mats["Left_Foot"] @ Vector((0, 0, 0))).z,
                  (mats["Right_Foot"] @ Vector((0, 0, 0))).z)
        dz = max(min(ankle_rest_z - low, 0.06), -0.06)
        ground_fix.append(hips_q_rest.inverted() @ Vector((0, 0, dz)))
    walk = [(d, h + g) for (d, h), g in zip(frames, ground_fix)]
    measure(walk, "walk", (WALK_FRAMES - 1) / 30.0)

    # 平均姿态（idle / run 的基准）
    mean_rot = {}
    for t_name in BONE_MAP.values():
        ref = frames[0][0][t_name]
        acc = [0.0, 0.0, 0.0, 0.0]
        for desired, _ in frames:
            q = q_align(ref, desired[t_name])
            for i in range(4):
                acc[i] += q[i]
        length = math.sqrt(sum(v * v for v in acc))
        mean_rot[t_name] = Quaternion([v / length for v in acc]) if length > 1e-6 else ref.copy()
    mean_hip = Vector((0.0, 0.0, 0.0))
    for _, hip in frames:
        mean_hip += hip
    mean_hip /= len(frames)
    print("LOCO_HIP delta x=%.3f..%.3f y=%.3f..%.3f z=%.3f..%.3f mean=(%.3f,%.3f,%.3f)" % (
        min(h.x for _, h in frames), max(h.x for _, h in frames),
        min(h.y for _, h in frames), max(h.y for _, h in frames),
        min(h.z for _, h in frames), max(h.z for _, h in frames),
        mean_hip.x, mean_hip.y, mean_hip.z))

    # idle：平均姿态 + 呼吸（3s，5 键）
    idle_keys = [0, (IDLE_FRAMES - 1) // 4, (IDLE_FRAMES - 1) // 2,
                 (IDLE_FRAMES - 1) * 3 // 4, IDLE_FRAMES - 1]
    idle = []
    for k in idle_keys:
        phase = 2.0 * math.pi * k / (IDLE_FRAMES - 1)
        breath = Quaternion(lateral, IDLE_BREATH_RAD * math.sin(phase))
        head_breath = Quaternion(lateral, IDLE_BREATH_RAD * 0.45 * math.sin(phase))
        desired = {}
        for t_name, q in mean_rot.items():
            if t_name in BREATH_BONES:
                desired[t_name] = breath @ q
            elif t_name in HEAD_BONES:
                desired[t_name] = head_breath @ q
            else:
                desired[t_name] = q.copy()
        bob = Vector((0.0, 0.0, 0.004 * math.sin(phase)))
        idle.append((k, desired, mean_hip + hips_q_rest.inverted() @ bob))
    measure([(d, h) for _, d, h in idle], "idle", (IDLE_FRAMES - 1) / 30.0)

    # run：绕平均姿态放大摆幅 + 脊柱前倾，周期 0.8s（25 帧）
    raw_run = []
    for i in range(RUN_FRAMES):
        u = i * (len(walk) - 1) / (RUN_FRAMES - 1)
        i0 = int(math.floor(u))
        i1 = min(i0 + 1, len(walk) - 1)
        frac = u - i0
        desired = {}
        for t_name in mean_rot:
            q = walk[i0][0][t_name].slerp(walk[i1][0][t_name], frac)
            q = q_amp(mean_rot[t_name], q, RUN_SWING_GAIN)
            if t_name in TORS0:
                q = lean_world @ q
            desired[t_name] = q
        dev = walk[i0][1].lerp(walk[i1][1], frac) - mean_hip
        # 髋位移按「水平 / 垂直」分开放大：整体放大（旧 RUN_HIP_GAIN=1.7）会把走路的
        # 上下起伏一起拉大，脚还没落地人就先腾空，看起来是跳而不是跑。
        hip = Vector((dev.x * RUN_HIP_FWD_GAIN, dev.y * RUN_HIP_FWD_GAIN,
                      dev.z * RUN_HIP_VERT_GAIN)) + mean_hip
        raw_run.append((desired, hip))
    # 跑也有腾空相，但摆幅放大后整只脚容易长期悬空；同样做落地吸附，
    # 只是放宽到 ±0.10m（走路 ±0.06），保留一点腾空感。
    run = []
    for desired, hip_loc in raw_run:
        _, mats = build_pose(desired, hip_loc)
        low = min((mats["Left_Foot"] @ Vector((0, 0, 0))).z,
                  (mats["Right_Foot"] @ Vector((0, 0, 0))).z)
        dz = max(min(ankle_rest_z - low, 0.10), -0.10)
        run.append((desired, hip_loc + hips_q_rest.inverted() @ Vector((0, 0, dz))))
    measure(run, "run", (RUN_FRAMES - 1) / 30.0)

    # ── 写回目标骨架（每条 clip 一个 action）──
    for pb in tgt.pose.bones:
        pb.rotation_mode = "QUATERNION"
    if tgt.animation_data is None:
        tgt.animation_data_create()
    tgt.animation_data.use_nla = False
    for track in list(tgt.animation_data.nla_tracks):
        tgt.animation_data.nla_tracks.remove(track)

    def write_clip(name, entries):
        tgt.animation_data.action = None
        for frame, desired, hip_loc in entries:
            basis, _ = build_pose(desired, hip_loc)
            for bone_name, q in basis.items():
                pb = tgt.pose.bones[bone_name]
                pb.rotation_quaternion = q
                pb.keyframe_insert("rotation_quaternion", frame=frame + 1)
            hips = tgt.pose.bones["Hips"]
            hips.location = hips_q_rest.inverted() @ hip_loc
            hips.keyframe_insert("location", frame=frame + 1)
        action = tgt.animation_data.action
        action.name = name
        action.use_fake_user = True
        print(f"LOCO_CLIP {name} frames=1..{len(entries)} curves="
              f"{sum(len(b.fcurves) for l in action.layers for s in l.strips for b in s.channelbags)}")

    write_clip("walk", [(i, d, h) for i, (d, h) in enumerate(walk)])
    write_clip("idle", idle)
    write_clip("run", [(i, d, h) for i, (d, h) in enumerate(run)])

    tris = decimate([o for o in tgt_meshes])

    for m in bpy.data.materials:
        if not m.use_nodes:
            continue
        for n in m.node_tree.nodes:
            if n.type == "BSDF_PRINCIPLED":
                for input_name in ("Base Color", "Metallic", "Roughness", "Normal"):
                    for link in list(n.inputs[input_name].links):
                        m.node_tree.links.remove(link)
                n.inputs["Base Color"].default_value = (0.55, 0.57, 0.60, 1.0)
                n.inputs["Metallic"].default_value = 0.0
                n.inputs["Roughness"].default_value = 0.55

    bpy.ops.object.select_all(action="DESELECT")
    for o in tgt_meshes + [tgt]:
        o.select_set(True)
    bpy.context.view_layer.objects.active = tgt
    tgt.animation_data.action = bpy.data.actions["walk"]
    # 帧率必须在导出前再设一次：导入源 FBX/GLB 会把 scene.render.fps 改回 24，
    # 而 glTF 导出是按「当前场景 fps」把帧号换算成秒的——留着 24fps 导出，
    # 2.0s 的走路会变成 2.54s（引擎里步频整体慢 27%，地速标定也全错）。
    scene.render.fps = 30
    scene.render.fps_base = 1.0
    scene.frame_set(1)
    print("LOCO_FPS export_fps=%.1f seconds=%s" % (
        scene.render.fps / scene.render.fps_base,
        {a.name: round((a.frame_range[1] - a.frame_range[0]) / 30.0, 3) for a in bpy.data.actions}))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=OUT, export_format="GLB", use_selection=True,
        export_apply=False, export_yup=True, export_materials="EXPORT",
        export_animations=True, export_animation_mode="ACTIONS",
        export_nla_strips=False, export_optimize_animation_size=False,
        export_frame_range=True, export_force_sampling=True)
    print(f"LOCO_EXPORT {OUT} {os.path.getsize(OUT)} bytes tris={tris} "
          f"actions={[a.name for a in bpy.data.actions]}")


if __name__ == "__main__":
    main()
