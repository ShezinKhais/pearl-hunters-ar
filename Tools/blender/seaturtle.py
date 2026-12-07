"""A detailed green sea turtle (Chelonia mydas) for Pearl Hunters, built headless in Blender.

Parts (names Unity relies on): Shell (carapace + plastron, Turtle_Shell texture), Skin (head, neck, eyes, tail,
Turtle_Skin texture) and FlipperF/B L/R, separate objects whose origins sit at the shoulder/hip so CreatureSwim can
flap them. Head at -Y, up +Z, shell about 0.92 long.

The carapace carries the real scute layout (nuchal, 5 vertebrals, 4 pairs of costals, a ring of marginals with a
serrated rear edge); each scute is slightly domed with a groove at its seams, and painted olive-brown with the amber
streaks that radiate from each scute's growth centre. The head is lofted (blunt snout, brow, jaw line) with eyes, and
covered in large pale-edged plates; the flippers are airfoil paddles with a pale trailing margin and a claw.

Usage: blender -b --factory-startup --python seaturtle.py -- <out_dir> <preview_dir>"""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bkit import *
import numpy as np

OUT_DIR = os.path.join(sys.argv[sys.argv.index("--") + 1], "Wildlife")
os.makedirs(OUT_DIR, exist_ok=True)

def smooth01(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def hexrgb(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def mix(a, b, t): t = np.asarray(t, dtype=float)[..., None]; return a * (1 - t) + b * t

def save_png(name, rgb):
    h, w, _ = rgb.shape
    img = bpy.data.images.new(name, w, h)
    px = np.ones((h, w, 4), dtype=np.float32); px[..., :3] = np.clip(rgb, 0, 1)
    img.pixels = px.ravel()
    img.filepath_raw = os.path.join(OUT_DIR, name + ".png"); img.file_format = 'PNG'; img.save()
    return img

def mesh_from(name, verts, faces, uvs, corner_uvs=None):
    """uvs per vertex; corner_uvs (optional) per face corner, for faces that cross a UV seam."""
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
    ul = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        cu = corner_uvs.get(poly.index) if corner_uvs else None
        for k, li in enumerate(poly.loop_indices):
            ul.data[li].uv = cu[k] if cu else uvs[me.loops[li].vertex_index]
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    for p in me.polygons: p.use_smooth = True
    return o

# ------------------------------------------------------------------------------------------------ shell layout
L, Wd, Ht = 0.46, 0.36, 0.105           # half length, half width, dome height
NMARG = 24                             # marginal scutes round the rim (12 a side)
MRING = 0.84                           # where the marginal ring begins (fraction of the outline radius)

def outline(a):
    """Radius scale of the shell outline at polar angle a (0 = front/head, pi = rear)."""
    y = -np.cos(a)                     # -1 front .. +1 rear
    s = 1.0 - 0.24 * np.maximum(0.0, y) ** 2 + 0.05 * np.maximum(0.0, -y) ** 3
    s = s - 0.06 * np.maximum(0.0, -y) ** 8               # the nuchal notch over the neck
    # serrated rear edge: each rear marginal ends in a small point
    k = (a / (2 * np.pi) * NMARG) % 1.0
    notch = np.exp(-((k - 0.5) ** 2) / 0.02)            # mid-scute bulges, seams pull in
    return s * (1.0 + 0.035 * smooth01((y - 0.2) / 0.5) * (notch - 0.5))

# inner scutes (normalised X across, Y along; -Y is the head end): 5 vertebrals and 4 costal pairs.
# Each seed carries a stretch so the vertebrals stay narrow and the costals broad; growth centres sit at the back.
INNER = [(0.0, -0.60, 1.55, 1.0), (0.0, -0.28, 1.55, 1.0), (0.0, 0.03, 1.55, 1.0), (0.0, 0.33, 1.55, 1.0), (0.0, 0.62, 1.6, 1.0)]
for sx in (-1, 1):
    for sy in (-0.40, -0.10, 0.20, 0.48):
        INNER.append((sx * 0.56, sy, 1.0, 1.0))

def scute_field(X, Y):
    """For normalised shell coords: (seam distance in metres, scute id, local polar angle and radius from the
    scute's growth centre). Works on numpy arrays."""
    a = np.arctan2(X, -Y)                                  # 0 at the head
    a = np.where(a < 0, a + 2 * np.pi, a)
    rr = np.hypot(X, Y) / np.maximum(outline(a), 1e-3)     # 0 centre .. 1 rim
    # inner voronoi
    d1 = np.full(X.shape, 9.0); d2 = np.full(X.shape, 9.0); idx = np.zeros(X.shape, dtype=int)
    for i, (sx, sy, ax, ay) in enumerate(INNER):
        d = np.hypot((X - sx) * ax, (Y - sy) * ay)
        closer = d < d1
        d2 = np.where(closer, d1, np.minimum(d2, d)); idx = np.where(closer, i, idx); d1 = np.minimum(d1, d)
    seam_inner = (d2 - d1) * 0.5 * Wd
    # marginal ring
    k = a / (2 * np.pi) * NMARG
    seam_marg_ang = np.abs((k % 1.0) - 0.5)
    seam_marg_ang = (0.5 - seam_marg_ang) * (2 * np.pi / NMARG) * Wd * rr
    in_marg = rr > MRING
    seam_ring = np.abs(rr - MRING) * Wd
    seam = np.where(in_marg, np.minimum(seam_marg_ang, seam_ring), np.minimum(seam_inner, seam_ring))
    sid = np.where(in_marg, 100 + np.floor(k).astype(int), idx)
    # growth centre: towards the back of each scute
    gx = np.zeros(X.shape); gy = np.zeros(X.shape)
    for i, (sx, sy, ax, ay) in enumerate(INNER):
        m = idx == i
        gx = np.where(m, sx, gx); gy = np.where(m, sy + 0.12, gy)
    mid = (np.floor(k) + 0.5) / NMARG * 2 * np.pi
    gx = np.where(in_marg, np.sin(mid) * 1.02, gx); gy = np.where(in_marg, -np.cos(mid) * 1.02, gy)
    ga = np.arctan2(X - gx, Y - gy); gr = np.hypot(X - gx, Y - gy)
    return seam, sid, ga, gr, rr

def dome(rr):
    return Ht * np.clip(1 - rr ** 2.3, 0, 1) ** 0.5

# ------------------------------------------------------------------------------------------------ build
def build_shell():
    NU, NV = 72, 22
    verts, faces, uvs = [], [], []
    def top_uv(x, y): return (x / (2 * Wd * 1.1) * 0.5 + 0.25, y / (2 * L * 1.1) + 0.5)
    # centre vertex + rings
    rows = [[0]]
    verts.append(Vector((0, 0, Ht + 0.015))); uvs.append(top_uv(0, 0))
    A = np.array([2 * np.pi * i / NU for i in range(NU)])
    for j in range(1, NV + 1):
        r = (j / NV) ** 0.85
        s = outline(A)
        X = np.sin(A) * r * s; Y = -np.cos(A) * r * s
        seam, sid, ga, gr, rr = scute_field(X, Y)
        z = dome(rr) + 0.015
        z = z + 0.006 * smooth01(seam / 0.035) - 0.0035 * (1 - smooth01(seam / 0.006))   # domed scutes, grooved seams
        z = z + 0.012 * np.exp(-(X / 0.12) ** 2) * (1 - rr ** 2)                         # a faint medial keel
        ring = []
        for i in range(NU):
            x, y = X[i] * Wd, Y[i] * L
            verts.append(Vector((x, y, z[i]))); uvs.append(top_uv(x, y)); ring.append(len(verts) - 1)
        rows.append(ring)
    for i in range(NU):
        faces.append((0, rows[1][(i + 1) % NU], rows[1][i])[::-1])
    def band(Ar, Br):
        for i in range(NU):
            faces.append((Ar[i], Ar[(i + 1) % NU], Br[(i + 1) % NU], Br[i])[::-1])
    for j in range(1, NV): band(rows[j], rows[j + 1])
    # the rim curls under (a thin lip), then the flatter plastron, mapped to the right half of the texture
    s = outline(A)
    lip = []
    for i in range(NU):
        x, y = np.sin(A[i]) * Wd * s[i] * 0.985, -np.cos(A[i]) * L * s[i] * 0.985
        verts.append(Vector((x, y, -0.004))); uvs.append(top_uv(x * 1.01, y * 1.01)); lip.append(len(verts) - 1)
    band(rows[NV], lip)
    PV = 6; prow = [lip]
    for j in range(PV, -1, -1):
        r = j / PV * 0.9
        ring = []
        for i in range(NU):
            x, y = np.sin(A[i]) * Wd * r * s[i], -np.cos(A[i]) * L * r * s[i]
            z = -0.012 - 0.04 * (1 - (r / 0.9) ** 2) ** 0.5
            verts.append(Vector((x, y, z))); uvs.append((x / (2 * Wd) * 0.5 + 0.75, y / (2 * L) + 0.5)); ring.append(len(verts) - 1)
        if j == 0: ring = [ring[0]] * NU
        prow.append(ring)
    for j in range(len(prow) - 1):
        for i in range(NU):
            q = (prow[j][i], prow[j][(i + 1) % NU], prow[j + 1][(i + 1) % NU], prow[j + 1][i])
            if len(set(q)) >= 3: faces.append(tuple(dict.fromkeys(q[::-1])))
    o = mesh_from("Shell", verts, faces, uvs)
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free()
    return o

def loft(stations, nseg, uv_of, close_end=True):
    """stations: list of (y, half-width, top, bottom, zc, power); a superellipse ring at each."""
    verts, faces, uvs = [], [], []
    rings = []
    for j, (y, hw, zt, zb, zc, pw) in enumerate(stations):
        ring = []
        for i in range(nseg):
            th = 2 * math.pi * i / nseg                     # 0 = top, pi = bottom
            c, s_ = math.cos(th), math.sin(th)
            ex = 2 / pw
            x = hw * math.copysign(abs(s_) ** ex, s_)
            zz = (zt if c >= 0 else zb) * math.copysign(abs(c) ** ex, c)
            verts.append(Vector((x, y, zc + zz))); uvs.append(uv_of(j, i, th)); ring.append(len(verts) - 1)
        rings.append(ring)
    corner = {}
    for j in range(len(rings) - 1):
        for i in range(nseg):
            if i == nseg - 1:   # the face that closes the ring: give its far corners the u = end-of-strip value
                u_end = uv_of(j, nseg, 2 * math.pi)[0]
                corner[len(faces)] = [uvs[rings[j][i]], (u_end, uvs[rings[j][0]][1]), (u_end, uvs[rings[j + 1][0]][1]), uvs[rings[j + 1][i]]]
            faces.append((rings[j][i], rings[j][(i + 1) % nseg], rings[j + 1][(i + 1) % nseg], rings[j + 1][i]))
    if close_end:
        y, hw, zt, zb, zc, pw = stations[-1]
        tip = len(verts); verts.append(Vector((0, y - 0.006 if y < 0 else y + 0.006, zc))); uvs.append(uv_of(len(stations) - 1, 0, 0))
        for i in range(nseg): faces.append((rings[-1][i], rings[-1][(i + 1) % nseg], tip))
    return verts, faces, uvs, corner

# Skin atlas: u 0..0.5 head and neck plates, u 0.5..1 flipper and tail scales, the top-right corner is the eye.
HEAD_ST = [  # y, half width, top, bottom, centre z, superellipse power: short, blunt green-turtle head
    (-0.30, 0.080, 0.050, 0.048, 0.010, 2.4),
    (-0.38, 0.072, 0.047, 0.045, 0.012, 2.4),
    (-0.43, 0.064, 0.044, 0.042, 0.014, 2.3),
    (-0.47, 0.062, 0.045, 0.040, 0.017, 2.3),
    (-0.50, 0.068, 0.054, 0.041, 0.023, 2.6),
    (-0.535, 0.073, 0.063, 0.042, 0.029, 2.8),
    (-0.57, 0.072, 0.066, 0.042, 0.031, 2.9),
    (-0.60, 0.066, 0.062, 0.040, 0.031, 2.8),
    (-0.625, 0.055, 0.054, 0.036, 0.029, 2.6),
    (-0.643, 0.040, 0.043, 0.031, 0.027, 2.4),
    (-0.655, 0.024, 0.030, 0.024, 0.025, 2.2),
    (-0.661, 0.010, 0.014, 0.012, 0.024, 2.0),
]
HEAD_V0, HEAD_V1 = -0.30, -0.667

def head_uv(j, i, th):
    y = HEAD_ST[min(j, len(HEAD_ST) - 1)][0]
    return (th / (2 * math.pi) * 0.5, 0.02 + 0.96 * (y - HEAD_V0) / (HEAD_V1 - HEAD_V0))

EYE_UV = (0.97, 0.97)

def build_skin():
    nseg = 20
    v, f, uv, cuv = loft(HEAD_ST, nseg, head_uv)
    # neck folds: pull the neck rings in and out a little
    for k, p in enumerate(v):
        if -0.49 < p.y < -0.36:
            w = 1 + 0.06 * math.sin((p.y + 0.36) * 2 * math.pi / 0.035)
            p.x *= w; p.z = 0.014 + (p.z - 0.014) * w
    head = mesh_from("Skin_Head", v, f, uv, cuv)
    parts = [head]
    # eyes in shallow sockets, a heavy brow above each
    for sx in (-1, 1):
        e = sphere("Skin_Eye" + str(sx), (sx * 0.066, -0.566, 0.050), 1.0, s=(0.013, 0.017, 0.015), seg=12, rings=8)
        me = e.data; ul = me.uv_layers.new(name="UVMap")
        for li in range(len(me.loops)): ul.data[li].uv = EYE_UV
        parts.append(e)
        b = sphere("Skin_Brow" + str(sx), (sx * 0.058, -0.568, 0.066), 1.0, s=(0.02, 0.022, 0.006), seg=10, rings=6)
        me = b.data; ul = me.uv_layers.new(name="UVMap")
        for li, loop in enumerate(me.loops):
            co = me.vertices[loop.vertex_index].co
            ul.data[li].uv = (0.06 + co.x * 0.3, 0.02 + 0.96 * (co.y - HEAD_V0) / (HEAD_V1 - HEAD_V0))
        parts.append(b)
    # tail: a short tapering cone under the rear of the shell
    tail_st = [(0.36, 0.045, 0.022, 0.020, -0.010, 2.2), (0.42, 0.036, 0.018, 0.016, -0.014, 2.1),
               (0.47, 0.022, 0.012, 0.011, -0.018, 2.0), (0.51, 0.008, 0.006, 0.006, -0.022, 2.0)]
    v, f, uv, _ = loft(tail_st, 14, lambda j, i, th: (0.52 + 0.1 * th / (2 * math.pi), 0.9 + 0.02 * j))
    for fc in range(len(f)): f[fc] = f[fc][::-1]
    parts.append(mesh_from("Skin_Tail", v, f, uv))
    skin = join(parts, "Skin")
    bm = bmesh.new(); bm.from_mesh(skin.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(skin.data); bm.free()
    return skin

def build_flipper(name, root, length, chord, sweep, droop, curl, claw=True):
    """An airfoil paddle along +X from the shoulder: thick rounded leading edge (toward -Y), thin trailing edge."""
    N, S = 11, 10
    verts, faces, uvs = [], [], []
    rows = []
    for i in range(N + 1):
        t = i / N
        c = Vector((length * t, length * sweep * t ** 1.5, -droop * t ** 1.2 + curl * math.sin(math.pi * t) * 0.3))
        ch = chord * (0.62 + 0.55 * math.sin(math.pi * min(1.0, t * 1.15)) ** 0.9) * (1 - 0.85 * t ** 4) + 0.006
        th = (0.034 * (1 - t) ** 1.3 + 0.004)
        ring = []
        for k in range(S):
            phi = 2 * math.pi * k / S                          # 0 leading edge, pi trailing edge
            s = (1 - math.cos(phi)) / 2                        # 0 at LE .. 1 at TE along the chord
            yy = -ch * 0.3 + ch * s
            half = th * (1.2 * math.sqrt(max(s, 0)) - 1.0 * s + 0.0) * 1.2 + 0.0015
            zz = half if math.sin(phi) >= 0 else -half * 0.7
            p = c + Vector((0, yy, zz))
            verts.append(p)
            top = math.sin(phi) >= 0
            uvs.append((0.52 + 0.46 * t, (0.04 + 0.4 * s) if top else (0.46 + 0.4 * s)))
            ring.append(len(verts) - 1)
        rows.append(ring)
    corner = {}
    for i in range(N):
        for k in range(S):
            if k == S - 1:   # closes the section at the leading edge: bottom strip continues to its own LE value
                corner[len(faces)] = [uvs[rows[i][k]], (uvs[rows[i][0]][0], 0.46), (uvs[rows[i + 1][0]][0], 0.46), uvs[rows[i + 1][k]]]
            faces.append((rows[i][k], rows[i][(k + 1) % S], rows[i + 1][(k + 1) % S], rows[i + 1][k]))
    tip = len(verts); verts.append(Vector((length * 1.01, length * sweep, -droop))); uvs.append((0.98, 0.3))
    for k in range(S): faces.append((rows[N][k], rows[N][(k + 1) % S], tip))
    base = len(verts); verts.append(Vector((-0.01, -chord * 0.0, 0))); uvs.append((0.52, 0.3))
    for k in range(S): faces.append((rows[0][(k + 1) % S], rows[0][k], base))
    o = mesh_from(name, verts, faces, uvs, corner)
    parts = [o]
    if claw:
        t = 0.42
        c = Vector((length * t, length * sweep * t ** 1.5 - chord * 0.3, -droop * t ** 1.2 + 0.004))
        cl = sphere(name + "_Claw", tuple(c), 1.0, s=(0.012, 0.007, 0.004), seg=8, rings=5)
        me = cl.data; ul = me.uv_layers.new(name="UVMap")
        for li in range(len(me.loops)): ul.data[li].uv = (0.6, 0.98)
        parts.append(cl)
    o = join(parts, name)
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    o.location = root
    return o

# ------------------------------------------------------------------------------------------------ textures
def voronoi_cells(cu, cv, n, seed, jitter=1.0):
    g = np.random.default_rng(seed)
    pts = 0.5 + (g.random((n, n, 2)) - 0.5) * jitter
    iu, iv = np.floor(cu).astype(int), np.floor(cv).astype(int)
    dmin = np.full(cu.shape, 9.0); dsec = np.full(cu.shape, 9.0); cid = np.zeros(cu.shape)
    for du in (-1, 0, 1):
        for dv in (-1, 0, 1):
            pu = (iu + du) % n; pv = (iv + dv) % n
            d = np.hypot(cu - (iu + du + pts[pu, pv, 0]), cv - (iv + dv + pts[pu, pv, 1]))
            closer = d < dmin
            dsec = np.where(closer, dmin, np.minimum(dsec, d)); cid = np.where(closer, pu * 131 + pv * 17, cid); dmin = np.minimum(dmin, d)
    return dmin, dsec, cid

def hash01(x): return (np.sin(x * 12.9898 + 78.233) * 43758.5453) % 1.0

def shell_texture(size=1024):
    v_, u_ = np.mgrid[0:size, 0:size] / (size - 1)
    g = np.random.default_rng(7)
    # carapace (left half): back to shell coordinates
    x = (u_ - 0.25) / 0.5 * 2 * Wd * 1.1; y = (v_ - 0.5) * 2 * L * 1.1
    X, Y = x / Wd, y / L
    seam, sid, ga, gr, rr = scute_field(X, Y)
    tone = hash01(sid.astype(float))
    wob = np.sin(X * 23 + Y * 7) * 0.6 + np.sin(Y * 31 - X * 11) * 0.4
    streak = np.sin(ga * (5 + 3 * tone) + np.sin(ga * 3 + sid) * 1.6 + gr * 9 + wob) * 0.5 + 0.5
    streak = smooth01((streak - 0.3) / 0.6) * (0.55 + 0.45 * np.sin(ga * 2.3 + sid * 1.7) ** 2)
    rings = np.sin(gr * 95) * 0.5 + 0.5
    base = mix(hexrgb("#3C2C17"), hexrgb("#5D4523"), tone)
    col = mix(base, hexrgb("#8A6630"), streak * smooth01(gr / 0.12) * 0.6)
    col = mix(col, hexrgb("#B88E44"), streak * smooth01((gr - 0.14) / 0.2) * 0.3)
    col = col * (0.9 + 0.1 * rings)[..., None]
    col = mix(col, hexrgb("#6E7A4A"), 0.18 * smooth01((rr - 0.5) / 0.5))                      # olive cast toward the rim
    col = mix(col, hexrgb("#1A130B"), 1 - smooth01((seam - 0.0012) / 0.004))                  # seams
    col = mix(col, hexrgb("#D2B270"), 0.35 * (1 - smooth01((seam - 0.004) / 0.004)) * smooth01((seam - 0.0015) / 0.002))   # worn seam edges
    col = col * (0.94 + 0.06 * g.random(col.shape[:2]))[..., None]
    # plastron (right half): creamy yellow with its paired scutes
    px = (u_ - 0.75) / 0.5 * 2 * Wd; py = (v_ - 0.5) * 2 * L
    plast = hexrgb("#E8D49A") * (0.93 + 0.07 * np.sin(py * 60))[..., None]
    pseam = np.minimum(np.abs(px) / 0.004, 1.0)
    for yy in (-0.28, -0.12, 0.05, 0.22):
        pseam = np.minimum(pseam, np.abs(py - yy) / 0.004)
    plast = mix(plast, hexrgb("#9C8656"), 1 - smooth01(pseam))
    col = np.where((u_ > 0.5)[..., None], plast, col)
    return col

def skin_texture(size=1024):
    v_, u_ = np.mgrid[0:size, 0:size] / (size - 1)
    # head and neck (left half): u = angle round the head (0 top, 0.25 right, 0.5 bottom...), v along the head
    th = u_ / 0.5 * 2 * np.pi              # the plate pattern tiles across the seam on top
    yh = HEAD_V0 + (v_ - 0.02) / 0.96 * (HEAD_V1 - HEAD_V0)
    head_zone = smooth01((-0.47 - yh) / 0.04)             # 0 on the neck, 1 on the head
    under = smooth01((np.cos(th) * -1 - 0.1) / 0.6)       # 1 underneath
    # plates: big on the crown, smaller on cheeks, fine wrinkled skin on the neck
    sc = 14 + 18 * (1 - head_zone)
    d1, d2, cid = voronoi_cells(u_ * 2 * 32, v_ * sc * 1.2, 32, 5, 0.9)
    plate_edge = 1 - smooth01((d2 - d1 - 0.02) / 0.07)
    top_col = mix(hexrgb("#4A3A22"), hexrgb("#6B5530"), hash01(cid))
    col = mix(top_col, hexrgb("#C9B47C"), plate_edge * (0.6 * head_zone + 0.25))
    col = mix(col, hexrgb("#D9CDA0"), under * 0.85)
    col = mix(col, hexrgb("#7C735A"), (1 - head_zone) * 0.35 * (1 - under))
    # the jaw line along each side of the snout, and the pale horny beak
    for side in (1, -1):
        tm = np.pi * (1 + side * 0.40) if side < 0 else np.pi * (1 - 0.40)
        tm = np.where(side > 0, np.pi * 0.62 + 0.15 * smooth01((-0.58 - yh) / 0.08), np.pi * 1.38 - 0.15 * smooth01((-0.58 - yh) / 0.08))
        line = (1 - smooth01(np.abs(th - tm) / 0.05)) * smooth01((-0.555 - yh) / 0.02)
        col = mix(col, hexrgb("#1C140B"), line * 0.9)
    beak = smooth01((-0.638 - yh) / 0.012)
    col = mix(col, hexrgb("#8E7A55"), beak * 0.6)
    # flippers and tail (right half): fine scales, darker plates on top, a pale margin and pale underside
    cu, cv = (u_ - 0.5) * 2 * 40, v_ * 34
    d1, d2, cid = voronoi_cells(cu, cv, 80, 11, 0.85)
    edge = 1 - smooth01((d2 - d1 - 0.03) / 0.08)
    fl = mix(hexrgb("#3E3020"), hexrgb("#5F4B2C"), hash01(cid))
    fl = mix(fl, hexrgb("#CDBB85"), edge * 0.6)
    lower = smooth01((v_ - 0.45) / 0.02) * (v_ < 0.88)
    fl = mix(fl, hexrgb("#DCD1A4"), lower * 0.85)
    margin = smooth01((v_ - 0.36) / 0.05) * (v_ < 0.45)               # pale trailing edge on top
    fl = mix(fl, hexrgb("#E8DCAE"), margin * 0.8)
    fl = np.where((v_ > 0.88)[..., None], mix(hexrgb("#4A3A22"), hexrgb("#D6C792"), edge * 0.6), fl)
    col = np.where((u_ > 0.5)[..., None], fl, col)
    # the eye: a dark, glossy brown-black patch in the top-right corner
    eye = (u_ > 0.94) & (v_ > 0.94)
    col = np.where(eye[..., None], hexrgb("#120C07"), col)
    return col

# ------------------------------------------------------------------------------------------------ run
def build_turtle(preview_name="wl_turtle_v2.png"):
    reset()
    shell = build_shell()
    skin = build_skin()
    fl = []
    for s, side in ((1, "R"), (-1, "L")):
        f = build_flipper("FlipperF" + side, (s * 0.25, -0.27, 0.0), 0.44, 0.11, 0.42, 0.06, 0.05, claw=True)
        if s < 0: f.data.transform(Matrix.Scale(-1, 4, Vector((1, 0, 0)))); f.data.flip_normals()
        b = build_flipper("FlipperB" + side, (s * 0.19, 0.31, -0.01), 0.17, 0.10, 0.55, 0.02, 0.0, claw=False)
        if s < 0: b.data.transform(Matrix.Scale(-1, 4, Vector((1, 0, 0)))); b.data.flip_normals()
        fl += [f, b]
    shell_img = save_png("Turtle_Shell", shell_texture())
    skin_img = save_png("Turtle_Skin", skin_texture())
    def mat(name, img):
        m = bpy.data.materials.new(name); m.use_nodes = True
        nt = m.node_tree; bsdf = nt.nodes.get("Principled BSDF")
        tex = nt.nodes.new("ShaderNodeTexImage"); tex.image = img
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        return m
    ms, mk = mat("Turtle_Shell", shell_img), mat("Turtle_Skin", skin_img)
    shell.data.materials.append(ms)
    for o in [skin] + fl: o.data.materials.append(mk)
    names = {shell.name, skin.name} | {f.name for f in fl}
    print("TURTLE tris", tris(list(names)))
    # textured preview
    scn = bpy.context.scene
    if scn.world is None: scn.world = bpy.data.worlds.new("W")
    scn.render.engine = 'BLENDER_WORKBENCH'
    sh = scn.display.shading; sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_cavity = True; sh.show_shadows = False
    for nm, (elev, azim, dist) in {preview_name: (32, -35, 1.9), preview_name.replace(".png", "_head.png"): (14, -45, 0.6)}.items():
        tgt = (0, -0.05, 0) if "head" not in nm else (0, -0.58, 0.03)
        scn.render.resolution_x, scn.render.resolution_y = (900, 700)
        cd = bpy.data.cameras.new("C"); cd.lens = 50
        cam = bpy.data.objects.new("C", cd); scn.collection.objects.link(cam); scn.camera = cam
        a, e = math.radians(azim), math.radians(elev)
        cam.location = Vector(tgt) + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * dist
        cam.rotation_euler = (Vector(tgt) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scn.render.filepath = os.path.join(PREVIEW, nm)
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(cam, do_unlink=True)
    export(os.path.join(OUT_DIR, "Turtle.fbx"), names)

if __name__ == "__main__":
    build_turtle()
    print("TURTLE DONE")
