import bpy, bmesh, math, os, json, struct, time
import numpy as np
from mathutils import Vector, Euler, Matrix, Quaternion

REPO = r"C:\Users\user\repo\DormitoryNotes"
OUT_GLB = os.path.join(REPO, "assets", "art", "avatar_mvp.glb")
PREVIEW_DIR = os.path.join(REPO, "reports", "char")
TEX_DIR = os.path.join(REPO, "assets", "art", "avatar")
ROUND = int(os.environ.get("CHAR_ROUND", "8"))
HEIGHT = 1.62
BASE_HEIGHT, BASE_HEAD_WIDTH = 1.62, 0.23
BASE_BAG_SIZE, BASE_BAG_Y, BASE_BAG_BOTTOM = (0.375, 0.21, 0.465), 0.207, 0.724
SHOULDER_WIDTH = 0.44
WAIST_WIDTH = 0.28
HEAD_WIDTH = 0.23
BAG_WIDTH, BAG_DEPTH, BAG_HEIGHT = 0.375, 0.21, 0.465
BAG_Y, BAG_BOTTOM = 0.207, 0.724
HAIR_CARD_COUNT, BANG_CARD_COUNT = 28, 8
TEXTURE_SIZE, ALPHA_CUTOFF = 1024, 0.5
HIP_X, HIP_Z, SHOULDER_X, SHOULDER_Z = 0.105, 0.80, 0.245, 1.215
LEG_LENGTH, ARM_LENGTH = 0.72, 0.50
HEAD_RINGS = [
    (1.348, 0.022, 0.040, -0.002), (1.359, 0.051, 0.066, -0.004),
    (1.381, 0.078, 0.085, -0.003), (1.414, 0.100, 0.100, 0.0),
    (1.454, 0.114, 0.111, 0.0), (1.487, 0.115, 0.117, 0.002),
    (1.527, 0.108, 0.113, 0.004), (1.563, 0.087, 0.096, 0.007),
    (1.591, 0.051, 0.060, 0.010), (1.601, 0.008, 0.011, 0.010),
]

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

def mesh_object(name, vertices, faces, material, uv=None):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    assign(obj, material)
    smooth(obj)
    layer = mesh.uv_layers.new(name="UVMap")
    for face in mesh.polygons:
        for index in face.loop_indices:
            vertex = mesh.loops[index].vertex_index
            co = mesh.vertices[vertex].co
            layer.data[index].uv = uv[vertex] if uv is not None else (co.x * 2 + co.y, co.z * 2)
    return obj


def loft(name, rings, material, segments=24, power=1.0, folds=0.0):
    vertices, uv, faces = [], [], []
    for j, (z, rx, ry, cy) in enumerate(rings):
        for i in range(segments):
            a = i * math.tau / segments
            c, s = math.cos(a), math.sin(a)
            ripple = 1 + folds * math.sin(a * 7 + j * 0.8)
            vertices.append((rx * math.copysign(abs(c) ** power, c) * ripple,
                             cy + ry * math.copysign(abs(s) ** power, s) * ripple, z))
            uv.append((i / segments, j / (len(rings) - 1)))
            if j:
                k, prev = j * segments + i, (i + 1) % segments
                faces.append((k - segments, j * segments - segments + prev, j * segments + prev, k))
    faces += [tuple(reversed(range(segments))), tuple(range(len(vertices) - segments, len(vertices)))]
    return mesh_object(name, vertices, faces, material, uv)


def tube(name, points, radius, material, segments=5):
    vertices, faces = [], []
    for i, point in enumerate(points):
        tangent = Vector(points[min(i + 1, len(points) - 1)]) - Vector(points[max(0, i - 1)])
        tangent.normalize()
        axis = Vector((0, 0, 1)) if abs(tangent.z) < 0.9 else Vector((1, 0, 0))
        u = tangent.cross(axis).normalized()
        v = tangent.cross(u).normalized()
        for j in range(segments):
            angle = math.tau * j / segments
            vertices.append(Vector(point) + radius * (u * math.cos(angle) + v * math.sin(angle)))
            if i:
                k = i * segments + j
                nxt = i * segments + (j + 1) % segments
                faces.append((k - segments, nxt - segments, nxt, k))
    faces += [tuple(reversed(range(segments))), tuple(range(len(vertices) - segments, len(vertices)))]
    return mesh_object(name, vertices, faces, material)


def ribbon(name, points, width, thickness, material):
    vertices, faces = [], []
    for i, point in enumerate(points):
        tangent = Vector(points[min(i + 1, len(points) - 1)]) - Vector(points[max(0, i - 1)])
        normal = Vector((0, -tangent.z, tangent.y)).normalized()
        for side, depth in [(-1, -1), (1, -1), (1, 1), (-1, 1)]:
            vertices.append(Vector(point) + Vector((side * width / 2, 0, 0)) + normal * depth * thickness / 2)
        if i:
            for j in range(4):
                k, nxt = i * 4 + j, i * 4 + (j + 1) % 4
                faces.append((k - 4, nxt - 4, nxt, k))
    faces += [(3, 2, 1, 0), tuple(range(len(vertices) - 4, len(vertices)))]
    return mesh_object(name, vertices, faces, material)


def curved_path(points, steps=3):
    result = []
    padded = [points[0], *points, points[-1]]
    for i in range(1, len(padded) - 2):
        p0, p1, p2, p3 = [Vector(p) for p in padded[i - 1:i + 3]]
        for j in range(steps):
            t = j / steps
            result.append(0.5 * ((2 * p1) + (-p0 + p2) * t +
                          (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t +
                          (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t))
    return result + [Vector(points[-1])]


def limb(name, loc, top_r, bot_r, length, material):
    cap_depth = 0.023 if name.startswith('Arm') else 0.140
    rings = [(0, top_r * 0.57, top_r * 0.66, 0), (-cap_depth, top_r, top_r, 0),
             (-length * 0.35, top_r * 0.89, top_r * 0.90, -0.003),
             (-length * 0.52, top_r * 0.83, top_r * 0.86, -0.008),
             (-length * 0.56, top_r * 0.88, top_r * 0.87, -0.007),
             (-length * 0.69, top_r * 0.77, top_r * 0.80, 0),
             (-length * 0.94, bot_r * 1.04, bot_r * 1.07, 0),
             (-length, bot_r, bot_r, 0)]
    obj = loft(name + "_Mesh", rings, material, 20, folds=0.016)
    pivot = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(pivot)
    pivot.location = loc
    pivot.empty_display_size = 0.05
    obj.parent = pivot
    obj.matrix_parent_inverse = Matrix.Identity(4)
    return pivot, obj


def make_textures():
    os.makedirs(TEX_DIR, exist_ok=True)
    n = TEXTURE_SIZE
    atlas_u, v = np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, n))
    variant = np.floor(np.minimum(atlas_u, 0.999999) * 4)
    u = atlas_u * 4 - variant
    drift = u + 0.020 * np.sin(v * 8 + u * 4 + variant * 1.3)
    strands = (0.5 + 0.5 * np.sin(drift * (78 + variant * 9) + np.sin(drift * 19 + variant) * 2)) ** 7
    clumps = (0.5 + 0.5 * np.sin(drift * 17 + v * 0.7 + variant * 2)) ** 5
    fine = np.sin(drift * 1360 + v * 2) * 0.0010
    warm = np.clip((0.30 - v) / 0.30, 0, 1)[..., None]
    base = np.array([0.080, 0.066, 0.057])
    tips = np.array([0.230, 0.142, 0.090])
    rgb = base * (1 - warm) + tips * warm
    rgb = np.clip(rgb + strands[..., None] * 0.050 + clumps[..., None] * 0.038 + fine[..., None], 0, 1)
    tip_line = 0.025 + 0.065 * (0.5 + 0.5 * np.sin(u * math.tau * 3 + 0.8 + variant)) + 0.022 * np.sin(u * 73)
    edge = 0.018 + 0.18 * np.clip((0.38 - v) / 0.38, 0, 1)
    alpha = ((u > edge) & (u < 1 - edge) & (v > tip_line)).astype(np.float32)
    rgba = np.concatenate((rgb, alpha[..., None]), axis=-1)
    normals = np.stack((-0.15 * np.cos(drift * (78 + variant * 9)) - 0.06 * np.cos(drift * 17 + variant),
                        0.015 * np.sin(v * 7 + u * 4), np.ones_like(u)), axis=-1)
    normals /= np.linalg.norm(normals, axis=-1, keepdims=True)
    normal_rgba = np.ones((n, n, 4), dtype=np.float32)
    normal_rgba[..., :3] = normals * 0.5 + 0.5
    rng = np.random.default_rng(22)
    weave = np.sin(atlas_u * math.tau * 256) * np.sin(v * math.tau * 256)
    rough = np.clip(0.825 + weave * 0.018 + rng.normal(0, 0.008, (n, n)), 0.78, 0.88)
    orm = np.ones((n, n, 4), dtype=np.float32)
    orm[..., 1], orm[..., 2] = rough, 0

    def save(name, data, color_space):
        image = bpy.data.images.new(name, width=n, height=n, alpha=True)
        image.colorspace_settings.name = color_space
        image.pixels.foreach_set(data.astype(np.float32).ravel())
        image.filepath_raw = os.path.join(TEX_DIR, name + ".png")
        image.file_format = 'PNG'
        image.save()
        path = image.filepath_raw
        bpy.data.images.remove(image)
        image = bpy.data.images.load(path, check_existing=False)
        image.colorspace_settings.name = color_space
        return image

    return (save("hair_atlas", rgba, 'sRGB'), save("cloth_orm", orm, 'Non-Color'),
            save("hair_normal", normal_rgba, 'Non-Color'))


def fabric(material, image):
    nodes, links = material.node_tree.nodes, material.node_tree.links
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = image
    channels = nodes.new("ShaderNodeSeparateColor")
    links.new(tex.outputs["Color"], channels.inputs["Color"])
    links.new(channels.outputs["Green"], nodes["Principled BSDF"].inputs["Roughness"])
    links.new(channels.outputs["Blue"], nodes["Principled BSDF"].inputs["Metallic"])
    return material


def masked_hair(image, normal_image):
    material = mat("MvpHairCards", (0.018, 0.012, 0.009), 0.78)
    material.surface_render_method = 'DITHERED'
    material.use_backface_culling = False
    nodes, links = material.node_tree.nodes, material.node_tree.links
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = image
    tex.extension = 'EXTEND'
    clip = nodes.new("ShaderNodeMath")
    clip.operation = 'GREATER_THAN'
    clip.inputs[1].default_value = ALPHA_CUTOFF
    links.new(tex.outputs["Alpha"], clip.inputs[0])
    links.new(clip.outputs[0], nodes["Principled BSDF"].inputs["Alpha"])
    links.new(tex.outputs["Color"], nodes["Principled BSDF"].inputs["Base Color"])
    normal_tex = nodes.new("ShaderNodeTexImage")
    normal_tex.image = normal_image
    normal_tex.extension = 'EXTEND'
    normal_map = nodes.new("ShaderNodeNormalMap")
    normal_map.inputs["Strength"].default_value = 0.75
    links.new(normal_tex.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], nodes["Principled BSDF"].inputs["Normal"])
    return material


def hair_card(name, angle, span, rows, material, phase=0):
    vertices, faces, uv = [], [], []
    columns = 4
    for j, (z, rx, ry) in enumerate(rows):
        t = j / (len(rows) - 1)
        for i in range(columns):
            u = i / (columns - 1)
            a = angle + (u - 0.5) * span + math.sin(t * 3.8 + phase) * 0.022
            radial = 1 + 0.004 * math.sin(u * math.pi)
            x = rx * math.sin(a) * radial
            y = 0.013 - ry * math.cos(a) * radial
            vertices.append((x, y, z - 0.002 * math.sin(u * math.pi) * t))
            uv.append(((u + int(phase) % 4) / 4, 1 - t))
            if i and j:
                k = j * columns + i
                faces.append((k - columns - 1, k - 1, k, k - columns))
    obj = mesh_object(name, vertices, faces, material, uv)
    normals = [Vector((x / 0.128 ** 2, (y - 0.013) / 0.140 ** 2,
                       max(-0.025, z - 1.48) / 0.142 ** 2)).normalized() for x, y, z in vertices]
    obj.data.normals_split_custom_set_from_vertices(normals)
    return obj


def face_y(x, z):
    rx = np.interp(z, [r[0] for r in HEAD_RINGS], [r[1] for r in HEAD_RINGS])
    ry = np.interp(z, [r[0] for r in HEAD_RINGS], [r[2] for r in HEAD_RINGS])
    cy = np.interp(z, [r[0] for r in HEAD_RINGS], [r[3] for r in HEAD_RINGS])
    return float(cy - ry * math.sqrt(max(0, 1 - (x / rx) ** 2)))

# ---------- 角色 ----------
def build():
    reset()
    height = BASE_HEIGHT
    bag_width, bag_depth, bag_height = BASE_BAG_SIZE
    bag_y, bag_bottom = BASE_BAG_Y, BASE_BAG_BOTTOM
    hair_image, cloth_image, hair_normal = make_textures()
    skin = mat("MvpSkin", (0.57, 0.365, 0.265), 0.72)
    jacket = fabric(mat("MvpJacket", (0.66, 0.68, 0.66), 0.82), cloth_image)
    navy = fabric(mat("MvpNavy", (0.024, 0.034, 0.057), 0.82), cloth_image)
    navy2 = fabric(mat("MvpNavy2", (0.014, 0.019, 0.032), 0.84), cloth_image)
    white = mat("MvpWhite", (0.79, 0.79, 0.74), 0.72)
    hair = mat("MvpHair", (0.009, 0.0065, 0.005), 0.78)
    cards = masked_hair(hair_image, hair_normal)
    bag = fabric(mat("MvpBag", (0.019, 0.026, 0.043), 0.83), cloth_image)
    rubber = mat("MvpRubber", (0.60, 0.63, 0.62), 0.82)
    lips = mat("MvpLips", (0.36, 0.155, 0.12), 0.76)
    stitch = fabric(mat("MvpStitch", (0.083, 0.095, 0.117), 0.83), cloth_image)

    root = bpy.data.objects.new("AvatarRoot", None)
    bpy.context.collection.objects.link(root)
    root.empty_display_size = 0.1

    torso_rings = [(0.753, 0.162, 0.104, 0), (0.785, 0.171, 0.112, 0),
                   (0.86, 0.156, 0.106, 0), (0.95, WAIST_WIDTH / 2, 0.098, 0),
                   (1.05, 0.169, 0.108, 0), (1.145, 0.196, 0.108, 0),
                   (1.202, SHOULDER_WIDTH / 2, 0.087, 0), (1.23, 0.187, 0.078, 0),
                   (1.252, 0.079, 0.066, 0)]
    torso = loft("Torso", torso_rings, jacket, 32, power=0.83, folds=0.009)
    torso.parent = root
    loft("JacketHem", [(0.735, 0.157, 0.101, 0), (0.749, 0.163, 0.106, 0),
                       (0.775, 0.169, 0.111, 0)], navy, 32, power=0.78).parent = root
    loft("HemPiping", [(0.777, 0.170, 0.113, 0), (0.782, 0.171, 0.114, 0)], white, 32, power=0.78).parent = root
    loft("Collar", [(1.235, 0.080, 0.068, 0), (1.249, 0.068, 0.059, 0),
                    (1.259, 0.053, 0.049, 0)], navy, 24).parent = root
    zip_points = [(0, -ry - 0.003, z) for z, rx, ry, cy in torso_rings]
    tube("Zip", zip_points, 0.0024, stitch).parent = root
    box("ZipPull", (0, -0.073, 1.236), (0.009, 0.004, 0.021), rubber, 0.002).parent = root
    for sign in (-1, 1):
        tube("ShoulderPiping" + str(sign), [(sign * 0.078, 0.063, 1.250),
             (sign * 0.147, 0.072, 1.228), (sign * 0.192, 0.054, 1.206)], 0.0025, white).parent = root
        tube("JacketPocket" + str(sign), [(sign * 0.070, -0.105, 0.943),
             (sign * 0.111, -0.097, 0.901), (sign * 0.126, -0.085, 0.863)], 0.0022, navy).parent = root

    for side, sx in (("LegL", -HIP_X), ("LegR", HIP_X)):
        pivot, mesh = limb(side, (sx, 0, HIP_Z), 0.085, 0.056, LEG_LENGTH, navy)
        pivot.parent = root
        sign = 1 if sx > 0 else -1
        stripe_rings = [(0, 0.049), (-0.140, 0.086), (-0.252, 0.077),
                        (-0.3744, 0.073), (-0.4032, 0.076), (-0.4968, 0.067),
                        (-0.6768, 0.059), (-0.72, 0.057)]
        verts, faces = [], []
        for i, (z, radius) in enumerate(stripe_rings):
            verts.extend([(sign * (radius + 0.001), -0.007, z), (sign * (radius + 0.001), 0.001, z)])
            if i:
                faces.append((i * 2 - 2, i * 2 - 1, i * 2 + 1, i * 2))
        mesh_object(side + "_Stripe", verts, faces, white).parent = pivot
        sole = loft(side + "_ShoeSole", [(0, 0.048, 0.095, -0.03),
                    (0.008, 0.062, 0.122, -0.035), (0.029, 0.062, 0.121, -0.036),
                    (0.035, 0.059, 0.116, -0.034)], white, 24, power=0.76)
        upper = loft(side + "_Shoe", [(0.032, 0.058, 0.113, -0.034),
                    (0.055, 0.057, 0.113, -0.034), (0.078, 0.050, 0.093, -0.022),
                    (0.097, 0.046, 0.062, 0.0), (0.107, 0.044, 0.051, 0.004)], rubber, 24, power=0.8)
        for obj in (sole, upper):
            for vertex in obj.data.vertices:
                vertex.co.z += 0.012 * max(0, (-vertex.co.y - 0.093) / 0.065) ** 2
            obj.parent = pivot
            obj.location.z = -HIP_Z
        tube(side + "_ShoeSide", [(sign * 0.058, -0.089, -0.748),
             (sign * 0.059, -0.035, -0.730), (sign * 0.047, 0.044, -0.720)], 0.004, white).parent = pivot
        for j in range(3):
            tube(side + "_Lace" + str(j), [(-0.032, -0.064 + j * 0.014, -0.716 + j * 0.005),
                 (0, -0.068 + j * 0.014, -0.712 + j * 0.005),
                 (0.032, -0.064 + j * 0.014, -0.716 + j * 0.005)], 0.002, white, 5).parent = pivot

    for side, sx in (("ArmL", -SHOULDER_X), ("ArmR", SHOULDER_X)):
        pivot, mesh = limb(side, (sx, 0, SHOULDER_Z), 0.057, 0.032, ARM_LENGTH, navy)
        pivot.parent = root
        sign = 1 if sx > 0 else -1
        loft(side + "_Cuff", [(-0.456, 0.035, 0.036, 0), (-0.470, 0.035, 0.036, 0),
                              (-0.493, 0.030, 0.031, 0)], navy2, 20).parent = pivot
        loft(side + "_CuffPiping", [(-0.463, 0.036, 0.037, 0), (-0.469, 0.036, 0.037, 0)], white, 20).parent = pivot
        tube(side + "_SleevePiping", [(sign * 0.056, -0.010, -0.012),
             (sign * 0.054, -0.011, -0.09), (sign * 0.048, -0.014, -0.20),
             (sign * 0.049, -0.015, -0.28), (sign * 0.038, -0.01, -0.40),
             (sign * 0.034, -0.009, -0.459)], 0.0025, white).parent = pivot
        loft(side + "_Palm", [(-0.486, 0.019, 0.022, 0), (-0.510, 0.022, 0.029, -0.003),
                             (-0.539, 0.021, 0.031, -0.006), (-0.558, 0.018, 0.027, -0.009)], skin, 14).parent = pivot
        loft(side + "_FourFingers", [(-0.544, 0.018, 0.027, -0.010),
             (-0.571, 0.017, 0.026, -0.014), (-0.589, 0.010, 0.021, -0.018),
             (-0.592, 0.006, 0.012, -0.018)], skin, 14).parent = pivot
        thumb = sphere(side + "_Thumb", (-sign * 0.019, -0.030, -0.540), (0.012, 0.016, 0.028), skin, 12, 8)
        thumb.rotation_euler.y = sign * 0.35
        thumb.parent = pivot

    loft("Neck", [(1.248, 0.043, 0.039, 0.012), (1.275, 0.039, 0.036, 0.012),
                  (1.326, 0.039, 0.037, 0.009), (1.368, 0.053, 0.047, 0.005)], skin, 24).parent = root
    head = loft("Head", HEAD_RINGS, skin, 32)
    head.parent = root
    for sign in (-1, 1):
        ear = sphere("Ear" + str(sign), (sign * 0.110, -0.011, 1.435), (0.018, 0.022, 0.034), skin, 14, 10)
        ear.parent = root
        helix = [(sign * (0.124 + 0.002 * math.sin(a)), -0.012 + 0.019 * math.cos(a),
                  1.436 + 0.029 * math.sin(a)) for a in np.linspace(-2.3, 2.7, 11)]
        tube("EarHelix" + str(sign), helix, 0.0032, skin).parent = root
        x, z = sign * 0.043, 1.479
        eye_verts = [(x, face_y(x, z) - 0.0032, z)]
        for j in range(16):
            a = math.tau * j / 16
            px, pz = x + 0.017 * math.cos(a), z + 0.0036 * math.sin(a)
            eye_verts.append((px, face_y(px, pz) - 0.0026, pz))
        eye_faces = [(0, j + 1, (j + 1) % 16 + 1) for j in range(16)]
        mesh_object("EyeSocket" + str(sign), eye_verts, eye_faces, white).parent = root
        sphere("Eye" + str(sign), (x, face_y(x, z) - 0.0048, z), (0.0055, 0.0026, 0.0037), hair, 14, 8).parent = root
        for upper in (-1, 1):
            eyelid = []
            for t in np.linspace(-1, 1, 9):
                px, pz = x + t * 0.0175, z + upper * 0.0041 * math.sqrt(max(0, 1 - t * t))
                eyelid.append((px, face_y(px, pz) - 0.0032, pz))
            tube("Eyelid" + str(sign) + str(upper), eyelid, 0.0011, skin).parent = root
        brow = []
        for t in np.linspace(-1, 1, 7):
            px, pz = x + t * 0.021, z + 0.022 + 0.0025 * (1 - t * t)
            brow.append((px, face_y(px, pz) - 0.0025, pz))
        tube("BrowRidge" + str(sign), brow, 0.0020, skin).parent = root
        tube("Brow" + str(sign), [(x, y - 0.0016, z + 0.0008) for x, y, z in brow], 0.0012, hair).parent = root

    nose_rows = [(1.499, 0.010, 0.0005), (1.481, 0.008, 0.002), (1.458, 0.008, 0.008),
                 (1.447, 0.011, 0.013), (1.437, 0.014, 0.007), (1.432, 0.010, 0.0005)]
    vertices, faces = [], []
    for j, (z, width, depth) in enumerate(nose_rows):
        for i, t in enumerate((-1, -0.5, 0, 0.5, 1)):
            x = width * t
            vertices.append((x, face_y(x, z) - 0.0008 - depth * (1 - t * t), z))
            if i and j:
                k = j * 5 + i
                faces.append((k - 6, k - 1, k, k - 5))
    mesh_object("NoseBridgeTip", vertices, faces, skin).parent = root
    for upper in (False, True):
        vertices, faces = [], []
        for j, t in enumerate(np.linspace(-1, 1, 11)):
            x = t * 0.023
            middle = 1.407 + 0.001 * abs(t)
            edge = middle + (0.0032 if upper else -0.0040) * (1 - t * t)
            for z, depth in [(middle, 0.0038), (edge, 0.0013)]:
                vertices.append((x, face_y(x, z) - depth, z))
            if j:
                faces.append((j * 2 - 2, j * 2 - 1, j * 2 + 1, j * 2))
        mesh_object("LipUpper" if upper else "LipLower", vertices, faces, lips).parent = root

    vertices, faces = [(0, 0.013, height - 0.004)], []
    sectors, levels = 32, 9
    for j in range(1, levels + 1):
        for i in range(sectors):
            a = i * math.tau / sectors
            limit = 1.22 + 0.80 * (0.5 - 0.5 * math.cos(a))
            phi = limit * j / levels
            vertices.append((0.119 * math.sin(phi) * math.sin(a),
                             0.013 - 0.129 * math.sin(phi) * math.cos(a),
                             1.478 + (height - 0.004 - 1.478) * math.cos(phi)))
            if j == 1:
                faces.append((0, i + 1, (i + 1) % sectors + 1))
            else:
                k = 1 + (j - 1) * sectors + i
                nxt = 1 + (j - 1) * sectors + (i + 1) % sectors
                faces.append((k - sectors, k, nxt, nxt - sectors))
    mesh_object("HairCap", vertices, faces, hair).parent = root
    for i in range(HAIR_CARD_COUNT):
        angle = 0.77 + (math.tau - 1.54) * i / (HAIR_CARD_COUNT - 1)
        length_group = (0.0, 0.018, -0.009, 0.025, 0.011)[i % 5]
        tip = 1.332 + length_group
        tuck = 0.012 if abs(math.cos(angle)) < 0.38 else 0
        flare = 0 if tuck else 0.0025 * math.sin(i * 2.1)
        rows = [(height, 0.002, 0.002), (1.617, 0.025, 0.028),
                (1.607, 0.055, 0.061), (1.587, 0.087, 0.096),
                (1.561, 0.111, 0.123), (1.521, 0.126, 0.140),
                (1.470, 0.131 - tuck + flare, 0.143 + flare), (1.421, 0.129 - tuck + flare, 0.135),
                (1.378 + length_group / 2, 0.121 - tuck + flare, 0.121), (tip, 0.114 + flare, 0.113 + flare)]
        hair_card(f"HairLock{i:02}", angle, 0.25, rows, cards, i * 0.8).parent = root
    for i in range(BANG_CARD_COUNT):
        angle = -0.75 + i * 1.5 / (BANG_CARD_COUNT - 1)
        bottom = 1.516 + 0.014 * math.sin(i * 0.67)
        rows = [(height - 0.001, 0.012, 0.014), (1.615, 0.034, 0.040),
                (1.605, 0.061, 0.070), (1.583, 0.094, 0.105),
                (1.558, 0.115, 0.127), (1.536, 0.125, 0.139),
                (bottom, 0.125, 0.138)]
        hair_card(f"HairBang{i:02}", angle, 0.33, rows, cards, i).parent = root
    for i in range(8):
        angle = 0.92 + i * (math.tau - 1.84) / 7
        if abs(math.cos(angle)) < 0.30:
            continue
        rows = [(1.548, 0.112, 0.124), (1.505, 0.129, 0.144),
                (1.451, 0.133, 0.142), (1.401, 0.128, 0.134),
                (1.354 + 0.012 * (i % 3), 0.125, 0.123)]
        hair_card(f"HairAccent{i:02}", angle, 0.14, rows, cards, i * 1.2).parent = root

    bag_rings = [(0.0, 0.30, 0.30), (0.022, 0.43, 0.43), (0.065, 0.49, 0.49),
                 (0.18, 0.50, 0.50), (0.31, 0.49, 0.49), (0.39, 0.46, 0.46),
                 (0.44, 0.36, 0.37), (0.462, 0.19, 0.24), (0.465, 0.02, 0.08)]
    loft("Bag", [(bag_bottom + h * bag_height / 0.465, w * bag_width, d * bag_depth, bag_y)
         for h, w, d in bag_rings], bag, 28, power=0.67, folds=0.009).parent = root
    lid_rings = [(1.103, 0.168, 0.087, bag_y), (1.139, 0.153, 0.084, bag_y),
                 (1.172, 0.119, 0.069, bag_y), (1.190, 0.059, 0.043, bag_y),
                 (1.193, 0.009, 0.013, bag_y)]
    loft("BagLid", lid_rings, navy2, 24, power=0.70).parent = root
    pocket_y = bag_y + bag_depth / 2 - 0.009
    loft("BagPocket", [(0.766, 0.101, 0.040, pocket_y), (0.784, 0.141, 0.059, pocket_y),
         (0.824, 0.151, 0.064, pocket_y), (0.953, 0.146, 0.063, pocket_y),
         (0.984, 0.124, 0.053, pocket_y), (0.991, 0.096, 0.038, pocket_y)], bag, 24, power=0.63).parent = root
    for sign in (-1, 1):
        side = "L" if sign < 0 else "R"
        pocket = loft("BagSide" + side, [(0.770, 0.023, 0.048, bag_y),
                      (0.79, 0.035, 0.066, bag_y), (0.925, 0.034, 0.065, bag_y),
                      (0.947, 0.030, 0.061, bag_y)], bag, 16, power=0.72)
        pocket.location.x = sign * bag_width * 0.51
        pocket.parent = root
        tube("BagSideRim" + side, [(sign * (bag_width * 0.51 + 0.030 * math.cos(a)),
             bag_y + 0.061 * math.sin(a), 0.947) for a in np.linspace(0, math.tau, 17)], 0.0024, stitch).parent = root
        strap_points = [(sign * 0.107, 0.149, 1.128), (sign * 0.130, 0.095, 1.21),
                        (sign * 0.138, 0.019, 1.247), (sign * 0.133, -0.083, 1.213),
                        (sign * 0.120, -0.112, 1.117), (sign * 0.117, -0.114, 0.973),
                        (sign * 0.137, -0.100, 0.875), (sign * 0.178, 0.001, 0.811),
                        (sign * 0.154, 0.133, 0.788)]
        ribbon("BagStrap" + side, curved_path(strap_points), 0.046, 0.012, navy2).parent = root
        seam_points = [(x - sign * 0.017, y - 0.007, z) for x, y, z in strap_points[2:7]]
        tube("StrapStitch" + side, curved_path(seam_points), 0.0011, stitch, 5).parent = root
        box("StrapBuckle" + side, (sign * 0.12, -0.124, 0.932), (0.041, 0.012, 0.020), stitch, 0.003).parent = root
    handle_path = curved_path([(-0.045, 0.178, 1.178), (-0.040, 0.180, 1.214),
                              (0, 0.180, 1.224), (0.040, 0.180, 1.214), (0.045, 0.178, 1.178)])
    tube("BagHandle", handle_path, 0.009, navy2, 8).parent = root
    zip_path = curved_path([(-0.164, 0.299, 0.804), (-0.170, 0.300, 1.041),
                           (-0.144, 0.290, 1.126), (-0.089, 0.277, 1.168),
                           (0, 0.274, 1.183), (0.089, 0.277, 1.168),
                           (0.144, 0.290, 1.126), (0.170, 0.300, 1.041), (0.164, 0.299, 0.804)])
    tube("BagMainZip", zip_path, 0.0027, stitch).parent = root
    tube("BagZipBinding", [(x, y - 0.001, z + 0.006) for x, y, z in zip_path], 0.0026, navy2).parent = root
    pocket_path = curved_path([(-0.130, pocket_y + 0.041, 0.798), (-0.137, pocket_y + 0.039, 0.926),
                   (-0.115, pocket_y + 0.042, 0.974), (0, pocket_y + 0.058, 0.982),
                   (0.115, pocket_y + 0.042, 0.974), (0.137, pocket_y + 0.039, 0.926),
                   (0.130, pocket_y + 0.041, 0.798)])
    tube("BagPocketSeam", pocket_path, 0.0017, stitch).parent = root
    for i, (x, y, z) in enumerate(zip_path[::2]):
        box("BagZipTooth" + str(i), (x, y + 0.001, z), (0.004, 0.002, 0.003), stitch, 0).parent = root
    for i, (x, y, z) in enumerate(((0.157, 0.309, 1.073), (0.118, pocket_y + 0.051, 0.96))):
        tube("BagZipPull" + str(i), [(x, y, z), (x + 0.005, y + 0.012, z - 0.020),
             (x - 0.004, y + 0.014, z - 0.040), (x - 0.012, y + 0.011, z - 0.035),
             (x - 0.010, y + 0.005, z - 0.016), (x, y, z)], 0.0025, stitch).parent = root
    box("BagLabel", (0, bag_y + bag_depth / 2 + 0.003, 1.052), (0.041, 0.003, 0.025), stitch, 0.001).parent = root
    bpy.context.view_layer.update()
    apply_dimensions(root)
    return root


def apply_dimensions(root):
    head_prefixes = ('Head', 'Hair', 'Neck', 'Ear', 'Eye', 'Brow', 'Nose', 'Lip')
    width_scale = HEAD_WIDTH / BASE_HEAD_WIDTH
    height_scale = (HEIGHT - 1.259) / (BASE_HEIGHT - 1.259)
    bag_scale = Vector((BAG_WIDTH / BASE_BAG_SIZE[0], BAG_DEPTH / BASE_BAG_SIZE[1], BAG_HEIGHT / BASE_BAG_SIZE[2]))
    for obj in root.children_recursive:
        if obj.type != 'MESH':
            continue
        is_head, is_bag = obj.name.startswith(head_prefixes), obj.name.startswith('Bag')
        if not is_head and not is_bag:
            continue
        world, inverse = obj.matrix_world.copy(), obj.matrix_world.inverted()
        for vertex in obj.data.vertices:
            point = world @ vertex.co
            if is_head:
                point.x *= width_scale
                # 身高只改变颈部以上，固定肩髋枢轴及根节点不参与缩放。
                point.z = 1.259 + (point.z - 1.259) * height_scale
            else:
                weight = min(1, max(0, (point.y - 0.08) / 0.06)) if obj.name.startswith('BagStrap') else 1
                target = Vector((point.x * bag_scale.x, BAG_Y + (point.y - BASE_BAG_Y) * bag_scale.y,
                                 BAG_BOTTOM + (point.z - BASE_BAG_BOTTOM) * bag_scale.z))
                point = point.lerp(target, weight)
            vertex.co = inverse @ point
        obj.data.update()
    bpy.context.view_layer.update()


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

def validate(root):
    with open(OUT_GLB, "rb") as stream:
        raw = stream.read()
    magic, version, length = struct.unpack_from('<4sII', raw)
    json_length, chunk_type = struct.unpack_from('<II', raw, 12)
    gltf = json.loads(raw[20:20 + json_length])
    assert magic == b'glTF' and version == 2 and length == len(raw)
    assert chunk_type == 0x4E4F534A
    triangles = sum(gltf['accessors'][p['indices']]['count'] // 3
                    for mesh in gltf['meshes'] for p in mesh['primitives'])
    materials = gltf['materials']
    opaque = [m for m in materials if m.get('alphaMode', 'OPAQUE') == 'OPAQUE']
    masked = [m for m in materials if m.get('alphaMode') == 'MASK']
    assert 6000 <= triangles <= 14000, triangles
    assert len(raw) <= 6 * 1024 * 1024
    assert len(opaque) <= 10
    assert len(gltf.get('images', [])) <= 3
    assert len(masked) == 1 and masked[0].get('alphaCutoff', 0.5) == ALPHA_CUTOFF
    assert not gltf.get('skins') and not gltf.get('animations') and not gltf.get('cameras')
    assert all(obj.type != 'ARMATURE' for obj in root.children_recursive)
    assert all('COLOR_0' not in p['attributes'] for mesh in gltf['meshes'] for p in mesh['primitives'])
    names = {node['name']: node for node in gltf['nodes']}
    expected = {'AvatarRoot': (0, 0, 0), 'LegL': (-HIP_X, HIP_Z, 0), 'LegR': (HIP_X, HIP_Z, 0),
                'ArmL': (-SHOULDER_X, SHOULDER_Z, 0), 'ArmR': (SHOULDER_X, SHOULDER_Z, 0)}
    for name, location in expected.items():
        assert np.allclose(names[name].get('translation', [0, 0, 0]), location), (name, names[name])
        assert names[name].get('rotation', [0, 0, 0, 1]) == [0, 0, 0, 1]
        assert names[name].get('scale', [1, 1, 1]) == [1, 1, 1]
    assert gltf['scenes'][gltf.get('scene', 0)]['nodes'] == [gltf['nodes'].index(names['AvatarRoot'])]
    binary_start = 20 + json_length + 8

    def positions(accessor_index):
        accessor = gltf['accessors'][accessor_index]
        view = gltf['bufferViews'][accessor['bufferView']]
        assert accessor['componentType'] == 5126 and accessor['type'] == 'VEC3'
        offset = binary_start + view.get('byteOffset', 0) + accessor.get('byteOffset', 0)
        return np.ndarray((accessor['count'], 3), dtype='<f4', buffer=raw,
                          offset=offset, strides=(view.get('byteStride', 12), 4))

    def descendants(node):
        result = []
        for child_index in node.get('children', []):
            child = gltf['nodes'][child_index]
            result.append(child)
            result.extend(descendants(child))
        return result

    for side in ('LegL', 'LegR', 'ArmL', 'ArmR'):
        children = {node['name'] for node in descendants(names[side])}
        suffixes = ('_Shoe', '_ShoeSole', '_Stripe') if side.startswith('Leg') else ('_Palm', '_FourFingers', '_Thumb', '_Cuff')
        assert {side + suffix for suffix in suffixes} <= children
        primitive = gltf['meshes'][names[side + '_Mesh']['mesh']]['primitives'][0]
        local = positions(primitive['attributes']['POSITION'])
        length = LEG_LENGTH if side.startswith('Leg') else ARM_LENGTH
        assert np.isclose(local[:, 1].min(), -length) and np.isclose(local[:, 1].max(), 0)

    points, world_positions = [], {}

    def visit(index, parent):
        node = gltf['nodes'][index]
        if 'matrix' in node:
            matrix = np.array(node['matrix']).reshape(4, 4).T
        else:
            x, y, z, w = node.get('rotation', [0, 0, 0, 1])
            matrix = np.array(Quaternion((w, x, y, z)).to_matrix().to_4x4())
            matrix[:3, :3] = matrix[:3, :3] @ np.diag(node.get('scale', [1, 1, 1]))
            matrix[:3, 3] = node.get('translation', [0, 0, 0])
        world = parent @ matrix
        if 'mesh' in node:
            primitives = gltf['meshes'][node['mesh']]['primitives']
            assert len(primitives) == 1
            for primitive in primitives:
                vertices = positions(primitive['attributes']['POSITION'])
                transformed = vertices @ world[:3, :3].T + world[:3, 3]
                points.append(transformed)
                world_positions[node['name']] = transformed
        for child in node.get('children', []):
            visit(child, world)

    visit(gltf['nodes'].index(names['AvatarRoot']), np.eye(4))
    all_positions = np.concatenate(points)
    gltf_bounds = [[float(all_positions[:, axis].min()), float(all_positions[:, axis].max())] for axis in range(3)]
    assert abs(gltf_bounds[1][0]) < 0.0001 and abs(gltf_bounds[1][1] - HEIGHT) < 0.0001, gltf_bounds
    assert world_positions['NoseBridgeTip'][:, 2].mean() > world_positions['Head'][:, 2].mean()
    for side in ('ArmL', 'ArmR'):
        assert world_positions[side + '_FourFingers'][:, 1].min() >= SHOULDER_Z - ARM_LENGTH - 0.10
    bounds = [gltf_bounds[0], [-gltf_bounds[2][1], -gltf_bounds[2][0]], gltf_bounds[1]]
    hair_count = sum(name.startswith(('HairLock', 'HairBang', 'HairAccent')) for name in names)
    assert hair_count >= 8
    image_sizes = []
    for image in gltf.get('images', []):
        assert image.get('mimeType') == 'image/png' and 'bufferView' in image
        view = gltf['bufferViews'][image['bufferView']]
        offset = binary_start + view.get('byteOffset', 0)
        assert raw[offset:offset + 8] == b'\x89PNG\r\n\x1a\n'
        width, height = struct.unpack_from('>II', raw, offset + 16)
        image_sizes.append([image.get('name', 'embedded'), width, height])
    assert all(width <= 1024 and height <= 1024 for name, width, height in image_sizes)
    audit = {'round': ROUND, 'bytes': len(raw), 'triangles': triangles, 'opaque_materials': len(opaque),
             'masked_materials': [m['name'] for m in masked], 'alpha_cutoff': ALPHA_CUTOFF,
             'embedded_images': len(gltf.get('images', [])), 'image_sizes': image_sizes,
             'bounds_blender_xyz': bounds, 'pivots_gltf_y_up': expected,
             'hair_cards': hair_count, 'armature_count': 0, 'forward_blender': '-Y',
             'shoulder_width_exception': 'Fixed shoulder pivots retained by user approval',
             'engine_acceptance': 'Pending project owner; Godot was not run'}
    print('ASSET_AUDIT', json.dumps(audit, ensure_ascii=True))
    return audit


def preview():
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.eevee.taa_render_samples = 64
    scene.render.resolution_x = 512
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
    scene.view_settings.view_transform = 'AgX'
    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.16, 0.18, 0.22, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.65
    scene.world = world
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -0.003))
    assign(bpy.context.object, mat("PreviewGround", (0.105, 0.125, 0.15), 0.9))
    for name, position, energy, color, size in [
        ('Key', (-3, -4, 4.5), 400, (1, 0.87, 0.76), 3),
        ('Fill', (3, -2, 3), 260, (0.78, 0.87, 1), 3),
        ('Rim', (2.5, 3.5, 4), 500, (1, 0.78, 0.58), 3),
        ('BackFill', (-3, 3, 2.5), 300, (0.80, 0.87, 1), 3),
    ]:
        light = bpy.data.lights.new(name, 'AREA')
        light.energy, light.color, light.shape, light.size = energy, color, 'DISK', size
        obj = bpy.data.objects.new(name, light)
        bpy.context.collection.objects.link(obj)
        obj.location = position
        obj.rotation_euler = (Vector((0, 0, 0.9)) - obj.location).to_track_quat('-Z', 'Y').to_euler()
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    bpy.context.collection.objects.link(cam)
    cam_data.type = 'ORTHO'
    scene.camera = cam
    timings = {}
    for name, location, target, scale in [
        ('front', (0, -4, 0.83), (0, 0, 0.83), 1.82),
        ('side', (4, 0, 0.83), (0, 0, 0.83), 1.82),
        ('back', (0, 4, 0.83), (0, 0, 0.83), 1.82),
        ('head', (0.43, -0.68, 1.515), (0, -0.005, 1.460), 0.385),
    ]:
        scene.render.resolution_y = 512 if name == 'head' else 768
        cam.location = location
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cam_data.ortho_scale = scale
        scene.render.filepath = os.path.join(PREVIEW_DIR, f"round-{ROUND}-{name}.png")
        start = time.perf_counter()
        bpy.ops.render.render(write_still=True)
        timings[name] = round(time.perf_counter() - start, 3)
        print('PREVIEW', name, timings[name], scene.render.filepath)
    return timings


if __name__ == "__main__":
    root = build()
    export(root)
    audit = validate(root)
    audit['render_seconds'] = preview()
    with open(os.path.join(PREVIEW_DIR, f"round-{ROUND}-audit.json"), 'w', encoding='utf-8') as stream:
        json.dump(audit, stream, indent=2)
    print("MVP_CHAR_EXPORTED", OUT_GLB)
