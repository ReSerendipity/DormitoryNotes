"""S74 / V1b (2026-12-24) boundary hedge & shrub kit.

Product: one collection `v1_hedge_kit_s74`, exported (--no-tex) to
assets/art/models/veg/v1_hedge_kit_s74.glb. Five top-level meshes, each a
single surface, pivot on the bottom-centre of its own bounding box, zero
colliders, authored in Godot coordinate semantics:

  Hedge_A / Hedge_B / Hedge_C   3.0-3.5 m long x 1.1-1.3 m high x 0.8-1.0 m
                                deep clipped hedges, 120-180 tris each, rounded
                                or stepped tops + taper so they do not read as
                                plain boxes; shared leaf materials.
  Shrub_A / Shrub_B             1.0-1.4 m shrub clumps, ~160 tris each, two
                                jittered icosphere lobes; shared leaf materials.

Runtime C# (src/World/V1Environment.cs) builds five MultiMeshes
(V1_Boundary_Hedge_A/B/C, V1_Boundary_Shrub_A/B), overrides every material
with GeometryKit shared-cache instances (V1HedgeLeafA/B, V1ShrubLeafA/B),
CastShadow=Off, CustomAabb=campusFoliageBounds, and places them along the
perimeter wall feet (inner + W/E/N outer soil bands).

Coordinate convention: Godot (x, y, z) -> Blender (x, -z, y); export_kit.py
applies +Y Up. 1 unit = 1 m.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_v1_hedge_kit_s74.py -- \
        --out art/src/veg/v1_hedge_kit_s74.blend
    blender.exe -b art/src/veg/v1_hedge_kit_s74.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/veg --only v1_hedge_kit_s74 --no-tex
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


def _b(x, y, z):
    """Godot (x, y, z) -> Blender (x, -z, y)."""
    return (x, -z, y)


class Geo:
    """Tiny Godot-space mesh accumulator (winding fixed by normal recalc)."""

    def __init__(self):
        self.verts: list[tuple[float, float, float]] = []
        self.faces: list[list[int]] = []

    def _v(self, p) -> int:
        self.verts.append((float(p[0]), float(p[1]), float(p[2])))
        return len(self.verts) - 1

    def face(self, idx):
        self.faces.append(list(idx))

    # ---- prism extruded along local X, profile given in (z, y) ----
    def prism_x(self, profile, x0, x1, segs):
        rings = []
        n = len(profile)
        for k in range(segs + 1):
            x = x0 + (x1 - x0) * k / segs
            ring = [self._v((x, y, z)) for (z, y) in profile]
            rings.append(ring)
        for k in range(segs):
            a, b = rings[k], rings[k + 1]
            for i in range(n):
                j = (i + 1) % n
                self.face((a[i], a[j], b[j], b[i]))
        for ring, cx in ((rings[0], x0), (rings[-1], x1)):
            cz = sum(self.verts[i][2] for i in ring) / n
            cy = sum(self.verts[i][1] for i in ring) / n
            c = self._v((cx, cy, cz))
            for i in range(n):
                j = (i + 1) % n
                self.face((c, ring[i], ring[j]))

    # ---- icosphere ----
    def icosphere(self, cx, cy, cz, rx, ry, rz, subdiv=1, jitter=0.0, seed=0.0):
        verts, faces = icosa_unit()
        for _ in range(subdiv):
            verts, faces = subdivide(verts, faces)
        base = len(self.verts)
        for (vx, vy, vz) in verts:
            dx, dy, dz = vx * rx, vy * ry, vz * rz
            if jitter > 0.0:
                k = 1.0 + jitter * (
                    math.sin(3.1 * vx + 5.2 * vy + seed)
                    * math.cos(2.7 * vz - 1.9 * vy + seed * 0.7))
                dx, dy, dz = dx * k, dy * k, dz * k
            self.verts.append((cx + dx, cy + dy, cz + dz))
        for f in faces:
            self.faces.append([base + f[0], base + f[1], base + f[2]])


_ICO_CACHE = None


def icosa_unit():
    global _ICO_CACHE
    if _ICO_CACHE is not None:
        return _ICO_CACHE
    t = (1.0 + 5.0 ** 0.5) / 2.0
    raw = [
        (-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0),
        (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t),
        (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1),
    ]
    verts = [normalize(v) for v in raw]
    faces = [
        (0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11),
        (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
        (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9),
        (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1),
    ]
    _ICO_CACHE = (verts, faces)
    return _ICO_CACHE


def normalize(v):
    ln = math.sqrt(sum(c * c for c in v))
    return (v[0] / ln, v[1] / ln, v[2] / ln)


def subdivide(verts, faces):
    cache = {}
    out = list(verts)

    def mid(a, b):
        key = (min(a, b), max(a, b))
        if key in cache:
            return cache[key]
        va, vb = verts[a], verts[b]
        m = normalize(((va[0] + vb[0]) * 0.5, (va[1] + vb[1]) * 0.5,
                       (va[2] + vb[2]) * 0.5))
        out.append(m)
        idx = len(out) - 1
        cache[key] = idx
        return idx

    new_faces = []
    for (a, b, c) in faces:
        ab, bc, ca = mid(a, b), mid(b, c), mid(c, a)
        new_faces.append((a, ab, ca))
        new_faces.append((b, bc, ab))
        new_faces.append((c, ca, bc))
        new_faces.append((ab, bc, ca))
    return out, new_faces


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


def assign_planar_uv(me, scale: float = 0.35):
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = (0.5 + co.x * scale, 0.5 + (-co.y) * scale)


def make_material(name: str, rgb, rough: float = 0.95):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    return mat


def geo_to_object(g: Geo, name: str, mat, coll, smooth_angle: float,
                  uv_scale: float = 0.35):
    me = bpy.data.meshes.new(name)
    me.from_pydata([_b(*v) for v in g.verts], [], g.faces)
    me.update()
    smooth_shade(me, smooth_angle)
    assign_planar_uv(me, uv_scale)
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob


# ---------------------------------------------------------------------------
# profiles (z, y), CCW-ish; taper shrinks z toward the top
# ---------------------------------------------------------------------------

def rounded_profile(d, h, r, seg, taper=0.0):
    pts = [(-d, 0.0), (d, 0.0)]
    if r <= 1e-6:
        pts += [(d, h), (-d, h)]
    else:
        r = min(r, d * 0.98, h * 0.98)
        pts.append((d, h - r))
        for k in range(1, seg + 1):
            a = (math.pi / 2.0) * k / seg
            pts.append((d - r + r * math.cos(a), h - r + r * math.sin(a)))
        for k in range(1, seg + 1):
            a = math.pi / 2.0 + (math.pi / 2.0) * k / seg
            pts.append((-d + r + r * math.cos(a), h - r + r * math.sin(a)))
    if taper > 0.0:
        pts = [(z * (1.0 - taper * (y / h)), y) for (z, y) in pts]
    return pts


def stepped_profile():
    """Two-tier hedge: wide skirt, shoulder, narrower domed top."""
    pts = [(-0.50, 0.0), (0.50, 0.0), (0.50, 0.50)]
    # right shoulder arc (centre 0.38,0.50, r 0.12) 0 -> 90 deg
    for k in range(1, 4):
        a = (math.pi / 2.0) * k / 3.0
        pts.append((0.38 + 0.12 * math.cos(a), 0.50 + 0.12 * math.sin(a)))
    pts += [(0.36, 0.66), (0.36, 0.92)]
    # dome arc (centre 0,0.92, r 0.34) 0 -> 180 deg
    for k in range(1, 7):
        a = math.pi * k / 6.0
        pts.append((0.34 * math.cos(a), 0.92 + 0.34 * math.sin(a)))
    pts += [(-0.36, 0.66)]
    # left shoulder arc (centre -0.38,0.50) 90 -> 180 deg
    for k in range(1, 4):
        a = math.pi / 2.0 + (math.pi / 2.0) * k / 3.0
        pts.append((-0.38 + 0.12 * math.cos(a), 0.50 + 0.12 * math.sin(a)))
    return pts


def undulate(g: Geo, h: float, amp: float, freq: float, phase: float):
    """Deterministic top wobble so the clipped hedge does not read as a box."""
    for i, (x, y, z) in enumerate(g.verts):
        if y > 0.2 * h:
            t = min(1.0, y / h)
            g.verts[i] = (x, y + amp * math.sin(x * freq + phase) * t, z)


# ---------------------------------------------------------------------------
# mesh builders
# ---------------------------------------------------------------------------

def build_hedge_a(mat, coll):
    d, h, r, seg, taper = 0.45, 1.25, 0.55, 6, 0.10
    prof = rounded_profile(d, h, r, seg, taper)
    g = Geo()
    g.prism_x(prof, -1.60, 1.60, 4)
    undulate(g, h, 0.05, 2.1, 0.4)
    return geo_to_object(g, "Hedge_A", mat, coll, 34.0)


def build_hedge_b(mat, coll):
    d, h, r, seg, taper = 0.40, 1.10, 0.10, 5, 0.05
    prof = rounded_profile(d, h, r, seg, taper)
    g = Geo()
    g.prism_x(prof, -1.50, 1.50, 4)
    undulate(g, h, 0.03, 2.6, 1.7)
    return geo_to_object(g, "Hedge_B", mat, coll, 40.0)


def build_hedge_c(mat, coll):
    prof = stepped_profile()
    g = Geo()
    g.prism_x(prof, -1.75, 1.75, 4)
    undulate(g, 1.26, 0.035, 1.7, 2.6)
    return geo_to_object(g, "Hedge_C", mat, coll, 34.0)


def build_shrub_a(mat, coll):
    g = Geo()
    g.icosphere(0.0, 0.55, 0.0, 0.62, 0.55, 0.58, subdiv=1, jitter=0.10, seed=1.3)
    g.icosphere(0.30, 0.42, 0.12, 0.45, 0.40, 0.43, subdiv=1, jitter=0.12, seed=4.1)
    recenter(g)
    return geo_to_object(g, "Shrub_A", mat, coll, 60.0, uv_scale=0.5)


def build_shrub_b(mat, coll):
    g = Geo()
    g.icosphere(-0.10, 0.45, -0.05, 0.51, 0.56, 0.51, subdiv=1, jitter=0.10, seed=2.7)
    g.icosphere(0.32, 0.34, 0.20, 0.39, 0.36, 0.37, subdiv=1, jitter=0.12, seed=5.9)
    recenter(g)
    return geo_to_object(g, "Shrub_B", mat, coll, 60.0, uv_scale=0.5)


def recenter(g: Geo):
    xs = [v[0] for v in g.verts]
    zs = [v[2] for v in g.verts]
    ys = [v[1] for v in g.verts]
    cx = 0.5 * (min(xs) + max(xs))
    cz = 0.5 * (min(zs) + max(zs))
    my = min(ys)
    g.verts = [(x - cx, y - my, z - cz) for (x, y, z) in g.verts]


def report(ob, tag: str) -> int:
    ob.data.calc_loop_triangles()
    tris = len(ob.data.loop_triangles)
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.z for v in ob.data.vertices]   # Godot y
    zs = [-v.co.y for v in ob.data.vertices]  # Godot z
    print(f"{tag} {ob.name} {tris} local_aabb=({min(xs):.3f}..{max(xs):.3f}, "
          f"{min(ys):.3f}..{max(ys):.3f}, {min(zs):.3f}..{max(zs):.3f})")
    return tris


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("v1_hedge_kit_s74")
    scene.collection.children.link(coll)

    m_hedge_a = make_material("V1HedgeLeafA", (0.135, 0.225, 0.115))
    m_hedge_b = make_material("V1HedgeLeafB", (0.180, 0.280, 0.140))
    m_shrub_a = make_material("V1ShrubLeafA", (0.160, 0.255, 0.130))
    m_shrub_b = make_material("V1ShrubLeafB", (0.205, 0.305, 0.160))

    total = 0
    total += report(build_hedge_a(m_hedge_a, coll), "S74_HEDGE_TRIS")
    total += report(build_hedge_b(m_hedge_b, coll), "S74_HEDGE_TRIS")
    total += report(build_hedge_c(m_hedge_a, coll), "S74_HEDGE_TRIS")
    total += report(build_shrub_a(m_shrub_a, coll), "S74_HEDGE_TRIS")
    total += report(build_shrub_b(m_shrub_b, coll), "S74_HEDGE_TRIS")

    print(f"S74_HEDGE_TRIS_TOTAL {total} meshes={len(coll.objects)}")
    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S74_HEDGE_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
