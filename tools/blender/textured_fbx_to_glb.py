"""把团结 Cowork「重贴图」输出的 FBX（内含 4 张 2048 贴图 + 52 骨 + 2s 动作）转成 GLB。

用法：
  blender -b --factory-startup --python tools/blender/textured_fbx_to_glb.py -- <in.fbx> <out.glb> <tex_dir> [report.json]

做三件事：
1) 导入 FBX，把内嵌贴图解包落盘到 tex_dir（basecolor/normal/roughness/metallic）。
2) 金属度强制 0（贴图金属通道断开），保留 basecolor/normal/roughness。
3) 导出 GLB（export_apply=False + export_animations=True），并打印读数供核对。
"""

import json
import os
import sys

import bpy

argv = sys.argv
if "--" in argv:
    argv = argv[argv.index("--") + 1 :]
else:
    argv = []

in_fbx = argv[0]
out_glb = argv[1]
tex_dir = argv[2]
report_path = argv[3] if len(argv) > 3 else None
rotate_x_deg = float(argv[4]) if len(argv) > 4 else 0.0
uniform_scale = float(argv[5]) if len(argv) > 5 else 1.0

# 清空场景
bpy.ops.wm.read_factory_settings(use_empty=True)

bpy.ops.import_scene.fbx(filepath=in_fbx)

# 可选：把旋转/缩放烘焙进 mesh 与骨骼数据（这套 FBX 是 Y-up，Blender 里是躺着的）
if rotate_x_deg or uniform_scale != 1.0:
    from math import radians

    from mathutils import Matrix

    rot = Matrix.Rotation(radians(rotate_x_deg), 4, "X")
    scl = Matrix.Scale(uniform_scale, 4)
    xform = scl @ rot
    for obj in bpy.data.objects:
        if obj.type == "MESH":
            obj.data.transform(xform)
        elif obj.type == "ARMATURE":
            obj.data.transform(xform)
    bpy.context.view_layer.update()

report = {"input": in_fbx, "output": out_glb, "objects": [], "materials": [], "textures": [], "animations": []}

for obj in bpy.data.objects:
    entry = {"name": obj.name, "type": obj.type, "scale": list(obj.scale)}
    if obj.type == "ARMATURE":
        entry["bones"] = len(obj.data.bones)
    if obj.type == "MESH":
        entry["verts"] = len(obj.data.vertices)
        entry["polys"] = len(obj.data.polygons)
        entry["materials"] = [m.name if m else None for m in obj.data.materials]
        entry["has_skin"] = any(m.type == "ARMATURE" for m in obj.modifiers) or bool(obj.vertex_groups)
        bb = [obj.matrix_world @ __import__("mathutils").Vector(c) for c in obj.bound_box]
        entry["world_bbox"] = [
            [min(v[i] for v in bb) for i in range(3)],
            [max(v[i] for v in bb) for i in range(3)],
        ]
    report["objects"].append(entry)

os.makedirs(tex_dir, exist_ok=True)

# 解包贴图并记录
for img in bpy.data.images:
    if img.type != "IMAGE" or img.size[0] == 0:
        continue
    name = img.name
    suffix = ".jpg" if "normal" in name or "basecolor" in name or "roughness" in name or "metallic" in name else ".png"
    path = os.path.join(tex_dir, name + suffix)
    img.filepath_raw = path
    img.file_format = "JPEG" if suffix == ".jpg" else "PNG"
    try:
        img.save()
        saved = path
    except Exception as exc:  # noqa: BLE001
        saved = None
        print("save image failed:", name, exc)
    report["textures"].append({"name": name, "size": list(img.size), "has_data": img.has_data, "saved": saved})

# 材质：断开金属度，强制 0
for mat in bpy.data.materials:
    info = {"name": mat.name, "nodes": [], "metallic": None}
    if mat.use_nodes:
        bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf:
            info["nodes"] = [n.type for n in mat.node_tree.nodes]
            sock = bsdf.inputs.get("Metallic")
            if sock:
                for link in list(sock.links):
                    mat.node_tree.links.remove(link)
                sock.default_value = 0.0
                info["metallic"] = 0.0
            rgh = bsdf.inputs.get("Roughness")
            if rgh:
                info["roughness_linked"] = bool(rgh.links)
                if not rgh.links:
                    rgh.default_value = 0.55
    report["materials"].append(info)

def count_fcurves(action):
    curves = getattr(action, "fcurves", None)
    if curves is not None:
        return len(curves)
    total = 0
    for layer in getattr(action, "layers", []):
        for strip in getattr(layer, "strips", []):
            for bag in getattr(strip, "channelbags", []):
                total += len(bag.fcurves)
    return total


for act in bpy.data.actions:
    report["animations"].append(
        {"name": act.name, "fcurves": count_fcurves(act), "range": list(act.frame_range)}
    )

# 导出 GLB（与 recolor_avatar_v2.py 已验证能出 Y-up 的参数保持一致）
for ob in bpy.data.objects:
    ob.select_set(ob.type in {"MESH", "ARMATURE"})
bpy.context.view_layer.objects.active = next(o for o in bpy.data.objects if o.type == "ARMATURE")
bpy.ops.export_scene.gltf(
    filepath=out_glb,
    export_format="GLB",
    export_apply=False,
    export_animations=True,
    use_selection=True,
)

report["glb_size"] = os.path.getsize(out_glb)
print("=== report ===")
print(json.dumps(report, ensure_ascii=False, indent=2))

if report_path:
    with open(report_path, "w", encoding="utf-8") as fh:
        json.dump(report, fh, ensure_ascii=False, indent=2)
