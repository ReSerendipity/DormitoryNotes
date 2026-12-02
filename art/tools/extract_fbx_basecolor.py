"""从 FBX 里把角色基础色贴图导出成独立 JPG（引擎侧独立加载，避开 GLB 内嵌贴图解码问题）。

blender -b --factory-startup -P art/tools/extract_fbx_basecolor.py -- <in.fbx> <out.jpg> [max_size]

- 取材质里 Principled BSDF 的 Base Color 贴图；没有就报错退出
- 超过 max_size（默认 2048）先等比缩到该尺寸
"""
import os
import sys

import bpy

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if len(argv) < 2:
    raise SystemExit("用法: blender -b -P extract_fbx_basecolor.py -- <in.fbx> <out.jpg> [max_size]")
SRC, OUT = argv[0], argv[1]
MAX_SIZE = int(argv[2]) if len(argv) > 2 else 2048

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)

image = None
for material in bpy.data.materials:
    if not material.use_nodes:
        continue
    for node in material.node_tree.nodes:
        if node.type != "BSDF_PRINCIPLED":
            continue
        socket = node.inputs["Base Color"]
        for link in socket.links:
            if link.from_node.type == "TEX_IMAGE" and link.from_node.image is not None:
                image = link.from_node.image
                break
        if image:
            break
    if image:
        break

if image is None:
    raise SystemExit("BASECOLOR_FAIL 材质里没有 Base Color 贴图")

if max(image.size) > MAX_SIZE:
    ratio = MAX_SIZE / float(max(image.size))
    image.scale(max(int(image.size[0] * ratio), 1), max(int(image.size[1] * ratio), 1))

os.makedirs(os.path.dirname(OUT), exist_ok=True)
image.filepath_raw = OUT
image.file_format = "JPEG"
image.save()
print(f"BASECOLOR_OK {OUT} {image.size[0]}x{image.size[1]} {os.path.getsize(OUT)} bytes")
