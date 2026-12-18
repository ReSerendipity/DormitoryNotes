"""WO-10 人群 v3：用主角 v3 半身模型（Tripo 只出了腰以上）+ 程序化裤腿/球鞋，
拼成 ~1.7m 全身静态学生，贴图烘成顶点色后减面到 1.6 万三角面。

blender -b --factory-startup -P art/tools/build_crowd_v3.py

- 半身模型缩到 0.85m（腰线 0.85m、头顶 1.70m），腿 0.85m，整体 1.70m、脚底 z=0
- 贴图采样 basecolor_v2 → COLOR_0（FLOAT_COLOR/CORNER，线性空间，避免 4K 贴图解码坑）
- 单材质 + 顶点色，16k tris 静态网格（人群按相位/朝向错开，不带动画）
- 朝 -X（Tripo rig 的正面；与主角 GLB 一致，引擎侧转 270° 对齐前向）
"""
import math
import os

import bpy
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "assets", "art", "raw", "ai_hero_v3_rigged.fbx")
TEX = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v3_basecolor_v2.jpg")
OUT = os.path.join(ROOT, "assets", "art", "models", "nature", "crowd_v3.glb")
TARGET_TRIS = 16_000
BUST_HEIGHT = 0.85
TOTAL_HEIGHT = 1.70
LEG_X = 0.088
TROUSER = (0.055, 0.06, 0.095)
SHOE = (0.82, 0.82, 0.80)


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


def fill_color(obj, rgb):
    attr = ensure_attr(obj)
    color = (rgb[0], rgb[1], rgb[2], 1.0)
    for i in range(len(attr.data)):
        attr.data[i].color = color


def bake_texture_colors(obj, image):
    me = obj.data
    width, height = image.size
    pixels = [0.0] * (width * height * 4)
    image.pixels.foreach_get(pixels)
    attr = ensure_attr(obj)
    uv_data = me.uv_layers.active.data
    for loop_index, loop in enumerate(me.loops):
        uv = uv_data[loop_index].uv
        x = min(max(int(uv.x % 1.0 * width), 0), width - 1)
        y = min(max(int(uv.y % 1.0 * height), 0), height - 1)
        base = (y * width + x) * 4
        attr.data[loop_index].color = (pixels[base], pixels[base + 1], pixels[base + 2], 1.0)


def add_leg(name, x, color):
    bpy.ops.mesh.primitive_cone_add(vertices=14, radius1=0.052, radius2=0.088,
                                    depth=BUST_HEIGHT - 0.02, location=(x, 0.0, 0.06 + (BUST_HEIGHT - 0.02) / 2))
    leg = bpy.context.active_object
    leg.name = name
    fill_color(leg, color)
    return leg


def add_shoe(name, x, color):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(x - 0.045, 0.0, 0.042))
    shoe = bpy.context.active_object
    shoe.name = name
    shoe.scale = (0.25, 0.105, 0.084)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    fill_color(shoe, color)
    return shoe


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC)
    scene = bpy.context.scene
    meshes = [o for o in scene.objects if o.type == "MESH"]
    arms = [o for o in scene.objects if o.type == "ARMATURE"]
    if not meshes or not arms:
        raise SystemExit("CROWD_FAIL rig missing")
    bust, arm = meshes[0], arms[0]

    mn, mx = world_bounds([bust])
    scale = BUST_HEIGHT / max(mx.z - mn.z, 1e-6)
    arm.scale = arm.scale * scale
    bpy.context.view_layer.update()

    bpy.context.view_layer.objects.active = bust
    bust.select_set(True)
    for mod in list(bust.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)
    world = bust.matrix_world.copy()
    bust.parent = None
    bust.matrix_world = world
    for o in arms:
        bpy.data.objects.remove(o, do_unlink=True)

    mn, mx = world_bounds([bust])
    moved = bust.matrix_world.copy()
    moved.translation.z += TOTAL_HEIGHT - BUST_HEIGHT - mn.z
    bust.matrix_world = moved
    bpy.context.view_layer.update()
    mn, mx = world_bounds([bust])
    print(f"CROWD_BUST z={mn.z:.3f}..{mx.z:.3f} tris={count_tris([bust])}")

    image = bpy.data.images.load(TEX)
    image.scale(1024, 1024)
    bake_texture_colors(bust, image)
    print("CROWD_COLORS baked from", os.path.basename(TEX))

    parts = [bust]
    for side, x in (("L", -LEG_X), ("R", LEG_X)):
        parts.append(add_leg("Leg" + side, x, TROUSER))
        parts.append(add_shoe("Shoe" + side, x, SHOE))

    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = bust
    bpy.ops.object.join()
    body = bpy.context.active_object
    body.name = "CrowdV3"

    tris = count_tris([body])
    print(f"CROWD_TRIS merged={tris}")
    if tris > TARGET_TRIS:
        mod = body.modifiers.new("CrowdDecimate", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = TARGET_TRIS / float(tris)
        mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.modifier_apply(modifier=mod.name)
        print(f"CROWD_TRIS after={count_tris([body])} ratio={mod.ratio:.3f}")

    mat = bpy.data.materials.new("CrowdV3Body")
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    vcol = nodes.new("ShaderNodeVertexColor")
    vcol.layer_name = "Col"
    mat.node_tree.links.new(vcol.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.85
    body.data.materials.clear()
    body.data.materials.append(mat)
    for poly in body.data.polygons:
        poly.material_index = 0

    mn, mx = world_bounds([body])
    print(f"CROWD_BOUNDS {(mx - mn).x:.3f}x{(mx - mn).y:.3f}x{(mx - mn).z:.3f} "
          f"z={mn.z:.3f} verts={len(body.data.vertices)}")

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.export_scene.gltf(
        filepath=OUT, export_format="GLB", use_selection=True,
        export_apply=True, export_yup=True, export_materials="EXPORT")
    print(f"CROWD_EXPORT {OUT} {os.path.getsize(OUT)} bytes")


if __name__ == "__main__":
    main()
