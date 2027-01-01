"""S12 图书馆资产段 kit：生成 art/src/lib/lib.blend（只出资产，不接场景）。

用法（无头）：

    blender -b --factory-startup -P art/tools/build_lib.py -- \
        --out art/src/lib/lib.blend --textures assets/art/textures/lib

S12a 七件（尺寸口径见 reports/archive/blender-migration/S12a-report.md；坐标：Blender +Y = Godot -Z
资产正面，pivot 底面中心，Metric / Scale 1.0）：
- lib_shelf_double  双面书架 1.20 × 0.62 × 2.20（6 层 × 两面，含立板/层板/顶板/踢脚 + 低模书脊条）
- lib_shelf_wall    靠墙书架 1.00 × 0.30 × 2.00（5 层，含书脊条）
- lib_counter       借阅台 1.84 × 0.63 × 1.10（台面/前板/背抽/踏脚）
- lib_table_read    阅览桌 1.40 × 0.80 × 0.75
- lib_window        高窗模块 2.24 × 0.20 × 2.40（外框/竖挺/窗台 + 独立玻璃）
- lib_door          双开门 3.64 × 0.475 × 4.02（背板/门框三边/双扇/把手；S12b 起 pivot 改 -X 铰链边）
- lib_lamp_pendant  吊灯 0.55 × 0.55 × 1.305（吊杆/灯罩/匀光板）

S12b 追加六件家具：
- lib_chair_read    阅览椅 0.52 × 0.425 × 1.07（四腿/座面/靠背/扶手 + 布面垫）
- lib_shelf_single  单面书架 1.00 × 0.34 × 2.00（5 层，独立背板）
- lib_shelf_corner  转角书架 0.80 × 1.14 × 1.80（L 形两翼各 0.80，5 层）
- lib_door_frame    门套 3.64 × 0.26 × 4.02（与 lib_door 门框同尺寸，无碰撞）
- lib_window_frame  窗套 2.24 × 0.20 × 2.40（外框/竖挺/窗台，不含玻璃）
- lib_lamp_desk     阅览台灯 0.22 × 0.22 × 0.49（底座/灯杆/开口灯罩/匀光板）

S12b 外壳六件（轴线：Blender x=图书馆东西向、y=南北向、z=高度；墙厚 0.2，
主体 y∈[0.3,9.3]，与原代码 Main/Plinth/Roof 逐值对齐，洞口含门洞/窗洞）：
- lib_shell_east/west  东/西山墙（长 14 沿 y）：东面含门洞 3.0×3.7 + 4 窗洞 2.2×2.4，西面 4 窗洞
- lib_shell_north/south 北/南墙（长 10.6 沿 x，无洞）
- lib_shell_slab      基座 + 两层室内楼板 + 屋面板 + 女儿墙/压顶 + 落水管
- lib_shell_canopy    门廊雨篷顶板 + 双圆柱

旧代码对照（src/CampusSpike.cs BuildLibrary，Cx=-40、Cz=-60）：
- 门：Doorway 背板 3.0×3.7、门框三边/双扇 1.36×3.5/把手（局部宽沿世界 z、深沿世界 x）；
- 窗：LibWin_* 0.15×2.4×2.2 深色玻璃各 4 片，y=5.4，z=-64.9/-61.64/-58.38/-55.12；
- 书架/台/桌/椅代码无对应盒体（源仓盒拼在 spike 未实现），按提示词新增，落位由集成会话给。
"""
from __future__ import annotations

import argparse
import math
import os
import random
import sys

import bpy
from mathutils import Vector

# ── atlas 分区（与 gen_lib_textures.py 保持一致）──────────────────────
ZONE = {
    "wood": (0.02, 0.52, 0.34, 0.98),
    "book": (0.36, 0.52, 0.68, 0.98),
    "steel": (0.70, 0.52, 0.98, 0.98),
    "shade": (0.02, 0.02, 0.40, 0.48),
    "concrete": (0.42, 0.02, 0.70, 0.48),
    "roofdark": (0.72, 0.02, 0.98, 0.48),
}
UV_MARGIN = 0.02

BEVEL = 0.008
SMOOTH_ANGLE_DEG = 35.0

MAT = None  # type: ignore[assignment]
GLASS_MAT = None  # type: ignore[assignment]
LAMP_SHADE_MAT = None  # type: ignore[assignment]
LAMP_GLOW_MAT = None  # type: ignore[assignment]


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


def map_zone(u: float, v: float, zone: str) -> tuple[float, float]:
    u0, v0, u1, v1 = ZONE[zone]
    m = UV_MARGIN
    return (
        u0 + m + max(0.0, min(1.0, u)) * (u1 - u0 - 2.0 * m),
        v0 + m + max(0.0, min(1.0, v)) * (v1 - v0 - 2.0 * m),
    )


def assign_box_uv(obj, zone: str):
    """U 对齐每个面的长边、V 对齐短边（木纹顺长边），映射进 atlas 分区。"""
    mesh = obj.data
    uv = ensure_uv(mesh)
    xs = [v.co.x for v in mesh.vertices]
    ys = [v.co.y for v in mesh.vertices]
    zs = [v.co.z for v in mesh.vertices]
    mn = Vector((min(xs), min(ys), min(zs)))
    mx = Vector((max(xs), max(ys), max(zs)))
    span = mx - mn
    ext = [span.x, span.y, span.z]

    for poly in mesh.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        a, b = [i for i in range(3) if i != axis]
        uax, vax = (a, b) if ext[a] >= ext[b] else (b, a)
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            u = (co[uax] - mn[uax]) / (ext[uax] or 1.0)
            v = (co[vax] - mn[vax]) / (ext[vax] or 1.0)
            uv.data[li].uv = map_zone(u, v, zone)


def assign_book_uv(obj, u: float):
    """书脊条：整条取一个随机 U（每条一种书脊色），V 沿高度。"""
    mesh = obj.data
    uv = ensure_uv(mesh)
    zs = [v.co.z for v in mesh.vertices]
    mn_z, mx_z = min(zs), max(zs)
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            v = (co.z - mn_z) / (mx_z - mn_z or 1.0)
            uv.data[li].uv = map_zone(u, v, "book")


def assign_cyl_uv(obj, radius: float, depth: float, zone: str):
    mesh = obj.data
    uv = ensure_uv(mesh)
    for poly in mesh.polygons:
        if abs(poly.normal.z) > 0.5:
            for li in poly.loop_indices:
                co = mesh.vertices[mesh.loops[li].vertex_index].co
                u = co.x / (2.0 * radius) + 0.5
                v = co.y / (2.0 * radius) + 0.5
                uv.data[li].uv = map_zone(u, v, zone)
        else:
            for li in poly.loop_indices:
                co = mesh.vertices[mesh.loops[li].vertex_index].co
                u = math.atan2(co.y, co.x) / (2.0 * math.pi) + 0.5
                v = (co.z + depth / 2.0) / depth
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


def add_box(name, size, loc, zone, coll, bevel=BEVEL, segments=2, mat=None):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if zone is None:
        ensure_uv(obj.data)
    else:
        assign_box_uv(obj, zone)
    bw = min(bevel, min(size) * 0.3)
    apply_bevel(obj, bw, segments)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(mat or MAT)
    return obj


def add_cyl(name, radius, depth, loc, zone, coll, verts=16, bevel=0.002, mat=None,
            axis="Z"):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    assign_cyl_uv(obj, radius, depth, zone)
    apply_bevel(obj, bevel, 1)
    if axis == "Y":
        obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(mat or MAT)
    return obj


def add_cone_shell(name, r_bottom, r_top, depth, loc, zone, coll, verts=16,
                   bevel=0.001, mat=None):
    """开口截锥壳（无盖），灯罩内壁靠双面材质可见。"""
    bpy.ops.mesh.primitive_cone_add(
        vertices=verts, radius1=r_bottom, radius2=r_top, depth=depth,
        end_fill_type="NOTHING", location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    mesh = obj.data
    uv = ensure_uv(mesh)
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            u = math.atan2(co.y, co.x) / (2.0 * math.pi) + 0.5
            v = (co.z + depth / 2.0) / depth
            uv.data[li].uv = map_zone(u, v, zone)
    apply_bevel(obj, bevel, 1)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(mat or MAT)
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


def center_group_xy(objs):
    xs = [v.co.x for o in objs for v in o.data.vertices]
    ys = [v.co.y for o in objs for v in o.data.vertices]
    dx = -(min(xs) + max(xs)) / 2.0
    dy = -(min(ys) + max(ys)) / 2.0
    for o in objs:
        for v in o.data.vertices:
            v.co.x += dx
            v.co.y += dy
    return dx, dy


def mesh_bbox(objs):
    pts = [v.co for o in objs for v in o.data.vertices]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def normalize_item(objs, hinge_left=False):
    """平移非碰撞 mesh：底面 z=0、水平居中（pivot 底面中心）；
    hinge_left=True 时改为 -X 铰链边（min x=0，与 cls_door_leaf 口径一致）。
    返回原点在未平移局部坐标中的落点 (px, py, pz)。"""
    meshes = [o for o in objs if not o.name.startswith("COL_")]
    mn, mx = mesh_bbox(meshes)
    if hinge_left:
        dx, dy, dz = -mn.x, -(mn.y + mx.y) / 2.0, -mn.z
        piv = (mn.x, (mn.y + mx.y) / 2.0, mn.z)
    else:
        dx, dy, dz = -(mn.x + mx.x) / 2.0, -(mn.y + mx.y) / 2.0, -mn.z
        piv = ((mn.x + mx.x) / 2.0, (mn.y + mx.y) / 2.0, mn.z)
    for o in meshes:
        for v in o.data.vertices:
            v.co.x += dx
            v.co.y += dy
            v.co.z += dz
    return piv


def sync_collider(coll, objs):
    """碰撞盒取视觉 mesh 的实际包围盒（局部坐标、底面中心为原点）。"""
    meshes = [o for o in objs if not o.name.startswith("COL_")]
    mn, mx = mesh_bbox(meshes)
    col = next(o for o in coll.objects if o.name.startswith("COL_"))
    # add_col 已把旧尺寸烘进 mesh，这里按旧尺寸等比缩放到实测包围盒。
    cur = col.dimensions
    col.scale = ((mx.x - mn.x) / cur.x, (mx.y - mn.y) / cur.y, (mx.z - mn.z) / cur.z)
    bpy.ops.object.select_all(action="DESELECT")
    col.select_set(True)
    bpy.context.view_layer.objects.active = col
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    col.location = (mn + mx) / 2.0
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)


def add_col(name, size, loc, coll):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.location = loc
    move_to_collection(obj, coll)
    return obj


# ── 书脊条 ───────────────────────────────────────────────────────────
BOOK_THICKNESS = (0.030, 0.045, 0.060)  # 3 种厚度变体


def add_book_strips(coll, levels, side, inner_x, front_y, rng, max_h=0.27):
    """两侧低模书脊条：每条一个随机 U（一种书脊色），不做逐本。

    side=+1 书脊朝 +Y，side=-1 朝 -Y；levels 为各层层板顶面 z。
    """
    count_total = 0
    for li, z0 in enumerate(levels):
        cursor = -inner_x / 2.0
        end = inner_x / 2.0
        idx = 0
        while cursor < end - 0.06 and idx < 9:
            t = rng.choice(BOOK_THICKNESS)
            w = rng.uniform(0.10, 0.20)
            if cursor + w > end - 0.01:
                break
            h = rng.uniform(0.18, max_h)
            d = rng.uniform(0.15, 0.21)
            cx = cursor + w / 2.0
            cy = side * (front_y - d / 2.0)
            cz = z0 + h / 2.0
            obj = add_box(f"book_{side:+d}_{li}_{idx}", (w, d, h), (cx, cy, cz),
                          "book", coll, bevel=0.0, segments=1)
            assign_book_uv(obj, rng.uniform(0.03, 0.97))
            cursor += w + rng.uniform(0.004, 0.018)
            idx += 1
            count_total += 1
    return count_total


# ── 各件构造 ─────────────────────────────────────────────────────────
def build_shelf_double(coll):
    """双面书架 1.20 × 0.62 × 2.20，6 层 × 两面。中板贯通当两面背板。"""
    W, D, H, t = 1.20, 0.62, 2.20, 0.03
    parts = [
        add_box("shelf_end_l", (t, D, H), (-(W / 2 - t / 2), 0.0, H / 2), "wood", coll,
                bevel=0.006, segments=1),
        add_box("shelf_end_r", (t, D, H), ((W / 2 - t / 2), 0.0, H / 2), "wood", coll,
                bevel=0.006, segments=1),
        add_box("shelf_spine", (W - 2 * t, 0.05, H), (0.0, 0.0, H / 2), "wood", coll,
                bevel=0.004, segments=1),
        add_box("shelf_top", (W, D, t), (0.0, 0.0, H - t / 2), "wood", coll, bevel=0.006,
                segments=1),
        add_box("shelf_base", (W, D, t), (0.0, 0.0, 0.085), "wood", coll, bevel=0.006,
                segments=1),
    ]
    floors = [0.10, 0.44, 0.80, 1.16, 1.52, 1.88]
    for f in floors:
        for s in (+1, -1):
            parts.append(add_box(f"shelf_board_{f:.2f}_{s:+d}", (W - 2 * t, 0.27, t),
                                 (0.0, s * 0.16, f - t / 2), "wood", coll, bevel=0.003,
                                 segments=1))
    obj = join_parts(parts, coll.name)

    rng = random.Random(20261129)
    n = add_book_strips(coll, floors, +1, W - 2 * t, 0.29, rng, max_h=0.27)
    n += add_book_strips(coll, floors, -1, W - 2 * t, 0.29, rng, max_h=0.27)
    books = [o for o in coll.objects if o.name.startswith("book_")]
    shelf = join_parts([obj] + books, coll.name)
    add_col("COL_body", (W, D, H), (0.0, 0.0, H / 2), coll)
    print(f"  book strips={n}")
    return shelf


def build_shelf_wall(coll):
    """靠墙书架 1.00 × 0.30 × 2.00，5 层，背面贴墙（-Y）。"""
    W, D, H, t = 1.00, 0.30, 2.00, 0.03
    parts = [
        add_box("wshelf_back", (W, t, H), (0.0, -(D / 2 - t / 2), H / 2), "wood", coll,
                bevel=0.004, segments=1),
        add_box("wshelf_end_l", (t, D, H), (-(W / 2 - t / 2), 0.0, H / 2), "wood", coll,
                bevel=0.006, segments=1),
        add_box("wshelf_end_r", (t, D, H), ((W / 2 - t / 2), 0.0, H / 2), "wood", coll,
                bevel=0.006, segments=1),
        add_box("wshelf_top", (W, D, t), (0.0, 0.0, H - t / 2), "wood", coll, bevel=0.006,
                segments=1),
        add_box("wshelf_base", (W, D, t), (0.0, 0.0, 0.085), "wood", coll, bevel=0.006,
                segments=1),
    ]
    floors = [0.10, 0.50, 0.90, 1.30, 1.70]
    for f in floors:
        parts.append(add_box(f"wshelf_board_{f:.2f}", (W - 2 * t, 0.27, t),
                             (0.0, 0.015, f - t / 2), "wood", coll, bevel=0.003,
                             segments=1))
    obj = join_parts(parts, coll.name)

    rng = random.Random(20261130)
    n = add_book_strips(coll, floors, +1, W - 2 * t, 0.145, rng, max_h=0.26)
    books = [o for o in coll.objects if o.name.startswith("book_")]
    shelf = join_parts([obj] + books, coll.name)
    add_col("COL_body", (W, D, H), (0.0, 0.0, H / 2), coll)
    print(f"  book strips={n}")
    return shelf


def build_counter(coll):
    """借阅台 1.84 × 0.63 × 1.10：台面/前板/侧板/背抽三层/踏脚。"""
    W, D, H = 1.80, 0.60, 1.10
    parts = [
        add_box("counter_top", (W + 0.04, D + 0.03, 0.04), (0.0, 0.0, H - 0.02), "wood",
                coll, bevel=0.006),
        add_box("counter_front", (W, 0.03, 0.96), (0.0, D / 2 - 0.015, 0.58), "wood",
                coll, bevel=0.006),
        add_box("counter_back", (W, 0.03, 0.96), (0.0, -(D / 2 - 0.015), 0.58), "wood",
                coll, bevel=0.006),
        add_box("counter_side_l", (0.03, D - 0.06, 0.96), (-(W / 2 - 0.015), 0.0, 0.58),
                "wood", coll, bevel=0.006),
        add_box("counter_side_r", (0.03, D - 0.06, 0.96), ((W / 2 - 0.015), 0.0, 0.58),
                "wood", coll, bevel=0.006),
        add_box("counter_kick", (W - 0.06, D - 0.06, 0.10), (0.0, 0.0, 0.05), "wood",
                coll, bevel=0.004),
    ]
    # 背侧三层抽屉（馆员侧 -Y）+ 钢拉手
    for i, z in enumerate((0.30, 0.60, 0.90)):
        parts.append(add_box(f"counter_drawer_{i}", (W - 0.10, 0.02, 0.26),
                             (0.0, -(D / 2 + 0.005), z), "wood", coll, bevel=0.004,
                             segments=1))
        parts.append(add_box(f"counter_pull_{i}", (0.14, 0.015, 0.02),
                             (0.0, -(D / 2 + 0.018), z), "steel", coll, bevel=0.002,
                             segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (W + 0.04, D + 0.03, H), (0.0, 0.0, H / 2), coll)
    return obj


def build_table_read(coll):
    """阅览桌 1.40 × 0.80 × 0.75：台面 + 四腿 + 围裙 + 侧拉档。"""
    W, D, H = 1.40, 0.80, 0.75
    parts = [
        add_box("table_top", (W, D, 0.04), (0.0, 0.0, H - 0.02), "wood", coll, bevel=0.006),
        add_box("table_apron_f", (W - 0.16, 0.04, 0.10), (0.0, D / 2 - 0.08, H - 0.09),
                "wood", coll, bevel=0.004),
        add_box("table_apron_b", (W - 0.16, 0.04, 0.10), (0.0, -(D / 2 - 0.08), H - 0.09),
                "wood", coll, bevel=0.004),
        add_box("table_apron_l", (0.04, D - 0.16, 0.10), (-(W / 2 - 0.08), 0.0, H - 0.09),
                "wood", coll, bevel=0.004),
        add_box("table_apron_r", (0.04, D - 0.16, 0.10), ((W / 2 - 0.08), 0.0, H - 0.09),
                "wood", coll, bevel=0.004),
        add_box("table_modesty", (W - 0.20, 0.03, 0.26), (0.0, -(D / 2 - 0.10), 0.48),
                "wood", coll, bevel=0.004),
    ]
    for sx in (+1, -1):
        for sy in (+1, -1):
            parts.append(add_box(f"table_leg_{sx:+d}_{sy:+d}", (0.06, 0.06, H - 0.04),
                                 (sx * (W / 2 - 0.09), sy * (D / 2 - 0.09), (H - 0.04) / 2),
                                 "wood", coll, bevel=0.003, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (W, D, H), (0.0, 0.0, H / 2), coll)
    return obj


def build_window(coll):
    """高窗模块 2.24 × 0.20 × 2.40：外框 + 中竖挺 + 窗台 + 独立玻璃。

    正面 +Y（室外侧），玻璃独立 mesh `glass`（材质 lib_glass）。
    """
    W, H = 2.20, 2.40
    frame_d, bar = 0.15, 0.07
    parts = [
        add_box("win_stile_l", (bar, frame_d, H), (-(W / 2 - bar / 2), 0.0, H / 2), "wood",
                coll, bevel=0.005),
        add_box("win_stile_r", (bar, frame_d, H), ((W / 2 - bar / 2), 0.0, H / 2), "wood",
                coll, bevel=0.005),
        add_box("win_rail_top", (W, frame_d, bar), (0.0, 0.0, H - bar / 2), "wood", coll,
                bevel=0.005),
        add_box("win_rail_bottom", (W, frame_d, bar), (0.0, 0.0, bar / 2), "wood", coll,
                bevel=0.005),
        add_box("win_mullion", (0.06, 0.12, H - 2 * bar), (0.0, 0.0, H / 2), "wood",
                coll, bevel=0.004, segments=1),
        add_box("win_sill", (W + 0.04, 0.20, 0.04), (0.0, 0.01, 0.02), "wood", coll,
                bevel=0.004),
    ]
    frame_obj = join_parts(parts, coll.name + "_frame")

    glass_w = (W - 2 * bar - 0.06) / 2.0
    glass_h = H - 2 * bar
    glass_parts = []
    for i, cx in enumerate((-(glass_w / 2 + 0.03), (glass_w / 2 + 0.03))):
        glass_parts.append(add_box(f"glass_pane_{i}", (glass_w, 0.006, glass_h),
                                   (cx, 0.0, H / 2), None, coll, bevel=0.0,
                                   segments=1, mat=GLASS_MAT))
    glass_obj = join_parts(glass_parts, "glass")

    center_group_xy([frame_obj, glass_obj])
    add_col("COL_body", (W + 0.04, 0.20, H), (0.0, 0.0, H / 2), coll)
    return [frame_obj, glass_obj]


def build_door(coll):
    """双开门模块 3.64 × 0.475 × 4.02：背板/门框三边/双扇/把手。

    尺寸取自 BuildLibrary：门洞 3.0×3.7、门框三边外缘 3.64×3.9、双扇各 1.36×3.5、
    中缝 0.08、把手 0.05×0.28×0.05。代码门框底埋进基座 0.1（y 0.2 起、楼内地面 0.3），
    资产从地面起建（底 0），门框可见段 0..3.8， module 高 4.02。
    正面 +Y（世界 +x 门向），深度沿 Y 居中。
    """
    W = 3.64
    parts = [
        # 黑色背板（读"门里有洞"），局部门洞 3.0 宽
        add_box("door_backdrop", (3.00, 0.40, 3.70), (0.0, -0.0375, 1.85), "wood", coll,
                bevel=0.004),
        # 门框三边（左右立梃 + 上楣）
        add_box("door_jamb_l", (0.24, 0.26, 3.80), (-1.70, 0.0525, 1.90), "wood", coll,
                bevel=0.006),
        add_box("door_jamb_r", (0.24, 0.26, 3.80), (1.70, 0.0525, 1.90), "wood", coll,
                bevel=0.006),
        add_box("door_header", (W, 0.26, 0.24), (0.0, 0.0525, 3.90), "wood", coll,
                bevel=0.006),
        # 双开门扇（中缝 0.08）
        add_box("door_leaf_l", (1.36, 0.08, 3.50), (-0.72, 0.1425, 1.75), "wood", coll,
                bevel=0.006),
        add_box("door_leaf_r", (1.36, 0.08, 3.50), (0.72, 0.1425, 1.75), "wood", coll,
                bevel=0.006),
        # 把手（竖条）+ 座
        add_box("door_handle_l", (0.05, 0.05, 0.28), (-0.18, 0.2125, 1.70), "steel",
                coll, bevel=0.003, segments=1),
        add_box("door_handle_r", (0.05, 0.05, 0.28), (0.18, 0.2125, 1.70), "steel",
                coll, bevel=0.003, segments=1),
    ]
    # 门扇双嵌板（前后各一点凸台，近景可读）
    for s, cx in ((-1, -0.72), (1, 0.72)):
        for pi, pz in enumerate((1.05, 2.55)):
            parts.append(add_box(f"door_panel_{s:+d}_{pi}", (0.92, 0.012, 0.80),
                                 (cx, 0.1895, pz), "wood", coll, bevel=0.001, segments=1))
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (W, 0.475, 4.02), (0.0, 0.0, 2.01), coll)
    return obj


def build_lamp_pendant(coll):
    """吊灯 0.55 × 0.55 × 1.305：吊杆 + 灯罩壳 + 匀光板（自发光）。

    与教室 cls_lamp_pendant 同形制；灯罩双面（lib_lamp_shade），匀光板 lib_lamp_glow。
    pivot 底面中心（匀光板下沿）。
    """
    parts = [
        add_cyl("lib_lamp_rod", 0.01, 1.20, (0.0, 0.0, 0.60), "shade", coll, verts=12,
                bevel=0.001, mat=LAMP_SHADE_MAT),
        add_cone_shell("lib_lamp_shade", 0.275, 0.22, 0.16, (0.0, 0.0, 0.0), "shade",
                       coll, verts=16, bevel=0.001, mat=LAMP_SHADE_MAT),
        add_cyl("lib_lamp_collar", 0.06, 0.02, (0.0, 0.0, 0.09), "shade", coll, verts=12,
                bevel=0.001, mat=LAMP_SHADE_MAT),
    ]
    for obj in parts:
        obj.location.z += 0.105
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    shade_obj = join_parts(parts, "lib_lamp_shade")

    diffuser = add_cyl("lib_lamp_diffuser", 0.23, 0.03, (0.0, 0.0, 0.015), "shade", coll,
                       verts=24, bevel=0.0015, mat=LAMP_GLOW_MAT)
    bpy.ops.object.select_all(action="DESELECT")
    diffuser.select_set(True)
    bpy.context.view_layer.objects.active = diffuser
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)

    add_col("COL_body", (0.55, 0.55, 1.305), (0.0, 0.0, 0.6525), coll)
    return [shade_obj, diffuser]


# ── S12b 追加：家具六件 ───────────────────────────────────────────────
def build_chair_read(coll):
    """阅览椅 0.52 × 0.425 × 1.07：四腿 + 座面/靠背 + 扶手 + 布面坐垫/靠垫。

    木件走 atlas wood 区，坐垫/靠垫走 shade 区（同一 lib_kit 材质，1 槽）。
    """
    parts = [
        add_box("chair_seat", (0.50, 0.44, 0.05), (0.0, 0.0, 0.445), "wood", coll,
                bevel=0.006),
        add_box("chair_back_panel", (0.44, 0.04, 0.42), (0.0, -0.185, 0.82), "wood",
                coll, bevel=0.005),
    ]
    for sx in (+1, -1):
        parts.append(add_box(f"chair_leg_{sx:+d}_f", (0.05, 0.05, 0.42),
                             (sx * 0.21, 0.185, 0.21), "wood", coll, bevel=0.003,
                             segments=1))
        parts.append(add_box(f"chair_leg_{sx:+d}_b", (0.05, 0.05, 0.42),
                             (sx * 0.21, -0.185, 0.21), "wood", coll, bevel=0.003,
                             segments=1))
        parts.append(add_box(f"chair_post_{sx:+d}", (0.05, 0.05, 0.60),
                             (sx * 0.21, -0.185, 0.77), "wood", coll, bevel=0.003,
                             segments=1))
        parts.append(add_box(f"chair_arm_{sx:+d}", (0.05, 0.40, 0.04),
                             (sx * 0.235, 0.0, 0.66), "wood", coll, bevel=0.004,
                             segments=1))
        for sy in (+1, -1):
            parts.append(add_box(f"chair_arm_sup_{sx:+d}_{sy:+d}", (0.04, 0.04, 0.17),
                                 (sx * 0.235, sy * 0.16, 0.575), "wood", coll,
                                 bevel=0.002, segments=1))
    obj = join_parts(parts, coll.name)
    pads = [
        add_box("chair_pad_seat", (0.46, 0.40, 0.035), (0.0, 0.0, 0.4875), "shade",
                coll, bevel=0.006),
        add_box("chair_pad_back", (0.40, 0.03, 0.36), (0.0, -0.155, 0.82), "shade",
                coll, bevel=0.006),
    ]
    pad = join_parts(pads, coll.name + "_pads")
    add_col("COL_body", (0.52, 0.425, 1.07), (0.0, 0.0, 0.535), coll)
    return [obj, pad]


def build_shelf_single(coll):
    """单面书架 1.00 × 0.34 × 2.00，5 层，独立背板（可不贴墙独立摆放）。"""
    W, D, H, t = 1.00, 0.34, 2.00, 0.03
    parts = [
        add_box("sshelf_back", (W, t, H), (0.0, -(D / 2 - t / 2), H / 2), "wood", coll,
                bevel=0.004, segments=1),
        add_box("sshelf_end_l", (t, D, H), (-(W / 2 - t / 2), 0.0, H / 2), "wood",
                coll, bevel=0.006, segments=1),
        add_box("sshelf_end_r", (t, D, H), ((W / 2 - t / 2), 0.0, H / 2), "wood",
                coll, bevel=0.006, segments=1),
        add_box("sshelf_top", (W, D, t), (0.0, 0.0, H - t / 2), "wood", coll,
                bevel=0.006, segments=1),
        add_box("sshelf_base", (W, D, 0.10), (0.0, 0.0, 0.05), "wood", coll,
                bevel=0.006, segments=1),
    ]
    floors = [0.10, 0.50, 0.90, 1.30, 1.70]
    for f in floors:
        parts.append(add_box(f"sshelf_board_{f:.2f}", (W - 2 * t, D - 0.04, t),
                             (0.0, 0.02, f - t / 2), "wood", coll, bevel=0.003,
                             segments=1))
    obj = join_parts(parts, coll.name)

    rng = random.Random(20261201)
    n = add_book_strips(coll, floors, +1, W - 2 * t, D / 2 - 0.005, rng, max_h=0.26)
    books = [o for o in coll.objects if o.name.startswith("book_")]
    shelf = join_parts([obj] + books, coll.name)
    add_col("COL_body", (W, D, H), (0.0, 0.0, H / 2), coll)
    print(f"  book strips={n}")
    return shelf


def _corner_wing(coll, L, D, H, floors, rng, prefix):
    """转角书架单翼：长 L 沿 x、深 D 沿 y、背在 -Y、书脊朝 +Y。"""
    t = 0.03
    parts = [
        add_box(f"{prefix}_back", (L, t, H), (0.0, -(D / 2 - t / 2), H / 2), "wood",
                coll, bevel=0.004, segments=1),
        add_box(f"{prefix}_end_l", (t, D, H), (-(L / 2 - t / 2), 0.0, H / 2), "wood",
                coll, bevel=0.006, segments=1),
        add_box(f"{prefix}_end_r", (t, D, H), ((L / 2 - t / 2), 0.0, H / 2), "wood",
                coll, bevel=0.006, segments=1),
        add_box(f"{prefix}_top", (L, D, t), (0.0, 0.0, H - t / 2), "wood", coll,
                bevel=0.006, segments=1),
        add_box(f"{prefix}_base", (L, D, 0.10), (0.0, 0.0, 0.05), "wood", coll,
                bevel=0.006, segments=1),
    ]
    for f in floors:
        parts.append(add_box(f"{prefix}_board_{f:.2f}", (L - 2 * t, D - 0.04, t),
                             (0.0, 0.02, f - t / 2), "wood", coll, bevel=0.003,
                             segments=1))
    obj = join_parts(parts, prefix)
    n = add_book_strips(coll, floors, +1, L - 2 * t, D / 2 - 0.005, rng, max_h=0.24)
    books = [o for o in coll.objects if o.name.startswith("book_")]
    wing = join_parts([obj] + books, prefix)
    print(f"  book strips={n}")
    return wing


def build_shelf_corner(coll):
    """转角书架 0.80 × 1.14 × 1.80：L 形两翼各长 0.80、深 0.34，5 层。

    翼 A 沿 -X 伸、书脊朝 +Y；翼 B 由 A 绕 Z 轴 +90° 复制、沿 -Y 伸、书脊朝 -X；
    两翼背背板分别贴 y=0 与 x=0 墙面，围出 90° 内角。
    """
    L, D, H = 0.80, 0.34, 1.80
    # 顶层书脊条顶 1.50+0.24=1.74 < 顶板底 1.77，不穿顶
    floors = [0.10, 0.46, 0.82, 1.18, 1.50]
    rng = random.Random(20261202)
    wing_a = _corner_wing(coll, L, D, H, floors, rng, "cwing_a")
    # 先复制未平移的翼，再分别摆放：A 沿 -X 伸（书脊朝 +Y），B 绕 Z +90° 后沿 -Y 伸（书脊朝 -X）
    wing_b = wing_a.copy()
    wing_b.data = wing_a.data.copy()
    wing_b.name = "cwing_b"
    coll.objects.link(wing_b)

    for v in wing_a.data.vertices:
        v.co.x -= L / 2.0
        v.co.y += D / 2.0

    wing_b.rotation_euler = (0.0, 0.0, math.radians(90.0))
    bpy.ops.object.select_all(action="DESELECT")
    wing_b.select_set(True)
    bpy.context.view_layer.objects.active = wing_b
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    for v in wing_b.data.vertices:
        v.co.x -= D / 2.0
        v.co.y -= L / 2.0

    obj = join_parts([wing_a, wing_b], coll.name)
    add_col("COL_body", (L, L + D, H), (0.0, 0.0, H / 2), coll)
    return obj


def build_door_frame(coll):
    """门套 3.64 × 4.02 × 0.26：左右立梃 + 上楣（与 lib_door 门框三边同尺寸）。

    门洞保持通行：不设碰撞盒（同 cls_door_frame 口径）。
    """
    parts = [
        add_box("dframe_jamb_l", (0.24, 0.26, 3.80), (-1.70, 0.0, 1.90), "wood",
                coll, bevel=0.006),
        add_box("dframe_jamb_r", (0.24, 0.26, 3.80), (1.70, 0.0, 1.90), "wood",
                coll, bevel=0.006),
        add_box("dframe_header", (3.64, 0.26, 0.24), (0.0, 0.0, 3.90), "wood",
                coll, bevel=0.006),
    ]
    return join_parts(parts, coll.name)


def build_window_frame(coll):
    """窗套 2.24 × 2.40 × 0.20：外框 + 中竖挺 + 窗台（不含玻璃，玻璃归 lib_window）。"""
    W, H = 2.20, 2.40
    frame_d, bar = 0.15, 0.07
    parts = [
        add_box("wframe_stile_l", (bar, frame_d, H), (-(W / 2 - bar / 2), 0.0, H / 2),
                "wood", coll, bevel=0.005),
        add_box("wframe_stile_r", (bar, frame_d, H), ((W / 2 - bar / 2), 0.0, H / 2),
                "wood", coll, bevel=0.005),
        add_box("wframe_rail_top", (W, frame_d, bar), (0.0, 0.0, H - bar / 2),
                "wood", coll, bevel=0.005),
        add_box("wframe_rail_bottom", (W, frame_d, bar), (0.0, 0.0, bar / 2),
                "wood", coll, bevel=0.005),
        add_box("wframe_mullion", (0.06, 0.12, H - 2 * bar), (0.0, 0.0, H / 2),
                "wood", coll, bevel=0.004, segments=1),
        add_box("wframe_sill", (W + 0.04, 0.20, 0.04), (0.0, 0.01, 0.02), "wood",
                coll, bevel=0.004),
    ]
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (W + 0.04, 0.20, H), (0.0, 0.0, H / 2), coll)
    return obj


def build_lamp_desk(coll):
    """阅览台灯 0.22 × 0.49 × 0.22：底座 + 灯杆 + 开口灯罩 + 匀光板（自发光）。

    底座/灯杆/灯罩共用 lib_lamp_shade（双面），匀光板 lib_lamp_glow → 2 材质槽。
    """
    parts = [
        add_cyl("dlamp_base", 0.09, 0.025, (0.0, 0.0, 0.0125), "shade", coll,
                verts=20, bevel=0.002, mat=LAMP_SHADE_MAT),
        add_cyl("dlamp_stem", 0.012, 0.36, (0.0, 0.0, 0.205), "shade", coll,
                verts=12, bevel=0.001, mat=LAMP_SHADE_MAT),
        add_cone_shell("dlamp_shade", 0.11, 0.045, 0.13, (0.0, 0.0, 0.425), "shade",
                       coll, verts=16, bevel=0.001, mat=LAMP_SHADE_MAT),
    ]
    shade_obj = join_parts(parts, "lib_lamp_shade")
    diffuser = add_cyl("dlamp_diffuser", 0.095, 0.015, (0.0, 0.0, 0.375), "shade",
                       coll, verts=24, bevel=0.001, mat=LAMP_GLOW_MAT)
    add_col("COL_body", (0.22, 0.22, 0.49), (0.0, 0.0, 0.245), coll)
    return [shade_obj, diffuser]


# ── S12b 追加：外壳六件 ────────────────────────────────────────────────
SHELL_T = 0.2          # 墙厚（与 S12a 报告 §七室内可用 x∈[-45.3,-34.7] 推出口径一致）
SHELL_Z0 = 0.3         # 主体底（楼内地面）
SHELL_H = 9.0          # 主体高
SHELL_W = 14.0         # 宽（沿 Blender y / 世界 z）
SHELL_D = 11.0         # 深（沿 Blender x / 世界 x）
WIN_HALF_W, WIN_Y0, WIN_Y1 = 1.1, 4.2, 6.6   # 窗洞半宽 / 下沿 / 上沿（窗心 y=5.4）
DOOR_HALF_W, DOOR_Y1 = 1.5, 4.0              # 门洞半宽 1.5 / 上沿 4.0（下沿落地 0.3）
WIN_CENTERS = (-4.9, -1.64, 1.62, 4.88)      # 窗洞中心（图书馆局部 y / 世界 z 偏移）


def _wall_bands(coll, name, axis, fixed, bands, zone):
    """由水平带实体段拼墙：axis='x' 法向沿 X（长沿 y），axis='z' 法向沿 Z（长沿 x）。

    bands: [(z0, z1, [(a0, a1), ...]), ...]，a 为长度方向坐标。
    """
    parts = []
    for bi, (z0, z1, intervals) in enumerate(bands):
        for ii, (a0, a1) in enumerate(intervals):
            da, dz = a1 - a0, z1 - z0
            if axis == "x":
                size, loc = (SHELL_T, da, dz), (fixed, (a0 + a1) / 2.0, (z0 + z1) / 2.0)
            else:
                size, loc = (da, SHELL_T, dz), ((a0 + a1) / 2.0, fixed, (z0 + z1) / 2.0)
            parts.append(add_box(f"{name}_b{bi}_{ii}", size, loc, zone, coll,
                                 bevel=0.006, segments=1))
    return join_parts(parts, name)


def _window_solids(a_start, a_end):
    """窗洞之间/两侧的实体段（沿长度方向）。"""
    cuts = []
    for c in WIN_CENTERS:
        cuts.extend((c - WIN_HALF_W, c + WIN_HALF_W))
    solids, cursor = [], a_start
    for o0, o1 in zip(cuts[0::2], cuts[1::2]):
        if o0 > cursor:
            solids.append((cursor, o0))
        cursor = o1
    if a_end > cursor:
        solids.append((cursor, a_end))
    return solids


def build_shell_east(coll):
    """东墙（x=+5.4 居中，厚 0.2）：门洞 3.0×3.7 + 4 窗洞 2.2×2.4。"""
    bands = [
        (SHELL_Z0, DOOR_Y1, [(-7.0, -DOOR_HALF_W), (DOOR_HALF_W, 7.0)]),
        (DOOR_Y1, WIN_Y0, [(-7.0, 7.0)]),
        (WIN_Y0, WIN_Y1, _window_solids(-7.0, 7.0)),
        (WIN_Y1, SHELL_Z0 + SHELL_H, [(-7.0, 7.0)]),
    ]
    return _wall_bands(coll, coll.name, "x", SHELL_D / 2.0 - SHELL_T / 2.0, bands,
                       "concrete")


def build_shell_west(coll):
    """西墙（x=-5.4 居中，厚 0.2）：4 窗洞 2.2×2.4，无门洞。"""
    bands = [
        (SHELL_Z0, WIN_Y0, [(-7.0, 7.0)]),
        (WIN_Y0, WIN_Y1, _window_solids(-7.0, 7.0)),
        (WIN_Y1, SHELL_Z0 + SHELL_H, [(-7.0, 7.0)]),
    ]
    return _wall_bands(coll, coll.name, "x", -(SHELL_D / 2.0 - SHELL_T / 2.0), bands,
                       "concrete")


def build_shell_north(coll):
    """北墙（y=+6.9 居中，厚 0.2，长 10.6 沿 x，无洞）。"""
    return _wall_bands(coll, coll.name, "z", SHELL_W / 2.0 - SHELL_T / 2.0,
                       [(SHELL_Z0, SHELL_Z0 + SHELL_H,
                         [(-(SHELL_D / 2.0 - SHELL_T), SHELL_D / 2.0 - SHELL_T)])],
                       "concrete")


def build_shell_south(coll):
    """南墙（y=-6.9 居中，厚 0.2，长 10.6 沿 x，无洞）。"""
    return _wall_bands(coll, coll.name, "z", -(SHELL_W / 2.0 - SHELL_T / 2.0),
                       [(SHELL_Z0, SHELL_Z0 + SHELL_H,
                         [(-(SHELL_D / 2.0 - SHELL_T), SHELL_D / 2.0 - SHELL_T)])],
                       "concrete")


def build_shell_slab(coll):
    """楼板/屋面：石质基座 + 两层室内楼板 + 屋面板 + 女儿墙/压顶 + 落水管。

    尺寸逐值取自 BuildLibrary：Plinth 12.2×0.6×15.2 @z0.3；Roof 12.8×0.6×15.8 @z9.75；
    女儿墙高 0.7 厚 0.24、压顶高 0.06 外挑 0.07；落水管 Ø0.08 高 10.05 贴四角。
    """
    parts = [
        add_box("sh_plinth", (12.2, 15.2, 0.6), (0.0, 0.0, 0.3), "concrete", coll,
                bevel=0.008),
        add_box("sh_floor_1", (10.56, 13.56, 0.15), (0.0, 0.0, 3.3), "concrete",
                coll, bevel=0.004, segments=1),
        add_box("sh_floor_2", (10.56, 13.56, 0.15), (0.0, 0.0, 6.3), "concrete",
                coll, bevel=0.004, segments=1),
        add_box("sh_roof", (12.8, 15.8, 0.6), (0.0, 0.0, 9.75), "roofdark", coll,
                bevel=0.008),
        add_box("sh_parapet_f", (12.32, 0.24, 0.7), (0.0, 7.78, 10.4), "concrete",
                coll, bevel=0.006, segments=1),
        add_box("sh_parapet_b", (12.32, 0.24, 0.7), (0.0, -7.78, 10.4), "concrete",
                coll, bevel=0.006, segments=1),
        add_box("sh_parapet_w", (0.24, 15.32, 0.7), (-6.28, 0.0, 10.4), "concrete",
                coll, bevel=0.006, segments=1),
        add_box("sh_parapet_e", (0.24, 15.32, 0.7), (6.28, 0.0, 10.4), "concrete",
                coll, bevel=0.006, segments=1),
        add_box("sh_cap_f", (12.46, 0.38, 0.06), (0.0, 7.78, 10.78), "concrete",
                coll, bevel=0.004, segments=1),
        add_box("sh_cap_b", (12.46, 0.38, 0.06), (0.0, -7.78, 10.78), "concrete",
                coll, bevel=0.004, segments=1),
        add_box("sh_cap_w", (0.38, 15.46, 0.06), (-6.28, 0.0, 10.78), "concrete",
                coll, bevel=0.004, segments=1),
        add_box("sh_cap_e", (0.38, 15.46, 0.06), (6.28, 0.0, 10.78), "concrete",
                coll, bevel=0.004, segments=1),
    ]
    for i, (px, py) in enumerate(((5.6, 7.1), (-5.6, 7.1), (5.6, -7.1), (-5.6, -7.1))):
        parts.append(add_cyl(f"sh_pipe_{i}", 0.04, 10.05, (px, py, 5.025), "roofdark",
                             coll, verts=12, bevel=0.001))
    return join_parts(parts, coll.name)


def build_shell_canopy(coll):
    """门廊雨篷：顶板 2.6×11.2×0.35 @z4.7 + 双圆柱 Ø0.5×4.2 @y=±3.2（逐值取代码）。"""
    parts = [
        add_box("sh_porch_roof", (2.6, 11.2, 0.35), (6.7, 0.0, 4.7), "roofdark", coll,
                bevel=0.006),
    ]
    for s in (+1, -1):
        parts.append(add_cyl(f"sh_pillar_{s:+d}", 0.25, 4.2, (6.7, s * 3.2, 2.4),
                             "concrete", coll, verts=16, bevel=0.002))
    return join_parts(parts, coll.name)


# ── 材质 ─────────────────────────────────────────────────────────────
def load_image(path, non_color=False):
    img = bpy.data.images.load(path, check_existing=True)
    img.colorspace_settings.name = "Non-Color" if non_color else "sRGB"
    img.pack()
    return img


def build_kit_material(tex_dir):
    global MAT
    trim = load_image(os.path.join(tex_dir, "lib_trim.png"))
    orm = load_image(os.path.join(tex_dir, "lib_orm.png"), non_color=True)
    normal = load_image(os.path.join(tex_dir, "lib_normal.png"), non_color=True)

    mat = bpy.data.materials.new("lib_kit")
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


def build_glass_material():
    global GLASS_MAT
    mat = bpy.data.materials.new("lib_glass")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (0.80, 0.88, 0.92, 1.0)
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.05
    bsdf.inputs["IOR"].default_value = 1.45
    bsdf.inputs["Alpha"].default_value = 0.18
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
    GLASS_MAT = mat
    return mat


def build_lamp_materials(trim_image):
    global LAMP_SHADE_MAT, LAMP_GLOW_MAT
    shade = MAT.copy()
    shade.name = "lib_lamp_shade"
    shade.use_backface_culling = False
    shade.show_transparent_back = True
    LAMP_SHADE_MAT = shade

    glow = bpy.data.materials.new("lib_lamp_glow")
    glow.use_nodes = True
    nt = glow.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex_a = nt.nodes.new("ShaderNodeTexImage")
    tex_a.image = trim_image
    bsdf.inputs["Roughness"].default_value = 0.62
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Emission Color"].default_value = (1.0, 0.86, 0.72, 1.0)
    bsdf.inputs["Emission Strength"].default_value = 1.0
    nt.links.new(tex_a.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    LAMP_GLOW_MAT = glow


def main() -> int:
    args = parse_args()
    out = os.path.abspath(args.out)
    tex_dir = os.path.abspath(args.textures)
    os.makedirs(os.path.dirname(out), exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    build_kit_material(tex_dir)
    build_glass_material()
    build_lamp_materials(bpy.data.images["lib_trim.png"])

    # (collection 名, 构造器, 是否铰链边 pivot）
    specs = [
        ("lib_shelf_double", build_shelf_double, False),
        ("lib_shelf_wall", build_shelf_wall, False),
        ("lib_counter", build_counter, False),
        ("lib_table_read", build_table_read, False),
        ("lib_window", build_window, False),
        ("lib_door", build_door, True),
        ("lib_lamp_pendant", build_lamp_pendant, False),
        ("lib_chair_read", build_chair_read, False),
        ("lib_shelf_single", build_shelf_single, False),
        ("lib_shelf_corner", build_shelf_corner, False),
        ("lib_door_frame", build_door_frame, False),
        ("lib_window_frame", build_window_frame, False),
        ("lib_lamp_desk", build_lamp_desk, False),
        ("lib_shell_east", build_shell_east, False),
        ("lib_shell_west", build_shell_west, False),
        ("lib_shell_north", build_shell_north, False),
        ("lib_shell_south", build_shell_south, False),
        ("lib_shell_slab", build_shell_slab, False),
        ("lib_shell_canopy", build_shell_canopy, False),
    ]
    for name, fn, hinge in specs:
        coll = new_collection(name)
        made = fn(coll)
        objs = made if isinstance(made, list) else [made]
        piv = normalize_item(objs, hinge_left=hinge)
        if any(o.name.startswith("COL_") for o in coll.objects):
            sync_collider(coll, objs)
        meshes = [o for o in objs if not o.name.startswith("COL_")]
        tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        mn, mx = mesh_bbox(meshes)
        span = mx - mn
        # dims 按 glTF 口径 (X, Y=高, Z=深)；pivot_local 为原点在未平移局部坐标的落点
        print(f"BUILD {name} meshes={len(meshes)} tris~{tris} "
              f"dims=({span.x:.3f},{span.z:.3f},{span.y:.3f}) "
              f"pivot_local=({piv[0]:.3f},{piv[1]:.3f},{piv[2]:.3f})")

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"LIB saved {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
