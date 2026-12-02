"""WO-08d：把 Tripo H3.1 生成的头颈半身像合并进 v4 主角身体。

背景：v4 全身资产只有 1 个网格 1 张贴图，图集里没有脸部皮肤区域，正脸渲染是一整块
「发罩」（见报告 §11.5）。本脚本用图生 3D 的头颈半身像替换头部：
  1. 切掉 v4 身体的原头部（保留颈桩，接缝藏在下巴以下）；
  2. 把头颈半身像按实测比例缩放/转向/对齐到 v4 头轴，切掉肩膀以下；
  3. 减面到头部预算，按骨骼高度绑到 Head/Neck/UpperChest；
  4. 导出带 2 个网格（hero_body / hero_head）的 rigged FBX，供
     retarget_hero_v3_locomotion.py 重新生成 idle/walk/run 三动作 GLB。

用法：
  blender -b --factory-startup -P art/tools/merge_hero_head_v4.py -- \
      assets/art/raw/ai_hero_v4_rigged.fbx \
      assets/art/raw/ai_hero_v4_head_bust.fbx \
      assets/art/raw/ai_hero_v4_headed_rigged.fbx
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
# Blender 无头进程的相对路径基准不一定是仓库根，统一转绝对路径
argv = [os.path.abspath(a) for a in argv]
BODY_FBX = argv[0]
HEAD_FBX = argv[1]
OUT_FBX = argv[2]

# v4 归一化空间（身体 z 0..1，脚本后面统一缩到 1.70m）里的头部测量带
HEAD_BAND = (0.86, 0.90)
# 颈段测量带：缩放用头宽，但**平移对齐用颈轴**——按头心对齐会把整颗头前移
# （合并首测里下巴明显探到颈桩前方），颈才是和身体相接的基准。
V4_NECK_BAND = (0.78, 0.82)
BUST_HEAD_BAND = (0.05, 0.35)
BUST_NECK_BAND = (-0.167, -0.083)
# 身体切割面：0.820 以上（含原发罩）删除，以下保留当颈桩
BODY_CUT_Z = 0.820
# 头颈半身像保留的下缘：0.787，正好埋进 v4 的颈桩/衣领里
HEAD_KEEP_Z = 0.787
# 头颈半身像的正面在 +X，v4 身体朝 -X
HEAD_FACING_DEG = 180.0
HEAD_TRIS = 12000

BONE_HEAD = "Head"
BONE_NECK = "Neck"
BONE_CHEST = "UpperChest"
# 权重过渡带（v4 归一化高度）
BLEND_HEAD_TOP = 0.880   # 以上纯 Head
BLEND_HEAD_BOT = 0.830   # Head→Neck 过渡下沿
BLEND_NECK_BOT = 0.800   # Neck→UpperChest 过渡下沿


def import_new(path):
    before = {o.name for o in bpy.data.objects}
    bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o.name not in before]


def world_points(obj, stride=7):
    """按步长抽样顶点世界坐标（74 万点全量太慢，抽样足够定位包围与中心）。"""
    mw = obj.matrix_world
    verts = obj.data.vertices
    return [mw @ verts[i].co for i in range(0, len(verts), stride)]


def band_stats(pts, z0, z1):
    sel = [p for p in pts if z0 <= p.z < z1]
    if not sel:
        return None
    xs = [p.x for p in sel]
    ys = [p.y for p in sel]
    return {
        "n": len(sel),
        "width": max(xs) - min(xs),
        "depth": max(ys) - min(ys),
        "cx": (max(xs) + min(xs)) * 0.5,
        "cy": (max(ys) + min(ys)) * 0.5,
        "zmin": min(p.z for p in pts),
        "zmax": max(p.z for p in pts),
    }


def delete_above(obj, z_limit):
    """删掉世界坐标高于 z_limit 的点（连同面），并把留下的边界洞补成面。

    只删不补会在颈顶留一个洞，近看能透过洞看到网格内部（合并首测实测到）。
    """
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    mw = obj.matrix_world
    rm = [v for v in bm.verts if (mw @ v.co).z > z_limit]
    bmesh.ops.delete(bm, geom=rm, context="VERTS")
    filled = bmesh.ops.holes_fill(bm, edges=bm.edges[:], sides=0)
    n_filled = len(filled["faces"])
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    print(f"MERGE_CUT z>{z_limit:.3f} removed_verts={len(rm)} cap_faces={n_filled}")


def delete_below(obj, z_limit):
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    mw = obj.matrix_world
    rm = [v for v in bm.verts if (mw @ v.co).z < z_limit]
    bmesh.ops.delete(bm, geom=rm, context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def decimate_to(obj, target_tris):
    obj.data.calc_loop_triangles()
    before = len(obj.data.loop_triangles)
    if before <= target_tris:
        print(f"MERGE_HEAD_TRIS already={before}")
        return before
    mod = obj.modifiers.new("HeadDecimate", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    ratio = (target_tris - 200) / float(before)
    mod.ratio = ratio
    mod.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = obj
    while obj.modifiers.find(mod.name) > 0:
        bpy.ops.object.modifier_move_up(modifier=mod.name)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    obj.data.calc_loop_triangles()
    after = len(obj.data.loop_triangles)
    print(f"MERGE_HEAD_TRIS before={before} after={after} ratio={ratio:.4f}")
    return after


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.render.fps_base = 1.0

    body_objs = import_new(BODY_FBX)
    arm = next(o for o in body_objs if o.type == "ARMATURE")
    body = next(o for o in body_objs if o.type == "MESH")
    bpy.context.view_layer.update()
    body.name = "hero_body"

    pts = world_points(body)
    hb = band_stats(pts, *HEAD_BAND)
    vn = band_stats(pts, *V4_NECK_BAND)
    if hb is None or vn is None:
        raise SystemExit("MERGE_FAIL v4 head/neck band empty")
    print(f"MERGE_V4 head_band={HEAD_BAND} width={hb['width']:.3f} depth={hb['depth']:.3f} "
          f"center=({hb['cx']:+.3f},{hb['cy']:+.3f}) z=[{hb['zmin']:.3f},{hb['zmax']:.3f}]")
    print(f"MERGE_V4 neck_band={V4_NECK_BAND} width={vn['width']:.3f} depth={vn['depth']:.3f} "
          f"center=({vn['cx']:+.3f},{vn['cy']:+.3f})")

    delete_above(body, BODY_CUT_Z)
    body.data.calc_loop_triangles()
    print(f"MERGE_V4 cut@{BODY_CUT_Z:.3f} tris={len(body.data.loop_triangles)}")

    head_objs = import_new(HEAD_FBX)
    head = next(o for o in head_objs if o.type == "MESH")
    head.name = "hero_head"
    bpy.context.view_layer.update()
    hpts = world_points(head)
    hh = band_stats(hpts, *BUST_HEAD_BAND)
    hn = band_stats(hpts, *BUST_NECK_BAND)
    if hh is None or hn is None:
        raise SystemExit("MERGE_FAIL bust head/neck band empty")
    scale = hb["width"] / hh["width"]
    tz = hb["zmax"] - hh["zmax"] * scale  # 头顶对齐 v4 头顶（1.000）
    print(f"MERGE_BUST head={BUST_HEAD_BAND} width={hh['width']:.3f} depth={hh['depth']:.3f} "
          f"z=[{hh['zmin']:.3f},{hh['zmax']:.3f}]")
    print(f"MERGE_BUST neck={BUST_NECK_BAND} width={hn['width']:.3f} depth={hn['depth']:.3f} "
          f"center=({hn['cx']:+.3f},{hn['cy']:+.3f})")
    print(f"MERGE_ALIGN scale={scale:.4f} tz={tz:.4f} rot_z={HEAD_FACING_DEG:.0f}deg")

    # 变换：先转 180° 让脸朝 -X，再缩放，最后按**颈轴**平移、按头顶对齐高度
    rot = Quaternion((0, 0, 1), math.radians(HEAD_FACING_DEG))
    pre = head.matrix_world.copy()
    center = Vector((hn["cx"], hn["cy"], 0.0))
    target = Vector((vn["cx"], vn["cy"], 0.0))
    move = target - (rot @ (center * scale))
    xform = Matrix.Translation(Vector((0, 0, tz))) @ Matrix.Translation(move) \
        @ Matrix.Diagonal((scale, scale, scale, 1.0)) @ rot.to_matrix().to_4x4()
    head.matrix_world = xform @ pre
    bpy.context.view_layer.update()
    # 把变换烘进网格，之后按世界=局部处理
    bpy.ops.object.select_all(action="DESELECT")
    head.select_set(True)
    bpy.context.view_layer.objects.active = head
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    delete_below(head, HEAD_KEEP_Z)
    head.data.calc_loop_triangles()
    print(f"MERGE_BUST kept_above={HEAD_KEEP_Z:.3f} tris={len(head.data.loop_triangles)}")
    decimate_to(head, HEAD_TRIS)

    # 绑骨：按高度在 UpperChest/Neck/Head 之间线性过渡
    for vg in list(head.vertex_groups):
        head.vertex_groups.remove(vg)
    g_head = head.vertex_groups.new(name=BONE_HEAD)
    g_neck = head.vertex_groups.new(name=BONE_NECK)
    g_chest = head.vertex_groups.new(name=BONE_CHEST)
    for v in head.data.vertices:
        z = v.co.z
        if z >= BLEND_HEAD_TOP:
            w_head, w_neck, w_chest = 1.0, 0.0, 0.0
        elif z >= BLEND_HEAD_BOT:
            t = (z - BLEND_HEAD_BOT) / (BLEND_HEAD_TOP - BLEND_HEAD_BOT)
            w_head, w_neck, w_chest = t, 1.0 - t, 0.0
        elif z >= BLEND_NECK_BOT:
            t = (z - BLEND_NECK_BOT) / (BLEND_HEAD_BOT - BLEND_NECK_BOT)
            w_head, w_neck, w_chest = 0.0, t, 1.0 - t
        else:
            w_head, w_neck, w_chest = 0.0, 0.0, 1.0
        g_head.add([v.index], w_head, "REPLACE")
        g_neck.add([v.index], w_neck, "REPLACE")
        g_chest.add([v.index], w_chest, "REPLACE")

    mod = head.modifiers.new("Armature", "ARMATURE")
    mod.object = arm
    head.parent = arm

    # 材质改名：引擎按表面材质名分流（hero_head 用头部贴图，其余用身体图集）
    for mat in head.data.materials:
        if mat is not None:
            mat.name = "hero_head"
    for mat in body.data.materials:
        if mat is not None:
            mat.name = "hero_body"

    print(f"MERGE_FINAL body_tris={len(body.data.loop_triangles)} "
          f"head_tris={len(head.data.loop_triangles)} "
          f"bones={len(arm.data.bones)}")

    # 头部 basecolor 单独导出给引擎用（引擎按表面材质名分流贴图，见 PlayerAvatar.ApplyHeroV3Material）
    tex_out = argv[3] if len(argv) > 3 else None
    if tex_out:
        img = None
        for mat in head.data.materials:
            if mat is None or not mat.use_nodes:
                continue
            for n in mat.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image and "basecolor" in n.image.name.lower():
                    img = n.image
                    break
            if img is not None:
                break
        if img is None:
            print("MERGE_WARN head basecolor image not found")
        else:
            os.makedirs(os.path.dirname(tex_out), exist_ok=True)
            # 直接改写原图的输出路径再保存：2048² 像素拷进 Python list 要几百 MB，没必要。
            # 用 PNG 而不是 JPEG：Godot 对 Tripo/Blender 写出的这张 2048 JPEG 导入后
            # 只有 .md5 没有 .ctex（.import 停在 valid=false），运行时 GD.Load 拿不到贴图；
            # 同尺寸的 PNG 导入正常（引擎注释里也记过 Tripo JPEG 解码失败的老坑）。
            img.filepath_raw = tex_out
            img.file_format = "PNG"
            img.save()
            print(f"MERGE_TEX {tex_out} {os.path.getsize(tex_out)} bytes size={tuple(img.size)}")

    bpy.ops.object.select_all(action="DESELECT")
    for o in (arm, body, head):
        o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=OUT_FBX, use_selection=True, apply_scale_options="FBX_SCALE_NONE",
        object_types={"ARMATURE", "MESH"}, add_leaf_bones=False,
        use_mesh_modifiers=False, bake_anim=False, path_mode="COPY", embed_textures=True)
    print(f"MERGE_EXPORT {OUT_FBX} {os.path.getsize(OUT_FBX)} bytes")


if __name__ == "__main__":
    main()
