"""WO-07 树 kit v2：用 CC0 树皮/叶图集生成 3 种近景树 + 枯树。

blender -b --factory-startup -P art/tools/build_tree.py
输出 assets/art/models/nature/tree_{plane,pine,bush,dead}_v2.glb（内嵌占位材质，
引擎侧统一换成共享树皮/树叶材质；树叶卡 UV 为 0..1，供叶图集采样）。

单位：m；pivot 在树干底面中心；+Y up（glTF）；正面无要求。
"""
import math
import os
import random

import bpy
from mathutils import Euler, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT_DIR = os.path.join(ROOT, "assets", "art", "models", "nature")


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, color, rough=0.9):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1.0)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = 0.0
    return m


def cone_between(name, p1, p2, r1, r2, verts, mat):
    p1, p2 = Vector(p1), Vector(p2)
    d = p2 - p1
    length = max(d.length, 1e-4)
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2,
                                    depth=length, location=(p1 + p2) * 0.5)
    o = bpy.context.active_object
    o.name = name
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = d.to_track_quat("Z", "Y")
    o.data.materials.append(mat)
    return o


def leaf_card(name, loc, size, rot, mat):
    bpy.ops.mesh.primitive_plane_add(size=1.0, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = (size * random.uniform(0.85, 1.15), size, size)
    o.rotation_euler = Euler(rot, "XYZ")
    o.data.materials.append(mat)
    return o


def join(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    return o


def export(obj, stem):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    path = os.path.join(OUT_DIR, stem + ".glb")
    os.makedirs(OUT_DIR, exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", use_selection=True,
                              export_apply=True, export_yup=True, export_materials="EXPORT")
    obj.data.calc_loop_triangles()
    print(f"TREE_EXPORT {stem} {os.path.getsize(path)} tris={len(obj.data.loop_triangles)}")
    return path


def plane_tree(bark, leaf):
    random.seed(7)
    parts = [cone_between("trunk", (0, 0, 0), (0.10, 6.2, 0), 0.28, 0.13, 10, bark)]
    # 主枝：从 3.0–5.0m 向树冠四个方向伸
    for i, (ang, y0, y1, r) in enumerate((
            (25, 3.1, 4.9, 0.10), (115, 3.5, 5.3, 0.09),
            (205, 3.3, 5.0, 0.10), (295, 3.8, 5.4, 0.08))):
        rad = math.radians(ang)
        end = (math.cos(rad) * 1.75, y1, math.sin(rad) * 1.75)
        parts.append(cone_between(f"branch{i}", (0, y0, 0), end, r, 0.025, 7, bark))
    # 树冠：三层椭球簇 + 小叶片（200 张，叶片 0.45–0.85m，冠内留空隙）
    for i in range(200):
        layer = i % 3
        cy = 4.2 + layer * 0.80 + random.uniform(-0.45, 0.45)
        rr = (2.60 - layer * 0.38) * math.sqrt(random.random())
        ang = random.uniform(0, math.tau)
        loc = (math.cos(ang) * rr, cy, math.sin(ang) * rr * 0.85)
        rot = (random.uniform(-1.3, 1.3), random.uniform(0, math.tau),
               random.uniform(-0.9, 0.9))
        parts.append(leaf_card(f"leaf{i}", loc, random.uniform(0.45, 0.85), rot, leaf))
    return join(parts, "tree_plane_v2")


def pine_tree(bark, leaf):
    random.seed(11)
    parts = [cone_between("trunk", (0, 0, 0), (0, 7.2, 0), 0.20, 0.08, 9, bark)]
    # 四层锥形针叶层；每层用叶卡从中心向外散开
    for layer in range(4):
        base_y = 2.3 + layer * 1.25
        radius = 1.85 - layer * 0.35
        for i in range(45):
            ang = random.uniform(0, math.tau)
            rr = radius * math.sqrt(random.random())
            loc = (math.cos(ang) * rr, base_y + random.uniform(-0.25, 0.45),
                   math.sin(ang) * rr)
            rot = (random.uniform(-1.4, 1.4), random.uniform(0, math.tau),
                   random.uniform(-0.9, 0.9))
            parts.append(leaf_card(f"pine{layer}_{i}", loc,
                                   random.uniform(0.35, 0.65), rot, leaf))
    return join(parts, "tree_pine_v2")


def bush(bark, leaf):
    random.seed(23)
    parts = []
    for i in range(45):
        ang = random.uniform(0, math.tau)
        rr = random.uniform(0, 0.80)
        loc = (math.cos(ang) * rr, random.uniform(0.18, 1.15), math.sin(ang) * rr)
        rot = (random.uniform(-1.3, 1.3), random.uniform(0, math.tau),
               random.uniform(-0.9, 0.9))
        parts.append(leaf_card(f"bush{i}", loc, random.uniform(0.30, 0.55), rot, leaf))
    return join(parts, "bush_v2")


def dead_tree(bark, leaf):
    random.seed(31)
    parts = [cone_between("trunk", (0, 0, 0), (0.12, 4.8, 0), 0.22, 0.08, 9, bark)]
    for i, (ang, y, r, reach) in enumerate((
            (20, 2.6, 0.075, 1.4), (95, 3.1, 0.065, 1.2),
            (170, 2.2, 0.080, 1.5), (250, 3.4, 0.060, 1.0),
            (320, 4.0, 0.050, 0.9))):
        rad = math.radians(ang)
        p1 = (0.0, y, 0.0)
        p2 = (math.cos(rad) * reach, y + random.uniform(0.8, 1.6),
              math.sin(rad) * reach)
        parts.append(cone_between(f"dead{i}", p1, p2, r, 0.012, 6, bark))
    return join(parts, "tree_dead_v2")


def main():
    reset()
    bark = make_mat("bark", (0.20, 0.16, 0.12), 0.95)
    leaf = make_mat("leaf", (0.20, 0.30, 0.14), 0.85)
    for obj, stem in ((plane_tree(bark, leaf), "tree_plane_v2"),
                      (pine_tree(bark, leaf), "tree_pine_v2"),
                      (bush(bark, leaf), "bush_v2"),
                      (dead_tree(bark, leaf), "tree_dead_v2")):
        export(obj, stem)


if __name__ == "__main__":
    main()
