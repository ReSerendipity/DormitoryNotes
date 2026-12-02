"""S05 宿舍 203·家具 A kit：生成 art/src/dorm/dorm.blend。

用法（无头）：

    blender -b --factory-startup -P art/tools/build_dorm.py -- \
        --out art/src/dorm/dorm.blend --textures assets/art/textures/dorm

口径：尺寸以 src/CampusSpike.cs 的 BuildDormRoom203 为准（代码优先于提示词里
与之冲突的标称尺寸，冲突项在 S05-report.md 列明）：
- 单人床（无上下铺）：床框 0.95 x 1.95、框厚 0.08、腿 0.06 x 0.37 x 0.06、
  床头板 0.95 x 0.35 x 0.06、尾板 0.95 x 0.30 x 0.06、护栏 0.05 x 0.12 x 1.75；
  整体包络 0.95(W) x 1.95(D) x 0.95(H)。
- 床垫 0.85 x 1.85 x 0.15、枕 0.55 x 0.35 x 0.08；被褥 0.91 x 1.17 x 0.12、
  垂边 0.03 x 1.10 x 0.26、折边 0.87 x 0.14 x 0.03。
- 书桌 0.70(W) x 1.20(D) x 0.75(H)：桌面 0.70 x 1.20 x 0.05、腿 0.05 x 0.70 x 0.05、
  抽屉柜 0.45 x 0.50 x 0.40；代码无书架，故不加（禁止加戏）。
- 凳（代码里唯一的坐具，无靠背）0.40 x 0.40 x 0.45。
- 床头柜 0.45(W) x 0.38(D) x 0.45(H)，抽屉 0.36 x 0.16。

坐标：Blender +Y = Godot -Z（资产正面），pivot 在底面中心。
床/桌/凳/柜的「正面」取使用者接近侧：床 +Y=床尾，桌/凳 +Y=抽屉面，柜 +Y=抽屉面。
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy
from mathutils import Vector

# ── atlas 分区（与 gen_dorm_textures.py 保持一致）──────────────────────
ZONE = {
    "wood": (0.02, 0.52, 0.48, 0.98),
    "iron": (0.52, 0.52, 0.98, 0.98),
    "linen": (0.02, 0.02, 0.34, 0.48),
    "quilt": (0.35, 0.02, 0.66, 0.48),
    "darkwood": (0.67, 0.02, 0.98, 0.48),
}
UV_MARGIN = 0.02

BEVEL = 0.010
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


def map_zone(u: float, v: float, zone: str) -> tuple[float, float]:
    u0, v0, u1, v1 = ZONE[zone]
    m = UV_MARGIN
    return (
        u0 + m + max(0.0, min(1.0, u)) * (u1 - u0 - 2.0 * m),
        v0 + m + max(0.0, min(1.0, v)) * (v1 - v0 - 2.0 * m),
    )


def assign_box_uv(obj, zone: str):
    """U 对齐每个面的长边（木纹沿长边、UV 不旋转），V 对齐短边。"""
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


def add_box(name, size, loc, zone, coll, bevel=BEVEL, segments=BEVEL_SEGMENTS):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_box_uv(obj, zone)
    bw = min(bevel, min(size) * 0.3)
    apply_bevel(obj, bw, segments)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(MAT)
    return obj


def add_cylinder(name, radius, depth, loc, zone, coll, axis="Z", bevel=0.004, segments=16):
    """圆柱件：axis 指定轴向（Z 默认；X 用于挂衣杆）。UV 按包围盒近似映射。"""
    bpy.ops.mesh.primitive_cylinder_add(vertices=segments, radius=radius, depth=depth,
                                        location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    if axis == "X":
        obj.rotation_euler = (0.0, math.radians(90.0), 0.0)
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    assign_box_uv(obj, zone)
    if bevel > 0.0005:
        apply_bevel(obj, bevel, BEVEL_SEGMENTS)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    obj.data.materials.append(MAT)
    return obj


def new_collection(name):
    coll = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(coll)
    return coll


def translate_mesh(obj, dx: float, dy: float, dz: float):
    for v in obj.data.vertices:
        v.co.x += dx
        v.co.y += dy
        v.co.z += dz


def center_xy(obj):
    """把 mesh 的 X/Y 包围盒中心移到 0（pivot 底面中心口径）。"""
    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    translate_mesh(obj, -(min(xs) + max(xs)) / 2.0, -(min(ys) + max(ys)) / 2.0, 0.0)


def translate_objects(objs, dx: float, dy: float, dz: float):
    for obj in objs:
        translate_mesh(obj, dx, dy, dz)


def join_parts(parts, name):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    obj.data.name = name
    try:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(SMOOTH_ANGLE_DEG))
    except Exception as exc:  # noqa: BLE001
        print(f"[warn] shade_auto_smooth 不可用（{exc}），回退 shade_smooth")
        bpy.ops.object.shade_smooth()
    return obj


def add_col(name, size, loc, coll):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.location = loc
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    move_to_collection(obj, coll)
    return obj


# ── 各件构造（坐标即资产局部坐标，pivot = 底面中心）──────────────────
def build_bed_single(coll):
    parts = []
    parts.append(add_box("bed_frame", (0.95, 1.95, 0.08), (0.0, 0.0, 0.41), "iron", coll))
    for i, (x, y) in enumerate(((-0.40, -0.90), (0.40, -0.90), (-0.40, 0.90), (0.40, 0.90))):
        parts.append(add_box(f"bed_leg_{i}", (0.06, 0.06, 0.37), (x, y, 0.185), "iron", coll))
    for i, x in enumerate((-0.445, 0.445)):
        parts.append(add_box(f"bed_rail_{i}", (0.05, 1.75, 0.12), (x, 0.0, 0.32), "iron", coll))
    parts.append(add_box("bed_headboard", (0.95, 0.06, 0.35), (0.0, -0.915, 0.775), "iron", coll))
    parts.append(add_box("bed_footboard", (0.95, 0.06, 0.30), (0.0, 0.93, 0.60), "iron", coll))
    parts.append(add_box("bed_under_case", (0.55, 0.80, 0.26), (0.0, 0.35, 0.13), "darkwood", coll))
    obj = join_parts(parts, coll.name)
    # S06：碰撞与旧代码 BedFrame_Body / BedMattress_Body 两块薄板 1:1（误差 0），
    # 不再用整床 body 盒（整床盒会比旧碰撞高 0.8m，违反「盒尺寸误差≤2cm」）。
    add_col("COL_BedFrame_Body", (0.95, 1.95, 0.08), (0.0, 0.0, 0.41), coll)
    add_col("COL_BedMattress_Body", (0.85, 1.85, 0.15), (0.0, 0.0, 0.525), coll)
    return obj


def build_bed_mattress(coll):
    parts = [
        add_box("mattress", (0.85, 1.85, 0.15), (0.0, 0.0, 0.075), "linen", coll),
        add_box("pillow", (0.55, 0.35, 0.08), (0.0, -0.725, 0.19), "linen", coll),
    ]
    return join_parts(parts, coll.name)


def build_bed_quilt(coll):
    parts = [
        add_box("quilt", (0.91, 1.17, 0.12), (0.015, 0.0, 0.24), "quilt", coll),
        add_box("quilt_fold_side", (0.03, 1.10, 0.26), (-0.455, 0.0, 0.13), "quilt", coll),
        add_box("quilt_fold_top", (0.87, 0.14, 0.03), (0.015, -0.51, 0.315), "quilt", coll),
    ]
    return join_parts(parts, coll.name)


def build_desk_student(coll):
    parts = []
    parts.append(add_box("desk_top", (1.20, 0.70, 0.05), (0.0, 0.0, 0.725), "wood", coll))
    for i, (x, y) in enumerate(((-0.53, -0.30), (-0.53, 0.30), (0.53, -0.30), (0.53, 0.30))):
        parts.append(add_box(f"desk_leg_{i}", (0.05, 0.05, 0.70), (x, y, 0.35), "wood", coll))
    parts.append(add_box("desk_apron", (0.04, 0.60, 0.12), (-0.55, 0.0, 0.64), "wood", coll))
    parts.append(add_box("desk_drawer", (0.50, 0.45, 0.40), (0.30, -0.125, 0.20), "darkwood", coll))
    parts.append(add_box("desk_drawer_face", (0.44, 0.03, 0.34), (0.30, 0.115, 0.20), "darkwood", coll))
    parts.append(add_box("desk_knob", (0.06, 0.04, 0.05), (0.30, 0.15, 0.20), "iron", coll))
    obj = join_parts(parts, coll.name)
    # S06：桌面薄板碰撞，与旧代码 Desk_Body（0.7×0.05×1.2）1:1。
    add_col("COL_Desk_Body", (1.20, 0.70, 0.05), (0.0, 0.0, 0.725), coll)
    return obj


def build_chair(coll):
    parts = [add_box("chair_seat", (0.40, 0.40, 0.05), (0.0, 0.0, 0.425), "wood", coll)]
    for i, (x, y) in enumerate(((-0.155, -0.155), (-0.155, 0.155), (0.155, -0.155), (0.155, 0.155))):
        parts.append(add_box(f"chair_leg_{i}", (0.045, 0.045, 0.40), (x, y, 0.20), "wood", coll))
    obj = join_parts(parts, coll.name)
    # S06：座面薄板碰撞，与旧代码 Stool_Body（0.4×0.05×0.4）1:1。
    add_col("COL_Stool_Body", (0.40, 0.40, 0.05), (0.0, 0.0, 0.425), coll)
    return obj


def build_nightstand(coll):
    parts = [
        add_box("nightstand_body", (0.45, 0.38, 0.45), (0.0, -0.01, 0.225), "wood", coll),
        add_box("nightstand_drawer", (0.36, 0.02, 0.16), (0.0, 0.19, 0.165), "darkwood", coll),
    ]
    obj = join_parts(parts, coll.name)
    add_col("COL_body", (0.45, 0.40, 0.45), (0.0, 0.01, 0.225), coll)
    return obj


# ── S06：家具 B（衣柜/书架/杂物/房门）────────────────────────────────
def build_wardrobe(coll):
    parts = []
    for i, x in enumerate((-0.44, 0.44)):
        parts.append(add_box(f"wardrobe_side_{i}", (0.02, 0.55, 2.00), (x, 0.0, 1.00), "wood", coll))
    parts.append(add_box("wardrobe_top", (0.90, 0.55, 0.02), (0.0, 0.0, 1.99), "wood", coll))
    parts.append(add_box("wardrobe_bottom", (0.90, 0.55, 0.02), (0.0, 0.0, 0.01), "wood", coll))
    parts.append(add_box("wardrobe_back", (0.90, 0.02, 2.00), (0.0, -0.265, 1.00), "darkwood", coll))
    for i, x in enumerate((-0.215, 0.215)):
        parts.append(add_box(f"wardrobe_door_{i}", (0.43, 0.02, 1.92), (x, 0.275, 1.00), "wood", coll))
        parts.append(add_box(f"wardrobe_handle_{i}", (0.02, 0.03, 0.12), (x * 0.15, 0.30, 1.00), "iron", coll))
    parts.append(add_box("wardrobe_seam", (0.01, 0.006, 1.92), (0.0, 0.286, 1.00), "darkwood", coll))
    parts.append(add_cylinder("wardrobe_rod", 0.012, 0.86, (0.0, 0.0, 1.72), "iron", coll, axis="X"))
    obj = join_parts(parts, coll.name)
    center_xy(obj)
    add_col("COL_body", (0.90, 0.55, 2.00), (0.0, 0.0, 1.00), coll)
    return obj


def build_shelf(coll):
    parts = []
    for i, x in enumerate((-0.39, 0.39)):
        parts.append(add_box(f"shelf_side_{i}", (0.02, 0.30, 1.20), (x, 0.0, 0.60), "wood", coll))
    for i, z in enumerate((0.02, 0.42, 0.82, 1.18)):
        parts.append(add_box(f"shelf_board_{i}", (0.80, 0.30, 0.02), (0.0, 0.0, z), "wood", coll))
    parts.append(add_box("shelf_back", (0.80, 0.01, 1.20), (0.0, -0.145, 0.60), "darkwood", coll))
    obj = join_parts(parts, coll.name)
    center_xy(obj)
    add_col("COL_body", (0.80, 0.30, 1.20), (0.0, 0.0, 0.60), coll)
    return obj


def build_props_set(coll):
    parts = [
        add_cylinder("props_basin", 0.18, 0.12, (-0.25, 0.0, 0.06), "linen", coll),
        add_cylinder("props_thermos", 0.07, 0.32, (0.0, 0.0, 0.16), "quilt", coll),
        add_cylinder("props_thermos_cap", 0.035, 0.03, (0.0, 0.0, 0.335), "darkwood", coll),
        add_box("props_lunchbox", (0.24, 0.16, 0.10), (0.25, 0.0, 0.05), "iron", coll),
        add_box("props_book_0", (0.30, 0.22, 0.04), (0.0, 0.25, 0.02), "linen", coll),
        add_box("props_book_1", (0.28, 0.20, 0.04), (0.0, 0.25, 0.06), "quilt", coll),
        add_box("props_book_2", (0.26, 0.18, 0.04), (0.0, 0.25, 0.10), "darkwood", coll),
        add_box("props_hanger_bar", (0.42, 0.02, 0.02), (-0.20, 0.20, 0.30), "iron", coll),
        add_box("props_hanger_hook", (0.02, 0.02, 0.06), (-0.20, 0.20, 0.34), "iron", coll),
        add_box("props_hanger_arm_0", (0.02, 0.02, 0.20), (-0.30, 0.20, 0.20), "iron", coll),
        add_box("props_hanger_arm_1", (0.02, 0.02, 0.20), (-0.10, 0.20, 0.20), "iron", coll),
    ]
    obj = join_parts(parts, coll.name)
    center_xy(obj)
    return obj


def build_door_leaf(coll):
    parts = [
        add_box("door_leaf_panel", (0.98, 0.045, 2.10), (0.50, 0.0, 1.05), "wood", coll),
        add_box("door_leaf_panel_top", (0.40, 0.012, 0.80), (0.50, 0.029, 1.50), "darkwood", coll),
        add_box("door_leaf_panel_bottom", (0.40, 0.012, 0.80), (0.50, 0.029, 0.55), "darkwood", coll),
        add_box("door_leaf_handle", (0.04, 0.02, 0.12), (0.92, 0.0175, 1.00), "iron", coll),
        add_box("door_leaf_hinge_0", (0.03, 0.05, 0.10), (0.015, 0.0, 0.30), "iron", coll),
        add_box("door_leaf_hinge_1", (0.03, 0.05, 0.10), (0.015, 0.0, 1.80), "iron", coll),
    ]
    return join_parts(parts, coll.name)


def build_door_frame(coll):
    """门套 4 件保持旧代码节点名；导出为 4 个 mesh 子节点，审计按名计数不变。"""
    objs = [
        add_box("Dorm2F_RoomL0_DoorTrim_0", (1.16, 0.12, 0.08), (0.0, 0.0, 2.14), "wood", coll),
        add_box("Dorm2F_RoomL0_DoorTrim_1", (0.08, 0.12, 2.10), (-0.54, 0.0, 1.05), "wood", coll),
        add_box("Dorm2F_RoomL0_DoorTrim_2", (0.08, 0.12, 2.10), (0.54, 0.0, 1.05), "wood", coll),
        add_box("Dorm2F_RoomL0_DoorTrim_3", (0.05, 0.05, 0.08), (0.40, 0.045, 1.00), "iron", coll),
    ]
    translate_objects(objs, 0.0, -0.005, 0.0)
    return objs


# ── 材质 ─────────────────────────────────────────────────────────────
def load_image(path, non_color=False):
    img = bpy.data.images.load(path, check_existing=True)
    img.colorspace_settings.name = "Non-Color" if non_color else "sRGB"
    img.pack()
    return img


def build_material(tex_dir):
    global MAT
    trim = load_image(os.path.join(tex_dir, "dorm_trim.png"))
    orm = load_image(os.path.join(tex_dir, "dorm_orm.png"), non_color=True)
    normal = load_image(os.path.join(tex_dir, "dorm_normal.png"), non_color=True)

    mat = bpy.data.materials.new("dorm_kit")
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
        ("dorm_bed_single", build_bed_single),
        ("dorm_bed_mattress", build_bed_mattress),
        ("dorm_bed_quilt", build_bed_quilt),
        ("dorm_desk_student", build_desk_student),
        ("dorm_chair", build_chair),
        ("dorm_nightstand", build_nightstand),
        ("dorm_wardrobe", build_wardrobe),
        ("dorm_shelf", build_shelf),
        ("dorm_props_set", build_props_set),
        ("dorm_door_leaf", build_door_leaf),
        ("dorm_door_frame", build_door_frame),
    ]
    for name, fn in specs:
        coll = new_collection(name)
        made = fn(coll)
        objs = made if isinstance(made, list) else [made]
        verts = sum(len(o.data.vertices) for o in objs)
        tris = sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons)
        mn = Vector((min(min(v.co.x for v in o.data.vertices) for o in objs),
                     min(min(v.co.y for v in o.data.vertices) for o in objs),
                     min(min(v.co.z for v in o.data.vertices) for o in objs)))
        mx = Vector((max(max(v.co.x for v in o.data.vertices) for o in objs),
                     max(max(v.co.y for v in o.data.vertices) for o in objs),
                     max(max(v.co.z for v in o.data.vertices) for o in objs)))
        span = mx - mn
        print(f"BUILD {name} meshes={len(objs)} verts={verts} tris~{tris} "
              f"dims=({span.x:.3f},{span.z:.3f},{span.y:.3f})")

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"DORM saved {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
