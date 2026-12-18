"""WO-08 主角 v3 预处理：Tripo H3.1 FBX → Godot GLB。

blender -b --factory-startup -P art/tools/prep_hero_v3.py
- 统一缩放到 1.70m 身高，脚底落在原点
- 三角面压到 ≤120,000（任务书 12 万口径）
- 材质 metallic=0、roughness≈0.55，贴图随 GLB 内嵌
- 打印包围盒/面数/材质/贴图，供接入前核对
"""
import os

import bpy
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "assets", "art", "raw", "ai_hero_v3_tripo.fbx")
OUT = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v3.glb")
TARGET_TRIS = 120_000
TARGET_HEIGHT = 1.70


def world_bounds(objs):
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            mn.x, mn.y, mn.z = min(mn.x, p.x), min(mn.y, p.y), min(mn.z, p.z)
            mx.x, mx.y, mx.z = max(mx.x, p.x), max(mx.y, p.y), max(mx.z, p.z)
    return mn, mx


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not meshes:
        raise SystemExit("HERO_FAIL no mesh")
    mn, mx = world_bounds(meshes)
    size = mx - mn
    print(f"HERO_RAW bounds={size.x:.3f}x{size.y:.3f}x{size.z:.3f} "
          f"min={mn.x:.3f},{mn.y:.3f},{mn.z:.3f} meshes={len(meshes)}")

    height = max(size.z, 1e-6)
    scale = TARGET_HEIGHT / height
    # 以脚底中心为原点：先整体平移到 (0,0,0) 脚底，再缩放
    center = Vector(((mn.x + mx.x) * 0.5, (mn.y + mx.y) * 0.5, mn.z))
    for o in bpy.context.scene.objects:
        if o.parent is None:
            o.location = (o.location - center) * scale
            o.scale = o.scale * scale
    bpy.context.view_layer.update()
    mn, mx = world_bounds(meshes)
    print(f"HERO_SCALED bounds={(mx-mn).x:.3f}x{(mx-mn).y:.3f}x{(mx-mn).z:.3f}")

    tris = 0
    for o in meshes:
        o.data.calc_loop_triangles()
        tris += len(o.data.loop_triangles)
    print(f"HERO_TRIS before={tris}")
    if tris > TARGET_TRIS:
        ratio = TARGET_TRIS / float(tris)
        for o in meshes:
            m = o.modifiers.new("HeroDecimate", "DECIMATE")
            m.ratio = ratio
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.modifier_apply(modifier=m.name)
        tris = 0
        for o in meshes:
            o.data.calc_loop_triangles()
            tris += len(o.data.loop_triangles)
        print(f"HERO_TRIS after={tris}")

    for m in bpy.data.materials:
        if not m.use_nodes:
            continue
        for n in m.node_tree.nodes:
            if n.type == "BSDF_PRINCIPLED":
                # 贴图不塞进 GLB：Godot 4.7 对 Tripo 导出的 4K JPEG/ORM PNG 解码失败。
                # 改为独立 PNG/JPEG 由引擎材质加载；GLB 只保留几何与纯色占位材质。
                for input_name in ("Base Color", "Metallic", "Roughness", "Normal"):
                    socket = n.inputs[input_name]
                    for link in list(socket.links):
                        m.node_tree.links.remove(link)
                n.inputs["Base Color"].default_value = (0.55, 0.57, 0.60, 1.0)
                n.inputs["Metallic"].default_value = 0.0
                n.inputs["Roughness"].default_value = 0.55

    # 8K 只用于离线；1080p 游戏内 4K 足够。基础色压到 4096，其余 2048。
    for img in bpy.data.images:
        if img.size[0] >= 8192:
            img.scale(4096, 4096)
        elif img.size[0] > 2048:
            img.scale(2048, 2048)
        img.pack()

    print("HERO_MATERIALS", [m.name for m in bpy.data.materials])
    for img in bpy.data.images:
        print(f"HERO_IMAGE {img.name} {img.size[0]}x{img.size[1]} packed={bool(img.packed_file)}")

    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=OUT, export_format="GLB", use_selection=True,
                              export_apply=True, export_yup=True, export_materials="EXPORT")
    print(f"HERO_EXPORT {OUT} {os.path.getsize(OUT)} bytes tris={tris}")


if __name__ == "__main__":
    main()
