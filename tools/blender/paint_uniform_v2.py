"""在已验证的 texwalk 链路上，给团结 v2 主角补「校服配色 + 硬壳双肩包」。

链路与 transfer_uv_from_textured.py 相同：walk.fbx（Rodin 绑骨 + UniMate 走路）
→ 按多边形序号拷 Tripo 重贴图 UV/贴图 → 本脚本再叠加两步：

1. **顶点色配色**（COLOR_0，与贴图做线性相乘，保留贴图衣褶细节）：
   - 躯干/肩/颈 → 浅灰校服（0.62,0.64,0.66 sRGB）
   - 上臂/前臂 → 藏青袖（0.15,0.18,0.27 sRGB）
   - 大腿/小腿 → 深灰长裤（0.16,0.17,0.20 sRGB）
   - 头/手/脚/鞋 → 不染色（白 = 1.0，保留原贴图）
   权重按骨骼蒙皮权重逐顶点混合，肘/胯过渡自然。
2. **硬壳双肩包**：程序化倒角盒体（主壳 0.21×0.12×0.30 m + 侧袋×2 + 顶提手 + 上盖分缝 +
   前袋贴片，共 8 块），100% 权重绑到 Spine2，并入同一蒙皮网格作第二个材质槽
   （近黑、粗糙 0.80）。

blender -b --factory-startup --python tools/blender/paint_uniform_v2.py -- \
    <walk.fbx> <textured.fbx> <out.glb> <report.json>
"""
import json
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

argv = sys.argv
argv = argv[argv.index("--") + 1 :] if "--" in argv else []
walk_fbx, tex_fbx, out_glb = argv[0], argv[1], argv[2]
report_path = argv[3] if len(argv) > 3 else None

bpy.ops.wm.read_factory_settings(use_empty=True)


def srgb_to_linear(c):
    return tuple(
        (v / 12.92) if v <= 0.04045 else (((v + 0.055) / 1.055) ** 2.4) for v in c
    )


# ── 调色板（sRGB 观感 → 线性乘子）──────────────────────────────────────
PALETTE = {
    "jacket": srgb_to_linear((0.62, 0.64, 0.66)),
    "sleeve": srgb_to_linear((0.15, 0.18, 0.27)),
    "leg": srgb_to_linear((0.38, 0.39, 0.42)),
    # 原贴图的手是纯白（像白手套），实机每个机位都抢眼；这里乘一层肤色把它压成手
    "hand": srgb_to_linear((0.90, 0.74, 0.66)),
    "keep": (1.0, 1.0, 1.0),
}


def bucket_of(group_name):
    name = group_name.split(":")[-1]
    if name in ("Hips", "Spine", "Spine1", "Spine2", "Neck") or name.endswith("Shoulder"):
        return "jacket"
    if name.endswith("ForeArm") or (name.endswith("Arm") and "ForeArm" not in name):
        return "sleeve"
    if name.endswith("UpLeg") or (name.endswith("Leg") and "UpLeg" not in name):
        return "leg"
    if "Hand" in name:
        return "hand"
    return "keep"


# 1) walk FBX：骨架/动作/朝向沿用引擎已验证的那套
bpy.ops.import_scene.fbx(filepath=walk_fbx)
bpy.context.scene.render.fps = 30
bpy.context.scene.render.fps_base = 1.0
walk_meshes = [o for o in bpy.data.objects if o.type == "MESH"]
walk_arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
dest = walk_meshes[0]
if dest.data.uv_layers.active is None:
    dest.data.uv_layers.new(name="UVMap")

# 2) Tripo 重贴图 FBX：只取 UV 与贴图
before = set(bpy.data.objects.keys())
bpy.ops.import_scene.fbx(filepath=tex_fbx)
src = next(
    bpy.data.objects[n]
    for n in bpy.data.objects.keys()
    if n not in before and bpy.data.objects[n].type == "MESH"
)

report = {
    "dest": {"name": dest.name, "polys": len(dest.data.polygons), "verts": len(dest.data.vertices)},
    "src": {"name": src.name, "polys": len(src.data.polygons), "verts": len(src.data.vertices)},
}

# 3) 按多边形序号逐 loop 拷 UV（两边同源拓扑，实测 mismatch=0）
src_uv = src.data.uv_layers.active
dst_uv = dest.data.uv_layers.active
copied = 0
mismatch = 0
if src_uv and dst_uv and len(dest.data.polygons) == len(src.data.polygons):
    for pi in range(len(src.data.polygons)):
        sp = src.data.polygons[pi]
        dp = dest.data.polygons[pi]
        if sp.loop_total != dp.loop_total:
            mismatch += 1
            continue
        for k in range(sp.loop_total):
            dst_uv.data[dp.loop_start + k].uv = src_uv.data[sp.loop_start + k].uv
        copied += 1
report["uv_index_copied"] = copied
report["uv_index_mismatch"] = mismatch

# 4) 材质：basecolor + normal + roughness，metallic 强制 0
imgs = {i.name: i for i in bpy.data.images}
report["images"] = sorted(imgs.keys())
mat = bpy.data.materials.new("tripo_tex_material")
mat.use_nodes = True
nt = mat.node_tree
bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
bsdf.inputs["Metallic"].default_value = 0.0
bsdf.inputs["Roughness"].default_value = 0.8
base = next((imgs[k] for k in imgs if "basecolor" in k.lower()), None)
normal = next((imgs[k] for k in imgs if "normal" in k.lower()), None)
rough = next((imgs[k] for k in imgs if "roughness" in k.lower()), None)
if base:
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = base
    tex.location = (-400, 300)
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
if rough:
    tex_r = nt.nodes.new("ShaderNodeTexImage")
    tex_r.image = rough
    tex_r.image.colorspace_settings.name = "Non-Color"
    tex_r.location = (-400, 0)
    nt.links.new(tex_r.outputs["Color"], bsdf.inputs["Roughness"])
if normal:
    tex_n = nt.nodes.new("ShaderNodeTexImage")
    tex_n.image = normal
    tex_n.image.colorspace_settings.name = "Non-Color"
    tex_n.location = (-400, -300)
    nmap = nt.nodes.new("ShaderNodeNormalMap")
    nmap.location = (-150, -300)
    nt.links.new(tex_n.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
dest.data.materials.clear()
dest.data.materials.append(mat)

# 5) 顶点色：按骨骼权重逐顶点混调色板
color_attr = dest.data.color_attributes.get("Col")
if color_attr is None:
    color_attr = dest.data.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="POINT")
group_names = {g.index: g.name for g in dest.vertex_groups}
bucket_counts = {"jacket": 0, "sleeve": 0, "leg": 0, "hand": 0, "keep": 0}
for v in dest.data.vertices:
    acc = {"jacket": 0.0, "sleeve": 0.0, "leg": 0.0, "hand": 0.0, "keep": 0.0}
    for g in v.groups:
        name = group_names.get(g.group, "")
        acc[bucket_of(name)] += g.weight
    total = sum(acc.values()) or 1.0
    # 肩关节处上臂权重会渗到躯干，造成「胸口泛一片藏青」；用 smoothstep 把袖子边缘收紧，
    # 低于 0.30 的臂权重仍算外套，0.70 以上才完全算袖子。
    m = min(1.0, max(0.0, (acc["sleeve"] / total - 0.30) / 0.40))
    rest = total - acc["sleeve"]
    col = [PALETTE["sleeve"][i] * m for i in range(3)]
    if rest > 1e-6:
        for bucket in ("jacket", "leg", "hand", "keep"):
            share = acc[bucket] / rest
            for i in range(3):
                col[i] += PALETTE[bucket][i] * share * (1.0 - m)
    dominant = max(acc, key=acc.get)
    bucket_counts[dominant] += 1
    color_attr.data[v.index].color = (col[0], col[1], col[2], 1.0)
dest.data.color_attributes.active_color_index = 0
dest.data.color_attributes.render_color_index = 0
report["color"] = {"domain": "POINT", "attr": "Col", "dominant_counts": bucket_counts}

# 6) 硬壳双肩包：贴 Spine2 的程序化盒体
pb_spine = walk_arm.pose.bones.get("Spine2")
pb_foot = walk_arm.pose.bones.get("LeftFoot")
pb_toe = walk_arm.pose.bones.get("LeftToeBase")
if pb_spine and pb_foot and pb_toe:
    # FBX 导入的骨架是 Y-up 空间（armature 自身带 +90°X），
    # 所以「上」= +Y、「水平面」= XZ；脚→脚尖的水平分量即角色朝向。
    up = Vector((0.0, 1.0, 0.0))
    # 走路取证帧双脚是错开的，单脚只会给出偏 20° 的朝向；取双脚平均。
    delta = Vector((0.0, 0.0, 0.0))
    for side in ("Left", "Right"):
        bf = walk_arm.pose.bones.get(side + "Foot")
        bt = walk_arm.pose.bones.get(side + "ToeBase")
        if bf and bt:
            delta += bt.head - bf.head
    forward = Vector((delta.x, 0.0, delta.z))
    if forward.length < 1e-5:
        forward = Vector((0.0, 0.0, 1.0))
    forward.normalize()
    back = -forward
    lateral = up.cross(forward).normalized()
    # 尺寸按身体实测：0.26 宽 × 0.13 厚 × 0.34 高，顶边压到颈部下方 5cm，
    # 后背贴合外套背面（背表面约 z=-0.196），留 2cm 嵌入避免悬浮。
    pack_w, pack_d, pack_h = 0.185, 0.105, 0.265
    pb_head = walk_arm.pose.bones.get("Head")
    top_y = (pb_head.head.y - 0.165) if pb_head else (pb_spine.head.y + 0.11)
    # 后背表面取 Spine2 强权重顶点的最靠后 z（网格局部坐标 = 骨架空间，Y-up）；
    # 包体再往里嵌 2cm，避免侧视出现「背包漂浮」。
    # 后背是弧面：只取包体中点上下 12cm 带内的 Spine2 顶点求「最深点」。
    # 注意必须取**蒙皮求值后**的坐标（rest 顶点不含走路姿势的躯干前倾，
    # 直接用它算出来的包体会在实机里悬空一条缝）。
    spine_idx = dest.vertex_groups["Spine2"].index
    mid_y = top_y - pack_h * 0.5
    dg = bpy.context.evaluated_depsgraph_get()
    ev_mesh = dest.evaluated_get(dg).to_mesh()
    band_z = [
        ev_mesh.vertices[i].co.z
        for i, v in enumerate(dest.data.vertices)
        if abs(ev_mesh.vertices[i].co.y - mid_y) <= 0.12
        and any(g.group == spine_idx and g.weight >= 0.5 for g in v.groups)
    ]
    back_z = min(band_z) if band_z else -0.19
    # 角色原模型背上本来就有一坨白色书包，盒体前线要嵌进背表面 5cm 才能把它完全盖住，
    # 否则侧视会露出一条白色缝隙（实测 1.2cm 嵌入时仍在）。
    center = Vector((pb_spine.head.x, mid_y, back_z + 0.05 - pack_d * 0.5))
    report["pack_back_z"] = round(back_z, 4)
    dest.evaluated_get(dg).to_mesh_clear()

    # dest 和骨架同带 +90°X 变换；先按骨架局部轴摆盒体，再套 dest 的世界矩阵，
    # join 时才会落到正确位置（否则会被重复旋转一次）。
    # 深度已经嵌入 5cm，不再额外前倾，避免肩线处翘边。
    basis = Matrix((
        (lateral.x, forward.x, up.x, center.x),
        (lateral.y, forward.y, up.y, center.y),
        (lateral.z, forward.z, up.z, center.z),
        (0.0, 0.0, 0.0, 1.0),
    ))
    pack_world = dest.matrix_world @ basis

    # M7AZ：包体从「一块板」拆成主壳 + 侧袋×2 + 顶提手×3 + 上盖分缝 + 前袋贴片。
    # 每块单独倒角再合并——合到一个 bmesh 里统一倒角会让 7mm 的分缝被 clamp 掉。
    # 局部坐标：x = 横向（left 为 +），y = 深度（+ 朝身体，- 是外侧），z = 竖直。
    parts = [
        ("PackShell", (pack_w, pack_d, pack_h), (0.0, 0.0, 0.0), 0.024),
        ("PackPocketL", (0.022, 0.078, 0.130), (0.102, 0.004, -0.040), 0.008),
        ("PackPocketR", (0.022, 0.078, 0.130), (-0.102, 0.004, -0.040), 0.008),
        ("PackHandleL", (0.014, 0.022, 0.044), (0.038, 0.0, 0.152), 0.005),
        ("PackHandleR", (0.014, 0.022, 0.044), (-0.038, 0.0, 0.152), 0.005),
        ("PackHandleBar", (0.090, 0.022, 0.015), (0.0, 0.0, 0.174), 0.005),
        ("PackLidSeam", (0.189, 0.109, 0.006), (0.0, 0.0, 0.088), 0.002),
        ("PackOutPocket", (0.100, 0.012, 0.085), (0.0, -0.058, -0.062), 0.006),
    ]
    shells = []
    for name, size, off, bev in parts:
        mesh = bpy.data.meshes.new(name + "Mesh")
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for vert in bm.verts:
            vert.co.x *= size[0]
            vert.co.y *= size[1]
            vert.co.z *= size[2]
        bmesh.ops.bevel(bm, geom=list(bm.edges) + list(bm.verts), offset=bev, segments=2,
                        affect="EDGES", clamp_overlap=True)
        bm.to_mesh(mesh)
        bm.free()
        ob = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(ob)
        ob.matrix_world = pack_world @ Matrix.Translation(Vector(off))
        shells.append(ob)

    for ob in bpy.data.objects:
        ob.select_set(False)
    for ob in shells:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = shells[0]
    bpy.ops.object.join()
    pack = shells[0]
    pack.name = "Pack"
    report["pack_parts"] = len(parts)

    pack_mat = bpy.data.materials.new("pack_shell")
    pack_mat.use_nodes = True
    pbs = next(n for n in pack_mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    pbs.inputs["Base Color"].default_value = (0.010, 0.011, 0.014, 1.0)
    pbs.inputs["Metallic"].default_value = 0.0
    pbs.inputs["Roughness"].default_value = 0.80
    pack.data.materials.append(pack_mat)

    uv = pack.data.uv_layers.new(name="UVMap")
    for loop in pack.data.loops:
        uv.data[loop.index].uv = (0.5, 0.5)
    pack_col = pack.data.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="POINT")
    for v in pack.data.vertices:
        pack_col.data[v.index].color = (1.0, 1.0, 1.0, 1.0)
    vg = pack.vertex_groups.new(name="Spine2")
    vg.add([v.index for v in pack.data.vertices], 1.0, "REPLACE")

    report["pack"] = {
        "center": [round(c, 4) for c in center],
        "size": [pack_w, pack_d, pack_h],
        "forward": [round(c, 4) for c in forward],
    }

    # 并入主网格：顶点组按名合并，材质槽自动追加
    for ob in bpy.data.objects:
        ob.select_set(False)
    pack.select_set(True)
    dest.select_set(True)
    bpy.context.view_layer.objects.active = dest
    bpy.ops.object.join()
    report["pack_joined_tris"] = len(dest.data.polygons) - 19846
else:
    report["pack"] = "skipped: missing bones"

# 6b) 裤侧白条：两种做法都判废（2026-11-26 实机）
#   a) 几何面片（0.8cm 厚 / 2cm 宽，绑 UpLeg+Leg）：侧视干净，但后视会在裤腿外缘伸出两条
#      2cm 的白鳍，膝弯处还断成两截；
#   b) 材质岛（把最外侧一窄条裤面换白材质）：腿只有 ~200 面，选面必然锯齿；
#      带宽收到 ±1.3cm 会断成虚线，补两圈邻接面又会外溢成整片灰裤腿。
#   结论：这条细节要真做，得换更高密度的裤腿网格或在贴图上画，本轮不做。

# 7) 只保留 walk 骨架自己的动作
keep = None
if walk_arm.animation_data and walk_arm.animation_data.action:
    keep = walk_arm.animation_data.action
report["keep_action"] = keep.name if keep else None
for act in list(bpy.data.actions):
    if act != keep:
        bpy.data.actions.remove(act)

# 8) 导出 GLB：COLOR_0 走 ACTIVE 顶点色
bpy.context.scene.render.fps = 30
bpy.context.scene.render.fps_base = 1.0
for ob in bpy.data.objects:
    ob.select_set(ob.name == dest.name or ob.name == walk_arm.name)
bpy.context.view_layer.objects.active = walk_arm
bpy.ops.export_scene.gltf(
    filepath=out_glb,
    export_format="GLB",
    export_apply=False,
    export_animations=True,
    export_vertex_color="ACTIVE",
    export_all_vertex_colors=False,
    use_selection=True,
)

report["materials_out"] = [m.name for m in dest.data.materials]
report["glb_size"] = os.path.getsize(out_glb)
print("=== uniform report ===")
print(json.dumps(report, ensure_ascii=False, indent=2))
if report_path:
    with open(report_path, "w", encoding="utf-8") as fh:
        json.dump(report, fh, ensure_ascii=False, indent=2)
