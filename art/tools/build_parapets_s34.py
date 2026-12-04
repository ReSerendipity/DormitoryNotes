"""S34：食堂/宿舍女儿墙与压顶（AUD-421/422/430）。

共 16 mesh：`Parapet_<Canteen|Dorm>_<F|B|L|R>` 与
`ParapetCap_<...>_<F|B|L|R>`。

**保留节点 location**：AUD-430 读 `ParapetCap_<tag>_F.Position.Y`
（不是 GlobalPosition）与屋顶薄板顶面比较，因此不能把中心烘焙进顶点。
导出 `--no-tex`，运行期统一覆盖回 `Parapet` 共享材质；零碰撞。
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S34 parapets/caps.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def add_box(name: str, size, center, mat, coll) -> None:
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    # 只应用 scale；location 留作 glTF 节点 translation（AUD-430）。
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)


def build_for(scene, mat, tag: str, cx: float, cz: float, size_x: float,
              size_z: float, top_y: float, door_half: float) -> None:
    coll = bpy.data.collections.get("facade_parapets")
    if coll is None:
        coll = bpy.data.collections.new("facade_parapets")
        scene.collection.children.link(coll)

    parapet_h, parapet_t = 0.7, 0.24
    cap_h, cap_over = 0.06, 0.07
    roof_w, roof_d = size_x + 1.6, size_z + 1.6
    x0, x1 = cx - size_x / 2, cx + size_x / 2
    z0, z1 = cz - size_z / 2, cz + size_z / 2
    rx0, rx1 = x0 - 0.8, x1 + 0.8
    rz0, rz1 = z0 - 0.8, z1 + 0.8
    base = top_y + 0.6
    py = base + parapet_h / 2
    pz_f, pz_b = rz1 - parapet_t / 2, rz0 + parapet_t / 2
    px_l, px_r = rx0 + parapet_t / 2, rx1 - parapet_t / 2

    add_box(f"Parapet_{tag}_F", (roof_w, parapet_h, parapet_t), (cx, py, pz_f), mat, coll)
    add_box(f"Parapet_{tag}_B", (roof_w, parapet_h, parapet_t), (cx, py, pz_b), mat, coll)
    add_box(f"Parapet_{tag}_L", (parapet_t, parapet_h, roof_d - 2 * parapet_t),
            (px_l, py, cz), mat, coll)
    add_box(f"Parapet_{tag}_R", (parapet_t, parapet_h, roof_d - 2 * parapet_t),
            (px_r, py, cz), mat, coll)

    cy = base + parapet_h + cap_h / 2
    add_box(f"ParapetCap_{tag}_F", (roof_w + 2 * cap_over, cap_h, parapet_t + 2 * cap_over),
            (cx, cy, pz_f), mat, coll)
    add_box(f"ParapetCap_{tag}_B", (roof_w + 2 * cap_over, cap_h, parapet_t + 2 * cap_over),
            (cx, cy, pz_b), mat, coll)
    add_box(f"ParapetCap_{tag}_L",
            (parapet_t + 2 * cap_over, cap_h, roof_d - 2 * parapet_t + 2 * cap_over),
            (px_l, cy, cz), mat, coll)
    add_box(f"ParapetCap_{tag}_R",
            (parapet_t + 2 * cap_over, cap_h, roof_d - 2 * parapet_t + 2 * cap_over),
            (px_r, cy, cz), mat, coll)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    mat = bpy.data.materials.new("Parapet")
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (
        0.60, 0.59, 0.56, 1.0)

    build_for(scene, mat, "Canteen", 18, -45, 14, 10, 4.2, 0)
    build_for(scene, mat, "Dorm", 16, -85, 20, 12, 12, 0.6)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S34_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
