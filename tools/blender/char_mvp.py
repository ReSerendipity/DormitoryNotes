import bpy, bmesh, math, os, json, struct, time, shutil, hashlib
import numpy as np
from mathutils import Vector, Euler, Matrix, Quaternion
from mathutils.bvhtree import BVHTree

REPO = r"C:\Users\user\repo\DormitoryNotes"
OUT_GLB = os.path.join(REPO, "assets", "art", "avatar_mvp.glb")
PREVIEW_DIR = os.path.join(REPO, "reports", "char")
TEX_DIR = os.path.join(REPO, "assets", "art", "avatar")
ROUND = int(os.environ.get("CHAR_ROUND", "11"))
ITERATION = int(os.environ.get("CHAR_ITERATION", "1"))
HEIGHT = 1.62
BASE_HEIGHT, BASE_HEAD_WIDTH = 1.62, 0.23
BASE_BAG_SIZE, BASE_BAG_Y, BASE_BAG_BOTTOM = (0.375, 0.21, 0.465), 0.207, 0.724
SHOULDER_WIDTH, WAIST_WIDTH, HEM_WIDTH, HEAD_WIDTH = 0.49, 0.28, 0.33, 0.23
BAG_WIDTH, BAG_DEPTH, BAG_HEIGHT = 0.340, 0.190, 0.445
BAG_Y, BAG_BOTTOM = 0.199, 0.698
STRAP_WIDTH, STRAP_THICKNESS = 0.034, 0.020
HAIR_NAPE_Z, HAIR_TIP_WARMTH = 1.300, 0.46
TEXTILE_TILES = {'jacket': (0.50, 0.50), 'sleeve': (0.75, 0.50),
                 'pants': (0.50, 0.00), 'bag': (0.75, 0.00)}
HAIR_CARD_COUNT, BANG_CARD_COUNT, FLYAWAY_COUNT = 60, 5, 8
TEXTURE_SIZE, FACE_TEXTURE_SIZE, ALPHA_CUTOFF = 1024, 512, 0.5
HIP_X, HIP_Z, SHOULDER_X, SHOULDER_Z = 0.105, 0.80, 0.245, 1.215
LEG_LENGTH, ARM_LENGTH, ELBOW_BEND_DEG = 0.72, 0.50, 10.0
ARM_INSET, NECK_EXPOSED = 0.050, 0.080
FACE_X_RANGE, FACE_Z_RANGE = (-0.135, 0.135), (1.325, 1.615)
EYE_X, EYE_Z, EYE_HALF_WIDTH, EYE_HALF_HEIGHT = 0.044, 1.475, 0.021, 0.0065
SKIN_SRGB = np.array([0.80, 0.66, 0.57])
HEAD_RINGS = [
    (1.343, 0.021, 0.040, -0.003), (1.350, 0.040, 0.057, -0.004),
    (1.365, 0.061, 0.074, -0.002), (1.383, 0.083, 0.085, 0.002),
    (1.409, 0.099, 0.093, 0.003), (1.435, 0.110, 0.099, 0.003),
    (1.458, 0.115, 0.106, 0.003), (1.482, 0.113, 0.111, 0.004),
    (1.508, 0.110, 0.112, 0.005), (1.536, 0.104, 0.108, 0.007),
    (1.562, 0.087, 0.095, 0.008), (1.587, 0.055, 0.065, 0.010),
    (1.602, 0.008, 0.013, 0.011),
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
    obj = mesh_object(name, vertices, faces, material, uv)
    layer = obj.data.uv_layers.active
    for polygon in obj.data.polygons:
        loops = list(polygon.loop_indices)
        values = [layer.data[i].uv.x for i in loops]
        if len(loops) == 4 and max(values) - min(values) > 0.5:
            for i in loops:
                if layer.data[i].uv.x < 0.5:
                    layer.data[i].uv.x = 1.0
    return obj


def tube(name, points, radius, material, segments=4):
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
        section_width = width if np.isscalar(width) else width[i]
        for side, depth in [(-1, -1), (1, -1), (1, 1), (-1, 1)]:
            vertices.append(Vector(point) + Vector((side * section_width / 2, 0, 0)) + normal * depth * thickness / 2)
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


def limb_rings(name):
    if name.startswith('Arm'):
        return [(0, 0.015, 0.022, 0), (-0.012, 0.035, 0.037, 0),
                (-0.045, 0.049, 0.054, 0), (-0.090, 0.051, 0.056, 0),
                (-0.16, 0.047, 0.051, 0), (-0.22, 0.043, 0.047, 0),
                (-0.245, 0.044, 0.045, 0), (-0.26, 0.045, 0.048, 0),
                (-0.275, 0.041, 0.043, 0), (-0.292, 0.043, 0.046, 0),
                (-0.33, 0.039, 0.044, 0), (-0.38, 0.035, 0.039, 0),
                (-0.411, 0.036, 0.040, 0), (-0.433, 0.038, 0.042, 0),
                (-0.449, 0.032, 0.035, 0), (-0.469, 0.034, 0.038, 0),
                (-0.486, 0.028, 0.030, 0), (-ARM_LENGTH, 0.027, 0.028, 0)]
    return [(0, 0.030, 0.032, 0), (-0.055, 0.052, 0.053, 0),
            (-0.15, 0.080, 0.080, 0.004), (-0.22, 0.083, 0.076, 0.008),
            (-0.30, 0.074, 0.067, -0.002), (-0.348, 0.064, 0.068, -0.010),
            (-0.37, 0.066, 0.071, -0.009), (-0.391, 0.063, 0.064, -0.004),
            (-0.41, 0.065, 0.067, 0.005), (-0.431, 0.062, 0.064, 0.009),
            (-0.49, 0.066, 0.071, 0.012), (-0.56, 0.062, 0.065, 0.009),
            (-0.637, 0.053, 0.055, 0.003), (-0.657, 0.056, 0.058, 0.001),
            (-0.68, 0.051, 0.052, 0), (-LEG_LENGTH, 0.049, 0.051, 0)]


def limb(name, loc, top_r, bot_r, length, material):
    obj = loft(name + "_Mesh", limb_rings(name), material, 24 if name.startswith('Arm') else 20, folds=0.008)
    pivot = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(pivot)
    pivot.location = loc
    pivot.empty_display_size = 0.05
    obj.parent = pivot
    obj.matrix_parent_inverse = Matrix.Identity(4)
    return pivot, obj


def textile_height(u, v, kind):
    field = np.zeros_like(u, dtype=float)
    folds = {
        'jacket': [(0.04, 0.14, 0.18, 0.21, 0.020, 0.011), (0.44, 0.17, -0.22, 0.18, 0.020, 0.009),
                   (0.89, 0.34, -0.32, 0.17, 0.027, 0.011), (0.61, 0.45, 0.31, 0.14, 0.023, 0.009),
                   (0.03, 0.69, 0.33, 0.17, 0.018, 0.011), (0.49, 0.74, -0.30, 0.18, 0.022, 0.010)],
        'sleeve': [(0.12, 0.18, 0.48, 0.17, 0.022, 0.012), (0.42, 0.32, -0.42, 0.20, 0.019, 0.014),
                   (0.85, 0.43, 0.55, 0.21, 0.025, 0.017), (0.60, 0.50, -0.50, 0.23, 0.018, 0.017),
                   (0.22, 0.61, 0.42, 0.18, 0.022, 0.012), (0.73, 0.76, -0.31, 0.16, 0.022, 0.010),
                   (0.05, 0.86, 0.30, 0.20, 0.014, 0.012), (0.44, 0.90, -0.26, 0.17, 0.018, 0.009)],
        'pants': [(0.10, 0.19, 0.23, 0.20, 0.030, 0.008), (0.41, 0.42, -0.35, 0.20, 0.022, 0.011),
                  (0.90, 0.50, 0.31, 0.18, 0.020, 0.013), (0.22, 0.58, -0.27, 0.19, 0.022, 0.010),
                  (0.76, 0.87, 0.36, 0.16, 0.017, 0.011)],
        'bag': [(0.05, 0.20, 0.24, 0.12, 0.023, 0.011), (0.43, 0.25, -0.30, 0.12, 0.022, 0.013),
                (0.22, 0.15, 0.18, 0.23, 0.019, 0.009), (0.44, 0.56, -0.50, 0.12, 0.035, 0.008),
                (0.07, 0.78, 0.35, 0.12, 0.028, 0.010), (0.30, 0.88, -0.13, 0.19, 0.018, 0.009)],
    }
    for cu, cv, slope, width, thickness, amplitude in folds[kind]:
        du = (u - cu + 0.5) % 1.0 - 0.5
        d = (v - cv - slope * du - 0.035 * np.sin(du * 9)) / thickness
        field += amplitude * (np.exp(-d * d) - 0.48 * np.exp(-((d - 1.4) / 0.8) ** 2)) * np.exp(-(du / width) ** 4)
    return field


def make_textures():
    os.makedirs(TEX_DIR, exist_ok=True)
    n = TEXTURE_SIZE
    hu, v = np.meshgrid(np.linspace(0, 1, n // 2), np.linspace(0, 1, n))
    variant = np.floor(np.minimum(hu, 0.999999) * 4)
    u = hu * 4 - variant
    drift = u + 0.06 * np.sin(v * 4.3 + variant * 1.8) + 0.03 * np.sin(v * 11 + u * 3)
    fibers = (0.5 + 0.5 * np.sin(drift * (94 + variant * 7) + np.sin(drift * 23) * 1.6)) ** 8
    clumps = 0.5 + 0.5 * np.cos(drift * 12 + variant)
    warm = np.clip((0.20 - v) / 0.20, 0, 1)[..., None] * HAIR_TIP_WARMTH
    base, tips = np.array([0.055, 0.049, 0.044]), np.array([0.160, 0.110, 0.075])
    rgb = base * (1 - warm) + tips * warm
    rgb = np.clip(rgb + fibers[..., None] * 0.055 + clumps[..., None] * 0.030, 0, 1)
    tip_line = 0.02 + 0.23 * abs(u - 0.46) ** 1.5 + 0.012 * np.sin(u * 31 + variant)
    edge = 0.025 + 0.25 * np.clip((0.27 - v) / 0.27, 0, 1) ** 1.4
    alpha = np.clip((v - tip_line) / 0.028, 0, 1)
    alpha *= np.clip((u - edge) / 0.020, 0, 1) * np.clip((1 - edge - u) / 0.020, 0, 1)
    alpha *= np.clip((1 - v) / 0.09, 0, 1)
    rgba = np.ones((n, n, 4), dtype=np.float32)
    rgba[:, :n // 2, :3], rgba[:, :n // 2, 3] = rgb, alpha
    normal_rgba = np.ones_like(rgba)
    normal_rgba[..., :3] = (0.5, 0.5, 1.0)
    hair_normals = np.stack((0.25 * np.sin(drift * 12 + variant) + 0.10 * np.sin(drift * 96),
                             0.035 * np.cos(v * 5 + variant), np.ones_like(u)), axis=-1)
    hair_normals /= np.linalg.norm(hair_normals, axis=-1, keepdims=True)
    normal_rgba[:, :n // 2, :3] = hair_normals * 0.5 + 0.5
    orm = np.ones_like(rgba)
    orm[..., 2] = 0
    orm[:, :n // 2, 1] = 0.70 + 0.08 * (1 - clumps)
    rng = np.random.default_rng(22)
    for kind, (ox, oy) in TEXTILE_TILES.items():
        tile_w, tile_h = n // 4, n // 2
        tu, tv = np.meshgrid(np.linspace(0, 1, tile_w), np.linspace(0, 1, tile_h))
        height = textile_height(tu, tv, kind)
        dy, dx = np.gradient(height, 1 / (tile_h - 1), 1 / (tile_w - 1))
        weave_x = np.sin(tu * math.tau * 90) * np.sin(tv * math.tau * 158)
        weave_y = np.cos(tu * math.tau * 90) * np.cos(tv * math.tau * 158)
        normals = np.stack((-dx * 0.64 + weave_x * 0.055, -dy * 0.46 + weave_y * 0.055, np.ones_like(tu)), axis=-1)
        normals /= np.linalg.norm(normals, axis=-1, keepdims=True)
        mottling = 0.018 * np.sin(tu * 23 + np.cos(tv * 18)) + 0.009 * weave_x
        valleys = np.clip(-height * 6, 0, 0.12)
        wear = 0.018 * np.exp(-((tv - 0.11) / 0.07) ** 2) if kind == 'bag' else 0
        color = np.clip(0.94 + mottling + wear - valleys, 0.79, 1.0)
        roughness = np.clip(0.81 + rng.normal(0, 0.008, tu.shape) + 0.025 * weave_x + valleys * 0.3, 0.76, 0.89)
        rows, cols = slice(int(oy * n), int(oy * n) + tile_h), slice(int(ox * n), int(ox * n) + tile_w)
        rgba[rows, cols, :3] = color[..., None]
        normal_rgba[rows, cols, :3] = normals * 0.5 + 0.5
        orm[rows, cols, 0] = 1 - valleys
        orm[rows, cols, 1] = roughness

    def save(name, data, color_space):
        image = bpy.data.images.new(name, width=data.shape[1], height=data.shape[0], alpha=True)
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
            save("cloth_normal", normal_rgba, 'Non-Color'), save("face_atlas", face_texture(), 'sRGB'))


def face_texture():
    x, z = np.meshgrid(np.linspace(*FACE_X_RANGE, FACE_TEXTURE_SIZE),
                       np.linspace(*FACE_Z_RANGE, FACE_TEXTURE_SIZE))
    rgba = np.ones((FACE_TEXTURE_SIZE, FACE_TEXTURE_SIZE, 4), dtype=np.float32)
    rgba[..., :3] = SKIN_SRGB

    def paint(color, mask):
        weight = np.clip(mask, 0, 1)[..., None]
        rgba[..., :3] = rgba[..., :3] * (1 - weight) + np.asarray(color) * weight

    for sign in (-1, 1):
        paint([0.82, 0.48, 0.42], 0.18 * np.exp(-((x - sign * 0.068) / 0.033) ** 2 - ((z - 1.434) / 0.023) ** 2))
        dx, dz = x - sign * EYE_X, z - EYE_Z
        eye_curve = np.sqrt(np.maximum(0, 1 - (dx / EYE_HALF_WIDTH) ** 2))
        aperture = (abs(dx) < EYE_HALF_WIDTH) & (abs(dz - sign * dx * 0.05) < EYE_HALF_HEIGHT * eye_curve)
        paint([0.63, 0.45, 0.38], 0.16 * np.exp(-(dx / 0.026) ** 2 - ((dz - 0.006) / 0.013) ** 2))
        paint([0.91, 0.89, 0.82], aperture.astype(float))
        radius = np.sqrt(dx * dx + dz * dz)
        angle = np.arctan2(dz, dx)
        iris = (radius < 0.0065) & aperture
        iris_color = np.zeros((*x.shape, 3)) + [0.23, 0.145, 0.083]
        fibers = (0.5 + 0.5 * np.sin(angle * 28 + radius * 2800))[..., None]
        iris_color += fibers * np.array([0.09, 0.057, 0.028])
        paint(iris_color, iris.astype(float))
        paint([0.065, 0.043, 0.030], ((radius > 0.0057) & iris).astype(float))
        paint([0.025, 0.017, 0.014], ((radius < 0.0028) & aperture).astype(float))
        catchlight = ((dx + 0.0020) / 0.0015) ** 2 + ((dz - 0.0023) / 0.0016) ** 2
        paint([1.0, 0.975, 0.91], np.clip((1 - catchlight) * 6, 0, 1) * aperture)
        lower_light = ((dx - 0.0023) / 0.00065) ** 2 + ((dz + 0.0027) / 0.00065) ** 2
        paint([0.85, 0.84, 0.75], np.clip((1 - lower_light) * 5, 0, 1) * aperture)
        upper = EYE_Z + EYE_HALF_HEIGHT * eye_curve + sign * dx * 0.05
        paint([0.24, 0.14, 0.105], np.exp(-((z - upper) / 0.00085) ** 2) * (abs(dx) < EYE_HALF_WIDTH))
        paint([0.94, 0.80, 0.69], 0.65 * np.exp(-((z - upper - 0.0018) / 0.00065) ** 2) * (abs(dx) < EYE_HALF_WIDTH * 0.80))
        brow_z = EYE_Z + 0.020 + 0.003 * (1 - (dx / 0.026) ** 2) - sign * dx * 0.045
        taper = np.clip(1 - abs(dx / 0.027) ** 3, 0, 1)
        paint([0.26, 0.18, 0.14], np.exp(-((z - brow_z) / 0.0016) ** 4) * taper * 0.88)
    lip_mid = 1.405 - 0.001 * np.cos(x / 0.022 * math.pi)
    lip_w = np.clip(1 - (x / 0.023) ** 2, 0, 1)
    lip_height = np.where(z > lip_mid, 0.0037, 0.0046) * lip_w
    paint([0.66, 0.365, 0.315], np.clip((lip_height - abs(z - lip_mid)) / 0.0011, 0, 1) * (abs(x) < 0.023))
    paint([0.41, 0.235, 0.20], np.exp(-((z - lip_mid) / 0.00055) ** 2) * lip_w * 0.60)
    paint([0.84, 0.58, 0.49], np.exp(-((z - lip_mid + 0.0024) / 0.0007) ** 2) * lip_w * 0.30)
    return rgba


def fabric(material, image, normal_image, color_image, normal_strength=0.55):
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes['Principled BSDF']
    albedo = nodes.new('ShaderNodeTexImage')
    albedo.image = color_image
    tint = nodes.new('ShaderNodeMix')
    tint.data_type = 'RGBA'
    tint.blend_type = 'MULTIPLY'
    tint.inputs[0].default_value = 1
    tint.inputs[7].default_value = bsdf.inputs['Base Color'].default_value
    links.new(albedo.outputs['Color'], tint.inputs[6])
    links.new(tint.outputs[2], bsdf.inputs['Base Color'])
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = image
    channels = nodes.new("ShaderNodeSeparateColor")
    links.new(tex.outputs["Color"], channels.inputs["Color"])
    links.new(channels.outputs["Green"], nodes["Principled BSDF"].inputs["Roughness"])
    links.new(channels.outputs["Blue"], nodes["Principled BSDF"].inputs["Metallic"])
    normal_tex = nodes.new("ShaderNodeTexImage")
    normal_tex.image = normal_image
    normal_map = nodes.new("ShaderNodeNormalMap")
    normal_map.inputs["Strength"].default_value = normal_strength
    links.new(normal_tex.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], nodes["Principled BSDF"].inputs["Normal"])
    return material


def masked_hair(image):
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
    return material


def hair_card(name, angle, span, rows, material, surface, phase=0):
    vertices, faces, uv = [], [], []
    columns = 4
    for j, (z, rx, ry) in enumerate(rows):
        t = j / (len(rows) - 1)
        base_rx, base_ry = surface(z, angle)
        for i in range(columns):
            u = i / (columns - 1)
            a = angle + (u - 0.5) * span + math.sin(t * 3.8 + phase) * 0.012
            pz = z - 0.001 * math.sin(u * math.pi) * t
            local_rx, local_ry = surface(pz, a)
            x = (local_rx + rx - base_rx) * math.sin(a)
            y = 0.013 - (local_ry + ry - base_ry) * math.cos(a)
            vertices.append((x, y, pz))
            uv.append(((u * 0.98 + 0.01 + int(phase) % 4) / 8, 1 - t))
            if i and j:
                k = j * columns + i
                faces.append((k - columns - 1, k - 1, k, k - columns))
    return mesh_object(name, vertices, faces, material, uv)


def outward_hair_normals(obj, surface):
    def radial(co):
        x, y, z = co
        return Vector((x / 0.128 ** 2, (y - 0.013) / 0.140 ** 2,
                       max(-0.025, z - 1.48) / 0.142 ** 2)).normalized()

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bm.normal_update()
    # 开放发片不能依赖封闭体的自动定向来决定正反面。
    reversed_faces = [face for face in bm.faces if face.normal.dot(radial(face.calc_center_median())) < 0]
    bmesh.ops.reverse_faces(bm, faces=reversed_faces)
    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()
    normals = []
    for vertex in obj.data.vertices:
        x, y, z = vertex.co
        a = math.atan2(x, 0.013 - y)
        samples = []
        for sz, sa in ((z, a - 0.005), (z, a + 0.005), (z - 0.0005, a), (z + 0.0005, a)):
            rx, ry = surface(sz, sa)
            samples.append(Vector((rx * math.sin(sa), 0.013 - ry * math.cos(sa), sz)))
        normal = (samples[1] - samples[0]).cross(samples[3] - samples[2]).normalized()
        if normal.dot(radial(vertex.co)) < 0:
            normal.negate()
        normals.append((normal * 0.65 + radial(vertex.co) * 0.35).normalized())
    obj.data.normals_split_custom_set_from_vertices(normals)


def surface_tree(objects):
    vertices, faces = [], []
    for obj in objects:
        offset = len(vertices)
        vertices.extend([v.co + obj.location for v in obj.data.vertices])
        faces.extend([tuple(i + offset for i in face.vertices) for face in obj.data.polygons])
    return BVHTree.FromPolygons(vertices, faces)


def surface_point(tree, point, clearance=0.0015):
    x, y, z = point
    hit, normal, index, distance = tree.ray_cast(Vector((x, 0.8, z)), Vector((0, -1, 0)))
    assert hit is not None, ('Attachment lies outside the bag surface', tuple(point))
    return Vector((x, hit.y + clearance, z))


def face_y(x, z):
    rx = np.interp(z, [r[0] for r in HEAD_RINGS], [r[1] for r in HEAD_RINGS])
    ry = np.interp(z, [r[0] for r in HEAD_RINGS], [r[2] for r in HEAD_RINGS])
    cy = np.interp(z, [r[0] for r in HEAD_RINGS], [r[3] for r in HEAD_RINGS])
    y = cy - ry * math.sqrt(max(0, 1 - (x / rx) ** 2))
    y += 0.0065 * math.exp(-((abs(x) - EYE_X) / 0.026) ** 2 - ((z - EYE_Z) / 0.014) ** 2)
    y -= 0.0045 * math.exp(-((abs(x) - EYE_X) / 0.030) ** 2 - ((z - EYE_Z - 0.019) / 0.012) ** 2)
    y -= 0.0040 * math.exp(-((abs(x) - 0.063) / 0.035) ** 2 - ((z - 1.442) / 0.020) ** 2)
    y -= 0.0060 * math.exp(-(x / 0.009) ** 2 - ((z - 1.466) / 0.028) ** 2)
    y -= 0.0130 * math.exp(-(x / 0.011) ** 2 - ((z - 1.442) / 0.010) ** 2)
    y -= 0.0020 * math.exp(-(x / 0.023) ** 2 - ((z - 1.405) / 0.013) ** 2)
    return float(y)


def face_uv(obj):
    uv = obj.data.uv_layers.active
    for loop in obj.data.loops:
        x, y, z = obj.data.vertices[loop.vertex_index].co
        uv.data[loop.index].uv = ((x - FACE_X_RANGE[0]) / (FACE_X_RANGE[1] - FACE_X_RANGE[0]),
                                 (z - FACE_Z_RANGE[0]) / (FACE_Z_RANGE[1] - FACE_Z_RANGE[0])) if y < 0.005 else (0.015, 0.9)

# ---------- 角色 ----------
def build():
    reset()
    assert LEG_LENGTH == 0.72 and ARM_LENGTH == 0.50, 'Limb lengths are fixed by the engine contract'
    height = BASE_HEIGHT
    bag_width, bag_depth, bag_height = BASE_BAG_SIZE
    bag_y, bag_bottom = BASE_BAG_Y, BASE_BAG_BOTTOM
    hair_image, cloth_image, cloth_normal, face_image = make_textures()
    skin_linear = ((SKIN_SRGB + 0.055) / 1.055) ** 2.4
    skin = mat("MvpSkin", skin_linear, 0.72)
    face = mat("MvpFace", skin_linear, 0.64)
    face_tex = face.node_tree.nodes.new("ShaderNodeTexImage")
    face_tex.image = face_image
    face_tex.extension = 'EXTEND'
    face.node_tree.links.new(face_tex.outputs['Color'], face.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
    jacket = fabric(mat("MvpJacket", (0.73, 0.75, 0.71), 0.80), cloth_image, cloth_normal, hair_image, 0.50)
    navy = fabric(mat("MvpNavy", (0.012, 0.025, 0.056), 0.82), cloth_image, cloth_normal, hair_image, 0.66)
    pants = fabric(mat("MvpPants", (0.018, 0.029, 0.052), 0.86), cloth_image, cloth_normal, hair_image, 0.44)
    navy2 = fabric(mat("MvpNavy2", (0.008, 0.015, 0.026), 0.87), cloth_image, cloth_normal, hair_image, 0.90)
    white = mat("MvpWhite", (0.88, 0.87, 0.81), 0.72)
    stripe = mat("MvpStripe", (0.91, 0.91, 0.89), 0.56)
    hair = mat("MvpHair", (0.009, 0.0065, 0.005), 0.86)
    shell_tex = hair.node_tree.nodes.new("ShaderNodeTexImage")
    shell_tex.image = hair_image
    shell_tex.extension = 'EXTEND'
    hair.node_tree.links.new(shell_tex.outputs['Color'], hair.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
    cards = masked_hair(hair_image)
    for material in (hair, cards):
        nodes, links = material.node_tree.nodes, material.node_tree.links
        texture = nodes.new('ShaderNodeTexImage')
        texture.image = cloth_normal
        texture.extension = 'EXTEND'
        normal = nodes.new('ShaderNodeNormalMap')
        normal.inputs['Strength'].default_value = 0.24
        links.new(texture.outputs['Color'], normal.inputs['Color'])
        links.new(normal.outputs['Normal'], nodes['Principled BSDF'].inputs['Normal'])
        texture = nodes.new('ShaderNodeTexImage')
        texture.image = cloth_image
        texture.extension = 'EXTEND'
        channels = nodes.new('ShaderNodeSeparateColor')
        links.new(texture.outputs['Color'], channels.inputs['Color'])
        links.new(channels.outputs['Green'], nodes['Principled BSDF'].inputs['Roughness'])
        links.new(channels.outputs['Blue'], nodes['Principled BSDF'].inputs['Metallic'])
    bag = fabric(mat("MvpBag", (0.009, 0.018, 0.036), 0.85), cloth_image, cloth_normal, hair_image, 0.85)
    rubber = mat("MvpRubber", (0.39, 0.43, 0.45), 0.84)
    stitch = fabric(mat("MvpStitch", (0.065, 0.080, 0.105), 0.85), cloth_image, cloth_normal, hair_image, 0.50)

    root = bpy.data.objects.new("AvatarRoot", None)
    bpy.context.collection.objects.link(root)
    root.empty_display_size = 0.1

    torso_rings = [(0.754, HEM_WIDTH / 2 - 0.006, 0.109, 0), (0.779, HEM_WIDTH / 2, 0.116, 0),
                   (0.802, 0.174, 0.120, 0), (0.827, 0.169, 0.118, 0),
                   (0.857, 0.160, 0.112, 0), (0.885, 0.150, 0.106, 0),
                   (0.923, WAIST_WIDTH / 2, 0.098, 0), (0.956, 0.144, 0.101, 0),
                   (0.995, 0.157, 0.112, -0.002), (1.039, 0.172, 0.119, -0.003),
                   (1.078, 0.181, 0.120, -0.002), (1.109, 0.179, 0.114, 0),
                   (1.140, 0.185, 0.108, 0), (1.166, 0.194, 0.099, 0),
                   (1.192, SHOULDER_WIDTH / 2 - 0.047, 0.090, 0),
                   (1.216, 0.176, 0.079, 0), (1.239, 0.132, 0.066, 0),
                   (1.256, 0.082, 0.053, 0), (1.264, 0.052, 0.045, 0)]
    torso = loft("Torso", torso_rings, jacket, 40, power=0.92)
    hem = loft("JacketHem", [(0.735, 0.155, 0.104, 0), (0.745, 0.160, 0.111, 0),
                             (0.758, 0.164, 0.114, 0), (0.779, 0.166, 0.117, 0)], navy2, 32, power=0.92)
    piping = loft("HemPiping", [(0.777, 0.168, 0.118, 0), (0.781, 0.169, 0.119, 0)], white, 32, power=0.92)
    for obj in (torso, hem, piping):
        for vertex in obj.data.vertices:
            x, y, z = vertex.co
            a = math.atan2(y, x)
            bottom = math.exp(-((z - 0.79) / 0.085) ** 2)
            armpit = math.exp(-((z - 1.115) / 0.065) ** 2) * abs(math.cos(a)) ** 5
            crease = 0.0045 * bottom * math.sin(6 * a + z * 63) + 0.004 * armpit * math.sin(z * 125 + a * 3)
            crease += 0.60 * float(textile_height((a / math.tau) % 1, (z - 0.754) / 0.51, 'jacket'))
            vertex.co.x += math.cos(a) * crease
            vertex.co.y += math.sin(a) * crease
            vertex.co.z += bottom * (-0.012 * math.sin(a) + 0.003 * math.sin(3 * a))
        obj.parent = root
    collar_z = HEAD_RINGS[0][0] - NECK_EXPOSED
    collar = loft("Collar", [(1.245, 0.073, 0.058, 0), (1.254, 0.061, 0.051, 0),
                            (collar_z, 0.052, 0.045, 0)], navy2, 24)
    for vertex in collar.data.vertices:
        x, y, z = vertex.co
        vertex.co.z += 0.030 * max(0, y / 0.058) * min(1, max(0, (z - 1.245) / 0.018))
    collar.parent = root
    zip_points = [(0, -ry - 0.003, z) for z, rx, ry, cy in torso_rings]
    ribbon("Placket", zip_points, 0.014, 0.004, jacket).parent = root
    tube("Zip", [(x, y - 0.004, z) for x, y, z in zip_points], 0.0017, stitch).parent = root
    box("ZipPull", (0, -0.065, 1.241), (0.008, 0.004, 0.019), rubber, 0.002).parent = root
    for sign in (-1, 1):
        shoulder = [(sign * 0.064, 0.022, 1.258), (sign * 0.109, 0.037, 1.239),
                    (sign * 0.156, 0.040, 1.212), (sign * 0.185, 0.030, 1.183)]
        tube("ShoulderPiping" + str(sign), shoulder, 0.0021, white).parent = root
        tube("JacketSideSeam" + str(sign), [(sign * (rx + 0.001), 0, z) for z, rx, ry, cy in torso_rings[:14]], 0.0014, stitch).parent = root
        pocket_points = [(sign * 0.073, -0.095, 0.914), (sign * 0.102, -0.092, 0.884),
                         (sign * 0.124, -0.080, 0.853)]
        ribbon("JacketPocketFlap" + str(sign), pocket_points, 0.023, 0.005, jacket).parent = root
        tube("JacketPocket" + str(sign), [(x, y - 0.004, z) for x, y, z in pocket_points], 0.0016, navy2).parent = root

    for side, sx in (("LegL", -HIP_X), ("LegR", HIP_X)):
        pivot, mesh = limb(side, (sx, 0, HIP_Z), 0.085, 0.056, LEG_LENGTH, pants)
        pivot.parent = root
        sign = 1 if sx > 0 else -1
        verts, faces = [], []
        for i, (z, radius, ry, cy) in enumerate(limb_rings(side)):
            # 参考图裤腿外侧有一道清楚的白运动条。原先贴在纯侧缝，机位从
            # 正后方看是刀口侧视，几乎不可见；改到后外侧 23° 的弧面，
            # 沿腿的曲率铺约 3cm 宽，背面机位也能读成一条白线。
            for off in (-0.095, 0.095):
                a = 0.40 + off
                verts.append((sign * (radius + 0.005) * math.cos(a),
                              cy + (radius + 0.005) * math.sin(a), z))
            if i:
                faces.append((i * 2 - 2, i * 2 - 1, i * 2 + 1, i * 2))
        mesh_object(side + "_Stripe", verts, faces, stripe).parent = pivot
        outsole = loft(side + "_Outsole", [(0, 0.048, 0.096, -0.03),
                       (0.004, 0.062, 0.122, -0.035), (0.011, 0.062, 0.123, -0.035)], rubber, 20, power=0.75)
        sole = loft(side + "_ShoeSole", [(0.010, 0.061, 0.121, -0.035),
                    (0.019, 0.062, 0.122, -0.035), (0.031, 0.061, 0.120, -0.036),
                    (0.036, 0.058, 0.116, -0.034)], white, 20, power=0.76)
        upper = loft(side + "_Shoe", [(0.033, 0.057, 0.111, -0.034),
                    (0.055, 0.056, 0.113, -0.036), (0.074, 0.051, 0.096, -0.026),
                    (0.093, 0.046, 0.064, -0.002), (0.107, 0.043, 0.049, 0.006)], jacket, 20, power=0.8)
        for obj in (outsole, sole, upper):
            for vertex in obj.data.vertices:
                vertex.co.z += 0.012 * max(0, (-vertex.co.y - 0.093) / 0.065) ** 2
            obj.parent = pivot
            obj.location.z = -HIP_Z
        for panel_side in (-1, 1):
            panel_vertices = [(panel_side * 0.057, -0.077, -0.754), (panel_side * 0.058, -0.010, -0.750),
                              (panel_side * 0.045, 0.045, -0.728), (panel_side * 0.047, 0.018, -0.715),
                              (panel_side * 0.054, -0.038, -0.731), (panel_side * 0.056, -0.092, -0.743)]
            mesh_object(side + "_ShoePanel" + str(panel_side), panel_vertices, [(0, 1, 4, 5), (1, 2, 3, 4)], rubber).parent = pivot
        tube(side + "_ToeSeam", [(0.045 * math.sin(a), -0.084 - 0.055 * math.cos(a), -0.731)
             for a in np.linspace(-1.25, 1.25, 9)], 0.0017, white).parent = pivot
        for j in range(4):
            tube(side + "_Lace" + str(j), [(-0.032, -0.064 + j * 0.014, -0.716 + j * 0.005),
                 (0, -0.068 + j * 0.014, -0.712 + j * 0.005),
                 (0.032, -0.064 + j * 0.014, -0.716 + j * 0.005)], 0.002, white, 5).parent = pivot

    for side, sx in (("ArmL", -SHOULDER_X), ("ArmR", SHOULDER_X)):
        pivot, mesh = limb(side, (sx, 0, SHOULDER_Z), 0.057, 0.032, ARM_LENGTH, navy)
        pivot.parent = root
        sign = 1 if sx > 0 else -1
        loft(side + "_Cuff", [(-0.469, 0.034, 0.038, 0), (-0.476, 0.032, 0.035, 0),
                              (-0.487, 0.028, 0.031, 0), (-0.502, 0.025, 0.028, 0)], navy2, 16, folds=0.022).parent = pivot
        loft(side + "_CuffPiping", [(-0.476, 0.033, 0.036, 0), (-0.481, 0.032, 0.035, 0)], white, 16).parent = pivot
        tube(side + "_SleevePiping", [(sign * (rx + 0.0005), -0.004, z)
             for z, rx, ry, cy in limb_rings(side)[1:-2]], 0.0018, white).parent = pivot
        loft(side + "_Palm", [(-0.493, 0.011, 0.017, 0), (-0.513, 0.0125, 0.024, -0.003),
                             (-0.533, 0.0125, 0.027, -0.004), (-0.553, 0.011, 0.026, -0.008)], skin, 16, power=0.70).parent = pivot
        loft(side + "_FourFingers", [(-0.546, 0.011, 0.026, -0.008),
             (-0.563, 0.011, 0.025, -0.010), (-0.579, 0.010, 0.022, -0.017),
             (-0.588, 0.008, 0.020, -0.025), (-0.592, 0.003, 0.015, -0.028)], skin, 16, power=0.62).parent = pivot
        thumb = loft(side + "_Thumb", [(-0.520, 0.010, 0.011, -0.019),
                     (-0.538, 0.010, 0.012, -0.028), (-0.551, 0.009, 0.010, -0.035),
                     (-0.558, 0.004, 0.005, -0.036)], skin, 12)
        thumb.location.x = -sign * 0.011
        thumb.parent = pivot

    loft("Neck", [(1.249, 0.059, 0.048, 0.013), (1.269, 0.048, 0.040, 0.013),
                  (1.294, 0.042, 0.037, 0.011), (1.327, 0.043, 0.039, 0.010),
                  (1.367, 0.055, 0.049, 0.008)], skin, 24).parent = root
    levels = sorted(set([r[0] for r in HEAD_RINGS] + [1.398, 1.417, 1.442, 1.449, 1.466, 1.475, 1.490, 1.498]))
    rings = [(z, *[float(np.interp(z, [r[0] for r in HEAD_RINGS], [r[i] for r in HEAD_RINGS])) for i in (1, 2, 3)]) for z in levels]
    head = loft("Head", rings, face, 36)
    for vertex in head.data.vertices:
        x, y, z = vertex.co
        if y < 0:
            vertex.co.y = face_y(x, z)
    face_uv(head)
    head.parent = root
    for sign in (-1, 1):
        ear = sphere("Ear" + str(sign), (sign * 0.113, -0.012, 1.446), (0.014, 0.019, 0.030), skin, 12, 8)
        ear.parent = root
        helix = [(sign * (0.125 + 0.0015 * math.sin(a)), -0.014 + 0.014 * math.cos(a),
                  1.449 + 0.024 * math.sin(a)) for a in np.linspace(-2.1, 2.9, 10)]
        tube("EarHelix" + str(sign), helix, 0.0023, skin).parent = root
        sphere("EarLobe" + str(sign), (sign * 0.119, -0.013, 1.423), (0.008, 0.010, 0.010), skin, 10, 7).parent = root
        x, z = sign * EYE_X, EYE_Z
        vertices, faces = [(x, face_y(x, z) - 0.0022, z)], []
        for ring, radius in enumerate((0.38, 0.74, 1.0)):
            for j in range(24):
                a = math.tau * j / 24
                px = x + EYE_HALF_WIDTH * 1.08 * radius * math.cos(a)
                pz = z + EYE_HALF_HEIGHT * 1.25 * radius * math.sin(a) + sign * (px - x) * 0.05
                vertices.append((px, face_y(px, pz) - 0.0006 - 0.0016 * (1 - radius * radius), pz))
                current = 1 + ring * 24 + j
                nxt = 1 + ring * 24 + (j + 1) % 24
                faces.append((0, current, nxt) if ring == 0 else (current - 24, current, nxt, nxt - 24))
        eye = mesh_object("EyeSocket" + str(sign), vertices, faces, face)
        face_uv(eye)
        eye.parent = root
        for upper in (-1, 1):
            points = []
            for t in np.linspace(-1, 1, 11):
                px = x + t * EYE_HALF_WIDTH
                pz = z + upper * EYE_HALF_HEIGHT * math.sqrt(max(0, 1 - t * t)) + sign * (px - x) * 0.05
                points.append((px, face_y(px, pz) - 0.0010, pz))
            eyelid = tube("Eyelid" + str(sign) + str(upper), points, 0.00085, face)
            face_uv(eyelid)
            eyelid.parent = root

    vertices, faces = [], []
    for j, z in enumerate(np.linspace(1.429, 1.488, 8)):
        for i, x in enumerate(np.linspace(-0.016, 0.016, 7)):
            vertices.append((x, face_y(x, z) - 0.00035, z))
            if i and j:
                k = j * 7 + i
                faces.append((k - 8, k - 1, k, k - 7))
    nose = mesh_object("NoseBridgeTip", vertices, faces, face)
    face_uv(nose)
    nose.parent = root
    for upper in (False, True):
        vertices, faces = [], []
        for j, t in enumerate(np.linspace(-1, 1, 13)):
            x = t * 0.023
            middle = 1.405 - 0.001 * math.cos(t * math.pi)
            edge = middle + (0.0040 if upper else -0.0048) * (1 - t * t)
            for z, depth in [(middle, 0.0009), ((middle + edge) / 2, 0.0020), (edge, 0.0004)]:
                vertices.append((x, face_y(x, z) - depth * (1 - t * t), z))
            if j:
                for i in range(2):
                    k = j * 3 + i
                    faces.append((k - 3, k - 2, k + 1, k))
        lip = mesh_object("LipUpper" if upper else "LipLower", vertices, faces, face)
        face_uv(lip)
        lip.parent = root

    vertices, faces = [(0, 0.013, height)], []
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
    cap = mesh_object("HairCap", vertices, faces, hair)
    cap.parent = root
    hair_profile = [(1.283, 0.104, 0.100), (1.302, 0.117, 0.113),
                    (1.326, 0.125, 0.124), (1.350, 0.126, 0.131),
                    (1.387, 0.129, 0.140),
                    (1.425, 0.126, 0.145), (1.467, 0.130, 0.149),
                    (1.510, 0.127, 0.144), (1.551, 0.117, 0.130),
                    (1.580, 0.094, 0.107), (1.604, 0.057, 0.068),
                    (1.616, 0.026, 0.032), (height, 0.002, 0.002)]

    def hair_radius(z, angle, lift=0):
        profile = np.asarray(hair_profile)
        zs = profile[:, 0]
        k = int(np.clip(np.searchsorted(zs, z) - 1, 0, len(zs) - 2))
        span = zs[k + 1] - zs[k]
        t = float(np.clip((z - zs[k]) / span, 0, 1))
        radii = []
        for axis in (1, 2):
            slopes = np.gradient(profile[:, axis], zs)
            r = (2 * t ** 3 - 3 * t ** 2 + 1) * profile[k, axis]
            r += (t ** 3 - 2 * t ** 2 + t) * span * slopes[k]
            r += (-2 * t ** 3 + 3 * t ** 2) * profile[k + 1, axis]
            r += (t ** 3 - t ** 2) * span * slopes[k + 1]
            radii.append(float(r))
        tuck = 0.024 * math.exp(-((z - 1.446) / 0.043) ** 2 - (math.cos(angle) / 0.43) ** 2)
        flow = 0.0048 * math.sin(angle * 6 + z * 15) + 0.0028 * math.sin(angle * 13 - z * 9)
        flow *= math.exp(-((z - 1.423) / 0.107) ** 2)
        return radii[0] - tuck + lift + flow, radii[1] + lift + flow

    for vertex in cap.data.vertices:
        x, y, z = vertex.co
        if z >= height - 0.0001:
            continue
        angle = math.atan2(x, 0.013 - y)
        rx, ry = hair_radius(z, angle, -0.0025)
        vertex.co.x = rx * math.sin(angle)
        vertex.co.y = 0.013 - ry * math.cos(angle)
    vertices, faces = [], []
    rings = (1.571, 1.529, 1.480, 1.425, 1.373, 1.352, 1.331, 1.309)
    for j, z in enumerate(rings):
        for i in range(29):
            a = 0.82 + (math.tau - 1.64) * i / 28
            rx, ry = hair_radius(z, a, -0.0025)
            # 底缘做不规则的束状缺口，避免一刀切的“头盔下沿”。
            edge = (0.006 * math.sin(a * 6 + 1.1) + 0.003 * math.sin(a * 11 - 0.4)
                    if j == len(rings) - 1 else 0.003 * math.sin(a * 3))
            vertices.append((rx * math.sin(a), 0.013 - ry * math.cos(a), z + edge))
            if i and j:
                k = j * 29 + i
                faces.append((k - 30, k - 1, k, k - 29))
    middle = mesh_object("HairMiddleVolume", vertices, faces, hair)
    middle.parent = root
    for shell in (cap, middle):
        for loop in shell.data.loops:
            x, y, z = shell.data.vertices[loop.vertex_index].co
            angle = math.atan2(x, 0.013 - y) % math.tau
            shell.data.uv_layers.active.data[loop.index].uv = (0.001 + angle / math.tau * 0.498,
                                                              (z - HAIR_NAPE_Z) / (height - HAIR_NAPE_Z))
    for i in range(HAIR_CARD_COUNT):
        angle = 0.74 + (math.tau - 1.48) * i / (HAIR_CARD_COUNT - 1)
        root_z = (1.614, 1.573, 1.521, 1.596, 1.499)[i % 5] - 0.004 * math.sin(i * 1.7)
        tip = HAIR_NAPE_Z + (0.000, 0.018, 0.032, 0.010, 0.025)[i % 5]
        tip += 0.023 * max(0, math.cos(angle)) + 0.007 * math.sin(angle * 2.3)
        # 每 4 束留一撮更长的发尾，穿出壳底 1–2cm，破掉一刀切的发底缘。
        if i % 4 == 0:
            tip -= 0.012
        rows = []
        for j, t in enumerate((0, 0.06, 0.17, 0.34, 0.52, 0.70, 0.86, 1.0)):
            z = root_z + (tip - root_z) * t
            # 每隔 4 根留一束在发壳外，给发顶一点真实的束状起伏；
            # 全部外扩会连成“螺纹帽”，所以只让少量发束露头。
            tuck = 0.0012 if i % 4 == 0 else 0.0040
            lift = -tuck * (1 - t) ** 4 + 0.0015 + 0.0006 * (i % 3) + 0.001 * math.sin(t * math.pi)
            lift += 0.0020 if i % 4 == 0 else 0.0
            # 发梢轻微外翻，形成参考图那种“波波头收尾”而不是贴脖子的光滑壳。
            lift += (0.0035 + (0.0020 if i % 3 == 0 else 0.0)) * t ** 3
            rx, ry = hair_radius(z, angle, lift)
            rows.append((z, rx, ry))
        hair_card(f"HairLock{i:02}", angle, 0.18 + 0.025 * math.sin(i * 1.4), rows, cards, hair_radius, i).parent = root
    for i in range(BANG_CARD_COUNT):
        angle = (-0.67, -0.36, -0.045, 0.28, 0.63)[i]
        bottom = (1.500, 1.519, 1.526, 1.513, 1.497)[i]
        rows = []
        for z in np.linspace(1.604 - i * 0.003, bottom, 8):
            rx, ry = hair_radius(z, angle, 0.0015)
            rows.append((z, rx, ry))
        bang = hair_card(f"HairBang{i:02}", angle, 0.30, rows, cards, hair_radius, i + 1)
        for vertex in bang.data.vertices:
            t = (1.604 - vertex.co.z) / (1.604 - bottom)
            vertex.co.x += 0.009 * math.sin(t * math.pi / 2)
        bang.parent = root
    for i in range(FLYAWAY_COUNT):
        angle = 0.74 + (math.tau - 1.48) * i / (FLYAWAY_COUNT - 1)
        root_z = 1.485 + 0.035 * math.sin(i * 2)
        rows = []
        for j, z in enumerate(np.linspace(root_z, HAIR_NAPE_Z + 0.024 + 0.011 * (i % 3), 5)):
            rx, ry = hair_radius(z, angle, 0.002 + 0.013 * (j / 4) ** 2)
            rows.append((z, rx, ry))
        hair_card(f"HairFlyaway{i:02}", angle, 0.024, rows, cards, hair_radius, i + 2).parent = root

    for obj in root.children:
        if obj.type == 'MESH' and obj.name.startswith('Hair'):
            outward_hair_normals(obj, hair_radius)

    bag_rings = [(0.0, 0.24, 0.27), (0.018, 0.37, 0.39), (0.040, 0.46, 0.46),
                 (0.075, 0.49, 0.49), (0.115, 0.495, 0.505), (0.18, 0.49, 0.50),
                 (0.235, 0.47, 0.49), (0.285, 0.475, 0.48), (0.34, 0.455, 0.47),
                 (0.39, 0.43, 0.43), (0.428, 0.365, 0.37), (0.452, 0.25, 0.26),
                 (0.465, 0.045, 0.07)]
    loft("Bag", [(bag_bottom + h * bag_height / 0.465, w * bag_width, d * bag_depth, bag_y)
         for h, w, d in bag_rings], bag, 28, power=0.82, folds=0.006).parent = root
    lid_rings = [(bag_bottom + h * bag_height / 0.465 + 0.0010,
                  w * bag_width + 0.0008, d * bag_depth + 0.0008, bag_y)
                 for h, w, d in bag_rings if h >= 0.34]
    loft("BagLid", lid_rings, bag, 28, power=0.82, folds=0.006).parent = root
    pocket_y = bag_y + bag_depth / 2 - 0.009
    loft("BagPocket", [(0.766, 0.090, 0.036, pocket_y), (0.784, 0.130, 0.052, pocket_y),
         (0.804, 0.145, 0.059, pocket_y), (0.831, 0.151, 0.063, pocket_y),
         (0.875, 0.149, 0.060, pocket_y), (0.915, 0.147, 0.061, pocket_y),
         (0.953, 0.146, 0.061, pocket_y), (0.979, 0.132, 0.048, pocket_y),
         (0.991, 0.099, 0.033, pocket_y)], bag, 24, power=0.79).parent = root
    bag_surface = surface_tree([bpy.data.objects['Bag'], bpy.data.objects['BagLid']])
    pocket_surface = surface_tree([bpy.data.objects['BagPocket']])
    for sign in (-1, 1):
        side = "L" if sign < 0 else "R"
        pocket = loft("BagSide" + side, [(0.770, 0.023, 0.048, bag_y),
                      (0.79, 0.035, 0.066, bag_y), (0.925, 0.034, 0.065, bag_y),
                      (0.947, 0.030, 0.061, bag_y)], bag, 16, power=0.72)
        pocket.location.x = sign * bag_width * 0.51
        pocket.parent = root
        tube("BagSideRim" + side, [(sign * (bag_width * 0.51 + 0.030 * math.cos(a)),
             bag_y + 0.061 * math.sin(a), 0.947) for a in np.linspace(0, math.tau, 17)], 0.0024, stitch).parent = root
        strap_points = [(sign * 0.107, 0.134, 1.128), (sign * 0.126, 0.078, 1.215),
                        (sign * 0.125, 0.014, 1.250), (sign * 0.124, -0.062, 1.217),
                        (sign * 0.115, -0.099, 1.112), (sign * 0.109, -0.086, 0.973),
                        (sign * 0.124, -0.080, 0.875), (sign * 0.171, 0.001, 0.811),
                        (sign * 0.154, 0.119, 0.788)]
        strap_curve = curved_path(strap_points)
        strap_widths = np.interp(np.linspace(0, 8, len(strap_curve)), np.arange(9),
                                 np.array([0.78, 0.98, 1.0, 1.0, 0.94, 0.58, 0.46, 0.46, 0.50]) * STRAP_WIDTH)
        ribbon("BagStrap" + side, strap_curve, strap_widths, STRAP_THICKNESS, navy2).parent = root
        seam_points = [(x - sign * STRAP_WIDTH * taper * 0.34, y - STRAP_THICKNESS * 0.55, z)
                       for (x, y, z), taper in zip(strap_points[2:7], (1, 1, 0.94, 0.58, 0.46))]
        tube("StrapStitch" + side, curved_path(seam_points), 0.00065, stitch, 4).parent = root
        buckle_x, buckle_y, buckle_z = sign * 0.112, -0.100, 0.948
        buckle = [(buckle_x - 0.014, buckle_y, buckle_z - 0.012),
                  (buckle_x + 0.014, buckle_y, buckle_z - 0.012),
                  (buckle_x + 0.014, buckle_y, buckle_z + 0.012),
                  (buckle_x - 0.014, buckle_y, buckle_z + 0.012),
                  (buckle_x - 0.014, buckle_y, buckle_z - 0.012)]
        tube("StrapBuckle" + side, buckle, 0.0022, stitch).parent = root
        tube("StrapBuckleBar" + side, [(buckle_x - 0.014, buckle_y, buckle_z),
             (buckle_x + 0.014, buckle_y, buckle_z)], 0.002, stitch).parent = root
    vertices, faces = [], []
    for i, x in enumerate(np.linspace(-0.115, 0.115, 15)):
        y = -0.120 * math.sqrt(1 - (x / 0.181) ** 2) - 0.009
        vertices.extend([(x, y, 1.064), (x, y, 1.084), (x, y + 0.006, 1.064), (x, y + 0.006, 1.084)])
        if i:
            k = i * 4
            faces += [(k - 4, k, k + 1, k - 3), (k - 2, k - 1, k + 3, k + 2),
                      (k - 3, k + 1, k + 3, k - 1), (k - 4, k - 2, k + 2, k)]
    mesh_object("ChestStrap", vertices, faces, navy2).parent = root
    box("ChestBuckle", (0.014, -0.134, 1.074), (0.032, 0.009, 0.026), stitch, 0.004).parent = root
    handle_path = curved_path([(-0.045, 0.178, 1.178), (-0.040, 0.180, 1.214),
                              (0, 0.180, 1.224), (0.040, 0.180, 1.214), (0.045, 0.178, 1.178)])
    tube("BagHandle", handle_path, 0.009, navy2, 8).parent = root
    zip_path = curved_path([(-0.164, 0.299, 0.804), (-0.170, 0.300, 1.041),
                           (-0.144, 0.290, 1.126), (-0.089, 0.277, 1.168),
                           (0, 0.274, 1.183), (0.089, 0.277, 1.168),
                           (0.144, 0.290, 1.126), (0.170, 0.300, 1.041), (0.164, 0.299, 0.804)])
    zip_path = [surface_point(bag_surface, point) for point in zip_path]
    tube("BagMainZip", zip_path, 0.0027, stitch).parent = root
    tube("BagZipBinding", [surface_point(bag_surface, (x, y, z - 0.006), 0.0008)
         for x, y, z in zip_path], 0.0026, navy2).parent = root
    pocket_path = curved_path([(-0.130, pocket_y + 0.041, 0.798), (-0.137, pocket_y + 0.039, 0.926),
                   (-0.115, pocket_y + 0.042, 0.974), (0, pocket_y + 0.058, 0.982),
                   (0.115, pocket_y + 0.042, 0.974), (0.137, pocket_y + 0.039, 0.926),
                   (0.130, pocket_y + 0.041, 0.798)])
    pocket_path = [surface_point(pocket_surface, point, 0.0010) for point in pocket_path]
    tube("BagPocketSeam", pocket_path, 0.0017, stitch).parent = root
    for i, (x, y, z) in enumerate(zip_path[::2]):
        box("BagZipTooth" + str(i), (x, y + 0.001, z), (0.004, 0.002, 0.003), stitch, 0).parent = root
    for i, point in enumerate(((0.157, 0.309, 1.073), (0.118, pocket_y + 0.051, 0.96))):
        x, y, z = surface_point(bag_surface if i == 0 else pocket_surface, point, 0.003)
        tube("BagZipPull" + str(i), [(x, y, z), (x + 0.005, y + 0.012, z - 0.020),
             (x - 0.004, y + 0.014, z - 0.040), (x - 0.012, y + 0.011, z - 0.035),
             (x - 0.010, y + 0.005, z - 0.016), (x, y, z)], 0.0025, stitch).parent = root
    box("BagLabel", surface_point(bag_surface, (0, 0, 1.052), 0.0015), (0.041, 0.003, 0.025), stitch, 0.001).parent = root
    for i, (x, y, z) in enumerate(zip_path[2:-2]):
        tube("BagStitch" + str(i), [surface_point(bag_surface, (x - 0.002, y, z - 0.009), 0.0010),
             surface_point(bag_surface, (x + 0.002, y, z - 0.009), 0.0010)], 0.00065, rubber, 4).parent = root
    for i in range(9):
        x = -0.106 + i * 0.009
        tube("BagWear" + str(i), [surface_point(pocket_surface, (x, 0, 0.819 + (i % 3) * 0.002), 0.0005),
             surface_point(pocket_surface, (x + 0.003, 0, 0.823 + (i % 3) * 0.002), 0.0005)], 0.0004, stitch, 4).parent = root
    for pivot_name in ('ArmL', 'ArmR', 'LegL', 'LegR'):
        pivot = bpy.data.objects[pivot_name]
        is_arm = pivot_name.startswith('Arm')
        for obj in pivot.children:
            if not obj.name.endswith(('_Mesh', '_SleevePiping', '_Stripe')):
                continue
            for vertex in obj.data.vertices:
                x, y, z = vertex.co
                angle = math.atan2(y, x)
                center = 0.275 if is_arm else 0.402
                zone = math.exp(-((z + center) / 0.070) ** 2)
                diagonal = math.sin(z * (143 if is_arm else 121) + 2.4 * angle)
                crease = (0.0032 if is_arm else 0.0025) * zone * diagonal
                crease += (0.30 if is_arm else 0.16) * float(textile_height((angle / math.tau) % 1,
                                                -z / (ARM_LENGTH if is_arm else LEG_LENGTH), 'sleeve' if is_arm else 'pants'))
                crease += 0.001 * math.exp(-((z + 0.105) / 0.048) ** 2) * math.sin(angle * 3 + z * 78)
                vertex.co.x += math.cos(angle) * crease
                vertex.co.y += math.sin(angle) * crease
                vertex.co.z += zone * 0.004 * math.sin(2 * angle + z * 11)
    for obj in root.children:
        if obj.type != 'MESH' or not obj.name.startswith('Bag') or obj.name.startswith(('BagStrap', 'BagHandle')):
            continue
        for vertex in obj.data.vertices:
            x, y, z = vertex.co + obj.location
            front = max(0, min(1, (y - BASE_BAG_Y - 0.035) / 0.055))
            lower = math.exp(-((z - 0.811) / 0.040) ** 2)
            corner = math.exp(-((abs(x) - 0.133) / 0.043) ** 2)
            sag = -0.007 * math.exp(-((z - 0.931) / 0.100) ** 2 - ((x - 0.025) / 0.125) ** 2)
            crease = 0.008 * lower * math.sin(z * 163 + x * 32) + 0.005 * corner * math.sin(z * 111 + abs(x) * 19)
            vertex.co.y += front * (sag + crease)
            vertex.co.z += front * 0.003 * math.sin(x * 18 + z * 14) * math.exp(-((z - 0.86) / 0.16) ** 2)
    bpy.context.view_layer.update()
    apply_dimensions(root)
    textile_materials = {'MvpJacket': 'jacket', 'MvpNavy': 'sleeve', 'MvpPants': 'pants',
                         'MvpBag': 'bag', 'MvpNavy2': 'bag', 'MvpStitch': 'bag'}
    for obj in root.children_recursive:
        if obj.type != 'MESH' or not obj.data.materials:
            continue
        kind = textile_materials.get(obj.data.materials[0].name)
        if kind is None:
            continue
        ox, oy = TEXTILE_TILES[kind]
        for uv in obj.data.uv_layers.active.data:
            u, v = uv.uv
            uv.uv = (ox + 0.002 + min(1, max(0, u)) * 0.246,
                     oy + 0.002 + min(1, max(0, v)) * 0.496)
    return root


def apply_dimensions(root):
    head_prefixes = ('Head', 'Hair', 'Neck', 'Ear', 'Eye', 'Brow', 'Nose', 'Lip')
    width_scale = HEAD_WIDTH / BASE_HEAD_WIDTH
    height_scale = (HEIGHT - 1.263) / (BASE_HEIGHT - 1.263)
    bag_scale = Vector((BAG_WIDTH / (BASE_BAG_SIZE[0] * 1.02 + 0.070), BAG_DEPTH / BASE_BAG_SIZE[1], BAG_HEIGHT / BASE_BAG_SIZE[2]))
    for obj in root.children_recursive:
        if obj.type != 'MESH':
            continue
        is_head, is_bag = obj.name.startswith(head_prefixes), obj.name.startswith('Bag')
        is_arm = obj.parent is not None and obj.parent.name in ('ArmL', 'ArmR')
        if not is_head and not is_bag and not is_arm:
            continue
        world, inverse = obj.matrix_world.copy(), obj.matrix_world.inverted()
        for vertex in obj.data.vertices:
            point = world @ vertex.co
            if is_arm:
                sign = -1 if obj.parent.name == 'ArmL' else 1
                point.x -= sign * (ARM_INSET + (0.49 - SHOULDER_WIDTH) / 2)
                point.y -= max(0, SHOULDER_Z - point.z - 0.24) * math.tan(math.radians(ELBOW_BEND_DEG))
            elif is_head:
                point.x *= width_scale
                # 身高只改变颈部以上，固定肩髋枢轴及根节点不参与缩放。
                point.z = 1.263 + (point.z - 1.263) * height_scale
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
    assert 16000 <= triangles <= 20000, triangles
    assert len(raw) <= 8 * 1024 * 1024
    assert len(materials) <= 13 and len(opaque) <= 13
    assert all(m.get('alphaMode', 'OPAQUE') in ('OPAQUE', 'MASK') for m in materials)
    assert len(gltf.get('images', [])) <= 4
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
        assert {side + suffix for suffix in ('_Mesh', *suffixes)} <= children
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
    inward_hair_triangles = 0
    for name, node in names.items():
        if not name.startswith('Hair') or 'mesh' not in node:
            continue
        primitive = gltf['meshes'][node['mesh']]['primitives'][0]
        accessor = gltf['accessors'][primitive['indices']]
        view = gltf['bufferViews'][accessor['bufferView']]
        offset = binary_start + view.get('byteOffset', 0) + accessor.get('byteOffset', 0)
        dtype = {5121: 'u1', 5123: '<u2', 5125: '<u4'}[accessor['componentType']]
        indices = np.frombuffer(raw, dtype=dtype, count=accessor['count'], offset=offset).reshape(-1, 3)
        vertices = world_positions[name][indices]
        centers = vertices.mean(axis=1)
        normals = np.cross(vertices[:, 1] - vertices[:, 0], vertices[:, 2] - vertices[:, 0])
        radial = np.stack((centers[:, 0] / 0.128 ** 2,
                           np.maximum(-0.025, centers[:, 1] - 1.48) / 0.142 ** 2,
                           (centers[:, 2] + 0.013) / 0.140 ** 2), axis=1)
        inward_hair_triangles += int(np.sum(np.einsum('ij,ij->i', normals, radial) < -1e-10))
    assert inward_hair_triangles == 0, inward_hair_triangles
    all_positions = np.concatenate(points)
    gltf_bounds = [[float(all_positions[:, axis].min()), float(all_positions[:, axis].max())] for axis in range(3)]
    assert abs(gltf_bounds[1][0]) < 0.0001 and abs(gltf_bounds[1][1] - HEIGHT) < 0.0001, gltf_bounds
    assert world_positions['NoseBridgeTip'][:, 2].mean() > world_positions['Head'][:, 2].mean()
    for side in ('ArmL', 'ArmR'):
        assert world_positions[side + '_FourFingers'][:, 1].min() >= SHOULDER_Z - ARM_LENGTH - 0.10
    bounds = [gltf_bounds[0], [-gltf_bounds[2][1], -gltf_bounds[2][0]], gltf_bounds[1]]
    hair_count = sum(name.startswith(('HairLock', 'HairBang')) for name in names)
    flyaway_count = sum(name.startswith('HairFlyaway') for name in names)
    assert 60 <= hair_count <= 80 and 6 <= flyaway_count <= 8
    assert {'Bag', 'BagLid', 'BagPocket', 'BagSideL', 'BagSideR', 'BagStrapL', 'BagStrapR', 'ChestStrap'} <= set(names)
    shoulder_points = np.concatenate([world_positions[name] for name in ('Torso', 'ArmL_Mesh', 'ArmR_Mesh')])
    shoulder_points = shoulder_points[(shoulder_points[:, 1] >= 1.155) & (shoulder_points[:, 1] <= 1.26)]
    shoulder_width = float(np.ptp(shoulder_points[:, 0]))
    assert shoulder_width <= 0.50, shoulder_width
    pack = np.concatenate([world_positions[name] for name in ('Bag', 'BagSideL', 'BagSideR')])
    pack_width = float(np.ptp(pack[:, 0]))
    assert 0.66 <= pack_width / SHOULDER_WIDTH <= 0.74, pack_width
    def image_binding(texture_info):
        source = gltf['textures'][texture_info['index']]['source']
        return gltf['images'][source]['name']

    face_material = next(m for m in materials if m['name'] == 'MvpFace')
    assert image_binding(face_material['pbrMetallicRoughness']['baseColorTexture']) == 'face_atlas'
    assert image_binding(masked[0]['pbrMetallicRoughness']['baseColorTexture']) == 'hair_atlas'
    for name in ('MvpJacket', 'MvpNavy', 'MvpPants', 'MvpBag'):
        material = next(m for m in materials if m['name'] == name)
        assert image_binding(material['normalTexture']) == 'cloth_normal'
        assert image_binding(material['pbrMetallicRoughness']['metallicRoughnessTexture']) == 'cloth_orm'
    image_sizes = []
    for image in gltf.get('images', []):
        assert image.get('mimeType') == 'image/png' and 'bufferView' in image
        view = gltf['bufferViews'][image['bufferView']]
        offset = binary_start + view.get('byteOffset', 0)
        assert raw[offset:offset + 8] == b'\x89PNG\r\n\x1a\n'
        width, height = struct.unpack_from('>II', raw, offset + 16)
        image_sizes.append([image.get('name', 'embedded'), width, height])
    assert sorted((width, height) for name, width, height in image_sizes) == [(512, 512), (1024, 1024), (1024, 1024), (1024, 1024)]
    texture_mib = sum(width * height * 4 * 4 / 3 for name, width, height in image_sizes) / 1024 ** 2
    assert texture_mib <= 24
    audit = {'round': ROUND, 'iteration': ITERATION, 'bytes': len(raw), 'triangles': triangles,
             'material_count': len(materials), 'opaque_materials': len(opaque), 'texture_rgba8_mip_mib': texture_mib,
             'shoulder_envelope_m': shoulder_width, 'pack_envelope_m': pack_width, 'pack_shoulder_ratio': pack_width / SHOULDER_WIDTH,
             'strap_width_m': STRAP_WIDTH, 'strap_thickness_m': STRAP_THICKNESS, 'neck_exposed_m': NECK_EXPOSED,
             'flyaway_cards': flyaway_count, 'elbow_bend_deg': ELBOW_BEND_DEG,
             'inward_hair_triangles': inward_hair_triangles,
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
        ('detail', (0.95, 1.10, 1.39), (0.05, 0.055, 1.09), 0.68),
        ('back-three-quarter', (2.4, 3.4, 1.05), (0, 0, 0.86), 1.82),
    ]:
        scene.render.resolution_y = 512 if name in ('head', 'detail') else 768
        cam.location = location
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cam_data.ortho_scale = scale
        scene.render.filepath = os.path.join(PREVIEW_DIR, f"round-{ROUND}-{name}.png")
        start = time.perf_counter()
        bpy.ops.render.render(write_still=True)
        timings[name] = round(time.perf_counter() - start, 3)
        print('PREVIEW', name, timings[name], scene.render.filepath)
        shutil.copyfile(scene.render.filepath, os.path.join(PREVIEW_DIR, f"round-{ROUND}-i{ITERATION}-{name}.png"))
    pose_children = ('LegL_Mesh', 'LegR_Mesh', 'LegL_Shoe', 'LegR_Shoe',
                     'ArmL_Mesh', 'ArmR_Mesh', 'ArmL_FourFingers', 'ArmR_FourFingers')

    def centroid(name):
        obj = bpy.data.objects[name]
        return obj.matrix_world @ (sum((v.co for v in obj.data.vertices), Vector()) / len(obj.data.vertices))

    rest_centroids = {name: centroid(name) for name in pose_children}
    poses, displacements = {}, {}
    for phase in (-1, 1):
        for side in ('LegL', 'LegR', 'ArmL', 'ArmR'):
            obj = bpy.data.objects[side]
            obj.rotation_mode = 'XYZ'
            direction = 1 if side.endswith('L') else -1
            angle = math.radians(40 if side.startswith('Leg') else -30)
            obj.rotation_euler.x = phase * direction * angle
        bpy.context.view_layer.update()
        displacements[str(phase)] = {name: (centroid(name) - rest_centroids[name]).length for name in pose_children}
        assert all(distance > 0.03 for distance in displacements[str(phase)].values()), displacements
        for view, location in [('front', (0, -4, 0.83)), ('side', (4, 0, 0.83)), ('back', (0, 4, 0.83))]:
            scene.render.resolution_y = 768
            cam.location = location
            cam.rotation_euler = (Vector((0, 0, 0.83)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
            cam_data.ortho_scale = 1.86
            name = f"swing-{'plus' if phase > 0 else 'minus'}-{view}"
            scene.render.filepath = os.path.join(PREVIEW_DIR, f"round-{ROUND}-{name}.png")
            start = time.perf_counter()
            bpy.ops.render.render(write_still=True)
            timings[name] = round(time.perf_counter() - start, 3)
            shutil.copyfile(scene.render.filepath, os.path.join(PREVIEW_DIR, f"round-{ROUND}-i{ITERATION}-{name}.png"))
        poses[str(phase)] = {side: list(bpy.data.objects[side].rotation_euler) for side in ('LegL', 'LegR', 'ArmL', 'ArmR')}
    for side in ('LegL', 'LegR', 'ArmL', 'ArmR'):
        bpy.data.objects[side].rotation_euler = (0, 0, 0)
    bpy.context.view_layer.update()
    assert all(seconds <= 20 for seconds in timings.values()), timings
    return {'source': 'reimported GLB', 'seconds': timings, 'pose_test_euler_radians': poses,
            'pose_child_displacements_m': displacements}


if __name__ == "__main__":
    root = build()
    export(root)
    audit = validate(root)
    reset()
    bpy.ops.import_scene.gltf(filepath=OUT_GLB)
    bpy.context.view_layer.update()
    audit['previews'] = preview()
    with open(OUT_GLB, 'rb') as stream:
        audit['glb_sha256'] = hashlib.sha256(stream.read()).hexdigest()
    audit_path = os.path.join(PREVIEW_DIR, f"round-{ROUND}-audit.json")
    with open(audit_path, 'w', encoding='utf-8') as stream:
        json.dump(audit, stream, indent=2)
    shutil.copyfile(audit_path, os.path.join(PREVIEW_DIR, f"round-{ROUND}-i{ITERATION}-audit.json"))
    print("MVP_CHAR_EXPORTED", OUT_GLB)
