"""S14 植被 kit：生成 art/src/veg/veg.blend（只出资产，不接场景）。

用法（无头）：

    blender -b --factory-startup -P art/tools/build_veg.py -- \
        --out art/src/veg/veg.blend --textures assets/art/models/nature

坐标：Blender +Y = Godot -Z，Metric / Scale 1.0，pivot = 树根/石根地面点。

资产（全部双材质槽：surface 0 = 树皮/石体，surface 1 = 叶卡/花瓣）：
- `veg_tree_campus_a`  香樟型 6.4 m：主干 4 段微弯 + 3 主枝 + 6 次枝 + 7 团 × 4 张叶卡（莲座卡）
- `veg_tree_campus_b`  梧桐型 7.2 m：直立主干 + 4 横枝 + 8 团 × 4 张叶卡（冠幅更宽更平）
- `veg_tree_pine`      松 8.0 m：主干 + 6 层放射枝卡（云杉枝剪影卡，逐层缩小）
- `veg_tree_dead`      枯树 5.4 m：主干 + 5 枯枝（无叶）
- `veg_tree_bush`      灌木 1.1 m：3 团 × 4 张叶卡（无主干，便于 1.35~1.5 m 缩放当灌木）
- `veg_rock_a/b/c`     景石 3 变体：ico 球噪声位移 + 球面 UV（贴 PathRocks_Diffuse）
- `veg_flower_card`    花丛卡：3 张交叉面（0.5 m，材质按 uv_scale/offset 选 Flowers.png 单朵花）
- `veg_grass_tuft`     草丛：16 片两段式草叶，UV 取 Grass.png 左侧 4 条色带

贴图沿用 CC0 自然资产（`assets/art/models/nature/`）：叶/花瓣/草/石贴图已带 alpha 或
色带布局，且 AUD-719/721/722 的判据钉在「StandardMaterial3D + 指定贴图族」上——
新造一份 veg_atlas 会把这三条门禁打红。几何 100% 本脚本新造，贴图复用。
"""
from __future__ import annotations

import argparse
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
import build_lib as L  # noqa: E402
from mathutils import Vector  # noqa: E402

TEX = {}      # 贴图文件名 -> bpy image
MATS = {}     # 材质名 -> bpy material


# ── 材质 ──────────────────────────────────────────────────────────
def load_tex(tex_dir: str, filename: str, non_color: bool = False):
    if filename in TEX:
        return TEX[filename]
    path = os.path.join(tex_dir, filename)
    img = bpy.data.images.load(path, check_existing=True)
    if non_color:
        img.colorspace_settings.name = "Non-Color"
    TEX[filename] = img
    return img


def make_material(name: str, image, alpha: bool):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = image
    tex.interpolation = "Linear"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    if alpha:
        nt.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
        mat.blend_method = "CLIP"
        for attr, value in (("shadow_method", "CLIP"), ("alpha_threshold", 0.35)):
            try:
                setattr(mat, attr, value)
            except (AttributeError, TypeError):
                pass
    bsdf.inputs["Roughness"].default_value = 0.92
    bsdf.inputs["Metallic"].default_value = 0.0
    out.location = (300, 0)
    bsdf.location = (60, 0)
    tex.location = (-220, 0)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    MATS[name] = mat
    return mat


def build_materials(tex_dir: str):
    make_material("veg_bark", load_tex(tex_dir, "Bark_NormalTree.png"), alpha=False)
    make_material("veg_leaf", load_tex(tex_dir, "Leaves_NormalTree_C.png"), alpha=True)
    make_material("veg_leaf_twisted", load_tex(tex_dir, "Leaves_TwistedTree_C.png"), alpha=True)
    make_material("veg_pine_leaf", load_tex(tex_dir, "Leaf_Pine_C.png"), alpha=True)
    make_material("veg_rock", load_tex(tex_dir, "PathRocks_Diffuse.png"), alpha=False)
    make_material("veg_flower", load_tex(tex_dir, "Flowers.png"), alpha=True)
    make_material("veg_grass", load_tex(tex_dir, "Grass.png"), alpha=False)


# ── 低层几何 ──────────────────────────────────────────────────────
def new_mesh_object(name: str, verts, faces, uvs, coll, mat):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(v) for v in verts], [], faces)
    mesh.validate()
    mesh.update()
    uv = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            vi = mesh.loops[li].vertex_index
            uv.data[li].uv = uvs[vi]
    obj = bpy.data.objects.new(name, mesh)
    coll.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def basis_from_dir(d: Vector):
    d = d.normalized()
    up = Vector((0, 0, 1))
    if abs(d.dot(up)) > 0.985:
        up = Vector((0, 1, 0))
    u = d.cross(up).normalized()
    v = u.cross(d).normalized()
    return u, v


def tube(name, pts, radii, coll, mat, seg=7, u_repeat=1.0, v_scale=0.45):
    """沿折线扫掠的锥形管（开口端封盖）。UV：u 绕圈、v 沿长度累计。"""
    verts, faces, uvs = [], [], []
    rings = []
    prev_u = None
    length = 0.0
    for i, p in enumerate(pts):
        p = Vector(p)
        if i == 0:
            d = Vector(pts[1]) - p
        elif i == len(pts) - 1:
            d = p - Vector(pts[-2])
        else:
            d = (Vector(pts[i + 1]) - Vector(pts[i - 1]))
        u, v = basis_from_dir(d)
        if prev_u is not None:
            u = (prev_u - d.normalized() * prev_u.dot(d.normalized())).normalized()
            v = u.cross(d.normalized()).normalized()
        prev_u = u
        if i > 0:
            length += (p - Vector(pts[i - 1])).length
        ring = []
        for j in range(seg):
            a = 2.0 * math.pi * j / seg
            q = p + (u * math.cos(a) + v * math.sin(a)) * radii[i]
            ring.append(len(verts))
            verts.append(q)
            uvs.append((u_repeat * j / seg, length * v_scale))
        rings.append(ring)

    for i in range(len(rings) - 1):
        a, b = rings[i], rings[i + 1]
        for j in range(seg):
            j2 = (j + 1) % seg
            faces.append((a[j], a[j2], b[j2], b[j]))

    # 两端封盖
    def cap(ring, center, flip):
        ci = len(verts)
        verts.append(Vector(center))
        uvs.append((0.5, 0.5))
        for j in range(seg):
            j2 = (j + 1) % seg
            if flip:
                faces.append((ci, ring[j2], ring[j]))
            else:
                faces.append((ci, ring[j], ring[j2]))

    cap(rings[0], Vector(pts[0]), True)
    cap(rings[-1], Vector(pts[-1]), False)
    return new_mesh_object(name, verts, faces, uvs, coll, mat)


def card(name, center, size, yaw, pitch, roll, coll, mat, uv_rect=(0.0, 0.0, 1.0, 1.0)):
    """单张四边形叶片卡：绕 Z 转 yaw、绕自身 X 转 pitch、绕自身 Y 转 roll。"""
    hw, hh = size * 0.5, size * 0.5
    base = [Vector((-hw, 0, -hh)), Vector((hw, 0, -hh)),
            Vector((hw, 0, hh)), Vector((-hw, 0, hh))]
    from mathutils import Euler
    m = Euler((math.radians(pitch), math.radians(roll), math.radians(yaw)), "XYZ").to_matrix()
    verts = [Vector(center) + m @ v for v in base]
    # 卡片不许穿到地面以下：AUD-719 判「贴地」看网格 AABB 底面 y≈0，
    # 灌木这种低矮团块的叶卡会兜到 0 以下，直接夹平（视觉上等于贴地长）。
    verts = [Vector((v.x, v.y, v.z if v.z > 0.0 else 0.0)) for v in verts]
    u0, v0, u1, v1 = uv_rect
    uvs = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
    return new_mesh_object(name, verts, [(0, 1, 2, 3)], uvs, coll, mat)


def clump(prefix, center, radius, count, coll, mat, rng, size_mul=0.15):
    """一团树冠：count 张随机朝向的叶卡（莲座卡）。

    S14 二审（2026-11-30）：首版 size_mul 0.60~0.72 + 每团 4~15 张，单卡近 2 m，
    莲座图（10 片大叶）摊到 2 m 卡上 → 单叶 0.5 m、树冠像几张大纸花。改成
    「卡小一半、张数乘 DENSITY」：单叶 ≈0.18 m，冠内互相压边，出图才像树冠。
    """
    parts = []
    cx, cy, cz = center
    total = max(count, int(round(count * 7.0)))
    for k in range(total):
        yaw = rng.uniform(0, 360)
        pitch = rng.uniform(-26, 30)
        roll = rng.uniform(-14, 14)
        size = radius * 2.0 * size_mul * rng.uniform(0.78, 1.22)
        ox = rng.uniform(-0.58, 0.58) * radius
        oy = rng.uniform(-0.58, 0.58) * radius
        oz = rng.uniform(-0.55, 0.55) * radius
        parts.append(card(f"{prefix}_{k}", (cx + ox, cy + oy, cz + oz), size,
                          yaw, pitch, roll, coll, mat))
    return parts


def rock_blob(name, seed, radius, coll, mat, uv_center=(0.60, 0.43)):
    """景石：ico 球噪声位移 + 单块石头 UV 窗口（S14 二审）。

    首版按球面 UV 铺满整张 PathRocks_Diffuse——那张图是「石板+缝隙草」的拼块，
    铺满等于把绿草区也贴到石头上，出图是一坨绿饼。改成只取图里一块石头
    （uv_center 指定石心，窗口 0.13）→ 石面是灰岩、边缘带到一点草痕。
    """
    rng = random.Random(seed)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=radius,
                                          location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = name
    mel = obj.data
    lump = [rng.uniform(-0.55, 0.55) for _ in range(6)]
    for v in mel.vertices:
        n = v.co.normalized()
        f = 1.0 + 0.16 * math.sin(n.x * 3.1 + lump[0]) + 0.12 * math.sin(n.y * 2.7 + lump[1]) \
            + 0.10 * math.sin(n.z * 3.9 + lump[2]) + 0.05 * math.sin(n.x * 7.0 + lump[3])
        v.co = Vector((v.co.x * f, v.co.y * f, v.co.z * f))
    # 压扁 + 沉底：底部切平到 z=0（压扁系数从 0.62 放宽到 0.76，别成薄饼）
    for v in mel.vertices:
        v.co.z = v.co.z * 0.76 + radius * 0.42
        v.co.z = max(0.0, v.co.z)
    mel.update()
    uv = mel.uv_layers.new(name="UVMap")
    win = 0.13
    for poly in mel.polygons:
        for li in poly.loop_indices:
            co = mel.vertices[mel.loops[li].vertex_index].co
            u01 = math.atan2(co.y, co.x) / (2.0 * math.pi) + 0.5
            v01 = min(1.0, max(0.0, co.z / (radius * 1.15)))
            uv.data[li].uv = (uv_center[0] + (u01 - 0.5) * win,
                              uv_center[1] + (v01 - 0.5) * win)
    L.move_to_collection(obj, coll)
    obj.data.materials.append(mat)
    try:
        bpy.ops.object.shade_smooth()
    except RuntimeError:
        pass
    return obj


# ── 树 ────────────────────────────────────────────────────────────
def build_camphor(coll):
    bark, leaf = MATS["veg_bark"], MATS["veg_leaf"]
    rng = random.Random(11)
    parts = []
    parts.append(tube("trunk", [(0, 0, 0), (0.04, 0.02, 1.1), (0.10, 0.05, 2.0),
                                (0.16, 0.02, 2.7), (0.20, 0.00, 3.2)],
                      [0.28, 0.24, 0.20, 0.17, 0.14], coll, bark, seg=8))
    prim = [((0.18, 0.00, 2.75), (1.55, 0.45, 4.05)),
            ((0.16, 0.02, 2.60), (-1.35, -0.75, 4.25)),
            ((0.20, 0.00, 2.95), (0.20, 1.45, 4.50))]
    for i, (p0, p1) in enumerate(prim):
        mid = (Vector(p0) * 0.45 + Vector(p1) * 0.55) + Vector((0, 0, 0.10))
        parts.append(tube(f"branch_{i}", [p0, mid, p1], [0.13, 0.09, 0.05], coll, bark, seg=6))
        # 次枝
        for j in range(2):
            t = 0.55 + 0.25 * j
            s = Vector(p0).lerp(Vector(p1), t)
            tip = s + Vector((rng.uniform(-0.9, 0.9), rng.uniform(-0.9, 0.9),
                              rng.uniform(0.55, 1.05)))
            parts.append(tube(f"twig_{i}_{j}", [s, tip], [0.055, 0.02], coll, bark, seg=5))

    clumps = [((0.05, 0.00, 4.95), 1.65, 15),
              ((1.45, 0.50, 4.25), 1.25, 12),
              ((-1.25, -0.70, 4.45), 1.30, 12),
              ((0.20, 1.40, 4.60), 1.20, 12),
              ((0.90, -1.10, 5.15), 1.25, 12),
              ((-0.85, 0.85, 5.30), 1.15, 9),
              ((0.10, -0.10, 6.05), 1.05, 9),
              ((1.60, -0.20, 5.20), 1.00, 8)]
    for i, (c, r, n) in enumerate(clumps):
        parts += clump(f"leaf_{i}", c, r, n, coll, leaf, rng, size_mul=0.15)
    return L.join_parts(parts, "veg_tree_campus_a")


def build_plane_tree(coll):
    # 叶卡沿用同一张绿色莲座图：TwistedTree 那张是红叶，C# 侧的冷绿 AlbedoColor 乘上去会发褐。
    # 两种校园树靠「主干直/弯 + 冠幅宽/窄 + 材质 tint 深浅」区分，不靠换叶图。
    bark, leaf = MATS["veg_bark"], MATS["veg_leaf"]
    rng = random.Random(23)
    parts = []
    parts.append(tube("trunk", [(0, 0, 0), (0.02, 0.00, 1.6), (0.04, 0.03, 3.0),
                                (0.06, 0.00, 4.1)],
                      [0.30, 0.25, 0.20, 0.16], coll, bark, seg=8))
    prim = [((0.05, 0.00, 3.35), (1.95, 0.55, 4.75)),
            ((0.05, 0.02, 3.55), (-1.85, -0.65, 4.95)),
            ((0.04, 0.00, 3.85), (0.45, 2.05, 5.15)),
            ((0.05, 0.00, 3.70), (-0.55, -1.95, 5.05))]
    for i, (p0, p1) in enumerate(prim):
        mid = (Vector(p0) * 0.4 + Vector(p1) * 0.6) + Vector((0, 0, 0.22))
        parts.append(tube(f"branch_{i}", [p0, mid, p1], [0.14, 0.09, 0.045], coll, bark, seg=6))

    clumps = [((0.0, 0.0, 5.75), 1.75, 15),
              ((1.85, 0.55, 4.95), 1.45, 12),
              ((-1.75, -0.60, 5.10), 1.45, 12),
              ((0.45, 1.95, 5.25), 1.35, 12),
              ((-0.55, -1.90, 5.20), 1.35, 12),
              ((1.10, -1.20, 5.95), 1.30, 9),
              ((-1.10, 1.15, 6.00), 1.25, 9),
              ((0.20, 0.20, 6.60), 1.20, 8)]
    for i, (c, r, n) in enumerate(clumps):
        parts += clump(f"leaf_{i}", c, r, n, coll, leaf, rng, size_mul=0.18)
    return L.join_parts(parts, "veg_tree_campus_b")


def build_pine(coll):
    bark, leaf = MATS["veg_bark"], MATS["veg_pine_leaf"]
    rng = random.Random(37)
    parts = []
    parts.append(tube("trunk", [(0, 0, 0), (0.03, 0.02, 1.5), (0.04, 0.00, 3.5),
                                (0.02, 0.02, 5.4), (0.00, 0.00, 6.6)],
                      [0.24, 0.18, 0.13, 0.07, 0.03], coll, bark, seg=7))
    # 6 层放射枝卡：云杉枝剪影图（竖直方向是枝尖），逐层缩小、层内密排互相压边
    layers = [(1.30, 2.80, 2.20, 11), (2.30, 2.55, 2.05, 10), (3.30, 2.20, 1.85, 9),
              (4.30, 1.85, 1.65, 8), (5.20, 1.45, 1.45, 7), (6.05, 1.00, 1.20, 6)]
    for li, (z, rad, size, count) in enumerate(layers):
        for k in range(count):
            a = 2.0 * math.pi * k / count + li * 0.52
            cx = math.cos(a) * rad * 0.50
            cy = math.sin(a) * rad * 0.50
            parts.append(card(f"needle_{li}_{k}", (cx, cy, z + rng.uniform(-0.12, 0.12)),
                              size * rng.uniform(0.92, 1.08), math.degrees(a) + rng.uniform(-14, 14),
                              rng.uniform(-6, 6), rng.uniform(-8, 8), coll, leaf))
    return L.join_parts(parts, "veg_tree_pine")


def build_dead(coll):
    bark = MATS["veg_bark"]
    rng = random.Random(41)
    parts = [tube("trunk", [(0, 0, 0), (0.06, 0.03, 1.4), (0.02, 0.08, 2.8),
                            (0.10, 0.02, 4.1), (0.06, 0.06, 5.2)],
                  [0.24, 0.19, 0.14, 0.09, 0.04], coll, bark, seg=7)]
    for i in range(5):
        z0 = 1.9 + i * 0.62
        base = (0.05, 0.04, z0)
        ang = math.radians(30 + i * 71)
        length = rng.uniform(1.1, 1.9)
        tip = (base[0] + math.cos(ang) * length, base[1] + math.sin(ang) * length,
               z0 + rng.uniform(0.6, 1.3))
        mid = ((base[0] + tip[0]) * 0.5, (base[1] + tip[1]) * 0.5, (base[2] + tip[2]) * 0.5 + 0.10)
        parts.append(tube(f"dead_branch_{i}", [base, mid, tip], [0.075, 0.05, 0.02],
                          coll, bark, seg=5))
    return L.join_parts(parts, "veg_tree_dead")


def build_bush(coll):
    bark, leaf = MATS["veg_bark"], MATS["veg_leaf"]
    rng = random.Random(53)
    parts = [tube("bush_stem", [(0, 0, 0), (0.05, 0.02, 0.35), (0.02, 0.0, 0.55)],
                  [0.07, 0.05, 0.03], coll, bark, seg=5)]
    clumps = [((0.0, 0.0, 0.55), 0.52, 6), ((0.34, 0.24, 0.48), 0.42, 5),
              ((-0.32, -0.18, 0.50), 0.44, 5), ((0.05, -0.34, 0.72), 0.38, 4)]
    for i, (c, r, n) in enumerate(clumps):
        parts += clump(f"leaf_{i}", c, r, n, coll, leaf, rng, size_mul=0.20)
    return L.join_parts(parts, "veg_tree_bush")


def build_flower(coll):
    mat = MATS["veg_flower"]
    rng = random.Random(67)
    parts = []
    # 3 张交叉面：高低错落，材质按 uv_scale/offset 取同一朵花
    for k, (dz, size, yaw) in enumerate([(0.16, 0.50, 20), (0.27, 0.42, 95), (0.36, 0.34, 155)]):
        jitter = rng.uniform(-0.05, 0.05)
        parts.append(card(f"bloom_{k}", (jitter, rng.uniform(-0.05, 0.05), dz),
                          size, yaw, rng.uniform(-6, 8), rng.uniform(-5, 5), coll, mat))
    return L.join_parts(parts, "veg_flower_card")


def build_grass(coll):
    mat = MATS["veg_grass"]
    rng = random.Random(71)
    strips = [0.030, 0.085, 0.140, 0.196]
    verts, faces, uvs = [], [], []
    # 24 片：16 片时 110 撮沿百米路每 2 m 一撮，看上去像零星杂草；加密一倍更像草丛。
    blades = 24
    for b in range(blades):
        ang = math.radians(b * 137.5 + rng.uniform(-8, 8))
        rx, ry = math.cos(ang), math.sin(ang)
        sx, sy = -ry, rx
        h = rng.uniform(0.24, 0.40)
        w = 0.030 + rng.uniform(0.0, 0.012)
        lean = rng.uniform(0.06, 0.18)
        u = strips[b % len(strips)]
        du = 0.010
        i0 = len(verts)
        verts += [Vector((sx * w, sy * w, 0.0)),
                  Vector((-sx * w, -sy * w, 0.0)),
                  Vector((rx * lean * 0.45 + sx * w * 0.62, ry * lean * 0.45 + sy * w * 0.62, h * 0.55)),
                  Vector((rx * lean * 0.45 - sx * w * 0.62, ry * lean * 0.45 - sy * w * 0.62, h * 0.55)),
                  Vector((rx * lean, ry * lean, h))]
        uvs += [(u, 0.98), (u + du, 0.98), (u + du * 0.55, 0.52),
                (u + du * 0.45, 0.52), (u + du * 0.5, 0.02)]
        faces += [(i0, i0 + 1, i0 + 3, i0 + 2), (i0 + 2, i0 + 3, i0 + 4)]
    return new_mesh_object("veg_grass_tuft", verts, faces, uvs, coll, mat)


# ── 主流程 ────────────────────────────────────────────────────────
def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--textures", required=True)
    return ap.parse_args(argv)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build_materials(args.textures)

    def coll_of(name):
        c = L.new_collection(name)
        return c

    specs = [
        ("veg_tree_campus_a", build_camphor),
        ("veg_tree_campus_b", build_plane_tree),
        ("veg_tree_pine", build_pine),
        ("veg_tree_dead", build_dead),
        ("veg_tree_bush", build_bush),
        ("veg_flower_card", build_flower),
        ("veg_grass_tuft", build_grass),
    ]
    for name, fn in specs:
        obj = fn(coll_of(name))
        obj.data.calc_loop_triangles()
        print(f"BUILD {name} tris={len(obj.data.loop_triangles)}")

    for i, (name, radius) in enumerate([("veg_rock_a", 0.46), ("veg_rock_b", 0.38),
                                        ("veg_rock_c", 0.30)]):
        c = coll_of(name)
        centers = [(0.60, 0.43), (0.44, 0.63), (0.33, 0.86)]
        rock_blob(name, 101 + i * 17, radius, c, MATS["veg_rock"], uv_center=centers[i])
        print(f"BUILD {name} verts={len(bpy.data.collections[name].objects[0].data.vertices)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print(f"SAVED {args.out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
