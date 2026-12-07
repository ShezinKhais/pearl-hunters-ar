"""Reef and shore life for Pearl Hunters, built headless in Blender: three branching (Acropora-style) corals, a table
coral, a sea anemone whose tentacles sway in the SwimLit shader, and a sooty gull with wings that flap from the shoulder.
Exported as FBX (+ painted PNGs) to Assets/PearlHunters/Models/Reef/. Sizes match the meshes they replace.
Usage: blender -b --factory-startup --python reef.py -- <models_dir> <preview_dir>"""
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bkit import *
import numpy as np

OUT = os.path.join(sys.argv[sys.argv.index("--") + 1], "Reef")
os.makedirs(OUT, exist_ok=True)

def save_png(name, rgb):
    h, w, _ = rgb.shape
    img = bpy.data.images.new(name, w, h)
    px = np.ones((h, w, 4), dtype=np.float32); px[..., :3] = np.clip(rgb, 0, 1)
    img.pixels = px.ravel(); img.filepath_raw = os.path.join(OUT, name + ".png"); img.file_format = 'PNG'; img.save()

def hexrgb(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def mix(a, b, t): t = np.asarray(t)[..., None]; return a * (1 - t) + b * t
def s01(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)

def set_uv(o, fn):
    me = o.data
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    for p in me.polygons:
        for li in p.loop_indices:
            uv[li].uv = fn(me.vertices[me.loops[li].vertex_index].co)

def tapered_tube(name, pts, radii, sides=6):
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'
    sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
    for i, (p, r) in enumerate(zip(pts, radii)):
        sp.points[i].co = (*p, 1); sp.points[i].radius = r
    cu.bevel_depth = 1.0; cu.bevel_resolution = max(0, sides // 2 - 2); cu.use_fill_caps = True
    o = bpy.data.objects.new(name, cu); bpy.context.scene.collection.objects.link(o)
    activate(o); bpy.ops.object.convert(target='MESH')
    o = bpy.context.view_layer.objects.active
    for p in o.data.polygons: p.use_smooth = True
    return o

# ===================================================================================================== branching coral
def branch_coral(seed, height, spread, depth=4):
    rnd = random.Random(seed)
    parts = []
    def grow(base, direction, length, radius, level):
        pts, radii = [base], [radius]
        d = Vector(direction).normalized()
        p = Vector(base)
        n = 3
        for i in range(1, n + 1):
            d = (d + Vector((rnd.uniform(-0.25, 0.25), rnd.uniform(-0.25, 0.25), 0.18))).normalized()
            p = p + d * (length / n)
            pts.append(tuple(p)); radii.append(radius * (1 - 0.22 * i / n))
        parts.append(tapered_tube("Br", pts, radii, sides=5))
        # a rounded growing tip, a touch paler (the texture brightens toward the top)
        parts.append(sphere("Tip", tuple(p), radii[-1] * 1.15, seg=6, rings=4))
        if level < depth:
            kids = rnd.choice((2, 3, 3))
            for k in range(kids):
                a = 2 * math.pi * k / kids + rnd.uniform(-0.6, 0.6)
                nd = (d * 0.6 + Vector((math.cos(a), math.sin(a), 0)) * spread).normalized()
                grow(tuple(p), nd, length * rnd.uniform(0.62, 0.78), radii[-1] * 0.9, level + 1)
    trunks = 3 + seed % 2
    for k in range(trunks):
        a = 2 * math.pi * k / trunks
        grow((math.cos(a) * 0.04, math.sin(a) * 0.04, 0.0), (math.cos(a) * 0.45, math.sin(a) * 0.45, 1.0), height * 0.3, 0.032, 1)
    o = join(parts, "BranchCoral")
    _t = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if _t > 1000:                                       # ~38 of these on the reef: keep each one light (Quest)
        d = o.modifiers.new("Budget", 'DECIMATE'); d.ratio = 1000.0 / _t; apply_mods(o)
    top = max(v.co.z for v in o.data.vertices)
    set_uv(o, lambda c: (0.5 + 0.4 * math.sin(c.x * 40 + c.y * 31), c.z / max(top, 1e-3)))
    return o

def branch_texture():
    """v: base (0) .. tips (1). Darker, browner at the base, pale bright tips, dotted with polyps."""
    w, h = 64, 256
    v_, u_ = np.mgrid[0:h, 0:w].astype(float)
    v_ /= (h - 1); u_ /= (w - 1)
    tone = mix(np.full(3, 0.55), np.full(3, 1.0), s01(v_ * 1.3))            # tinted by the material colour
    polyps = s01((np.sin(u_ * 50) * np.sin(v_ * 220) - 0.55) * 4) * 0.25
    col = tone * (1 - polyps[..., None]) + polyps[..., None] * 1.0
    return col

# ===================================================================================================== table coral
def table_coral():
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    NA, NR = 28, 5
    R = 0.5
    rings = []
    for j in range(NR + 1):
        r = R * (j / NR) ** 0.9
        ring = []
        for i in range(NA):
            a = 2 * math.pi * i / NA
            rim = 1 + 0.07 * math.sin(a * 7) + 0.04 * math.sin(a * 13 + 1)
            rr = r * rim
            z = 0.3 + 0.03 * (j / NR) ** 2 - 0.05 * (j / NR) ** 4 + 0.012 * math.sin(a * 9) * (j / NR)
            ring.append(bm.verts.new((math.cos(a) * rr, math.sin(a) * rr, z)))
        rings.append(ring)
    top_c = bm.verts.new((0, 0, 0.3))
    under = [[bm.verts.new((v.co.x * 0.97, v.co.y * 0.97, v.co.z - 0.025 - 0.02 * (1 - j / NR))) for v in ring] for j, ring in enumerate(rings)]
    for i in range(NA):
        bm.faces.new((top_c, rings[0][i], rings[0][(i + 1) % NA]))
    for j in range(NR):
        for i in range(NA):
            bm.faces.new((rings[j][i], rings[j + 1][i], rings[j + 1][(i + 1) % NA], rings[j][(i + 1) % NA]))
            bm.faces.new((under[j][(i + 1) % NA], under[j + 1][(i + 1) % NA], under[j + 1][i], under[j][i]))
    for i in range(NA):
        bm.faces.new((rings[NR][i], under[NR][i], under[NR][(i + 1) % NA], rings[NR][(i + 1) % NA]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = obj("TableTop", bm)
    stalk = lathe("TableStalk", [(0.0005, 0.0), (0.09, 0.0), (0.06, 0.08), (0.05, 0.2), (0.08, 0.28), (0.0005, 0.29)], seg=14)
    o = join([o, stalk], "TableCoral")
    set_uv(o, lambda c: (c.x + 0.5, c.y + 0.5))
    return o

def table_texture():
    n = 256
    v_, u_ = np.mgrid[0:n, 0:n] / (n - 1)
    x, y = u_ - 0.5, v_ - 0.5
    r, a = np.hypot(x, y) * 2, np.arctan2(y, x)
    radial = s01((np.sin(a * 60 + r * 8) - 0.3) * 2) * 0.25
    col = mix(hexrgb("#9C8A5A"), hexrgb("#D8C89A"), s01(r * 1.2))
    col = col * (1 - radial[..., None] * 0.5)
    col = mix(col, hexrgb("#E9E0C2"), s01((r - 0.85) / 0.15))          # pale growing rim
    return col

# ===================================================================================================== anemone
def anemone(seed):
    rnd = random.Random(seed)
    column = lathe("Column", [(0.0005, 0.0), (0.09, 0.0), (0.08, 0.04), (0.075, 0.07), (0.1, 0.085), (0.0005, 0.09)], seg=18)
    parts = [column]
    for k in range(34):
        a = rnd.uniform(0, 2 * math.pi); rr = math.sqrt(rnd.uniform(0.05, 1)) * 0.085
        base = Vector((math.cos(a) * rr, math.sin(a) * rr, 0.085))
        out = Vector((math.cos(a), math.sin(a), 0)) * (0.3 + rr * 4)
        L = rnd.uniform(0.07, 0.12)
        pts = [tuple(base + (out * 0.5 * t * t + Vector((0, 0, 1)) * t) * L) for t in (0, 0.35, 0.7, 1.0)]
        parts.append(tapered_tube("Tent", pts, [0.008, 0.007, 0.0055, 0.004]))
    o = join(parts, "Anemone")
    _t = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if _t > 800:                                        # nine of them: keep each light
        d = o.modifiers.new("Budget", 'DECIMATE'); d.ratio = 800.0 / _t; apply_mods(o)
    set_uv(o, lambda c: (0.5, min(1.0, c.z / 0.2)))
    return o

def anemone_texture():
    w, h = 32, 128
    v_ = np.mgrid[0:h, 0:w][0] / (h - 1)
    col = mix(hexrgb("#8A4B3C"), hexrgb("#F2B6C8"), s01((v_ - 0.35) / 0.2))
    col = mix(col, hexrgb("#FFF2F6"), s01((v_ - 0.85) / 0.12))           # glowing white tentacle tips
    return col

# ===================================================================================================== gull
def gull():
    # body: a smooth, slightly fusiform body with a head and a hooked yellow bill. Faces -Y (Unity +Z).
    body = sphere("GBody", (0, 0.02, 0), 1.0, s=(0.055, 0.2, 0.06), seg=18, rings=10)
    head = sphere("GHead", (0, -0.17, 0.035), 1.0, s=(0.04, 0.05, 0.042), seg=14, rings=8)
    bill = sphere("GBill", (0, -0.225, 0.028), 1.0, s=(0.011, 0.035, 0.012), seg=8, rings=5)
    tail = sphere("GTail", (0, 0.22, 0.005), 1.0, s=(0.05, 0.06, 0.008), seg=10, rings=5)
    eyes = [sphere("GEye", (s * 0.03, -0.185, 0.048), 0.006, seg=6, rings=4) for s in (-1, 1)]
    b = join([body, head, tail] + eyes + [bill], "GullBody")
    set_uv(b, lambda c: (c.y + 0.5, c.z * 4 + 0.5))
    # wing (right one; Unity mirrors it for the left): pivot at the shoulder, spanning -X (Unity +X)
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    N = 10; rows = []
    for i in range(N + 1):
        t = i / N
        x = -0.5 * t
        lead = -0.06 + 0.03 * t - 0.05 * t ** 3                    # leading edge sweeps back at the tip
        chord = 0.15 * (1 - 0.55 * t ** 1.4)
        z = 0.03 * math.sin(math.pi * t) - 0.02 * t ** 2             # a soft gull-wing bend
        rows.append([bm.verts.new((x, lead, z + 0.004)), bm.verts.new((x, lead + chord, z)), bm.verts.new((x, lead + chord * 0.4, z - 0.004))])
    for i in range(N):
        for k in range(3):
            f = bm.faces.new((rows[i][k], rows[i][(k + 1) % 3], rows[i + 1][(k + 1) % 3], rows[i + 1][k]))
            for l in f.loops: l[uvl].uv = (-l.vert.co.x / 0.5, (l.vert.co.y + 0.07) / 0.2)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    w = obj("GullWing", bm)
    return b, w

def gull_textures():
    n = 128
    v_, u_ = np.mgrid[0:n, 0:n] / (n - 1)
    # body (side projection: u = tail..head, v = belly..back): white with a grey back, black eye, yellow bill
    col = mix(np.full(3, 0.95), hexrgb("#9AA3AA"), s01((v_ - 0.62) / 0.1))
    col = np.where((u_ < 0.29)[..., None], mix(col, hexrgb("#F2C230"), s01((0.29 - u_) / 0.01)), col)
    save_png("Gull_Body", col)
    # wing (u = shoulder..tip, v = leading..trailing edge): grey mantle, black tips with white mirrors, white trailing edge
    col = np.tile(hexrgb("#9AA3AA"), (n, n, 1))
    col = mix(col, hexrgb("#15171A"), s01((u_ - 0.72) / 0.06))
    mirror = s01((0.04 - np.hypot(u_ - 0.9, (v_ - 0.55) * 0.6)) / 0.01)
    col = mix(col, np.full(3, 0.97), mirror)
    col = mix(col, np.full(3, 0.97), s01((v_ - 0.82) / 0.06) * (u_ < 0.75))
    save_png("Gull_Wing", col)

# ===================================================================================================== run
reset()
for i, (h, sp) in enumerate(((0.7, 0.55), (0.92, 0.75), (0.94, 0.6))):
    o = branch_coral(20 + i, h, sp)
    o.name = "BranchCoral%d" % i; o.data.name = o.name
    o.location = (i * 0.9, 0, 0)
    print("BRANCH", i, "tris", tris([o.name]), "height", round(max(v.co.z for v in o.data.vertices), 2))
save_png("BranchCoral", branch_texture())
preview("rf_branch.png", None, (0.9, 0, 0.45), 3.2, elev=12, azim=-20)
for i in range(3):
    o = bpy.data.objects["BranchCoral%d" % i]; o.location = (0, 0, 0)
    export(os.path.join(OUT, "BranchCoral%d.fbx" % i), {o.name})

reset()
t = table_coral(); save_png("TableCoral", table_texture())
print("TABLE tris", tris([t.name]))
preview("rf_table.png", None, (0, 0, 0.2), 1.6, elev=30, azim=-30)
export(os.path.join(OUT, "TableCoral.fbx"), {t.name})

reset()
a = anemone(4); save_png("Anemone", anemone_texture())
print("ANEMONE tris", tris([a.name]))
preview("rf_anemone.png", None, (0, 0, 0.1), 0.6, elev=30, azim=-30)
export(os.path.join(OUT, "Anemone.fbx"), {a.name})

reset()
b, w = gull(); gull_textures()
print("GULL tris", tris([b.name, w.name]))
preview("rf_gull.png", None, (-0.2, 0, 0), 1.3, elev=40, azim=-30)
export(os.path.join(OUT, "Gull.fbx"), {b.name, w.name})
print("REEF DONE")
