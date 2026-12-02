"""S13 门卫 / 校门 kit：生成 art/src/gate/gate.blend（只出资产，不接场景）。

用法（无头）：

    blender -b --factory-startup -P art/tools/build_gate.py -- \
        --out art/src/gate/gate.blend --textures assets/art/textures/gate

三件（坐标：Blender +Y = Godot -Z，Metric / Scale 1.0）：

- `gate_house`  门卫室 4.0 × 3.0 × 2.9（墙厚 0.2、北墙门洞 0.9×2.0 + 窗洞 1.4×0.9、
                屋面板 4.4×3.4 + 挑檐 4.7×3.7、外敞门扇、窗玻璃与窗框、门斗、台阶、
                室内岗台 + 椅子）。局部系与 C# `GuardRoom` 节点一致（x ∈ [-2,2]、
                Godot z ∈ [-1.5,1.5]，北墙在 Godot z=-1.5），供 AUD-433/434 按网格面判洞。
- `gate_apron`  门外地坪 28 × 18 × 0.10（含 2 条盲道、3 道排水沟盖、四周缘石）。
- `gate_lamp`   门柱灯 0.44 × 0.44 × 0.28（灯座/发光面/灯帽）。

尺寸口径来自 `src/CampusSpike.cs`：`BuildGatehouse`（4.0×2.6×3.0、门 0.9×2.0、
窗 1.4×0.9、挑檐 4.7×0.1×3.7）、`BuildGateApron`（28×0.10×18 @ y-0.05, z60）、
`BuildGateLamps`（0.36 发光面 + 0.44 灯帽 @ y4.62）。

校门主模型 `gate_campus.glb`（GateStone/GateIron/GateGlyphs）已含柱身、柱帽、线脚，
本批**不重复建门柱**：再挂一件会在原地叠模。
"""
from __future__ import annotations

import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
import build_lib as L  # noqa: E402
from build_cant import grid_slab, subtract_spans, wall_with_holes, normalize_bottom  # noqa: E402

# ── atlas 分区（与 gen_site_textures.py 的 gate 六区一致）────────────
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
GLOW_MAT = None


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--textures", required=True)
    return ap.parse_args(argv)


def build_kit_material(tex_dir):
    trim = L.load_image(os.path.join(tex_dir, "gate_trim.png"))
    orm = L.load_image(os.path.join(tex_dir, "gate_orm.png"), non_color=True)
    normal = L.load_image(os.path.join(tex_dir, "gate_normal.png"), non_color=True)
    mat = bpy.data.materials.new("gate_kit")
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
    mat = bpy.data.materials.new("gate_glass")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (0.80, 0.88, 0.92, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.05
    bsdf.inputs["Alpha"].default_value = 0.18
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    mat.use_backface_culling = False
    mat.show_transparent_back = True
    try:
        mat.surface_render_method = "BLENDED"
    except Exception:  # noqa: BLE001
        pass
    GLASS_MAT = mat
    return mat


def build_glow_material():
    global GLOW_MAT
    mat = bpy.data.materials.new("gate_lamp_glow")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (1.0, 0.93, 0.75, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.35
    bsdf.inputs["Emission Color"].default_value = (1.0, 0.86, 0.62, 1.0)
    bsdf.inputs["Emission Strength"].default_value = 2.2
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    GLOW_MAT = mat
    return mat


def build_house(coll):
    """门卫室：局部系照 C# GuardRoom（x ∈ [-2,2]、y=-Godot z ∈ [-1.5,1.5]）。"""
    W, D, H, t = 4.0, 3.0, 2.60, 0.20
    hx, hy = W / 2.0, D / 2.0          # 2.0 / 1.5
    door = (0.55, 1.45, 0.0, 2.00)     # 北墙门洞（x, z）
    win = (-1.60, -0.20, 1.25, 2.15)   # 北墙窗洞

    parts = []
    parts += wall_with_holes("w_n", "y", hy - t / 2.0, t, -hx, hx, 0.0, H,
                             [(door[0], door[1], door[2], door[3]),
                              (win[0], win[1], win[2], win[3])], coll, zone="stone")
    parts += wall_with_holes("w_s", "y", -hy + t / 2.0, t, -hx, hx, 0.0, H, [], coll,
                             zone="stone")
    parts += wall_with_holes("w_e", "x", hx - t / 2.0, t, -hy + t, hy - t, 0.0, H, [],
                             coll, zone="stone")
    parts += wall_with_holes("w_w", "x", -hx + t / 2.0, t, -hy + t, hy - t, 0.0, H, [],
                             coll, zone="stone")

    parts.append(L.add_box("floor", (W - 2 * t, D - 2 * t, 0.05), (0.0, 0.0, 0.025),
                           "plaster", coll, bevel=0.0, segments=1))
    parts.append(L.add_box("roof", (4.4, 3.4, 0.20), (0.0, 0.0, 2.70), "roofdark", coll,
                           bevel=0.01))
    parts.append(L.add_box("eave", (4.7, 3.7, 0.10), (0.0, 0.0, 2.85), "roofdark", coll,
                           bevel=0.008))
    parts.append(L.add_box("eave_band", (4.72, 3.72, 0.04), (0.0, 0.0, 2.78), "stone",
                           coll, bevel=0.004))

    # 外敞门扇（90° 挂在西侧门柱外，与 C# 原位 (0.51, 1.0, -1.95) 对齐）
    parts.append(L.add_box("door_leaf", (0.08, 0.90, 2.00), (0.50, 1.95, 1.00), "roofdark",
                           coll, bevel=0.006))
    parts.append(L.add_box("door_handle", (0.03, 0.06, 0.22), (0.455, 2.36, 1.05), "steel",
                           coll, bevel=0.002))
    # 窗：玻璃 + 四边框（洞口 1.4×0.9 在 x -1.6..-0.2 / z 1.25..2.15）
    parts.append(L.add_box("win_glass", (1.36, 0.02, 0.86), (-0.90, 1.40, 1.70), None,
                           coll, bevel=0.0, segments=1, mat=GLASS_MAT))
    for tag, size, loc in (
            ("win_top", (1.50, 0.10, 0.08), (-0.90, 1.45, 2.19)),
            ("win_bot", (1.50, 0.14, 0.08), (-0.90, 1.45, 1.21)),
            ("win_l", (0.08, 0.10, 0.98), (-1.64, 1.45, 1.70)),
            ("win_r", (0.08, 0.10, 0.98), (-0.16, 1.45, 1.70))):
        parts.append(L.add_box(tag, size, loc, "roofdark", coll, bevel=0.004))
    # 门斗 / 台阶 / 门头挑檐
    parts.append(L.add_box("porch", (1.30, 0.70, 0.08), (1.00, 1.75, 2.15), "roofdark",
                           coll, bevel=0.006))
    parts.append(L.add_box("porch_brace_l", (0.06, 0.60, 0.30), (0.42, 1.66, 1.98),
                           "steel", coll, bevel=0.003))
    parts.append(L.add_box("porch_brace_r", (0.06, 0.60, 0.30), (1.58, 1.66, 1.98),
                           "steel", coll, bevel=0.003))
    parts.append(L.add_box("step", (1.20, 0.60, 0.12), (1.00, 1.95, 0.06), "stone", coll,
                           bevel=0.005))

    # 室内岗台 + 椅子（看不见也要有：门开着能读进去）
    parts.append(L.add_box("desk_top", (1.20, 0.60, 0.05), (-0.85, -0.55, 0.74), "steel",
                           coll, bevel=0.005))
    parts.append(L.add_box("desk_side_l", (0.05, 0.55, 0.72), (-1.42, -0.55, 0.36),
                           "steel", coll, bevel=0.003))
    parts.append(L.add_box("desk_side_r", (0.05, 0.55, 0.72), (-0.28, -0.55, 0.36),
                           "steel", coll, bevel=0.003))
    parts.append(L.add_box("stool", (0.36, 0.36, 0.05), (-0.85, -1.05, 0.45), "steel",
                           coll, bevel=0.004))
    parts.append(L.add_box("stool_leg", (0.08, 0.08, 0.45), (-0.85, -1.05, 0.225),
                           "steel", coll, bevel=0.002))

    return L.join_parts(parts, coll.name)


def build_apron(coll):
    """门外地坪 28 × 18 × 0.10：pivot 底面中心（z 0..0.10）。"""
    parts = grid_slab("slab", 28.0, 18.0, 0.10, (0.0, 0.0, 0.05), "asphalt", coll,
                      tile=2.0, bevel=0.0)
    for i, sx in enumerate((-0.95, 0.95)):
        parts.append(L.add_box(f"tactile_{i}", (0.60, 17.6, 0.012), (sx, 0.0, 0.106),
                               "tactile", coll, bevel=0.0, segments=1))
    for i, sy in enumerate((-5.0, 0.0, 5.0)):
        parts.append(L.add_box(f"drain_{i}", (7.0, 0.40, 0.03), (0.0, sy, 0.104),
                               "steel", coll, bevel=0.002))
    for i, (sx, sz, sx2, sz2) in enumerate((
            (0.0, 8.9, 27.6, 0.20), (0.0, -8.9, 27.6, 0.20))):
        parts.append(L.add_box(f"curb_z_{i}", (sx2, sz2, 0.14), (sx, sz, 0.07), "stone",
                               coll, bevel=0.004))
    for i, (sx, sz, sx2, sz2) in enumerate((
            (13.9, 0.0, 0.20, 17.6), (-13.9, 0.0, 0.20, 17.6))):
        parts.append(L.add_box(f"curb_x_{i}", (sx2, sz2, 0.14), (sx, sz, 0.07), "stone",
                               coll, bevel=0.004))
    return L.join_parts(parts, coll.name)


def build_lamp(coll):
    """门柱灯：pivot 在灯座底面（C# holder @ y4.62）。"""
    parts = [
        L.add_box("base", (0.16, 0.16, 0.10), (0.0, 0.0, 0.05), "roofdark", coll, bevel=0.004),
        L.add_box("glow", (0.36, 0.36, 0.12), (0.0, 0.0, 0.16), None, coll, bevel=0.004,
                  segments=1, mat=GLOW_MAT),
        L.add_box("cap", (0.44, 0.44, 0.05), (0.0, 0.0, 0.245), "roofdark", coll, bevel=0.003),
        L.add_box("finial", (0.06, 0.06, 0.06), (0.0, 0.0, 0.30), "steel", coll,
                  bevel=0.002),
    ]
    return L.join_parts(parts, coll.name)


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
    build_glow_material()

    for name, fn in (("gate_house", build_house), ("gate_apron", build_apron),
                     ("gate_lamp", build_lamp)):
        coll = L.new_collection(name)
        made = fn(coll)
        objs = made if isinstance(made, list) else [made]
        piv = normalize_bottom(objs)
        meshes = [o for o in objs if not o.name.startswith("COL_")]
        tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        mn, mx = L.mesh_bbox(meshes)
        span = mx - mn
        print(f"BUILD {name} meshes={len(meshes)} tris~{tris} "
              f"dims=({span.x:.3f},{span.z:.3f},{span.y:.3f}) "
              f"pivot_local=({piv[0]:.3f},{piv[1]:.3f},{piv[2]:.3f})")

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"GATE saved {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())





