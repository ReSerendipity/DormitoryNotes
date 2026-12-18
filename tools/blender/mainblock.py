"""M2b 主教学楼地标（5 层 / 18m，纯视觉背景楼）
blender -b -P tools/blender/mainblock.py
输出 assets/art/mainblock_campus.glb（不烘贴图，引擎侧用共享材质）
坐标：Z 向上，双面开窗（不依赖朝向），原点在楼体中心地面。
"""
import bpy, os, math

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "assets", "art", "mainblock_campus.glb")

W, D, H = 64.0, 14.0, 28.8
BAYS, FLOORS = 14, 8
FLOOR_H = 3.6


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, rgb, rough=0.7, metallic=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metallic
    return m


def box(name, size, loc, material, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        bm = o.modifiers.new("bev", 'BEVEL')
        bm.width, bm.segments, bm.limit_method = bevel, 2, 'ANGLE'
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=bm.name)
    o.data.materials.append(material)
    o.select_set(False)
    return o


def cyl(name, height, dia, loc, material, rot=(90, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(radius=dia / 2, depth=height, location=loc, vertices=24)
    o = bpy.context.active_object
    o.name = name
    o.rotation_euler = (math.radians(rot[0]), math.radians(rot[1]), math.radians(rot[2]))
    o.data.materials.append(material)
    o.select_set(False)
    return o


def build():
    wall = mat("MB_Wall", (0.74, 0.72, 0.67), 0.82)
    trim = mat("MB_Trim", (0.62, 0.60, 0.56), 0.75)
    glass = mat("MB_Glass", (0.11, 0.14, 0.16), 0.28, 0.35)
    dial = mat("MB_Dial", (0.93, 0.92, 0.88), 0.55)
    ink = mat("MB_Ink", (0.09, 0.09, 0.09), 0.6)

    parts = [
        box("Wall", (W, D, H), (0, 0, H / 2), wall, 0.04),
        # 屋顶压顶 + 女儿墙
        box("RoofCap", (W + 1.2, D + 1.2, 0.5), (0, 0, H + 0.25), trim, 0.02),
        box("ParapetF", (W + 1.2, 0.30, 0.9), (0, D / 2 + 0.45, H + 0.45), wall),
        box("ParapetB", (W + 1.2, 0.30, 0.9), (0, -D / 2 - 0.45, H + 0.45), wall),
    ]

    # 楼层线脚（双面 + 侧面环通）
    for f in range(1, FLOORS):
        z = f * FLOOR_H
        parts.append(box(f"Band{f}", (W + 0.5, D + 0.5, 0.22), (0, 0, z), trim))

    # 竖向壁柱：15 道 × 双面
    bay_w = W / BAYS
    for i in range(BAYS + 1):
        x = -W / 2 + i * bay_w
        for s in (1, -1):
            parts.append(box(f"Pil{i}_{s}", (0.40, 0.26, H), (x, s * (D / 2 + 0.13), H / 2), trim))

    # 窗：双面 14×5
    for s in (1, -1):
        y = s * (D / 2 + 0.06)
        for f in range(FLOORS):
            wz = f * FLOOR_H + 1.75
            for i in range(BAYS):
                x = -W / 2 + (i + 0.5) * bay_w
                parts.append(box(f"Glass_{f}_{i}_{s}", (1.85, 0.07, 1.95), (x, y, wz), glass))
                # 窗框 4 条 + 中挺
                parts.append(box(f"WTop_{f}_{i}_{s}", (2.05, 0.12, 0.12), (x, y + 0.03 * s, wz + 1.02), trim))
                parts.append(box(f"WBot_{f}_{i}_{s}", (2.05, 0.14, 0.12), (x, y + 0.05 * s, wz - 1.02), trim))
                parts.append(box(f"WL_{f}_{i}_{s}", (0.12, 0.12, 2.05), (x - 1.0, y + 0.03 * s, wz), trim))
                parts.append(box(f"WR_{f}_{i}_{s}", (0.12, 0.12, 2.05), (x + 1.0, y + 0.03 * s, wz), trim))
                parts.append(box(f"WM_{f}_{i}_{s}", (0.07, 0.09, 1.95), (x, y + 0.04 * s, wz), trim))

    # 中央门厅 + 雨棚（双面）
    for s in (1, -1):
        y = s * (D / 2 + 0.1)
        parts.append(box(f"Door_{s}", (5.2, 0.10, 3.0), (0, y, 1.5), glass))
        parts.append(box(f"DoorFrame_{s}", (5.8, 0.16, 0.22), (0, y + 0.05 * s, 3.1), trim))
        parts.append(box(f"Canopy_{s}", (7.0, 1.9, 0.20), (0, s * (D / 2 + 1.0), 3.55), trim))

    # 屋顶钟楼（4×4.4×4）+ 双面表盘
    tower_z = H + 2.0
    parts += [box("ClockTower", (4.2, 3.6, 4.0), (0, 0, tower_z), wall, 0.03),
              box("ClockCap", (4.8, 4.2, 0.24), (0, 0, tower_z + 2.12), trim)]
    for s in (1, -1):
        y = s * 1.81
        parts.append(cyl(f"ClockBack_{s}", 0.06, 2.4, (0, y + 0.03 * s, tower_z), ink))
        parts.append(cyl(f"ClockFace_{s}", 0.06, 2.1, (0, y + 0.06 * s, tower_z), dial))
        parts.append(box(f"HandH_{s}", (0.10, 0.04, 0.80), (0, y + 0.10 * s, tower_z + 0.26), ink))
        parts.append(box(f"HandM_{s}", (0.07, 0.04, 1.15), (0.07, y + 0.10 * s, tower_z + 0.06), ink))

    body = []
    for o in parts:
        body.append(o)

    # 合并 + UV（引擎侧覆盖材质，UV 只要不报错）
    bpy.ops.object.select_all(action='DESELECT')
    for o in body:
        o.select_set(True)
    bpy.context.view_layer.objects.active = body[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = "MainBlockP26"
    obj.data.calc_loop_triangles()

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', use_selection=True,
                              export_apply=True, export_yup=True, export_materials='EXPORT')
    print("EXPORTED", os.path.getsize(OUT), "TRIS", len(obj.data.loop_triangles))


if __name__ == "__main__":
    reset()
    build()
