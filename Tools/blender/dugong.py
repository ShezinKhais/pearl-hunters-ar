"""A detailed dugong (Dugong dugon, bagarat al-bahr) for Pearl Hunters, built headless in Blender.

One mesh "Dugong" (Unity: drawn with SwimLit mode 3, so the fluke beats up and down behind the hips), head at -Y,
about 2.6 m nose to fluke tips. Spindle body lofted from superellipse sections; the head ends in the broad,
downturned muzzle disc dugongs graze seagrass with; small eyes; paddle flippers set low on the chest; a wide
crescent fluke with pointed tips and a central notch, thin like a whale's. Skin: grey-brown back fading to a pale
belly, mottled, with the pale scars dugongs carry, and a darker bristled muzzle.

Usage: blender -b --factory-startup --python dugong.py -- <out_dir> <preview_dir>"""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bkit import *
from seaturtle import loft, mesh_from, save_png, smooth01, hexrgb, mix, voronoi_cells, OUT_DIR
import numpy as np

# stations TAIL FIRST so the open end the loft caps is the nose: (y, half width, top, bottom, centre z, power)
BODY = [
    (1.02, 0.05, 0.035, 0.035, 0.0, 2.5),
    (0.95, 0.07, 0.055, 0.05, 0.0, 2.5),
    (0.82, 0.105, 0.09, 0.08, 0.0, 2.4),     # tail stock
    (0.65, 0.165, 0.15, 0.13, 0.01, 2.3),
    (0.45, 0.245, 0.22, 0.19, 0.015, 2.2),
    (0.20, 0.31, 0.28, 0.25, 0.02, 2.2),
    (-0.10, 0.33, 0.30, 0.27, 0.02, 2.2),    # broadest, just behind the flippers
    (-0.40, 0.30, 0.27, 0.25, 0.02, 2.2),
    (-0.65, 0.23, 0.21, 0.19, 0.01, 2.2),
    (-0.82, 0.175, 0.165, 0.145, 0.0, 2.2),  # where the head begins (no real neck)
    (-0.93, 0.16, 0.15, 0.13, -0.015, 2.3),
    (-1.02, 0.15, 0.13, 0.11, -0.04, 2.4),
    (-1.09, 0.145, 0.10, 0.09, -0.075, 2.6), # the muzzle bends down...
    (-1.14, 0.13, 0.075, 0.07, -0.105, 2.7), # ...into a broad, flat-fronted disc
    (-1.175, 0.105, 0.05, 0.05, -0.125, 2.6),
    (-1.19, 0.06, 0.03, 0.03, -0.135, 2.2),
]
Y_TAIL, Y_NOSE = BODY[0][0], BODY[-1][0]

def body_uv(j, i, th):
    y = BODY[min(j, len(BODY) - 1)][0]
    return (th / (2 * math.pi), 0.02 + 0.96 * (Y_TAIL - y) / (Y_TAIL - Y_NOSE))   # u: 0 top, .5 belly; v: tail..nose

def build_body():
    v, f, uv, corner = loft(BODY, 32, body_uv)
    o = mesh_from("Body", v, f, uv, corner)
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    return o

def build_fluke():
    """Crescent fluke: swept-back leading edge, pointed tips, a notch in the middle of the trailing edge."""
    NS, NC = 33, 7
    verts, faces, uvs = [], [], []
    top, bot = [], []
    for i in range(NS):
        s = i / (NS - 1) * 2 - 1
        a = abs(s)
        le = 0.99 + 0.26 * a ** 1.6
        chord = 0.21 * (1 - a ** 2.4) ** 0.65 + 0.004
        notch = 0.055 * math.exp(-(s / 0.09) ** 2)
        te = le + max(0.01, chord - notch)
        thick = 0.032 * (1 - a) ** 1.2 + 0.003
        tr, br = [], []
        for k in range(NC):
            c = k / (NC - 1)                                   # 0 leading edge .. 1 trailing edge
            y = le + (te - le) * c
            h = thick * (1.3 * math.sqrt(c) - 1.3 * c + 0.15) * (1 - c * 0.7)
            x = s * 0.42
            verts.append(Vector((x, y, h))); uvs.append((0.02 + 0.06 * c, 0.02 + 0.2 * (s + 1) / 2)); tr.append(len(verts) - 1)
            verts.append(Vector((x, y, -h * 0.8))); uvs.append((0.42 + 0.06 * c, 0.02 + 0.2 * (s + 1) / 2)); br.append(len(verts) - 1)
        top.append(tr); bot.append(br)
    for i in range(NS - 1):
        for k in range(NC - 1):
            faces.append((top[i][k], top[i + 1][k], top[i + 1][k + 1], top[i][k + 1]))
            faces.append((bot[i][k + 1], bot[i + 1][k + 1], bot[i + 1][k], bot[i][k]))
        faces.append((top[i][0], bot[i][0], bot[i + 1][0], top[i + 1][0]))            # rounded leading edge
        faces.append((top[i + 1][-1], bot[i + 1][-1], bot[i][-1], top[i][-1]))       # thin trailing edge
    o = mesh_from("Fluke", verts, faces, uvs)
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    return o

def build_flipper(side):
    """A paddle flipper lofted along its span, set low on the chest, swept back and angled down."""
    N, S = 10, 10
    verts, faces, uvs = [], [], []
    rows = []
    for i in range(N + 1):
        t = i / N
        chord = 0.12 * math.sin(math.pi * (0.18 + 0.82 * t)) ** 0.6 + 0.012
        thick = 0.03 * (1 - t) + 0.007
        ring = []
        for k in range(S):
            phi = 2 * math.pi * k / S
            y = -math.cos(phi) * chord * 0.5
            z = math.sin(phi) * thick * 0.5 * (1.0 if math.sin(phi) > 0 else 0.8)
            verts.append(Vector((t * 0.3, y, z))); uvs.append((0.1 + 0.05 * t, 0.3 + 0.1 * k / S)); ring.append(len(verts) - 1)
        rows.append(ring)
    for i in range(N):
        for k in range(S):
            faces.append((rows[i][k], rows[i][(k + 1) % S], rows[i + 1][(k + 1) % S], rows[i + 1][k]))
    tip = len(verts); verts.append(Vector((0.305, 0, 0))); uvs.append((0.15, 0.35))
    for k in range(S): faces.append((rows[N][k], rows[N][(k + 1) % S], tip))
    o = mesh_from("Flipper", verts, faces, uvs)
    # span out along +X, then droop down (about Y) and sweep back toward the tail (+Y, about Z); mirror for the left
    m = Matrix.Translation((0.2, -0.6, -0.17)) @ Matrix.Rotation(math.radians(35), 4, 'Z') @ Matrix.Rotation(math.radians(32), 4, 'Y')
    if side < 0: m = Matrix.Scale(-1, 4, Vector((1, 0, 0))) @ m
    o.data.transform(m)
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    return o

def skin_texture(size=1024):
    v_, u_ = np.mgrid[0:size, 0:size] / (size - 1)
    th = u_ * 2 * np.pi                                   # 0 top .. pi belly
    belly = smooth01((-np.cos(th) - 0.05) / 0.7)
    yb = Y_TAIL - (v_ - 0.02) / 0.96 * (Y_TAIL - Y_NOSE)  # body y for this texel
    g = np.random.default_rng(4)
    mott = np.zeros_like(u_)
    for f, a in ((6, 0.5), (14, 0.3), (40, 0.2)):
        ph = g.random(4) * 6.28
        mott += a * (np.sin(u_ * f * 2 * np.pi + ph[0] + np.sin(v_ * f * 1.7 + ph[1]) * 1.5) * np.sin(v_ * f * 2.3 + ph[2]) * 0.5 + 0.5)
    back = mix(hexrgb("#6F675E"), hexrgb("#8C8378"), mott)
    col = mix(back, hexrgb("#D3C7B5"), belly * 0.9)
    # scars: thin pale lines from seagrass grazing and rivals' tusks, mostly on the back
    for _ in range(26):
        px, py = g.random(), g.random() * 0.8 + 0.1; ang = g.random() * 3.14; ln = 0.01 + g.random() * 0.035
        d = np.abs((u_ - px) * math.sin(ang) - (v_ - py) * math.cos(ang)); al = np.abs((u_ - px) * math.cos(ang) + (v_ - py) * math.sin(ang))
        col = mix(col, hexrgb("#A89E92"), smooth01((0.0016 - d) / 0.0012) * (al < ln) * 0.45 * (1 - belly * 0.7))
    # muzzle: darker, with bristles on the downturned disc
    muzzle = smooth01((-1.06 - yb) / 0.06)
    col = mix(col, hexrgb("#564B42"), muzzle * 0.7)
    d1, d2, _ = voronoi_cells(u_ * 90, v_ * 220, 64, 3, 0.8)
    bristle = (1 - smooth01(d1 / 0.18)) * muzzle * smooth01((np.cos(th) * -1 + 0.3) / 0.6)
    col = mix(col, hexrgb("#211A15"), bristle * 0.85)
    col[:12, 250:270] = hexrgb("#0E0B09")                  # eye texel, on the tail stub where the fluke hides it
    return col

def build_dugong(preview_name="wl_dugong.png"):
    reset()
    body = build_body()
    fluke = build_fluke()
    flips = [build_flipper(s) for s in (-1, 1)]
    eyes = []
    for s in (-1, 1):
        e = sphere("DEye", (s * 0.135, -0.985, 0.03), 0.016, seg=10, rings=6)
        if not e.data.uv_layers: e.data.uv_layers.new(name="UVMap")
        for l in e.data.uv_layers[0].data: l.uv = (0.254, 0.004)
        eyes.append(e)
    dug = join([body, fluke] + flips + eyes, "Dugong")
    img = save_png("Dugong", skin_texture())
    m = bpy.data.materials.new("Dugong"); m.use_nodes = True
    tex = m.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = img
    m.node_tree.links.new(tex.outputs["Color"], m.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    dug.data.materials.append(m)
    print("DUGONG tris", tris([dug.name]))
    scn = bpy.context.scene
    if scn.world is None: scn.world = bpy.data.worlds.new("W")
    scn.render.engine = 'BLENDER_WORKBENCH'
    sh = scn.display.shading; sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_cavity = True
    for nm, (elev, azim, dist, tgt) in {preview_name: (18, -55, 3.6, (0, 0.05, 0)),
                                        preview_name.replace(".png", "_head.png"): (5, -25, 1.3, (0, -0.95, -0.05))}.items():
        scn.render.resolution_x, scn.render.resolution_y = (1000, 700)
        cd = bpy.data.cameras.new("C"); cd.lens = 50
        cam = bpy.data.objects.new("C", cd); scn.collection.objects.link(cam); scn.camera = cam
        a, e = math.radians(azim), math.radians(elev)
        cam.location = Vector(tgt) + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * dist
        cam.rotation_euler = (Vector(tgt) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scn.render.filepath = os.path.join(PREVIEW, nm)
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(cam, do_unlink=True)
    export(os.path.join(OUT_DIR, "Dugong.fbx"), {dug.name})

if __name__ == "__main__":
    build_dugong()
    print("DUGONG DONE")
