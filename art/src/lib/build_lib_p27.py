"""P2-7（2027-01-01）图书馆按冻结轮廓重导源（L 形 20.77×6.79 东西向，三层 9m 沿用）。

数值真源：reports/relayout-coordinates-freeze-2026-12-30.md v1.1 §3.1 Library /
§9 U2（可进入建筑外壳与室内按冻结轮廓重导/压缩）与 src/World/CampusLayout.cs P2-7 派生。

冻结包络（Godot 世界，pivot = 楼心地面 (−30.77,0,−9.41)）：
  AABB x[−41.155,−20.385] z[−12.805,−6.015]（中心±尺寸/2；= 20.77 × 6.79）
  主条 20.77 × 4.46：local x[−10.385,10.385] × z[−3.395,1.065]（z 北=−3.395、南=1.065）
  南门廊台阶 6.40 × 2.33：local x[3.985,10.385] × z[1.065,3.395]（东段，占满南缘）
  层高沿用旧馆：墙底 0.3、墙顶 9.3（3 层 9m）；2F 楼板 3.225..3.375、3F 6.225..6.375；
  屋面板 9.45..10.05、女儿墙顶 10.75、压顶顶 10.81；楼内地面 = 基座顶 0.6。

本脚本在 Blender 里直接按「Godot 馆心局部坐标（x 东 / y 上 / z 南）」建模：
  gbox(size_godot=(sx,sy,sz), center_godot=(x,y,z))  → Blender (x, −z, y)
  export_kit.py 的 glTF 映射 (x, z, −y) 再把它还原为 Godot 局部坐标，故各 GLB 的
  几何即 lib 节点局部坐标（C# 侧全部在 Vector3.Zero 实例化，节点/资产名沿用旧名）。

产物（7 个 collection，全部 export_kit.py --no-tex 导出，不内嵌贴图；运行期挂共享 LibAtlas）：
  lib_shell_slab    基座 + 2F/3F 楼板 + 屋面板 + 女儿墙 4/压顶 4 + 落水管 4
  lib_shell_north   北长墙 20.37×9.0（6 樘 2.2×2.4 高窗洞，窗心 x=−8.15…8.15 步距 3.26）
  lib_shell_south   南长墙 20.37×9.0（东段门洞 3.2×3.7 + 6 樘高窗洞）
  lib_shell_east    东山墙 4.46×9.0（实墙）
  lib_shell_west    西山墙 4.46×9.0（实墙）
  lib_shell_canopy  南门廊台阶（平台顶 0.6 深 0.635 + 踏步 0.40/0.20 + 前沿矮石条 0.05）+ 雨篷顶板 + 双圆柱
  lib_door          双开门（开门态 100°，无黑背板；门框三边/两扇/把手），洞 3.2×3.7

用法（Blender 5.3）：
    blender.exe -b --factory-startup -P art/src/lib/build_lib_p27.py -- \
        --out art/src/lib/lib_p27.blend --textures assets/art/textures/lib
    blender.exe -b art/src/lib/lib_p27.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/lib --only lib_shell_slab,lib_shell_north,lib_shell_south,\
lib_shell_east,lib_shell_west,lib_shell_canopy,lib_door --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy

TOOLS_DIR = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "tools"))
if TOOLS_DIR not in sys.path:
    sys.path.insert(0, TOOLS_DIR)

import build_lib as L  # noqa: E402

# ── 冻结派生（与 CampusLayout.cs P2-7 段逐值一致）────────────────────────
HX = 10.385                 # 半宽（20.77/2）
MZ0, MZ1 = -3.395, 1.065    # 主条 z（北/南）；MZ1 = MZ0 + 4.46
PZ0, PZ1 = MZ1, 3.395       # 南门廊台阶 z（= 6.79 − 4.46 = 2.33）
PX0, PX1 = 3.985, HX        # 南门廊台阶 x（东段 6.40）
T = 0.20                    # 墙厚
WALL_Y0, WALL_Y1 = 0.3, 9.3  # 墙底/墙顶（3 层 × 3.0）
WIN_Y0, WIN_Y1 = 4.2, 6.6   # 高窗洞下沿/上沿（窗心 5.4）
WIN_HALF = 1.1
WIN_XS = (-8.15, -4.89, -1.63, 1.63, 4.89, 8.15)   # 6 樘高窗心（步距 3.26）
DOOR_CX = (PX0 + PX1) * 0.5   # 7.185 正门中线（= 门廊中线）
DOOR_HALF = 1.6               # 门洞 3.2 宽
DOOR_Y1 = 4.0                 # 门洞上沿（0.3..4.0 → 3.7 高）
FLOOR_Y = 0.6


# ── Godot 局部坐标 → Blender 建模辅助 ───────────────────────────────────
def _bl(p):
    """Godot 局部 (x, y, z) → Blender (x, −z, y)。"""
    return (p[0], -p[2], p[1])


def gbox(name, size, center, zone, coll, bevel=None, segments=2, mat=None, yaw=0.0):
    """Godot 尺寸/中心建盒（yaw 绕竖直轴，度）。bevel=None → 用 build_lib 默认 BEVEL。"""
    bw = L.BEVEL if bevel is None else bevel
    s_bl = (size[0], size[2], size[1])
    obj = L.add_box(name, s_bl, (0.0, 0.0, 0.0), zone, coll, bevel=bw, segments=segments, mat=mat)
    if abs(yaw) > 1e-6:
        obj.rotation_euler = (0.0, 0.0, math.radians(yaw))
    obj.location = _bl(center)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=False)
    return obj


def gcyl(name, radius, height, center, zone, coll, verts=16, bevel=0.001, mat=None):
    return L.add_cyl(name, radius, height, _bl(center), zone, coll, verts=verts, bevel=bevel, mat=mat)


def _window_solids(a0, a1):
    cuts = []
    for wx in WIN_XS:
        cuts.extend((wx - WIN_HALF, wx + WIN_HALF))
    solids, cur = [], a0
    for c0, c1 in zip(cuts[0::2], cuts[1::2]):
        if c0 > cur:
            solids.append((cur, c0))
        cur = c1
    if a1 > cur:
        solids.append((cur, a1))
    return solids


def _wall_along_x(coll, name, zc, bands):
    """沿 X 的长墙：zc = 墙中心线 z（Godot 局部），bands = [(y0,y1,[(x0,x1),…]), …]。"""
    parts = []
    for bi, (y0, y1, segs) in enumerate(bands):
        for si, (x0, x1) in enumerate(segs):
            parts.append(gbox(f"{name}_b{bi}_{si}", (x1 - x0, y1 - y0, T),
                              ((x0 + x1) * 0.5, (y0 + y1) * 0.5, zc), "concrete", coll,
                              bevel=0.006, segments=1))
    return L.join_parts(parts, name)


def build_shell_north(coll):
    """北长墙（外皮 z=MZ0，中心 z=MZ0+T/2）：6 樘高窗洞。"""
    zc = MZ0 + T * 0.5
    bands = [
        (WALL_Y0, WIN_Y0, [(-(HX - T), HX - T)]),
        (WIN_Y0, WIN_Y1, _window_solids(-(HX - T), HX - T)),
        (WIN_Y1, WALL_Y1, [(-(HX - T), HX - T)]),
    ]
    return _wall_along_x(coll, coll.name, zc, bands)


def build_shell_south(coll):
    """南长墙（外皮 z=MZ1，中心 z=MZ1−T/2）：东段正门洞 3.2×3.7 + 6 樘高窗洞。"""
    zc = MZ1 - T * 0.5
    span = HX - T
    bands = [
        (WALL_Y0, DOOR_Y1, [(-span, DOOR_CX - DOOR_HALF), (DOOR_CX + DOOR_HALF, span)]),
        (DOOR_Y1, WIN_Y0, [(-span, span)]),
        (WIN_Y0, WIN_Y1, _window_solids(-span, span)),
        (WIN_Y1, WALL_Y1, [(-span, span)]),
    ]
    return _wall_along_x(coll, coll.name, zc, bands)


def build_shell_east(coll):
    """东山墙（外皮 x=+HX，厚 0.2，长 4.46 沿 z，无洞）。"""
    obj = gbox(coll.name, (T, WALL_Y1 - WALL_Y0, MZ1 - MZ0),
               (HX - T * 0.5, (WALL_Y0 + WALL_Y1) * 0.5, (MZ0 + MZ1) * 0.5),
               "concrete", coll, bevel=0.006, segments=1)
    return obj


def build_shell_west(coll):
    """西山墙（外皮 x=−HX，厚 0.2，长 4.46 沿 z，无洞）。"""
    obj = gbox(coll.name, (T, WALL_Y1 - WALL_Y0, MZ1 - MZ0),
               (-HX + T * 0.5, (WALL_Y0 + WALL_Y1) * 0.5, (MZ0 + MZ1) * 0.5),
               "concrete", coll, bevel=0.006, segments=1)
    return obj


def build_shell_slab(coll):
    """基座 + 2F/3F 楼板 + 屋面板 + 女儿墙 4 + 压顶 4 + 落水管 4（全部收在冻结 L 内）。"""
    zc = (MZ0 + MZ1) * 0.5          # −1.165 主条中心
    depth = MZ1 - MZ0               # 4.46
    parts = [
        gbox("sh_plinth", (2 * HX, FLOOR_Y, depth), (0.0, FLOOR_Y * 0.5, zc), "concrete", coll,
             bevel=0.008),
        gbox("sh_floor_1", (2 * HX - 2 * T, 0.15, depth - 2 * T), (0.0, 3.3, zc), "concrete",
             coll, bevel=0.004, segments=1),
        gbox("sh_floor_2", (2 * HX - 2 * T, 0.15, depth - 2 * T), (0.0, 6.3, zc), "concrete",
             coll, bevel=0.004, segments=1),
        gbox("sh_roof", (2 * HX, 0.6, depth), (0.0, 9.75, zc), "roofdark", coll, bevel=0.008),
    ]
    # 女儿墙 4（高 0.7，厚 0.24，贴屋面边内侧）
    for nm, sx, sz, cx, cz in (
        ("sh_parapet_s", 2 * HX - 0.48, 0.24, 0.0, MZ1 - 0.12),
        ("sh_parapet_n", 2 * HX - 0.48, 0.24, 0.0, MZ0 + 0.12),
        ("sh_parapet_w", 0.24, depth - 0.48, -HX + 0.12, zc),
        ("sh_parapet_e", 0.24, depth - 0.48, HX - 0.12, zc),
    ):
        parts.append(gbox(nm, (sx, 0.7, sz), (cx, 10.4, cz), "concrete", coll, bevel=0.006, segments=1))
    # 压顶 4（高 0.06，宽 0.38，外缘齐冻结包络）
    for nm, sx, sz, cx, cz in (
        ("sh_cap_s", 2 * HX, 0.38, 0.0, MZ1 - 0.19),
        ("sh_cap_n", 2 * HX, 0.38, 0.0, MZ0 + 0.19),
        ("sh_cap_w", 0.38, depth, -HX + 0.19, zc),
        ("sh_cap_e", 0.38, depth, HX - 0.19, zc),
    ):
        parts.append(gbox(nm, (sx, 0.06, sz), (cx, 10.78, cz), "concrete", coll, bevel=0.004, segments=1))
    # 落水管 4（Ø0.08 高 10.05，贴四角外皮内 0.02）
    for i, (px, pz) in enumerate(((HX - 0.06, MZ1 - 0.06), (-HX + 0.06, MZ1 - 0.06),
                                  (HX - 0.06, MZ0 + 0.06), (-HX + 0.06, MZ0 + 0.06))):
        parts.append(gcyl(f"sh_pipe_{i}", 0.04, 10.05, (px, 5.025, pz), "roofdark", coll,
                          verts=12, bevel=0.001))
    return L.join_parts(parts, coll.name)


def build_shell_canopy(coll):
    """南门廊台阶（4 级 ×0.15 阶高，平台顶 0.6）+ 雨篷顶板 6.40×2.33×0.35 + 双圆柱。"""
    xc = DOOR_CX                    # 7.185 门廊中线
    w = PX1 - PX0                   # 6.40
    parts = [
        # 平台顶 0.60（z 1.065..1.700）+ 两级踏步 0.40 / 0.20（各深 0.565）+ 前沿矮石条 0.05（z 2.830..3.395）；
        # 台阶鼻线 (3.395,0)→(1.700,0.6) 与 C# 台阶坡道碰撞弦线一致（19.50°）。
        gbox("sh_porch_landing", (w, 0.60, 0.635), (xc, 0.30, (PZ0 + 1.700) * 0.5),
             "concrete", coll, bevel=0.006, segments=1),
        gbox("sh_porch_step2", (w, 0.40, 0.565), (xc, 0.20, (1.700 + 2.265) * 0.5),
             "concrete", coll, bevel=0.006, segments=1),
        gbox("sh_porch_step1", (w, 0.20, 0.565), (xc, 0.10, (2.265 + 2.830) * 0.5),
             "concrete", coll, bevel=0.006, segments=1),
        gbox("sh_porch_apron", (w, 0.05, 0.565), (xc, 0.025, (2.830 + PZ1) * 0.5),
             "concrete", coll, bevel=0.006, segments=1),
        # 雨篷顶板 y 4.50..4.85（贴南墙外皮 z=PZ0 向南挑到门廊南缘）
        gbox("sh_porch_roof", (w, 0.35, PZ1 - PZ0), (xc, 4.675, (PZ0 + PZ1) * 0.5),
             "roofdark", coll, bevel=0.006, segments=1),
    ]
    for s, px in (("l", PX0 + 0.355), ("r", PX1 - 0.35)):
        parts.append(gcyl(f"sh_pillar_{s}", 0.25, 4.50, (px, 2.25, PZ1 - 0.35),
                          "concrete", coll, verts=16, bevel=0.002))
    return L.join_parts(parts, coll.name)


def build_door(coll):
    """双开门（开门态）：门框三边 + 两扇外开 100° 门扇（各 1.36×0.08×3.50）+ 把手 + 嵌板。

    无黑背板（黑背板会封死门洞，馆不可进）。门框中心面 z=1.02（外墙皮 MZ1=1.065 内 0.045，
    外挑 0.085），铰链轴 z=1.15；门洞 3.2×3.7（x 5.585..8.785，y 0.3..4.0）。
    """
    fz = MZ1 - 0.045          # 1.020 门框中心面
    hz = MZ1 + 0.085          # 1.150 铰链轴（门框外皮）
    cx = DOOR_CX              # 7.185
    parts = [
        gbox("door_jamb_l", (0.24, 3.72, 0.26), (cx - 1.70, 0.3 + 1.86, fz), "wood", coll,
             bevel=0.006),
        gbox("door_jamb_r", (0.24, 3.72, 0.26), (cx + 1.70, 0.3 + 1.86, fz), "wood", coll,
             bevel=0.006),
        gbox("door_header", (3.64, 0.24, 0.26), (cx, 3.78 + 0.12 + 0.3 - 0.3, fz), "wood", coll,
             bevel=0.006),  # y 3.90±0.12 → 3.78..4.02（+0 底 = 门框顶 4.02）
    ]
    # 门扇：局部（未旋转）盒 1.36×3.50×0.08，绕铰链（z=hz）外开 100°
    # 左扇铰链 x=cx−1.58（yaw −100°），右扇铰链 x=cx+1.58（yaw +100°）
    leaf_specs = (
        ("l", cx - 1.58, -100.0, +1.0),
        ("r", cx + 1.58, 100.0, -1.0),
    )
    y_c = 0.3 + 1.75          # 2.05 门扇中心高（0.30..3.80）
    for tag, hx, yaw, sgn in leaf_specs:
        th = math.radians(yaw)
        # 闭合状态门扇沿 ±x 自铰链伸 1.36；旋转 yaw 后中心/把手按刚体变换
        def tf(lx: float, lz: float) -> tuple[float, float]:
            return (hx + lx * math.cos(th) + lz * math.sin(th),
                    hz - lx * math.sin(th) + lz * math.cos(th))

        px, pz = tf(sgn * 0.68, 0.0)
        parts.append(gbox(f"door_leaf_{tag}", (1.36, 3.50, 0.08), (px, y_c, pz), "wood", coll,
                          bevel=0.006, mat=None, yaw=yaw))
        # 门扇双嵌板（外侧面一点凸台，随扇同 yaw；板心沿扇长居中，高 1.05/2.55）
        for pi, py in enumerate((0.3 + 1.05, 0.3 + 2.55)):
            bx, bz = tf(sgn * 0.68, 0.047)
            parts.append(gbox(f"door_panel_{tag}_{pi}", (0.92, 0.80, 0.012),
                              (bx, py, bz), "wood", coll, bevel=0.001, segments=1, yaw=yaw))
        # 把手（竖条 0.05×0.28×0.05）：靠自由边 1.16、外侧 +0.075
        hhx, hhz = tf(sgn * 1.16, 0.075)
        parts.append(gbox(f"door_handle_{tag}", (0.05, 0.28, 0.05), (hhx, 1.30 + 0.3 + 0.40, hhz),
                          "steel", coll, bevel=0.003, segments=1, yaw=yaw))
    return L.join_parts(parts, coll.name)


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build P2-7 library L-shaped shell kit.")
    ap.add_argument("--out", required=True)
    ap.add_argument("--textures", required=True)
    return ap.parse_args(argv)


def main() -> int:
    args = parse_args()
    out = os.path.abspath(args.out)
    tex_dir = os.path.abspath(args.textures)
    os.makedirs(os.path.dirname(out), exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    L.build_kit_material(tex_dir)
    L.build_glass_material()
    L.build_lamp_materials(bpy.data.images["lib_trim.png"])

    specs = [
        ("lib_shell_slab", build_shell_slab),
        ("lib_shell_north", build_shell_north),
        ("lib_shell_south", build_shell_south),
        ("lib_shell_east", build_shell_east),
        ("lib_shell_west", build_shell_west),
        ("lib_shell_canopy", build_shell_canopy),
        ("lib_door", build_door),
    ]
    for name, fn in specs:
        coll = L.new_collection(name)
        obj = fn(coll)
        objs = obj if isinstance(obj, list) else [obj]
        meshes = [o for o in objs if not o.name.startswith("COL_")]
        tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        mn, mx = L.mesh_bbox(meshes)
        # 打印 Blender 包围盒（x=Godot x，y=−Godot z，z=Godot y）
        print(f"BUILD {name} meshes={len(meshes)} tris~{tris} "
              f"bl_x[{mn.x:.3f},{mx.x:.3f}] godot_y[{mn.z:.3f},{mx.z:.3f}] "
              f"godot_z[{-mx.y:.3f},{-mn.y:.3f}]")

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"LIB_P27 saved {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
