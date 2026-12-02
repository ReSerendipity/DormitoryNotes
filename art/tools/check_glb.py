"""glTF（GLB）资产验收校验（PIPELINE §4/§6）。

用法：

    python art/tools/check_glb.py <model.glb> [--size 0.75,0.50,0.76] [--max-tris 1500] [--tol-mm 5] \
        [--pivot center|hinge-left|hinge-right] \
        [--require-mesh glass] [--require-alpha-material cls_glass] [--require-double-sided cls_glass]

校验项（任一失败退出码 1，逐条打印）：
- 单 root；无相机 / 灯（KHR_lights_punctual）；
- 三角面数 <= --max-tris；
- 材质槽数（单 mesh 的 primitives 数）<= 2；
- 包围盒尺寸对设计尺寸 ±--tol-mm；
- pivot 在底面中心（bbox 水平中心 x/z≈0、min y≈0）或铰链边；
- 正面朝 -Z：根节点无旋转/翻转（Blender -Y 前脸经 +Y Up 导出后即 Godot -Z）；
- 可选：必需 mesh、半透材质（alphaMode=BLEND 且 alpha<1）、双面材质。
"""
from __future__ import annotations

import argparse
import json
import math
import struct
import sys


def load_glb(path: str):
    with open(path, "rb") as fh:
        data = fh.read()
    if len(data) < 12 or struct.unpack("<I", data[:4])[0] != 0x46546C67:
        raise ValueError("不是 GLB（magic 不符）")
    offset = 12
    gltf = None
    bin_chunk = b""
    while offset + 8 <= len(data):
        clen, ctype = struct.unpack("<II", data[offset : offset + 8])
        offset += 8
        chunk = data[offset : offset + clen]
        offset += clen
        if ctype == 0x4E4F534A:
            gltf = json.loads(chunk.decode("utf-8"))
        elif ctype == 0x004E4942:
            bin_chunk = chunk
    if gltf is None:
        raise ValueError("GLB 缺 JSON chunk")
    return gltf, bin_chunk


# ── 4x4 矩阵（行主序 list[list[float]]）────────────────────────────────
def mat_identity():
    return [[1.0, 0.0, 0.0, 0.0], [0.0, 1.0, 0.0, 0.0],
            [0.0, 0.0, 1.0, 0.0], [0.0, 0.0, 0.0, 1.0]]


def mat_mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]


def mat_from_node(node: dict):
    if "matrix" in node:
        m = node["matrix"]  # column-major
        return [[m[0], m[4], m[8], m[12]],
                [m[1], m[5], m[9], m[13]],
                [m[2], m[6], m[10], m[14]],
                [m[3], m[7], m[11], m[15]]]
    t = node.get("translation", [0.0, 0.0, 0.0])
    q = node.get("rotation", [0.0, 0.0, 0.0, 1.0])
    s = node.get("scale", [1.0, 1.0, 1.0])
    x, y, z, w = q
    rot = [
        [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
        [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
        [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)],
    ]
    rs = [[rot[i][j] * s[i] for j in range(3)] for i in range(3)]
    return [[rs[0][0], rs[0][1], rs[0][2], t[0]],
            [rs[1][0], rs[1][1], rs[1][2], t[1]],
            [rs[2][0], rs[2][1], rs[2][2], t[2]],
            [0.0, 0.0, 0.0, 1.0]]


def transform_point(m, p):
    return (
        m[0][0] * p[0] + m[0][1] * p[1] + m[0][2] * p[2] + m[0][3],
        m[1][0] * p[0] + m[1][1] * p[1] + m[1][2] * p[2] + m[1][3],
        m[2][0] * p[0] + m[2][1] * p[1] + m[2][2] * p[2] + m[2][3],
    )


def quat_to_mat(q):
    x, y, z, w = q
    return [
        [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
        [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
        [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)],
    ]


def euler_yxz_from_quat(q):
    """返回 (yaw, pitch, roll)，单位度；用于检查根节点是否保持 -Z 前向。"""
    r = quat_to_mat(q)
    pitch = math.asin(max(-1.0, min(1.0, -r[2][1])))
    yaw = math.atan2(r[2][0], r[2][2])
    roll = math.atan2(r[0][1], r[1][1])
    return (math.degrees(yaw), math.degrees(pitch), math.degrees(roll))


class Checker:
    def __init__(self, path: str):
        self.path = path
        self.gltf, self.bin = load_glb(path)
        self.results = []

    def add(self, ok: bool, label: str, detail: str = ""):
        self.results.append((ok, label, detail))

    def run(self, size, max_tris, tol_mm, pivot="center", require_meshes=None,
            require_alpha_materials=None, require_double_sided=None) -> bool:
        g = self.gltf
        tol = tol_mm / 1000.0
        nodes = g.get("nodes", [])
        meshes = g.get("meshes", [])
        materials = g.get("materials", [])

        # 场景根
        scene_idx = g.get("scene", 0)
        roots = g.get("scenes", [{}])[scene_idx].get("nodes", []) if g.get("scenes") else []
        self.add(len(roots) == 1, "ROOT 单根", f"roots={len(roots)}")

        # 相机 / 灯
        cams = g.get("cameras", [])
        lights = g.get("extensions", {}).get("KHR_lights_punctual", {}).get("lights", [])
        self.add(len(cams) == 0, "CAMERA 无相机", f"cameras={len(cams)}")
        self.add(len(lights) == 0, "LIGHT 无灯光", f"lights={len(lights)}")

        # 必需 mesh / 材质断言（S03：窗玻璃 surface 名 glass、材质 cls_glass）
        if require_meshes:
            mesh_names = {m.get("name", "") for m in meshes}
            node_names = {n.get("name", "") for n in nodes}
            missing = [n for n in require_meshes
                       if n not in mesh_names and n not in node_names]
            self.add(not missing, "MESH 必需 mesh",
                     f"missing={missing}" if missing else f"{require_meshes}")

        if require_alpha_materials:
            bad = []
            for name in require_alpha_materials:
                mat = next((m for m in materials if m.get("name") == name), None)
                if mat is None:
                    bad.append((name, "missing"))
                    continue
                alpha_mode = mat.get("alphaMode", "OPAQUE")
                bcf = mat.get("pbrMetallicRoughness", {}).get("baseColorFactor",
                                                              [1.0, 1.0, 1.0, 1.0])
                alpha = bcf[3] if len(bcf) > 3 else 1.0
                if alpha_mode != "BLEND" or alpha >= 1.0:
                    bad.append((name, alpha_mode, alpha))
            self.add(not bad, "ALPHA 半透材质",
                     f"bad={bad}" if bad else f"{require_alpha_materials}")

        if require_double_sided:
            bad = []
            for name in require_double_sided:
                mat = next((m for m in materials if m.get("name") == name), None)
                if mat is None or not mat.get("doubleSided", False):
                    bad.append(name)
            self.add(not bad, "DOUBLE 双面材质",
                     f"bad={bad}" if bad else f"{require_double_sided}")

        # 遍历场景，累计全局矩阵与 bbox
        acc_min = [math.inf] * 3
        acc_max = [-math.inf] * 3
        tris = 0
        slots = 0

        def walk(idx, parent_mat):
            nonlocal tris, slots
            node = nodes[idx]
            m = mat_mul(parent_mat, mat_from_node(node))
            if "mesh" in node and node["mesh"] < len(meshes):
                mesh = meshes[node["mesh"]]
                prims = mesh.get("primitives", [])
                slots = max(slots, len(prims))
                for prim in prims:
                    attrs = prim.get("attributes", {})
                    if "POSITION" not in attrs:
                        continue
                    acc = g["accessors"][attrs["POSITION"]]
                    mn = acc.get("min")
                    mx = acc.get("max")
                    if mn and mx:
                        corners = [
                            transform_point(m, (x, y, z))
                            for x in (mn[0], mx[0])
                            for y in (mn[1], mx[1])
                            for z in (mn[2], mx[2])
                        ]
                        for c in corners:
                            for k in range(3):
                                acc_min[k] = min(acc_min[k], c[k])
                                acc_max[k] = max(acc_max[k], c[k])
                    if "indices" in prim:
                        tris += g["accessors"][prim["indices"]].get("count", 0) // 3
                    elif "POSITION" in attrs:
                        tris += acc.get("count", 0) // 3
            for child in node.get("children", []):
                walk(child, m)

        ident = mat_identity()
        for r in roots:
            walk(r, ident)

        self.add(tris <= max_tris, "TRIS 面数上限", f"{tris} <= {max_tris}")
        self.add(slots <= 2, "MATERIAL 材质槽 <= 2", f"slots={slots}")

        if acc_min[0] == math.inf:
            self.add(False, "BBOX 有顶点", "没有 POSITION 数据")
            return self.summary()

        ext = [acc_max[k] - acc_min[k] for k in range(3)]
        cx = (acc_min[0] + acc_max[0]) / 2.0
        cz = (acc_min[2] + acc_max[2]) / 2.0
        ymin = acc_min[1]
        if pivot == "hinge-left":
            self.add(
                abs(acc_min[0]) <= tol and abs(cz) <= tol and abs(ymin) <= tol,
                "PIVOT 铰链边（min X）",
                f"minx={acc_min[0]:.4f} cz={cz:.4f} ymin={ymin:.4f} tol={tol:.4f}",
            )
        elif pivot == "hinge-right":
            self.add(
                abs(acc_max[0]) <= tol and abs(cz) <= tol and abs(ymin) <= tol,
                "PIVOT 铰链边（max X）",
                f"maxx={acc_max[0]:.4f} cz={cz:.4f} ymin={ymin:.4f} tol={tol:.4f}",
            )
        else:
            self.add(
                abs(cx) <= tol and abs(cz) <= tol and abs(ymin) <= tol,
                "PIVOT 底面中心",
                f"cx={cx:.4f} cz={cz:.4f} ymin={ymin:.4f} tol={tol:.4f}",
            )

        if size is not None:
            dims = [abs(ext[k] - size[k]) <= tol for k in range(3)]
            self.add(all(dims), "SIZE 对设计尺寸 ±tol",
                     f"实测=({ext[0]:.4f},{ext[1]:.4f},{ext[2]:.4f}) "
                     f"设计=({size[0]:.3f},{size[1]:.3f},{size[2]:.3f})")

        # 朝向：根节点旋转必须保持 Blender 前向（-Y -> glTF +Z -> Godot -Z）
        bad = []
        for r in roots:
            q = nodes[r].get("rotation", [0.0, 0.0, 0.0, 1.0])
            yaw, pitch, roll = euler_yxz_from_quat(q)
            if max(abs(yaw), abs(pitch), abs(roll)) > 0.5:
                bad.append((r, yaw, pitch, roll))
        self.add(not bad, "ORIENT 正面朝 -Z", f"根旋转越界 node={bad}" if bad else "根无旋转")

        return self.summary()

    def summary(self) -> bool:
        print(f"CHECK {self.path}")
        ok_all = True
        for ok, label, detail in self.results:
            mark = "PASS" if ok else "FAIL"
            line = f"  {mark}  {label}"
            if detail:
                line += f"  [{detail}]"
            print(line)
            ok_all = ok_all and ok
        print(f"RESULT {'PASS' if ok_all else 'FAIL'}")
        return ok_all


def main() -> int:
    ap = argparse.ArgumentParser(description="Validate a GLB asset against PIPELINE v1.")
    ap.add_argument("glb")
    ap.add_argument("--size", default=None, help="设计尺寸 X,Y,Z（米）")
    ap.add_argument("--max-tris", type=int, default=1500)
    ap.add_argument("--tol-mm", type=float, default=5.0)
    ap.add_argument("--pivot", choices=("center", "hinge-left", "hinge-right"),
                    default="center", help="pivot 口径：底面中心 / 铰链边")
    ap.add_argument("--require-mesh", action="append", default=[],
                    help="必须存在的 mesh/node 名（可重复）")
    ap.add_argument("--require-alpha-material", action="append", default=[],
                    help="必须 alphaMode=BLEND 且 baseColor alpha<1 的材质名（可重复）")
    ap.add_argument("--require-double-sided", action="append", default=[],
                    help="必须 doubleSided=true 的材质名（可重复）")
    args = ap.parse_args()

    size = None
    if args.size:
        parts = [float(x) for x in args.size.split(",")]
        if len(parts) != 3:
            ap.error("--size 需要 3 个数")
        size = parts

    try:
        ok = Checker(args.glb).run(
            size, args.max_tris, args.tol_mm, args.pivot,
            args.require_mesh, args.require_alpha_material,
            args.require_double_sided,
        )
    except Exception as exc:  # noqa: BLE001 - 验收脚本任何异常都算 FAIL
        print(f"CHECK {args.glb}\n  FAIL  EXC  {exc}\nRESULT FAIL")
        return 1
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
