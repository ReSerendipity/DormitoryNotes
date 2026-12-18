"""WO-10b 人群 v4：用主角 v4 全身模型（Tripo 图生 3D + 绑骨）做静态人群。

blender -b --factory-startup -P art/tools/build_crowd_v4.py

- 与 v3 的差别：v4 自带全身（有腿），不再拼程序化裤腿
- 取静止姿态（不带动画）→ 烘 basecolor 到顶点色 → 减到 1.6 万三角面
- 单材质 + 顶点色，16k 静态网格；引擎侧按序号错开朝向/身高/色调
"""
import os

import bpy
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "assets", "art", "raw", "ai_hero_v4_rigged.fbx")
TEX = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v4_basecolor.jpg")
OUT = os.path.join(ROOT, "assets", "art", "models", "nature", "crowd_v4.glb")
TARGET_TRIS = 16_000
HEIGHT = 1.70


def world_bounds(objs):
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            mn.x, mn.y, mn.z = min(mn.x, p.x), min(mn.y, p.y), min(mn.z, p.z)
            mx.x, mx.y, mx.z = max(mx.x, p.x), max(mx.y, p.y), max(mx.z, p.z)
    return mn, mx


def count_tris(objs):
    total = 0
    for o in objs:
        o.data.calc_loop_triangles()
        total += len(o.data.loop_triangles)
    return total


def ensure_attr(obj):
    me = obj.data
    attr = me.color_attributes.get("Col")
    if attr is None:
        attr = me.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="CORNER")
    return attr


def bake_texture_colors(obj, image):
    me = obj.data
    width, height = image.size
    pixels = [0.0] * (width * height * 4)
    image.pixels.foreach_get(pixels)
    attr = ensure_attr(obj)
    uv_data = me.uv_layers.active.data
    for loop_index in range(len(me.loops)):
        uv = uv_data[loop_index].uv
        x = min(max(int(uv.x % 1.0 * width), 0), width - 1)
        y = min(max(int(uv.y % 1.0 * height), 0), height - 1)
        base = (y * width + x) * 4
        attr.data[loop_index].color = (pixels[base], pixels[base + 1], pixels[base + 2], 1.0)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC)
    scene = bpy.context.scene
    meshes = [o for o in scene.objects if o.type == "MESH"]
    arms = [o for o in scene.objects if o.type == "ARMATURE"]
    if not meshes or not arms:
        raise SystemExit("CROWD4_FAIL rig missing")
    body, arm = meshes[0], arms[0]

    mn, mx = world_bounds([body])
    scale = HEIGHT / max(mx.z - mn.z, 1e-6)
    arm.scale = arm.scale * scale
    bpy.context.view_layer.update()

    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    for mod in list(body.modifiers):
        if mod.type == "ARMATURE":
            bpy.ops.object.modifier_apply(modifier=mod.name)
    world = body.matrix_world.copy()
    body.parent = None
    body.matrix_world = world
    for o in arms:
        bpy.data.objects.remove(o, do_unlink=True)

    mn, mx = world_bounds([body])
    moved = body.matrix_world.copy()
    moved.translation.z += -mn.z
    body.matrix_world = moved
    bpy.context.view_layer.update()
    mn, mx = world_bounds([body])
    print(f"CROWD4_BODY z={mn.z:.3f}..{mx.z:.3f} tris={count_tris([body])}")

    image = bpy.data.images.load(TEX)
    image.scale(1024, 1024)
    bake_texture_colors(body, image)
    print("CROWD4_COLORS baked from", os.path.basename(TEX))

    tris = count_tris([body])
    if tris > TARGET_TRIS:
        mod = body.modifiers.new("CrowdDecimate", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = TARGET_TRIS / float(tris)
        mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.modifier_apply(modifier=mod.name)
        print(f"CROWD4_TRIS after={count_tris([body])} ratio={mod.ratio:.4f}")

    mat = bpy.data.materials.new("CrowdV4Body")
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    vcol = mat.node_tree.nodes.new("ShaderNodeVertexColor")
    vcol.layer_name = "Col"
    mat.node_tree.links.new(vcol.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.85
    body.data.materials.clear()
    body.data.materials.append(mat)
    for poly in body.data.polygons:
        poly.material_index = 0

    mn, mx = world_bounds([body])
    print(f"CROWD4_BOUNDS {(mx - mn).x:.3f}x{(mx - mn).y:.3f}x{(mx - mn).z:.3f} "
          f"z={mn.z:.3f} verts={len(body.data.vertices)}")

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.export_scene.gltf(
        filepath=OUT, export_format="GLB", use_selection=True,
        export_apply=True, export_yup=True, export_materials="EXPORT")
    print(f"CROWD4_EXPORT {OUT} {os.path.getsize(OUT)} bytes")


if __name__ == "__main__":
    main()
