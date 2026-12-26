"""S21 操场/校园道具 kit：生成 art/src/prop/prop.blend。

用法（无头）：

    blender -b --factory-startup -P art/tools/build_prop.py -- \
        --out art/src/prop/prop.blend --textures assets/art/textures/prop

口径：尺寸以 src/CampusSpike.cs 的 BuildBenches / BuildTrashCans /
BuildFlagpole / BuildParkingLot 为准（代码优先），四件：
- 长椅 1.8(W) x 0.62(D) x 0.95(H)：座板 4 条、靠背 3 条、铸铁侧架 + 木扶手。
  节点名保留 LegL/LegR/BenchArm_L/BenchArm_R（AUD-527/P9-B3 按名取铁件材质）。
- 垃圾桶 0.5 x 0.5 x 0.91：上口外扩的桶身 + 盖/投口/两道箍。
- 旗杆基座 1.4 x 1.4 x 0.30 + 旗面 2.04 x 1.30（杆/绳/顶球仍留代码，AUD-526 钉 CylinderMesh）。
- 道闸 8 件：底座/立柱/机箱/抬杆/红条/两道红箍/配重，ParkGate_ 前缀恰 4 个（AUD-618c）。

S22 宿舍 2F 生活件（同一 kit、同一张图集）：
- 洗衣盆 ⌀0.92×0.42（回转体盆壳 + 两只提耳 + 盆塞），替代代码里的实心 Cylinder；
  碰撞仍是 CampusSpike 的 TubBody_Body（Cylinder r0.46/h0.42）。
- 晾衣绳：立柱 ⌀0.06×1.6 ×2（间距 1.1）+ 顶横杆 + 绳（y=1.55）+ 搭布 0.5×0.6；
  旧代码布顶 1.45 与绳 1.55 差 0.1m（悬空），这里布顶压到绳上。
- 值日角：扫帚（柄 ⌀0.04×1.2 + 刷头 0.30×0.10×0.22）+ 簸箕 0.34×0.12×0.30。

坐标：Blender +Y = Godot -Z（资产正面），pivot 在底面中心。
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from prop_atlas import map_zone  # noqa: E402

BEVEL = 0.006
BEVEL_SEGMENTS = 2
SMOOTH_ANGLE_DEG = 35.0

MAT = None  # type: ignore[assignment]


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--textures", required=True)
    return ap.parse_args(argv)


def move_to_collection(obj, coll):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    coll.objects.link(obj)


def ensure_uv(mesh):
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    return mesh.uv_layers.active


def assign_box_uv(obj, zone: str):
    mesh = obj.data
    uv = ensure_uv(mesh)
    xs = [v.co.x for v in mesh.vertices]
    ys = [v.co.y for v in mesh.vertices]
    zs = [v.co.z for v in mesh.vertices]
    mn = Vector((min(xs), min(ys), min(zs)))
    mx = Vector((max(xs), max(ys), max(zs)))
    span = mx - mn

    for poly in mesh.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            if axis == 0:
                u = (co.y - mn.y) / (span.y or 1.0)
                v = (co.z - mn.z) / (span.z or 1.0)
            elif axis == 1:
                u = (co.x - mn.x) / (span.x or 1.0)
                v = (co.z - mn.z) / (span.z or 1.0)
            else:
                u = (co.x - mn.x) / (span.x or 1.0)
                v = (co.y - mn.y) / (span.y or 1.0)
            uv.data[li].uv = map_zone(u, v, zone)


def apply_bevel(obj, width: float, segments: int):
    if width <= 0.0005:
        return
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(40.0)
    mod.harden_normals = True
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)


def add_box(name, size, loc, zone, coll, bevel=BEVEL, segments=BEVEL_SEGMENTS,
            rot_x=0.0, rot_y=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_box_uv(obj, zone)
    bw = min(bevel, min(size) * 0.3)
    apply_bevel(obj, bw, segments)
    if abs(rot_x) > 1e-6 or abs(rot_y) > 1e-6:
        obj.rotation_euler = (rot_x, rot_y, 0.0)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(MAT)
    return obj


def add_tapered_box(name, bottom, top, height, loc, zone, coll, bevel=BEVEL):
    """上口外扩的桶身：底面 bottom×bottom、顶面 top×top。"""
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (bottom, bottom, height)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    half = height / 2.0
    k = (top / bottom - 1.0) * 0.5
    for v in bm.verts:
        if v.co.z > 0.0:
            v.co.x *= 1.0 + 2.0 * k
            v.co.y *= 1.0 + 2.0 * k
        elif v.co.z < 0.0:
            pass
    for v in bm.verts:
        v.co.z += half
    bm.to_mesh(me)
    bm.free()
    me.update()
    assign_box_uv(obj, zone)
    apply_bevel(obj, bevel, BEVEL_SEGMENTS)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(MAT)
    return obj


def add_cyl(name, radius, depth, loc, zone, coll, axis="Z", verts=16, bevel=0.003):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=(0.0, 0.0, 0.0)
    )
    obj = bpy.context.active_object
    obj.name = name
    uv = ensure_uv(obj.data)
    for poly in obj.data.polygons:
        for li in poly.loop_indices:
            co = obj.data.vertices[obj.data.loops[li].vertex_index].co
            u = math.atan2(co.y, co.x) / (2.0 * math.pi) + 0.5
            v = (co.z + depth / 2.0) / depth
            uv.data[li].uv = map_zone(u, v, zone)
    apply_bevel(obj, bevel, 1)
    if axis == "X":
        obj.rotation_euler = (0.0, math.radians(90.0), 0.0)
    elif axis == "Y":
        obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    if abs(obj.rotation_euler.x) + abs(obj.rotation_euler.y) > 1e-6:
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(MAT)
    return obj


def add_lathe(name, profile, segments, zone, coll):
    """回转体：profile 为闭合截面 [(r, z), ...]，绕 Z 轴旋成封闭壳（盆/碗/桶）。

    UV：侧壁按柱面（u=角度、v=高度），近水平面按包围盒平面投影——
    回转面用按面法线主轴投影会在 ±X/±Y 交界处翻 UV，盆壁会看出接缝。
    """
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        if r <= 1e-6:
            rings.append([bm.verts.new((0.0, 0.0, z))])
        else:
            rings.append([
                bm.verts.new((r * math.cos(2.0 * math.pi * i / segments),
                              r * math.sin(2.0 * math.pi * i / segments), z))
                for i in range(segments)
            ])
    for ra, rb in zip(rings, rings[1:]):
        if len(ra) == 1 and len(rb) == 1:
            continue
        for i in range(segments):
            j = (i + 1) % segments
            if len(ra) == 1:
                bm.faces.new((ra[0], rb[i], rb[j]))
            elif len(rb) == 1:
                bm.faces.new((ra[i], ra[j], rb[0]))
            else:
                bm.faces.new((ra[i], ra[j], rb[j], rb[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()

    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    move_to_collection(obj, coll)

    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    zs = [v.co.z for v in me.vertices]
    x0, x1 = min(xs), max(xs)
    y0, y1 = min(ys), max(ys)
    z0, z1 = min(zs), max(zs)
    uv = ensure_uv(me)
    for poly in me.polygons:
        horiz = abs(poly.normal.z) > 0.7
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            if horiz:
                u = (co.x - x0) / ((x1 - x0) or 1.0)
                v = (co.y - y0) / ((y1 - y0) or 1.0)
            else:
                u = math.atan2(co.y, co.x) / (2.0 * math.pi) + 0.5
                v = (co.z - z0) / ((z1 - z0) or 1.0)
            uv.data[li].uv = map_zone(u, v, zone)
    obj.data.materials.append(MAT)
    return obj


def add_flag_cloth(name, width, height, loc, zone, coll, wave_amp=0.10, waves=1.15,
                   thickness=0.012, segs_x=26, segs_z=8):
    """旗面：XZ 平面网格 + Y 向行波（固定边贴杆，自由边摆幅最大）。"""
    bpy.ops.mesh.primitive_grid_add(
        x_subdivisions=segs_x, y_subdivisions=segs_z, size=1.0, location=(0.0, 0.0, 0.0)
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (width, height, 1.0)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    me = obj.data
    for v in me.vertices:
        t = (v.co.x + width / 2.0) / width  # 0=贴杆边，1=自由边
        # 网格在 XY 平面（法线 +Z）：先沿 Z 起伏，随后的 90° 旋转会把它变成 Y 向厚度摆动。
        v.co.z += wave_amp * t * math.sin(2.0 * math.pi * waves * t + 0.35)
        v.co.y *= 1.0 - 0.012 * t
    # 网格是 XY 平面：转到 XZ（绕 X 转 90°），厚度沿 Y。
    obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = thickness
    sol.offset = 0.0
    bpy.ops.object.modifier_apply(modifier=sol.name)
    assign_box_uv(obj, zone)
    # UV 不做逐面拉伸：旗面按整体宽高铺满 red 区。
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(MAT)
    return obj


def new_collection(name):
    coll = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(coll)
    return coll


def join_parts(parts, name):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    obj.data.name = name
    tri = obj.modifiers.new("Triangulate", "TRIANGULATE")
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=tri.name)
    try:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(SMOOTH_ANGLE_DEG))
    except Exception as exc:  # noqa: BLE001
        print(f"[warn] shade_auto_smooth 不可用（{exc}），回退 shade_smooth")
        bpy.ops.object.shade_smooth()
    return obj


# ── 各件构造 ─────────────────────────────────────────────────────────
def build_bench(coll):
    """公园长椅：铸铁侧架 + 木座板/靠背 + 木扶手。

    V5c：木条改厚倒角（0.008 / 3 段）+ 两端封板；铸铁侧架加低处横拉肋。
    5 mesh 结构、铁件节点名（LegL/LegR/BenchArm_L/BenchArm_R）与旧包络不变。
    """
    parts = []
    fx = 0.78
    for s, sx in enumerate((-fx, fx)):
        side = "L" if s == 0 else "R"
        parts.append(add_box(f"Leg{side}", (0.05, 0.05, 0.44), (sx, -0.20, 0.22), "iron", coll))
        parts.append(add_box(f"Iron_BackLeg_{side}", (0.05, 0.06, 0.44), (sx, 0.16, 0.22), "iron", coll))
        parts.append(add_box(f"Iron_Rail_{side}", (0.05, 0.46, 0.05), (sx, -0.02, 0.40), "iron", coll))
        parts.append(add_box(f"Iron_BackPost_{side}", (0.05, 0.05, 0.55), (sx, 0.255, 0.72),
                             "iron", coll, rot_x=math.radians(-8.0)))
        parts.append(add_box(f"BenchArm_{side}", (0.05, 0.05, 0.19), (sx, -0.18, 0.575), "iron", coll))
        parts.append(add_box(f"Armrest_{side}", (0.06, 0.42, 0.045), (sx, -0.005, 0.66),
                             "wood_dark", coll, bevel=0.010, segments=2))
        # V5c 铸铁侧架：低处横拉肋 + 前腿到横梁的斜肋（均落在 LegL 包络内，并进 LegL）
        parts.append(add_box(f"Iron_Stretcher_{side}", (0.05, 0.40, 0.05), (sx, -0.02, 0.06),
                             "iron", coll, bevel=0.004, segments=1))
        ang = math.atan2(0.28, 0.36)
        parts.append(add_box(f"Iron_Brace_{side}", (0.05, 0.4566, 0.05),
                             (sx, -0.02, 0.24), "iron", coll,
                             bevel=0.004, segments=2, rot_x=ang))
    parts.append(add_box("Seat", (1.74, 0.46, 0.03), (0.0, -0.005, 0.415), "wood", coll,
                         bevel=0.010, segments=2))
    for i, sy in enumerate((-0.175, -0.06, 0.055, 0.17)):
        parts.append(add_box(f"BenchSlat_{i}", (1.78, 0.095, 0.045), (0.0, sy, 0.4525), "wood",
                             coll, bevel=0.008, segments=3))
    parts.append(add_box("BackSlat_Low", (1.78, 0.04, 0.085), (0.0, 0.250, 0.71), "wood",
                         coll, rot_x=math.radians(-8.0), bevel=0.010, segments=2))
    parts.append(add_box("BackSlat_Mid", (1.78, 0.04, 0.085), (0.0, 0.262, 0.805), "wood",
                         coll, rot_x=math.radians(-8.0), bevel=0.010, segments=2))
    parts.append(add_box("Backrest", (1.78, 0.04, 0.10), (0.0, 0.275, 0.90), "wood",
                         coll, rot_x=math.radians(-8.0), bevel=0.010, segments=2))
    # V5c 端头封板：座板两端的横向封边（贴着座板底，不超旧包络；Blender y=进深 / z=高）
    for s, sx in enumerate((-0.85, 0.85)):
        parts.append(add_box(f"BenchEnd_{s}", (0.08, 0.44, 0.03), (sx, -0.0025, 0.418),
                             "wood", coll, bevel=0.006, segments=2))
    # S21：20 个独立 mesh 在 Godot 里是 20 个 draw call（6 张椅 = 120）。
    # 木件合成 1 件 BenchWood；次要铁件并进 LegL（同名保留，audit P9-B3 仍按名找），
    # 铁件只留 LegL/LegR/BenchArm_L/BenchArm_R 四个——每张椅 5 件。
    iron_keep = [o for o in parts if o.name in
                 ("LegL", "LegR", "BenchArm_L", "BenchArm_R")]
    iron_extra = [o for o in parts if o.name.startswith(("Iron_",))
                  and o not in iron_keep]
    wood = [o for o in parts if o not in iron_keep and o not in iron_extra]
    if iron_extra:
        join_parts([iron_keep[0]] + iron_extra, "LegL")
    join_parts(wood, "BenchWood")
    return iron_keep + [bpy.data.objects["BenchWood"]]


def build_trashcan(coll):
    """垃圾桶：上口外扩桶身 + 盖（带投口）+ 两道箍。"""
    parts = [
        add_tapered_box("Body", 0.40, 0.46, 0.86, (0.0, 0.0, 0.0), "paint", coll, bevel=0.008),
        add_box("Lid", (0.50, 0.50, 0.05), (0.0, 0.0, 0.885), "paint", coll, bevel=0.012),
        add_box("Slot", (0.24, 0.02, 0.055), (0.0, -0.245, 0.885), "iron", coll, bevel=0.003),
        add_box("CanBand_Low", (0.415, 0.415, 0.035), (0.0, 0.0, 0.16), "iron", coll, bevel=0.004),
        add_box("CanBand_High", (0.455, 0.455, 0.035), (0.0, 0.0, 0.66), "iron", coll, bevel=0.004),
    ]
    # 5 mesh → 2（桶身+盖 / 投口+两道箍），draw call 减半。
    join_parts([parts[0], parts[1]], "CanBody")
    join_parts(parts[2:], "CanTrim")
    return [bpy.data.objects["CanBody"], bpy.data.objects["CanTrim"]]


def build_flag_base(coll):
    """旗杆基座：方台 + 台面压条 + 钢护圈（杆本体仍由代码 CylinderMesh 承担）。"""
    parts = [
        add_box("Base", (1.40, 1.40, 0.28), (0.0, 0.0, 0.14), "concrete", coll, bevel=0.012),
        add_box("BaseStep", (1.12, 1.12, 0.06), (0.0, 0.0, 0.31), "concrete", coll, bevel=0.008),
        add_cyl("Collar", 0.20, 0.10, (0.0, 0.0, 0.39), "steel", coll, verts=18),
    ]
    # 方台 + 压条合成 1 件，护圈单独（不同图集分区，留 2 件）。
    join_parts([parts[0], parts[1]], "FlagBase")
    return [bpy.data.objects["FlagBase"], parts[2]]


def build_flag(coll):
    """旗面 2.04 x 1.30：贴杆边在局部 x=-1.02，顶 10.65 / 底 9.35（父节点取杆原点）。"""
    part = add_flag_cloth("Flag", 2.04, 1.30, (1.18, 0.0, 10.0), "red", coll)
    return [part]


def build_park_gate(coll):
    """道闸：底座/立柱/机箱/抬杆/红条 + 两道红箍 + 配重（抬杆态，杆朝 -Z 伸 4m）。"""
    parts = [
        add_box("ParkGate_Base", (0.40, 0.40, 0.30), (0.0, 0.0, 0.15), "concrete", coll, bevel=0.010),
        add_box("ParkGate_Post", (0.22, 0.22, 1.55), (0.0, 0.0, 0.775), "iron", coll, bevel=0.008),
        add_box("GateBox", (0.26, 0.13, 0.42), (0.0, 0.175, 0.72), "iron", coll, bevel=0.010),
        add_box("ParkGate_Arm", (0.09, 4.00, 0.095), (0.0, 2.00, 1.45), "white", coll, bevel=0.008),
        add_box("ParkGate_Strip", (0.105, 0.80, 0.105), (0.0, 3.40, 1.45), "red", coll, bevel=0.004),
        add_box("ArmBand_A", (0.105, 0.50, 0.105), (0.0, 1.40, 1.45), "red", coll, bevel=0.004),
        add_box("ArmBand_B", (0.105, 0.50, 0.105), (0.0, 2.60, 1.45), "red", coll, bevel=0.004),
        add_box("Iron_Counter", (0.16, 0.44, 0.16), (0.0, -0.34, 1.45), "iron", coll, bevel=0.008),
    ]
    # 8 mesh → 4：立柱/机箱/配重合成 ParkGate_Post（前缀仍命中铁件分流），
    # 红条 + 两道红箍合成 ParkGate_Strip；底座与抬杆各留 1 件。
    join_parts([parts[1], parts[2], parts[7]], "ParkGate_Post")
    join_parts([parts[4], parts[5], parts[6]], "ParkGate_Strip")
    return [parts[0], bpy.data.objects["ParkGate_Post"], parts[3],
            bpy.data.objects["ParkGate_Strip"]]


# ── S22：宿舍 2F 生活件（洗衣盆 / 晾衣绳 / 值日角）──────────────────
def build_laundry_tub(coll):
    """洗衣盆 ⌀0.92×0.42：回转盆壳（壁厚 0.02、口沿外翻）+ 两只提耳 + 盆塞。

    代码里是一个实心 Cylinder（r0.46/h0.42）——盆口是实心圆面；回转壳把
    「盆」的语义做出来。碰撞仍由 CampusSpike 的 TubBody_Body（r0.46/h0.42）承担。
    """
    profile = [
        (0.000, 0.000), (0.400, 0.000), (0.445, 0.030), (0.455, 0.080),
        (0.455, 0.370), (0.470, 0.395), (0.470, 0.415), (0.440, 0.420),
        (0.435, 0.395), (0.435, 0.060), (0.000, 0.060),
    ]
    parts = [add_lathe("TubShell", profile, 28, "white", coll)]
    for i, sx in enumerate((-0.4875, 0.4875)):
        parts.append(add_box(f"TubEar_{i}", (0.045, 0.10, 0.045), (sx, 0.0, 0.395),
                             "steel", coll, bevel=0.006))
    parts.append(add_cyl("TubPlug", 0.035, 0.014, (0.0, 0.0, 0.067), "steel", coll,
                         verts=12, bevel=0.002))
    return join_parts(parts, "TubBody")


def build_clothesline(coll):
    """晾衣绳：立柱 ⌀0.06×1.6 ×2（间距 1.1）+ 顶横杆 + 绳 y=1.55 + 搭布 0.5×0.6。

    旧代码布顶 1.45、绳 1.55，布悬在绳下 0.1m；这里布顶（折边 1.56）压在绳上。
    """
    rig = []
    for s, y in enumerate((-0.55, 0.55)):
        rig.append(add_cyl(f"LinePost_{s}", 0.030, 1.600, (0.0, y, 0.800), "steel", coll,
                           verts=12, bevel=0.002))
        rig.append(add_box(f"LineCap_{s}", (0.16, 0.035, 0.035), (0.0, y, 1.585),
                           "steel", coll, bevel=0.004))
    rig.append(add_cyl("LineRope", 0.008, 1.140, (0.0, 0.0, 1.550), "steel", coll,
                       axis="Y", verts=8, bevel=0.0))
    rig_obj = join_parts(rig, "Dorm2F_Water_LineRig")

    cloth = [
        add_box("ClothFront", (0.50, 0.012, 0.60), (0.0, -0.013, 1.250), "white", coll,
                bevel=0.004),
        add_box("ClothBack", (0.50, 0.012, 0.58), (0.0, 0.013, 1.260), "white", coll,
                bevel=0.004),
        add_box("ClothFold", (0.50, 0.040, 0.022), (0.0, 0.0, 1.549), "white", coll,
                bevel=0.004),
    ]
    cloth_obj = join_parts(cloth, "Dorm2F_Water_LineCloth")
    return [rig_obj, cloth_obj]


def build_duty_set(coll):
    """值日角：扫帚（柄 ⌀0.04×1.2 + 刷头 0.30×0.10×0.22）+ 簸箕 0.34×0.12×0.30。

    落位沿用旧代码局部坐标：柄 x=-0.12、刷头 x=-0.02、簸箕 (0.16, 0.16)（Godot z）。
    刷头拆成 6 条刷毛，簸箕做成开口三面围板（旧代码是一个实心盒）。
    """
    broom = [
        add_cyl("BroomStick", 0.020, 1.200, (-0.12, 0.0, 0.620), "wood", coll,
                verts=10, bevel=0.002),
        add_cyl("BroomGrip", 0.023, 0.100, (-0.12, 0.0, 1.150), "wood_dark", coll,
                verts=10, bevel=0.002),
        add_box("BroomHead", (0.30, 0.22, 0.055), (-0.02, 0.0, 0.073), "wood_dark", coll,
                bevel=0.004),
    ]
    for i in range(6):
        x = -0.02 - 0.125 + i * 0.05
        broom.append(add_box(f"Bristle_{i}", (0.042, 0.20, 0.048), (x, 0.0, 0.024),
                             "wood", coll, bevel=0.003))
    broom_obj = join_parts(broom, "BroomHandle_Body")

    # 簸箕：局部原点在盘底中心；整件再落到旧代码 (x=+0.16, Godot z=+0.16)，
    # 旧盒 center y=0.06、高 0.12 → 底面贴地，这里同样从 z=0 起。
    pan = [
        add_box("PanFloor", (0.34, 0.30, 0.012), (0.0, 0.0, 0.006), "steel", coll, bevel=0.003),
        add_box("PanBack", (0.34, 0.02, 0.11), (0.0, 0.14, 0.055), "steel", coll, bevel=0.004),
        add_box("PanSideL", (0.012, 0.28, 0.10), (-0.164, 0.0, 0.050), "steel", coll, bevel=0.003),
        add_box("PanSideR", (0.012, 0.28, 0.10), (0.164, 0.0, 0.050), "steel", coll, bevel=0.003),
        add_box("PanLip", (0.34, 0.02, 0.016), (0.0, -0.14, 0.008), "steel", coll, bevel=0.003),
    ]
    for part in pan:
        for v in part.data.vertices:
            v.co.x += 0.16
            v.co.y += -0.16
    pan_obj = join_parts(pan, "Dustpan")
    return [broom_obj, pan_obj]


# ── 材质 ─────────────────────────────────────────────────────────────
def load_image(path, non_color=False):
    img = bpy.data.images.load(path, check_existing=True)
    img.colorspace_settings.name = "Non-Color" if non_color else "sRGB"
    img.pack()
    return img


def build_material(tex_dir):
    global MAT
    trim = load_image(os.path.join(tex_dir, "prop_trim.png"))
    orm = load_image(os.path.join(tex_dir, "prop_orm.png"), non_color=True)
    normal = load_image(os.path.join(tex_dir, "prop_normal.png"), non_color=True)

    mat = bpy.data.materials.new("prop_kit")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex_a = nt.nodes.new("ShaderNodeTexImage")
    tex_a.image = trim
    tex_o = nt.nodes.new("ShaderNodeTexImage")
    tex_o.image = orm
    tex_n = nt.nodes.new("ShaderNodeTexImage")
    tex_n.image = normal

    sep = nt.nodes.new("ShaderNodeSeparateColor")
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0
    nmap = nt.nodes.new("ShaderNodeNormalMap")

    nt.links.new(tex_a.outputs["Color"], mix.inputs["A"])
    nt.links.new(tex_o.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Red"], mix.inputs["B"])
    nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    nt.links.new(sep.outputs["Green"], bsdf.inputs["Roughness"])
    nt.links.new(sep.outputs["Blue"], bsdf.inputs["Metallic"])
    nt.links.new(tex_n.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    MAT = mat
    return mat


def main() -> int:
    args = parse_args()
    out = os.path.abspath(args.out)
    tex_dir = os.path.abspath(args.textures)
    os.makedirs(os.path.dirname(out), exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    build_material(tex_dir)

    specs = [
        ("prop_bench", build_bench),
        ("prop_trashcan", build_trashcan),
        ("prop_flag_base", build_flag_base),
        ("prop_flag", build_flag),
        ("prop_park_gate", build_park_gate),
        # S22：宿舍 2F 生活件（同一张 prop 图集，运行期共享材质覆盖）
        ("prop_laundry_tub", build_laundry_tub),
        ("prop_clothesline", build_clothesline),
        ("prop_duty_set", build_duty_set),
    ]
    for name, fn in specs:
        coll = new_collection(name)
        made = fn(coll)
        objs = made if isinstance(made, list) else [made]
        verts = sum(len(o.data.vertices) for o in objs)
        tris = sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons)
        print(f"BUILD {name} parts={len(objs)} verts={verts} tris~{tris}")

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"PROP saved {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
