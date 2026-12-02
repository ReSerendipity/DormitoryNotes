"""S09 教学楼外壳 A：生成 art/src/teach/teach.blend（6 个 collection）。

用法（无头）：

    blender -b --factory-startup -P art/tools/build_teach.py -- \
        --out art/src/teach/teach.blend --textures assets/art/textures/teach \
        [--openings-out art/src/teach/teach_openings.json]

口径（全部量自 src/CampusSpike.cs，单位 m；坐标为**教学楼局部坐标**
= `_teachingScaleRoot` 子级坐标，即 BuildingWithDoor 的 basePos/size 口径，
不含 1.25× 缩放；资产的落位由 S10 用 Transform3D 摆回世界）：

- 楼体 nominal：x∈[-26,-2]、z∈[-66,-54]、y∈[0,16.2]，墙厚 0.30
  （`BuildingWithDoor` const float wall = 0.3f，CampusSpike.cs:5498）；
  四面墙外皮正好落在 x[-26,-2] / z[-66,-54]。
- 南立面窗阵：`teachSouthX`（CampusSpike.cs:4723）× `teachFloors`（:4717），
  单樘 1.9 × 1.6（`WindowTeachSouth` :4713 传入 1.9/1.6），
  门洞格 (-14, 2.4) 由 `if (... ) continue`（:4730-4731）跳过。
- 门洞：`doorHalf=0.6` / `doorHeight=2.4`（:5499-5500）。
- 教室两跨：`frontOpenings` = (-22,1.9,1.6,1.6) / (-19.4,1.9,1.6,1.6)（:641-645），
  与同格窗洞同坐标同尺寸。
- 东西山墙窗：z∈{-65,-62,-59,-56} × teachFloors，1.9(沿 z) × 1.6（:4743-4750）。
- 雨篷/台阶/柱：`Vis_TeachCanopy` 等（:5191-5208）。
- 勒脚：`BuildFacadeTrim` PlinthH=0.6 / PlinthT=0.12，正面拆两段让门洞（:2361-2379）。
- 屋面/女儿墙/压顶：`RoofTrim`（:5600-5604）、`BuildFacadeTrim`
  ParapetH=0.7 / ParapetT=0.24 / CapH=0.06 / CapOver=0.07（:2307-2358）；
  楼板边梁为按层高 3.24 模数新增的结构边梁（代码无对应几何，见 S09-report 偏差节）。

硬口径（工单）：按真实尺寸建、不带 1.25× 缩放；窗洞 15 mm 倒角 + 窗台泛水斜面；
墙面分格缝 ≤1 cm 内凹、3 m 模数、几何开槽不靠贴图；材质共用 teach_trim 2K。
禁止在资产里建窗框/玻璃/门扇/装饰线/钟（S11）。
"""
from __future__ import annotations

import argparse
import json
import math
import os
import sys

import bpy
import bmesh
from mathutils import Matrix, Vector

# ── atlas 分区（与 gen_teach_textures.py 一致）────────────────────────────
ZONE = {
    "wall": (0.02, 0.52, 0.48, 0.98),
    "concrete": (0.52, 0.52, 0.98, 0.98),
    "plinth": (0.02, 0.02, 0.48, 0.48),
    "metal": (0.52, 0.02, 0.98, 0.48),
}
UV_MARGIN = 0.02
TILE = {"wall": 3.0, "concrete": 1.5, "plinth": 1.5, "metal": 0.6}

# ── 代码量取常量（m）─────────────────────────────────────────────────────
X0, X1 = -26.0, -2.0
ZF, ZB = -54.0, -66.0
Y0, Y1 = 0.0, 16.2
WALL = 0.30

TEACH_FLOORS = [2.4, 5.5, 8.6, 11.7, 14.8]
TEACH_SOUTH_X = [-24.6, -22.0, -19.4, -16.8, -14.0, -11.4, -8.6, -6.0, -3.4]
WIN_W, WIN_H = 1.9, 1.6
DOOR_CX, DOOR_HALF, DOOR_H = -14.0, 0.6, 2.4
SIDE_Z = [-65.0, -62.0, -59.0, -56.0]

# ── S10 室内件口径（教学楼局部坐标，均取自 src/World/ClassroomPilot.cs 与
# BuildingWithDoor 的碰撞常量；资产按真实尺寸建，不带 1.25× 缩放）──
CLASSROOM_X0, CLASSROOM_X1 = -24.6, -16.8     # ClassroomWestX / ClassroomEastX（真实值）
CLASSROOM_ZN, CLASSROOM_ZS = -65.5, -54.3     # ClassroomNorthZ / ClassroomSouthZ
CLASSROOM_CEIL = 3.6                          # ClassroomCeilingY（真实值）
ROOM_WALL_T = 0.2                              # ClassroomWallThickness
HALL_PART_X0, HALL_PART_X1 = -16.8, -2.0       # hallPartitionFromX=-16.8 → 东墙
HALL_PART_Z0, HALL_PART_Z1 = -57.5, -57.2     # zFront-3.2-0.3 → zFront-3.2
CLASSROOM_DOOR_Z, CLASSROOM_DOOR_HALF, CLASSROOM_DOOR_H = -55.2, 0.5, 2.1

GROOVE_W = 0.010       # 分格缝宽（≤1 cm）
GROOVE_D = 0.010       # 分格缝内凹深度（≤1 cm）
MODULE = 3.0           # 3 m 模数
CHAMFER = 0.015        # 窗洞 15 mm 倒角
BEVEL = 0.008          # 其余件倒角
SILL_OUT = 0.008      # 窗台泛水外挑（≤1 cm，保证墙簇包围盒不超出设计轮廓）
SILL_TH = 0.04         # 窗台泛水板厚
SILL_DROP = 0.03       # 泛水坡降（外口低于内口）
# S11b：泛水整体外移 2.5 mm（内端随之缩短，外挑量仍 8 mm），外口上下棱倒角 0.8 mm，
# 消除泛水面与墙内面/洞口披露面的共面 z-fighting（近景窗台白挑檐锯齿）。
SILL_SHIFT = 0.0025
SILL_CHAMFER = 0.0008

# 局部 → Blender：glTF 导出 +Y Up 时 (x, y, z)_bld = (x, -z, y)_local；
# 再叠加本 collection 的 pivot（底面中心口径，单位局部坐标）。
PIVOT = (0.0, 0.0, 0.0)


def set_pivot(px: float, py: float, pz: float) -> None:
    global PIVOT
    PIVOT = (px, py, pz)


def _b(x, y, z):
    px, py, pz = PIVOT
    return (x - px, -(z - pz), y - py)


def bb(x0, x1, y0, y1, z0, z1):
    """local 轴对齐盒 → Blender 空间轴对齐盒 (x0,x1,y0,y1,z0,z1)。"""
    return (x0 - PIVOT[0], x1 - PIVOT[0], -(z1 - PIVOT[2]), -(z0 - PIVOT[2]),
            y0 - PIVOT[1], y1 - PIVOT[1])


def to_local(co) -> Vector:
    return Vector((co.x + PIVOT[0], co.z + PIVOT[1], -co.y + PIVOT[2]))


def link(obj):
    bpy.context.scene.collection.objects.link(obj)
    return obj


def mesh_from_bm(name, bm):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    return me


def box_obj(name, x0, x1, y0, y1, z0, z1):
    """local 轴对齐盒。"""
    bx0, bx1, by0, by1, bz0, bz1 = bb(x0, x1, y0, y1, z0, z1)
    bm = bmesh.new()
    res = bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(bx1 - bx0, by1 - by0, bz1 - bz0), verts=res["verts"])
    bmesh.ops.translate(bm, vec=((bx0 + bx1) / 2, (by0 + by1) / 2, (bz0 + bz1) / 2),
                        verts=res["verts"])
    ob = bpy.data.objects.new(name, mesh_from_bm(name, bm))
    return link(ob)


def boxes_obj(name, boxes):
    """多个 local 轴对齐盒合并成一个 mesh（用于布尔切割器）。"""
    bm = bmesh.new()
    for (x0, x1, y0, y1, z0, z1) in boxes:
        bx0, bx1, by0, by1, bz0, bz1 = bb(x0, x1, y0, y1, z0, z1)
        res = bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=(bx1 - bx0, by1 - by0, bz1 - bz0), verts=res["verts"])
        bmesh.ops.translate(bm, vec=((bx0 + bx1) / 2, (by0 + by1) / 2, (bz0 + bz1) / 2),
                            verts=res["verts"])
    ob = bpy.data.objects.new(name, mesh_from_bm(name, bm))
    return link(ob)


def prism_x(name, xa, xb, section):
    """沿 x 拉伸的棱柱；section = [(z, y), ...]（local）。"""
    bm = bmesh.new()
    a = [bm.verts.new(_b(xa, y, z)) for (z, y) in section]
    b = [bm.verts.new(_b(xb, y, z)) for (z, y) in section]
    bm.verts.ensure_lookup_table()
    n = len(section)
    bm.faces.new(list(reversed(a)))
    bm.faces.new(b)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], a[j], b[j], b[i]))
    ob = bpy.data.objects.new(name, mesh_from_bm(name, bm))
    return link(ob)


def prism_z(name, za, zb, section):
    """沿 z 拉伸的棱柱；section = [(x, y), ...]（local）。"""
    bm = bmesh.new()
    a = [bm.verts.new(_b(x, y, za)) for (x, y) in section]
    b = [bm.verts.new(_b(x, y, zb)) for (x, y) in section]
    bm.verts.ensure_lookup_table()
    n = len(section)
    bm.faces.new(list(reversed(a)))
    bm.faces.new(b)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], a[j], b[j], b[i]))
    ob = bpy.data.objects.new(name, mesh_from_bm(name, bm))
    return link(ob)


def apply_mods(ob) -> None:
    """用 operator 逐个应用 modifier（无头模式下手动 depsgraph 求值会拿到过期网格，
    布尔结果时对时错——S09 实测，故走 bpy.ops）。"""
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    for mod in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)


def bool_diff(ob, cutter) -> None:
    m = ob.modifiers.new("cut", "BOOLEAN")
    m.operation = "DIFFERENCE"
    m.solver = "EXACT"
    m.object = cutter
    apply_mods(ob)
    me = cutter.data
    bpy.data.objects.remove(cutter)
    if me.users == 0:
        bpy.data.meshes.remove(me)


def bevel(ob, width: float, segments: int = 2) -> None:
    if width <= 0.0005:
        return
    m = ob.modifiers.new("bevel", "BEVEL")
    m.width = width
    m.segments = segments
    m.limit_method = "ANGLE"
    m.angle_limit = math.radians(40.0)
    m.harden_normals = True
    apply_mods(ob)


def new_collection(name):
    coll = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(coll)
    return coll


def move_to_collection(obj, coll):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    coll.objects.link(obj)


# ── 材质 ────────────────────────────────────────────────────────────────
MATS: dict[str, bpy.types.Material] = {}
ZONE_OF_MAT = {
    "teach_wall": "wall",
    "teach_concrete": "concrete",
    "teach_plinth": "plinth",
    "teach_metal": "metal",
}


def make_materials(tex_dir: str) -> None:
    albedo = bpy.data.images.load(os.path.join(tex_dir, "teach_trim.png"))
    orm = bpy.data.images.load(os.path.join(tex_dir, "teach_orm.png"))
    normal = bpy.data.images.load(os.path.join(tex_dir, "teach_normal.png"))
    orm.colorspace_settings.name = "Non-Color"
    normal.colorspace_settings.name = "Non-Color"

    for name in ZONE_OF_MAT:
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        nt = mat.node_tree
        bsdf = nt.nodes["Principled BSDF"]
        bsdf.inputs["Roughness"].default_value = 0.85
        ta = nt.nodes.new("ShaderNodeTexImage")
        ta.image = albedo
        ta.location = (-620, 260)
        nt.links.new(ta.outputs["Color"], bsdf.inputs["Base Color"])
        to = nt.nodes.new("ShaderNodeTexImage")
        to.image = orm
        to.location = (-620, -40)
        sep = nt.nodes.new("ShaderNodeSeparateColor")
        sep.location = (-380, -40)
        nt.links.new(to.outputs["Color"], sep.inputs["Color"])
        nt.links.new(sep.outputs["Green"], bsdf.inputs["Roughness"])
        nt.links.new(sep.outputs["Blue"], bsdf.inputs["Metallic"])
        tn = nt.nodes.new("ShaderNodeTexImage")
        tn.image = normal
        tn.location = (-620, -340)
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nm.location = (-380, -340)
        nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
        MATS[name] = mat
    MATS["teach_glass"] = build_glass_material()
    # WO-05：窗内腔暗背板。窗玻璃是半透的，背后直接是楼内亮墙，
    # 远看会把 84 樘窗读成一排白块；给每樘窗玻璃后 8cm 加一块深色背板。
    md = bpy.data.materials.new("teach_dark")
    md.use_nodes = True
    bd = md.node_tree.nodes["Principled BSDF"]
    bd.inputs["Base Color"].default_value = (0.035, 0.042, 0.058, 1.0)
    bd.inputs["Roughness"].default_value = 0.92
    bd.inputs["Metallic"].default_value = 0.0
    MATS["teach_dark"] = md
    # WO-05：窗套是纯色构件，不采样图集；否则 216 面的窗套会带上 1.8MB 图集贴图。
    ms = bpy.data.materials.new("teach_surround")
    ms.use_nodes = True
    bs = ms.node_tree.nodes["Principled BSDF"]
    bs.inputs["Base Color"].default_value = (0.66, 0.64, 0.60, 1.0)
    bs.inputs["Roughness"].default_value = 0.90
    MATS["teach_surround"] = ms


def map_zone(u: float, v: float, zone: str) -> tuple[float, float]:
    u0, v0, u1, v1 = ZONE[zone]
    m = UV_MARGIN
    fu = (u / TILE[zone]) % 1.0
    fv = (v / TILE[zone]) % 1.0
    return (u0 + m + fu * (u1 - u0 - 2 * m), v0 + m + fv * (v1 - v0 - 2 * m))


def assign_uv(obj) -> None:
    """按面法向做盒投影，UV 用**局部坐标**（跨件尺度一致），映射进 atlas 分区。"""
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        a, b = [i for i in range(3) if i != axis]
        slot = obj.material_slots[poly.material_index]
        zone = ZONE_OF_MAT.get(slot.name, "wall") if slot else "wall"
        for li in poly.loop_indices:
            co = to_local(me.vertices[me.loops[li].vertex_index].co)
            uv.data[li].uv = map_zone(co[a], co[b], zone)


def sanitize_mats(ob) -> None:
    """删掉布尔过程留下的空材质槽（否则 join 后出现 NONE 槽、面渲染成默认灰）。"""
    me = ob.data
    slots = list(me.materials)
    keep = [i for i, m in enumerate(slots) if m is not None]
    if len(keep) == len(slots):
        return
    remap = {old: new for new, old in enumerate(keep)}
    for poly in me.polygons:
        poly.material_index = remap.get(poly.material_index, 0)
    for i in range(len(slots) - 1, -1, -1):
        if slots[i] is None:
            me.materials.pop(index=i)


def finish(ob, mat, coll, bevel_width=BEVEL):
    sanitize_mats(ob)
    if not ob.data.materials:
        ob.data.materials.append(mat)
    bevel(ob, bevel_width, 2)
    assign_uv(ob)
    move_to_collection(ob, coll)
    return ob


def join_parts(parts, name, coll):
    bpy.ops.object.select_all(action="DESELECT")
    for ob in parts:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    ob = bpy.context.active_object
    ob.name = name
    ob.data.name = name
    try:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(35.0))
    except Exception as exc:  # noqa: BLE001
        print(f"[warn] shade_auto_smooth 不可用（{exc}）")
        bpy.ops.object.shade_smooth()
    move_to_collection(ob, coll)
    return ob


# ── 开窗表（资产 vs 代码对账用）──────────────────────────────────────────
OPENINGS = []


def record(kind, wall, cx, cy, w, h, src):
    OPENINGS.append({"kind": kind, "wall": wall, "cx": round(cx, 4), "cy": round(cy, 4),
                     "w": round(w, 4), "h": round(h, 4), "src": src})


def south_windows():
    out = []
    for col in TEACH_SOUTH_X:
        for row in TEACH_FLOORS:
            if abs(col - DOOR_CX) < 0.01 and abs(row - 2.4) < 0.01:
                continue
            out.append((col, row))
            record("window", "south", col, row, WIN_W, WIN_H, "teachSouthX x teachFloors")
    return out


def vjoints(a0, a1):
    return [a0 + MODULE * k for k in range(1, 8) if a0 + MODULE * k < a1 - 0.01]


def hjoints():
    return [Y0 + MODULE * k for k in range(1, 8) if Y0 + MODULE * k < Y1 - 0.01]


def split_segments(a0, a1, blocked, margin=0.005):
    """把 [a0,a1] 去掉 blocked（已排序区间）后的剩余段；留 5 mm，让缝在窗洞边收头。"""
    segs, cur = [], a0
    for (b0, b1) in sorted(blocked):
        b0 -= margin
        b1 += margin
        if b1 <= cur:
            continue
        if b0 >= a1:
            break
        if b0 > cur:
            segs.append((cur, b0))
        cur = max(cur, b1)
    if cur < a1:
        segs.append((cur, a1))
    return [(s, e) for (s, e) in segs if e - s > 2e-4]


def groove_cuts(openings, wall, solid):
    """返回分格缝切割盒（局部 x0,x1,y0,y1,z0,z1），**逐段避开窗洞**——
    1 cm 缝与 15 mm 倒角互切会让三角面爆炸（S09 实测 16k→3.5k）。

    openings=(c_long, c_short, w, h)：c_long 沿墙长边（南/北=x，山墙=z），
    c_short 沿高度 y；w/h 为洞在长边/高度上的尺寸。
    """
    boxes = []
    if wall in ("south", "north"):
        depth = (ZF - GROOVE_D, ZF + 0.05) if wall == "south" else (ZB - 0.05, ZB + GROOVE_D)
        lo, hi = solid[0], solid[1]
        vgs = vjoints(lo, hi)
        # 横缝要避开竖缝占位，否则切割器自身相交（EXACT 直接出空网格）
        reserved = [(g - GROOVE_W / 2 - 0.004, g + GROOVE_W / 2 + 0.004) for g in vgs]
        for g in vgs:          # 竖缝：固定 x，沿 y 分段
            blocked = [(c1 - h / 2, c1 + h / 2) for (c0, c1, w, h) in openings
                       if abs(c0 - g) < w / 2]
            for (y0, y1) in split_segments(Y0 - 0.05, Y1 + 0.05, blocked):
                boxes.append((g - GROOVE_W / 2, g + GROOVE_W / 2, y0, y1, depth[0], depth[1]))
        for g in hjoints():    # 横缝：固定 y，沿 x 分段
            blocked = [(c0 - w / 2, c0 + w / 2) for (c0, c1, w, h) in openings
                       if abs(c1 - g) < h / 2]
            blocked += reserved
            for (x0, x1) in split_segments(lo - 0.05, hi + 0.05, blocked):
                boxes.append((x0, x1, g - GROOVE_W / 2, g + GROOVE_W / 2, depth[0], depth[1]))
        return boxes
    if wall == "east":
        depth = (X1 - GROOVE_D, X1 + 0.05)
    else:
        depth = (X0 - 0.05, X0 + GROOVE_D)
    lo, hi = solid[4], solid[5]
    vgs = vjoints(lo, hi)
    reserved = [(g - GROOVE_W / 2 - 0.004, g + GROOVE_W / 2 + 0.004) for g in vgs]
    for g in vgs:              # 竖缝：固定 z，沿 y 分段
        blocked = [(c1 - h / 2, c1 + h / 2) for (c0, c1, w, h) in openings
                   if abs(c0 - g) < w / 2]
        for (y0, y1) in split_segments(Y0 - 0.05, Y1 + 0.05, blocked):
            boxes.append((depth[0], depth[1], y0, y1, g - GROOVE_W / 2, g + GROOVE_W / 2))
    for g in hjoints():        # 横缝：固定 y，沿 z 分段
        blocked = [(c0 - w / 2, c0 + w / 2) for (c0, c1, w, h) in openings
                   if abs(c1 - g) < h / 2]
        blocked += reserved
        for (z0, z1) in split_segments(lo - 0.05, hi + 0.05, blocked):
            boxes.append((depth[0], depth[1], g - GROOVE_W / 2, g + GROOVE_W / 2, z0, z1))
    return boxes


# ── 墙体建造 ────────────────────────────────────────────────────────────
def build_south(coll, mw, mc):
    # pivot 取包围盒底面中心（窗台泛水外挑 0.05 使 z 向包围盒偏 0.025）
    set_pivot(-14.0, 0.0, (ZF - WALL + SILL_SHIFT + ZF + SILL_OUT) / 2)
    # 南北墙在 x 向上让开双面厚（角区由山墙填），避免与山墙端面共面闪面。
    solid = (X0 + WALL, X1 - WALL, Y0, Y1, ZF - WALL, ZF)
    wins = south_windows()
    openings = [(cx, cy, WIN_W, WIN_H) for (cx, cy) in wins]
    openings.append((DOOR_CX, DOOR_H / 2, DOOR_HALF * 2, DOOR_H))
    record("door", "south", DOOR_CX, DOOR_H / 2, DOOR_HALF * 2, DOOR_H,
           "doorHalf/doorHeight")

    wall = box_obj("teach_shell_south_solid", *solid)
    cut = [(cx - w / 2, cx + w / 2, cy - h / 2, cy + h / 2, solid[4] - 0.2, solid[5] + 0.2)
           for (cx, cy, w, h) in openings]
    bool_diff(wall, boxes_obj("cut_open", cut))
    bevel(wall, CHAMFER, 2)
    # 切割器必须自身不相交：所有缝都逐段避开窗洞（groove_cuts 已分段）。
    gboxes = groove_cuts(openings, "south", solid)
    bool_diff(wall, boxes_obj("cut_groove", gboxes))
    parts = [finish(wall, mw, coll, bevel_width=0.0)]

    sills = []
    for (cx, cy) in wins:
        sill = cy - WIN_H / 2
        z_in, z_out, ch = ZF - WALL + SILL_SHIFT, ZF + SILL_OUT, SILL_CHAMFER
        sec = [(z_in, sill), (z_out - ch, sill - SILL_DROP), (z_out, sill - SILL_DROP - ch),
               (z_out, sill - SILL_DROP - SILL_TH + ch), (z_out - ch, sill - SILL_DROP - SILL_TH),
               (z_in, sill - SILL_TH)]
        sills.append(prism_x("sill", cx - WIN_W / 2, cx + WIN_W / 2, sec))
    for ob in sills:
        parts.append(finish(ob, mc, coll, bevel_width=SILL_CHAMFER))
    return join_parts(parts, "teach_shell_south", coll)


def build_side(tag, solid_x, outward, mw, mc):
    if outward > 0:
        px = (solid_x[0] + SILL_SHIFT + solid_x[1] + SILL_OUT) / 2
    else:
        px = (solid_x[0] - SILL_OUT + solid_x[1] - SILL_SHIFT) / 2
    set_pivot(px, 0.0, (ZB + ZF) / 2)
    coll = new_collection("teach_shell_" + tag)
    solid = (solid_x[0], solid_x[1], Y0, Y1, ZB, ZF)
    wins = [(z, y) for z in SIDE_Z for y in TEACH_FLOORS]
    for (z, y) in wins:
        record("window", tag, z, y, WIN_W, WIN_H, "side z x teachFloors")
    wall = box_obj("teach_shell_" + tag + "_solid", *solid)
    cut = [(solid[0] - 0.2, solid[1] + 0.2, y - WIN_H / 2, y + WIN_H / 2,
            z - WIN_W / 2, z + WIN_W / 2) for (z, y) in wins]
    bool_diff(wall, boxes_obj("cut_open", cut))
    bevel(wall, CHAMFER, 2)
    # 竖缝沿 y 向（在给定 z 处）、横缝沿 z 向（在给定 y 处）——山墙两个方向与南/北墙不同
    openings = [(z, y, WIN_W, WIN_H) for (z, y) in wins]
    gboxes = groove_cuts(openings, tag, solid)
    bool_diff(wall, boxes_obj("cut_groove", gboxes))
    parts = [finish(wall, mw, coll, bevel_width=0.0)]
    sills = []
    for (z, y) in wins:
        sill = y - WIN_H / 2
        ch = SILL_CHAMFER
        if outward > 0:
            x_in, x_out = solid[0] + SILL_SHIFT, solid[1] + SILL_OUT
            sec = [(x_in, sill), (x_out - ch, sill - SILL_DROP), (x_out, sill - SILL_DROP - ch),
                   (x_out, sill - SILL_DROP - SILL_TH + ch), (x_out - ch, sill - SILL_DROP - SILL_TH),
                   (x_in, sill - SILL_TH)]
        else:
            x_in, x_out = solid[1] - SILL_SHIFT, solid[0] - SILL_OUT
            sec = [(x_in, sill), (x_out + ch, sill - SILL_DROP), (x_out, sill - SILL_DROP - ch),
                   (x_out, sill - SILL_DROP - SILL_TH + ch), (x_out + ch, sill - SILL_DROP - SILL_TH),
                   (x_in, sill - SILL_TH)]
        sills.append(prism_z("sill", z - WIN_W / 2, z + WIN_W / 2, sec))
    for ob in sills:
        parts.append(finish(ob, mc, coll, bevel_width=SILL_CHAMFER))
    return join_parts(parts, "teach_shell_" + tag, coll)


def build_north(coll, mw):
    set_pivot(-14.0, 0.0, -65.85)
    # 北墙同南墙：x 向让开双面厚，角区由山墙填。
    solid = (X0 + WALL, X1 - WALL, Y0, Y1, ZB, ZB + WALL)
    wall = box_obj("teach_shell_north_solid", *solid)
    bevel(wall, BEVEL, 2)
    bool_diff(wall, boxes_obj("cut_groove", groove_cuts([], "north", solid)))
    return join_parts([finish(wall, mw, coll, bevel_width=0.0)], "teach_shell_north", coll)


# ── 其余件 ──────────────────────────────────────────────────────────────
def build_slab_edges(coll, mc, mm):
    set_pivot(-14.0, 3.24 - 0.25, -60.0)   # 最低一层边梁底面 = 0（pivot 底面中心）
    parts = []
    roof = box_obj("roof_slab", X0 - 0.8, X1 + 0.8, Y1, Y1 + 0.6, ZB - 0.8, ZF + 0.8)
    parts.append(finish(roof, mc, coll))

    parapet = [
        ("F", X0 - 0.8, X1 + 0.8, ZF + 0.8 - 0.24, ZF + 0.8),
        ("B", X0 - 0.8, X1 + 0.8, ZB - 0.8, ZB - 0.8 + 0.24),
        ("L", X0 - 0.8, X0 - 0.8 + 0.24, ZB - 0.8 + 0.24, ZF + 0.8 - 0.24),
        ("R", X1 + 0.8 - 0.24, X1 + 0.8, ZB - 0.8 + 0.24, ZF + 0.8 - 0.24),
    ]
    for (_tag, px0, px1, pz0, pz1) in parapet:
        ob = box_obj("parapet_" + _tag, px0, px1, Y1 + 0.6, Y1 + 0.6 + 0.7, pz0, pz1)
        parts.append(finish(ob, mc, coll))
    caps = [
        ("F", X0 - 0.8 - 0.07, X1 + 0.8 + 0.07, ZF + 0.8 - 0.12 - 0.19, ZF + 0.8 - 0.12 + 0.19),
        ("B", X0 - 0.8 - 0.07, X1 + 0.8 + 0.07, ZB - 0.8 + 0.12 - 0.19, ZB - 0.8 + 0.12 + 0.19),
        ("L", X0 - 0.8 + 0.12 - 0.19, X0 - 0.8 + 0.12 + 0.19, ZB - 0.8 + 0.24, ZF + 0.8 - 0.24),
        ("R", X1 + 0.8 - 0.12 - 0.19, X1 + 0.8 - 0.12 + 0.19, ZB - 0.8 + 0.24, ZF + 0.8 - 0.24),
    ]
    for (_tag, px0, px1, pz0, pz1) in caps:
        ob = box_obj("cap_" + _tag, px0, px1, Y1 + 0.6 + 0.7, Y1 + 0.6 + 0.7 + 0.06, pz0, pz1)
        parts.append(finish(ob, mm, coll))

    for k in range(1, 6):
        ytop = 3.24 * k
        ya, yb = ytop - 0.25, ytop
        ring = [
            (X0 - 0.08, X1 + 0.08, ya, yb, ZF - 0.08, ZF + 0.08),
            (X0 - 0.08, X1 + 0.08, ya, yb, ZB - 0.08, ZB + 0.08),
            (X1 - 0.08, X1 + 0.08, ya, yb, ZB + 0.08, ZF - 0.08),
            (X0 - 0.08, X0 + 0.08, ya, yb, ZB + 0.08, ZF - 0.08),
        ]
        for i, (rx0, rx1, ry0, ry1, rz0, rz1) in enumerate(ring):
            ob = box_obj(f"beam_{k}_{i}", rx0, rx1, ry0, ry1, rz0, rz1)
            parts.append(finish(ob, mc, coll))
    return join_parts(parts, "teach_slab_edges", coll)


def build_canopy(coll, mc, mp):
    set_pivot(-14.0, 0.0, (-66.09 + -51.15) / 2)
    parts = []
    slab = box_obj("canopy_slab", -18.2, -9.8, 2.80, 3.07, ZF - 0.06, -51.9)
    parts.append(finish(slab, mc, coll))
    soffit = box_obj("canopy_soffit", -18.16, -9.84, 2.77, 2.80, ZF - 0.02, -51.94)
    parts.append(finish(soffit, mc, coll))
    for i, cx in enumerate((-17.5, -10.5)):
        col = box_obj(f"canopy_column_{i}", cx - 0.17, cx + 0.17, 0.0, 2.78, -53.12, -52.78)
        parts.append(finish(col, mc, coll))
        base = box_obj(f"canopy_column_base_{i}", cx - 0.27, cx + 0.27, 0.0, 0.22,
                       -53.22, -52.68)
        parts.append(finish(base, mc, coll))
    for step in range(3):
        d = 1.1 + step * 0.35
        cz = -52.45 + step * 0.18
        ob = box_obj(f"step_{step}", -18.2, -9.8, 0.18 * step, 0.18 * (step + 1),
                     cz - d / 2, cz + d / 2)
        parts.append(finish(ob, mc, coll))
    for i, (cx0, cx1) in enumerate(((-18.4, -18.2), (-9.8, -9.6))):
        # 台阶侧墙：沿 x 拉伸，断面在 (z, y) 平面（顶面随台阶坡度下落）
        sec = [(-53.05, 0.0), (-51.15, 0.0), (-51.15, 0.28), (-53.05, 0.82)]
        ob = prism_x(f"step_cheek_{i}", cx0, cx1, sec)
        parts.append(finish(ob, mc, coll))

    plinth = [
        ("F1", X0, X0 + 11.4, ZF - 0.03, ZF + 0.09),
        ("F2", X1 - 11.4, X1, ZF - 0.03, ZF + 0.09),
        ("B", X0, X1, ZB - 0.09, ZB + 0.03),
        ("L", X0 - 0.09, X0 + 0.03, ZB + 0.03, ZF - 0.03),
        ("R", X1 - 0.03, X1 + 0.09, ZB + 0.03, ZF - 0.03),
    ]
    for (_tag, qx0, qx1, qz0, qz1) in plinth:
        ob = box_obj("plinth_" + _tag, qx0, qx1, 0.0, 0.6, qz0, qz1)
        parts.append(finish(ob, mp, coll))
    return join_parts(parts, "teach_canopy", coll)


# ── S10 室内件建造 ────────────────────────────────────────────────────
def build_partition(coll, mw, mc):
    """1F 门厅/教室隔墙：门厅隔墙（全高，贴 BuildingWithDoor 的 hallPartitionFromX
    =-16.8 碰撞）+ 教室三面隔墙（0.2 厚、到吊顶 3.6，东墙开 1.0×2.1 教室门）。
    洞口边缘 1 cm 倒角；几何与代码碰撞盒逐值对齐（视觉换 GLB、碰撞不动）。"""
    set_pivot(-13.4, 0.0, -60.0)
    t = ROOM_WALL_T
    half = t / 2.0
    d0 = CLASSROOM_DOOR_Z - CLASSROOM_DOOR_HALF     # -55.7
    d1 = CLASSROOM_DOOR_Z + CLASSROOM_DOOR_HALF     # -54.7
    parts = []
    # 门厅隔墙：x[-16.8,-2]、z[-57.5,-57.2]、全高 16.2（与壳碰撞同盒）
    parts.append(finish(box_obj("hall_partition", HALL_PART_X0, HALL_PART_X1, 0.0, Y1,
                                HALL_PART_Z0, HALL_PART_Z1), mc, coll, bevel_width=0.006))
    # 西墙：内面 x=-24.6（中心 -24.7）
    parts.append(finish(box_obj("room_wall_w", CLASSROOM_X0 - t, CLASSROOM_X0, 0.0,
                                CLASSROOM_CEIL, CLASSROOM_ZN, CLASSROOM_ZS), mw, coll,
                        bevel_width=0.008))
    # 北墙：内面 z=-65.5（中心 -65.6），长 = 净宽 7.8 + 0.2
    parts.append(finish(box_obj("room_wall_n", CLASSROOM_X0 - half, CLASSROOM_X1 + half,
                                0.0, CLASSROOM_CEIL, CLASSROOM_ZN - t, CLASSROOM_ZN),
                        mw, coll, bevel_width=0.008))
    # 东墙三段（门洞 1.0×2.1 靠南）：北段 / 南段 / 门楣
    ex0, ex1 = CLASSROOM_X1, CLASSROOM_X1 + t
    parts.append(finish(box_obj("room_wall_e_n", ex0, ex1, 0.0, CLASSROOM_CEIL,
                                CLASSROOM_ZN, d0), mw, coll, bevel_width=0.010))
    parts.append(finish(box_obj("room_wall_e_s", ex0, ex1, 0.0, CLASSROOM_CEIL,
                                d1, CLASSROOM_ZS), mw, coll, bevel_width=0.010))
    parts.append(finish(box_obj("room_wall_e_lintel", ex0, ex1, CLASSROOM_DOOR_H,
                                CLASSROOM_CEIL, d0, d1), mw, coll, bevel_width=0.010))
    return join_parts(parts, "teach_partition", coll)


def build_stairs(coll, mc, mm):
    """主楼梯（门厅北墙边、沿 x 向直跑，1F→2F）：18 级踏步（rise 0.18 / going 0.26，
    总高 3.24）+ 1.5m 休息平台 + 两侧栏板基座。踏步前缘 3mm 倒角 + 2cm 防滑槽。
    """
    set_pivot(-5.29, 0.0, -56.35)   # 包围盒底面中心（x[-8.38,-2.2]、z[-57.1,-55.6]）
    n, rise, going, width = 18, 0.18, 0.26, 1.5
    chamfer, groove_w, groove_d = 0.003, 0.02, 0.004
    x_low, z0 = -2.2, -57.1
    run = n * going
    land = 1.5
    prof = [(0.0, 0.0)]
    for i in range(n):
        ytop = (i + 1) * rise
        t0 = i * going
        prof.append((t0, ytop - chamfer))
        prof.append((t0 + chamfer, ytop))
        gx = t0 + 0.06
        prof.append((gx, ytop))
        prof.append((gx, ytop - groove_d))
        prof.append((gx + groove_w, ytop - groove_d))
        prof.append((gx + groove_w, ytop))
        prof.append((t0 + going, ytop))
    prof.append((run + land, n * rise))
    prof.append((run + land, 0.0))
    sect = [(x_low - t, y) for (t, y) in prof]
    body = prism_z("stair_body", z0 + 0.012, z0 + width - 0.012, sect)
    parts = [finish(body, mc, coll, bevel_width=0.0)]

    # 栏板：S10b 三轮复看——「干净斜线」做法：上下沿均为平行于坡度的直线。
    # 上沿比踏步鼻线高 0.95m（标准扶手高度，从取证机位的斜视角度也能盖住全部
    # 台阶端头；只抬 20mm 时台阶端仍会从梁上方露出成锯齿），下沿降到坡度线
    # 以下 0.05m 封住踢面；顶部加深色金属扶手压顶。梯身 z 内缩 12mm 防共面；
    # 栏板/扶手仍在原 z0..z0+width 内，零碰撞（colliders.json 为空）。
    nose_off = rise + 0.95          # 鼻线 = 坡度线整体上移一个踢面高；上沿再抬高 0.95m
    lo_off = -0.05                  # 下沿比坡度线低 0.05m，封住台阶端头
    beam_lo = [(0.0, lo_off), (run, n * rise + lo_off),
               (run + land, n * rise + lo_off)]
    beam_hi = [(0.0, nose_off), (run, n * rise + nose_off),
               (run + land, n * rise + nose_off)]
    band = ([(x_low - t, y) for (t, y) in beam_lo]
            + [(x_low - t, y) for (t, y) in reversed(beam_hi)])
    cap = ([(x_low - t, y) for (t, y) in beam_hi]
           + [(x_low - t, y + 0.05) for (t, y) in reversed(beam_hi)])
    for za, zb in ((z0, z0 + 0.25), (z0 + width - 0.25, z0 + width)):
        ob = prism_z("stair_balustrade_base", za, zb, band)
        parts.append(finish(ob, mc, coll, bevel_width=0.006))
        rail = prism_z("stair_handrail_cap", za, zb, cap)
        parts.append(finish(rail, mm, coll, bevel_width=0.004))

    # 休息平台栏板：与斜梁同顶/同底，保持干净线条连续
    lx0, lx1 = x_low - run - land, x_low - run
    for (bx0, bx1, bz0, bz1) in (
            (lx0, lx0 + 0.25, z0, z0 + width),
            (lx0, lx1, z0, z0 + 0.25),
            (lx0, lx1, z0 + width - 0.25, z0 + width),
    ):
        ob = box_obj("landing_parapet", bx0, bx1, n * rise + lo_off,
                     n * rise + nose_off, bz0, bz1)
        parts.append(finish(ob, mm, coll, bevel_width=0.006))
    return join_parts(parts, "teach_stairs", coll)


def build_hall_ceiling(coll, mc, mm):
    """门厅吊顶 + 走廊 2F 楼盖封头（S10b 复看）：
    同标高同厚度的板 y 3.16–3.24，封门厅 x[-16.8,-2] / z[-57.2,-54]，
    并向北延长封住走廊条带 z[-65.7,-57.2]——否则站在走廊可越过 3.6m 高的
    教室东墙看到西壳窗外（对面楼外窗）。开梯井洞（让位 teach_stairs）+ 2 个灯具孔
    + 一条管道包覆。纯视觉件（零碰撞），不改任何既有碰撞。"""
    set_pivot(-9.4, 3.0, -55.6)
    slab = box_obj("hall_ceiling", -16.8, -2.0, 3.16, 3.24, -65.7, -54.0)
    # 梯井洞（比楼梯 footprint 四周放大 0.08）
    bool_diff(slab, box_obj("cut_stairwell", -8.56, -2.12, 2.9, 3.5, -57.2, -55.48))
    # 灯具孔（圆孔，竖向切穿）
    for cx in (-15.0, -12.0):
        bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.30, depth=0.5,
                                            location=(cx, 55.6, 3.20))
        cutter = bpy.context.active_object
        cutter.name = "cut_lamp"
        bool_diff(slab, cutter)
    parts = [finish(slab, mc, coll, bevel_width=0.004)]
    # 管道包覆：门厅南侧、吊顶之下的矩形风管
    duct = box_obj("hall_duct", -16.8, -2.0, 3.00, 3.16, -54.80, -54.45)
    parts.append(finish(duct, mm, coll, bevel_width=0.004))
    return join_parts(parts, "teach_hall_ceiling", coll)


# ── S11 立面窗模块 + 装饰件 ──────────────────────────────────────────────
# 口径全部量自 src/CampusSpike.cs（真实坐标，无 1.25×）：
# - 单樘窗洞 1.9×1.6、墙厚 0.30（BuildingWithDoor const float wall = 0.3f）；
#   窗模块深 0.10，嵌在墙厚正中（南墙 mid z=-54.15、东 -2.15、西 -25.85）。
# - 压梁/腰线/壁柱/钟/空调/天线尺寸照 BuildFacadeTrim 与 BuildTeachingFacadeProps。
WIN_W, WIN_H = 1.9, 1.6
WIN_DEPTH = 0.10
GLASS_ALPHA = 0.12
BELT_Y = (3.72, 6.82, 9.92, 13.02)
BELT_Z = -53.92
BELT_LEN = 23.6
# S11b：六道壁柱全部落在窗间缝正中（原来 -23.6/-9.8/-4.4 偏位会切到窗框）；
# 与 CampusSpike.MountTeachFacadeTrimAssets 的 pilasterX 同步。
PILASTER_X = (-23.3, -18.1, -15.4, -12.7, -10.0, -4.7)
PILASTER_Y = 0.15          # 柱底（原代码中心 8.0、高 15.7 → y[0.15,15.85]）
PILASTER_Z = -53.88        # 柱身中心面
LINTEL_Y = 2.54
LINTEL_Z = -53.96
LINTEL_H = 0.28
LINTEL_D = 0.45
AC_X = (-22.0, -19.0, -9.0, -6.0)
AC_Y = (4.11, 7.21, 10.31, 13.41)
AC_BODY_Z = -53.74        # 机身中心（原代码）
ROOF_ANT_X, ROOF_ANT_Y, ROOF_ANT_Z = -8.72, 16.8, -60.0


def build_glass_material() -> bpy.types.Material:
    """teach_glass：清玻。Alpha=0.12 / Roughness=0.03 / 双面（CullMode 关）。"""
    mat = bpy.data.materials.new("teach_glass")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (0.86, 0.93, 0.95, 1.0)
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.03
    bsdf.inputs["IOR"].default_value = 1.45
    bsdf.inputs["Alpha"].default_value = GLASS_ALPHA
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    mat.use_backface_culling = False
    mat.show_transparent_back = True
    try:
        mat.blend_method = "BLEND"
    except Exception:  # noqa: BLE001
        pass
    try:
        mat.surface_render_method = "BLENDED"
    except Exception:  # noqa: BLE001
        pass
    return mat


def cyl_obj(name, r, h, cx, cy, cz, verts=16):
    """局部坐标竖直圆柱（轴沿 local y），半径 r、高 h，中心 (cx,cy,cz)。
    与 box_obj 同口径：按当前 PIVOT 换算到 baked 坐标。"""
    px, py, pz = PIVOT
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=verts,
                          radius1=r, radius2=r, depth=h)
    bmesh.ops.translate(bm, vec=(cx - px, -(cz - pz), cy - py), verts=bm.verts)
    ob = bpy.data.objects.new(name, mesh_from_bm(name, bm))
    return link(ob)


def disc_obj(name, r, h, cx, cy, cz, verts=24):
    """局部坐标圆盘：半径 r、厚 h（沿 local z），中心 (cx,cy,cz)。"""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=verts,
                          radius1=r, radius2=r, depth=h)
    rot = Matrix.Rotation(math.radians(90), 3, "X")
    for v in bm.verts:
        v.co = rot @ v.co
    px, py, pz = PIVOT
    bmesh.ops.translate(bm, vec=(cx - px, -(cz - pz), cy - py), verts=bm.verts)
    ob = bpy.data.objects.new(name, mesh_from_bm(name, bm))
    return link(ob)


def box_local_obj(name, x0, x1, y0, y1, z0, z1, rot=None):
    """局部轴对齐盒，可带**局部空间**旋转 rot=(axis, deg, pivot)。"""
    bx0, bx1, by0, by1, bz0, bz1 = bb(x0, x1, y0, y1, z0, z1)
    bm = bmesh.new()
    res = bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(bx1 - bx0, by1 - by0, bz1 - bz0), verts=res["verts"])
    bmesh.ops.translate(bm, vec=((bx0 + bx1) / 2, (by0 + by1) / 2, (bz0 + bz1) / 2),
                        verts=res["verts"])
    if rot is not None:
        axis, deg, piv = rot
        pl = Vector(piv)
        pb = Vector((pl.x, -pl.z, pl.y))
        ax_b = {"X": Vector((1, 0, 0)), "Y": Vector((0, 0, 1)),
                "Z": Vector((0, -1, 0))}[axis]
        m = (Matrix.Translation(pb) @ Matrix.Rotation(math.radians(deg), 4, ax_b)
             @ Matrix.Translation(-pb))
        bm.transform(m)
    ob = bpy.data.objects.new(name, mesh_from_bm(name, bm))
    return link(ob)


def normalize_pivot(objs, name=""):
    """把一组合并包围盒平移成 glTF 口径（cx=0 / min_y=0 / cz=0）。
    返回锚点 G0：局部原点 (0,0,0) 在导出 glb 里的坐标。
    C# 落位：instance = Translation(target - R*G0) * R，
    target = 局部原点应落到的大/局部坐标点。同时打印 P（局部坐标下的包围盒底面中心）。"""
    mn = [math.inf] * 3
    mx = [-math.inf] * 3
    for ob in objs:
        for c in ob.bound_box:
            w = ob.matrix_world @ Vector(c)
            for k in range(3):
                mn[k] = min(mn[k], w[k])
                mx[k] = max(mx[k], w[k])
    # baked: x=local x, y=-local z, z=local y；glTF: (x, z, -y)
    t = Vector((-(mn[0] + mx[0]) / 2.0, -(mn[1] + mx[1]) / 2.0, -mn[2]))
    for ob in objs:
        ob.data.transform(Matrix.Translation(t))
    g0 = (t.x, t.z, -t.y)
    p = ((mn[0] + mx[0]) / 2.0, mn[2], -(mn[1] + mx[1]) / 2.0)
    print(f"S11_ANCHOR {name} {g0[0]:.6f} {g0[1]:.6f} {g0[2]:.6f}")
    print(f"S11_PIVOT {name} {p[0]:.6f} {p[1]:.6f} {p[2]:.6f}")
    return g0


def build_window_module(coll, mc, mg, open_variant=False):
    """单樘窗模块（S11）：洞 1.9×1.6、墙厚 0.30、模块深 0.10 居中。
    局部坐标：原点在洞口下沿中心，+y 向上，+z 朝室外。
    - frame mesh：外框 + 中竖挺 + 中横挺 + 窗台板（带滴水槽），单材质 teach_concrete；
    - glass mesh：两瓣玻璃（中竖挺两侧），材质 teach_glass（半透双面）。
    open_variant：玻璃绕上沿内倒 15°（内倒窗）。
    返回 (frame_obj, glass_obj, G0)。
    """
    set_pivot(0.0, 0.0, 0.0)
    w, h = WIN_W, WIN_H
    fw = 0.08
    hd = WIN_DEPTH / 2.0
    # S11b：框料外缘各外移 2.5 mm，嵌入洞口边（原外缘与洞口披露面共面 → 近景 z-fighting）。
    fo = 0.0025
    stem = "teach_window_module_open" if open_variant else "teach_window_module"

    parts = [
        box_obj("win_frame_bottom", -w / 2 - fo, w / 2 + fo, -fo, fw, -hd, hd),
        box_obj("win_frame_top", -w / 2 - fo, w / 2 + fo, h - fw, h + fo, -hd, hd),
        box_obj("win_frame_left", -w / 2 - fo, -w / 2 + fw, fw, h - fw, -hd, hd),
        box_obj("win_frame_right", w / 2 - fw, w / 2 + fo, fw, h - fw, -hd, hd),
        box_obj("win_mullion", -0.035, 0.035, fw, h - fw, -0.04, 0.04),
        box_obj("win_transom", -w / 2 + fw, w / 2 - fw, 0.94, 1.01, -0.04, 0.04),
    ]
    # 窗台板断面（z,y）：外口带一条 2 cm 滴水槽（向下开口）
    sill_sec = [(-0.10, 0.03), (0.10, 0.03), (0.10, -0.05), (0.01, -0.05),
                (0.01, -0.03), (-0.01, -0.03), (-0.01, -0.05), (-0.10, -0.05)]
    parts.append(prism_x("win_sill", -1.02, 1.02, sill_sec))
    frame = join_parts([finish(p, mc, coll, bevel_width=0.0008) for p in parts],
                       stem + "_frame", coll)

    panes = []
    for x0, x1 in ((-w / 2 + fw, -0.035), (0.035, w / 2 - fw)):
        rot = ("X", 15.0, (0.0, h - fw, 0.0)) if open_variant else None
        g = box_local_obj("glass_pane", x0, x1, fw, h - fw, -0.006, 0.006, rot=rot)
        panes.append(finish(g, mg, coll, bevel_width=0.0008))
    # Blender 数据块名全局唯一：内倒变体的玻璃另名 glass_open，避免被自动改成 glass.001
    glass = join_parts(panes, "glass" if not open_variant else "glass_open", coll)

    g0 = normalize_pivot([frame, glass], stem)
    return frame, glass, g0


def lintel_segments():
    """门头压梁分段（与 CampusSpike.BuildFacadeTrim 同算法、同断点表）。"""
    cx, size_x = -14.0, 24.0
    lx0, lx1 = cx - size_x * 0.31, cx + size_x * 0.31
    cuts = [(-22.95, -21.05), (-20.35, -18.45)]
    cuts = [(max(a, lx0), min(b, lx1)) for (a, b) in cuts]
    cuts = sorted((a, b) for (a, b) in cuts if b > a)
    segs, cursor, seg = [], lx0, 0
    for (a, b) in cuts:
        if a - cursor > 1.20:
            segs.append((cursor, a))
            seg += 1
        cursor = max(cursor, b)
    if lx1 - cursor > 1.20:
        segs.append((cursor, lx1))
    return segs


def build_window_backdrop(coll, md):
    """WO-05 窗内腔暗背板：1.80×1.48，位于玻璃后 8cm。

    原点故意保持 (0,0,0)（与窗模块同一局部坐标系），不调用 normalize_pivot：
    这样引擎可以直接复用窗模块的 Transform3D 落位，不需要第二个锚点常量。
    """
    set_pivot(0.0, 0.0, 0.0)
    obj = box_local_obj("win_backdrop", -0.90, 0.90, 0.08, 1.56, -0.095, -0.075)
    obj = finish(obj, md, coll, bevel_width=0.0015)
    print("WO05_BACKDROP", obj.name, len(obj.data.polygons))
    return obj


def build_window_surround(coll, mc):
    """WO-05 外挑石质窗套：在洞口外圈压一圈 8cm 宽、4cm 出挑的边框。

    原点保持 (0,0,0)，与窗模块同一局部坐标系；引擎直接用窗模块的 Transform3D 落位。
    """
    set_pivot(0.0, 0.0, 0.0)
    parts = [
        box_local_obj("win_surround_top", -1.10, 1.10, 1.60, 1.70, 0.10, 0.19),
        box_local_obj("win_surround_left", -1.10, -0.95, -0.08, 1.70, 0.10, 0.19),
        box_local_obj("win_surround_right", 0.95, 1.10, -0.08, 1.70, 0.10, 0.19),
        box_local_obj("win_surround_sill", -1.10, 1.10, -0.10, 0.03, 0.10, 0.22),
    ]
    obj = join_parts([finish(p, mc, coll, bevel_width=0.004) for p in parts],
                     "teach_window_surround", coll)
    print("WO05_SURROUND", obj.name, len(obj.data.polygons))
    return obj


def build_trim_lintel(coll, mc):
    """门头压梁：按窗洞分段（ClassroomLintelSkipLocalX 断点），当前数据得 1 段。
    pivot = 包围盒底面中心。"""
    segs = lintel_segments()
    objs = []
    for i, (x0, x1) in enumerate(segs):
        name = "PorchLintel_Teach" if i == 0 else f"PorchLintel_Teach_{i}"
        objs.append(box_obj(name, x0, x1, LINTEL_Y - LINTEL_H / 2, LINTEL_Y + LINTEL_H / 2,
                            LINTEL_Z - LINTEL_D / 2, LINTEL_Z + LINTEL_D / 2))
    set_pivot(0.0, 0.0, 0.0)
    parts = [finish(o, mc, coll, bevel_width=0.005) for o in objs]
    ob = join_parts(parts, "teach_trim_lintel", coll)
    normalize_pivot([ob], "teach_trim_lintel")
    print(f"S11_SEGMENTS {len(segs)} " + " ".join(f"{a:.3f},{b:.3f}" for a, b in segs))
    return ob


def build_trim_belt(coll, mc):
    """腰线/檐口线脚：四道通长 band，断面 45° 切角 + 2 cm 滴水槽。"""
    objs = []
    for y in BELT_Y:
        zc = BELT_Z
        sec = [(zc - 0.07, y + 0.08), (zc + 0.07, y + 0.08), (zc + 0.07, y - 0.03),
               (zc + 0.02, y - 0.08), (zc + 0.01, y - 0.08), (zc + 0.01, y - 0.06),
               (zc - 0.01, y - 0.06), (zc - 0.01, y - 0.08), (zc - 0.07, y - 0.08)]
        objs.append(prism_x(f"belt_{y:.2f}", -14.0 - BELT_LEN / 2, -14.0 + BELT_LEN / 2, sec))
    set_pivot(0.0, 0.0, 0.0)
    parts = [finish(o, mc, coll, bevel_width=0.005) for o in objs]
    ob = join_parts(parts, "teach_trim_belt", coll)
    normalize_pivot([ob], "teach_trim_belt")
    return ob


def build_pilaster(coll, mc):
    """壁柱（三段式：柱础/柱身/柱头），局部坐标原点在柱底中心、z=0 为柱身中心面。
    S11b：总宽收到 0.30 内（柱身 0.24 / 柱础柱头 0.30），避免原位切到窗框。"""
    set_pivot(0.0, 0.0, 0.0)
    parts = [
        box_obj("pil_base", -0.15, 0.15, 0.0, 0.50, -0.15, 0.15),
        box_obj("pil_shaft", -0.12, 0.12, 0.50, 15.00, -0.11, 0.11),
        box_obj("pil_cap", -0.15, 0.15, 15.00, 15.70, -0.15, 0.15),
    ]
    set_pivot(0.0, 0.0, 0.0)
    ob = join_parts([finish(p, mc, coll, bevel_width=0.006) for p in parts],
                    "teach_pilaster", coll)
    normalize_pivot([ob], "teach_pilaster")
    return ob


def build_clock(coll, mc, mm):
    """立面大钟：背坂/底板/边框/钟面（concrete）+ 指针（metal，单独 collection 便于可动）。
    pivot = 包围盒底面中心。"""
    parts = [
        box_obj("clock_panel", -15.95, -12.05, 11.80, 15.50, -54.04, -53.88),
        box_obj("clock_plate", -15.55, -12.45, 12.175, 15.125, -53.91, -53.81),
    ]
    # 边框（环形）与背坂/底板同材质；钟面单独一个 mesh，便于 Godot 侧换浅色共享材质
    parts.append(disc_obj("clock_bezel", 1.075, 0.06, -14.0, 13.65, -53.80, verts=24))
    body = join_parts([finish(p, mc, coll, bevel_width=0.004) for p in parts],
                      "clock_body", coll)
    dial = finish(disc_obj("clock_dial", 0.95, 0.03, -14.0, 13.65, -53.735, verts=24),
                  mc, coll, bevel_width=0.004)

    hands = bpy.data.collections.new("teach_clock_hands")
    coll.children.link(hands)
    hour = box_local_obj("Vis_ClockHour", -14.04, -13.96, 13.52, 14.12, -53.695, -53.665,
                         rot=("Z", -28.0, (-14.0, 13.82, -53.68)))
    minute = box_local_obj("Vis_ClockMinute", -13.95, -13.89, 13.29, 14.15, -53.695, -53.665,
                           rot=("Z", 62.0, (-13.92, 13.72, -53.68)))
    for ob in (hour, minute):
        finish(ob, mm, hands, bevel_width=0.002)

    set_pivot(0.0, 0.0, 0.0)
    all_objs = [body, dial, hour, minute]
    # 先记录各对象当前网格，再统一平移（含子 collection 的指针）
    normalize_pivot(all_objs, "teach_clock")
    return body


def build_ac_unit(coll, mc):
    """空调外机 + 支架 + 冷凝水管；局部原点 = 机身中心，+z 朝室外。
    pivot = 包围盒底面中心 (0, -0.66, 0)。"""
    set_pivot(0.0, 0.0, 0.0)
    parts = [
        box_obj("ac_body", -0.425, 0.425, -0.30, 0.30, -0.11, 0.11),
        box_obj("ac_arm_l", -0.35, -0.25, -0.36, -0.31, -0.15, 0.15),
        box_obj("ac_arm_r", 0.25, 0.35, -0.36, -0.31, -0.15, 0.15),
        cyl_obj("ac_drain", 0.01, 0.36, 0.30, -0.48, -0.04, verts=10),
    ]
    set_pivot(0.0, 0.0, 0.0)
    ob = join_parts([finish(p, mc, coll, bevel_width=0.004) for p in parts],
                    "teach_ac_unit", coll)
    normalize_pivot([ob], "teach_ac_unit")
    return ob


def build_roof_equip(coll, mp):
    """屋顶天线（立杆 + 三横杆），局部坐标 = 教学楼局部；pivot 由 normalize 自动取。"""
    set_pivot(0.0, 0.0, 0.0)
    parts = [
        cyl_obj("RoofAntenna_Teach_Mast", 0.03, 2.2, ROOF_ANT_X, ROOF_ANT_Y + 1.1,
                ROOF_ANT_Z, verts=12),
        box_obj("RoofAntenna_Teach_Bar", ROOF_ANT_X - 0.4, ROOF_ANT_X + 0.4,
                ROOF_ANT_Y + 1.925, ROOF_ANT_Y + 1.975, ROOF_ANT_Z - 0.025, ROOF_ANT_Z + 0.025),
        box_obj("RoofAntenna_Teach_Bar2", ROOF_ANT_X - 0.3, ROOF_ANT_X + 0.3,
                ROOF_ANT_Y + 1.525, ROOF_ANT_Y + 1.575, ROOF_ANT_Z - 0.025, ROOF_ANT_Z + 0.025),
        box_obj("RoofAntenna_Teach_Bar3", ROOF_ANT_X - 0.2, ROOF_ANT_X + 0.2,
                ROOF_ANT_Y + 1.125, ROOF_ANT_Y + 1.175, ROOF_ANT_Z - 0.025, ROOF_ANT_Z + 0.025),
    ]
    set_pivot(0.0, 0.0, 0.0)
    ob = join_parts([finish(p, mp, coll, bevel_width=0.002) for p in parts],
                    "teach_roof_equip", coll)
    normalize_pivot([ob], "teach_roof_equip")
    return ob


def main() -> int:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--textures", required=True)
    ap.add_argument("--openings-out", default="")
    args = ap.parse_args(argv)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = "METRIC"
    sc.unit_settings.scale_length = 1.0

    make_materials(args.textures)
    mw, mc = MATS["teach_wall"], MATS["teach_concrete"]
    mp, mm = MATS["teach_plinth"], MATS["teach_metal"]

    build_south(new_collection("teach_shell_south"), mw, mc)
    build_side("east", (X1 - WALL, X1), +1, mw, mc)
    build_side("west", (X0, X0 + WALL), -1, mw, mc)
    build_north(new_collection("teach_shell_north"), mw)
    build_slab_edges(new_collection("teach_slab_edges"), mc, mm)
    build_canopy(new_collection("teach_canopy"), mc, mp)
    build_partition(new_collection("teach_partition"), mw, mc)
    build_stairs(new_collection("teach_stairs"), mc, mm)
    build_hall_ceiling(new_collection("teach_hall_ceiling"), mc, mm)

    # ── S11 立面窗模块 + 装饰件 ──
    mg = MATS["teach_glass"]
    build_window_module(new_collection("teach_window_module"), mc, mg, open_variant=False)
    build_window_module(new_collection("teach_window_module_open"), mc, mg, open_variant=True)
    build_window_backdrop(new_collection("teach_window_backdrop"), MATS["teach_dark"])
    build_window_surround(new_collection("teach_window_surround"), MATS["teach_surround"])
    build_trim_lintel(new_collection("teach_trim_lintel"), mc)
    build_trim_belt(new_collection("teach_trim_belt"), mc)
    build_pilaster(new_collection("teach_pilaster"), mc)
    build_clock(new_collection("teach_clock"), mc, mm)
    build_ac_unit(new_collection("teach_ac_unit"), mc)
    build_roof_equip(new_collection("teach_roof_equip"), mp)

    out = os.path.abspath(args.out)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"BLEND {out}")

    if args.openings_out:
        path = os.path.abspath(args.openings_out)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8") as fh:
            json.dump({"units": "m", "frame": "teaching-building local (pre 1.25x)",
                       "openings": OPENINGS}, fh, ensure_ascii=False, indent=2)
        print(f"OPENINGS {path} n={len(OPENINGS)}")
    print(f"DONE collections={len(bpy.data.collections)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
