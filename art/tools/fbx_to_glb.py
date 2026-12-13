"""FBX -> GLB 转换（Cowork 资产生成批）：无 UI、保留材质、打印包围盒。"""
import bpy
import sys
from mathutils import Vector

src, dst = sys.argv[-2], sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)

meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
if not meshes:
    raise SystemExit("FBX2GLB_FAIL no_mesh")
lo = Vector((1e9, 1e9, 1e9))
hi = Vector((-1e9, -1e9, -1e9))
for o in meshes:
    for c in o.bound_box:
        w = o.matrix_world @ Vector(c)
        lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
        hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
size = hi - lo
print(f"FBX2GLB_BOUNDS min=({lo.x:.3f},{lo.y:.3f},{lo.z:.3f}) "
      f"size=({size.x:.3f},{size.y:.3f},{size.z:.3f}) meshes={len(meshes)}")

bpy.ops.export_scene.gltf(
    filepath=dst,
    export_format="GLB",
    export_apply=True,
    export_yup=True,
)
print(f"FBX2GLB_OK {dst}")
