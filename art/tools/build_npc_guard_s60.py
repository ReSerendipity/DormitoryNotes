"""S60 / B3a（2026-12-23）室内门卫（保安）真模配件：
1. `npc_guard_cap_s60`（→ assets/art/models/npc/npc_guard_cap_s60.glb）：
   大檐帽（帽墙/帽顶/帽舌/帽徽/帽带），顶点坐标直接建在 npc_lod_v1 的 bind 模型空间
   （米制、脚底 y=0、头顶 y=1.709、面朝 +Z），运行期挂在 Head 骨骼的 BoneAttachment3D 上。
   多 mesh 单 collection（每 mesh 一个运行期共享材质分区）：
   GuardCap_Crown（藏青帽顶）/ GuardCap_Band（深藏青帽墙）/ GuardCap_Visor（黑亮帽舌）/
   GuardCap_Braid（金色帽带）/ GuardCap_Badge（金色帽徽外圈）/ GuardCap_BadgeCore（暗红徽芯）。
2. `npc_guard_baton_s60`（→ npc_guard_baton_s60.glb）：
   手持夜光警棍（黑色棍身 + 藏青握把 + 金色箍环 + 琥珀自发光下段），同样建在 npc_lod_v1
   bind 模型空间、右手 rest 位置附近，运行期挂在 Right_Hand 骨骼上：
   GuardBaton_Shaft / GuardBaton_Grip / GuardBaton_Collar / GuardBaton_Glow。

只做小件，不复制 10 万 tri 主角；人体复用 npc_lod_v1.glb（约 3 万 tri/67 骨/7 动作），
制服外观由 src/NPC/NpcGuardVisual.cs 的共享 ShaderMaterial 分区着色（藏青制服/浅蓝衬衣领+
深色领带/金色肩章/金扣/胸徽/腰带+金扣/黑皮鞋），不动 NpcRiggedVisual 的学生制服路径。

用法（Blender 5.3，仓库根执行）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup `
        -P art/tools/build_npc_guard_s60.py -- --out art/src/npc/npc_guard_s60.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b art/src/npc/npc_guard_s60.blend `
        -P art/tools/export_kit.py -- --out assets/art/models/npc `
        --only npc_guard_cap_s60,npc_guard_baton_s60 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector


# ── 坐标：Godot 模型空间 (x,y,z) → Blender (x,-z,y)（export_kit 的 +Y Up 口径）──
def _b(x, y, z):
    return (x, -z, y)


def mesh_from_bm(bm, name="tmp"):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    return me


def smooth_shade(me, angle_deg=40.0):
    bm = bmesh.new()
    bm.from_mesh(me)
    lim = math.radians(angle_deg)
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) == 2:
            e.smooth = e.calc_face_angle(0.0) < lim
        else:
            e.smooth = False
    bm.to_mesh(me)
    bm.free()


def assemble(name, mesh_list, mat, coll, smooth_angle=40.0):
    bm = bmesh.new()
    for m in mesh_list:
        bm.from_mesh(m)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for m in mesh_list:
        bpy.data.meshes.remove(m)
    smooth_shade(out, smooth_angle)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    ob.location = (0.0, 0.0, 0.0)
    coll.objects.link(ob)
    return ob


def new_material(name, rgb=(0.7, 0.7, 0.7)):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.75
    return mat


def ellipse_lathe_y(profile, cx, cz, rx, rz, sides=24, cap_bottom=True, cap_top=True):
    """Godot 模型空间：剖面 [(factor, y)] 绕椭圆 XZ 轴旋转（rx/rz 为基准半径）。"""
    bm = bmesh.new()
    rings = []
    for f, y in profile:
        ring = []
        for k in range(sides):
            a = 2.0 * math.pi * k / sides
            x = cx + rx * f * math.cos(a)
            z = cz + rz * f * math.sin(a)
            ring.append(bm.verts.new(Vector(_b(x, y, z))))
        rings.append(ring)
    for ra, rb in zip(rings, rings[1:]):
        for k in range(sides):
            bm.faces.new((ra[k], ra[(k + 1) % sides], rb[(k + 1) % sides], rb[k]))
    if cap_bottom:
        bm.faces.new(rings[0][::-1])
    if cap_top:
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_from_bm(bm)


def visor_mesh(cx, cz, y_in, y_out, rx_in, rz_in, rx_out, rz_out,
               a0_deg=-68.0, a1_deg=68.0, steps=16, tsteps=4, thick=0.010):
    """帽舌：前向扇形曲面板（+Z 朝前），带厚度与下垂。"""
    bm = bmesh.new()
    top, bot = [], []
    for i in range(steps + 1):
        a = math.radians(a0_deg + (a1_deg - a0_deg) * i / steps)
        row_t, row_b = [], []
        for j in range(tsteps + 1):
            t = j / tsteps
            rx = rx_in + (rx_out - rx_in) * t
            rz = rz_in + (rz_out - rz_in) * t
            x = cx + rx * math.sin(a)
            z = cz + rz * math.cos(a)
            # 轻微下弧：越靠外越下垂
            y = y_in + (y_out - y_in) * (t ** 1.15)
            row_t.append(bm.verts.new(Vector(_b(x, y, z))))
            row_b.append(bm.verts.new(Vector(_b(x, y - thick, z))))
        top.append(row_t)
        bot.append(row_b)
    for i in range(steps):
        for j in range(tsteps):
            bm.faces.new((top[i][j], top[i + 1][j], top[i + 1][j + 1], top[i][j + 1]))
            bm.faces.new((bot[i][j + 1], bot[i + 1][j + 1], bot[i + 1][j], bot[i][j]))
    for i in range(steps):
        bm.faces.new((top[i][tsteps], bot[i][tsteps], bot[i + 1][tsteps], top[i + 1][tsteps]))
        bm.faces.new((top[i + 1][0], bot[i + 1][0], bot[i][0], top[i][0]))
    for j in range(tsteps):
        bm.faces.new((top[0][j + 1], bot[0][j + 1], bot[0][j], top[0][j]))
        bm.faces.new((top[steps][j], bot[steps][j], bot[steps][j + 1], top[steps][j + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_from_bm(bm)


def rod_mesh(a, b, r0, r1=None, sides=14, caps=True):
    """Godot 模型空间两点圆杆（可锥形），带端盖。"""
    if r1 is None:
        r1 = r0
    va = Vector(_b(*a))
    vb = Vector(_b(*b))
    t = (vb - va).normalized()
    n = t.cross(Vector((0, 0, 1)))
    if n.length < 1e-4:
        n = t.cross(Vector((1, 0, 0)))
    n.normalize()
    bn = t.cross(n).normalized()
    bm = bmesh.new()
    rings = []
    for p, r in ((va, r0), (vb, r1)):
        ring = []
        for k in range(sides):
            ang = 2.0 * math.pi * k / sides
            ring.append(bm.verts.new(p + n * (math.cos(ang) * r) + bn * (math.sin(ang) * r)))
        rings.append(ring)
    for k in range(sides):
        bm.faces.new((rings[0][k], rings[0][(k + 1) % sides],
                      rings[1][(k + 1) % sides], rings[1][k]))
    if caps:
        bm.faces.new(rings[0][::-1])
        bm.faces.new(rings[1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_from_bm(bm)


def disc_z_mesh(cx, cy, z0, z1, radius, sides=18):
    """朝 +Z 的圆盘（帽徽），Godot 模型空间。"""
    return rod_mesh((cx, cy, z0), (cx, cy, z1), radius, radius, sides=sides)


# ── npc_lod_v1 头部实测（bind 空间，米）：y[1.345,1.709] x[-0.146,0.118] z[-0.137,0.159] ──
HEAD_CX = -0.014
HEAD_CZ = 0.010


def build_cap(scene, mat):
    coll = bpy.data.collections.new("npc_guard_cap_s60")
    scene.collection.children.link(coll)

    # 帽墙：包住 y 1.590..1.672 的头顶（略大于头围，底部内收）
    band = ellipse_lathe_y([
        (0.86, 1.590), (1.00, 1.590), (1.00, 1.610), (1.00, 1.664),
        (1.00, 1.672), (0.86, 1.672),
    ], HEAD_CX, HEAD_CZ, 0.140, 0.122, sides=24, cap_bottom=True, cap_top=True)
    assemble("GuardCap_Band", [band], mat, coll)

    # 帽顶：帽墙上沿外扩成盔顶（高度压低，大檐帽比例），顶面微鼓（藏青）
    crown = ellipse_lathe_y([
        (0.96, 1.666), (1.01, 1.666), (1.07, 1.686), (1.15, 1.712),
        (1.225, 1.734), (1.240, 1.744), (1.19, 1.753), (1.04, 1.759),
        (0.68, 1.762), (0.20, 1.763),
    ], HEAD_CX, HEAD_CZ, 0.140, 0.122, sides=24, cap_bottom=True, cap_top=True)
    assemble("GuardCap_Crown", [crown], mat, coll)

    # 帽舌：前向曲面板（黑亮）
    visor = visor_mesh(HEAD_CX, HEAD_CZ, 1.606, 1.566, 0.140, 0.122, 0.205, 0.255,
                       a0_deg=-68.0, a1_deg=68.0, steps=16, tsteps=4, thick=0.011)
    assemble("GuardCap_Visor", [visor], mat, coll, smooth_angle=50.0)

    # 金色帽带：帽墙下沿一圈凸起饰带
    braid = ellipse_lathe_y([
        (1.00, 1.598), (1.055, 1.598), (1.055, 1.616), (1.00, 1.616),
    ], HEAD_CX, HEAD_CZ, 0.140, 0.122, sides=24, cap_bottom=True, cap_top=True)
    assemble("GuardCap_Braid", [braid], mat, coll)

    # 帽徽：前中（金外圈 + 暗红芯）
    badge_z = HEAD_CZ + 0.122 * 1.075
    badge = disc_z_mesh(HEAD_CX, 1.684, badge_z, badge_z + 0.010, 0.029, sides=18)
    assemble("GuardCap_Badge", [badge], mat, coll)
    core = disc_z_mesh(HEAD_CX, 1.684, badge_z + 0.010, badge_z + 0.014, 0.018, sides=16)
    assemble("GuardCap_BadgeCore", [core], mat, coll)


# 右手 rest（npc_lod_v1 骨骼 rest，米）：(-0.030, 0.850, -0.276)
BATON_A = (-0.060, 0.930, -0.258)
BATON_B = (-0.130, 0.430, -0.235)


def _along(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t)


def build_baton(scene, mat):
    coll = bpy.data.collections.new("npc_guard_baton_s60")
    scene.collection.children.link(coll)
    A, B = BATON_A, BATON_B

    shaft_parts = [
        rod_mesh(_along(A, B, -0.02), _along(A, B, 0.66), 0.0165, 0.0165, sides=14),
        rod_mesh(_along(A, B, -0.02), _along(A, B, 0.075), 0.023, 0.021, sides=14),
    ]
    assemble("GuardBaton_Shaft", shaft_parts, mat, coll)

    grip_parts = [
        rod_mesh(_along(A, B, 0.070), _along(A, B, 0.275), 0.0215, 0.0215, sides=14),
        rod_mesh(_along(A, B, 0.105), _along(A, B, 0.125), 0.0245, 0.0245, sides=14),
        rod_mesh(_along(A, B, 0.185), _along(A, B, 0.205), 0.0245, 0.0245, sides=14),
        rod_mesh(_along(A, B, 0.250), _along(A, B, 0.270), 0.0245, 0.0245, sides=14),
    ]
    assemble("GuardBaton_Grip", grip_parts, mat, coll)

    collar = [rod_mesh(_along(A, B, 0.635), _along(A, B, 0.670), 0.0235, 0.0235, sides=14)]
    assemble("GuardBaton_Collar", collar, mat, coll)

    glow = [
        rod_mesh(_along(A, B, 0.665), _along(A, B, 0.965), 0.0195, 0.0190, sides=14),
        rod_mesh(_along(A, B, 0.965), _along(A, B, 1.000), 0.0190, 0.012, sides=14),
    ]
    assemble("GuardBaton_Glow", glow, mat, coll)


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mat = new_material("npc_guard_s60", (0.10, 0.13, 0.20))
    build_cap(scene, mat)
    build_baton(scene, mat)

    total = 0
    for coll in bpy.data.collections:
        for ob in coll.objects:
            ob.data.calc_loop_triangles()
            tris = len(ob.data.loop_triangles)
            total += tris
            print(f"S60_TRIS {coll.name}/{ob.name} {tris}")
    print(f"S60_TRIS_TOTAL {total}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S60_NPC_GUARD_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())