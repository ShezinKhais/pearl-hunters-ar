"""Pearling sambuk, built headless in Blender and exported as FBX for Unity (Models/Sambuk.fbx).
A 15 m Gulf pearling boat you can walk on: a carvel teak hull whose underwater part is coated white with
lime and fat (noura), a flat main deck, a raised poop deck over a raked, carved transom, a curved stem post,
a forward-raked mast with a lateen yard and sail (set and furled versions), shrouds, halyard and sheet,
oars along the rails, rudder and tiller, and a diving station (a beam with rollers over the starboard rail).
Object names are material slots read by Unity (Editor/PropModels.cs). Z up, bow = -Y (Unity +Z).
Waterline at z = 0, main deck at DECK, poop deck at POOP. Empties mark the deck spots Unity uses.
Usage: blender -b --factory-startup --python sambuk.py -- <out_dir> <preview_dir>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bkit import *

reset()
L_STERN, L_BOW = 7.0, -7.5          # y of the transom and of the stem at the waterline
DECK, POOP = 0.75, 1.45             # deck heights above the waterline
POOP_END = 0.2                      # station where the poop deck ends
WALL = 0.08                         # bulwark thickness
NS = 40                             # stations along the hull
WL = 0.08                           # top of the lime coat


def ys(s): return L_STERN + (L_BOW - L_STERN) * s


def half_beam(s):
    if s < 0.45: return 1.45 + 0.65 * math.sin(s / 0.45 * math.pi / 2)
    return 2.1 * max(0.0, math.cos((s - 0.45) / 0.55 * math.pi / 2)) ** 0.8


def sheer(s):
    return 1.2 + 1.1 * ((0.55 - s) / 0.55) ** 2 if s < 0.55 else 1.2 + 1.0 * ((s - 0.55) / 0.45) ** 2.2


def keel(s):
    return -0.25 - 1.0 * math.sin(math.pi * min(1.0, s * 1.05)) ** 0.55


def shape(s, t):
    """Half-section: t 0 keel .. 1 sheer -> (x, z). V-shaped forward, full and soft amidships."""
    b, h, k = half_beam(s), sheer(s), keel(s)
    f = math.sin(t * math.pi / 2) ** (0.5 + 1.1 * s ** 3)
    return b * f, k + (h - k) * t


def rake(s, z):
    """Stem rakes forward with height, transom rakes aft."""
    k, h = keel(s), sheer(s)
    u = max(0.0, min(1.0, (z - k) / max(h - k, 1e-3)))
    return -(s ** 7) * 1.7 * u ** 1.5 + ((1 - s) ** 9) * 0.7 * u ** 1.2


def t_at(s, z):
    """Girth parameter where the section reaches height z (bisection; monotone in t)."""
    lo, hi = 0.0, 1.0
    for _ in range(40):
        m = (lo + hi) / 2
        if shape(s, m)[1] < z: lo = m
        else: hi = m
    return (lo + hi) / 2


def pt(s, t, side, inset=0.0):
    x, z = shape(s, t)
    return Vector((side * max(x - inset, 0.0), ys(s) + rake(s, z), z))


STATIONS = [min(0.995, (i / (NS - 1)) ** 1.0) for i in range(NS)]


def girth_samples(s, n_low=6, n_high=9):
    tw = t_at(s, WL)
    low = [tw * (i / n_low) for i in range(n_low)]
    high = [tw + (1 - tw) * (i / n_high) for i in range(n_high + 1)]
    return low + high, n_low        # index n_low is exactly the waterline


# ------------------------------------------------------------------ outer hull, split at the lime line
def hull_surface(name, rows_from, rows_to):
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    grid = []
    for s in STATIONS:
        ts, iw = girth_samples(s)
        ts = ts[rows_from:rows_to + 1]
        row = []
        for side in (-1, 1):
            seq = ts if side == 1 else list(reversed(ts))
            for t in seq:
                if side == 1 and t == ts[0] and rows_from == 0: continue   # keel vertex shared
                row.append((t, side))
        grid.append([(bm.verts.new(pt(s, t, side)), t, side) for (t, side) in row])
    for i in range(len(grid) - 1):
        a, b = grid[i], grid[i + 1]
        for j in range(len(a) - 1):
            if rows_from != 0 and j == len(a) // 2 - 1: continue           # the two topsides are separate strips
            f = bm.faces.new((a[j][0], a[j + 1][0], b[j + 1][0], b[j][0]))
            for l in f.loops:
                co = l.vert.co
                l[uvl].uv = (co.y / 1.0, co.z / 0.22 + abs(co.x) * 0.2)   # planks run fore and aft (v)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    # recalc may point inward on an open shell: make the normals face away from the centreline
    for f in bm.faces:
        c = f.calc_center_median()
        if Vector((c.x, 0, c.z - 0.5)).dot(f.normal) < 0 and abs(c.x) > 0.05: f.normal_flip()
    return obj(name, bm)

ts0, IW = girth_samples(0.5)
hull_surface("Lime_Bottom", 0, IW)
hull_surface("Hull_Topsides", IW, len(ts0) - 1)

# ------------------------------------------------------------------ transom (the stern face, carved)
bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
s0 = STATIONS[0]
ts, iw = girth_samples(s0)
port = [pt(s0, t, -1) for t in reversed(ts)]
star = [pt(s0, t, 1) for t in ts[1:]]
ring = port + star
vs = [bm.verts.new(p) for p in ring]
f = bm.faces.new(vs)
for l in f.loops: l[uvl].uv = (l.vert.co.x / 3.0 + 0.5, (l.vert.co.z - keel(s0)) / (sheer(s0) - keel(s0)))
f.normal_update()
if f.normal.y < 0: f.normal_flip()
obj("Transom_Face", bm, smooth=False)

# ------------------------------------------------------------------ bulwark inside, gunwale cap
def deck_z(s): return POOP if s < POOP_END else DECK

bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
for side in (-1, 1):
    rows = []
    for s in STATIONS:
        tz = t_at(s, deck_z(s) - 0.02)
        ts = [tz + (1 - tz) * i / 4 for i in range(5)]
        rows.append([bm.verts.new(pt(s, t, side, WALL)) for t in ts])
    for i in range(len(rows) - 1):
        for j in range(4):
            q = (rows[i][j], rows[i + 1][j], rows[i + 1][j + 1], rows[i][j + 1])
            f = bm.faces.new(q if side == 1 else tuple(reversed(q)))
            for l in f.loops: l[uvl].uv = (l.vert.co.y, l.vert.co.z / 0.22)
obj("Bulwark_Inner", bm, smooth=True)
# make inner normals face the centreline
me = bpy.data.objects["Bulwark_Inner"].data
bm = bmesh.new(); bm.from_mesh(me)
for f in bm.faces:
    c = f.calc_center_median()
    if f.normal.x * c.x > 0: f.normal_flip()
bm.to_mesh(me); bm.free()

bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
for side in (-1, 1):
    outer = [bm.verts.new(pt(s, 1.0, side) + Vector((side * 0.025, 0, 0.04))) for s in STATIONS]
    inner = [bm.verts.new(pt(s, 1.0, side, WALL) + Vector((-side * 0.01, 0, 0.04))) for s in STATIONS]
    lo_o = [bm.verts.new(pt(s, 1.0, side) + Vector((side * 0.025, 0, -0.05))) for s in STATIONS]
    for i in range(len(STATIONS) - 1):
        for q in ((inner[i], inner[i + 1], outer[i + 1], outer[i]), (outer[i], outer[i + 1], lo_o[i + 1], lo_o[i])):
            f = bm.faces.new(q if side == 1 else tuple(reversed(q)))
            for l in f.loops: l[uvl].uv = (l.vert.co.y, l.vert.co.x * 3)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
obj("Trim_Gunwale", bm, smooth=False)
# rub rail along the hull at the deck line, and a painted sheer stripe just below the gunwale
for side in (-1, 1):
    tube("Trim_Rubrail", [tuple(pt(s, t_at(s, deck_z(s) + 0.05), side) + Vector((side * 0.04, 0, 0))) for s in STATIONS[1:-2]], 0.05, 0.05, res=3)
    tube("Stripe_Sheer", [tuple(pt(s, t_at(s, sheer(s) - 0.16), side) + Vector((side * 0.012, 0, 0))) for s in STATIONS[:-1]], 0.045, 0.045, res=3)

# ------------------------------------------------------------------ decks
def deck_strip(name, s_from, s_to, z, step=1):
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    ss = [s for s in STATIONS if s_from - 1e-6 <= s <= s_to + 1e-6]
    if ss[0] > s_from: ss.insert(0, s_from)
    if ss[-1] < s_to: ss.append(s_to)
    rows = []
    for s in ss:
        x = shape(s, t_at(s, z))[0] - WALL + 0.01
        y = ys(s) + rake(s, z)
        rows.append([bm.verts.new((xx, y, z)) for xx in (-x, -x / 2, 0, x / 2, x)])
    for i in range(len(rows) - 1):
        for j in range(4):
            f = bm.faces.new((rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j]))
            for l in f.loops: l[uvl].uv = (l.vert.co.x / 1.6, l.vert.co.y / 1.6)
    for f in bm.faces:
        f.normal_update()
        if f.normal.z < 0: f.normal_flip()
    return obj(name, bm, smooth=False)

deck_strip("Deck_Main", POOP_END, 0.985, DECK)
deck_strip("Deck_Poop", 0.0, POOP_END, POOP)
# poop deck front edge (a riser board) and two steps up from the main deck
yp = ys(POOP_END)
xp = shape(POOP_END, t_at(POOP_END, POOP))[0] - WALL
box("Trim_PoopRiser", (0, yp, (DECK + POOP) / 2), (2 * xp, 0.06, POOP - DECK))
for k, (dy, z) in enumerate(((-0.62, DECK + (POOP - DECK) / 3), (-0.31, DECK + 2 * (POOP - DECK) / 3))):
    box("Deck_Step", (0, yp + dy + 0.15, z / 2 + DECK / 2), (1.1, 0.32, z - DECK + 0.01))
    box("Trim_StepTread", (0, yp + dy + 0.13, z + 0.02), (1.18, 0.38, 0.04), bevel=0.012)   # a nosed tread board on each step
# poop deck rail: posts and a cap rail across its front edge, leaving the steps open
for x in (-xp + 0.05, -1.0, -0.6, 0.6, 1.0, xp - 0.05):
    tube("Trim_PoopPost", [(x, yp - 0.03, POOP), (x, yp - 0.03, POOP + 0.72)], 0.035, 0.03, res=3)
for xa, xb in ((-xp + 0.05, -0.6), (0.6, xp - 0.05)):
    tube("Trim_PoopRail", [(xa, yp - 0.03, POOP + 0.72), (xb, yp - 0.03, POOP + 0.72)], 0.04, 0.04, res=3)

# ------------------------------------------------------------------ stem post, sternpost, rudder, tiller
stem = []
for i in range(9):
    z = keel(0.995) + (sheer(0.995) + 0.9 - keel(0.995)) * i / 8
    zz = min(z, sheer(0.995))
    y = ys(0.995) + rake(0.995, zz) - max(0.0, z - sheer(0.995)) * 0.55
    stem.append((0, y - 0.04, z))
tube("Wood_Stem", catmull(stem, 3), 0.13, 0.07, res=2)
sphere("Wood_StemCap", stem[-1], 0.09, seg=8, rings=5)
tube("Wood_Keel", [tuple(pt(s, 0.0, 1) + Vector((0, 0, -0.06))) for s in STATIONS[2:-1]], 0.07, 0.07, res=3)
ysp = ys(0.0) + rake(0.0, keel(0.0))
tube("Wood_Sternpost", [(0, ysp + 0.05, keel(0.03) - 0.3), (0, ysp + 0.35, POOP + 0.9)], 0.09, 0.08, res=3)
box("Wood_Rudder", (0, ysp + 0.55, -0.25), (0.08, 0.7, 1.9))
tube("Wood_RudderStock", [(0, ysp + 0.3, -0.9), (0, ysp + 0.3, POOP + 1.05)], 0.06, 0.06, res=3)
tube("Wood_Tiller", [(0, ysp + 0.3, POOP + 1.0), (0, ysp - 1.6, POOP + 0.85)], 0.045, 0.035, res=3)
# carved transom bands and the sambuk's high stern rail
for z in (POOP + 0.25, POOP + 0.6):
    x = shape(0.0, t_at(0.0, z))[0]
    tube("Trim_TransomBand", [(-x, ys(0.0) + rake(0.0, z) + 0.03, z), (x, ys(0.0) + rake(0.0, z) + 0.03, z)], 0.035, 0.035, res=3)

# ------------------------------------------------------------------ mast, yard, sail
S_MAST = 0.5
mb = Vector((0, ys(S_MAST), DECK))
mdir = Vector((0, -math.sin(math.radians(8)), math.cos(math.radians(8))))
MAST_LEN = 12.0
mt = mb + mdir * MAST_LEN
tube("Spar_Mast", [tuple(mb + Vector((0, 0, -0.3))), tuple(mt)], 0.17, 0.09, res=2)
lathe("Spar_MastHead", [(0.0005, MAST_LEN - 0.05), (0.13, MAST_LEN - 0.05), (0.13, MAST_LEN + 0.25), (0.0005, MAST_LEN + 0.25)], seg=10)
bpy.data.objects["Spar_MastHead"].data.transform(Matrix.Translation(mb) @ Matrix.Rotation(math.radians(8), 4, 'X'))
# the mast partner: an octagonal collar with a stepped, chamfered top, and wedges driven round the mast
lathe("Trim_MastPartner", [(0.0005, 0.0), (0.34, 0.0), (0.34, 0.05), (0.31, 0.08), (0.27, 0.08), (0.27, 0.2), (0.21, 0.25), (0.0005, 0.25)], seg=8)
bpy.data.objects["Trim_MastPartner"].data.transform(Matrix.Translation((0, mb.y, DECK)))
for k in range(4):
    a_ = math.radians(45 + 90 * k)
    box("Trim_MastWedge", (math.sin(a_) * 0.195, mb.y + math.cos(a_) * 0.195, DECK + 0.3), (0.07, 0.07, 0.12), bevel=0.012)

YA = Vector((0.32, -9.0, 3.4))          # tack end, forward and low
YB = Vector((0.32, 3.25, 18.0))          # peak end, aft and high
def yard_point(u): return YA.lerp(YB, u)
tube("Spar_Yard", [tuple(yard_point(u)) for u in (0, 0.5, 1)], 0.07, 0.07, res=2)
for u in (0.02, 0.98):
    sphere("Spar_YardTip", tuple(yard_point(u)), 0.08, seg=8, rings=5)

CLEW = Vector((0.9, ys(0.06), POOP + 1.6))
bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
N = 18
grid = []
for i in range(N + 1):                 # i along the yard (head), j from the yard down to the foot
    u = i / N
    head = yard_point(u)
    foot = YA.lerp(CLEW, u)
    row = []
    for j in range(N + 1):
        v = j / N
        p = head.lerp(foot, v * (1.0 - 0.0))
        belly = math.sin(math.pi * u) * math.sin(math.pi * min(1.0, v * 1.05)) * 1.15
        row.append((bm.verts.new(p + Vector((belly, 0, 0))), (u, v)))
    grid.append(row)
for i in range(N):
    for j in range(N):
        q = (grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1])
        f = bm.faces.new([a[0] for a in q])
        for l, a in zip(f.loops, q): l[uvl].uv = (a[1][0] * 4, a[1][1] * 3)
for f in bm.faces:
    f.normal_update()
    if f.normal.x < 0: f.normal_flip()
obj("Sail_Set", bm)
# furled: the sail bundled along the yard, lashed every metre
tube("SailFurled_Bundle", [tuple(yard_point(u) + Vector((0, 0, -0.16))) for u in (0.04, 0.3, 0.6, 0.96)], 0.17, 0.12, res=2)

# ------------------------------------------------------------------ rigging
def rope(name, a, b, sag=0.0, r=0.018):
    a, b = Vector(a), Vector(b)
    pts = [tuple(a.lerp(b, k / 6) + Vector((0, 0, -sag * math.sin(math.pi * k / 6)))) for k in range(7)]
    tube(name, pts, r, r, res=3)

for side in (-1, 1):
    for s in (0.46, 0.38):
        rail = pt(s, 1.0, side) + Vector((0, 0, 0.04))
        rope("Rope_Shroud", mt + Vector((side * 0.1, 0, -0.4)), rail, 0.0)
rope("Rope_Halyard", mt + Vector((0.15, 0, 0.1)), yard_point(0.578), 0.05)
rope("Rope_Forestay", mt + Vector((0, -0.1, -0.3)), Vector((0, ys(0.99) - 0.9, sheer(0.99) + 0.7)), 0.15)
rope("Rope_Sheet", CLEW, Vector((1.0, ys(0.08), POOP + 0.75)), 0.25)
rope("Rope_TackLine", YA, Vector((0.3, ys(0.97), sheer(0.97) + 0.2)), 0.1)

# ------------------------------------------------------------------ oars shipped along the inside of each rail
for side in (-1, 1):
    for k in range(4):
        s = 0.24 + k * 0.09
        a = pt(s, 1.0, side, WALL + 0.12) + Vector((0, 0, -0.25))
        b = a + Vector((0, -2.9, 0.22))
        tube("Wood_Oar", [tuple(a), tuple(b)], 0.04, 0.035, res=3)
        blade_c = a + (b - a) * 0.04
        box("Wood_OarBlade", tuple(blade_c), (0.03, 0.55, 0.2), bevel=0.012)

# ------------------------------------------------------------------ diving station: beam with rollers over the starboard rail
S_DIVE = 0.42
dr = pt(S_DIVE, 1.0, -1)   # Blender -X exports to Unity +X (the seaward side at the mooring)
for dy in (-0.45, 0.45):
    box("Wood_DiveBeam", (dr.x + 0.1, dr.y + dy, dr.z + 0.1), (1.3, 0.14, 0.14))
for dy in (-0.25, 0.0, 0.25):
    lathe("Wood_Roller", [(0.0005, -0.09), (0.07, -0.09), (0.055, 0.0), (0.07, 0.09), (0.0005, 0.09)], seg=10)
rolls = [o for o in bpy.context.scene.objects if o.name.startswith("Wood_Roller")]
for o, dy in zip(rolls, (-0.25, 0.0, 0.25)):
    o.data.transform(Matrix.Translation((dr.x - 0.42, dr.y + dy, dr.z + 0.24)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
tube("Wood_RollerAxle", [(dr.x - 0.42, dr.y - 0.45, dr.z + 0.24), (dr.x - 0.42, dr.y + 0.45, dr.z + 0.24)], 0.025, 0.025, res=3)
# a short rope ladder hanging over the side at the station
for side_y in (-0.18, 0.18):
    rope("Rope_Ladder", (dr.x - 0.08, dr.y + side_y, dr.z), (dr.x - 0.18, dr.y + side_y, -0.4), 0.0, r=0.015)
for k in range(6):
    z = dr.z - 0.25 - k * 0.3
    tube("Wood_Rung", [(dr.x - 0.1 - k * 0.017, dr.y - 0.18, z), (dr.x - 0.1 - k * 0.017, dr.y + 0.18, z)], 0.02, 0.02, res=3)

# ------------------------------------------------------------------ anchor bitts and a hatch on the main deck
for x in (-0.35, 0.35):
    box("Trim_Bitt", (x, ys(0.9), DECK + 0.25), (0.16, 0.16, 0.5), bevel=0.015)
box("Trim_BittBar", (0, ys(0.9), DECK + 0.4), (0.9, 0.1, 0.1), bevel=0.012)
box("Trim_HatchCoaming", (0, ys(0.7), DECK + 0.08), (1.3, 1.0, 0.16), bevel=0.02)
box("Deck_HatchCover", (0, ys(0.7), DECK + 0.165), (1.18, 0.88, 0.03))

# ------------------------------------------------------------------ marker empties for Unity
def mark(name, s, side=0.0, z=None, dx=0.0):
    zz = deck_z(s) if z is None else z
    empty(name, (side + dx, ys(s), zz))

mark("BoardPoint", 0.48, side=1.75)    # Unity -X: the jetty side                     # port side amidships: where the gangplank lands
mark("DiveStation", S_DIVE, side=-1.25)                   # starboard, at the rollers
mark("RopeStart", S_DIVE, z=dr.z + 0.24, side=dr.x - 0.5)
mark("GuideSpot", 0.55, side=-0.6)
mark("GearMat", S_DIVE + 0.06, side=-0.45)
mark("HelmSpot", 0.08, side=0.0)
mark("DeckCenter", 0.6)
mark("Hearth", 0.8, side=0.55)
mark("Bow", 0.93)

# ------------------------------------------------------------------ assemble per material slot and export
COL.update({"Hull": (0.48, 0.30, 0.16, 1), "Bulwark": (0.45, 0.30, 0.17, 1), "Lime": (0.93, 0.92, 0.86, 1), "Deck": (0.62, 0.46, 0.30, 1), "Trim": (0.30, 0.18, 0.10, 1),
            "Stripe": (0.12, 0.25, 0.45, 1), "Transom": (0.55, 0.36, 0.18, 1), "Wood": (0.42, 0.27, 0.15, 1), "Spar": (0.55, 0.40, 0.24, 1),
            "Sail": (0.93, 0.88, 0.76, 1), "SailFurled": (0.88, 0.82, 0.70, 1), "Rope": (0.72, 0.60, 0.40, 1)})
groups = {"Hull": "Hull", "Bulwark": "Bulwark", "Lime": "Lime", "Deck": "Deck", "Trim": "Trim", "Stripe": "Stripe", "Transom": "Transom",
          "Wood": "Wood", "Spar": "Spar", "Sail": "Sail", "SailFurled": "SailFurled", "Rope": "Rope"}
final = []
for prefix, name in groups.items():
    parts = [o for o in bpy.context.scene.objects if o.type == 'MESH' and o.name.split("_")[0] == prefix]
    if not parts: continue
    final.append(join(parts, name).name)
for nme in final: tint(bpy.data.objects[nme])
print("SAMBUK TRIS", tris(final), {n: tris([n]) for n in final})
marks = {o.name for o in bpy.context.scene.objects if o.type == 'EMPTY'}
preview("sambuk_side.png", None, (0, 0, 3.0), 26, elev=12, azim=-70, lens=40)
preview("sambuk_deck.png", None, (0, 0.5, 1.0), 9, elev=38, azim=-150, lens=30)
export(os.path.join(OUT, "Sambuk.fbx"), set(final) | marks)
