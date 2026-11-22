# M3-MVP 参数化角色（纯 Blender 自建，零外部资产）
# 用法：blender -b -P tools/blender/char_mvp.py
# 产出：assets/art/avatar_mvp.glb + reports/char/mvp-front|side|back.png
#
# 设计：节点式角色（Empties 作为关节），每个肢体是独立 mesh，
# 引擎侧按节点名做摆臂/摆腿，不需要骨骼与动画剪辑。
import bpy, bmesh, math, os
from mathutils import Vector, Euler, Matrix

REPO = r"C:\Users\user\repo\DormitoryNotes"
OUT_GLB = os.path.join(REPO, "assets", "art", "avatar_mvp.glb")
PREVIEW_DIR = os.path.join(REPO, "reports", "char")

# ---------- 基础工具 ----------
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'

def mat(name, rgb, rough=0.65, metal=0.0):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    m.diffuse_color = (*rgb, 1.0)
    return m

def assign(obj, material):
    obj.data.materials.clear()
    obj.data.materials.append(material)

def smooth(obj, angle=0.70):
    for p in obj.data.polygons:
        p.use_smooth = True
    # Blender 4.1+ 用 modifier 做角度平滑；失败则退回全平滑
    try:
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.shade_auto_smooth(angle=angle)
    except Exception:
        pass

def bevel(obj, width=0.015, segments=2):
    b = obj.modifiers.new("Bevel", 'BEVEL')
    b.width = width
    b.segments = segments
    b.limit_method = 'ANGLE'
    b.angle_limit = math.radians(50)

def sphere(name, loc, scale, material, seg=28, ring=18):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=ring, radius=1.0, location=loc)
    o = bpy.context.object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(o, material)
    smooth(o, 1.1)
    return o

def box(name, loc, size, material, bev=0.02, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    o = bpy.context.object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.rotation_euler = Euler(rot, 'XYZ')
    assign(o, material)
    if bev > 0:
        bevel(o, bev, 2)
    smooth(o, 0.62)
    return o

def limb(name, loc, top_r, bot_r, length, material):
    """关节原点在顶端，几何向下垂；返回 (pivot_empty, mesh)"""
    bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=top_r, radius2=bot_r, depth=length, location=(0, 0, 0))
    o = bpy.context.object
    o.name = name + "_Mesh"
    # 顶点整体下移 length/2，使顶端位于原点
    for v in o.data.vertices:
        v.co.z -= length / 2
    assign(o, material)
    bevel(o, 0.018, 3)
    smooth(o, 0.9)

    bpy.ops.object.empty_add(type='PLAIN_AXES', location=loc)
    pivot = bpy.context.object
    pivot.name = name
    pivot.empty_display_size = 0.05
    o.parent = pivot
    o.matrix_parent_inverse = Matrix.Identity(4)
    return pivot, o

def hair_card(name, loc, w_top, w_bot, length, material, rot=(0, 0, 0), thick=0.006):
    """一片发片：上宽下窄的薄板，原点在顶部中心，向下垂。"""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    verts = [
        bm.verts.new((-w_top / 2, 0, 0)),
        bm.verts.new((w_top / 2, 0, 0)),
        bm.verts.new((w_bot / 2, 0, -length)),
        bm.verts.new((-w_bot / 2, 0, -length)),
    ]
    bm.faces.new(verts)
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    o.location = loc
    o.rotation_euler = Euler(rot, 'XYZ')
    assign(o, material)
    sol = o.modifiers.new("Solidify", 'SOLIDIFY')
    sol.thickness = thick
    bevel(o, 0.004, 1)
    smooth(o, 0.9)
    return o

# ---------- 角色 ----------
def build():
    reset()
    skin = mat("MvpSkin", (0.78, 0.60, 0.50), 0.55)
    jacket = mat("MvpJacket", (0.72, 0.72, 0.70), 0.78)
    navy = mat("MvpNavy", (0.075, 0.09, 0.14), 0.72)
    navy2 = mat("MvpNavy2", (0.05, 0.06, 0.10), 0.66)
    white = mat("MvpWhite", (0.86, 0.86, 0.84), 0.55)
    hair = mat("MvpHair", (0.045, 0.038, 0.036), 0.48)
    hairwarm = mat("MvpHairWarm", (0.13, 0.085, 0.065), 0.50)
    bag = mat("MvpBag", (0.055, 0.065, 0.09), 0.80)
    rubber = mat("MvpRubber", (0.90, 0.90, 0.88), 0.62)

    root = bpy.data.objects.new("AvatarRoot", None)
    bpy.context.collection.objects.link(root)
    root.empty_display_size = 0.1

    # 躯干：肩 1.245 / 腰 0.90 / 下摆 0.735
    torso = box("Torso", (0, 0, 0.99), (0.40, 0.24, 0.51), jacket, 0.05)
    torso.parent = root
    box("JacketHem", (0, 0, 0.755), (0.41, 0.245, 0.055), navy, 0.02).parent = root
    box("Collar", (0, 0, 1.255), (0.235, 0.19, 0.05), navy, 0.025).parent = root
    box("Zip", (0, -0.126, 1.00), (0.012, 0.008, 0.46), white, 0.003).parent = root
    box("Shoulder", (0, 0, 1.225), (0.445, 0.245, 0.075), navy, 0.035).parent = root
    # 白滚边：下摆、袖口由臂节点带
    box("HemPiping", (0, 0, 0.792), (0.415, 0.248, 0.012), white, 0.004).parent = root

    # 腿：髋 0.80 → 踝 0.08
    for side, sx in (("LegL", -0.105), ("LegR", 0.105)):
        pivot, mesh = limb(side, (sx, 0, 0.80), 0.098, 0.066, 0.72, navy)
        pivot.parent = root
        pivot.matrix_parent_inverse = root.matrix_world.inverted()
        # 白侧条
        s = box(side + "_Stripe", (0, 0, 0), (0.012, 0.005, 0.68), white, 0.002)
        s.parent = mesh
        s.location = (0.095 if sx > 0 else -0.095, -0.004, -0.36)
        # 鞋
        shoe = box(side + "_Shoe", (sx, -0.035, 0.045), (0.125, 0.25, 0.085), rubber, 0.03)
        shoe.parent = root
        box(side + "_ShoeSole", (sx, -0.035, 0.012), (0.13, 0.255, 0.024), white, 0.008).parent = root

    # 臂：肩 1.215 → 腕 0.71
    for side, sx in (("ArmL", -0.245), ("ArmR", 0.245)):
        pivot, mesh = limb(side, (sx, 0, 1.215), 0.072, 0.050, 0.50, navy)
        pivot.parent = root
        pivot.matrix_parent_inverse = root.matrix_world.inverted()
        cuff = box(side + "_Cuff", (0, 0, 0), (0.115, 0.115, 0.055), white, 0.01)
        cuff.parent = mesh
        cuff.location = (0, 0, -0.465)

    # 颈 + 头
    box("Neck", (0, 0, 1.335), (0.085, 0.09, 0.09), skin, 0.012).parent = root
    head = sphere("Head", (0, 0, 1.455), (0.112, 0.128, 0.108), skin, 30, 20)
    head.parent = root
    # 头（脸）略窄，加下颌
    sphere("Jaw", (0, -0.012, 1.405), (0.082, 0.092, 0.075), skin, 24, 16).parent = root

    # 头发：直筒 bob 体积（底边齐下颌）+ 顶盖 + 环向发片
    bpy.ops.mesh.primitive_cone_add(vertices=28, radius1=0.124, radius2=0.120, depth=0.195,
                                    location=(0, 0.018, 1.418))
    bob = bpy.context.object
    bob.name = "HairVolume"
    assign(bob, hair)
    bevel(bob, 0.032, 3)
    smooth(bob, 0.9)
    bob.parent = root
    sphere("HairCap", (0, 0.004, 1.512), (0.122, 0.104, 0.104), hair, 28, 18).parent = root
    # 两片鬓发贴在耳侧，长度到下颌，不做外突
    for i, sx in enumerate((-1, 1)):
        card = hair_card(f"HairLock{i}", (sx * 0.118, 0.020, 1.492), 0.048, 0.028, 0.155, hair,
                         rot=(0, sx * 0.10, 0))
        card.parent = root

    # 双肩包（比躯干窄，露出校服两侧）
    box("Bag", (0, 0.205, 0.965), (0.305, 0.210, 0.47), bag, 0.055).parent = root
    box("BagLid", (0, 0.205, 1.185), (0.320, 0.220, 0.070), bag, 0.03).parent = root
    box("BagPocket", (0, 0.315, 0.885), (0.225, 0.068, 0.225), bag, 0.035).parent = root
    box("BagPocketLip", (0, 0.322, 0.995), (0.235, 0.046, 0.032), navy2, 0.012).parent = root
    box("BagSideL", (-0.172, 0.19, 0.865), (0.065, 0.145, 0.195), bag, 0.03).parent = root
    box("BagSideR", (0.172, 0.19, 0.865), (0.065, 0.145, 0.195), bag, 0.03).parent = root
    for sx in (-0.115, 0.115):
        box("BagStrap" + ("L" if sx < 0 else "R"), (sx, -0.128, 1.06),
            (0.055, 0.035, 0.36), navy2, 0.012).parent = root
        box("BagStrapTop" + ("L" if sx < 0 else "R"), (sx, 0.06, 1.255),
            (0.055, 0.22, 0.055), navy2, 0.012).parent = root

    return root

def export(root):
    os.makedirs(os.path.dirname(OUT_GLB), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    root.select_set(True)
    for child in root.children_recursive:
        child.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.gltf(filepath=OUT_GLB, export_format='GLB',
                              use_selection=True, export_apply=True,
                              export_yup=True, export_cameras=False,
                              export_lights=False)

def preview():
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x = 512
    scene.render.resolution_y = 768
    scene.render.film_transparent = False
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    bpy.context.collection.objects.link(cam)
    scene.camera = cam

    for name, loc, rot in [("front", (0, -3.2, 1.1), (math.radians(85), 0, 0)),
                           ("side", (3.2, 0, 1.1), (math.radians(85), 0, math.radians(90))),
                           ("back", (0, 3.2, 1.1), (math.radians(85), 0, math.radians(180)))]:
        cam.location = loc
        cam.rotation_euler = Euler(rot, 'XYZ')
        scene.render.filepath = os.path.join(PREVIEW_DIR, f"mvp-{name}.png")
        bpy.ops.render.render(write_still=True)

if __name__ == "__main__":
    root = build()
    export(root)
    preview()
    print("MVP_CHAR_EXPORTED", OUT_GLB)
