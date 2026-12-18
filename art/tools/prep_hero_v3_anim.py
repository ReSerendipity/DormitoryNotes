"""WO-08 主角 v3 带动作版：UniMate 走路 FBX → Godot GLB。

blender -b --factory-startup -P art/tools/prep_hero_v3_anim.py
- 1.70m 身高、脚底原点
- 保留骨骼/蒙皮/动作；不做会破坏权重的自动减面（144k 先保留，后续按需 LOD）
- 贴图不塞 GLB（引擎加载独立 basecolor）
"""
import os

import bpy
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "assets", "art", "raw", "ai_hero_v3_walk.fbx")
OUT = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v3_anim.glb")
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
    arms = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    if not meshes:
        raise SystemExit("HERO_ANIM_FAIL no mesh")
    mn, mx = world_bounds(meshes)
    size = mx - mn
    print(f"HERO_ANIM_RAW bounds={size.x:.3f}x{size.y:.3f}x{size.z:.3f} meshes={len(meshes)} arms={len(arms)}")
    scale = TARGET_HEIGHT / max(size.z, 1e-6)
    center = Vector(((mn.x + mx.x) * 0.5, (mn.y + mx.y) * 0.5, mn.z))
    for o in bpy.context.scene.objects:
        if o.parent is None:
            o.location = (o.location - center) * scale
            o.scale = o.scale * scale
    bpy.context.view_layer.update()
    mn, mx = world_bounds(meshes)
    print(f"HERO_ANIM_SCALED bounds={(mx-mn).x:.3f}x{(mx-mn).y:.3f}x{(mx-mn).z:.3f}")

    tris = 0
    for o in meshes:
        o.data.calc_loop_triangles()
        tris += len(o.data.loop_triangles)
    print(f"HERO_ANIM_TRIS {tris}")

    for m in bpy.data.materials:
        if not m.use_nodes:
            continue
        for n in m.node_tree.nodes:
            if n.type == "BSDF_PRINCIPLED":
                for input_name in ("Base Color", "Metallic", "Roughness", "Normal"):
                    socket = n.inputs[input_name]
                    for link in list(socket.links):
                        m.node_tree.links.remove(link)
                n.inputs["Base Color"].default_value = (0.55, 0.57, 0.60, 1.0)
                n.inputs["Metallic"].default_value = 0.0
                n.inputs["Roughness"].default_value = 0.55

    print("HERO_ANIM_ACTIONS", [(a.name, tuple(round(v, 2) for v in a.frame_range)) for a in bpy.data.actions])
    for a in arms:
        print("HERO_ANIM_BONES", a.name, len(a.data.bones))

    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes + arms:
        o.select_set(True)
    bpy.context.view_layer.objects.active = arms[0] if arms else meshes[0]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=OUT, export_format="GLB", use_selection=True,
        export_apply=False, export_yup=True, export_materials="EXPORT",
        export_animations=True, export_animation_mode="ACTIONS",
        export_nla_strips=False, export_optimize_animation_size=False,
        export_frame_range=True)
    print(f"HERO_ANIM_EXPORT {OUT} {os.path.getsize(OUT)} bytes")


if __name__ == "__main__":
    main()
