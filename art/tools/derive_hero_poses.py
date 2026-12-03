"""WO-09b 程序化派生 look_back / sit，替换 UniMate 那两条不合格的姿态 clip（零积分）。

    blender -b --factory-startup -P art/tools/derive_hero_poses.py -- <in.glb> <out.glb>

为什么不再花积分：UniMate 两次都做不对「只转头」（0°→45°，且手臂乱摆），
sit 重试后髋降到位但腿臂读起来是矮蹲抱臂。转头与坐地都是**确定几何量**，
直接按世界轴转骨骼比指望文本动作服务更可控，也更便宜。

做法：
- 基准姿态取 idle 的对应帧（保留自然呼吸与手臂），逐骨记 `pose_bone.matrix`（骨架空间）。
- 覆写一律用「绕骨原点的世界轴旋转」：`T(p) @ R @ T(-p) @ M`，不碰 bone roll / 局部轴，
  免得又被「局部轴 vs 世界轴」坑一次（append_hero_v4_poses.py 的教训）。
- 主角面朝 **-X**、Blender 上轴为 **+Z**：所以
  转头 = 绕 Z；抬大腿前伸 = 绕 +Y（Ry(θ)·(0,0,-1) = (-sinθ,0,-cosθ)，θ>0 朝 -X 即朝脸前方）。
- 父子链要一层一层 `view_layer.update()` 再取子骨矩阵，否则子骨读到的还是父骨改前的值。
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

raw = sys.argv[sys.argv.index("--") + 1:]
if len(raw) != 2:
    raise SystemExit("用法: blender -b -P derive_hero_poses.py -- <in.glb> <out.glb>")
SRC, OUT = os.path.abspath(raw[0]), os.path.abspath(raw[1])

FPS = 30
BASE_CLIP = "idle"

# ── look_back：站住不动，只有头+颈转，躯干带一点点跟随 ──
LB_FRAMES = 48
LB_TOTAL_DEG = 78.0      # 头相对身体的总偏航
LB_HEAD_SHARE = 0.62
LB_NECK_SHARE = 0.26
LB_CHEST_SHARE = 0.12
# 时间包络：转到峰 → 停一下 → 转回（0..1 归一化时间 → 0..1 角度系数）
LB_ENVELOPE = ((0.00, 0.0), (0.38, 1.0), (0.62, 1.0), (1.00, 0.0))

# ── sit：坐到地上，髋落地、大腿前伸、小腿回折、脚掌在前、手撑在体侧 ──
SIT_FRAMES = 48
SIT_HIPS_TARGET_Z = 0.17  # 坐地时髋关节离地高度（米）；整套骨架按它刚体平移对齐
SIT_HIP_BACK = 0.06       # 米，髋往后（+X，因为脸朝 -X）
# 坐地的腿是解析出来的，不是试出来的：髋关节离地 0.17、膝要抬到 ~0.42、踝回落到 ~0.05。
# 骨长（实测）大腿 ≈0.42、小腿 ≈0.42。
#   大腿：从髋(0.17)到膝(0.42) 要上升 0.25 → 与水平成 36° 上扬
#         绕 +Y 的绝对角 = 90+36 = 126°（Ry(θ)·(0,0,-1) = (-sinθ,0,-cosθ)）
#   小腿：从膝(0.42)到踝(0.05) 要下降 0.37 → 绝对角 ≈ 41°
#         rot_chain 是**相对父骨**叠加，所以传 41-126 = -85°
SIT_THIGH_DEG = 126.0    # 大腿前伸并上扬 36°
SIT_KNEE_DEG = -85.0     # 小腿相对大腿回折
SIT_ANKLE_DEG = 46.0     # 脚掌回平（绝对角 ≈ 87°，接近水平朝前）
SIT_SPINE_DEG = 12.0     # 上身前倾（绕 +Y 的负向）
SIT_ARM_DEG = 34.0       # 大臂往后压，手落到体侧地面
SIT_FORE_DEG = 18.0
SIT_BREATH_DEG = 1.6     # 呼吸起伏，避免像立牌

# ── sit_bench：坐长凳（座面 0.45m）。与坐地的差别是「脚还在地上」而不是伸出去 ──
# 骨长实测（idle 姿态）：髋 0.828 / 膝 0.430 / 踝 0.079 ⇒ 大腿 ≈0.40、小腿 ≈0.35。
# 髋关节坐姿高 0.52（座面 0.45 + 骨盆 0.07），脚踝要留在 0.06~0.08 的地面档。
# 解析解（髋 0.52→膝 0.43→踝 0.08）是 77°/0°/87°，但实测那组把踝抬到 0.145、趾尖 0.237
# （脚翘在空中）——rot_chain 绕的是关节世界轴、鞋跟还会再吃掉一段，所以按两点实测反推：
#   大腿 64° / 膝 −64° ⇒ 踝 0.060、趾 −0.034；再给踝 +10° 把趾尖拉回 −0.016（与站立 −0.015 同档）
# 结论：以 DERIVE_SITB 打印的实测行为准，别信纯骨长解析。
SITB_FRAMES = 48
SITB_HIPS_TARGET_Z = 0.52
SITB_HIP_BACK = 0.0      # 髋就压在原点上方：摆到长凳时直接把玩家原点放在骨盆点即可
SITB_THIGH_DEG = 64.0
SITB_KNEE_DEG = -64.0
SITB_ANKLE_DEG = 10.0    # idle 的脚相对小腿已近平放（踝 0.079/趾 −0.015），再抬 10° 把趾尖从 −0.034 拉回地面
SITB_SPINE_DEG = 6.0
SITB_ARM_DEG = 20.0
SITB_FORE_DEG = 26.0     # 前臂放平搭在大腿上
SITB_BREATH_DEG = 1.2


def smooth(t):
    return t * t * (3.0 - 2.0 * t)


def envelope(t, keys):
    if t <= keys[0][0]:
        return keys[0][1]
    for (t0, v0), (t1, v1) in zip(keys, keys[1:]):
        if t <= t1:
            k = 0.0 if t1 == t0 else (t - t0) / (t1 - t0)
            return v0 + (v1 - v0) * smooth(k)
    return keys[-1][1]


arm = None
meshes = []
ordered = []


def set_clip(name):
    act = bpy.data.actions[name]
    arm.animation_data.action = act
    slots = list(getattr(act, "slots", []))
    if slots:
        arm.animation_data.action_slot = slots[0]
    return act


def bone_order():
    """父骨先于子骨，赋 matrix 时才不会出现子骨基于旧父矩阵求解。"""
    out = []
    seen = set()

    def walk(b):
        if b.name in seen:
            return
        seen.add(b.name)
        out.append(b.name)
        for c in b.children:
            walk(c)
    for b in arm.data.bones:
        if b.parent is None:
            walk(b)
    for b in arm.data.bones:
        if b.name not in seen:
            walk(b)
    return out


def capture(name, frame):
    act = set_clip(name)
    lo = int(round(act.frame_range[0]))
    hi = int(round(act.frame_range[1]))
    span = max(hi - lo, 1)
    f = lo + (frame - 1) % (span + 1)
    # 换完 action 必须**跨帧再回来**才求值：frame_set 对同一帧是空操作，
    # 第一次 capture（f=1，此时场景本来就在 1 帧）会读到换 action 之前的旧姿态
    # （实测 sit 首帧头骨飞到 −2.4，而 6..48 帧全对）。
    bpy.context.scene.frame_set(f + 1)
    bpy.context.scene.frame_set(f)
    bpy.context.view_layer.update()
    return {pb.name: pb.matrix.copy() for pb in arm.pose.bones}


def world_z(bone_name):
    pb = arm.pose.bones.get(bone_name)
    if pb is None:
        return float("nan")
    return (arm.matrix_world @ pb.matrix.translation).z


def world_xy(bone_name):
    pb = arm.pose.bones.get(bone_name)
    if pb is None:
        return (float("nan"), float("nan"))
    p = arm.matrix_world @ pb.matrix.translation
    return (p.x, p.y)


def derive_pinv():
    """从已求值的姿态反推每根骨的 matrix_parent_inverse。
    Blender 5.3 的 Python API 不再暴露 matrix_parent_inverse，
    而 pose 关系恒成立：  matrix = parent.matrix @ pinv @ matrix_basis
    ⇒  pinv = (parent.matrix⁻¹ @ matrix) @ matrix_basis⁻¹
    别再用 parent.matrix_local⁻¹ @ bone.matrix_local 去猜——实测在这个 Tripo rig 上不成立，
    猜错会把整套骨架压成一团（髋/膝/踝/头全部挤在 z≈0.86）。"""
    bpy.context.scene.frame_set(1)
    bpy.context.view_layer.update()
    out = {}
    for bn in ordered:
        pb = arm.pose.bones[bn]
        par = pb.parent
        P = par.matrix if par is not None else Matrix.Identity(4)
        out[bn] = (P.inverted() @ pb.matrix) @ pb.matrix_basis.inverted()
    return out


def write_frames(clip, frames_matrices):
    """把逐帧的**绝对世界矩阵**写成新 action（按父子序解 basis + 显式 decompose）。

    与 write_clip 共用这一层：派生姿态走 pose_factory，
    循环修缝走「原姿态插值」，两者最终都是「每帧一组目标矩阵」。
    调用前必须已经把某个 action 求值过（derive_pinv 要在有效姿态上反推 pinv）。
    """
    pinv = derive_pinv()
    arm.animation_data.action = None
    for i, targets in enumerate(frames_matrices, start=1):
        # 按父子顺序解 basis：父骨用**编辑后**的目标矩阵，子骨才不会脱离父骨
        for bn in ordered:
            pb = arm.pose.bones[bn]
            tgt = targets.get(bn)
            if tgt is None:
                continue
            par = pb.parent
            parent_term = (targets[par.name] if par and par.name in targets
                           else Matrix.Identity(4)) @ pinv[bn]
            basis = parent_term.inverted() @ tgt
            loc, quat, sca = basis.decompose()
            pb.location = loc
            pb.rotation_quaternion = quat
            if max(sca) - min(sca) > 1e-4:
                pb.scale = sca
            pb.keyframe_insert("rotation_quaternion", frame=i)
            pb.keyframe_insert("location", frame=i)
    act = arm.animation_data.action
    act.name = clip
    act.use_fake_user = True
    if BASE_CLIP not in bpy.data.actions:
        raise SystemExit(f"DERIVE_FAIL 写完 {clip} 后基准 clip {BASE_CLIP} 不见了")
    print(f"DERIVE {clip} frames=1..{len(frames_matrices)} actions_now="
          f"{sorted(a.name for a in bpy.data.actions)}")
    return act


def write_clip(clip, frames, pose_factory):
    # 先把基准帧全部采样完，再切走 action 写新 clip。
    # 之前是在写循环里 capture()，而 capture() 会把骨架当前 action 设成 idle，
    # 于是关键帧全写进 idle、结尾又把 idle 改名成新 clip —— 直接把 idle 吃掉了。
    bases = [capture(BASE_CLIP, f) for f in range(1, frames + 1)]
    targets = []
    for i, mats in enumerate(bases, start=1):
        t = dict(mats)
        pose_factory(i, frames)(t)
        targets.append(t)
    return write_frames(clip, targets)


def mat_lerp(a, b, t):
    """两个世界矩阵的插值。

    Blender 5.3 的 mathutils 已经没有 `Matrix.interpolate`（实测 AttributeError），
    自己按旧语义做：分解 → 位置/缩放线性插、旋转 slerp → 重组。
    直接对 4x4 逐元素线性插会破坏正交性（骨骼缩放会被压扁），不能图省事。
    """
    la, qa, sa = a.decompose()
    lb, qb, sb = b.decompose()
    return Matrix.LocRotScale(la.lerp(lb, t), qa.slerp(qb, t), sa.lerp(sb, t))


def smooth_loop(clip, window):
    """把循环接缝摊到最后 `window` 帧：越接近末帧越向首帧收敛，末帧即首帧。

    AI 生成的 clip 末帧**不续接**首帧，直接回绕就是瞬跳。实测 crouch_idle：
    头 27.1°、右拇指根 37.1°、髋 15.9mm 在 1.27s 处一次性抖回去
    （回绕步长 / 逐帧中位步长 = 115×，其余 clip 只有 4~6×）。
    摊到 window 帧后每帧多走 2~3°，落在该骨本身的常规步长以内，观感是「慢慢收回来」。
    """
    src = bpy.data.actions.get(clip)
    if src is None:
        print(f"DERIVE_SMOOTH_SKIP {clip} 不在库里")
        return None
    lo = int(round(src.frame_range[0]))
    hi = int(round(src.frame_range[1]))
    n = hi - lo + 1
    poses = [capture(clip, f) for f in range(1, n + 1)]
    first = poses[0]
    window = max(2, min(window, n - 2))
    out = []
    for i, mats in enumerate(poses, start=1):
        if i > n - window:
            t = smooth((i - (n - window)) / float(window))
            out.append({bn: mat_lerp(m, first[bn], t) for bn, m in mats.items()
                        if bn in first})
        else:
            out.append(dict(mats))
    # 采样完才能删旧 action：write_frames 会新建同名 action，
    # 留着旧的会同时被导出（ACTIONS 模式导 bpy.data.actions 全集）。
    if arm.animation_data.action == src:
        arm.animation_data.action = None
    bpy.data.actions.remove(src)
    return write_frames(clip, out)


def descendants(bn):
    out = []
    stack = [bn]
    while stack:
        cur = stack.pop()
        for c in arm.data.bones[cur].children:
            out.append(c.name)
            stack.append(c.name)
    return out


def rot_chain(targets, bn, deg, axis):
    """绕该骨自身关节点转，并带着它的全部子孙一起转——这才是「转一个关节」的语义。
    直接给 pose_bone.matrix 赋值不可靠：子骨的 basis 是按旧父骨解出来的，
    父骨改了以后子骨并不会干净地跟着走（实测坐地时髋掉到 −0.33 而头还在 1.41）。"""
    if bn not in targets or abs(deg) < 1e-6:
        return
    pivot = targets[bn].translation
    R = Matrix.Translation(pivot) @ Matrix.Rotation(math.radians(deg), 4, axis) \
        @ Matrix.Translation(-pivot)
    for d in [bn] + descendants(bn):
        if d in targets:
            targets[d] = R @ targets[d]


def translate_all(targets, offset):
    T = Matrix.Translation(offset)
    for k in targets:
        targets[k] = T @ targets[k]


def world_of(targets, bn):
    return arm.matrix_world @ targets[bn].translation


def look_back_pose(f, n):
    t = (f - 1) / float(n - 1)
    deg = LB_TOTAL_DEG * envelope(t, LB_ENVELOPE)
    return lambda tg: (
        rot_chain(tg, "UpperChest", deg * LB_CHEST_SHARE, "Z"),
        rot_chain(tg, "Neck", deg * LB_NECK_SHARE, "Z"),
        rot_chain(tg, "Head", deg * LB_HEAD_SHARE, "Z"),
    )


def sit_pose(f, n):
    t = (f - 1) / float(n - 1)
    breath = math.sin(t * math.pi * 4.0) * SIT_BREATH_DEG

    def apply(tg):
        for side in ("Left", "Right"):
            rot_chain(tg, f"{side}_UpperLeg", SIT_THIGH_DEG, "Y")
            rot_chain(tg, f"{side}_LowerLeg", SIT_KNEE_DEG, "Y")
            rot_chain(tg, f"{side}_Foot", SIT_ANKLE_DEG, "Y")
            rot_chain(tg, f"{side}_UpperArm", SIT_ARM_DEG, "Y")
            rot_chain(tg, f"{side}_LowerArm", SIT_FORE_DEG, "Y")
        rot_chain(tg, "Spine", SIT_SPINE_DEG + breath, "Y")
        rot_chain(tg, "Chest", SIT_SPINE_DEG * 0.5, "Y")
        # 坐地：先按关节转好，再把整套骨架刚体平移到「髋关节离地 SIT_HIPS_TARGET_Z」
        hips_w = world_of(tg, "Hips")
        dz = SIT_HIPS_TARGET_Z - hips_w.z
        unit = arm.matrix_world.to_scale().x
        translate_all(tg, Vector((SIT_HIP_BACK / unit, 0.0, dz / unit)))
    return apply


def sit_bench_pose(f, n):
    t = (f - 1) / float(n - 1)
    breath = math.sin(t * math.pi * 4.0) * SITB_BREATH_DEG

    def apply(tg):
        for side in ("Left", "Right"):
            rot_chain(tg, f"{side}_UpperLeg", SITB_THIGH_DEG, "Y")
            rot_chain(tg, f"{side}_LowerLeg", SITB_KNEE_DEG, "Y")
            rot_chain(tg, f"{side}_Foot", SITB_ANKLE_DEG, "Y")
            rot_chain(tg, f"{side}_UpperArm", SITB_ARM_DEG, "Y")
            rot_chain(tg, f"{side}_LowerArm", SITB_FORE_DEG, "Y")
        rot_chain(tg, "Spine", SITB_SPINE_DEG + breath, "Y")
        rot_chain(tg, "Chest", SITB_SPINE_DEG * 0.4, "Y")
        hips_w = world_of(tg, "Hips")
        dz = SITB_HIPS_TARGET_Z - hips_w.z
        unit = arm.matrix_world.to_scale().x
        translate_all(tg, Vector((SITB_HIP_BACK / unit, 0.0, dz / unit)))
    return apply


def main():
    global arm, meshes, ordered
    bpy.ops.wm.read_factory_settings(use_empty=True)
    # **必须在导入之前**设 fps：本资产的动作轨按 30fps 采样（walk 30 键 = 1.0s）。
    # factory-startup 是 24fps，导入器会把键值落到 1..24 的帧号上，再按 30fps 导出
    # 就成了 0.8×（实测 walk 1.0s→0.8s、idle 1.5s→1.2s、crouch_idle 1.267s→1.0s），
    # 整批 AI clip 一起提速 25%，步幅标定（WalkClipGroundSpeedV3 等）全部作废。
    bpy.context.scene.render.fps = int(FPS)
    before = {o.name for o in bpy.context.scene.objects}
    bpy.ops.import_scene.gltf(filepath=SRC)
    added = [o for o in bpy.context.scene.objects if o.name not in before]
    arm = next((o for o in added if o.type == "ARMATURE"), None)
    meshes = [o.name for o in added if o.type == "MESH"]
    if arm is None:
        raise SystemExit("DERIVE_FAIL 没有骨架")
    ordered = bone_order()
    have = set(arm.data.bones.keys())
    need = {"Hips", "Spine", "Chest", "UpperChest", "Neck", "Head",
            "Left_UpperLeg", "Left_LowerLeg", "Left_Foot",
            "Right_UpperLeg", "Right_LowerLeg", "Right_Foot",
            "Left_UpperArm", "Left_LowerArm", "Right_UpperArm", "Right_LowerArm"}
    miss = sorted(need - have)
    if miss:
        raise SystemExit(f"DERIVE_FAIL 缺骨: {miss}")
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.use_nla = False
    for track in list(arm.animation_data.nla_tracks):
        arm.animation_data.nla_tracks.remove(track)
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"

    keep = sorted(a.name for a in bpy.data.actions)
    print("DERIVE_IN actions=", keep, "meshes=", meshes)
    for name in ("look_back", "sit", "sit_bench"):
        stale = bpy.data.actions.get(name)
        if stale is not None:
            if arm.animation_data.action == stale:
                arm.animation_data.action = None
            bpy.data.actions.remove(stale)
            keep.remove(name)

    write_clip("look_back", LB_FRAMES, look_back_pose)
    lb = bpy.data.actions["look_back"]
    set_clip("look_back")
    bpy.context.scene.frame_set(LB_FRAMES // 2)
    print(f"DERIVE_LOOKBACK mid head_vs_rest_deg="
          f"{math.degrees(2 * math.acos(max(-1.0, min(1.0, (arm.pose.bones['Head'].matrix.to_quaternion() @ arm.data.bones['Head'].matrix_local.to_quaternion().inverted()).w)))):.1f}")

    write_clip("sit", SIT_FRAMES, sit_pose)
    set_clip("sit")
    for f in (1, 6, 12, 24, 36, SIT_FRAMES):
        bpy.context.scene.frame_set(f)
        print(f"DERIVE_SIT f={f} hips_z={world_z('Hips'):.3f} knee_z={world_z('Left_LowerLeg'):.3f} "
              f"ankle_z={world_z('Left_Foot'):.3f} toe_z={world_z('Left_Toes'):.3f} "
              f"head_z={world_z('Head'):.3f} knee_x={world_xy('Left_LowerLeg')[0]:.3f} "
              f"ankle_x={world_xy('Left_Foot')[0]:.3f}")

    write_clip("sit_bench", SITB_FRAMES, sit_bench_pose)
    set_clip("sit_bench")
    for f in (1, 24, SITB_FRAMES):
        bpy.context.scene.frame_set(f)
        print(f"DERIVE_SITB f={f} hips_z={world_z('Hips'):.3f} knee_z={world_z('Left_LowerLeg'):.3f} "
              f"ankle_z={world_z('Left_Foot'):.3f} toe_z={world_z('Left_Toes'):.3f} "
              f"head_z={world_z('Head'):.3f} knee_x={world_xy('Left_LowerLeg')[0]:.3f} "
              f"ankle_x={world_xy('Left_Foot')[0]:.3f} hips_x={world_xy('Hips')[0]:.3f}")

    # ── crouch_idle 循环修缝（WO-09d）──
    # 这条是 WO-09a 花积分生成的 AI clip，不在本脚本的派生之列，但库里只有它跳得离谱：
    # 逐帧中位步长 0.3~3.3°（蹲住不动本该几乎静止），回绕那一步却是头 27.1°、
    # 右中指末节 72.4°、右前臂 49.4°——每 1.27s 猛抽一下。摊到末 12 帧后
    # 每帧最多加 2.3°，落在该骨自身的常规步长以内。
    # walk/run 同批实测回绕 ≈ 常规最快步长的 2 倍（AI clip 固有粗糙度），
    # 修它要动步幅基线（--p22-stride 0.44/0.66/0.42），本轮不碰，只在报告留数。
    smooth_loop("crouch_idle", 12)

    idle = bpy.data.actions.get(BASE_CLIP)
    if idle is not None:
        set_clip(BASE_CLIP)
        bpy.context.scene.frame_set(int(round(idle.frame_range[0])))
    bpy.context.scene.render.fps = int(FPS)
    bpy.context.view_layer.update()

    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    for nm in meshes:
        o = bpy.data.objects.get(nm)
        if o:
            o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=OUT, export_format="GLB", use_selection=True,
        export_apply=False, export_yup=True, export_materials="EXPORT",
        export_animations=True, export_animation_mode="ACTIONS",
        export_nla_strips=False, export_optimize_animation_size=False,
        export_frame_range=True, export_force_sampling=True)
    print(f"DERIVE_EXPORT {OUT} {os.path.getsize(OUT)} bytes "
          f"actions={sorted(a.name for a in bpy.data.actions)}")


if __name__ == "__main__":
    main()
