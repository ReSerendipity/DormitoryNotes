"""S15 场地 kit：生成 art/src/site/site.blend（只出资产，不接场景）。

用法（无头，**必须绝对路径**）：

    blender -b --factory-startup -P art/tools/build_site.py -- \
        --out art/src/site/site.blend --textures assets/art/textures/site

坐标：Blender +Y = Godot -Z，Metric / Scale 1.0，**pivot = 模块顶面角点**（x0,z0），
顶面在 z=0、厚度向下，代码按网格落位即可对齐既有高差（不改任何地面高度）。

七个模块（全部吃 `site_ground_trim.png` 九区之一）：

| 资产 | 尺寸 | 三角面 | 贴图区 |
|---|---|---|---|
| `site_ground_tile`      | 4×4×0.18，8mm 倒角 + 6mm 边降 | ~90 | concrete |
| `site_road_straight`    | 6×6×0.10（沿 z 6m），5mm 起拱 + 3mm 轮迹 + 两侧 0.30 排水槽 | ~260 | asphalt |
| `site_road_corner`      | 1/4 环 r3→r9，0.10 厚（12 段） | ~120 | asphalt |
| `site_pave_walk`        | 2.5×2×0.08，透水砖 0.25m 分格 | ~140 | brick |
| `site_plaza_slab`       | 2×2×0.05，3mm 内缩板缝 | ~60 | wetstone |
| `site_curb`             | 1×0.30×0.15，顶棱双倒角 | ~40 | granite |
| `site_drain_grate`      | 0.6×0.4×0.03，外框 + 6 条格栅 | ~110 | iron + joint |

> 与派工单的唯一偏差：步道模块取 2.5×2（单子写 3×1.5）——`Path_Teaching` 是 20×4，
> 2.5×2 正好 8×2 整除，3×1.5 会在 20m 方向留 0.5m 碎条。广场板块改铺矩形湿前庭
> （34×70 正好 17×35）；圆形广场 (16,-70) r9 需扇形模块，留 S16 接。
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

TEX = {}

# 与 gen_ground_textures.py 的 ZONES 逐值一致
ZONE = {
    "brick": (0.02, 0.66, 0.33, 0.98),
    "terrazzo": (0.35, 0.66, 0.66, 0.98),
    "granite": (0.68, 0.66, 0.98, 0.98),
    "iron": (0.02, 0.35, 0.33, 0.65),
    "asphalt": (0.35, 0.35, 0.66, 0.65),
    "concrete": (0.68, 0.35, 0.98, 0.65),
    "joint": (0.02, 0.02, 0.33, 0.32),
    "wetstone": (0.35, 0.02, 0.66, 0.32),
    "turf": (0.68, 0.02, 0.98, 0.32),
}

PAD = 0.02


def zone_uv(name, u, v, tiles=1.0):
    """把模块局部 uv(0..1) 映射进九区窗口，tiles 控制窗口内平铺次数。"""
    u0, v0, u1, v1 = ZONE[name]
    w, h = (u1 - u0), (v1 - v0)
    du, dv = w * PAD, h * PAD
    return (u0 + du + (w - 2 * du) * (u * tiles % 1.0),
            v0 + dv + (h - 2 * dv) * (v * tiles % 1.0))


def load_tex(tex_dir):
    if "trim" in TEX:
        return TEX["trim"]
    path = os.path.join(tex_dir, "site_ground_trim.png")
    img = bpy.data.images.load(path, check_existing=True)
    TEX["trim"] = img
    return img


def load_props_tex(tex_dir):
    if "props" in TEX:
        return TEX["props"]
    path = os.path.join(tex_dir, "site_props_trim.png")
    img = bpy.data.images.load(path, check_existing=True)
    TEX["props"] = img
    return img


def make_material(name, tex_dir, image=None):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = image or load_tex(tex_dir)
    tex.interpolation = "Linear"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.9
    bsdf.inputs["Metallic"].default_value = 0.0
    out.location = (300, 0)
    bsdf.location = (60, 0)
    tex.location = (-220, 0)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def poly_mesh(name, verts, faces, uvs, coll, mat):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(v) for v in verts], [], faces)
    mesh.validate()
    mesh.update()
    uv = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            uv.data[li].uv = uvs[mesh.loops[li].vertex_index]
    obj = bpy.data.objects.new(name, mesh)
    coll.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def grid_slab(name, sx, sz, th, nx, nz, coll, mat, zone,
              edge_drop=0.006, crown=0.0, inset=0.0, tiles=(1.0, 1.0), bevel=0.0):
    """顶面网格 + 四边裙 + 底面的薄板；pivot 在顶面 (0,0)。

    `inset` 是真正的**板缝**：顶面（含四边裙）整体向内缩 inset，
    相邻模块之间因此留出 2×inset 的凹槽（下面 5~18cm 是 Ground），
    在 3~10m 视距上读成一条暗缝——只有倒角/边降是读不出板缝的。
    """
    verts, faces, uvs = [], [], []
    hx, hz = sx * 0.5 - inset, sz * 0.5 - inset
    for j in range(nz + 1):
        for i in range(nx + 1):
            u, v = i / nx, j / nz
            x = -hx + (sx - 2 * inset) * u
            z = -hz + (sz - 2 * inset) * v
            # 起拱：中心高，四边按 edge_drop 降
            dome = crown * math.sin(math.pi * u) * math.sin(math.pi * v)
            border = 0.0
            if i == 0 or j == 0 or i == nx or j == nz:
                border = -edge_drop
            verts.append(Vector((x, z, dome + border)))
            uvs.append(zone_uv(zone, u, v, 1.0) if tiles == (1.0, 1.0)
                       else zone_uv(zone, u * tiles[0], v * tiles[1]))

    def vid(i, j):
        return j * (nx + 1) + i

    for j in range(nz):
        for i in range(nx):
            faces.append((vid(i, j), vid(i + 1, j), vid(i + 1, j + 1), vid(i, j + 1)))

    top_count = len(verts)
    # 四边裙（向下 th），UV 各取一窄条
    rim = []
    for i in range(nx + 1):
        rim.append(vid(i, 0))
    for j in range(1, nz + 1):
        rim.append(vid(nx, j))
    for i in range(nx - 1, -1, -1):
        rim.append(vid(i, nz))
    for j in range(nz - 1, 0, -1):
        rim.append(vid(0, j))
    base_index = []
    for k, top in enumerate(rim):
        p = verts[top].copy()
        p.z -= th
        base_index.append(len(verts))
        verts.append(p)
        uvs.append(zone_uv(zone, 0.5, 0.02))
    m = len(rim)
    for k in range(m):
        a, b = rim[k], rim[(k + 1) % m]
        c, d = base_index[(k + 1) % m], base_index[k]
        faces.append((a, b, c, d))
    # 底面（法线向下）
    center = len(verts)
    verts.append(Vector((0.0, 0.0, -th)))
    uvs.append(zone_uv(zone, 0.5, 0.5))
    for k in range(m):
        faces.append((center, base_index[k], base_index[(k + 1) % m]))
    return poly_mesh(name, verts, faces, uvs, coll, mat)


def box(name, cx, cy, cz, sx, sy, sz, coll, mat, zone, tiles=(1.0, 1.0)):
    """轴对齐盒（以中心给定），UV 按 zone 平铺。"""
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    verts = [
        Vector((cx - hx, cy - hy, cz + hz)), Vector((cx + hx, cy - hy, cz + hz)),
        Vector((cx + hx, cy + hy, cz + hz)), Vector((cx - hx, cy + hy, cz + hz)),
        Vector((cx - hx, cy - hy, cz - hz)), Vector((cx + hx, cy - hy, cz - hz)),
        Vector((cx + hx, cy + hy, cz - hz)), Vector((cx - hx, cy + hy, cz - hz)),
    ]
    faces = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2),
             (2, 6, 7, 3), (3, 7, 4, 0)]
    uvs = [zone_uv(zone, 0.0, 0.0, tiles[0]), zone_uv(zone, 1.0, 0.0, tiles[0]),
           zone_uv(zone, 1.0, 1.0, tiles[0]), zone_uv(zone, 0.0, 1.0, tiles[0]),
           zone_uv(zone, 0.0, 0.0), zone_uv(zone, 1.0, 0.0),
           zone_uv(zone, 1.0, 1.0), zone_uv(zone, 0.0, 1.0)]
    return poly_mesh(name, verts, faces, uvs, coll, mat)


# ── 七个模块 ──────────────────────────────────────────────────────
def build_ground_tile(coll, mat):
    parts = [grid_slab("tile_top", 4.0, 4.0, 0.18, 4, 4, coll, mat, "concrete",
                       edge_drop=0.006, crown=0.004, tiles=(2.0, 2.0))]
    return L.join_parts(parts, "site_ground_tile")


def build_road_straight(coll, mat):
    road = grid_slab("road_deck", 6.0, 6.0, 0.10, 12, 12, coll, mat, "asphalt",
                     edge_drop=0.0, crown=0.005, tiles=(3.0, 3.0))
    mel = road.data
    # 轮迹 3mm 凹陷：x=±1.5 处下压
    for v in mel.vertices:
        if v.co.z > -0.02:
            d = min(abs(v.co.x - 1.5), abs(v.co.x + 1.5))
            if d < 0.45:
                v.co.z -= 0.003 * (1.0 - d / 0.45)
    mel.update()
    parts = [road]
    # 两侧排水槽（0.30 宽，低 12mm）+ 缘石座
    for sx in (-1.0, 1.0):
        parts.append(box("gutter_%d" % (0 if sx < 0 else 1), sx * 2.85, 0.0, -0.012,
                         0.30, 6.0, 0.02, coll, mat, "joint", tiles=(1.0, 3.0)))
    return L.join_parts(parts, "site_road_straight")


def build_road_corner(coll, mat):
    r0, r1 = 3.0, 9.0
    seg = 12
    verts, faces, uvs = [], [], []
    for j in range(seg + 1):
        a = math.pi * 0.5 * j / seg
        for r in (r0, r1):
            verts.append(Vector((math.cos(a) * r, math.sin(a) * r, 0.0)))
            uvs.append(zone_uv("asphalt", r / 6.0, j / seg * 1.5, 1.0))
    for j in range(seg):
        i0 = j * 2
        faces.append((i0, i0 + 1, i0 + 3, i0 + 2))
    # 厚度裙
    n = len(verts)
    for strand in (0, 1):
        for j in range(seg + 1):
            p = verts[j * 2 + strand].copy()
            p.z -= 0.10
            verts.append(p)
            uvs.append(zone_uv("asphalt", 0.5, 0.02))
    for j in range(seg):
        a, b = j * 2, (j + 1) * 2
        faces.append((a, b, n + b, n + a))
        a, b = j * 2 + 1, (j + 1) * 2 + 1
        faces.append((b, a, n + a, n + b))
    return poly_mesh("site_road_corner", verts, faces, uvs, coll, mat)


def build_walk(coll, mat):
    slab = grid_slab("walk_deck", 2.5, 2.0, 0.08, 10, 8, coll, mat, "brick",
                     edge_drop=0.004, crown=0.002, inset=0.005, tiles=(2.5, 2.0))
    mel = slab.data
    # 0.25m 分格缝：下压 4mm
    for v in mel.vertices:
        if v.co.z > -0.01:
            fx = abs((v.co.x + 1.25) % 0.25 - 0.125)
            fz = abs((v.co.y + 1.0) % 0.25 - 0.125)
            if min(fx, fz) > 0.115:
                v.co.z -= 0.004
    mel.update()
    return slab


def build_plaza_slab(coll, mat):
    parts = [grid_slab("plaza_deck", 2.0, 2.0, 0.05, 4, 4, coll, mat, "wetstone",
                       edge_drop=0.004, crown=0.001, inset=0.008, tiles=(1.0, 1.0))]
    return L.join_parts(parts, "site_plaza_slab")


def build_curb(coll, mat):
    # 顶棱 15mm 倒角：用 8 顶点斜切盒
    hx, hy, hz = 0.5, 0.15, 0.075
    b = 0.015
    top = [
        Vector((-hx, -hy + b, 0.0)), Vector((hx, -hy + b, 0.0)),
        Vector((hx, hy - b, 0.0)), Vector((-hx, hy - b, 0.0)),
    ]
    top_lo = [
        Vector((-hx, -hy, -b)), Vector((hx, -hy, -b)),
        Vector((hx, hy, -b)), Vector((-hx, hy, -b)),
    ]
    bot = [
        Vector((-hx, -hy, -2 * hz)), Vector((hx, -hy, -2 * hz)),
        Vector((hx, hy, -2 * hz)), Vector((-hx, hy, -2 * hz)),
    ]
    verts = top + top_lo + bot
    faces = [(0, 1, 2, 3), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0),
             (4, 8, 9, 5), (5, 9, 10, 6), (6, 10, 11, 7), (7, 11, 8, 4), (8, 9, 10, 11)]
    uvs = [zone_uv("granite", u, v, 1.0) for (u, v) in
           [(0, 0), (1, 0), (1, 1), (0, 1),
            (0, 0), (1, 0), (1, 0.05), (0, 0.05),
            (0, 0.05), (1, 0.05), (1, 1), (0, 1)]]
    uvs += [zone_uv("granite", 0.5, 0.5)] * 10
    uvs = uvs[:len(verts)]
    return poly_mesh("site_curb", verts, faces, uvs, coll, mat)


def build_grate(coll, mat):
    parts = [box("grate_frame", 0.0, 0.0, -0.015, 0.40, 0.60, 0.03, coll, mat,
                 "iron", tiles=(1.0, 1.0))]
    # 6 条格栅（沿 z 长），槽底露出 joint 色
    for k in range(6):
        x = -0.14 + k * 0.056
        parts.append(box("grate_bar_%d" % k, x, 0.0, 0.002, 0.022, 0.52, 0.006,
                         coll, mat, "iron"))
        parts.append(box("grate_slot_%d" % k, x + 0.028, 0.0, -0.006, 0.030, 0.52, 0.004,
                         coll, mat, "joint"))
    return L.join_parts(parts, "site_drain_grate")


SPECS = [
    ("site_ground_tile", build_ground_tile),
    ("site_road_straight", build_road_straight),
    ("site_road_corner", build_road_corner),
    ("site_pave_walk", build_walk),
    ("site_plaza_slab", build_plaza_slab),
    ("site_curb", build_curb),
    ("site_drain_grate", build_grate),
]

# ── S16 场地小件（第二张 atlas：site_props_trim） ─────────────────
PROP_ZONE = {
    "wall": (0.02, 0.66, 0.33, 0.98),
    "cap": (0.35, 0.66, 0.66, 0.98),
    "brick": (0.68, 0.66, 0.98, 0.98),
    "granite": (0.02, 0.35, 0.33, 0.65),
    "steel": (0.35, 0.35, 0.66, 0.65),
    "board": (0.68, 0.35, 0.98, 0.65),
    "paint": (0.02, 0.02, 0.33, 0.32),
    "rubber": (0.35, 0.02, 0.66, 0.32),
    "stone": (0.68, 0.02, 0.98, 0.32),
}


def pzone_uv(name, u, v):
    u0, v0, u1, v1 = PROP_ZONE[name]
    w, h = u1 - u0, v1 - v0
    du, dv = w * 0.02, h * 0.02
    return (u0 + du + (w - 2 * du) * u, v0 + dv + (h - 2 * dv) * v)


def pbox(name, cx, cy, cz, sx, sy, sz, coll, mat, zone, u_axis="x"):
    """props 版轴对齐盒：UV 按面尺寸在 zone 窗口内平铺（1 次/面）。"""
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    verts = [
        Vector((cx - hx, cy - hy, cz + hz)), Vector((cx + hx, cy - hy, cz + hz)),
        Vector((cx + hx, cy + hy, cz + hz)), Vector((cx - hx, cy + hy, cz + hz)),
        Vector((cx - hx, cy - hy, cz - hz)), Vector((cx + hx, cy - hy, cz - hz)),
        Vector((cx + hx, cy + hy, cz - hz)), Vector((cx - hx, cy + hy, cz - hz)),
    ]
    faces = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2),
             (2, 6, 7, 3), (3, 7, 4, 0)]
    quad = [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]
    uvs = [pzone_uv(zone, u, v) for (u, v) in quad] * 6
    return poly_mesh(name, verts, faces, uvs, coll, mat)


def tri_prism(name, verts2d, z0, z1, coll, mat, zone, uv_scale=1.0, uvfn=None):
    """平面多边形（xz 平面）挤出 prisms：底 z0、顶 z1；侧面 + 顶底封口。"""
    uvfn = uvfn or pzone_uv
    n = len(verts2d)
    verts, faces, uvs = [], [], []
    for (x, y) in verts2d:
        verts.append(Vector((x, y, z1)))
        uvs.append(uvfn(zone, 0.5 + x * uv_scale, 0.5 + y * uv_scale))
    for (x, y) in verts2d:
        verts.append(Vector((x, y, z0)))
        uvs.append(uvfn(zone, 0.5 + x * uv_scale, 0.5 + y * uv_scale))
    faces.append(tuple(range(n)))
    faces.append(tuple(range(2 * n - 1, n - 1, -1)))
    for i in range(n):
        a, b = i, (i + 1) % n
        faces.append((a, b, n + b, n + a))
    return poly_mesh(name, verts, faces, uvs, coll, mat)


WALL_LEN = 3.0
WALL_TH = 0.4
WALL_H = 2.6


def build_wall_seg(coll, mat):
    """围墙标准段 3m：勒脚(花岗岩) + 墙身(抹灰) + 压顶(出檐 6cm) + 两端 6mm 分缝槽。

    分缝做法：墙身比 3m 短 12mm，缝里补一条「两侧各内缩 6mm」的填充板，
    使缝成为 6mm 深的凹槽而不是 12mm 通缝（通缝会漏光、贴脸看能看穿墙）。
    """
    body_h = WALL_H - 0.35
    parts = [pbox("wall_plinth", 0.0, 0.0, 0.175, WALL_LEN, WALL_TH + 0.04, 0.35,
                  coll, mat, "granite")]
    body = pbox("wall_body", 0.0, 0.0, 0.35 + body_h * 0.5,
                WALL_LEN - 0.012, WALL_TH, body_h, coll, mat, "wall")
    parts.append(body)
    # 分缝填充板：只放在模块 +x 端（相邻模块的 0 端与它成缝）
    parts.append(pbox("wall_joint_fill", WALL_LEN * 0.5 - 0.006, 0.0, 0.35 + body_h * 0.5,
                      0.012, WALL_TH - 0.012, body_h, coll, mat, "cap"))
    parts.append(pbox("wall_cap", 0.0, 0.0, WALL_H + 0.06, WALL_LEN + 0.12,
                      WALL_TH + 0.12, 0.12, coll, mat, "cap"))
    return L.join_parts(parts, "site_wall_seg")


def build_wall_pillar(coll, mat):
    """墙柱：柱础(花岗岩 0.5 高) + 柱身(抹灰) + 柱帽 + 灯座。旧代码柱顶 2.8 / 帽到 2.92。"""
    parts = [pbox("pillar_base", 0.0, 0.0, 0.25, 0.78, 0.78, 0.5, coll, mat, "granite"),
             pbox("pillar_body", 0.0, 0.0, 0.5 + (2.8 - 0.5) * 0.5, 0.7, 0.7, 2.3,
                  coll, mat, "wall"),
             pbox("pillar_cap", 0.0, 0.0, 2.86, 0.9, 0.9, 0.12, coll, mat, "cap"),
             pbox("pillar_lampbase", 0.0, 0.0, 2.96, 0.26, 0.26, 0.08, coll, mat, "steel")]
    return L.join_parts(parts, "site_wall_pillar")


def build_wall_breach(coll, mat):
    """翻墙缺口封堵：残墙（阶梯断口）+ 露砖断面 + 两块碎石 + 散砖。

    pivot = 地面中心；残墙 1.1×0.5×0.9（与旧 LowWall 同尺寸，碰撞仍在 C#）。
    y 轴朝北（Godot -z）：旧碎石 A(-0.8,+0.3) / B(+0.7,-0.4) 换到 Blender y=-0.3 / +0.4。
    """
    parts = []
    # 主体：三段高度递减的残墙（0.9 / 0.66 / 0.42），断口在 +x 端
    parts.append(pbox("breach_a", -0.28, 0.0, 0.45, 0.54, 0.5, 0.9, coll, mat, "wall"))
    parts.append(pbox("breach_b", 0.10, 0.0, 0.33, 0.22, 0.5, 0.66, coll, mat, "wall"))
    parts.append(pbox("breach_c", 0.34, 0.0, 0.21, 0.26, 0.48, 0.42, coll, mat, "wall"))
    # 露砖：断口顶面一层砖（凸出 2cm）
    parts.append(pbox("breach_brick1", 0.10, 0.0, 0.665, 0.20, 0.44, 0.03,
                      coll, mat, "brick"))
    parts.append(pbox("breach_brick2", 0.34, 0.0, 0.425, 0.24, 0.42, 0.03,
                      coll, mat, "brick"))
    parts.append(pbox("breach_brick3", -0.28, 0.0, 0.905, 0.5, 0.44, 0.02,
                      coll, mat, "brick"))
    # 碎石两块（旧球体位置/尺度）
    parts.append(pbox("rubble_a", -0.8, -0.3, 0.18, 0.6, 0.42, 0.36, coll, mat, "stone"))
    parts.append(pbox("rubble_b", 0.7, 0.4, 0.14, 0.48, 0.36, 0.28, coll, mat, "stone"))
    # 散砖 3 块（贴地，无碰撞）
    parts.append(pbox("loose_brick_1", 0.62, -0.30, 0.03, 0.24, 0.12, 0.06,
                      coll, mat, "brick"))
    parts.append(pbox("loose_brick_2", 0.78, -0.16, 0.03, 0.24, 0.12, 0.06,
                      coll, mat, "brick"))
    parts.append(pbox("loose_brick_3", -0.46, 0.34, 0.03, 0.24, 0.12, 0.06,
                      coll, mat, "brick"))
    return L.join_parts(parts, "site_wall_breach")


def build_hoop(coll, mat):
    """篮球架：立柱 + 篮板 + 筐圈(torus) + 斜撑。旧值：柱高 3.6、板 y3.1、圈 y2.6。"""
    parts = [pbox("hoop_post", 0.0, 0.0, 1.8, 0.16, 0.16, 3.6, coll, mat, "steel"),
             pbox("hoop_brace", 0.0, -0.12, 3.0, 0.10, 0.26, 0.10, coll, mat, "steel"),
             pbox("hoop_board", 0.0, -0.18, 3.10, 1.8, 0.06, 1.05, coll, mat, "board"),
             pbox("hoop_rimplate", 0.0, -0.30, 2.62, 0.20, 0.20, 0.06, coll, mat, "steel")]

    bpy.ops.mesh.primitive_torus_add(
        major_radius=0.225, minor_radius=0.02, major_segments=24, minor_segments=6,
        location=(0.0, -0.45, 2.6), rotation=(math.pi * 0.5, 0.0, 0.0))
    rim = bpy.context.active_object
    rim.name = "hoop_rim"
    rim.data.materials.append(mat)
    uv = rim.data.uv_layers.new(name="UVMap")
    for poly in rim.data.polygons:
        for li in poly.loop_indices:
            x, y, z = rim.data.vertices[rim.data.loops[li].vertex_index].co
            uv.data[li].uv = pzone_uv("steel", 0.5 + x * 2.0, 0.5 + y * 2.0)
    parts.append(rim)
    return L.join_parts(parts, "site_hoop")


def build_goal(coll, mat):
    """足球门：双立柱 + 横梁（3 段管）+ 4 个网钩。门宽 7.44 外沿、柱高 2.44。"""
    parts = []
    for sy in (-1.0, 1.0):
        parts.append(pbox("goal_post_%d" % (0 if sy < 0 else 1), 0.0, sy * 3.66, 1.22,
                          0.12, 0.12, 2.44, coll, mat, "paint"))
        # 网钩：柱背两个小钩
        for k in (0, 1):
            parts.append(pbox("goal_hook_%d_%d" % (0 if sy < 0 else 1, k),
                              0.07, sy * 3.66, 0.55 + k * 1.5, 0.05, 0.16, 0.05,
                              coll, mat, "paint"))
    parts.append(pbox("goal_cross", 0.0, 0.0, 2.44, 0.12, 7.44, 0.12, coll, mat, "paint"))
    # 后撑（3 段管的第三段：顶部斜撑到地面）
    for sy in (-1.0, 1.0):
        parts.append(pbox("goal_stay_%d" % (0 if sy < 0 else 1), 0.9, sy * 3.66, 1.22,
                          1.8, 0.08, 0.08, coll, mat, "paint"))
    # 球网：后网面（x=0.9）栅格 13 竖 × 5 横，2cm 杆——远看是网、近看是网线
    for k in range(13):
        z = -3.3 + k * 0.55
        parts.append(pbox("goal_net_v%02d" % k, 0.9, z, 1.20, 0.02, 0.02, 2.30,
                          coll, mat, "paint"))
    for k in range(5):
        y = 0.45 + k * 0.45
        parts.append(pbox("goal_net_h%d" % k, 0.9, 0.0, y, 0.02, 7.32, 0.02,
                          coll, mat, "paint"))
    return L.join_parts(parts, "site_goal")


def build_track_line(coll, mat):
    """跑道标线模块 3m：胶面基条(2mm) + 白漆线(6mm)。pivot 在胶面顶、线中心。"""
    parts = [pbox("line_base", 0.0, 0.0, 0.002, 3.0, 0.26, 0.004, coll, mat, "rubber"),
             pbox("line_paint", 0.0, 0.0, 0.006, 2.98, 0.12, 0.008, coll, mat, "paint")]
    return L.join_parts(parts, "site_track_line")


def build_parking_stall(coll, mat):
    """车位模块：两侧半线(0.06) + 两端半线(0.06) + 挡车器。

    本地 x 0..5.2（东西）、y -2.5..2.5（南北）。相邻模块的 0.06 半线拼成 0.12 整线，
    与旧 Slot_ 的 0.12 线等宽；挡车器在本地 +y（= Godot -z 侧）。
    """
    parts = [
        pbox("stall_side_s", 2.6, -2.47, 0.004, 5.2, 0.06, 0.008, coll, mat, "paint"),
        pbox("stall_side_n", 2.6, 2.47, 0.004, 5.2, 0.06, 0.008, coll, mat, "paint"),
        pbox("stall_end_w", 0.03, 0.0, 0.004, 0.06, 5.0, 0.008, coll, mat, "paint"),
        pbox("stall_end_e", 5.17, 0.0, 0.004, 0.06, 5.0, 0.008, coll, mat, "paint"),
        pbox("stall_stop", 2.6, 2.40, 0.06, 3.2, 0.18, 0.12, coll, mat, "stone"),
    ]
    return L.join_parts(parts, "site_parking_stall")


# ── S17 市政/湖岸（第三张 atlas：site_civic_trim） ────────────────
CIVIC_ZONE = {
    "bankstone": (0.02, 0.66, 0.33, 0.98),
    "mud": (0.35, 0.66, 0.66, 0.98),
    "grassedge": (0.68, 0.66, 0.98, 0.98),
    "polewood": (0.02, 0.35, 0.33, 0.65),
    "steel": (0.35, 0.35, 0.66, 0.65),
    "glass": (0.68, 0.35, 0.98, 0.65),
    "wire": (0.02, 0.02, 0.33, 0.32),
    "paint": (0.35, 0.02, 0.66, 0.32),
    "asphalt": (0.68, 0.02, 0.98, 0.32),
}

LAKE_R = 14.3
LAKE_SEGS = 22
LAKE_SPAN = 360.0 / LAKE_SEGS  # 16.36° → 弦长 4.07m


def czone_uv(name, u, v):
    u0, v0, u1, v1 = CIVIC_ZONE[name]
    w, h = u1 - u0, v1 - v0
    du, dv = w * 0.02, h * 0.02
    return (u0 + du + (w - 2 * du) * u, v0 + dv + (h - 2 * dv) * v)


def cbox(name, cx, cy, cz, sx, sy, sz, coll, mat, zone):
    """civic 版轴对齐盒（UV 逐面铺满 zone 窗口）。"""
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    verts = [
        Vector((cx - hx, cy - hy, cz + hz)), Vector((cx + hx, cy - hy, cz + hz)),
        Vector((cx + hx, cy + hy, cz + hz)), Vector((cx - hx, cy + hy, cz + hz)),
        Vector((cx - hx, cy - hy, cz - hz)), Vector((cx + hx, cy - hy, cz - hz)),
        Vector((cx + hx, cy + hy, cz - hz)), Vector((cx - hx, cy + hy, cz - hz)),
    ]
    faces = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2),
             (2, 6, 7, 3), (3, 7, 4, 0)]
    quad = [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]
    uvs = [czone_uv(zone, u, v) for (u, v) in quad] * 6
    return poly_mesh(name, verts, faces, uvs, coll, mat)


def quad_strip(name, edge_a, edge_b, steps, coll, mat, zone, v0=0.0, v1=1.0):
    """两条 3D 边曲线（各 steps+1 点）之间铺一条四边形带；法线由右手定则定。"""
    verts, faces, uvs = [], [], []
    na = edge_a(steps)
    nb = edge_b(steps)
    for i in range(steps + 1):
        t = i / steps
        verts.append(na[i])
        uvs.append(czone_uv(zone, t, v0))
    for i in range(steps + 1):
        t = i / steps
        verts.append(nb[i])
        uvs.append(czone_uv(zone, t, v1))
    n = steps + 1
    for i in range(steps):
        faces.append((i, i + 1, n + i + 1, n + i))
    return poly_mesh(name, verts, faces, uvs, coll, mat)


def arc_pt(r, ang_deg, z):
    a = math.radians(ang_deg)
    return Vector((r * math.cos(a), r * math.sin(a), z))


def local_z(p0, p1, w, h):
    """从 p0 到 p1 的方截面杆件（w 宽 × h 高），含两端封口。"""
    d = (p1 - p0)
    ln = d.length
    if ln < 1e-5:
        return None
    d = d.normalized()
    up = Vector((0.0, 0.0, 1.0))
    if abs(d.dot(up)) > 0.985:
        up = Vector((0.0, 1.0, 0.0))
    side = d.cross(up).normalized()
    up2 = side.cross(d).normalized()
    verts, faces, uvs = [], [], []
    quad = [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]
    for end, p in ((0, p0), (1, p1)):
        for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            verts.append(p + side * (sx * w * 0.5) + up2 * (sy * h * 0.5))
    faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5),
             (2, 3, 7, 6), (3, 0, 4, 7)]
    for _ in range(6):
        uvs.extend([Vector((u, v, 0.0)) for (u, v) in quad])
    return verts, faces, uvs


def bar(name, p0, p1, w, h, coll, mat, zone):
    data = local_z(p0, p1, w, h)
    if data is None:
        return None
    verts, faces, uvs = data
    uvs = [czone_uv(zone, v.x, v.y) for v in uvs]
    return poly_mesh(name, verts, faces, uvs, coll, mat)


def tapered_cyl(name, cx, cy, z0, z1, r0, r1, seg, coll, mat, zone):
    """竖直圆台（底 r0 顶 r1），带顶底封口。"""
    verts, faces, uvs = [], [], []
    for i in range(seg):
        a = 2.0 * math.pi * i / seg
        verts.append(Vector((cx + r0 * math.cos(a), cy + r0 * math.sin(a), z0)))
        uvs.append(czone_uv(zone, i / seg, 0.0))
    for i in range(seg):
        a = 2.0 * math.pi * i / seg
        verts.append(Vector((cx + r1 * math.cos(a), cy + r1 * math.sin(a), z1)))
        uvs.append(czone_uv(zone, i / seg, 1.0))
    for i in range(seg):
        j = (i + 1) % seg
        faces.append((i, j, seg + j, seg + i))
    faces.append(tuple(range(seg - 1, -1, -1)))
    faces.append(tuple(range(seg, 2 * seg)))
    return poly_mesh(name, verts, faces, uvs, coll, mat)


def build_lake_bank(variant):
    """湖岸模块（1/22 圆周，4.07m 弦）：驳岸石 + 水位线 + 草坡过渡。

    pivot = **湖心**（几何整体坐在半径 14.3m 处），代码按 22 个 yaw 摆一圈即可，
    不用算切向偏移——这是刻意的：圆心 pivot 让 22 件首尾天然共点。
    """
    def fn(coll, mat):
        hgt = (0.52, 0.56, 0.60)[variant]
        r_in, r_out = 14.05, 14.55
        r_grass = 15.90  # 外缘 15.90：AUD-703 的「与宿舍楼体净空≥0.3m」还留着 0.38m
        a0, a1 = -LAKE_SPAN * 0.5 + 0.05, LAKE_SPAN * 0.5 - 0.05
        steps = 6
        parts = []

        def edge(r, z):
            return lambda n: [arc_pt(r, a0 + (a1 - a0) * i / n, z) for i in range(n + 1)]

        # 石顶面（内→外）
        parts.append(quad_strip("bank_top", edge(r_in, hgt), edge(r_out, hgt), steps,
                                coll, mat, "bankstone", 0.0, 0.5))
        # 迎水面（竖直）
        parts.append(quad_strip("bank_face", edge(r_in, 0.0), edge(r_in, hgt), steps,
                                coll, mat, "bankstone", 0.0, 1.0))
        # 外侧面（竖直，露在草坡下面）
        # S18b：原来取 bankstone 的 0.6..1.0（图集里偏苔绿的一段），13:00 背光下整条外沿
        # 读成"黑竖块"（s17-lakebank 实拍）。改成同一块石料的 0.0..0.5，与顶面/迎水面同色。
        parts.append(quad_strip("bank_back", edge(r_out, 0.0), edge(r_out, hgt * 0.55), steps,
                                coll, mat, "bankstone", 0.0, 0.5))
        # 草坡：从石顶外缘（r_out, hgt）落到（r_grass, 0.04），3 段
        for k in range(3):
            t0, t1 = k / 3.0, (k + 1) / 3.0
            r0 = r_out + (r_grass - r_out) * t0
            r1 = r_out + (r_grass - r_out) * t1
            z0 = hgt - (hgt - 0.04) * t0
            z1 = hgt - (hgt - 0.04) * t1
            parts.append(quad_strip("bank_grass%d" % k, edge(r0, z0), edge(r1, z1), steps,
                                    coll, mat, "bankstone", 0.0, 0.5))
        # 水位线：贴着迎水面 2cm 外的一条暗湿带（0.14..0.26）
        parts.append(quad_strip("bank_wetline", edge(r_in - 0.02, 0.14),
                                edge(r_in - 0.02, 0.26), steps,
                                coll, mat, "mud", 0.0, 1.0))
        # 变体件：A 一块落石、B 一丛草、C 一块斜石——打断 22 件的节奏
        if variant == 0:
            parts.append(cbox("bank_boulder", LAKE_R - 0.15, 0.55, 0.16,
                              0.55, 0.42, 0.32, coll, mat, "bankstone"))
        elif variant == 1:
            # S18b：原来是 4 根 0.16×0.16×0.30 的草簇方盒，13:00 逆光下排成"绿色栅栏柱"，
            # 在 s17-lakebank 里被读成两块黑竖块。改成一块贴水的扁落石，保留 A/B 节奏。
            parts.append(cbox("bank_boulder", LAKE_R + 0.05, -0.85, 0.12,
                              0.62, 0.46, 0.26, coll, mat, "bankstone"))
        else:
            parts.append(cbox("bank_tilt", LAKE_R + 0.15, -0.70, 0.30,
                              0.46, 0.60, 0.46, coll, mat, "bankstone"))
        return L.join_parts(parts, "site_lake_bank_%s" % "abc"[variant])

    return fn


def build_boulder(variant):
    """湖岸散石：ico 球噪声位移 + 底切平，subdiv 4（5120 tri）。

    S18b：原来借 S14 的 veg_rock_a/b/c（subdiv 3、只有 4 个低频正弦），放大到 1m 级
    就是一颗光滑土豆，湖岸近景里读成"低模灰团"。这里有独立的 high-freq 起伏，
    贴图走 civic 图集的 bankstone 块（与驳岸同石料），不再依赖 nature 贴图。
    """
    def fn(coll, mat):
        r = (0.56, 0.46, 0.38)[variant]
        rng = random.Random(131 + variant * 23)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=r,
                                              location=(0.0, 0.0, 0.0))
        obj = bpy.context.active_object
        obj.name = "site_boulder_%s" % "abc"[variant]
        mel = obj.data
        lump = [rng.uniform(-0.55, 0.55) for _ in range(6)]
        for v in mel.vertices:
            n = v.co.normalized()
            f = (1.0 + 0.16 * math.sin(n.x * 3.1 + lump[0])
                 + 0.12 * math.sin(n.y * 2.7 + lump[1])
                 + 0.10 * math.sin(n.z * 3.9 + lump[2])
                 + 0.05 * math.sin(n.x * 7.0 + lump[3])
                 + 0.028 * math.sin(n.x * 13.0 + lump[4] + n.z * 2.0)
                 + 0.020 * math.sin(n.y * 17.0 + lump[5] - n.x * 3.0)
                 + 0.012 * math.sin((n.x + n.y) * 29.0 + lump[0]))
            v.co = Vector((v.co.x * f, v.co.y * f, v.co.z * f))
        for v in mel.vertices:
            v.co.z = v.co.z * 0.72 + r * 0.40
            v.co.z = max(0.0, v.co.z)
        mel.update()
        uv = mel.uv_layers.new(name="UVMap")
        for poly in mel.polygons:
            for li in poly.loop_indices:
                co = mel.vertices[mel.loops[li].vertex_index].co
                u01 = math.atan2(co.y, co.x) / (2.0 * math.pi) + 0.5
                w01 = min(1.0, max(0.0, co.z / (r * 1.2)))
                uv.data[li].uv = czone_uv("bankstone", 0.22 + 0.56 * u01,
                                          0.22 + 0.56 * w01)
        mel.materials.append(mat)
        L.move_to_collection(obj, coll)
        try:
            bpy.ops.object.shade_smooth()
        except RuntimeError:
            pass
        return L.join_parts([obj], obj.name)

    return fn


def build_clue_stake(coll, mat):
    """环境线索木牌：1.56m 立柱 + 小牌面 + 上压条。

    pivot = 地面中心，牌面朝本地 -y。替换原来是代码盒悬在半空的那块「黑牌」——
    线索点该是插在地上的木牌，不是浮空的板。
    """
    parts = [
        cbox("clue_post", 0.0, 0.0, 0.68, 0.08, 0.08, 1.36, coll, mat, "polewood"),
        cbox("clue_board", 0.0, -0.02, 1.04, 0.55, 0.035, 0.42, coll, mat, "polewood"),
        cbox("clue_batten", 0.0, -0.05, 1.28, 0.59, 0.02, 0.05, coll, mat, "polewood"),
        # 正面贴一张浅色「纸」：远看是公告牌，不是一只木箱。
        cbox("clue_paper", 0.0, -0.045, 1.05, 0.46, 0.004, 0.32, coll, mat, "paint"),
    ]
    return L.join_parts(parts, "site_clue_stake")


def build_lake_bed(coll, mat):
    """湖底：24 边形浅碗（单面朝上 + 一圈裙边），pivot = 湖心、水面下。"""
    seg = 24
    rings = ((0.0, 0.16), (5.0, 0.14), (10.0, 0.09), (14.6, 0.02))
    verts, faces, uvs = [], [], []
    for r, z in rings:
        for i in range(seg):
            a = 2.0 * math.pi * i / seg
            verts.append(Vector((r * math.cos(a), r * math.sin(a), z)))
            uvs.append(czone_uv("mud", 0.5 + 0.5 * math.cos(a) * r / 14.6,
                                0.5 + 0.5 * math.sin(a) * r / 14.6))
    for k in range(len(rings) - 1):
        for i in range(seg):
            j = (i + 1) % seg
            a = k * seg + i
            b = k * seg + j
            c = (k + 1) * seg + j
            d = (k + 1) * seg + i
            faces.append((a, d, c, b))
    # 中心点补面
    center = len(verts)
    verts.append(Vector((0.0, 0.0, rings[0][1])))
    uvs.append(czone_uv("mud", 0.5, 0.5))
    for i in range(seg):
        j = (i + 1) % seg
        faces.append((center, j, i))
    # 裙边：外圈落到 0
    base = len(verts)
    for i in range(seg):
        a = 2.0 * math.pi * i / seg
        verts.append(Vector((14.6 * math.cos(a), 14.6 * math.sin(a), -0.04)))
        uvs.append(czone_uv("mud", 0.5, 0.5))
    outer0 = (len(rings) - 1) * seg
    for i in range(seg):
        j = (i + 1) % seg
        faces.append((outer0 + i, outer0 + j, base + j, base + i))
    return poly_mesh("site_lake_bed", verts, faces, uvs, coll, mat)


def build_street_lamp(coll, mat):
    """路灯：底座+灯杆+检修门（Post）/ 灯臂（Arm）/ 灯头壳（Head）/ 灯帽（Cap）/ 灯罩（Glass）。

    pivot = 地面中心；灯头中心仍在 x=0.40（与旧 C# 的 headOffset/点光位置同值，
    夜间灯光收集口径不用改）。**刻意拆成 5 个对象**：Godot 侧要分别套
    铁艺磨损 shader（Post/Arm）、旧漆灯帽（Cap）、白瓷/坏灯灯头（Head）、自发光灯罩（Glass），
    合并成一个 mesh 就没法逐件换材质了（S13 门套多 mesh 同法）。
    """
    post = L.join_parts([
        cbox("lamp_base", 0.0, 0.0, 0.03, 0.36, 0.36, 0.06, coll, mat, "steel"),
        tapered_cyl("lamp_pole", 0.0, 0.0, 0.06, 4.20, 0.105, 0.072, 10,
                    coll, mat, "steel"),
        cbox("lamp_door", 0.0, -0.105, 0.95, 0.13, 0.02, 0.26, coll, mat, "steel"),
    ], "Post")
    arm = L.join_parts([
        cbox("lamp_arm", 0.22, 0.0, 4.18, 0.46, 0.07, 0.08, coll, mat, "steel"),
    ], "Arm")
    head = L.join_parts([
        cbox("lamp_head", 0.40, 0.0, 4.35, 0.50, 0.30, 0.50, coll, mat, "steel"),
    ], "Head")
    cap = L.join_parts([
        cbox("lamp_cap", 0.40, 0.0, 4.53, 0.56, 0.36, 0.06, coll, mat, "steel"),
    ], "Cap")
    glass = L.join_parts([
        cbox("lamp_glass", 0.40, 0.0, 4.21, 0.44, 0.44, 0.02, coll, mat, "glass"),
    ], "Glass")
    return [post, arm, head, cap, glass]


def build_utility_pole(coll, mat):
    """电线杆：锥形杆 + 横担 + 三只绝缘子 + 拉线（含地锚）。

    pivot = 地面中心；横担沿本地 +x（代码按 yaw 让横担横跨线路走向）。
    """
    parts = [tapered_cyl("pole_shaft", 0.0, 0.0, 0.0, 7.0, 0.155, 0.095, 8,
                         coll, mat, "polewood"),
             cbox("pole_crossarm", 0.0, 0.0, 6.60, 1.90, 0.09, 0.12, coll, mat, "polewood")]
    for k, x in enumerate((-0.80, 0.0, 0.80)):
        parts.append(tapered_cyl("pole_iso%d" % k, x, 0.0, 6.66, 6.84, 0.055, 0.045, 6,
                                 coll, mat, "glass"))
    stay = bar("pole_stay", Vector((0.10, 0.0, 6.42)), Vector((2.30, 0.0, 0.12)),
               0.028, 0.028, coll, mat, "steel")
    if stay is not None:
        parts.append(stay)
    parts.append(cbox("pole_anchor", 2.30, 0.0, 0.05, 0.18, 0.18, 0.10,
                      coll, mat, "steel"))
    return L.join_parts(parts, "site_utility_pole")


def build_wire(coll, mat):
    """电线单跨：18m 悬链（跨中下垂 3% = 0.54m），方截面 3.5cm。

    pivot = 起点（挂点），沿本地 +x 延伸；代码按 yaw 对齐线路走向后直接拼。
    """
    span = 18.0
    sag = span * 0.03
    n = 12
    pts = []
    for i in range(n + 1):
        t = i / n
        x = span * t
        z = -sag * 4.0 * t * (1.0 - t)
        pts.append(Vector((x, 0.0, z)))
    parts = []
    for i in range(n):
        seg = bar("wire_%02d" % i, pts[i], pts[i + 1], 0.035, 0.035, coll, mat, "wire")
        if seg is not None:
            parts.append(seg)
    return L.join_parts(parts, "site_wire")


def build_road_mark(coll, mat):
    """斑马线一道：0.45×0.70 白漆板，6mm 厚（抬离路面，防 z-fighting）。"""
    parts = [cbox("mark_top", 0.0, 0.0, 0.003, 0.45, 0.70, 0.006, coll, mat, "paint")]
    return L.join_parts(parts, "site_road_mark")


def build_road_line(coll, mat):
    """标线 1m 单元：0.15 宽实线（停止线按 5.2m 非等比缩放，漆面无图案无失真）。"""
    parts = [cbox("line_top", 0.0, 0.0, 0.003, 1.0, 0.15, 0.006, coll, mat, "paint")]
    return L.join_parts(parts, "site_road_line")


def build_road_patch(coll, mat):
    """沥青修补块：2.0×1.2 不规则八边形，8mm 厚，冷黑骨料。"""
    poly2d = [(-0.94, -0.52), (-0.35, -0.60), (0.30, -0.56), (0.96, -0.42),
              (0.88, 0.44), (0.24, 0.58), (-0.42, 0.55), (-0.98, 0.36)]
    parts = [tri_prism("patch_slab", poly2d, 0.0, 0.008, coll, mat, "asphalt", 0.25,
                       uvfn=czone_uv)]
    return L.join_parts(parts, "site_road_patch")


def build_manhole(coll, mat):
    """井盖：外圈座（r 0.34..0.42，5cm 高）+ 盖板（r 0.335，2cm 厚）。"""
    seg = 18
    parts = []
    ring = []
    for i in range(seg):
        a = 2.0 * math.pi * i / seg
        ring.append((math.cos(a), math.sin(a)))
    verts, faces, uvs = [], [], []
    for r, z in ((0.34, 0.05), (0.42, 0.05), (0.42, 0.0), (0.34, 0.0)):
        for (cx, cy) in ring:
            verts.append(Vector((r * cx, r * cy, z)))
            uvs.append(czone_uv("steel", 0.5 + 0.4 * cx, 0.5 + 0.4 * cy))
    for band in range(4):
        b0, b1 = band * seg, ((band + 1) % 4) * seg
        for i in range(seg):
            j = (i + 1) % seg
            faces.append((b0 + i, b0 + j, b1 + j, b1 + i))
    parts.append(poly_mesh("manhole_rim", verts, faces, uvs, coll, mat))
    lid = tapered_cyl("manhole_lid", 0.0, 0.0, 0.048, 0.068, 0.335, 0.335, seg,
                      coll, mat, "asphalt")
    parts.append(lid)
    return L.join_parts(parts, "site_manhole")


CIVIC_SPECS = [
    ("site_lake_bank_a", build_lake_bank(0)),
    ("site_lake_bank_b", build_lake_bank(1)),
    ("site_lake_bank_c", build_lake_bank(2)),
    ("site_lake_bed", build_lake_bed),
    ("site_clue_stake", build_clue_stake),
    ("site_boulder_a", build_boulder(0)),
    ("site_boulder_b", build_boulder(1)),
    ("site_boulder_c", build_boulder(2)),
    ("site_street_lamp", build_street_lamp),
    ("site_utility_pole", build_utility_pole),
    ("site_wire", build_wire),
    ("site_road_mark", build_road_mark),
    ("site_road_line", build_road_line),
    ("site_road_patch", build_road_patch),
    ("site_manhole", build_manhole),
]


PROP_SPECS = [
    ("site_wall_seg", build_wall_seg),
    ("site_wall_pillar", build_wall_pillar),
    ("site_wall_breach", build_wall_breach),
    ("site_hoop", build_hoop),
    ("site_goal", build_goal),
    ("site_track_line", build_track_line),
    ("site_parking_stall", build_parking_stall),
]


def main() -> int:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--textures", required=True)
    args = ap.parse_args(argv)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat = make_material("site_ground_trim", args.textures)
    props = make_material("site_props_trim", args.textures,
                          image=load_props_tex(args.textures))
    civic_img = bpy.data.images.load(
        os.path.join(args.textures, "site_civic_trim.png"), check_existing=True)
    civic = make_material("site_civic_trim", args.textures, image=civic_img)

    for name, fn in SPECS:
        coll = L.new_collection(name)
        obj = fn(coll, mat)
        obj.data.calc_loop_triangles()
        print(f"BUILD {name} tris={len(obj.data.loop_triangles)}")

    for name, fn in PROP_SPECS:
        coll = L.new_collection(name)
        obj = fn(coll, props)
        obj.data.calc_loop_triangles()
        print(f"BUILD {name} tris={len(obj.data.loop_triangles)}")

    for name, fn in CIVIC_SPECS:
        coll = L.new_collection(name)
        obj = fn(coll, civic)
        objs = obj if isinstance(obj, (list, tuple)) else [obj]
        for o in objs:
            o.data.calc_loop_triangles()
        tris = sum(len(o.data.loop_triangles) for o in objs)
        print(f"BUILD {name} tris={tris} objs={len(objs)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print(f"SAVED {args.out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
