"""S73 / V1a (2026-12-24) outer-backdrop real-model kit.

Product: one collection `v1_outer_backdrop_s73`, exported (--no-tex) to
assets/art/models/site/v1_outer_backdrop_s73.glb. Six top-level meshes
(all authored in Godot coordinate semantics, pivot on the ground, root no
rotation, zero colliders, zero interaction, single surface each):

  OuterTerrain     800 x 900 m single-sided heightfield skirt centred on
                   (0, -50), Godot x in [-400, 400], z in [-500, 400].
                   Flattened to y = -0.14 below every existing hard surface
                   (campus + 4 x 16 m outer bands x[-76,76] z[-151,55],
                   south-edge berm/shelf, gate apron z[51,69] x[-14,14] and
                   Vis_GateOuterGround x[-110,110] z[69,229]), 0.5-3.5 m
                   undulation outside, 4-10 m rim hills near the outer edge.
  Skyline_Town_A   flat-roof hall + gable house + stepped block + water tower
                   cluster silhouette (shared deep grey-blue material).
  Skyline_Town_B   sawtooth workshop + chimney + apartment row + gable row +
                   square lantern tower + silo cluster silhouette.
  FarTree_A        tall layered conifer spire silhouette.
  FarTree_B        broadleaf double-crown silhouette.
  FarTree_C        twin-stem poplar silhouette.

Runtime C# (src/World/V1Environment.cs) builds MultiMeshes for the skyline and
far-tree prototypes and overrides all materials with GeometryKit shared cache
instances (V1OuterTerrain / V1Skyline / V1FarFoliage). Placement heights are
evaluated with the same analytic terrain_height() formula below.

Coordinate convention: Godot (x, y, z) -> Blender (x, -z, y); export_kit.py
applies +Y Up. 1 unit = 1 m.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_v1_outer_backdrop_s73.py -- \
        --out art/src/site/v1_outer_backdrop_s73.blend
    blender.exe -b art/src/site/v1_outer_backdrop_s73.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only v1_outer_backdrop_s73 --no-tex
    godot --headless --path . --import
    python art/tools/check_glb.py assets/art/models/site/v1_outer_backdrop_s73.glb \
        --max-tris 6000 --require-mesh OuterTerrain \
        --require-mesh Skyline_Town_A --require-mesh Skyline_Town_B \
        --require-mesh FarTree_A --require-mesh FarTree_B --require-mesh FarTree_C
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

FLAT_Y = -0.14
# Flat union below existing hard surfaces: campus + 16 m outer bands + south
# edge shelf/berm strip, Vis_GateOuterGround, and the 28 m gate apron.
FLAT_RECTS = (
    (-76.0, 76.0, -151.0, 55.0),
    (-110.0, 110.0, 69.0, 229.0),
    (-14.0, 14.0, 51.0, 69.0),
)

# Non-uniform grid including every boundary line of FLAT_RECTS (x):
# -110, -76, -14, 14, 76, 110 (z): -151, 55, 69, 229, plus 51/62 for the
# south gate strip. 35 x 42 vertices -> 34 x 41 x 2 = 2788 tris.
GRID_X = (
    -400.0, -350.0, -300.0, -255.0, -215.0, -180.0, -150.0, -128.0, -110.0,
    -98.0, -88.0, -76.0, -64.0, -50.0, -38.0, -26.0, -14.0, 0.0, 14.0, 26.0,
    38.0, 50.0, 64.0, 76.0, 88.0, 98.0, 110.0, 128.0, 150.0, 180.0, 215.0,
    255.0, 300.0, 350.0, 400.0,
)
GRID_Z = (
    -500.0, -450.0, -400.0, -350.0, -305.0, -265.0, -230.0, -200.0, -176.0,
    -151.0, -128.0, -108.0, -88.0, -70.0, -54.0, -38.0, -22.0, -8.0, 8.0,
    22.0, 35.0, 45.0, 51.0, 55.0, 62.0, 69.0, 80.0, 92.0, 105.0, 120.0,
    140.0, 162.0, 185.0, 207.0, 229.0, 250.0, 276.0, 306.0, 340.0, 380.0,
    400.0,
)

# Material names / fallback RGB (runtime overrides with GeometryKit shared).
MAT_TERRAIN = ("V1OuterTerrain", (0.20, 0.30, 0.16), 0.96)
MAT_SKYLINE = ("V1Skyline", (0.34, 0.38, 0.44), 0.95)
MAT_FOLIAGE = ("V1FarFoliage", (0.12, 0.19, 0.11), 0.97)


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def _b(x, y, z):
    """Godot (x, y, z) -> Blender (x, -z, y)."""
    return (x, -z, y)


def smooth01(v: float) -> float:
    v = min(1.0, max(0.0, v))
    return v * v * (3.0 - 2.0 * v)


def _dist_rect(x: float, z: float, r: tuple) -> float:
    x0, x1, z0, z1 = r
    dx = max(x0 - x, 0.0, x - x1)
    dz = max(z0 - z, 0.0, z - z1)
    return math.hypot(dx, dz)


def terrain_height(x: float, z: float) -> float:
    """Analytic OuterTerrain height (mirrored in src/World/V1Environment.cs).

    Inside the flat union y = -0.14 (below band top -0.07 and OuterGround top
    -0.06). Outside: 0.5-3.5 m undulation blended in over 26 m, plus a 4-10 m
    rim hill band that reaches full strength at r >= 395 m from (0, -50).
    """
    d = min(_dist_rect(x, z, r) for r in FLAT_RECTS)
    if d <= 0.0:
        return FLAT_Y
    t = smooth01(d / 26.0)
    u = (2.0
         + 1.10 * math.sin(x * 0.017 + 0.7) * math.cos(z * 0.013 - 0.4)
         + 0.80 * math.sin((x + z) * 0.011 + 1.3)
         + 0.50 * math.sin(x * 0.029 - z * 0.021 + 2.1))
    u = min(3.5, max(0.5, u))
    r = math.hypot(x, z + 50.0)
    rim_t = smooth01((r - 285.0) / 110.0)
    rim_wave = (0.5
                + 0.30 * math.sin(x * 0.019 + 0.4) * math.cos(z * 0.016 - 1.1)
                + 0.20 * math.sin((x - z) * 0.031 + 0.9))
    rim_h = 4.0 + 6.0 * min(1.0, max(0.0, rim_wave))
    return FLAT_Y + t * (u + rim_t * rim_h)


def smooth_shade(me, angle_deg: float = 36.0):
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
    bm.to_mesh(me)
    bm.free()


def assign_planar_uv(me, scale: float = 0.05):
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            # Blender (x, -z, y) -> Godot (x, z) planar coords.
            uv.data[li].uv = (0.5 + co.x * scale, 0.5 + (-co.y) * scale)


def make_material(name: str, rgb: tuple, rough: float = 0.9):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    return mat


class Geo:
    """Tiny Godot-space mesh accumulator (outward CCW winding)."""

    def __init__(self):
        self.verts: list[tuple[float, float, float]] = []
        self.faces: list[list[int]] = []

    def _v(self, p) -> int:
        self.verts.append((float(p[0]), float(p[1]), float(p[2])))
        return len(self.verts) - 1

    def poly(self, pts):
        self.faces.append([self._v(p) for p in pts])

    def tri(self, p0, p1, p2):
        self.poly((p0, p1, p2))

    def quad(self, p0, p1, p2, p3):
        self.poly((p0, p1, p2, p3))

    def box(self, x0, x1, y0, y1, z0, z1):
        p000 = (x0, y0, z0)
        p100 = (x1, y0, z0)
        p110 = (x1, y1, z0)
        p010 = (x0, y1, z0)
        p001 = (x0, y0, z1)
        p101 = (x1, y0, z1)
        p111 = (x1, y1, z1)
        p011 = (x0, y1, z1)
        self.quad(p000, p100, p101, p001)   # -Y bottom
        self.quad(p010, p011, p111, p110)   # +Y top
        self.quad(p000, p001, p011, p010)   # -X
        self.quad(p100, p110, p111, p101)   # +X
        self.quad(p000, p010, p110, p100)   # -Z
        self.quad(p001, p101, p111, p011)   # +Z

    def frustum(self, cx, cz, y0, y1, r0, r1, sides=8, rot=0.0,
                top_cap=True, bottom_cap=False):
        ring0, ring1 = [], []
        for i in range(sides):
            a = rot + 2.0 * math.pi * i / sides
            c, s = math.cos(a), math.sin(a)
            ring0.append(self._v((cx + r0 * c, y0, cz + r0 * s)))
            ring1.append(self._v((cx + r1 * c, y1, cz + r1 * s)))
        for i in range(sides):
            j = (i + 1) % sides
            self.faces.append([ring0[i], ring1[i], ring1[j], ring0[j]])
        if top_cap:
            ctop = self._v((cx, y1, cz))
            for i in range(sides):
                j = (i + 1) % sides
                self.faces.append([ctop, ring1[j], ring1[i]])
        if bottom_cap:
            cbot = self._v((cx, y0, cz))
            for i in range(sides):
                j = (i + 1) % sides
                self.faces.append([cbot, ring0[i], ring0[j]])

    def cone(self, cx, cz, y0, radius, apex_y, sides=8, rot=0.0, bottom_cap=False):
        ring = []
        for i in range(sides):
            a = rot + 2.0 * math.pi * i / sides
            ring.append(self._v((cx + radius * math.cos(a), y0, cz + radius * math.sin(a))))
        apex = self._v((cx, apex_y, cz))
        for i in range(sides):
            j = (i + 1) % sides
            self.faces.append([ring[i], apex, ring[j]])
        if bottom_cap:
            cbot = self._v((cx, y0, cz))
            for i in range(sides):
                j = (i + 1) % sides
                self.faces.append([cbot, ring[i], ring[j]])

    def gable_roof_x(self, x0, x1, z0, z1, eave_y, ridge_y, ov=0.4):
        zc = 0.5 * (z0 + z1)
        ze0, ze1 = z0 - ov, z1 + ov
        self.quad((x0, eave_y, ze1), (x1, eave_y, ze1), (x1, ridge_y, zc), (x0, ridge_y, zc))
        self.quad((x1, eave_y, ze0), (x0, eave_y, ze0), (x0, ridge_y, zc), (x1, ridge_y, zc))
        self.tri((x0, eave_y, z1), (x0, ridge_y, zc), (x0, eave_y, z0))
        self.tri((x1, eave_y, z0), (x1, ridge_y, zc), (x1, eave_y, z1))

    def gable_roof_z(self, x0, x1, z0, z1, eave_y, ridge_y):
        xc = 0.5 * (x0 + x1)
        self.quad((x1, eave_y, z1), (x1, eave_y, z0), (xc, ridge_y, z0), (xc, ridge_y, z1))
        self.quad((x0, eave_y, z0), (x0, eave_y, z1), (xc, ridge_y, z1), (xc, ridge_y, z0))
        self.tri((x1, eave_y, z0), (x0, eave_y, z0), (xc, ridge_y, z0))
        self.tri((x0, eave_y, z1), (x1, eave_y, z1), (xc, ridge_y, z1))

    def pyramid(self, cx, cz, y0, hx, hz, apex_y):
        p = [
            (cx + hx, y0, cz + hz),
            (cx - hx, y0, cz + hz),
            (cx - hx, y0, cz - hz),
            (cx + hx, y0, cz - hz),
        ]
        apex = (cx, apex_y, cz)
        for i in range(4):
            self.tri(p[i], apex, p[(i + 1) % 4])

    def icosahedron(self, cx, cy, cz, rx, ry, rz):
        verts, faces = icosa_unit()
        base = len(self.verts)
        for vx, vy, vz in verts:
            self.verts.append((cx + vx * rx, cy + vy * ry, cz + vz * rz))
        for f in faces:
            self.faces.append([base + f[0], base + f[1], base + f[2]])


_ICO_CACHE = None


def icosa_unit():
    global _ICO_CACHE
    if _ICO_CACHE is not None:
        return _ICO_CACHE
    phi = (1.0 + 5.0 ** 0.5) / 2.0
    raw = []
    for s1 in (-1.0, 1.0):
        for s2 in (-1.0, 1.0):
            raw.append((0.0, s1, s2 * phi))
            raw.append((s1, s2 * phi, 0.0))
            raw.append((s1 * phi, 0.0, s2))
    verts = []
    for v in raw:
        ln = math.sqrt(sum(c * c for c in v))
        verts.append((v[0] / ln, v[1] / ln, v[2] / ln))
    faces = []
    n = len(verts)
    for i in range(n):
        for j in range(i + 1, n):
            for k in range(j + 1, n):
                a = Vector(verts[i])
                b = Vector(verts[j])
                c = Vector(verts[k])
                nrm = (b - a).cross(c - a)
                if nrm.length < 1e-7:
                    continue
                nrm.normalize()
                d0 = nrm.dot(a)
                flipped = d0 < 0.0
                if flipped:
                    nrm = -nrm
                    d0 = -d0
                if all(nrm.dot(Vector(verts[m])) <= d0 + 1e-5 for m in range(n) if m not in (i, j, k)):
                    faces.append((i, k, j) if flipped else (i, j, k))
    assert len(faces) == 20, len(faces)
    _ICO_CACHE = (verts, faces)
    return _ICO_CACHE


def geo_to_object(g: Geo, name: str, mat, coll, smooth_angle: float, uv_scale: float = 0.05):
    me = bpy.data.meshes.new(name)
    me.from_pydata([_b(*v) for v in g.verts], [], g.faces)
    me.update()
    smooth_shade(me, smooth_angle)
    assign_planar_uv(me, uv_scale)
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob


def build_terrain(mat, coll):
    xs, zs = GRID_X, GRID_Z
    verts = []
    for z in zs:
        for x in xs:
            verts.append((x, terrain_height(x, z), z))
    nx = len(xs)
    faces = []

    def vid(i, j):
        return j * nx + i

    for j in range(len(zs) - 1):
        for i in range(nx - 1):
            a = vid(i, j)
            b = vid(i + 1, j)
            c = vid(i + 1, j + 1)
            d = vid(i, j + 1)
            faces.append((a, c, b))
            faces.append((a, d, c))
    me = bpy.data.meshes.new("OuterTerrain")
    me.from_pydata([_b(*v) for v in verts], [], faces)
    me.update()
    for poly in me.polygons:
        poly.use_smooth = True
    uv = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            gx, _gy, gz = verts[me.loops[li].vertex_index]
            uv.data[li].uv = (gx / 2.5, gz / 2.5)
    me.materials.append(mat)
    ob = bpy.data.objects.new("OuterTerrain", me)
    coll.objects.link(ob)
    return ob


def build_skyline_town_a(mat, coll):
    g = Geo()
    # Flat-roof hall with parapet cap + rooftop bulkhead / vent.
    g.box(-16.0, -2.0, 0.0, 11.0, -4.0, 4.0)
    g.box(-16.4, -1.6, 11.0, 11.9, -4.4, 4.4)
    g.box(-13.0, -9.5, 11.9, 14.2, -2.0, 1.5)
    g.box(-6.0, -3.6, 11.9, 13.3, -3.0, -0.8)
    # Gable-roof house with chimney.
    g.box(1.0, 12.0, 0.0, 7.0, -5.0, 5.0)
    g.gable_roof_x(1.0, 12.0, -5.0, 5.0, 7.0, 10.4, ov=0.5)
    g.box(8.5, 9.7, 8.2, 11.9, 2.0, 3.2)
    # Stepped mid-rise block + mast.
    g.box(13.5, 21.5, 0.0, 16.0, -3.5, 3.5)
    g.box(14.5, 20.5, 16.0, 19.5, -2.5, 2.5)
    g.box(17.2, 18.2, 19.5, 21.2, -0.5, 0.5)
    # Water tower: 4 legs + 2 braces + octagonal tank + cone roof.
    tx, tz = -20.5, 0.5
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            lx, lz = tx + sx * 2.1, tz + sz * 2.1
            g.box(lx - 0.45, lx + 0.45, 0.0, 11.5, lz - 0.45, lz + 0.45)
    for by in (4.0, 8.0):
        g.box(tx - 2.6, tx + 2.6, by, by + 0.5, tz - 0.3, tz + 0.3)
    g.frustum(tx, tz, 11.5, 15.7, 2.5, 3.0, sides=8, top_cap=True, bottom_cap=True)
    g.cone(tx, tz, 15.7, 3.4, 18.9, sides=8)
    # Low garage with gable roof.
    g.box(-1.0, 7.0, 0.0, 4.0, 6.5, 10.5)
    g.gable_roof_x(-1.0, 7.0, 6.5, 10.5, 4.0, 5.8, ov=0.3)
    # Low shed behind the hall (south-west) + two distant filler blocks.
    g.box(-14.0, -8.0, 0.0, 4.0, 7.0, 12.0)
    g.gable_roof_x(-14.0, -8.0, 7.0, 12.0, 4.0, 5.7, ov=0.3)
    g.box(22.0, 27.0, 0.0, 9.0, -8.0, -3.0)
    g.box(-9.0, -3.0, 0.0, 6.0, -12.0, -8.0)
    return geo_to_object(g, "Skyline_Town_A", mat, coll, 32.0)


def build_skyline_town_b(mat, coll):
    g = Geo()
    # Sawtooth workshop: body + 3 gable teeth (ridge along z) + 2 vents.
    g.box(-20.0, -2.0, 0.0, 6.5, -3.0, 3.0)
    for k in range(3):
        x0 = -20.0 + k * 6.0
        g.gable_roof_z(x0, x0 + 6.0, -3.0, 3.0, 6.5, 9.8)
    g.box(-18.0, -15.0, 6.5, 8.2, -1.0, 1.0)
    g.box(-10.0, -8.0, 6.5, 7.8, -2.0, 0.5)
    # Brick chimney: 6-sided tapered stack on a plinth.
    g.box(-24.8, -21.2, 0.0, 3.0, 0.2, 3.8)
    g.frustum(-23.0, 2.0, 3.0, 24.0, 1.7, 1.05, sides=6, top_cap=True, bottom_cap=False)
    # Apartment block with parapet, stair bulkhead and external stair tower.
    g.box(-1.0, 17.0, 0.0, 11.0, -5.0, 2.0)
    g.box(-1.4, 17.4, 11.0, 11.7, -5.4, 2.4)
    g.box(2.0, 6.0, 11.7, 14.3, -4.0, -1.5)
    g.box(-0.5, 2.0, 11.7, 12.9, -1.0, 1.0)
    g.box(12.0, 15.4, 0.0, 13.0, 2.0, 3.6)
    # Two gable houses.
    g.box(19.0, 27.0, 0.0, 6.0, -4.0, 2.0)
    g.gable_roof_x(19.0, 27.0, -4.0, 2.0, 6.0, 8.8, ov=0.4)
    g.box(24.0, 25.2, 7.0, 9.8, -0.6, 0.6)
    g.box(28.0, 35.0, 0.0, 5.2, -3.0, 2.5)
    g.gable_roof_x(28.0, 35.0, -3.0, 2.5, 5.2, 7.4, ov=0.35)
    # Square lantern tower behind the workshop + spire.
    g.box(-7.0, -1.5, 0.0, 15.0, -12.0, -6.5)
    g.box(-6.2, -2.3, 15.0, 17.2, -11.2, -7.3)
    g.pyramid(-4.25, -9.25, 17.2, 2.3, 2.3, 22.0)
    # Six-sided silo with conical roof.
    g.frustum(15.0, -8.0, 0.0, 10.0, 2.2, 2.2, sides=6, top_cap=False, bottom_cap=False)
    g.cone(15.0, -8.0, 10.0, 2.4, 12.2, sides=6)
    # Low gable house + low flat shed in front.
    g.box(-16.0, -10.0, 0.0, 4.0, 5.0, 9.0)
    g.gable_roof_x(-16.0, -10.0, 5.0, 9.0, 4.0, 5.6, ov=0.3)
    g.box(9.0, 17.0, 0.0, 3.8, 5.0, 9.0)
    return geo_to_object(g, "Skyline_Town_B", mat, coll, 32.0)


def build_far_tree_a(mat, coll):
    # Layered conifer spire: 4 x 9-sided cone skirts + 5-sided trunk (46 tris).
    g = Geo()
    g.frustum(0.0, 0.0, 0.0, 2.8, 0.34, 0.22, sides=5, rot=0.2, top_cap=False)
    layers = (
        (1.7, 2.75, 4.9),
        (3.5, 2.25, 6.8),
        (5.3, 1.75, 8.7),
        (7.1, 1.15, 10.9),
    )
    for y0, rad, apex in layers:
        g.cone(0.0, 0.0, y0, rad, apex, sides=9, rot=0.17)
    return geo_to_object(g, "FarTree_A", mat, coll, 46.0, uv_scale=0.08)


def build_far_tree_b(mat, coll):
    # Broadleaf double crown: 6-sided trunk + 2 icosa crowns (60 tris).
    g = Geo()
    g.frustum(0.0, 0.0, 0.0, 3.9, 0.42, 0.26, sides=6, rot=0.15, top_cap=False)
    g.icosahedron(0.0, 6.1, 0.0, 3.15, 2.75, 2.85)
    g.icosahedron(1.85, 7.15, 0.55, 1.95, 1.75, 1.85)
    return geo_to_object(g, "FarTree_B", mat, coll, 50.0, uv_scale=0.08)


def build_far_tree_c(mat, coll):
    # Twin-stem poplar: 2 x 4-sided trunks + 2 tall icosa crowns (56 tris).
    g = Geo()
    g.frustum(-1.05, 0.0, 0.0, 3.0, 0.28, 0.2, sides=4, rot=0.2, top_cap=False)
    g.frustum(1.15, 0.45, 0.0, 2.7, 0.26, 0.19, sides=4, rot=0.2, top_cap=False)
    g.icosahedron(-1.05, 6.3, 0.0, 1.85, 4.15, 1.85)
    g.icosahedron(1.15, 5.25, 0.45, 1.60, 3.45, 1.60)
    return geo_to_object(g, "FarTree_C", mat, coll, 50.0, uv_scale=0.08)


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

    coll = bpy.data.collections.new("v1_outer_backdrop_s73")
    scene.collection.children.link(coll)

    m_terrain = make_material(*MAT_TERRAIN)
    m_skyline = make_material(*MAT_SKYLINE)
    m_foliage = make_material(*MAT_FOLIAGE)

    total = 0
    total += report(build_terrain(m_terrain, coll), "S73_BACKDROP_TRIS")
    total += report(build_skyline_town_a(m_skyline, coll), "S73_BACKDROP_TRIS")
    total += report(build_skyline_town_b(m_skyline, coll), "S73_BACKDROP_TRIS")
    total += report(build_far_tree_a(m_foliage, coll), "S73_BACKDROP_TRIS")
    total += report(build_far_tree_b(m_foliage, coll), "S73_BACKDROP_TRIS")
    total += report(build_far_tree_c(m_foliage, coll), "S73_BACKDROP_TRIS")

    print(f"S73_BACKDROP_TRIS_TOTAL {total} meshes={len(coll.objects)}")
    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S73_BACKDROP_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
