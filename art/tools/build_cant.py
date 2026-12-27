"""S13 食堂 kit：生成 art/src/cant/cant.blend（只出资产，不接场景）。

用法（无头）：

    blender -b --factory-startup -P art/tools/build_cant.py -- \
        --out art/src/cant/cant.blend --textures assets/art/textures/cant

四件（坐标：Blender +Y = Godot -Z，Metric / Scale 1.0）：

- `cant_shell`   食堂外壳 14.0 × 10.0 × 4.2（墙厚 0.2；西墙 2 个售卖窗口洞 + 2 樘窗洞，
                 南墙 3 樘窗洞，东山墙 2 樘；地板/吊顶/屋面板/女儿墙+压顶/排烟罩/排气管）。
                 **墙面不写上 atlas 的 UV 分区意义**：集成时由 C# 把墙 mesh 材质覆盖成
                 共享 `BuildingWall` 世界空间 shader（AUD-706 口径），atlas 只落在
                 屋面板/女儿墙/室内地砖上。
- `cant_counter` 售卖台组合 0.65 × 2.30 × 2.00（台体/不锈钢台面/双饭盆/汤桶/玻璃挡板 +
                 钢立柱）。pivot = 底面·贴墙面中心（x=0 面贴墙，台体朝 -x 外伸）。
- `cant_table`   餐桌 1.20 × 0.60 × 0.75（台面/裙板/四腿/横撑）。
- `cant_bench`   连体凳 1.20 × 0.35 × 0.45（座面/两侧板腿/横撑）。

尺寸口径来自 `src/CampusSpike.cs`：`Building("Canteen", 14×4.2×10 @ (18,0,-45))`、
`BuildCanteenWindow`（Frame 0.6×1.8×1.6 @ (11.2,0,-49)）、早餐窗（0.3×1.8×2.4 @ (10.8,0,-41)）、
`BuildFacadeWindows` 食堂窗位（南 x 13/18/23、东 x=25.01、西 x=10.99，1.8×1.3 @ y2.7）。
"""
from __future__ import annotations

import argparse
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bmesh  # noqa: E402
import bpy  # noqa: E402
import build_lib as L  # noqa: E402  几何工具（add_box/add_cyl/join_parts…）复用
from mathutils import Euler  # noqa: E402

# ── atlas 分区（与 gen_site_textures.py 的 cant 六区一致）────────────
ZONE = {
    "plaster": (0.02, 0.66, 0.33, 0.98),
    "tile": (0.35, 0.66, 0.66, 0.98),
    "steel": (0.68, 0.66, 0.98, 0.98),
    "wood": (0.02, 0.35, 0.33, 0.65),
    "paint": (0.35, 0.35, 0.66, 0.65),
    "stone": (0.68, 0.35, 0.98, 0.65),
    "asphalt": (0.02, 0.02, 0.33, 0.32),
    "tactile": (0.35, 0.02, 0.66, 0.32),
    "roofdark": (0.68, 0.02, 0.98, 0.32),
}
L.ZONE = ZONE

GLASS_MAT = None


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--textures", required=True)
    return ap.parse_args(argv)


def build_kit_material(tex_dir):
    trim = L.load_image(os.path.join(tex_dir, "cant_trim.png"))
    orm = L.load_image(os.path.join(tex_dir, "cant_orm.png"), non_color=True)
    normal = L.load_image(os.path.join(tex_dir, "cant_normal.png"), non_color=True)
    mat = bpy.data.materials.new("cant_kit")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex_a = nt.nodes.new("ShaderNodeTexImage")
    tex_a.image = trim
    tex_o = nt.nodes.new("ShaderNodeTexImage")
    tex_o.image = orm
    tex_n = nt.nodes.new("ShaderNodeTexImage")
    tex_n.image = normal
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0
    nmap = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(tex_a.outputs["Color"], mix.inputs["A"])
    nt.links.new(tex_o.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Red"], mix.inputs["B"])
    nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    nt.links.new(sep.outputs["Green"], bsdf.inputs["Roughness"])
    nt.links.new(sep.outputs["Blue"], bsdf.inputs["Metallic"])
    nt.links.new(tex_n.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    L.MAT = mat
    return mat


def build_glass_material():
    global GLASS_MAT
    mat = bpy.data.materials.new("cant_glass")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (0.82, 0.90, 0.94, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.04
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["IOR"].default_value = 1.45
    bsdf.inputs["Alpha"].default_value = 0.16
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    mat.use_backface_culling = False
    mat.show_transparent_back = True
    try:
        mat.surface_render_method = "BLENDED"
    except Exception:  # noqa: BLE001
        pass
    GLASS_MAT = mat
    return mat


def subtract_spans(z0, z1, cuts):
    spans = []
    cur = z0
    for c0, c1 in sorted(cuts):
        if c1 <= cur:
            continue
        if c0 > cur:
            spans.append((cur, min(c0, z1)))
        cur = max(cur, c1)
        if cur >= z1:
            break
    if cur < z1:
        spans.append((cur, z1))
    return [(a, b) for a, b in spans if b - a > 1e-4]


def grid_slab(name, sx, sy, thick, loc, zone, coll, tile=2.0, bevel=0.0):
    """按 tile 米分格的薄板：每格一个 box，各自 UV 铺满 atlas 分区，
    避免「一整块 28m 面把 2K 贴图拉成一片糊」。"""
    nx = max(1, int(round(sx / tile)))
    ny = max(1, int(round(sy / tile)))
    tw, td = sx / nx, sy / ny
    parts = []
    for i in range(nx):
        for j in range(ny):
            x = loc[0] - sx / 2.0 + tw * (i + 0.5)
            y = loc[1] - sy / 2.0 + td * (j + 0.5)
            parts.append(L.add_box(f"{name}_{i:02d}_{j:02d}", (tw, td, thick),
                                   (x, y, loc[2]), zone, coll, bevel=bevel, segments=1))
    return parts


def wall_with_holes(name, axis, fixed, thickness, a0, a1, z0, z1, holes, coll,
                    zone="plaster", bevel=0.006):
    """带矩形洞的墙：axis='x' 时墙面法线沿 x（a=y），axis='y' 时法线沿 y（a=x）。
    holes = [(a_lo, a_hi, z_lo, z_hi), …]。按洞边切竖条，再逐条减去洞占的 z 段。"""
    edges = {a0, a1}
    for (ha0, ha1, _hz0, _hz1) in holes:
        edges.add(max(a0, min(a1, ha0)))
        edges.add(max(a0, min(a1, ha1)))
    edges = sorted(edges)
    parts = []
    for i in range(len(edges) - 1):
        sa, sb = edges[i], edges[i + 1]
        if sb - sa < 1e-4:
            continue
        mid = (sa + sb) * 0.5
        cuts = [(hz0, hz1) for (ha0, ha1, hz0, hz1) in holes if ha0 <= mid <= ha1]
        for (vz0, vz1) in subtract_spans(z0, z1, cuts):
            if axis == "x":
                size = (thickness, sb - sa, vz1 - vz0)
                loc = (fixed, mid, (vz0 + vz1) * 0.5)
            else:
                size = (sb - sa, thickness, vz1 - vz0)
                loc = (mid, fixed, (vz0 + vz1) * 0.5)
            parts.append(L.add_box(f"{name}_{i}_{len(parts)}", size, loc, zone, coll,
                                   bevel=bevel, segments=1))
    return parts


def build_shell(coll):
    """食堂外壳 14 × 10 × 4.2。局部系：x ∈ [-7,7]，y ∈ [-5,5]（y=-5 是南墙，靠广场）。
    返回 [墙体, 其余构件]：墙 mesh 由 C# 改名 `Canteen` 并盖世界空间 BuildingWall shader
    （AUD-706），其余（楼板/女儿墙/压顶/屋面设备/窗台）用 kit atlas 材质。"""
    W, D, H, t = 14.0, 10.0, 4.20, 0.20
    hx, hy = W / 2.0, D / 2.0
    walls = []
    parts = []

    # 西墙（x=-7）：售卖窗口洞 ×2（贴现有窗组尺寸）+ 2 樘立窗
    walls += wall_with_holes("w_w", "x", -hx + t / 2.0, t, -hy, hy, 0.0, H, [
        (3.20, 4.80, 0.0, 1.85),    # 打饭窗口（world z=-49）
        (-4.20, -2.80, 0.0, 1.85),  # 早餐窗口（world z=-41）
        (0.10, 1.90, 2.05, 3.35),   # 立窗（world z=-46）
        (-3.90, -2.10, 2.05, 3.35),  # 立窗（world z=-42）
    ], coll)
    # 东墙（x=+7）：2 樘立窗
    walls += wall_with_holes("w_e", "x", hx - t / 2.0, t, -hy, hy, 0.0, H, [
        (0.10, 1.90, 2.05, 3.35),
        (-3.90, -2.10, 2.05, 3.35),
    ], coll)
    # 北墙（y=+5）：实心
    walls += wall_with_holes("w_n", "y", hy - t / 2.0, t, -hx, hx, 0.0, H, [], coll)
    # 南墙（y=-5）：3 樘立窗（world x 13/18/23 → 局部 -5/0/+5）
    walls += wall_with_holes("w_s", "y", -hy + t / 2.0, t, -hx, hx, 0.0, H, [
        (-5.80, -4.20, 2.05, 3.35),
        (-0.80, 0.80, 2.05, 3.35),
        (4.20, 5.80, 2.05, 3.35),
    ], coll)

    # 室内衬面：墙体外侧走世界空间 BuildingWall shader（做旧/雨痕），室内若是同一面
    # 就会变成土黄木板色。这里在墙内侧 1cm 加一层 plaster 薄衬（洞口同位置放大 1.5cm），
    # 让室内读成抹灰墙，同时不挡洞口。
    def holes_expanded(holes, pad=0.015):
        return [(a0 - pad, a1 + pad, z0, z1 + pad) for (a0, a1, z0, z1) in holes]

    west = [(3.20, 4.80, 0.0, 1.85), (-4.20, -2.80, 0.0, 1.85),
            (0.10, 1.90, 2.05, 3.35), (-3.90, -2.10, 2.05, 3.35)]
    east = [(0.10, 1.90, 2.05, 3.35), (-3.90, -2.10, 2.05, 3.35)]
    south = [(-5.80, -4.20, 2.05, 3.35), (-0.80, 0.80, 2.05, 3.35),
             (4.20, 5.80, 2.05, 3.35)]
    lin = 0.02
    parts += wall_with_holes("in_w", "x", -hx + t + lin / 2.0 + 0.001, lin,
                             -hy + t, hy - t, 0.0, H, holes_expanded(west), coll,
                             zone="plaster", bevel=0.0)
    parts += wall_with_holes("in_e", "x", hx - t - lin / 2.0 - 0.001, lin,
                             -hy + t, hy - t, 0.0, H, holes_expanded(east), coll,
                             zone="plaster", bevel=0.0)
    parts += wall_with_holes("in_n", "y", hy - t - lin / 2.0 - 0.001, lin,
                             -hx + t, hx - t, 0.0, H, [], coll, zone="plaster", bevel=0.0)
    parts += wall_with_holes("in_s", "y", -hy + t + lin / 2.0 + 0.001, lin,
                             -hx + t, hx - t, 0.0, H, holes_expanded(south), coll,
                             zone="plaster", bevel=0.0)

    # 地面 / 吊顶（屋面板 + 女儿墙 + 压顶仍由 C# `Building()` 的 RoofTrim 与
    # `BuildFacadeTrim` 建代码段：AUD-421/422/430 判的就是那两个 BoxMesh 段，本资产不重复）
    parts += grid_slab("floor", W - 2 * t, D - 2 * t, 0.12, (0.0, 0.0, 0.06), "tile",
                       coll, tile=2.0)
    parts.append(L.add_box("ceiling", (W - 2 * t, D - 2 * t, 0.08), (0.0, 0.0, 3.82),
                           "plaster", coll, bevel=0.0, segments=1))

    # 屋面设备：排烟罩 + 补风管 + 排气管 ×2（"排烟口"）——屋面在 4.8（RoofTrim 板顶）
    parts.append(L.add_box("vent_hood", (1.40, 1.00, 0.55), (3.20, 2.10, 5.08),
                           "roofdark", coll, bevel=0.008))
    parts.append(L.add_box("vent_throat", (1.10, 0.80, 0.30), (3.20, 2.10, 4.95),
                           "roofdark", coll, bevel=0.006))
    for i, (px_, py_) in enumerate(((-3.40, -1.80), (-3.40, 0.60))):
        parts.append(L.add_cyl(f"vent_pipe_{i}", 0.16, 1.30, (px_, py_, 5.45),
                               "steel", coll, verts=14, bevel=0.004))
        parts.append(L.add_cyl(f"vent_cap_{i}", 0.22, 0.06, (px_, py_, 6.13),
                               "roofdark", coll, verts=14, bevel=0.003))

    # 售卖窗口洞的窗台板（洞下沿外挑 8cm，让台面与外墙面有交接）
    parts.append(L.add_box("sill_dining", (0.10, 1.70, 0.06),
                           (-hx - 0.03, 4.00, 1.85), "steel", coll, bevel=0.004))
    parts.append(L.add_box("sill_breakfast", (0.10, 1.50, 0.06),
                           (-hx - 0.03, -3.50, 1.85), "steel", coll, bevel=0.004))

    # V2c：屋顶设备层 + 西立面细节（全部并入本 trim mesh，不胀旧 AABB）
    v2c_roof_equipment(parts, coll)
    v2c_west_facade(parts, coll)

    obj = L.join_parts(walls, "cant_shell_wall")
    trim = L.join_parts(parts, "cant_shell_trim")
    sign = build_sign(coll)  # V8：新增 sibling mesh（凹刻「食堂打饭」+ 顶点色墨）
    return [obj, trim, sign]


def build_counter(coll):
    """售卖台组合：pivot 底面·贴墙面中心（x=0 是墙，台体朝 -x 外伸 0.65）。
    宽度 1.58 < 洞口 1.60（cant_shell 西墙打饭窗口洞），玻璃挡板顶 1.84 < 洞顶 1.85。"""
    parts = [
        L.add_box("body", (0.60, 1.50, 0.92), (-0.30, 0.0, 0.48), "paint", coll,
                  bevel=0.008),
        L.add_box("top", (0.70, 1.58, 0.06), (-0.33, 0.0, 0.95), "steel", coll,
                  bevel=0.004),
        L.add_box("toe_kick", (0.08, 1.40, 0.14), (-0.62, 0.0, 0.07), "steel", coll,
                  bevel=0.003),
        L.add_box("apron", (0.03, 1.58, 0.10), (-0.665, 0.0, 0.88), "steel", coll,
                  bevel=0.002),
    ]
    for i, by in enumerate((-0.38, 0.12)):
        parts.append(L.add_cyl(f"basin_{i}", 0.20, 0.18, (-0.33, by, 1.07), "steel",
                               coll, verts=18, bevel=0.004))
    parts.append(L.add_cyl("soup_barrel", 0.22, 0.36, (-0.33, 0.56, 1.16), "steel",
                           coll, verts=18, bevel=0.004))
    # 玻璃挡板（三片）+ 两根立柱：整组落在洞口 1.60 内
    for i, by in enumerate((-0.51, 0.0, 0.51)):
        parts.append(L.add_box(f"guard_glass_{i}", (0.02, 0.48, 0.44),
                               (-0.58, by, 1.62), None, coll, bevel=0.0, segments=1,
                               mat=GLASS_MAT))
    for i, by in enumerate((-0.74, 0.74)):
        parts.append(L.add_box(f"guard_post_{i}", (0.04, 0.04, 0.62),
                               (-0.58, by, 1.35), "steel", coll, bevel=0.002))
    # V2c：打饭窗口外挑雨棚（并入本 mesh，不胀旧 AABB）
    v2c_counter_canopy(parts, coll)
    obj = L.join_parts(parts, coll.name)
    return obj


def build_table(coll):
    """餐桌 1.20 × 0.60 × 0.75。"""
    parts = [
        L.add_box("top", (1.20, 0.60, 0.05), (0.0, 0.0, 0.725), "wood", coll, bevel=0.006),
        L.add_box("apron_x", (1.10, 0.03, 0.10), (0.0, 0.27, 0.66), "wood", coll,
                  bevel=0.003),
        L.add_box("apron_y", (1.10, 0.03, 0.10), (0.0, -0.27, 0.66), "wood", coll,
                  bevel=0.003),
    ]
    for i, (sx, sy) in enumerate(((-0.52, -0.24), (-0.52, 0.24), (0.52, -0.24), (0.52, 0.24))):
        parts.append(L.add_box(f"leg_{i}", (0.06, 0.06, 0.70), (sx, sy, 0.35), "steel",
                               coll, bevel=0.003))
    parts.append(L.add_box("stretcher", (1.00, 0.04, 0.04), (0.0, 0.0, 0.22), "steel",
                           coll, bevel=0.002))
    return L.join_parts(parts, coll.name)


def build_bench(coll):
    """连体凳 1.20 × 0.35 × 0.45。"""
    parts = [
        L.add_box("seat", (1.20, 0.35, 0.05), (0.0, 0.0, 0.425), "wood", coll, bevel=0.005),
        L.add_box("rail", (1.06, 0.05, 0.06), (0.0, 0.0, 0.30), "steel", coll, bevel=0.002),
    ]
    for i, sx in enumerate((-0.50, 0.50)):
        parts.append(L.add_box(f"leg_{i}", (0.05, 0.30, 0.40), (sx, 0.0, 0.20), "steel",
                               coll, bevel=0.003))
    return L.join_parts(parts, coll.name)


# ════════════════════════════════════════════════════════════════════
# V2c（2026-12-25）食堂立面 + 屋顶设备层
# --------------------------------------------------------------------
# 口径（关键）：全部新件并入既有 mesh 且**不得撑大旧 AABB**
# （V2b 实测：任一 mesh AABB 胀出旧盒 ≈ +1 dc）。既有局部盒（Godot）：
#   cant_shell_trim  x[-7.080, 6.800] y[0, 6.160] z[-4.850, 4.800]
#   （V8b 后续：西界收到 -7.087——旧外框板拆除后贴墙背衬前脸；其余五面不变）
#   cant_shell_wall  x[-7.000, 7.000] y[0, 4.200] z[-5.000, 5.000]
#   cant_counter     x[-0.680, 0.020] y[0, 1.840] z[-0.790, 0.790]
# 因此西立面（x=-7 面）外挑最多 0.08m，屋面（板顶 4.8）设备限高 1.36m；
# 南/北/东三面在旧盒内无外挑余量，本批不做外挑件（如实记录）。
# ════════════════════════════════════════════════════════════════════

TRIM_X_MIN = -7.087  # V8b：旧外框板回收后贴墙背衬前脸（原 -7.080）
TRIM_X_MAX = 6.800
TRIM_Y_MAX = 6.160
TRIM_Z_MIN = -4.850
TRIM_Z_MAX = 4.800


def g2b(p):
    """Godot 局部 (x,y,z) → Blender (x,-z,y)。"""
    return (p[0], -p[2], p[1])


def add_box_v2c(name, size, loc_g, zone, coll, rot=(0.0, 0.0, 0.0), bevel=0.006,
                segments=1):
    """带旋转盒体：size/loc/rot 均为 **Godot 局部轴**口径
    （x 横向 / y 竖直 / z 沿墙），内部换算到 Blender 轴（x, -z, y）。
    先建原点盒 → 旋转 → 落位 → 全烘焙；UV 由 build_lib 按 Blender 轴生成。
    V2c 小件一律 segments=1（44 tris/盒，segments=2 要 108）以守住 kit 面数预算。"""
    size_bl = (size[0], size[2], size[1])
    o = L.add_box(name, size_bl, (0.0, 0.0, 0.0), zone, coll, bevel=bevel,
                   segments=segments)
    o.rotation_euler = rot
    o.location = g2b(loc_g)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o


def add_cyl_x_v2c(name, radius, length, loc_g, zone, coll, verts=16, bevel=0.002):
    """水平圆管（Godot 轴 X）。"""
    o = L.add_cyl(name, radius, length, (0.0, 0.0, 0.0), zone, coll,
                  verts=verts, bevel=bevel)
    o.rotation_euler = (0.0, math.radians(90.0), 0.0)
    o.location = g2b(loc_g)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o


def v2c_solar_group(parts, coll, cx, cz):
    """太阳能热水器组：2 块倾斜集热板（朝南 30°）+ 前后支架 + 顶部横管。"""
    tilt = math.radians(30.0)
    for i, px in enumerate((cx - 0.65, cx + 0.65)):
        parts.append(add_box_v2c(f"solar_panel_{i}", (1.20, 0.06, 0.95),
                                 (px, 5.38, cz), "roofdark", coll,
                                 rot=(tilt, 0.0, 0.0), bevel=0.008))
        # 前（南，矮）后（北，高）支架
        parts.append(add_box_v2c(f"solar_leg_f_{i}", (0.05, 0.34, 0.05),
                                 (px, 4.95, cz + 0.34), "steel", coll,
                                 bevel=0.003))
        parts.append(add_box_v2c(f"solar_leg_b_{i}", (0.05, 0.78, 0.05),
                                 (px, 5.17, cz - 0.34), "steel", coll,
                                 bevel=0.003))
    # 顶部横向连管（沿 X，低面数：10 边 + 小倒角）
    parts.append(add_cyl_x_v2c("solar_header", 0.055, 2.6,
                               (cx, 5.52, cz - 0.42), "steel", coll, verts=10,
                               bevel=0.002))


def v2c_roof_equipment(parts, coll):
    """屋面设备层：太阳能组 ×2、不锈钢水箱、排烟风机+风帽、检修口、
    屋面雨水口、检修爬梯、分格缝。全部落在旧 AABB 内（y ≤ 6.16）。"""
    # ── 太阳能热水器组 ×2（西半屋面，一南一北）──
    v2c_solar_group(parts, coll, -5.20, 2.60)
    v2c_solar_group(parts, coll, -5.20, -2.60)

    # ── 不锈钢水箱（中偏北，05 视野内不被东侧树遮）：基座 + 支架 + 罐体 + 顶盖 + 爬梯 ──
    parts.append(add_box_v2c("tank_curb", (1.30, 0.12, 1.30),
                             (1.20, 4.86, -3.40), "stone", coll, bevel=0.008))
    for i, (sx, sz) in enumerate(((-0.50, -0.50), (-0.50, 0.50),
                                  (0.50, -0.50), (0.50, 0.50))):
        parts.append(add_box_v2c(f"tank_leg_{i}", (0.07, 0.35, 0.07),
                                 (1.20 + sx, 5.095, -3.40 + sz), "steel",
                                 coll, bevel=0.004))
    parts.append(L.add_cyl("tank_body", 0.50, 0.78,
                           g2b((1.20, 5.66, -3.40)), "steel", coll,
                           verts=12, bevel=0.002))
    parts.append(L.add_cyl("tank_cap", 0.53, 0.06,
                           g2b((1.20, 6.08, -3.40)), "roofdark", coll,
                           verts=12, bevel=0.002))
    # 罐体爬梯（南侧，面朝 05 相机）
    for i, sx in enumerate((-0.18, 0.18)):
        parts.append(add_box_v2c(f"tank_ladder_rail_{i}", (0.045, 0.72, 0.045),
                                 (1.20 + sx, 5.36, -3.92), "steel", coll,
                                 bevel=0.003))
    for i, ry in enumerate((5.10, 5.36, 5.62)):
        parts.append(add_box_v2c(f"tank_ladder_rung_{i}", (0.40, 0.04, 0.04),
                                 (1.20, ry, -3.92), "steel", coll,
                                 bevel=0.002))

    # ── 厨房排烟：风机箱 + 水平接管 + 立式排烟管 + 防雨风帽（中偏东，画面内）──
    parts.append(add_box_v2c("exhaust_fan", (0.80, 0.50, 0.65),
                             (3.20, 5.05, 0.90), "roofdark", coll,
                             bevel=0.008))
    parts.append(add_box_v2c("exhaust_elbow", (0.55, 0.30, 0.30),
                             (3.85, 5.15, 0.90), "roofdark", coll,
                             bevel=0.005))
    parts.append(add_box_v2c("exhaust_stack", (0.55, 1.25, 0.55),
                             (4.20, 5.425, 0.90), "roofdark", coll,
                             bevel=0.006))
    parts.append(add_box_v2c("exhaust_cap", (0.72, 0.08, 0.72),
                             (4.20, 6.06, 0.90), "steel", coll,
                             bevel=0.005))
    for i, sx in enumerate((-0.28, 0.28)):
        parts.append(add_box_v2c(f"exhaust_leg_{i}", (0.06, 0.28, 0.06),
                                 (3.20 + sx, 4.94, 0.65), "steel", coll,
                                 bevel=0.003))

    # ── 屋面检修口（中南）：混凝土 curb + 钢盖板 + 铰链 ──
    parts.append(add_box_v2c("hatch_curb", (0.95, 0.14, 0.95),
                             (0.60, 4.87, 3.50), "stone", coll, bevel=0.006))
    parts.append(add_box_v2c("hatch_lid", (0.86, 0.05, 0.86),
                             (0.60, 4.965, 3.50), "steel", coll, bevel=0.004))
    for i, sz in enumerate((-0.25, 0.25)):
        parts.append(add_box_v2c(f"hatch_hinge_{i}", (0.10, 0.04, 0.12),
                                 (0.25, 5.00, 3.50 + sz), "roofdark",
                                 coll, bevel=0.003))

    # ── 屋面雨水口 ×2（接既有背面雨水管标高位）──
    for i, (dx, dz) in enumerate(((-6.00, -3.80), (2.40, 4.20))):
        parts.append(L.add_cyl(f"roof_drain_{i}", 0.15, 0.10,
                               g2b((dx, 4.85, dz)), "steel", coll,
                               verts=10, bevel=0.002))
        parts.append(add_box_v2c(f"roof_drain_grate_{i}", (0.30, 0.025, 0.30),
                                 (dx, 4.912, dz), "roofdark", coll, bevel=0.0))

    # ── 女儿墙检修爬梯（北立面内侧；顶 5.56 < 6.16）──
    for i, sx in enumerate((-0.30, 0.30)):
        parts.append(add_box_v2c(f"parapet_ladder_rail_{i}", (0.05, 0.76, 0.05),
                                 (-1.00 + sx, 5.18, 4.55), "steel", coll,
                                 bevel=0.003))
    for i, ry in enumerate((5.00, 5.28)):
        parts.append(add_box_v2c(f"parapet_ladder_rung_{i}", (0.64, 0.045, 0.045),
                                 (-1.00, ry, 4.55), "steel", coll,
                                 bevel=0.002))

    # ── 屋面分格缝/防水压条（浅凸棱，读出分格）──
    for i, dz in enumerate((-3.40, -1.40, 0.60, 2.60)):
        parts.append(add_box_v2c(f"roof_seam_x_{i}", (13.20, 0.03, 0.07),
                                 (-0.14, 4.815, dz), "roofdark", coll,
                                 bevel=0.0))
    for i, dx in enumerate((-4.20, -1.40, 1.40, 4.20)):
        parts.append(add_box_v2c(f"roof_seam_z_{i}", (0.07, 0.03, 9.20),
                                 (dx, 4.815, -0.02), "roofdark", coll,
                                 bevel=0.0))


def v2c_west_facade(parts, coll):
    """西立面（x=-7 面，旧盒只允许外挑 0.08）：勒脚、分格缝、窗楣、
    招牌背衬（「食堂打饭」，V8b 起为单块贴墙背衬）、价目牌、雨水管+雨水斗、电箱+电缆槽。"""
    # 勒脚通长条（避开旧盒 z 边界）
    parts.append(add_box_v2c("plinth_band", (0.07, 0.22, 9.60),
                             (-7.03, 0.11, -0.02), "roofdark", coll,
                             bevel=0.004))
    # 竖向分格缝（贴在实墙带上）
    for i, dz in enumerate((-2.55, 1.00, 4.45)):
        parts.append(add_box_v2c(f"west_reveal_{i}", (0.035, 3.60, 0.07),
                                 (-7.0175, 1.95, dz), "paint", coll,
                                 bevel=0.0))
    # 早餐窗口窗楣（打饭窗口上方由招牌背板兼作门头）
    parts.append(add_box_v2c("breakfast_lintel", (0.06, 0.14, 1.50),
                             (-7.02, 2.00, 4.00), "roofdark", coll,
                             bevel=0.004))
    # V8b（2026-12-27）：旧「食堂打饭」背板 sign_board_outer/inner（外框板 + 退芯板，
    # 各 44 tris）已授权回收；字样由独立凹刻 mesh cant_shell_sign（前脸 x=-7.105）承担。
    # 旧两盒移除后字牌与西墙间留 8.5cm 空隙会读成悬空，故用单块贴墙背衬收口：
    # 背衬前脸 -7.087（伸入字牌背 2mm 避免共面闪面）、贴墙至 -7.000，
    # 其余轮廓同旧外框板（0.60 高 × 1.50 宽）， plaster 面。
    parts.append(add_box_v2c("sign_mount_back", (0.087, 0.60, 1.50),
                             (-7.0435, 2.15, -4.00), "plaster", coll,
                             bevel=0.003))
    # 中带实墙上的价目牌（木框 + 深绿芯板 + 3 条纸面横档）
    parts.append(add_box_v2c("menu_board_frame", (0.045, 0.95, 0.75),
                             (-7.028, 2.28, 1.00), "wood", coll, bevel=0.004))
    parts.append(add_box_v2c("menu_board_panel", (0.035, 0.82, 0.62),
                             (-7.035, 2.28, 1.00), "paint", coll,
                             bevel=0.002))
    for i, ry in enumerate((2.48, 2.28, 2.08)):
        parts.append(add_box_v2c(f"menu_board_strip_{i}", (0.02, 0.06, 0.52),
                                 (-7.045, ry, 1.00), "plaster", coll,
                                 bevel=0.0))
    # 雨水管 + 雨水斗 + 卡箍（北端实墙带）
    parts.append(L.add_cyl("west_downpipe", 0.05, 3.90,
                           g2b((-7.03, 1.95, 4.60)), "steel", coll,
                           verts=10, bevel=0.002))
    parts.append(add_box_v2c("west_hopper", (0.10, 0.28, 0.16),
                             (-7.03, 4.05, 4.60), "steel", coll,
                             bevel=0.004))
    for i, ry in enumerate((0.90, 2.10, 3.30)):
        parts.append(add_box_v2c(f"west_pipe_clip_{i}", (0.12, 0.05, 0.05),
                                 (-7.02, ry, 4.60), "steel", coll,
                                 bevel=0.002))
    # 电箱 + 箱门 + 电缆槽 + 穿墙短管
    parts.append(add_box_v2c("west_meter_box", (0.09, 0.42, 0.32),
                             (-7.035, 1.50, -1.00), "steel", coll,
                             bevel=0.004))
    parts.append(add_box_v2c("west_meter_door", (0.02, 0.36, 0.26),
                             (-7.070, 1.50, -1.00), "paint", coll,
                             bevel=0.002))
    parts.append(add_box_v2c("west_cable_tray", (0.05, 0.05, 1.30),
                             (-7.03, 1.85, -1.00), "steel", coll,
                             bevel=0.002))
    parts.append(L.add_cyl("west_conduit", 0.02, 0.35,
                           g2b((-7.03, 1.70, -1.55)), "steel", coll,
                           verts=10, bevel=0.001))


def add_box_bl(name, size, loc_bl, zone, coll, rot=(0.0, 0.0, 0.0), bevel=0.006,
                segments=1):
    """Blender 轴盒体（旋转角为 Blender 欧拉），用于 cant_counter 这类
    局部系与 Godot 轴向不同的套件，避免与 g2b 口径混用。"""
    o = L.add_box(name, size, (0.0, 0.0, 0.0), zone, coll, bevel=bevel,
                   segments=segments)
    o.rotation_euler = rot
    o.location = loc_bl
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o


def v2c_counter_canopy(parts, coll):
    """打饭窗口外挑雨棚（并入 cant_counter 旧盒：x[-0.68,0.02] y[0,1.84] z±0.79）。
    cant_counter 局部为 Blender 轴（x 外挑 / y 沿墙 / z 高）。"""
    parts.append(add_box_bl("svc_canopy_slab", (0.68, 1.20, 0.10),
                            (-0.34, 0.0, 1.75), "steel", coll, bevel=0.006))
    parts.append(add_box_bl("svc_canopy_fascia", (0.06, 1.20, 0.16),
                            (-0.65, 0.0, 1.68), "roofdark", coll, bevel=0.004))
    for i, by in enumerate((-0.50, 0.50)):
        parts.append(add_box_bl(f"svc_canopy_bracket_{i}", (0.30, 0.05, 0.05),
                                (-0.42, by, 1.58), "steel", coll, bevel=0.003))
    # 檐口下三角加劲肋（留在盒内，顶 ≤1.84）
    for i, by in enumerate((-0.50, 0.50)):
        parts.append(add_box_bl(f"svc_canopy_gusset_{i}", (0.30, 0.05, 0.10),
                                (-0.45, by, 1.64), "steel", coll, bevel=0.003))


# ════════════════════════════════════════════════════════════════════
# V8（2026-12-27）「食堂打饭」实体字牌：cant_shell 新增 sibling mesh
# --------------------------------------------------------------------
# 旧真实背板曾是 cant_shell_trim 的 sign_board_outer/inner（世界前脸 x=10.92），被
# AUD-808 以 trimTris==4632 精确锁死，无法加字形；V8 改为在批准盒内新起一块凹刻
# 字牌（不与 trim/wall 合并）。V8b（2026-12-27 后续）经授权回收旧两盒并改为贴墙
# 背衬（AUD-808 trimTris 锁 4632→4588）；下列字牌几何/位置不变：
#   批准 AABB  x[10.88,10.92] y[1.84,2.46] z[-49.76,-48.24]
#   板体局部     x[-7.105,-7.085]（世界 10.895..10.915），前脸 10.895
#   字面朝 -X（西 / 主干道），横排沿 godot +Z 阅读（与原 Label3D yaw -90 一致）
# 顶点色写线性化值（Godot 按线性解释 glTF COLOR_0）；凹刻槽壁/槽底浅墨、板面深棕。
# ════════════════════════════════════════════════════════════════════
V8_FONTS = [r"C:\Windows\Fonts\simhei.ttf",
            r"C:\Windows\Fonts\simkai.ttf",
            r"C:\Windows\Fonts\STZHONGS.TTF"]

V8_TEXT = "食堂打饭"
V8_FRONT_X = -7.105       # 前脸（-X 面）局部 x（世界 10.895）
V8_THICK = 0.020          # 板厚（朝 +X 方向）
V8_WIDTH_G = 1.40         # godot z 向总宽
V8_HEIGHT_G = 0.60        # godot y 向总高
V8_CENTER_Y = 2.15        # godot y 中心
V8_CENTER_Z = -4.00       # godot z 中心（世界 -49）
V8_GLYPH_SIZE = 0.20      # 字高（对齐原 Label3D 字高）
V8_SPACING = 0.24         # 字距（4 字总宽 0.92 < 板宽 1.40）
V8_DEPTH = 0.012          # 凹深（< 板厚 0.020，余料 8mm）
V8_RES_U = 4
V8_BASE_LIN = (0.0732, 0.0508, 0.0279)   # sRGB(0.30,0.25,0.18) 线性化（深棕）
V8_INK_LIN = (0.8705, 0.8290, 0.7154)    # sRGB(0.94,0.92,0.86) 线性化（浅墨）


def _v8_font_obj_x(ch, size, loc, font, extrude, name):
    """中文单字 FONT -> mesh（法线朝 -X，字面右向 -Y、上向 +Z；同 V5e 早餐窗口口径）。"""
    cu = bpy.data.curves.new(name, 'FONT')
    cu.body = ch
    cu.size = size
    cu.align_x = 'CENTER'
    cu.align_y = 'CENTER'
    cu.extrude = extrude
    cu.resolution_u = V8_RES_U
    cu.font = bpy.data.fonts.load(font, check_existing=True)
    ob = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = Euler((math.radians(90.0), 0.0, math.radians(-90.0)), 'XYZ')
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target='MESH')
    ob = bpy.context.active_object
    # FONT->mesh 棱线处有重复顶点，不焊接会让布尔差分产出碎片。
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def build_sign(coll):
    """新增独立字牌 mesh（挂在 cant_shell collection 下，与 trim/wall 同级）。"""
    board = L.add_box("cant_shell_sign", (V8_THICK, V8_WIDTH_G, V8_HEIGHT_G),
                      (V8_FRONT_X + V8_THICK / 2.0, -V8_CENTER_Z, V8_CENTER_Y),
                      "paint", coll, bevel=0.0, segments=1)
    font = next(f for f in V8_FONTS if os.path.exists(f))
    n = len(V8_TEXT)
    ext = 0.05 + V8_DEPTH / 2.0
    cx = V8_FRONT_X + V8_DEPTH / 2.0 - 0.05
    before = len(board.data.polygons)
    cutters = []
    for i, ch in enumerate(V8_TEXT):
        z = V8_CENTER_Z + (i - (n - 1) / 2.0) * V8_SPACING
        cutters.append(_v8_font_obj_x(ch, V8_GLYPH_SIZE, (cx, -z, V8_CENTER_Y),
                                      font, ext, f"v8_g{i}"))
    for g in cutters:
        m = board.modifiers.new("carve", 'BOOLEAN')
        m.object, m.operation, m.solver = g, 'DIFFERENCE', 'EXACT'
        bpy.ops.object.select_all(action='DESELECT')
        board.select_set(True)
        bpy.context.view_layer.objects.active = board
        bpy.ops.object.modifier_apply(modifier=m.name)
    for g in cutters:
        bpy.data.objects.remove(g, do_unlink=True)
    for p in board.data.polygons:
        p.use_smooth = False
    board.data.calc_loop_triangles()
    print(f"V8_CARVE {board.name} polys {before}->{len(board.data.polygons)} "
          f"tris {len(board.data.loop_triangles)}")

    # 顶点色墨：凹刻槽壁/槽底 = 浅墨，其余（含板面前脸）= 深棕。
    me = board.data
    half = V8_GLYPH_SIZE / 2.0 + 0.002
    ys = [-(V8_CENTER_Z + (i - (n - 1) / 2.0) * V8_SPACING) for i in range(n)]

    def flags_of(m):
        out = []
        for poly in m.polygons:
            c = poly.center
            ink = (V8_FRONT_X + 0.0015 < c.x < V8_FRONT_X + V8_DEPTH + 0.004
                   and abs(c.z - V8_CENTER_Y) <= half
                   and any(abs(c.y - yy) <= half for yy in ys))
            out.append(ink)
        return out

    flags = flags_of(me)
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    fset = [bool(f) for f in flags]
    edges = [e for e in bm.edges
             if len(e.link_faces) == 2
             and fset[e.link_faces[0].index] != fset[e.link_faces[1].index]]
    if edges:
        bmesh.ops.split_edges(bm, edges=edges)
    bm.to_mesh(me)
    bm.free()

    me = board.data
    ca = me.color_attributes.new(name="Col", type='FLOAT_COLOR', domain='CORNER')
    flags = flags_of(me)
    ink_faces = 0
    for poly, ink in zip(me.polygons, flags):
        if ink:
            ink_faces += 1
        col = V8_INK_LIN if ink else V8_BASE_LIN
        for li in poly.loop_indices:
            ca.data[li].color = (col[0], col[1], col[2], 1.0)
    try:
        me.color_attributes.active_color = ca
        me.color_attributes.render_color_index = 0
    except Exception:  # noqa: BLE001
        pass
    print(f"V8_VC {me.name} ink_faces={ink_faces} total={len(me.polygons)} "
          f"verts={len(me.vertices)} tris={len(me.loop_triangles)}")
    return board


def normalize_bottom(objs):
    """pivot 只做 z=0（xy 由作者定义，用于「贴墙面」这类非对称 pivot）。"""
    meshes = [o for o in objs if not o.name.startswith("COL_")]
    mn, mx = L.mesh_bbox(meshes)
    for o in meshes:
        for v in o.data.vertices:
            v.co.z -= mn.z
    return (0.0, 0.0, mn.z)


def main() -> int:
    args = parse_args()
    out = os.path.abspath(args.out)
    tex_dir = os.path.abspath(args.textures)
    os.makedirs(os.path.dirname(out), exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    build_kit_material(tex_dir)
    build_glass_material()

    specs = [
        # 外壳只压 z=0：墙面必须严格留在 x=±7 / y=±5，窗口洞与 C# 窗组逐值对齐；
        # 窗台板外挑 8cm 会让「按包围盒居中」把整面相移 4cm。
        ("cant_shell", build_shell, True),
        ("cant_counter", build_counter, True),
        ("cant_table", build_table, False),
        ("cant_bench", build_bench, False),
    ]
    for name, fn, bottom_only in specs:
        coll = L.new_collection(name)
        made = fn(coll)
        objs = made if isinstance(made, list) else [made]
        piv = normalize_bottom(objs) if bottom_only else L.normalize_item(objs)
        meshes = [o for o in objs if not o.name.startswith("COL_")]
        tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        mn, mx = L.mesh_bbox(meshes)
        span = mx - mn
        print(f"BUILD {name} meshes={len(meshes)} tris~{tris} "
              f"dims=({span.x:.3f},{span.z:.3f},{span.y:.3f}) "
              f"pivot_local=({piv[0]:.3f},{piv[1]:.3f},{piv[2]:.3f})")
        if name == "cant_shell":
            print(f"V2C_BBOX_BLENDER min=({mn.x:.4f},{mn.y:.4f},{mn.z:.4f}) "
                  f"max=({mx.x:.4f},{mx.y:.4f},{mx.z:.4f})")
            print(f"V2C_BBOX_GODOT min=({mn.x:.4f},{mn.z:.4f},{-mx.y:.4f}) "
                  f"max=({mx.x:.4f},{mx.z:.4f},{-mn.y:.4f})")

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"CANT saved {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())


