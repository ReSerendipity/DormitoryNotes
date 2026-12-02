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

import bpy  # noqa: E402
import build_lib as L  # noqa: E402  几何工具（add_box/add_cyl/join_parts…）复用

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

    obj = L.join_parts(walls, "cant_shell_wall")
    trim = L.join_parts(parts, "cant_shell_trim")
    return [obj, trim]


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

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"CANT saved {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())


