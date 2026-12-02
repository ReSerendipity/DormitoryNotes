"""S08 学生校服三套（夏/秋/体育）Blender 建模 + 导出。

无头用法：

    blender -b --factory-startup -P art/tools/build_npc_uniforms.py -- \
        --fbx assets/art/models/students/character-a.fbx \
        --out assets/art/models/npc \
        --blend art/src/npc/npc.blend

口径（PIPELINE v1 + S08 工单）：
- 基准网格 character-a；校服件 = 对应身体件的**等距偏移壳**（shrinkwrap 等价 offset
  0.6–1.0 cm，身体件是平面盒体，等距偏移即沿法向平移），再带 4 mm 厚感的分件；
- 骨骼名/层级/rest 位置与 Kenney character-a.fbx 完全一致
  （character-a/root/leg-left/leg-right/torso/arm-left/arm-right/head）；
- 每套单 mesh、单材质（npc_uni_atlas 2K）、只含衣服（不含身体、不含动画）；
- 裤侧白条为几何压条（1.2 cm 宽、凸出布面 2 mm），贴图只做颜色；
- 每件按所覆盖的身体件整体绑 100% 权重到对应骨骼（不复用 body 全身权重——
  body 本来就没有蒙皮权重，各件独立成组）。
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy
import bmesh
from mathutils import Vector

# 与 gen_npc_textures.py 完全一致
ZONES = {
    "summer_top": (0.02, 0.78, 0.24, 0.98),
    "summer_pants": (0.26, 0.78, 0.48, 0.98),
    "autumn_jacket": (0.50, 0.78, 0.72, 0.98),
    "autumn_pants": (0.74, 0.78, 0.96, 0.98),
    "zipper_metal": (0.02, 0.54, 0.10, 0.74),
    "pe_blue": (0.12, 0.54, 0.34, 0.74),
    "stripe_white": (0.36, 0.54, 0.44, 0.74),
    "cuff_gray": (0.46, 0.54, 0.54, 0.74),
}

# 骨骼 rest（Blender 坐标；Godot (x,y,z) -> Blender (x,-z,y)）。
# 不建「模型根骨」：Kenney FBX 的模型根节点名随文件变化（character-a/k/m/o/e/f…），
# 无法做进一套共用校服资产；校服也不绑它，故省略（其余 7 骨名/层级/rest 逐字一致）。
BONES = [
    ("root", None, (0.0, 0.0, 0.0)),
    ("leg-left", "root", (0.2, 0.0, 1.0)),
    ("leg-right", "root", (-0.2, 0.0, 1.0)),
    ("torso", "root", (0.0, 0.0, 0.7)),
    ("arm-left", "torso", (0.4, 0.1, 1.8)),
    ("arm-right", "torso", (-0.4, 0.1, 1.8)),
    ("head", "torso", (0.0, 0.0, 1.9)),
]


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--fbx", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--blend", required=True)
    ap.add_argument("--atlas", default="assets/art/textures/npc/npc_uni_atlas.png",
                    help="单材质共用的 2K 校服 atlas（相对仓库根）")
    return ap.parse_args(argv)


def import_body(path: str) -> dict[str, bpy.types.Object]:
    """导入 FBX，把各身体件烘焙到世界坐标后返回 {件名: 对象}。"""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)

    parts: dict[str, bpy.types.Object] = {}
    for obj in list(bpy.context.scene.objects):
        if obj.type != "MESH":
            continue
        mw = obj.matrix_world.copy()
        obj.parent = None
        obj.matrix_world = mw
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        parts[obj.name] = obj

    # 空节点（root / character-a）不再需要
    for obj in list(bpy.context.scene.objects):
        if obj.type == "EMPTY":
            bpy.data.objects.remove(obj, do_unlink=True)
    return parts


def bbox_of(obj: bpy.types.Object) -> tuple[Vector, Vector]:
    pts = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def expand(bb: tuple[Vector, Vector], t: float) -> tuple[Vector, Vector]:
    return bb[0] - Vector((t, t, t)), bb[1] + Vector((t, t, t))


def clip_z(bb: tuple[Vector, Vector], lo: float | None = None,
           hi: float | None = None) -> tuple[Vector, Vector]:
    mn, mx = bb
    z0 = max(mn.z, lo) if lo is not None else mn.z
    z1 = min(mx.z, hi) if hi is not None else mx.z
    return Vector((mn.x, mn.y, z0)), Vector((mx.x, mx.y, z1))


def make_box(name: str, bb: tuple[Vector, Vector], coll: bpy.types.Collection,
             bone: str, zone: str) -> bpy.types.Object:
    mn, mx = bb
    center = (mn + mx) * 0.5
    size = mx - mn
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    coll.objects.link(obj)

    # 整体绑到对应骨骼（body 无蒙皮权重可抄；每件独立成组）
    group = obj.vertex_groups.new(name=bone)
    for v in mesh.vertices:
        group.add([v.index], 1.0, "REPLACE")

    box_uv(obj, zone)
    return obj


def box_uv(obj: bpy.types.Object, zone: str, margin: float = 0.05) -> None:
    """盒投影 UV：按面法向主轴投影，映射进 atlas 子区（留 margin 防串色）。"""
    u0, v0, u1, v1 = ZONES[zone]
    mesh = obj.data
    uv = mesh.uv_layers.new(name="UVMap")
    mn, mx = bbox_of(obj)
    for poly in mesh.polygons:
        n = poly.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            if ax == 0:
                a, b = co.y, co.z
                a0, a1, b0, b1 = mn.y, mx.y, mn.z, mx.z
            elif ax == 1:
                a, b = co.x, co.z
                a0, a1, b0, b1 = mn.x, mx.x, mn.z, mx.z
            else:
                a, b = co.x, co.y
                a0, a1, b0, b1 = mn.x, mx.x, mn.y, mx.y
            ua = u0 + margin + (a - a0) / max(a1 - a0, 1e-6) * (u1 - u0 - 2 * margin)
            va = v0 + margin + (b - b0) / max(b1 - b0, 1e-6) * (v1 - v0 - 2 * margin)
            uv.data[li].uv = (ua, va)


def collar_pieces(prefix: str, bb: tuple[Vector, Vector], t: float, z0: float, z1: float,
                  coll: bpy.types.Collection, zone: str) -> list[bpy.types.Object]:
    """领口：沿壳体顶口四周的四根条（前/后/左/右）。"""
    mn, mx = bb
    hx = (mx.x - mn.x) * 0.5
    hy = (mx.y - mn.y) * 0.5
    zc = (z0 + z1) * 0.5
    out = 0.024
    specs = [
        (f"{prefix}_F", (0.0, hy + out * 0.5, zc), (2 * hx + 2 * out, out, z1 - z0)),
        (f"{prefix}_B", (0.0, -(hy + out * 0.5), zc), (2 * hx + 2 * out, out, z1 - z0)),
        (f"{prefix}_L", (-(hx + out * 0.5), 0.0, zc), (out, 2 * hy + 2 * out, z1 - z0)),
        (f"{prefix}_R", (hx + out * 0.5, 0.0, zc), (out, 2 * hy + 2 * out, z1 - z0)),
    ]
    objs = []
    for name, center, size in specs:
        bb2 = (Vector(center) - Vector(size) * 0.5, Vector(center) + Vector(size) * 0.5)
        objs.append(make_box(name, bb2, coll, "torso", zone))
    return objs


def side_stripe(name: str, sign: int, y_center: float, coll: bpy.types.Collection,
                bone: str, zone: str = "stripe_white", x_face: float = 0.408,
                width: float = 0.012, z0: float = 0.10, z1: float = 0.95,
                proud: float = 0.002) -> bpy.types.Object:
    """裤侧白条：几何压条，布面之外再凸 proud（与裤面共面的一边齐平，不留浮空缝）。"""
    outer = x_face + proud
    near, far = (x_face, outer) if sign > 0 else (-outer, -x_face)
    bb = (Vector((near, y_center - width * 0.5, z0)),
          Vector((far, y_center + width * 0.5, z1)))
    return make_box(name, bb, coll, bone, zone)


def build_set(name: str, kind: str, parts: dict[str, bpy.types.Object],
              rig_coll: bpy.types.Collection, atlas_path: str) -> bpy.types.Object:
    coll = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(coll)

    torso_bb = bbox_of(parts["torso"])
    leg_l_bb = bbox_of(parts["leg-left"])
    leg_r_bb = bbox_of(parts["leg-right"])
    arm_l_bb = bbox_of(parts["arm-left"])
    arm_r_bb = bbox_of(parts["arm-right"])

    objs: list[bpy.types.Object] = []

    if kind == "summer":
        top_zone, pants_zone = "summer_top", "summer_pants"
    elif kind == "autumn":
        top_zone, pants_zone = "autumn_jacket", "autumn_pants"
    else:
        top_zone, pants_zone = "pe_blue", "pe_blue"

    shell_t = 0.006
    if kind == "autumn":
        shell_t = 0.010  # 外套宽松一档

    # 上身壳（下摆收到腰线以上，交给裤腰盖住）
    hem = 1.02
    objs.append(make_box("TopTorso", clip_z(expand(torso_bb, shell_t), lo=hem),
                         coll, "torso", top_zone))
    collar_pieces("Collar", expand(torso_bb, shell_t), shell_t, 1.86, 1.93, coll, top_zone)

    # 袖子
    if kind == "autumn":
        sleeve_lo, cuff_hi = 0.794, 0.86
    else:
        sleeve_lo, cuff_hi = 1.45, 1.50
    objs.append(make_box("SleeveL", clip_z(expand(arm_l_bb, shell_t), lo=sleeve_lo),
                         coll, "arm-left", top_zone))
    objs.append(make_box("SleeveR", clip_z(expand(arm_r_bb, shell_t), lo=sleeve_lo),
                         coll, "arm-right", top_zone))
    objs.append(make_box("CuffL", clip_z(expand(arm_l_bb, 0.008), lo=sleeve_lo - 0.01,
                                         hi=cuff_hi), coll, "arm-left", "cuff_gray"))
    objs.append(make_box("CuffR", clip_z(expand(arm_r_bb, 0.008), lo=sleeve_lo - 0.01,
                                         hi=cuff_hi), coll, "arm-right", "cuff_gray"))

    # 裤：胯部壳（躯干骨）+ 两条裤腿壳（腿骨）+ 腰头
    objs.append(make_box("Pelvis", clip_z(expand(torso_bb, 0.008), lo=0.98, hi=1.06),
                         coll, "torso", pants_zone))
    objs.append(make_box("Waistband", clip_z(expand(torso_bb, 0.010), lo=0.965, hi=1.045),
                         coll, "torso", "cuff_gray"))
    objs.append(make_box("PantLegL", clip_z(expand(leg_l_bb, 0.008), lo=0.012, hi=1.06),
                         coll, "leg-left", pants_zone))
    objs.append(make_box("PantLegR", clip_z(expand(leg_r_bb, 0.008), lo=0.012, hi=1.06),
                         coll, "leg-right", pants_zone))

    if kind == "summer":
        objs.append(side_stripe("StripeL", 1, 0.0, coll, "leg-left"))
        objs.append(side_stripe("StripeR", -1, 0.0, coll, "leg-right"))
    elif kind == "pe":
        # 肩部双白条：躯干顶面两条 + 袖顶面延续两条
        top_z = torso_bb[1].z + shell_t + 0.002
        for sign in (1, -1):
            for i, dx in enumerate((0.30, 0.32)):
                bb = (Vector((sign * dx - 0.006, -0.28, top_z)),
                      Vector((sign * dx + 0.006, 0.28, top_z + 0.004)))
                objs.append(make_box(f"ShoulderStripe{sign}_{i}", bb, coll, "torso",
                                     "stripe_white"))
            for i, dy in enumerate((0.09, 0.11)):
                bb = (Vector((sign * 0.40, dy - 0.006, top_z)),
                      Vector((sign * 0.80, dy + 0.006, top_z + 0.004)))
                objs.append(make_box(f"ArmStripe{sign}_{i}", bb, coll,
                                     "arm-left" if sign > 0 else "arm-right",
                                     "stripe_white"))
        objs.append(side_stripe("StripeL0", 1, -0.010, coll, "leg-left"))
        objs.append(side_stripe("StripeL1", 1, 0.010, coll, "leg-left"))
        objs.append(side_stripe("StripeR0", -1, -0.010, coll, "leg-right"))
        objs.append(side_stripe("StripeR1", -1, 0.010, coll, "leg-right"))
    elif kind == "autumn":
        # 拉链 + 四颗扣子（几何化）；前脸朝 Blender +Y
        front_y = torso_bb[1].y + shell_t
        objs.append(make_box("Zipper",
                             (Vector((-0.012, front_y, 1.02)), Vector((0.012, front_y + 0.008, 1.90))),
                             coll, "torso", "zipper_metal"))
        for i, z in enumerate((1.15, 1.35, 1.55, 1.75)):
            objs.append(make_box(f"Button{i}",
                                 (Vector((0.030, front_y, z - 0.010)),
                                  Vector((0.048, front_y + 0.006, z + 0.010))),
                                 coll, "torso", "zipper_metal"))

    # 合并成单 mesh
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    joined = bpy.context.view_layer.objects.active
    joined.name = name
    joined.data.name = name

    # 挂骨架：共享 armature
    arm = bpy.data.objects.get("Armature")
    joined.parent = arm
    mod = joined.modifiers.new("Armature", "ARMATURE")
    mod.object = arm

    # 单材质：共用 npc_uni_atlas 2K（glb 内嵌一份，运行期由 UniformMeshes 换共享实例）
    mat = bpy.data.materials.get("npc_uni_material")
    if mat is None:
        mat = bpy.data.materials.new("npc_uni_material")
        mat.use_nodes = True
        nt = mat.node_tree
        bsdf = nt.nodes.get("Principled BSDF")
        bsdf.inputs["Roughness"].default_value = 0.82
        bsdf.inputs["Metallic"].default_value = 0.0
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(atlas_path)
        tex.location = (-360, 240)
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    joined.data.materials.clear()
    joined.data.materials.append(mat)
    return joined


def create_armature(coll: bpy.types.Collection) -> bpy.types.Object:
    arm_data = bpy.data.armatures.new("npc_uni_arm")
    arm = bpy.data.objects.new("Armature", arm_data)
    coll.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for bname, parent, pos in BONES:
        bone = arm_data.edit_bones.new(bname)
        bone.head = Vector(pos)
        bone.tail = Vector(pos) + Vector((0.0, 0.0, 0.2))
        if parent:
            bone.parent = arm_data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


def export_glb(mesh: bpy.types.Object, arm: bpy.types.Object, path: str) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    mesh.select_set(True)
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    kwargs = dict(
        filepath=path,
        export_format="GLB",
        use_selection=True,
        export_apply=False,
        export_yup=True,
        export_tangents=True,
        export_cameras=False,
        export_lights=False,
        export_animations=False,
        export_skins=True,
        export_morph=False,
    )
    try:
        bpy.ops.export_scene.gltf(**kwargs)
    except TypeError as exc:
        for key in ("export_skins", "export_morph", "export_animations", "export_tangents"):
            kwargs.pop(key, None)
        bpy.ops.export_scene.gltf(**kwargs)
        print(f"[warn] glTF 导出参数回退（{exc}）")


def main() -> int:
    args = parse_args()
    out_dir = os.path.abspath(args.out)
    os.makedirs(out_dir, exist_ok=True)

    parts = import_body(args.fbx)
    missing = {"torso", "leg-left", "leg-right", "arm-left", "arm-right"} - set(parts)
    if missing:
        raise SystemExit(f"FBX 缺件：{sorted(missing)}")

    # 参考体（不导出）：留在 blend 里备查
    ref = bpy.data.collections.new("_body_ref")
    bpy.context.scene.collection.children.link(ref)
    for obj in parts.values():
        for c in list(obj.users_collection):
            c.objects.unlink(obj)
        ref.objects.link(obj)

    rig_coll = bpy.data.collections.new("rig")
    bpy.context.scene.collection.children.link(rig_coll)
    arm = create_armature(rig_coll)

    made = {}
    for name, kind in (("uni_summer", "summer"), ("uni_autumn", "autumn"), ("uni_pe", "pe")):
        made[name] = build_set(name, kind, parts, rig_coll, os.path.abspath(args.atlas))

    # 入库源文件
    blend_path = os.path.abspath(args.blend)
    os.makedirs(os.path.dirname(blend_path), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    print(f"BLEND {blend_path}")

    for name, obj in made.items():
        path = os.path.join(out_dir, name + ".glb")
        export_glb(obj, arm, path)
        print(f"EXPORT {path} tris={sum(len(p.vertices) - 2 for p in obj.data.polygons)}")

    print("DONE")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
