"""Blender -> glTF 资产导出器（PIPELINE v1 §6）。

无头用法：

    blender -b art/src/<kit>/<kit>.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/<kit> [--only name_a,name_b]

规则：
- 每个 collection 单独出一个 glb，文件名 = collection 名；
- 只导该 collection（含子 collection）里的对象；`COL_` 开头的立方体不进 glb；
- Apply Modifiers / +Y Up / Tangents 开 / 不含相机与灯 / 单 root；
- 同时写同名 `<name>.colliders.json`（PIPELINE §7：单位 m、局部坐标、底面中心为原点）。

坐标换算：Blender (x, y, z) -> glTF (x, z, -y)（+Y Up）；
碰撞盒 yaw 同步换算为绕 glTF Y 轴的角度。
"""
from __future__ import annotations

import argparse
import json
import math
import os
import re
import sys

import bpy
from mathutils import Matrix, Vector


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Export Blender collections to glTF assets.")
    ap.add_argument("--out", required=True, help="输出目录")
    ap.add_argument("--only", default="", help="逗号分隔的 collection 名；留空 = 整个文件全部 collection")
    ap.add_argument("--tex-max", type=int, default=0,
                    help="贴图边长上限（px）；0 = 保持原图。小件用 1024 降体积，导出后自动 reload 还原")
    ap.add_argument("--no-tex", action="store_true",
                    help="不把贴图烘进 glb：asset kit 运行期用共享图集材质覆盖时用，"
                         "避免每件 glb 各带一份同图集（S21 prop kit 显存坑）")
    ap.add_argument("--keep-single-name", action="store_true",
                    help="单 mesh collection 不改名：保留对象/网格原语义名（如单件语义 kit 的 Body_Mesh）；"
                         "默认仍按 PIPELINE §4 把单 mesh 根/网格名归一成文件 stem")
    ap.add_argument("--vertex-color-mode", default="AUTO",
                    choices=("AUTO", "MATERIAL", "ACTIVE", "NAME", "NONE"),
                    help="顶点色导出模式；AUTO（默认）= 目标含 playground_track_s63 时用 ACTIVE，"
                         "其余一律 MATERIAL（与既有资产逐值一致）。V3c 跑道/草皮走 ACTIVE："
                         "Blender 5.3 的 MATERIAL 模式对 Color Attribute 节点会写全白 COLOR_0，"
                         "所以操场重导出已固化为 ACTIVE，不用再手写该参数；仍可显式覆盖。")
    return ap.parse_args(argv)


def collect_objects(coll: bpy.types.Collection) -> list:
    """递归取 collection 及其子 collection 里的全部对象。"""
    objs = list(coll.objects)
    for child in coll.children:
        objs.extend(collect_objects(child))
    return objs


def top_level(objs: list) -> list:
    names = {o.name for o in objs}
    return [o for o in objs if o.parent is None or o.parent.name not in names]


def gltf_pos(p: Vector) -> Vector:
    return Vector((p.x, p.z, -p.y))


def gltf_quat(q):
    # M = RotX(+90°): Blender -> glTF 的坐标映射；旋转按相似变换搬运。
    qm = Matrix.Rotation(math.radians(90.0), 4, "X").to_quaternion()
    return qm @ q @ qm.inverted()


COLLIDER_SHORT_NAMES = ("body", "seat", "back", "shelf", "drawer", "leg")


def collider_name(obj_name: str) -> str:
    """PIPELINE §7：碰撞盒只留短名，去 COL_ 前缀、件名前缀与 Blender 重名后缀。"""
    name = obj_name[4:] if obj_name.startswith("COL_") else obj_name
    name = re.sub(r"\.\d+$", "", name)
    tokens = [t for t in name.split("_") if t]
    for token in reversed(tokens):
        if token in COLLIDER_SHORT_NAMES:
            return token
    return name


def write_colliders(coll: bpy.types.Collection, root_matrix_inv: Matrix, path: str) -> int:
    """把 collection 里 COL_ 开头立方体的世界变换换算到 root 局部坐标后写 JSON。"""
    boxes = []
    for obj in collect_objects(coll):
        if obj.type != "MESH" or not obj.name.startswith("COL_"):
            continue
        local = root_matrix_inv @ obj.matrix_world
        _pos, quat, _scale = local.decompose()
        # 盒心取网格包围盒中心：上一轮 Apply Transforms 会把 object.location 清零，
        # 若直接用 location 会得到 [0,0,0]（PIPELINE §7 示例要求 body 中心 [0,0.38,0]）。
        corners = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
        mn = Vector((min(c.x for c in corners), min(c.y for c in corners),
                     min(c.z for c in corners)))
        mx = Vector((max(c.x for c in corners), max(c.y for c in corners),
                     max(c.z for c in corners)))
        gp = gltf_pos(root_matrix_inv @ ((mn + mx) * 0.5))
        eul = gltf_quat(quat).to_euler("XYZ")
        dim = obj.dimensions  # 已含缩放的世界尺寸
        gs = Vector((dim.x, dim.z, dim.y))
        boxes.append(
            {
                "name": collider_name(obj.name),
                "center": [round(gp.x, 6), round(gp.y, 6), round(gp.z, 6)],
                "size": [round(gs.x, 6), round(gs.y, 6), round(gs.z, 6)],
                "rotY": round(math.degrees(eul.y), 6),
            }
        )
    data = {"units": "m", "boxes": boxes}
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(data, fh, ensure_ascii=False, indent=2)
    return len(boxes)


def select_only(root_obj) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    root_obj.select_set(True)
    bpy.context.view_layer.objects.active = root_obj


def _shrink_images(tex_max: int) -> list:
    """导出前把超过边长上限的贴图在内存里等比缩小，返回被改过的图用于还原。"""
    touched = []
    for img in bpy.data.images:
        w, h = img.size
        if w <= 0 or h <= 0 or max(w, h) <= tex_max:
            continue
        k = tex_max / float(max(w, h))
        img.scale(max(1, int(round(w * k))), max(1, int(round(h * k))))
        touched.append(img)
    return touched


def _restore_images(imgs: list) -> None:
    for img in imgs:
        try:
            img.reload()
        except Exception as exc:  # 还原失败不拦导出，只记一笔
            print(f"[warn] 贴图还原失败 {img.name}: {exc}")


def export_one(coll: bpy.types.Collection, out_dir: str, stem: str, tex_max: int = 0,
               no_tex: bool = False, keep_single_name: bool = False,
               vertex_color_mode: str = "MATERIAL") -> str:
    os.makedirs(out_dir, exist_ok=True)
    objs = collect_objects(coll)
    meshes = [o for o in objs if o.type == "MESH" and not o.name.startswith("COL_")]
    if not meshes:
        raise RuntimeError(f"collection '{coll.name}' 没有可导出的 mesh")

    tops = top_level(meshes)
    temp_root = None
    renamed = None
    renamed_mesh_data = None
    if len(tops) == 1 and tops[0].type == "MESH" and not tops[0].children and not keep_single_name:
        root = tops[0]
        renamed = root.name
        if root.name != stem:
            root.name = stem
    elif len(tops) == 1 and tops[0].type == "MESH" and not tops[0].children:
        root = tops[0]
    else:
        temp_root = bpy.data.objects.new(stem, None)
        bpy.context.scene.collection.objects.link(temp_root)
        for obj in tops:
            obj.parent = temp_root
        root = temp_root

    # PIPELINE §4：导出后 root mesh 名 = 文件名。单 mesh 件把 mesh 数据名一并改成 stem。
    if len(meshes) == 1 and not keep_single_name:
        renamed_mesh_data = meshes[0].data.name
        meshes[0].data.name = stem

    root_matrix_inv = root.matrix_world.inverted()
    n_col = write_colliders(coll, root_matrix_inv, os.path.join(out_dir, stem + ".colliders.json"))

    touched = _shrink_images(tex_max) if tex_max > 0 else []
    try:
        # 多 mesh collection（如门套 4 件）需要连同子 mesh 一起选中；
        # 只选 temp root 时 use_selection 只导出一个空节点（S06 门套 184 B 的坑）。
        bpy.ops.object.select_all(action="DESELECT")
        root.select_set(True)
        for obj in meshes:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = root
        kwargs = dict(
            filepath=os.path.join(out_dir, stem + ".glb"),
            export_format="GLB",
            use_selection=True,
            export_apply=True,
            export_yup=True,
            export_tangents=True,
            export_cameras=False,
            export_lights=False,
            export_vertex_color=vertex_color_mode,
        )
        if no_tex:
            # 'NONE' = 不写贴图（材质只留因子）；运行期由 GeometryKit atlas 材质覆盖。
            kwargs["export_image_format"] = "NONE"
        try:
            bpy.ops.export_scene.gltf(**kwargs)
        except TypeError as exc:
            # 版本差异兜底：去掉可能不存在的参数重试一次，仍失败则抛出。
            for key in ("export_tangents", "export_original_pbr", "export_morph",
                        "export_image_format"):
                kwargs.pop(key, None)
            bpy.ops.export_scene.gltf(**kwargs)
            print(f"[warn] glTF 导出参数回退（{exc}）")
    finally:
        _restore_images(touched)
        if temp_root is not None:
            for obj in tops:
                obj.parent = None
            bpy.data.objects.remove(temp_root)
        if renamed is not None:
            root.name = renamed
        if renamed_mesh_data is not None:
            meshes[0].data.name = renamed_mesh_data

    glb = os.path.join(out_dir, stem + ".glb")
    print(f"EXPORT {glb} mesh={len(meshes)} colliders={n_col}")
    return glb


def main() -> int:
    args = parse_args()
    only = {s.strip() for s in args.only.split(",") if s.strip()}

    targets: list[bpy.types.Collection] = []
    for coll in bpy.data.collections:
        if only and coll.name not in only:
            continue
        targets.append(coll)

    # 被父 collection 包含的子 collection 不重复导（--only 显式点名时除外）。
    def has_ancestor_in(collection: bpy.types.Collection, pool: set) -> bool:
        for other in bpy.data.collections:
            if other.name not in pool:
                continue
            stack = list(other.children)
            while stack:
                child = stack.pop()
                if child.name == collection.name:
                    return True
                stack.extend(child.children)
        return False

    pool = {c.name for c in targets}
    targets = [c for c in targets if not has_ancestor_in(c, pool - {c.name})]

    if not targets:
        print(f"[error] 没有匹配的 collection：only={sorted(only)}", file=sys.stderr)
        return 2

    exported = []
    # AUTO：操场跑道/草皮必须 ACTIVE（V3c）；其余资产保持历史 MATERIAL 行为。
    vertex_color_mode = args.vertex_color_mode
    if vertex_color_mode == "AUTO":
        vertex_color_mode = ("ACTIVE"
                             if any("playground_track_s63" in c.name for c in targets)
                             else "MATERIAL")
    for coll in targets:
        exported.append(export_one(coll, args.out, coll.name, args.tex_max, args.no_tex,
                                   args.keep_single_name, vertex_color_mode))
    print(f"DONE exported={len(exported)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
