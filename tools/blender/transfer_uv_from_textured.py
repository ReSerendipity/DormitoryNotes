"""把 Tripo「重贴图」产出的 UV 与 4 张贴图，迁移到已验证可用的 walk 骨架上。

思路：Tripo 重贴图输出的 FBX 与原始 Rodin 绑骨 FBX 拓扑一致（都是 19,846 三角面），
但 Tripo 的 FBX 重新导出了一套骨骼节点变换，在 glTF 往返后蒙皮会错位（实测糊成一团）。
所以这里只取它的 UV + 贴图，用 DataTransfer（最近面插值）搬到 walk 网格上，
再从 walk 的骨架导出 GLB —— 骨架/动作沿用已通过引擎验证的那套。

blender -b --factory-startup --python tools/blender/transfer_uv_from_textured.py -- \
    <walk.fbx> <textured.fbx> <out.glb> <report.json>
"""
import json
import os
import sys

import bpy

argv = sys.argv
argv = argv[argv.index("--") + 1 :] if "--" in argv else []
walk_fbx, tex_fbx, out_glb = argv[0], argv[1], argv[2]
report_path = argv[3] if len(argv) > 3 else None

bpy.ops.wm.read_factory_settings(use_empty=True)

# 1) 先导入 walk（这一步出来的骨架/朝向是引擎里已验证 OK 的）
#    FBX 里是 60 帧的 UniMate 走路循环，按 30fps 解释才是原始的 2.0s；
#    Blender 默认 24fps 会把它拖成 2.5s，这里强制设回 30fps。
bpy.ops.import_scene.fbx(filepath=walk_fbx)
bpy.context.scene.render.fps = 30
bpy.context.scene.render.fps_base = 1.0
walk_meshes = [o for o in bpy.data.objects if o.type == "MESH"]
walk_arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
dest = walk_meshes[0]
dest_uv = dest.data.uv_layers.active or dest.data.uv_layers.new(name="UVMap")

# 2) 再导入 Tripo 重贴图 FBX，作为 UV/贴图来源
before = set(bpy.data.objects.keys())
bpy.ops.import_scene.fbx(filepath=tex_fbx)
src_objs = [bpy.data.objects[n] for n in bpy.data.objects.keys() if n not in before and bpy.data.objects[n].type == "MESH"]
src = src_objs[0]

report = {
    "dest": {"name": dest.name, "polys": len(dest.data.polygons), "verts": len(dest.data.vertices), "uv_layers": len(dest.data.uv_layers)},
    "src": {"name": src.name, "polys": len(src.data.polygons), "verts": len(src.data.vertices), "uv_layers": len(src.data.uv_layers)},
}

# 3) 优先按多边形序号一一对应拷贝 UV（两边三角面数完全相同，同源拓扑）
#    序号对不上时再退回 DataTransfer 最近面插值。
mod = None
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

if copied == 0:
    mod = dest.modifiers.new("UVTransfer", type="DATA_TRANSFER")
    mod.use_loop_data = True
    mod.data_types_loops = {"UV"}
    mod.loop_mapping = "POLYINTERP_NEAREST"
    mod.object = src
    bpy.context.view_layer.objects.active = dest
    bpy.ops.object.modifier_apply(modifier=mod.name)

# 4) 组材质：Tripo 的 basecolor / normal / roughness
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

# 4.5) 只保留 walk 骨架自己的动作，避免把 Tripo FBX 带进来的同名动作一起导出
keep = None
if walk_arm.animation_data and walk_arm.animation_data.action:
    keep = walk_arm.animation_data.action
report["keep_action"] = keep.name if keep else None
for act in list(bpy.data.actions):
    if act != keep:
        bpy.data.actions.remove(act)

# 5) 导出 GLB（沿用 recolor 脚本验证过的参数）
#    帧率必须在两次 FBX 导入之后、导出之前设：导入第二个 FBX 会把场景 fps 改回去。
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
    use_selection=True,
)

report["glb_size"] = os.path.getsize(out_glb)
print("=== transfer report ===")
print(json.dumps(report, ensure_ascii=False, indent=2))
if report_path:
    with open(report_path, "w", encoding="utf-8") as fh:
        json.dump(report, fh, ensure_ascii=False, indent=2)
