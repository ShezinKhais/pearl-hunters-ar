"""Gulf sea life for Pearl Hunters, built headless in Blender: five reef fish, a green turtle, a blue-spotted
stingray and a dugong. Each is a clean low-poly game model (a few hundred to a few thousand triangles) with a
painted texture generated here, exported as FBX + PNG to Assets/PearlHunters/Models/Wildlife/.

Fish are 1 unit long (snout at -Y, Unity +Z; tail at +Y) so FishSchool can scale them; their bodies flex in Unity
through the SwimLit shader. The turtle's flippers are separate objects pivoting at the shoulder (CreatureSwim flaps
them); the ray's wings and the dugong's fluke move in the shader.
Usage: blender -b --factory-startup --python wildlife.py -- <out_dir> <preview_dir>"""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bkit import *
import numpy as np

OUT = os.path.join(sys.argv[sys.argv.index("--") + 1], "Wildlife")
os.makedirs(OUT, exist_ok=True)

def smooth01(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def hexrgb(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def mix(a, b, t): t = np.asarray(t)[..., None]; return a * (1 - t) + b * t

def save_png(name, rgb):
    """rgb: HxWx3 float array in sRGB, row 0 = bottom (v = 0)."""
    h, w, _ = rgb.shape
    img = bpy.data.images.new(name, w, h)
    px = np.ones((h, w, 4), dtype=np.float32); px[..., :3] = np.clip(rgb, 0, 1)
    img.pixels = px.ravel()
    img.filepath_raw = os.path.join(OUT, name + ".png"); img.file_format = 'PNG'; img.save()
    return img

def mesh_from(name, verts, faces, uvs=None):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
    if uvs is not None:
        ul = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            for li in poly.loop_indices:
                ul.data[li].uv = uvs[me.loops[li].vertex_index]
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    for p in me.polygons: p.use_smooth = True
    return o

# ===================================================================================================== FISH
# t: 0 at the snout .. 1 at the tail tip. y = t - 0.5. Body ends at the peduncle (TP), the caudal fin fills the rest.
TP = 0.80
FISH = {
    # name: body height, width, where the body is deepest, peduncle height, tail shape, fin heights (dorsal, anal),
    #       dorsal span, pectoral length
    "Hammour":  dict(H=0.30, W=0.16, peak=0.38, ped=0.10, tail="round", dors=0.10, anal=0.07, dspan=(0.28, 0.78), pect=0.11),
    "Snapper":  dict(H=0.30, W=0.12, peak=0.40, ped=0.07, tail="fork",  dors=0.09, anal=0.07, dspan=(0.30, 0.76), pect=0.12),
    "Surgeon":  dict(H=0.50, W=0.09, peak=0.42, ped=0.07, tail="lunate", dors=0.08, anal=0.08, dspan=(0.22, 0.80), pect=0.11),
    "Trevally": dict(H=0.38, W=0.10, peak=0.40, ped=0.045, tail="fork", dors=0.12, anal=0.09, dspan=(0.40, 0.78), pect=0.16),
    "Sardine":  dict(H=0.20, W=0.09, peak=0.42, ped=0.05, tail="fork",  dors=0.07, anal=0.03, dspan=(0.42, 0.56), pect=0.07),
}

def body_h(sp, t):
    H, peak, ped = sp["H"] / 2, sp["peak"], sp["ped"] / 2
    if t <= peak: return H * math.sin(math.pi / 2 * min(1, t / peak)) ** 0.55
    u = min(1.0, (t - peak) / (TP - peak))
    return ped + (H - ped) * math.cos(math.pi / 2 * u) ** 1.25

def body_w(sp, t):
    W = sp["W"] / 2
    return max(0.004, W * (body_h(sp, t) / (sp["H"] / 2)) ** 0.85 * (1 - 0.25 * t))

def zc(sp, t):      # the belly is a touch fuller than the back
    return -0.06 * body_h(sp, t)

def build_fish(name, sp):
    verts, faces, uvs = [], [], []
    def V(p):
        verts.append(Vector(p)); uvs.append((p[1] + 0.5, p[2] + 0.5)); return len(verts) - 1   # side projection
    NS, NR = 20, 14
    rings = []
    for i in range(NS + 1):
        t = 0.015 + (TP - 0.015) * (i / NS) ** 1.0
        h, w, c = body_h(sp, t), body_w(sp, t), zc(sp, t)
        ring = []
        for k in range(NR):
            a = 2 * math.pi * k / NR
            x = math.sin(a) * w
            z = c + math.cos(a) * h * (1.0 if math.cos(a) > 0 else 0.92)
            ring.append(V((x, t - 0.5, z)))
        rings.append(ring)
    snout = V((0, -0.5, zc(sp, 0.0) + 0.01))
    for k in range(NR): faces.append((snout, rings[0][(k + 1) % NR], rings[0][k]))
    for i in range(NS):
        for k in range(NR):
            faces.append((rings[i][k], rings[i][(k + 1) % NR], rings[i + 1][(k + 1) % NR], rings[i + 1][k]))
    tailc = V((0, TP - 0.5 + 0.01, zc(sp, TP)))
    for k in range(NR): faces.append((rings[-1][k], rings[-1][(k + 1) % NR], tailc))

    def fin_strip(base, tips):
        b = [V(p) for p in base]; tp = [V(p) for p in tips]
        for i in range(len(b) - 1): faces.append((b[i], b[i + 1], tp[i + 1], tp[i]))

    # dorsal and anal fins: a strip along the back / belly
    d0, d1 = sp["dspan"]
    base, tips = [], []
    for k in range(9):
        t = d0 + (d1 - d0) * k / 8
        top = zc(sp, t) + body_h(sp, t) * 0.97
        hgt = sp["dors"] * (math.sin(math.pi * min(1, (k / 8) * 1.1)) ** 0.6) * (1.25 - 0.5 * k / 8)
        base.append((0, t - 0.5, top - 0.01)); tips.append((0, t - 0.5 + 0.03, top + hgt))
    fin_strip(base, tips)
    base, tips = [], []
    a0, a1 = 0.55, 0.76
    for k in range(7):
        t = a0 + (a1 - a0) * k / 6
        bot = zc(sp, t) - body_h(sp, t) * 0.9
        hgt = sp["anal"] * math.sin(math.pi * min(1, (k / 6) * 1.1)) ** 0.6
        base.append((0, t - 0.5, bot + 0.01)); tips.append((0, t - 0.5 + 0.025, bot - hgt))
    fin_strip(tips, base)
    # caudal fin
    tz = max(0.13, sp["H"] * 0.42)
    root_t = TP - 0.02
    rc = zc(sp, root_t); rh = body_h(sp, root_t)
    base = [(0, root_t - 0.5, rc + rh * (1 - 2 * k / 10)) for k in range(11)]
    tips = []
    for k in range(11):
        s = 1 - 2 * k / 10               # +1 top lobe .. -1 bottom lobe
        if sp["tail"] == "round":
            y = 0.5 - 0.06 * s * s; z = rc + s * tz * 0.75
        elif sp["tail"] == "lunate":
            y = 0.47 + 0.03 * abs(s) ** 3 - 0.06 * (1 - abs(s)); z = rc + s * tz
        else:                            # forked
            y = 0.5 - 0.09 * (1 - abs(s)) ** 1.5; z = rc + s * tz
        tips.append((0, y, z))
    fin_strip(base, tips)
    # pectoral fins: one each side, swept back and a little down
    for s in (-1, 1):
        t0 = 0.24
        c = zc(sp, t0) - body_h(sp, t0) * 0.15
        x0 = body_w(sp, t0) * 0.95 * s
        base = [(x0, t0 - 0.5 + 0.0, c + 0.03), (x0, t0 - 0.5 + 0.005, c - 0.03)]
        L = sp["pect"]
        tips = [(x0 + s * L * 0.35, t0 - 0.5 + L * 0.9, c + 0.0), (x0 + s * L * 0.3, t0 - 0.5 + L * 0.7, c - 0.05)]
        fin_strip(base, tips)
    o = mesh_from("Fish_" + name, verts, faces, uvs)
    return o

def fish_texture(name, sp, size=512):
    """Side-view painting: u = snout..tail, v = bottom..top (matches the side projection of the mesh)."""
    v_, u_ = np.mgrid[0:size, 0:size] / (size - 1)
    t = u_; z = v_ - 0.5
    hh = np.vectorize(lambda tt: body_h(sp, min(max(tt, 0.0), TP)))(t[0])[None, :]
    cc = np.vectorize(lambda tt: zc(sp, min(max(tt, 0.0), TP)))(t[0])[None, :]
    rel = (z - cc) / np.maximum(hh, 1e-3)              # -1 belly .. +1 back
    fin = (np.abs(rel) > 1.02) | (t > TP)
    rng = np.random.default_rng(7)
    def spots(scale, r, jitter=0.35, seed=0):
        g = np.random.default_rng(seed)
        cu, cv = u_ * scale, v_ * scale * 1.0
        iu, iv = np.floor(cu), np.floor(cv)
        off = g.random((int(scale) + 2, int(scale) + 2, 2)) * jitter
        ou = off[iu.astype(int) % off.shape[0], iv.astype(int) % off.shape[1], 0]
        ov = off[iu.astype(int) % off.shape[0], iv.astype(int) % off.shape[1], 1]
        d = np.hypot(cu - iu - 0.5 - ou + jitter / 2, cv - iv - 0.5 - ov + jitter / 2)
        return smooth01((r - d) / 0.06)
    eye_t, eye_z = 0.1 + (0.02 if name == "Surgeon" else 0), None
    if name == "Hammour":
        back, belly, finc = hexrgb("#6B5A3C"), hexrgb("#C9B48E"), hexrgb("#5C4A30")
        col = mix(belly, back, smooth01(rel * 0.8 + 0.5))
        sp_ = spots(26, 0.17, seed=1)
        col = mix(col, hexrgb("#C2662E"), sp_ * 0.9)
        bands = smooth01((np.sin(t * 28 + rel * 1.5) - 0.6) * 3) * (rel > -0.4) * 0.3
        col = mix(col, hexrgb("#3D3020"), bands)
    elif name == "Snapper":
        back, belly = hexrgb("#9AA7B0"), hexrgb("#EEF0EC")
        col = mix(belly, back, smooth01(rel * 0.9 + 0.5))
        stripe = smooth01((0.11 - np.abs(rel - 0.05)) / 0.04)
        col = mix(col, hexrgb("#F2C230"), stripe)
        col = mix(col, hexrgb("#E8C64A"), smooth01((rel - 0.55) / 0.2) * 0.5)
        finc = hexrgb("#F0C238")
    elif name == "Surgeon":
        back, belly = hexrgb("#1E4FA8"), hexrgb("#2B66C4")
        col = mix(belly, back, smooth01(rel * 0.7 + 0.5))
        lines = smooth01((np.abs(np.sin(rel * 9 + np.sin(t * 7) * 0.8)) - 0.85) * 8)
        col = mix(col, hexrgb("#0F2A66"), lines * 0.6)
        finc = hexrgb("#1A3F8F")
        col = np.where((t > TP - 0.06)[..., None], hexrgb("#F4C72C"), col)   # yellow tail
    elif name == "Trevally":
        back, belly = hexrgb("#5E7E8E"), hexrgb("#E4ECEE")
        col = mix(belly, back, smooth01(rel * 1.1 + 0.4))
        col = mix(col, hexrgb("#24333B"), smooth01((0.05 - np.hypot((t - 0.24) * 2.2, rel - 0.45)) / 0.02))   # gill spot
        finc = hexrgb("#D9B85A")
    else:  # Sardine
        back, belly = hexrgb("#2F6F7A"), hexrgb("#E6EEF0")
        col = mix(belly, back, smooth01(rel * 1.6 + 0.2))
        dots = smooth01((0.025 - np.hypot((np.mod(t, 0.07) - 0.035) * 3, rel - 0.25)) / 0.01) * (t > 0.25) * (t < 0.7)
        col = mix(col, hexrgb("#1D3940"), dots)
        finc = hexrgb("#BFCFD2")
    # fins: translucent-looking: the fin colour with soft rays
    rays = 0.85 + 0.15 * np.sin(v_ * 260)
    col = np.where(fin[..., None], finc * rays[..., None], col)
    # gill line and eye
    gill = smooth01((0.012 - np.abs(t - (0.2 + 0.03 * rel ** 2))) / 0.006) * (np.abs(rel) < 0.8) * (~fin)
    col = mix(col, col * 0.55, gill)
    ez = cc[0, int(eye_t * (size - 1))] + body_h(sp, eye_t) * 0.35
    de = np.hypot((t - eye_t) * 1.0, (z - ez) * 1.0)
    er = 0.022 if name != "Sardine" else 0.018
    col = mix(col, hexrgb("#E8D9A0"), smooth01((er - de) / 0.004))
    col = mix(col, hexrgb("#0B0B0B"), smooth01((er * 0.62 - de) / 0.004))
    col = mix(col, hexrgb("#FFFFFF"), smooth01((er * 0.18 - np.hypot(t - eye_t + 0.006, z - ez - 0.006)) / 0.003))
    return col

def build_and_export_fish():
    names = []
    for name, sp in FISH.items():
        reset()
        o = build_fish(name, sp)
        # Quest budget: up to ~110 fish swim at once, and the sardines are only 12 cm long
        budget = 300 if name == "Sardine" else 520
        _t = sum(len(p.vertices) - 2 for p in o.data.polygons)
        if _t > budget:
            d = o.modifiers.new("Budget", 'DECIMATE'); d.ratio = budget / _t; d.use_symmetry = True; d.symmetry_axis = 'X'; apply_mods(o)
        save_png("Fish_" + name, fish_texture(name, sp))
        m = bpy.data.materials.new("Fish_" + name); o.data.materials.append(m)
        print("FISH", name, "tris", sum(len(p.vertices) - 2 for p in o.data.polygons))
        export(os.path.join(OUT, "Fish_" + name + ".fbx"), {o.name})
        names.append(name)
    return names

# ===================================================================================================== TURTLE
# built by seaturtle.py (scute shell, lofted head with eyes, airfoil flippers)
import seaturtle

# ===================================================================================================== STINGRAY
def build_ray():
    reset()
    verts, faces, uvs = [], [], []
    NU, NV = 40, 10
    R_X, R_Y = 0.32, 0.27
    rings = []
    for j in range(1, NV + 1):
        r = j / NV
        ring = []
        for i in range(NU):
            a = 2 * math.pi * i / NU
            s = 1.0 - 0.12 * max(0.0, -math.cos(a)) ** 4          # blunt nose
            x, y = math.sin(a) * R_X * r * s, -math.cos(a) * R_Y * r * s
            z = 0.055 * (1 - r ** 1.8) ** 0.9 + 0.002
            verts.append(Vector((x, y, z))); uvs.append((x / (2 * R_X) * 0.5 + 0.25, y / (2 * R_Y) + 0.5)); ring.append(len(verts) - 1)
        rings.append(ring)
    top = len(verts); verts.append(Vector((0, 0, 0.057))); uvs.append((0.25, 0.5))
    for i in range(NU): faces.append((top, rings[0][(i + 1) % NU], rings[0][i])[::-1])
    for j in range(NV - 1):
        for i in range(NU):
            faces.append((rings[j][i], rings[j][(i + 1) % NU], rings[j + 1][(i + 1) % NU], rings[j + 1][i])[::-1])
    # underside: a flatter shell mapped to the right half of the texture
    brings = []
    for j in range(NV, 0, -1):
        r = j / NV
        ring = []
        for i in range(NU):
            a = 2 * math.pi * i / NU
            s = 1.0 - 0.12 * max(0.0, -math.cos(a)) ** 4
            x, y = math.sin(a) * R_X * r * s, -math.cos(a) * R_Y * r * s
            z = -0.018 * (1 - r ** 2) + 0.0
            verts.append(Vector((x, y, z))); uvs.append((x / (2 * R_X) * 0.5 + 0.75, y / (2 * R_Y) + 0.5)); ring.append(len(verts) - 1)
        brings.append(ring)
    for i in range(NU): faces.append((rings[-1][i], rings[-1][(i + 1) % NU], brings[0][(i + 1) % NU], brings[0][i])[::-1])
    for j in range(len(brings) - 1):
        for i in range(NU):
            faces.append((brings[j][i], brings[j][(i + 1) % NU], brings[j + 1][(i + 1) % NU], brings[j + 1][i])[::-1])
    bc = len(verts); verts.append(Vector((0, 0, -0.019))); uvs.append((0.75, 0.5))
    for i in range(NU): faces.append((brings[-1][i], brings[-1][(i + 1) % NU], bc)[::-1])
    body = mesh_from("Ray", verts, faces, uvs)
    bm = bmesh.new(); bm.from_mesh(body.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(body.data); bm.free()
    tailp = [(0, 0.25, 0.01), (0, 0.4, 0.012), (0, 0.55, 0.008), (0.005, 0.7, 0.004)]
    tail = tube("RayTail", tailp, 0.018, 0.003, res=1)
    for s in (-1, 1):
        sphere("RayEye", (s * 0.05, -0.12, 0.05), 0.012, seg=8, rings=5)
    eyes = [o for o in bpy.context.scene.objects if o.name.startswith("RayEye")]
    for o in [tail] + eyes:
        if not o.data.uv_layers: o.data.uv_layers.new(name="UVMap")
        for l in o.data.uv_layers[0].data: l.uv = (0.12, 0.85) if o.name.startswith("RayTail") else (0.02, 0.02)   # tail: body brown; eyes: the dark corner
    ray = join([body, tail] + eyes, "Ray")
    size = 512
    v_, u_ = np.mgrid[0:size, 0:size] / (size - 1)
    g = np.random.default_rng(5)
    col = np.tile(hexrgb("#6B5A3E"), (size, size, 1))
    cx = (u_ - 0.25) * 2; cy = (v_ - 0.5)
    col = mix(col, hexrgb("#7F6A46"), smooth01(1 - np.hypot(cx * 1.2, cy * 1.6) * 2) * 0.5)
    for _ in range(70):                                                   # electric-blue spots
        px, py = g.random() * 0.5, g.random()
        r = 0.006 + g.random() * 0.007
        d = np.hypot((u_ - px) * 2, v_ - py)
        col = mix(col, hexrgb("#3FA9E8"), smooth01((r - d) / 0.003) * (u_ < 0.5))
    col = np.where((u_ >= 0.5)[..., None], hexrgb("#EDEBE4"), col)
    col[:12, :12] = hexrgb("#151210")
    save_png("Ray", col)
    ray.data.materials.append(bpy.data.materials.new("Ray"))
    print("RAY tris", tris([ray.name]))
    preview("wl_ray.png", None, (0, 0.15, 0), 1.6, elev=45, azim=-30)
    export(os.path.join(OUT, "Ray.fbx"), {ray.name})

# ===================================================================================================== DUGONG
# built by dugong.py (spindle body, downturned muzzle disc, paddle flippers, crescent fluke)
import dugong

# ===================================================================================================== run
names = build_and_export_fish()
# fish line-up preview
reset()
for i, (name, sp) in enumerate(FISH.items()):
    o = build_fish(name, sp); o.location = (0, 0, i * 0.6)
    COL[o.name.split("_")[0]] = (0.6, 0.6, 0.6, 1)
preview("wl_fish.png", None, (0, 0, 1.2), 3.6, elev=0, azim=-90, lens=50, res=(900, 1200))
seaturtle.build_turtle("wl_turtle.png")
build_ray()
dugong.build_dugong("wl_dugong.png")
print("WILDLIFE DONE", OUT)
