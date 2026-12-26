"""S76 / V1d (2026-12-25) street furniture & daily-props kit.

Product: one collection `v1_street_kit_s76`, exported (--no-tex) to
assets/art/models/prop/v1_street_kit_s76.glb. Ten top-level meshes, authored
in Godot coordinate semantics (Godot (x, y, z) -> Blender (x, -z, y)), pivot
on the ground centre of each own bounding box, zero colliders, one material
slot per mesh (keeps runtime MultiMesh surface count = 1 per batch):

  Bike_A / Bike_B     1.7-1.9 m bike, two variants, ~120-200 tris each.
  BikeRack            1.8-2.4 m hoop rack, ~80-140 tris.
  BikeShelter         3.0-4.0 m wide x 2.1-2.4 m high x 2.0-2.4 m deep,
                      four posts + roof + back panel, ~150-280 tris.
  NoticeBoard_V1      2.2 m wide panel + two posts + small roof, ~80-140 tris.
  BannerFrame         two 3.5-4.5 m poles + crossbar + 3.0 x 0.6 m banner,
                      ~50-100 tris.
  Bollard             dia 0.18-0.24 m x 0.7-0.85 m, ~30-60 tris.
  TrashBin_V1         0.45 x 0.45 x 0.9 m, ~50-100 tris.
  UtilityBox          0.8-1.0 m wide x 0.4 m deep x 1.3-1.5 m high, ~40-90 tris.
  Crate_A             0.5-0.65 m cube, stackable, ~40-90 tris.

Runtime C# (src/World/V1Environment.cs BuildV1StreetLife) builds MultiMeshes
under Campus/V1_Street, replaces every surface material with GeometryKit
shared-cache instances, CastShadow=Off, CustomAabb covering the actual batch
instances. Trees / tree pits reuse v1_tree_kit_s75 meshes; shrubs reuse
v1_hedge_kit_s74 Shrub_A/B meshes.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_v1_street_kit_s76.py -- \
        --out art/src/prop/v1_street_kit_s76.blend
    blender.exe -b art/src/prop/v1_street_kit_s76.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/prop --only v1_street_kit_s76 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


# ---------------------------------------------------------------------------
# vector helpers (plain tuples, Godot space)
# ---------------------------------------------------------------------------

def v_add(a, b):
    return (a[0] + b[0], a[1] + b[1], a[2] + b[2])


def v_sub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def v_mul(a, s):
    return (a[0] * s, a[1] * s, a[2] * s)


def v_cross(a, b):
    return (a[1] * b[2] - a[2] * b[1],
            a[2] * b[0] - a[0] * b[2],
            a[0] * b[1] - a[1] * b[0])


def v_len(a):
    return math.sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2])


def v_norm(a):
    ln = max(v_len(a), 1e-9)
    return (a[0] / ln, a[1] / ln, a[2] / ln)


def _b(x, y, z):
    """Godot (x, y, z) -> Blender (x, -z, y)."""
    return (x, -z, y)


class Geo:
    """Godot-space mesh accumulator with per-face material index + UVs."""

    def __init__(self):
        self.verts: list[tuple[float, float, float]] = []
        self.uvs: list[tuple[float, float]] = []
        self.faces: list[tuple[list[int], int]] = []

    def _v(self, p, uv=(0.5, 0.5)) -> int:
        self.verts.append((float(p[0]), float(p[1]), float(p[2])))
        self.uvs.append((float(uv[0]), float(uv[1])))
        return len(self.verts) - 1

    def face(self, idx, mat=0):
        self.faces.append((list(idx), mat))

    def quad(self, a, b, c, d, mat=0, uvs=None):
        if uvs is None:
            uvs = ((0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0))
        ia = [self._v(a, uvs[0]), self._v(b, uvs[1]),
              self._v(c, uvs[2]), self._v(d, uvs[3])]
        self.face((ia[0], ia[1], ia[2]), mat)
        self.face((ia[0], ia[2], ia[3]), mat)

    def tri(self, a, b, c, mat=0, uvs=None):
        if uvs is None:
            uvs = ((0.0, 0.0), (1.0, 0.0), (0.0, 1.0))
        self.face((self._v(a, uvs[0]), self._v(b, uvs[1]), self._v(c, uvs[2])), mat)

    def cone(self, p1, p2, r1, r2, seg, mat=0, uv_scale=0.35, cap1=True, cap2=True):
        axis = v_norm(v_sub(p2, p1))
        tmp = (0.0, 1.0, 0.0) if abs(axis[1]) < 0.9 else (1.0, 0.0, 0.0)
        u = v_norm(v_cross(axis, tmp))
        v = v_cross(axis, u)
        rings = []
        for (p, r) in ((p1, r1), (p2, r2)):
            ring = []
            for k in range(seg):
                a = math.tau * k / seg
                off = v_add(v_mul(u, math.cos(a) * r), v_mul(v, math.sin(a) * r))
                pt = v_add(p, off)
                ring.append(self._v(pt, (0.5 + pt[0] * uv_scale,
                                         0.5 - pt[2] * uv_scale)))
            rings.append(ring)
        for k in range(seg):
            j = (k + 1) % seg
            self.face((rings[0][k], rings[0][j], rings[1][j], rings[1][k]), mat)
        if cap1:
            c = self._v(p1, (0.5 + p1[0] * uv_scale, 0.5 - p1[2] * uv_scale))
            for k in range(seg):
                j = (k + 1) % seg
                self.face((c, rings[0][j], rings[0][k]), mat)
        if cap2:
            c = self._v(p2, (0.5 + p2[0] * uv_scale, 0.5 - p2[2] * uv_scale))
            for k in range(seg):
                j = (k + 1) % seg
                self.face((c, rings[1][k], rings[1][j]), mat)

    def box(self, cx, cy, cz, sx, sy, sz, mat=0):
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        x0, x1 = cx - hx, cx + hx
        y0, y1 = cy - hy, cy + hy
        z0, z1 = cz - hz, cz + hz
        self.quad((x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1), mat)
        self.quad((x0, y0, z1), (x0, y1, z1), (x0, y1, z0), (x0, y0, z0), mat)
        self.quad((x0, y1, z0), (x0, y1, z1), (x1, y1, z1), (x1, y1, z0), mat)
        self.quad((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1), mat)
        self.quad((x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1), mat)
        self.quad((x1, y0, z0), (x0, y0, z0), (x0, y1, z0), (x1, y1, z0), mat)

    def normalize_pivot(self):
        """Shift so bbox centre x/z = 0 and min y = 0 (landing bottom centre)."""
        xs = [p[0] for p in self.verts]
        ys = [p[1] for p in self.verts]
        zs = [p[2] for p in self.verts]
        dx = -(min(xs) + max(xs)) * 0.5
        dy = -min(ys)
        dz = -(min(zs) + max(zs)) * 0.5
        self.verts = [(p[0] + dx, p[1] + dy, p[2] + dz) for p in self.verts]


# ---------------------------------------------------------------------------
# builders (all single material = mat 0)
# ---------------------------------------------------------------------------

def build_bike_a():
    g = Geo()
    # wheels (disc normal along z)
    for sx in (-0.58, 0.58):
        g.cone((sx, 0.34, -0.025), (sx, 0.34, 0.025), 0.34, 0.34, 8)
    # diamond frame
    tubes = [
        ((0.0, 0.34, 0.0), (-0.22, 0.92, 0.0)),   # seat tube
        ((0.42, 0.86, 0.0), (0.0, 0.34, 0.0)),    # down tube
        ((-0.22, 0.90, 0.0), (0.42, 0.86, 0.0)),  # top tube
        ((0.42, 0.86, 0.0), (0.52, 1.00, 0.0)),   # head tube
        ((0.0, 0.34, 0.0), (-0.58, 0.34, 0.0)),   # chain stay
        ((-0.22, 0.90, 0.0), (-0.58, 0.34, 0.0)), # seat stay
        ((0.42, 0.86, 0.0), (0.58, 0.34, 0.0)),   # fork
    ]
    for (p1, p2) in tubes:
        g.cone(p1, p2, 0.035, 0.035, 3)
    g.box(0.52, 1.02, 0.0, 0.05, 0.05, 0.44)   # handlebar
    g.box(-0.22, 0.96, 0.0, 0.24, 0.06, 0.13)  # saddle
    return g


def build_bike_b():
    g = Geo()
    for sx in (-0.56, 0.56):
        g.cone((sx, 0.33, -0.025), (sx, 0.33, 0.025), 0.33, 0.33, 8)
    tubes = [
        ((0.40, 0.72, 0.0), (0.0, 0.33, 0.0)),    # down tube (low step-through)
        ((0.0, 0.33, 0.0), (-0.26, 0.80, 0.0)),   # seat tube
        ((0.40, 0.72, 0.0), (0.46, 0.94, 0.0)),   # head tube
        ((0.0, 0.33, 0.0), (-0.56, 0.33, 0.0)),   # chain stay
        ((-0.26, 0.80, 0.0), (-0.56, 0.33, 0.0)), # seat stay
        ((0.40, 0.72, 0.0), (0.56, 0.33, 0.0)),   # fork
    ]
    for (p1, p2) in tubes:
        g.cone(p1, p2, 0.033, 0.033, 3)
    g.box(0.46, 0.96, 0.0, 0.05, 0.05, 0.42)
    g.box(-0.26, 0.84, 0.0, 0.24, 0.06, 0.13)
    g.box(-0.60, 0.62, 0.0, 0.20, 0.04, 0.30)   # rear rack
    return g


def build_bike_rack():
    g = Geo()
    g.box(0.0, 0.05, 0.0, 2.0, 0.08, 0.10)
    for hx in (-0.7, 0.0, 0.7):
        g.cone((hx - 0.16, 0.06, 0.0), (hx, 0.92, 0.0), 0.035, 0.035, 4)
        g.cone((hx + 0.16, 0.06, 0.0), (hx, 0.92, 0.0), 0.035, 0.035, 4)
    return g


def build_bike_shelter():
    g = Geo()
    for px in (-1.7, 1.7):
        for pz in (-1.0, 1.0):
            g.cone((px, 0.0, pz), (px, 2.2, pz), 0.05, 0.05, 5)
    g.box(0.0, 2.22, 0.0, 3.6, 0.08, 2.2)          # roof slab
    g.box(0.0, 1.35, -1.05, 3.6, 1.1, 0.04)        # back panel
    for rx in (-1.2, 0.0, 1.2):                    # roof ribs
        g.box(rx, 2.16, 0.0, 0.06, 0.06, 2.2)
    for px in (-1.7, 1.7):                         # knee braces
        g.box(px * 0.82, 2.0, -1.0, 0.36, 0.05, 0.05)
    return g


def build_notice_board():
    g = Geo()
    for px in (-1.0, 1.0):
        g.cone((px, 0.0, 0.0), (px, 2.3, 0.0), 0.06, 0.06, 5)
    g.box(0.0, 1.35, 0.0, 2.2, 1.4, 0.05)          # panel
    g.box(0.0, 2.15, 0.05, 2.4, 0.06, 0.5)         # small roof
    g.box(0.0, 2.02, 0.0, 2.2, 0.08, 0.07)         # top rail
    g.box(0.0, 0.68, 0.0, 2.2, 0.08, 0.07)         # bottom rail
    for px in (-1.06, 1.06):
        g.box(px, 1.35, 0.0, 0.08, 1.4, 0.07)
    return g


def build_banner_frame():
    g = Geo()
    for px in (-1.7, 1.7):
        g.cone((px, 0.0, 0.0), (px, 4.0, 0.0), 0.05, 0.045, 6)
        g.box(px, 0.04, 0.0, 0.22, 0.08, 0.22)     # base plate
    g.box(0.0, 3.95, 0.0, 3.5, 0.06, 0.06)         # crossbar
    g.box(0.0, 3.0, 0.0, 3.0, 0.6, 0.03)           # banner cloth
    return g


def build_bollard():
    g = Geo()
    g.cone((0.0, 0.0, 0.0), (0.0, 0.76, 0.0), 0.115, 0.095, 10)
    return g


def build_trash_bin():
    g = Geo()
    g.box(0.0, 0.42, 0.0, 0.45, 0.78, 0.45)        # body
    g.box(0.0, 0.80, 0.0, 0.50, 0.07, 0.50)        # rim
    g.box(0.0, 0.88, 0.0, 0.46, 0.09, 0.46)        # lid
    g.box(0.0, 0.45, 0.235, 0.30, 0.42, 0.03)      # front door
    g.box(0.0, 0.45, -0.235, 0.30, 0.42, 0.03)     # back board
    for sx in (-0.20, 0.20):                       # side handles
        g.box(sx, 0.72, 0.0, 0.04, 0.16, 0.20)
    return g


def build_utility_box():
    g = Geo()
    g.box(0.0, 0.76, 0.0, 0.90, 1.40, 0.40)        # cabinet
    g.box(0.0, 0.76, 0.205, 0.78, 1.20, 0.03)      # door
    g.box(0.0, 0.06, 0.0, 0.98, 0.12, 0.48)        # plinth
    for vy in (1.30, 1.22, 1.14):                 # vents
        g.box(0.0, vy, 0.22, 0.50, 0.03, 0.02)
    return g


def build_crate():
    g = Geo()
    g.box(0.0, 0.28, 0.0, 0.55, 0.55, 0.55)        # body
    g.box(0.0, 0.56, 0.0, 0.58, 0.05, 0.58)        # lid rim
    for sx in (-0.26, 0.26):
        for sz in (-0.26, 0.26):
            g.box(sx, 0.28, sz, 0.06, 0.55, 0.06)  # corner ribs
    return g


# ---------------------------------------------------------------------------
# scene assembly
# ---------------------------------------------------------------------------

def smooth_shade(me, angle_deg: float):
    bm = bmesh.new()
    bm.from_mesh(me)
    lim = math.radians(angle_deg)
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) == 2:
            e.smooth = e.calc_face_angle(0.0) < lim
        else:
            e.smooth = False
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()


def make_material(name: str, rgb, rough: float = 0.9, metallic: float = 0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


def geo_to_object(g: Geo, name: str, mat, coll, smooth_angle: float):
    g.normalize_pivot()
    me = bpy.data.meshes.new(name)
    me.from_pydata([_b(*v) for v in g.verts], [],
                   [tuple(idx) for (idx, _m) in g.faces])
    me.update()
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            uv.data[li].uv = g.uvs[vi]
    me.materials.append(mat)
    smooth_shade(me, smooth_angle)
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob


def report(ob, tag: str) -> int:
    ob.data.calc_loop_triangles()
    tris = len(ob.data.loop_triangles)
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.z for v in ob.data.vertices]   # Godot y
    zs = [-v.co.y for v in ob.data.vertices]  # Godot z
    print(f"{tag} {ob.name} tris={tris} mats={len(ob.data.materials)} "
          f"godot_aabb=({min(xs):.3f}..{max(xs):.3f}, "
          f"{min(ys):.3f}..{max(ys):.3f}, {min(zs):.3f}..{max(zs):.3f})")
    return tris


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("v1_street_kit_s76")
    scene.collection.children.link(coll)

    mats = {
        "bike_a": make_material("V1StreetBikeA", (0.16, 0.18, 0.22), 0.45, 0.55),
        "bike_b": make_material("V1StreetBikeB", (0.30, 0.16, 0.18), 0.45, 0.35),
        "rack": make_material("V1StreetRackMetal", (0.30, 0.32, 0.35), 0.42, 0.60),
        "shelter": make_material("V1StreetShelterMetal", (0.24, 0.30, 0.28), 0.50, 0.45),
        "board": make_material("V1StreetBoard", (0.24, 0.30, 0.26), 0.70, 0.10),
        "banner": make_material("V1StreetBanner", (0.52, 0.14, 0.12), 0.85, 0.00),
        "bollard": make_material("V1StreetBollard", (0.34, 0.36, 0.38), 0.55, 0.35),
        "bin": make_material("V1StreetBin", (0.18, 0.32, 0.22), 0.75, 0.10),
        "utility": make_material("V1StreetUtility", (0.44, 0.46, 0.42), 0.60, 0.25),
        "crate": make_material("V1StreetCrate", (0.40, 0.28, 0.16), 0.85, 0.00),
    }

    specs = (
        ("Bike_A", build_bike_a(), mats["bike_a"], 34.0),
        ("Bike_B", build_bike_b(), mats["bike_b"], 34.0),
        ("BikeRack", build_bike_rack(), mats["rack"], 34.0),
        ("BikeShelter", build_bike_shelter(), mats["shelter"], 34.0),
        ("NoticeBoard_V1", build_notice_board(), mats["board"], 34.0),
        ("BannerFrame", build_banner_frame(), mats["banner"], 34.0),
        ("Bollard", build_bollard(), mats["bollard"], 34.0),
        ("TrashBin_V1", build_trash_bin(), mats["bin"], 34.0),
        ("UtilityBox", build_utility_box(), mats["utility"], 34.0),
        ("Crate_A", build_crate(), mats["crate"], 34.0),
    )

    total = 0
    for (name, geo, mat, angle) in specs:
        ob = geo_to_object(geo, name, mat, coll, angle)
        total += report(ob, "S76_STREET")
    print(f"S76_STREET_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S76_STREET_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
