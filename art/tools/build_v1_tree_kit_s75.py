"""S75 / V1c (2026-12-25) campus tree & greenery kit.

Product: one collection `v1_tree_kit_s75`, exported (--no-tex) to
assets/art/models/veg/v1_tree_kit_s75.glb. Seven top-level meshes, authored in
Godot coordinate semantics (Godot (x, y, z) -> Blender (x, -z, y)), pivot on
the ground centre of each own bounding box, zero colliders:

  Tree_Camphor_A   6.5-7.5 m broadleaf camphor, 1650-2600 tris, 2 surfaces
                   (bark + leaf): tapered trunk + branches, layered leaf
                   clumps (core + secondary + small) + twig tips + edge cards.
  Tree_Plane_B     7-8.5 m wide-crown plane tree, 1650-2500 tris, 2 surfaces.
  Tree_Cedar_C     6-8 m layered conifer/cedar, 1200-2000 tris, 2 surfaces
                   (bark + pine-needle leaf).
  Tree_Osmanthus_D 3.5-4.5 m small tree, 950-1700 tris, 2 surfaces.
  TreeLine_A/B     5-8 m low-poly silhouette, 270-420 tris, 1 surface,
                   wall-side mid-ground belt only.
  TreePit_A        1.8 x 0.12 x 1.8 m tree-pit curb + soil core, 60-90 tris,
                   1 surface.

Runtime C# (src/World/V1Environment.cs) builds MultiMeshes under
Campus/V1_Trees, replaces every surface material with GeometryKit shared-cache
instances (TreeV2BarkNormal / TreeV2LeafPlane / TreeV2LeafPine for the trees,
V1FarFoliage for the tree lines, V1TreePit for the pits), CastShadow mostly
Off, CustomAabb covering campusFoliageBounds union the batch bounds.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_v1_tree_kit_s75.py -- \
        --out art/src/veg/v1_tree_kit_s75.blend
    blender.exe -b art/src/veg/v1_tree_kit_s75.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/veg --only v1_tree_kit_s75 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import random
import sys

import bmesh
import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


# ---------------------------------------------------------------------------
# small vector helpers (plain tuples, Godot space)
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

    # ---- cone / trunk between two points ----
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

    # ---- deformed icosphere clump ----
    def clump(self, cx, cy, cz, rx, ry, rz, subdiv, jitter, seed,
              mat=1, uv_window=None):
        verts, faces = icosa_unit()
        for _ in range(subdiv):
            verts, faces = subdivide(verts, faces)
        base = len(self.verts)
        u0, u1, v0, v1 = uv_window if uv_window else (0.40, 0.47, 0.52, 0.60)
        for (vx, vy, vz) in verts:
            dx, dy, dz = vx * rx, vy * ry, vz * rz
            if jitter > 0.0:
                k = 1.0 + jitter * (
                    math.sin(3.1 * vx + 5.2 * vy + seed)
                    * math.cos(2.7 * vz - 1.9 * vy + seed * 0.7))
                dx, dy, dz = dx * k, dy * k, dz * k
            uv = (u0 + (vx * 0.5 + 0.5) * (u1 - u0),
                  v0 + (vz * 0.5 + 0.5) * (v1 - v0))
            self._v((cx + dx, cy + dy, cz + dz), uv)
        for f in faces:
            self.faces.append(([base + f[0], base + f[1], base + f[2]], mat))

    # ---- flat leaf card ----
    def card(self, center, right, up, size, mat=1):
        r = v_mul(right, size * 0.5)
        u = v_mul(up, size * 0.5)
        c = center
        self.quad(v_add(v_sub(c, r), u),
                  v_add(v_add(c, r), u),
                  v_add(v_add(c, r), v_mul(u, -1.0)),
                  v_add(v_sub(c, r), v_mul(u, -1.0)),
                  mat=mat)

    # ---- octagonal tree pit (curb ring + soil disc) ----
    def pit(self, mat=0):
        seg = 8
        ro, ri = 0.90, 0.72
        h = 0.12
        outer_b, outer_t, inner_b, inner_t = [], [], [], []
        for k in range(seg):
            # vertices on the axes: bbox is exactly 1.8 x 0.12 x 1.8
            a = math.tau * k / seg
            ca, sa = math.cos(a), math.sin(a)
            ob = self._v((ro * ca, 0.0, ro * sa), (0.5 + 0.2 * ca, 0.5 + 0.2 * sa))
            ot = self._v((ro * ca, h, ro * sa), (0.5 + 0.2 * ca, 0.5 + 0.2 * sa))
            ib = self._v((ri * ca, 0.0, ri * sa), (0.5 + 0.15 * ca, 0.5 + 0.15 * sa))
            it = self._v((ri * ca, h, ri * sa), (0.5 + 0.15 * ca, 0.5 + 0.15 * sa))
            outer_b.append(ob)
            outer_t.append(ot)
            inner_b.append(ib)
            inner_t.append(it)
        for k in range(seg):
            j = (k + 1) % seg
            self.face((outer_b[k], outer_b[j], outer_t[j], outer_t[k]), mat)
            self.face((inner_b[j], inner_b[k], inner_t[k], inner_t[j]), mat)
            self.face((outer_t[k], outer_t[j], inner_t[j], inner_t[k]), mat)
            self.face((outer_b[j], outer_b[k], inner_b[k], inner_b[j]), mat)
        # soil disc at y=0.02
        c = self._v((0.0, 0.02, 0.0), (0.5, 0.5))
        ring = []
        for k in range(seg):
            a = math.tau * k / seg
            ring.append(self._v((ri * math.cos(a) * 0.97, 0.02,
                                 ri * math.sin(a) * 0.97),
                                (0.5 + 0.15 * math.cos(a), 0.5 + 0.15 * math.sin(a))))
        for k in range(seg):
            j = (k + 1) % seg
            self.face((c, ring[k], ring[j]), mat)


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
    verts = [v_norm(v) for v in raw]
    faces = [
        (0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11),
        (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
        (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9),
        (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1),
    ]
    _ICO_CACHE = (verts, faces)
    return _ICO_CACHE


def subdivide(verts, faces):
    cache = {}
    out = list(verts)

    def mid(a, b):
        key = (min(a, b), max(a, b))
        if key in cache:
            return cache[key]
        va, vb = verts[a], verts[b]
        m = v_norm(((va[0] + vb[0]) * 0.5, (va[1] + vb[1]) * 0.5,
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


def make_material(name: str, rgb, rough: float = 0.95):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    return mat


def geo_to_object(g: Geo, name: str, mats, coll, smooth_angle: float):
    me = bpy.data.meshes.new(name)
    me.from_pydata([_b(*v) for v in g.verts], [],
                   [tuple(idx) for (idx, _m) in g.faces])
    me.update()
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        mat_idx = g.faces[poly.index][1]
        poly.material_index = mat_idx
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            uv.data[li].uv = g.uvs[vi]
    for m in mats:
        me.materials.append(m)
    smooth_shade(me, smooth_angle)
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob


# ---------------------------------------------------------------------------
# species builders (all return a Geo; materials: 0=bark, 1=leaf/pine)
# ---------------------------------------------------------------------------

LEAF_WINDOW = (0.40, 0.47, 0.52, 0.60)       # dense region, Leaves_NormalTree_C
PINE_WINDOW = (0.40, 0.47, 0.40, 0.47)       # dense region, Leaf_Pine_C


def _basis_from_yaw(rng, tilt=0.0):
    yaw = rng.uniform(0.0, math.tau)
    cy, sy = math.cos(yaw), math.sin(yaw)
    right = (cy, 0.0, -sy)
    up = (math.sin(tilt) * sy, math.cos(tilt), math.sin(tilt) * cy)
    return right, up


# ---------------------------------------------------------------------------
# V6 helpers: additive crown upgrade that never leaves the original envelope.
# env keys: cx/cz = envelope centre (x/z), ex/ez = allowed |offset| + rad,
# ymax/ymin = absolute y bounds. All rejection sampling is deterministic (rng).
# ---------------------------------------------------------------------------

def _env_ok(px, py, pz, rad, yscale, env):
    if abs(px - env["cx"]) + rad > env["ex"]:
        return False
    if abs(pz - env["cz"]) + rad > env["ez"]:
        return False
    if py + rad * yscale * 1.45 > env["ymax"]:
        return False
    if py - rad * yscale * 1.45 < env["ymin"]:
        return False
    return True


def add_clumps(g, rng, count, centre, rx, rz, rr0, rr1, rad0, rad1,
               y0, y1, yscale, jitter, mat, uv_window, env, seed_base):
    """Layered extra leaf clumps, area-uniform in an ellipse, inside env."""
    placed = 0
    tries = 0
    while placed < count and tries < count * 80:
        tries += 1
        ang = rng.uniform(0.0, math.tau)
        rr = math.sqrt(rng.uniform(rr0 * rr0, rr1 * rr1))
        rad = rng.uniform(rad0, rad1)
        px = centre[0] + math.cos(ang) * rr * rx
        pz = centre[2] + math.sin(ang) * rr * rz
        py = centre[1] + rng.uniform(y0, y1)
        if not _env_ok(px, py, pz, rad, yscale, env):
            continue
        g.clump(px, py, pz, rad, rad * yscale, rad * 0.9, subdiv=1,
                jitter=jitter, seed=seed_base + placed * 1.618,
                mat=mat, uv_window=uv_window)
        placed += 1
    return placed


def add_cards(g, rng, count, centre, rx, rz, rr0, rr1, y0, y1,
              s0, s1, tilt, mat, env):
    """Extra outer-edge leaf cards, conservative AABB check, inside env."""
    placed = 0
    tries = 0
    while placed < count and tries < count * 80:
        tries += 1
        ang = rng.uniform(0.0, math.tau)
        rr = rng.uniform(rr0, rr1)
        px = centre[0] + math.cos(ang) * rr * rx
        pz = centre[2] + math.sin(ang) * rr * rz
        py = centre[1] + rng.uniform(y0, y1)
        size = rng.uniform(s0, s1)
        reach = size * 0.72
        if abs(px - env["cx"]) + reach > env["ex"]:
            continue
        if abs(pz - env["cz"]) + reach > env["ez"]:
            continue
        if py + reach > env["ymax"] or py - reach < env["ymin"]:
            continue
        right, up = _basis_from_yaw(rng, rng.uniform(-tilt, tilt))
        g.card((px, py, pz), right, up, size, mat=mat)
        placed += 1
    return placed


def add_twig(g, p_start, p_end, r0=0.035, r1=0.008, mat=0):
    """Secondary branch tip: 4-sided open cone (8 tris)."""
    g.cone(p_start, p_end, r0, r1, 4, mat=mat, cap1=False, cap2=False)


def build_camphor(seed=5):
    rng = random.Random(seed)
    g = Geo()
    top = (0.18, 3.8, 0.06)
    g.cone((0.0, 0.0, 0.0), top, 0.30, 0.13, 8, mat=0)
    for i, ang in enumerate((25, 95, 165, 240, 310)):
        a = math.radians(ang + rng.uniform(-8, 8))
        start = (top[0] * 0.4, 3.2 + 0.14 * i, top[2] * 0.4)
        end = (top[0] + math.cos(a) * 1.9, 4.6 + rng.uniform(-0.2, 0.6),
               top[2] + math.sin(a) * 1.7)
        g.cone(start, end, 0.10, 0.02, 6, mat=0)
    # 3D leaf clumps inside ellipsoid crown (centre 0.1,5.3,0 ; rx2.9 ry1.7 rz2.6)
    for i in range(14):
        ang = rng.uniform(0.0, math.tau)
        rr = math.sqrt(rng.random()) * 0.82
        cx = 0.1 + math.cos(ang) * rr * 2.9
        cz = 0.0 + math.sin(ang) * rr * 2.6
        cy = 5.3 + rng.uniform(-1.15, 1.05)
        if cy < 4.25:
            cy = 4.25 + rng.uniform(0.0, 0.4)
        rad = rng.uniform(0.95, 1.45)
        g.clump(cx, cy, cz, rad, rad * 0.72, rad * 0.9, subdiv=1,
                jitter=0.16, seed=seed + i * 1.7, mat=1, uv_window=LEAF_WINDOW)
    # outer-edge leaf cards
    for i in range(90):
        ang = rng.uniform(0.0, math.tau)
        rr = rng.uniform(0.86, 1.08)
        cx = 0.1 + math.cos(ang) * rr * 2.9
        cz = 0.0 + math.sin(ang) * rr * 2.6
        cy = rng.uniform(4.0, 6.9)
        right, up = _basis_from_yaw(rng, rng.uniform(-0.5, 0.5))
        g.card((cx, cy, cz), right, up, rng.uniform(0.42, 0.72), mat=1)
    # V6 crown upgrade: core secondary clumps + outer small clusters + twigs.
    env = {"cx": 0.1, "cz": 0.0, "ex": 3.31, "ez": 2.79,
           "ymax": 7.22, "ymin": 0.0}
    rng2 = random.Random(seed + 101)
    add_clumps(g, rng2, 3, (0.1, 5.3, 0.0), 2.9, 2.6, 0.45, 0.75,
               0.55, 0.92, -0.95, 0.95, 0.72, 0.26, 1, LEAF_WINDOW, env, seed + 301)
    add_clumps(g, rng2, 2, (0.1, 5.3, 0.0), 2.9, 2.6, 0.72, 0.92,
               0.42, 0.66, -1.15, 1.05, 0.80, 0.30, 1, LEAF_WINDOW, env, seed + 331)
    rng3 = random.Random(seed + 202)
    for ang_deg in (50, 120, 200, 265, 330):
        a = math.radians(ang_deg + rng3.uniform(-10, 10))
        r0 = rng3.uniform(1.15, 1.6)
        r1x = rng3.uniform(2.10, 2.35)
        r1z = rng3.uniform(1.95, 2.15)
        y0 = rng3.uniform(4.0, 4.7)
        y1 = rng3.uniform(4.8, 6.0)
        start = (0.1 + math.cos(a) * r0, y0, math.sin(a) * r0)
        end = (0.1 + math.cos(a) * r1x, y1, math.sin(a) * r1z)
        add_twig(g, start, end)
        for _k in range(2):
            tip = (end[0] + rng3.uniform(-0.18, 0.18),
                   end[1] + rng3.uniform(-0.14, 0.20),
                   end[2] + rng3.uniform(-0.18, 0.18))
            right, up = _basis_from_yaw(rng3, rng3.uniform(-0.7, 0.7))
            g.card(tip, right, up, rng3.uniform(0.30, 0.46), mat=1)
    add_cards(g, rng2, 40, (0.1, 5.3, 0.0), 2.9, 2.6, 0.80, 0.96,
              4.0, 6.9, 0.34, 0.55, 0.7, 1, env)
    return g


def build_plane(seed=9):
    rng = random.Random(seed)
    g = Geo()
    top = (-0.15, 3.4, 0.10)
    g.cone((0.0, 0.0, 0.0), top, 0.34, 0.15, 8, mat=0)
    for i, ang in enumerate((10, 80, 150, 215, 285, 340)):
        a = math.radians(ang + rng.uniform(-8, 8))
        start = (0.0, 2.8 + 0.12 * i, 0.0)
        end = (top[0] + math.cos(a) * 2.5, 4.9 + rng.uniform(-0.1, 0.7),
               top[2] + math.sin(a) * 2.4)
        g.cone(start, end, 0.11, 0.02, 6, mat=0)
    # wide crown: centre (-0.1,5.6,0.05) rx3.4 ry2.1 rz3.2
    for i in range(12):
        ang = rng.uniform(0.0, math.tau)
        rr = math.sqrt(rng.random()) * 0.85
        cx = -0.1 + math.cos(ang) * rr * 3.4
        cz = 0.05 + math.sin(ang) * rr * 3.2
        cy = 5.6 + rng.uniform(-1.45, 1.25)
        if cy < 4.35:
            cy = 4.35 + rng.uniform(0.0, 0.4)
        rad = rng.uniform(1.05, 1.55)
        g.clump(cx, cy, cz, rad, rad * 0.68, rad * 0.95, subdiv=1,
                jitter=0.17, seed=seed + i * 2.3, mat=1, uv_window=LEAF_WINDOW)
    for i in range(100):
        ang = rng.uniform(0.0, math.tau)
        rr = rng.uniform(0.85, 1.10)
        cx = -0.1 + math.cos(ang) * rr * 3.4
        cz = 0.05 + math.sin(ang) * rr * 3.2
        cy = rng.uniform(4.1, 7.2)
        right, up = _basis_from_yaw(rng, rng.uniform(-0.5, 0.5))
        g.card((cx, cy, cz), right, up, rng.uniform(0.45, 0.78), mat=1)
    # V6 crown upgrade: layered clumps + wide-crown twigs + denser edge cards.
    env = {"cx": -0.1, "cz": 0.05, "ex": 4.07, "ez": 3.71,
           "ymax": 7.46, "ymin": 0.0}
    rng2 = random.Random(seed + 111)
    add_clumps(g, rng2, 3, (-0.1, 5.6, 0.05), 3.4, 3.2, 0.40, 0.70,
               0.60, 0.95, -1.10, 1.10, 0.68, 0.26, 1, LEAF_WINDOW, env, seed + 311)
    add_clumps(g, rng2, 2, (-0.1, 5.6, 0.05), 3.4, 3.2, 0.65, 0.88,
               0.45, 0.70, -1.30, 1.20, 0.75, 0.30, 1, LEAF_WINDOW, env, seed + 341)
    rng3 = random.Random(seed + 212)
    for ang_deg in (20, 75, 140, 200, 260, 320):
        a = math.radians(ang_deg + rng3.uniform(-10, 10))
        r0 = rng3.uniform(1.6, 2.1)
        r1x = rng3.uniform(2.80, 3.10)
        r1z = rng3.uniform(2.60, 2.90)
        y0 = rng3.uniform(3.9, 4.6)
        y1 = rng3.uniform(4.8, 6.3)
        start = (-0.1 + math.cos(a) * r0, y0, 0.05 + math.sin(a) * r0)
        end = (-0.1 + math.cos(a) * r1x, y1, 0.05 + math.sin(a) * r1z)
        add_twig(g, start, end)
        for _k in range(2):
            tip = (end[0] + rng3.uniform(-0.20, 0.20),
                   end[1] + rng3.uniform(-0.15, 0.22),
                   end[2] + rng3.uniform(-0.20, 0.20))
            right, up = _basis_from_yaw(rng3, rng3.uniform(-0.7, 0.7))
            g.card(tip, right, up, rng3.uniform(0.34, 0.52), mat=1)
    add_cards(g, rng2, 20, (-0.1, 5.6, 0.05), 3.4, 3.2, 0.80, 1.00,
              3.9, 6.8, 0.40, 0.65, 0.7, 1, env)
    return g


def build_cedar(seed=13):
    rng = random.Random(seed)
    g = Geo()
    g.cone((0.0, 0.0, 0.0), (0.05, 2.4, 0.0), 0.22, 0.10, 7, mat=0)
    for i, ang in enumerate((30, 140, 250)):
        a = math.radians(ang)
        g.cone((0.0, 2.0 + 0.3 * i, 0.0),
               (math.cos(a) * 1.5, 3.2 + 0.5 * i, math.sin(a) * 1.5),
               0.07, 0.015, 6, mat=0)
    g.cone((0.05, 6.0, 0.0), (0.12, 7.1, 0.02), 0.42, 0.03, 7, mat=1)
    layers = ((2.5, 2.0), (3.7, 1.7), (4.9, 1.3), (6.0, 0.85))
    idx = 0
    for (ly, lr) in layers:
        for k in range(2):
            ang = rng.uniform(0.0, math.tau)
            rr = lr * rng.uniform(0.15, 0.55)
            cx = math.cos(ang) * rr
            cz = math.sin(ang) * rr
            rad = rng.uniform(0.95, 1.30)
            g.clump(cx, ly + rng.uniform(-0.12, 0.25), cz, rad, rad * 0.42,
                    rad * 0.9, subdiv=1, jitter=0.20, seed=seed + idx * 1.9,
                    mat=1, uv_window=PINE_WINDOW)
            idx += 1
    for i in range(110):
        ly, lr = layers[rng.randrange(len(layers))]
        ang = rng.uniform(0.0, math.tau)
        rr = lr * rng.uniform(0.55, 1.15)
        cx = math.cos(ang) * rr
        cz = math.sin(ang) * rr
        cy = ly + rng.uniform(-0.35, 0.45)
        right, up = _basis_from_yaw(rng, rng.uniform(-0.6, 0.6))
        g.card((cx, cy, cz), right, up, rng.uniform(0.30, 0.58), mat=1)
    # V6 crown upgrade: per-layer extra needles + secondary branch tips.
    env = {"cx": 0.05, "cz": 0.0, "ex": 2.05, "ez": 2.20,
           "ymax": 7.09, "ymin": 0.0}
    rng2 = random.Random(seed + 121)
    add_clumps(g, rng2, 4, (0.05, 4.7, 0.0), 1.35, 1.25, 0.25, 0.85,
               0.40, 0.70, -1.80, 1.80, 0.50, 0.28, 1, PINE_WINDOW, env, seed + 321)
    rng3 = random.Random(seed + 222)
    for i, (ly, lr) in enumerate(((3.7, 1.7), (4.9, 1.3), (6.0, 0.85),
                                  (2.5, 2.0), (4.9, 1.3))):
        a = math.radians(40 + i * 67 + rng3.uniform(-8, 8))
        r0 = rng3.uniform(0.12, 0.30)
        r1 = lr * rng3.uniform(0.72, 0.88)
        y0 = ly - rng3.uniform(0.15, 0.35)
        y1 = ly + rng3.uniform(0.05, 0.30)
        start = (0.05 + math.cos(a) * r0, y0, math.sin(a) * r0)
        end = (0.05 + math.cos(a) * r1, y1, math.sin(a) * r1)
        add_twig(g, start, end)
        for _k in range(2):
            tip = (end[0] + rng3.uniform(-0.14, 0.14),
                   end[1] + rng3.uniform(-0.10, 0.16),
                   end[2] + rng3.uniform(-0.14, 0.14))
            right, up = _basis_from_yaw(rng3, rng3.uniform(-0.7, 0.7))
            g.card(tip, right, up, rng3.uniform(0.26, 0.40), mat=1)
    add_cards(g, rng2, 20, (0.05, 4.8, 0.0), 1.6, 1.5, 0.60, 0.95,
              2.4, 6.6, 0.28, 0.45, 0.6, 1, env)
    return g


def build_osmanthus(seed=17):
    rng = random.Random(seed)
    g = Geo()
    top = (0.10, 2.2, 0.05)
    g.cone((0.0, 0.0, 0.0), top, 0.20, 0.09, 7, mat=0)
    for i, ang in enumerate((40, 160, 280)):
        a = math.radians(ang)
        g.cone((0.0, 1.6 + 0.18 * i, 0.0),
               (top[0] + math.cos(a) * 1.15, 2.9 + rng.uniform(-0.1, 0.3),
                top[2] + math.sin(a) * 1.0),
               0.06, 0.015, 6, mat=0)
    for i in range(6):
        ang = rng.uniform(0.0, math.tau)
        rr = math.sqrt(rng.random()) * 0.80
        cx = 0.1 + math.cos(ang) * rr * 1.9
        cz = 0.05 + math.sin(ang) * rr * 1.7
        cy = 2.9 + rng.uniform(-0.75, 0.75)
        if cy < 2.25:
            cy = 2.25 + rng.uniform(0.0, 0.3)
        rad = rng.uniform(0.72, 1.05)
        g.clump(cx, cy, cz, rad, rad * 0.75, rad * 0.9, subdiv=1,
                jitter=0.18, seed=seed + i * 2.1, mat=1, uv_window=LEAF_WINDOW)
    for i in range(80):
        ang = rng.uniform(0.0, math.tau)
        rr = rng.uniform(0.82, 1.08)
        cx = 0.1 + math.cos(ang) * rr * 1.9
        cz = 0.05 + math.sin(ang) * rr * 1.7
        cy = rng.uniform(2.1, 3.9)
        right, up = _basis_from_yaw(rng, rng.uniform(-0.5, 0.5))
        g.card((cx, cy, cz), right, up, rng.uniform(0.28, 0.52), mat=1)
    # V6 crown upgrade: inner clusters + fine twigs + denser small cards.
    env = {"cx": 0.1, "cz": 0.05, "ex": 2.14, "ez": 2.02,
           "ymax": 4.20, "ymin": 0.0}
    rng2 = random.Random(seed + 131)
    add_clumps(g, rng2, 3, (0.1, 2.9, 0.05), 1.9, 1.7, 0.30, 0.75,
               0.40, 0.60, -0.60, 0.60, 0.75, 0.28, 1, LEAF_WINDOW, env, seed + 331)
    rng3 = random.Random(seed + 232)
    for i, ang_deg in enumerate((35, 105, 175, 245, 315)):
        a = math.radians(ang_deg + rng3.uniform(-8, 8))
        r0 = rng3.uniform(0.55, 0.85)
        r1x = rng3.uniform(1.25, 1.45)
        r1z = rng3.uniform(1.15, 1.35)
        y0 = rng3.uniform(2.2, 2.6)
        y1 = rng3.uniform(2.9, 3.5)
        start = (0.1 + math.cos(a) * r0, y0, 0.05 + math.sin(a) * r0)
        end = (0.1 + math.cos(a) * r1x, y1, 0.05 + math.sin(a) * r1z)
        add_twig(g, start, end)
        for _k in range(2):
            tip = (end[0] + rng3.uniform(-0.14, 0.14),
                   end[1] + rng3.uniform(-0.10, 0.14),
                   end[2] + rng3.uniform(-0.14, 0.14))
            right, up = _basis_from_yaw(rng3, rng3.uniform(-0.7, 0.7))
            g.card(tip, right, up, rng3.uniform(0.24, 0.38), mat=1)
    add_cards(g, rng2, 30, (0.1, 2.9, 0.05), 1.9, 1.7, 0.65, 0.90,
              2.0, 3.8, 0.26, 0.42, 0.7, 1, env)
    return g


def build_treeline(seed, variant):
    rng = random.Random(seed)
    g = Geo()
    lean = 0.25 if variant == 0 else -0.30
    g.cone((0.0, 0.0, 0.0), (lean, 2.2, 0.05), 0.20, 0.07, 5, mat=0,
           cap1=False, cap2=False)
    specs = ((3.6, 1.9, 0.85), (4.9, 1.55, 0.80), (6.0, 1.05, 0.95))
    if variant == 1:
        specs = ((3.2, 2.05, 0.80), (4.5, 1.65, 0.85), (5.7, 1.15, 0.95))
    for i, (cy, rad, sy) in enumerate(specs):
        g.clump(lean * (cy / 6.5), cy, 0.05 * (i - 1),
                rad, rad * sy, rad * 0.9, subdiv=1, jitter=0.22,
                seed=seed + i * 3.1, mat=0, uv_window=LEAF_WINDOW)
    # V6: one extra mid clump + 10 edge cards (still 1 surface / V1TreeLine).
    rng2 = random.Random(seed + 77)
    ex = 1.65 if variant == 0 else 1.95
    ez = 1.60 if variant == 0 else 1.90
    ymax = 7.02 if variant == 0 else 6.71
    env = {"cx": lean * 0.8, "cz": 0.0, "ex": ex, "ez": ez,
           "ymax": ymax, "ymin": 0.0}
    add_clumps(g, rng2, 1, (lean * 0.8, 5.2, 0.0), 1.2, 1.2, 0.30, 0.60,
               0.90, 1.15, -0.35, 0.35, 0.80, 0.26, 0, LEAF_WINDOW, env, seed + 401)
    add_cards(g, rng2, 10, (lean * 0.8, 4.8, 0.0), 1.35, 1.30, 0.85, 0.95,
              2.2, 6.3, 0.28, 0.42, 0.6, 0, env)
    return g


def build_pit():
    g = Geo()
    g.pit(mat=0)
    return g


def report(ob, tag: str) -> int:
    ob.data.calc_loop_triangles()
    tris = len(ob.data.loop_triangles)
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.z for v in ob.data.vertices]   # Godot y
    zs = [-v.co.y for v in ob.data.vertices]  # Godot z
    slots = len(ob.data.materials)
    print(f"{tag} {ob.name} tris={tris} mats={slots} "
          f"local_aabb=({min(xs):.3f}..{max(xs):.3f}, "
          f"{min(ys):.3f}..{max(ys):.3f}, {min(zs):.3f}..{max(zs):.3f})")
    return tris


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("v1_tree_kit_s75")
    scene.collection.children.link(coll)

    m_bark = make_material("V1TreeBark", (0.24, 0.19, 0.14))
    m_leaf = make_material("V1TreeLeaf", (0.16, 0.28, 0.12))
    m_pine = make_material("V1TreeLeafPine", (0.13, 0.24, 0.14))
    m_line = make_material("V1TreeLine", (0.12, 0.19, 0.12))
    m_pit = make_material("V1TreePit", (0.30, 0.24, 0.17))

    specs = (
        ("Tree_Camphor_A", build_camphor(), (m_bark, m_leaf), 42.0),
        ("Tree_Plane_B", build_plane(), (m_bark, m_leaf), 42.0),
        ("Tree_Cedar_C", build_cedar(), (m_bark, m_pine), 46.0),
        ("Tree_Osmanthus_D", build_osmanthus(), (m_bark, m_leaf), 42.0),
        ("TreeLine_A", build_treeline(23, 0), (m_line,), 50.0),
        ("TreeLine_B", build_treeline(29, 1), (m_line,), 50.0),
        ("TreePit_A", build_pit(), (m_pit,), 34.0),
    )

    total = 0
    for (name, geo, mats, angle) in specs:
        ob = geo_to_object(geo, name, list(mats), coll, angle)
        total += report(ob, "S75_TREE")
    print(f"S75_TREE_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S75_TREE_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
