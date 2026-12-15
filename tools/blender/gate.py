"""Gate asset builder v2 — 花岗岩校门（刻字 + 折叠铁门 + 程序化贴图）
blender -b -P tools/blender/gate.py
输出：assets/art/gate_campus.glb（内嵌贴图）+ reports/gate-preview-*.png
坐标：Z 向上，门外面朝 -Y（Godot +Z），原点在门中心地面。
"""
import bpy, math, os, random
from mathutils import Euler
import numpy as np

# 仓库根目录按本文件位置推（tools/blender/gate.py → 上两级），不再写死某台机器的用户目录。
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT_GLB = os.path.join(ROOT, "assets", "art", "gate_campus.glb")
TEX_DIR = os.path.join(ROOT, "assets", "art", "gate")
PREVIEW_DIR = os.path.join(ROOT, "reports")
FONTS = [r"C:\Windows\Fonts\STZHONGS.TTF", r"C:\Windows\Fonts\simhei.ttf", r"C:\Windows\Fonts\simkai.ttf"]
PILLAR_X, PW, PILLAR_H = 4.4, 0.95, 4.4


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


# ---------------- 贴图 ----------------
def make_textures():
    rng = np.random.default_rng(11)
    n = 1024

    def smooth(a, k):
        out = a.copy()
        for _ in range(k):
            out = (out + np.roll(out, 1, 0) + np.roll(out, -1, 0) +
                   np.roll(out, 1, 1) + np.roll(out, -1, 1)) / 5.0
        return out

    fine = rng.normal(0, 1, (n, n))
    mottle = smooth(rng.normal(0, 1, (n, n)), 14)
    mottle = (mottle - mottle.min()) / (np.ptp(mottle) + 1e-6)
    streak = smooth(rng.normal(0, 1, (n, 1)).repeat(n, axis=1), 40)
    streak = (streak - streak.min()) / (np.ptp(streak) + 1e-6)
    speck = rng.random((n, n)) > 0.955
    speck = smooth(speck.astype(float), 1)

    # 花岗岩：低频云斑压弱、细晶粒加强（此前 mottle 0.12 读起来像"脏混凝土"）
    base = np.array([0.63, 0.612, 0.585])
    alb = base[None, None, :] + np.stack([fine, fine * .96, fine * .92], -1) * 0.11
    alb += (mottle[..., None] - 0.5) * 0.05
    alb -= (streak[..., None] - 0.5) * 0.04
    alb -= speck[..., None] * 0.22
    alb = np.clip(alb, 0, 1)
    rough = np.clip(0.54 + (mottle - 0.5) * 0.26 + fine * 0.015 + speck * 0.1, 0.28, 0.92)

    h = mottle * 0.85 + smooth(fine, 1) * 0.3 - speck * 0.25
    gy, gx = np.gradient(h)
    k = 2.4
    nx, ny, nz = -gx * k, -gy * k, np.ones_like(h)
    ln = np.sqrt(nx ** 2 + ny ** 2 + nz ** 2)
    nor = np.stack([nx / ln, ny / ln, nz / ln], -1) * 0.5 + 0.5

    m = 512
    rf = rng.normal(0, 1, (m, m))
    rust = smooth(rng.normal(0, 1, (m, m)), 7)
    rust = (rust - rust.min()) / (np.ptp(rust) + 1e-6)
    mask = smooth((rust > 0.60).astype(float), 2)
    ialb = np.zeros((m, m, 3)) + np.array([0.105, 0.105, 0.115])
    ialb = ialb * (1 - mask[..., None]) + np.array([0.33, 0.165, 0.075])[None, None, :] * mask[..., None]
    ialb = np.clip(ialb + rf[..., None] * 0.02, 0, 1)
    irough = np.clip(0.40 + mask * 0.45 + rf * 0.02, 0.2, 0.95)

    os.makedirs(TEX_DIR, exist_ok=True)

    def save(arr, name, non_color=False):
        h_, w_ = arr.shape[:2]
        img = bpy.data.images.new(name, w_, h_, alpha=True)
        rgba = np.ones((h_, w_, 4), dtype=np.float32)
        rgba[..., :3] = arr[..., :3].astype(np.float32)
        img.pixels.foreach_set(rgba.ravel())
        if non_color:
            img.colorspace_settings.name = 'Non-Color'
        path = os.path.join(TEX_DIR, name + ".png")
        img.filepath_raw = path
        img.file_format = 'PNG'
        img.save()
        bpy.data.images.remove(img); loaded = bpy.data.images.load(path, check_existing=False)
        loaded.colorspace_settings.name = 'Non-Color' if non_color else 'sRGB'
        return loaded

    imgs = {
        "stone_alb": save(alb, "granite_albedo"),
        "stone_alb_dark": save(np.clip(alb * 0.62, 0, 1), "granite_albedo_dark"),
        "stone_rough": save(np.repeat(rough[..., None], 3, -1), "granite_rough", True),
        "stone_normal": save(nor, "granite_normal", True),
        "iron_alb": save(ialb, "iron_albedo"),
        "iron_rough": save(np.repeat(irough[..., None], 3, -1), "iron_rough", True),
    }
    print("TEXTURES_OK")
    return imgs


def textured_mat(name, alb, rough, normal=None, metallic=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    bsdf.inputs["Metallic"].default_value = metallic
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = alb; nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    r = nt.nodes.new("ShaderNodeTexImage"); r.image = rough; nt.links.new(r.outputs["Color"], bsdf.inputs["Roughness"])
    if normal:
        nm = nt.nodes.new("ShaderNodeNormalMap")
        tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = normal
        nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def plain_mat(name, base, rough, metallic=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*base, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metallic
    return m


# ---------------- 几何 ----------------
def box(name, size, loc, material, bevel=0.012, seg=2):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        b = o.modifiers.new("bev", 'BEVEL')
        b.width, b.segments, b.limit_method = bevel, seg, 'ANGLE'
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=b.name)
    o.data.materials.append(material)
    o.select_set(False)
    return o


def cyl(name, r, depth, loc, material, verts=10):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, location=loc, vertices=verts)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(material)
    o.select_set(False)
    return o


def cone(name, r, depth, loc, material):
    bpy.ops.mesh.primitive_cone_add(radius1=r, depth=depth, location=loc, vertices=6)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(material)
    o.select_set(False)
    return o


def glyph_obj(ch, size, loc, font, extrude, name):
    cu = bpy.data.curves.new(name, 'FONT')
    cu.body = ch
    cu.size = size
    cu.align_x = 'CENTER'
    cu.align_y = 'CENTER'
    cu.extrude = extrude
    cu.resolution_u = 6
    cu.font = bpy.data.fonts.load(font, check_existing=True)
    ob = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = Euler((math.radians(90), 0, 0), 'XYZ')
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target='MESH')
    return bpy.context.active_object


def carve(panel, body, size, xs, ys, font, front_y, depth, ink_mat):
    ext = 0.05 + depth / 2
    cy = front_y + depth / 2 - 0.05
    gs = [glyph_obj(ch, size, (xs[i], cy, ys[i]), font, ext, f"g{i}") for i, ch in enumerate(body)]
    before = len(panel.data.polygons)
    for g in gs:
        m = panel.modifiers.new("carve", 'BOOLEAN')
        m.object, m.operation, m.solver = g, 'DIFFERENCE', 'EXACT'
        bpy.ops.object.select_all(action='DESELECT')
        panel.select_set(True)
        bpy.context.view_layer.objects.active = panel
        bpy.ops.object.modifier_apply(modifier=m.name)
    for g in gs:
        bpy.data.objects.remove(g, do_unlink=True)
    print("  carve", panel.name, before, "->", len(panel.data.polygons))
    inks = []
    if ink_mat:
        for i, ch in enumerate(body):
            g = glyph_obj(ch, size * 0.96, (xs[i], front_y + 0.014, ys[i]), font, 0.004, f"ink{i}")
            g.data.materials.append(ink_mat)
            inks.append(g)
    return inks


def join(objs, name):
    objs = [o for o in objs if o]
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = bpy.context.active_object
    ob.name = name
    ob.select_set(False)
    return ob


def uv_project(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    bpy.ops.object.mode_set(mode='OBJECT')
    obj.select_set(False)


def build():
    tex = make_textures()
    stone = textured_mat("Granite", tex["stone_alb"], tex["stone_rough"], tex["stone_normal"])
    stoneDark = textured_mat("GraniteDark", tex["stone_alb_dark"], tex["stone_rough"], tex["stone_normal"])
    ink = plain_mat("CarvedInk", (0.09, 0.088, 0.085), 0.9)
    iron = textured_mat("GateIron", tex["iron_alb"], tex["iron_rough"], metallic=0.75)
    font = next(f for f in FONTS if os.path.exists(f))

    parts, inks, shafts = [], [], []
    for s in (-1, 1):
        x = s * PILLAR_X
        shaft = box(f"Shaft{s}", (PW, PW, PILLAR_H - 0.44), (x, 0, 0.44 + (PILLAR_H - 0.44) / 2), stone, 0.022)
        shafts.append(shaft)
        parts += [box(f"PlinthA{s}", (1.32, 1.32, 0.14), (x, 0, 0.07), stoneDark, 0.02),
                  box(f"PlinthB{s}", (1.12, 1.12, 0.30), (x, 0, 0.29), stoneDark, 0.02),
                  # 柱身腰线：两道浅凹带（花岗岩分格，纯几何不靠贴图）
                  box(f"Band{s}A", (PW + 0.05, PW + 0.05, 0.075), (x, 0, 1.06), stoneDark, 0.010),
                  box(f"Band{s}B", (PW + 0.05, PW + 0.05, 0.075), (x, 0, 3.42), stoneDark, 0.010),
                  shaft,
                  # 柱帽下滴水槽：给柱头一道真实阴影线，远看才有石构层次
                  box(f"Drip{s}", (1.06, 1.06, 0.028), (x, 0, PILLAR_H - 0.02), stoneDark, 0.006),
                  box(f"CapA{s}", (1.18, 1.18, 0.10), (x, 0, PILLAR_H + 0.05), stoneDark, 0.014),
                  box(f"CapB{s}", (1.02, 1.02, 0.07), (x, 0, PILLAR_H + 0.135), stoneDark, 0.010)]

    LW = 9.9
    lintel = box("Lintel", (LW, 0.72, 0.50), (0, 0, 3.92), stone, 0.024)
    parts += [lintel,
              box("LintelCap", (LW + 0.16, 0.82, 0.08), (0, 0, 4.21), stoneDark, 0.012),
              box("LintelSill", (LW + 0.06, 0.78, 0.05), (0, 0, 3.66), stoneDark, 0.008)]

    # WO-04：参考图门楣没有横排校名，只有右柱竖排「第一中学」。
    # 横梁保留为素石过梁，不再刻字，避免与右柱重复。
    body = ""
    spr = 0.90
    xs = [(i - 1.5) * spr for i in range(4)]
    inks += carve(lintel, body, 0.50, xs, [3.92] * 4, font, -0.36, 0.12, ink)

    # 柱面直接刻字（不再加凸起面板）；右柱按参考图改「第一中学」，深度加深到 0.10。
    # P0-06（2026-12-14）：左柱原刻「住校手记」——那是作品名，不是校名，读者会把
    # 门楣当游戏标题。改刻校训「求实」（与设定圣经 §4.1 一致）。
    for i, (s, body_v) in enumerate(((-1, "求实"), (1, "第一中学"))):
        if len(body_v) == 4:
            ys = [3.40 - j * 0.56 for j in range(4)]
        else:
            # 两个字的校训在四字柱位上居中，避免顶在上沿
            ys = [2.87, 2.25]
        inks += carve(shafts[i], body_v, 0.38, [s * PILLAR_X] * len(body_v), ys, font, -0.475, 0.10, ink)

    stone_obj = join(parts, "GateStone")
    uv_project(stone_obj)

    # 铁门扇：半开 50°，两侧都朝校内张开（此前 96°/84° 折成近乎侧棱，正面几乎看不见）
    leaves = []
    for s in (-1, 1):
        mx = 1 if s < 0 else -1          # 右扇镜像到 -X，两扇都从门柱向门洞中心伸
        lp = [box(f"hinge{s}", (0.12, 0.12, 2.62), (0.02 * mx, 0, 1.36), iron, 0.006)]
        for z, th in ((2.55, 0.075), (1.48, 0.060), (0.34, 0.085)):
            lp.append(box(f"rail{s}{z}", (3.86, 0.065, th), (1.95 * mx, 0, z), iron, 0.004))
        for k in range(12):
            bx = 0.22 + k * (3.52 / 11.0)
            lp.append(cyl(f"bar{s}{k}", 0.038, 2.18, (bx * mx, 0, 1.44), iron))
            lp.append(cone(f"tip{s}{k}", 0.058, 0.16, (bx * mx, 0, 2.62), iron))
        leaf = join(lp, f"Leaf{s}")
        leaf.location = (s * (PILLAR_X - 0.16), 0.06, 0)
        # 左扇 +50°、右扇 -50°（各自从门柱朝校内张开）
        leaf.rotation_euler = Euler((0, 0, math.radians(50 * mx)), 'XYZ')
        leaves.append(leaf)
    iron_obj = join(leaves, "GateIron")
    uv_project(iron_obj)

    inks_obj = join(inks, "GateGlyphs")

    bpy.ops.object.select_all(action='SELECT')
    os.makedirs(os.path.dirname(OUT_GLB), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=OUT_GLB, export_format='GLB', use_selection=True,
                              export_apply=True, export_yup=True, export_materials='EXPORT')
    for o in (stone_obj, iron_obj, inks_obj):
        o.data.calc_loop_triangles()
    print("EXPORTED", os.path.getsize(OUT_GLB), "TRIS",
          sum(len(o.data.loop_triangles) for o in (stone_obj, iron_obj, inks_obj)))


def render_preview():
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = 40
    sc.render.resolution_x, sc.render.resolution_y = 1100, 680
    w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.07, 0.09, 0.13, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 1.5
    bpy.ops.mesh.primitive_plane_add(size=60)
    bpy.context.active_object.data.materials.append(plain_mat("Ground", (0.26, 0.255, 0.25), 0.8))
    sun = bpy.data.lights.new("S", 'SUN'); sun.energy = 3.0
    sun.angle, sun.color = math.radians(2.5), (1.0, 0.68, 0.45)
    so = bpy.data.objects.new("S", sun); sc.collection.objects.link(so)
    so.rotation_euler = Euler((math.radians(60), 0, math.radians(30)), 'XYZ')
    fill = bpy.data.lights.new("F", 'AREA'); fill.energy, fill.size = 90, 10
    fo = bpy.data.objects.new("F", fill); sc.collection.objects.link(fo)
    fo.location = (-7, -9, 5); fo.rotation_euler = Euler((math.radians(62), 0, math.radians(-40)), 'XYZ')
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("C")); cam.data.lens = 42
    sc.collection.objects.link(cam); sc.camera = cam
    for name, (loc, rot) in {
        "gate-preview-front": ((-1.6, -13.0, 1.8), (math.radians(88), 0, math.radians(-4))),
        "gate-preview-close": ((1.2, -4.6, 1.8), (math.radians(86), 0, math.radians(16)),
        )}.items():
        cam.location, cam.rotation_euler = loc, Euler(rot, 'XYZ')
        sc.render.filepath = os.path.join(PREVIEW_DIR, name + ".png")
        bpy.ops.render.render(write_still=True)
        print("RENDER", sc.render.filepath)


if __name__ == "__main__":
    reset()
    build()
    # 预览渲染（Cycles）只在显式要求时跑：引擎内取证已取代它，且轻薄本上很慢
    if os.environ.get("GATE_PREVIEW") == "1":
        render_preview()





