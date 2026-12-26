"""S77 / V1e (2026-12-25) lake-shore ground-cover kit.

Product: one collection `v1_shore_kit_s77`, exported (--no-tex) to
assets/art/models/veg/v1_shore_kit_s77.glb. Three top-level meshes, authored in
Godot coordinate semantics (Godot (x, y, z) -> Blender (x, -z, y)), pivot on
the landing bottom-centre of each own bounding box, zero colliders, one
material slot per mesh (keeps runtime MultiMesh surface count = 1 per batch):

  ReedClump_A      1.0-1.5 m reed clump, 0.5-0.8 m crown, 9-11 stalks +
                   cattail heads + blades, ~180-240 tris.
  PebbleCluster_A  3-5 low-poly rounded pebbles, 0.5-1.0 m wide, 0.15-0.3 m
                   high, ~120-160 tris.
  FlowerBed_A      0.5-0.8 m wide x 0.3-0.5 m high flower-head clump + leaf
                   rosette, ~40-60 tris (runtime re-tints per instance).

Runtime C# (src/World/V1Environment.cs BuildV1ShoreDetail) builds MultiMeshes
under Campus/V1_Shore, replaces every surface material with GeometryKit
shared-cache instances (reed / pebble / grass reuse existing shared names),
CastShadow=Off, CustomAabb covering the actual batch instances.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_v1_shore_kit_s77.py -- \
        --out art/src/veg/v1_shore_kit_s77.blend
    blender.exe -b art/src/veg/v1_shore_kit_s77.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/veg --only v1_shore_kit_s77 --no-tex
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
    """Godot-space mesh accumulator (single material = index 0)."""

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

    def tri(self, a, b, c, mat=0):
        self.face((self._v(a), self._v(b), self._v(c)), mat)

    def quad(self, a, b, c, d, mat=0):
        ia = self._v(a)
        ib = self._v(b)
        ic = self._v(c)
        id_ = self._v(d)
        self.face((ia, ib, ic), mat)
        self.face((ia, ic, id_), mat)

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
# builders
# ---------------------------------------------------------------------------

def stalk(g: Geo, base, tip, r0, rmid, seg=4, mat=0):
    """Tapered 4-sided stalk, no bottom cap, closed tip. 12 tris."""
    axis = v_norm(v_sub(tip, base))
    tmp = (0.0, 1.0, 0.0) if abs(axis[1]) < 0.9 else (1.0, 0.0, 0.0)
    u = v_norm(v_cross(axis, tmp))
    v = v_cross(axis, u)
    mid = v_add(base, v_mul(v_sub(tip, base), 0.55))
    ring0, ring1 = [], []
    for k in range(seg):
        a = math.tau * k / seg
        off0 = v_add(v_mul(u, math.cos(a) * r0), v_mul(v, math.sin(a) * r0))
        off1 = v_add(v_mul(u, math.cos(a) * rmid), v_mul(v, math.sin(a) * rmid))
        ring0.append(g._v(v_add(base, off0)))
        ring1.append(g._v(v_add(mid, off1)))
    tipi = g._v(tip)
    for k in range(seg):
        j = (k + 1) % seg
        g.face((ring0[k], ring0[j], ring1[j], ring1[k]), mat)
        g.face((ring1[k], ring1[j], tipi), mat)


def seed_head(g: Geo, center, axis, length, r0, r1, seg=4, mat=0):
    """Short fat cattail head around the upper stalk. 16 tris."""
    p1 = v_add(center, v_mul(axis, -length * 0.5))
    p2 = v_add(center, v_mul(axis, length * 0.5))
    u = v_norm(v_cross(axis, (0.0, 1.0, 0.0)))
    v = v_cross(axis, u)
    ring1, ring2 = [], []
    for k in range(seg):
        a = math.tau * k / seg
        off1 = v_add(v_mul(u, math.cos(a) * r0), v_mul(v, math.sin(a) * r0))
        off2 = v_add(v_mul(u, math.cos(a) * r1), v_mul(v, math.sin(a) * r1))
        ring1.append(g._v(v_add(p1, off1)))
        ring2.append(g._v(v_add(p2, off2)))
    c1, c2 = g._v(p1), g._v(p2)
    for k in range(seg):
        j = (k + 1) % seg
        g.face((ring1[k], ring1[j], ring2[j], ring2[k]), mat)
        g.face((c1, ring1[j], ring1[k]), mat)
        g.face((c2, ring2[k], ring2[j]), mat)


def blade(g: Geo, base, tip, width_dir, width, mat=0):
    """Flat 2-tri blade from base to tip."""
    a = v_add(base, v_mul(width_dir, width))
    b = v_add(base, v_mul(width_dir, -width))
    g.tri(a, b, tip, mat)


def build_reed_clump():
    """11 stalks + 5 cattail heads + 8 blades. Deterministic layout."""
    g = Geo()
    # (angle_deg, radial dist, height, lean, has_head)
    specs = [
        (12.0, 0.05, 1.30, 0.06, True),
        (48.0, 0.16, 1.42, 0.14, True),
        (84.0, 0.10, 1.18, 0.08, False),
        (121.0, 0.20, 1.36, 0.18, True),
        (157.0, 0.07, 1.05, 0.05, False),
        (193.0, 0.18, 1.26, 0.16, True),
        (229.0, 0.09, 1.48, 0.10, False),
        (265.0, 0.22, 1.12, 0.20, True),
        (301.0, 0.06, 1.34, 0.07, False),
        (337.0, 0.14, 1.22, 0.12, False),
        (205.0, 0.26, 1.08, 0.24, False),
    ]
    for (deg, dist, h, lean, head) in specs:
        a = math.radians(deg)
        bx, bz = math.cos(a) * dist, math.sin(a) * dist
        dx, dz = math.cos(a), math.sin(a)
        tip = (bx + dx * lean, h, bz + dz * lean)
        base = (bx, 0.0, bz)
        stalk(g, base, tip, 0.030, 0.016, seg=4)
        if head:
            axis = v_norm(v_sub(tip, base))
            center = v_add(base, v_mul(v_sub(tip, base), 0.80))
            seed_head(g, center, axis, 0.20 * h + 0.06, 0.030, 0.020, seg=4)
    # 8 blades fanning out from the base ring
    for k in range(8):
        a = math.radians(k * 45.0 + 7.0)
        dx, dz = math.cos(a), math.sin(a)
        base = (dx * 0.03, 0.0, dz * 0.03)
        tip = (dx * 0.34, 0.42 + 0.10 * ((k * 3) % 4) / 3.0, dz * 0.34)
        wd = (-dz, 0.0, dx)
        blade(g, base, tip, wd, 0.020)
    return g


def uv_sphere(g: Geo, cx, cy, cz, rx, ry, rz, seg=5, rings=3, mat=0):
    """Low-poly lat-long ellipsoid centred at (cx,cy,cz)."""
    grid = []
    for i in range(rings + 1):
        phi = math.pi * i / rings
        row = []
        for j in range(seg):
            theta = math.tau * j / seg
            x = math.sin(phi) * math.cos(theta)
            y = math.cos(phi)
            z = math.sin(phi) * math.sin(theta)
            row.append(g._v((cx + x * rx, cy + y * ry, cz + z * rz)))
        grid.append(row)
    for i in range(rings):
        for j in range(seg):
            j2 = (j + 1) % seg
            a, b = grid[i][j], grid[i][j2]
            c, d = grid[i + 1][j2], grid[i + 1][j]
            if i == 0:
                g.face((a, c, d), mat)
            elif i == rings - 1:
                g.face((a, b, d), mat)
            else:
                g.face((a, b, c), mat)
                g.face((a, c, d), mat)


def build_pebble_cluster():
    """4 low-poly pebbles, 0.5-1.0 m wide, 0.15-0.3 m high."""
    g = Geo()
    specs = [
        (0.00, 0.10, 0.00, 0.22, 0.11, 0.19, 3.0),
        (0.30, 0.09, 0.12, 0.16, 0.08, 0.14, 12.0),
        (-0.24, 0.08, 0.14, 0.18, 0.09, 0.15, 21.0),
        (0.06, 0.07, -0.24, 0.20, 0.10, 0.16, 30.0),
    ]
    for (px, py, pz, rx, ry, rz, yaw_deg) in specs:
        ca, sa = math.cos(math.radians(yaw_deg)), math.sin(math.radians(yaw_deg))
        n0 = len(g.verts)
        uv_sphere(g, px, py, pz, rx, ry, rz, seg=6, rings=4)
        for i in range(n0, len(g.verts)):
            x, y, z = g.verts[i]
            lx, lz = x - px, z - pz
            g.verts[i] = (px + lx * ca - lz * sa, y, pz + lx * sa + lz * ca)
    return g


def flower(g: Geo, bx, bz, h, head_r, yaw_deg, mat=0):
    """One flower: 3-sided stem (6 tris) + crossed-quad head (4 tris)."""
    top = (bx, h, bz)
    for k in range(3):
        a = math.tau * k / 3 + math.radians(yaw_deg)
        ring_pt = (bx + math.cos(a) * 0.012, 0.0, bz + math.sin(a) * 0.012)
        a2 = math.tau * (k + 1) / 3 + math.radians(yaw_deg)
        ring_pt2 = (bx + math.cos(a2) * 0.012, 0.0, bz + math.sin(a2) * 0.012)
        g.face((g._v(ring_pt), g._v(ring_pt2), g._v(top)), mat)
    cy = h + 0.045
    for rot in (0.0, 90.0):
        r = math.radians(yaw_deg + rot)
        dx, dz = math.cos(r) * head_r, math.sin(r) * head_r
        g.quad((bx - dx, cy - 0.055, bz - dz), (bx + dx, cy - 0.055, bz + dz),
               (bx + dx, cy + 0.055, bz + dz), (bx - dx, cy + 0.055, bz - dz), mat)


def build_flower_bed():
    """5 flowers + leaf rosette. ~52 tris."""
    g = Geo()
    specs = [
        (0.00, 0.00, 0.40, 0.085, 0.0),
        (0.22, 0.13, 0.34, 0.075, 40.0),
        (-0.20, 0.16, 0.37, 0.080, 80.0),
        (0.16, -0.21, 0.31, 0.070, 120.0),
        (-0.17, -0.15, 0.35, 0.078, 160.0),
        (0.03, 0.26, 0.33, 0.072, 200.0),
    ]
    for (px, pz, h, hr, yaw) in specs:
        flower(g, px, pz, h, hr, yaw)
    g.quad((-0.24, 0.015, 0.0), (0.24, 0.015, 0.0), (0.24, 0.03, 0.0),
           (-0.24, 0.03, 0.0))
    g.quad((0.0, 0.015, -0.24), (0.0, 0.015, 0.24), (0.0, 0.03, 0.24),
           (0.0, 0.03, -0.24))
    g.quad((-0.14, 0.015, -0.14), (0.14, 0.015, 0.14), (0.14, 0.03, 0.14),
           (-0.14, 0.03, -0.14))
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

    coll = bpy.data.collections.new("v1_shore_kit_s77")
    scene.collection.children.link(coll)

    mats = {
        "reed": make_material("V1ShoreReed", (0.40, 0.46, 0.24), 0.85, 0.0),
        "pebble": make_material("V1ShorePebble", (0.46, 0.46, 0.47), 0.80, 0.0),
        "flower": make_material("V1ShoreFlowerCream", (0.88, 0.84, 0.66), 0.75, 0.0),
    }

    specs = (
        ("ReedClump_A", build_reed_clump(), mats["reed"], 40.0),
        ("PebbleCluster_A", build_pebble_cluster(), mats["pebble"], 34.0),
        ("FlowerBed_A", build_flower_bed(), mats["flower"], 34.0),
    )

    total = 0
    for (name, geo, mat, angle) in specs:
        ob = geo_to_object(geo, name, mat, coll, angle)
        total += report(ob, "S77_SHORE")
    print(f"S77_SHORE_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S77_SHORE_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
