"""Bu Saeed: elderly Emirati pearl diver. Built headless in Blender, exported as FBX for Unity.
Blender: Z up, character faces -Y. Feet at z = 0, about 1.78 m tall."""
import bpy, bmesh, math, sys, os
from mathutils import Vector, Matrix

OUT_FBX = sys.argv[sys.argv.index("--") + 1]
OUT_DIR = sys.argv[sys.argv.index("--") + 2]

bpy.ops.wm.read_factory_settings(use_empty=True)
scn = bpy.context.scene
col = scn.collection

# ---------------------------------------------------------------- helpers
def new_obj(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    col.objects.link(ob)
    return ob

def activate(ob):
    for o in bpy.context.view_layer.objects: o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob

def apply_mods(ob):
    activate(ob)
    for m in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)

def join(objs, name):
    for o in bpy.context.view_layer.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name; ob.data.name = name
    return ob

def remesh(ob, voxel, smooth_iter=6, smooth_fac=0.6):
    m = ob.modifiers.new("Remesh", 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = voxel; m.use_smooth_shade = True
    s = ob.modifiers.new("Smooth", 'SMOOTH'); s.factor = smooth_fac; s.iterations = smooth_iter
    apply_mods(ob)

def decimate(ob, tris):
    n = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    if n > tris:
        d = ob.modifiers.new("Dec", 'DECIMATE'); d.ratio = tris / n
        apply_mods(ob)

def shade_smooth(ob):
    for p in ob.data.polygons: p.use_smooth = True

def ellipsoid(name, c, s, seg=32, rings=20):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * s[0] + c[0], v.co.y * s[1] + c[1], v.co.z * s[2] + c[2]))
    return new_obj(name, bm)

def capsule(name, p0, p1, r0, r1, seg=20):
    """Cylinder from p0 to p1 with spheres on both ends (meant to be remeshed into a blob)."""
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0; L = d.length
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r0, radius2=r1, depth=L)
    rot = d.normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation((p0 + p1) / 2) @ rot, verts=bm.verts)
    for p, r in ((p0, r0), (p1, r1)):
        sp = bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=12, radius=r)
        bmesh.ops.translate(bm, vec=p, verts=sp['verts'])
    return new_obj(name, bm)

def loft(name, rings, seg=48, cap_bottom=True, cy=0.0):
    """rings: list of (z, rx, ry[, yoff]) bottom to top. Elliptical cross-sections, outward winding."""
    bm = bmesh.new(); vs = []
    for r in rings:
        z, rx, ry = r[0], r[1], r[2]; yo = r[3] if len(r) > 3 else 0.0
        ring = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            ring.append(bm.verts.new((math.sin(a) * rx, cy + yo - math.cos(a) * ry, z)))
        vs.append(ring)
    for j in range(len(vs) - 1):
        for i in range(seg):
            a, b = vs[j][i], vs[j][(i + 1) % seg]
            c, d = vs[j + 1][(i + 1) % seg], vs[j + 1][i]
            bm.faces.new((a, b, c, d))
    if cap_bottom: bm.faces.new(list(reversed(vs[0])))
    bm.faces.new(vs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return new_obj(name, bm)

def tube_curve(name, pts, radius, res=6):
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'
    sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts): sp.points[i].co = (p[0], p[1], p[2], 1)
    cu.bevel_depth = radius; cu.bevel_resolution = res // 2; cu.use_fill_caps = True
    ob = bpy.data.objects.new(name, cu); col.objects.link(ob)
    activate(ob); bpy.ops.object.convert(target='MESH')
    return bpy.context.view_layer.objects.active

def mat(name, rgb, rough=0.6, metal=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    m.diffuse_color = (*rgb, 1)
    return m

def srgb(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c)

M = {
    "Kandura": mat("Guide_Kandura", srgb("#EFE9DC"), 0.8),
    "Bisht": mat("Guide_Bisht", srgb("#3A2618"), 0.7),
    "Zari": mat("Guide_Zari", srgb("#C99A3E"), 0.35, 0.9),
    "Skin": mat("Guide_Skin", srgb("#9A6A48"), 0.6),
    "Beard": mat("Guide_Beard", srgb("#8C857D"), 0.85),
    "Ghutra": mat("Guide_Ghutra", srgb("#F6F3EC"), 0.85),
    "Agal": mat("Guide_Agal", srgb("#161311"), 0.5),
    "Sandals": mat("Guide_Sandals", srgb("#5B3A22"), 0.7),
    "EyeWhite": mat("Guide_EyeWhite", srgb("#E9E3D6"), 0.15),
    "Iris": mat("Guide_Iris", srgb("#4A2E1A"), 0.1),
    "Mouth": mat("Guide_Mouth", srgb("#3A1712"), 0.4),
}

def set_mat(ob, key):
    ob.data.materials.clear(); ob.data.materials.append(M[key])

# ---------------------------------------------------------------- kandura (robe body, sleeves)
HEAD_C = Vector((0.0, -0.01, 1.665)); HA, HB, HC = 0.078, 0.095, 0.112   # head ellipsoid (x, y depth, z)

body = loft("Robe", [
    (0.02, 0.25, 0.21), (0.05, 0.262, 0.222), (0.3, 0.243, 0.2), (0.6, 0.212, 0.168), (0.9, 0.188, 0.143),
    (1.05, 0.188, 0.14), (1.2, 0.197, 0.138, -0.008), (1.3, 0.2, 0.13, -0.006), (1.37, 0.185, 0.118),
    (1.43, 0.125, 0.095), (1.47, 0.07, 0.068), (1.5, 0.056, 0.056)], seg=56)
parts = [body]
for s in (-1, 1):
    parts.append(ellipsoid("Shoulder", (s * 0.15, 0.0, 1.355), (0.105, 0.078, 0.07)))
    parts.append(capsule("UpperArm", (s * 0.2, 0.0, 1.36), (s * 0.228, 0.005, 1.1), 0.058, 0.052))
    parts.append(capsule("Forearm", (s * 0.228, 0.005, 1.1), (s * 0.095, -0.2, 1.0), 0.052, 0.046))
kan = join(parts, "Kandura")
remesh(kan, 0.011, smooth_iter=8, smooth_fac=0.7)
decimate(kan, 4800)
# flatten the hem: drop anything below the floor
for v in kan.data.vertices:
    if v.co.z < 0.02: v.co.z = 0.02
set_mat(kan, "Kandura"); shade_smooth(kan)

kan_details = []
for s in (-1, 1):   # cuffs: a slightly raised band at each wrist
    w0 = Vector((s * 0.115, -0.17, 1.015)); w1 = Vector((s * 0.095, -0.2, 1.0))
    kan_details.append(capsule("Cuff", w0, w1, 0.05, 0.05, seg=24))
bm = bmesh.new()                                    # a short, round collar band at the base of the neck
_ring = lambda r, z: [bm.verts.new((math.sin(2 * math.pi * i / 40) * r, 0.003 - math.cos(2 * math.pi * i / 40) * r * 0.95, z)) for i in range(40)]
_rows = [_ring(0.061, 1.478), _ring(0.060, 1.503), _ring(0.056, 1.507), _ring(0.053, 1.503)]
for a, b in zip(_rows, _rows[1:]):
    for i in range(40): bm.faces.new((a[i], a[(i + 1) % 40], b[(i + 1) % 40], b[i]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
collar = new_obj("Collar", bm)
kan_details.append(collar)

def robe_front_y(z, x=0.0):
    """y of the robe surface at the front for a given height (ray cast)."""
    deps = bpy.context.evaluated_depsgraph_get()
    hit, loc, n, idx = kan.ray_cast(Vector((x, -1.0, z)), Vector((0, 1, 0)))
    return loc.y if hit else -0.14

seam = [(0.0, robe_front_y(z) - 0.002, z) for z in [1.47 - 0.03 * i for i in range(13)]]
kan_details.append(tube_curve("Placket", seam, 0.0045))
cord = [(0.014, -0.065, 1.48)] + [(0.018, robe_front_y(z, 0.018) - 0.008, z) for z in [1.44 - 0.04 * i for i in range(7)]]
kan_details.append(tube_curve("Tarboosh", cord, 0.0038))
tz = cord[-1][2]
bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=True, segments=14, radius1=0.016, radius2=0.004, depth=0.07)
bmesh.ops.translate(bm, vec=Vector((0.018, cord[-1][1], tz - 0.035)), verts=bm.verts)
kan_details.append(new_obj("Tassel", bm))
for o in kan_details: set_mat(o, "Kandura"); shade_smooth(o)

# ---------------------------------------------------------------- head, face, neck, eyes, hands: from MPFB2
# The face and hands are an anatomically built elderly Gulf man generated with MPFB2 (MakeHuman for Blender, CC0
# assets) by mpfb_parts.py, posed with MPFB's rig and cut down to what the robes leave visible. Run that first:
#   blender -b --python mpfb_parts.py -- cache/mpfb_parts.blend <preview_dir>
from mathutils.bvhtree import BVHTree as _FaceBVH
MPFB_BLEND = os.path.join(os.path.dirname(os.path.abspath(__file__)), "cache", "mpfb_parts.blend")
with bpy.data.libraries.load(MPFB_BLEND, link=False) as (src, dst):
    dst.objects = [n for n in src.objects if n.startswith(("MPFB_", "LM_"))]
LM = {}
for o in dst.objects:
    if o.name.startswith("LM_"): LM[o.name[3:]] = o.location.copy()
    else: col.objects.link(o)
head = bpy.data.objects["MPFB_Head"]; mp_eyes = bpy.data.objects["MPFB_Eyes"]; hands = bpy.data.objects["MPFB_Hands"]
for o in (head, mp_eyes, hands):
    o.vertex_groups.clear()
    if o.data.shape_keys: o.shape_key_clear()
HEAD_SCALE = 1.08
_piv = Vector((0.0, LM["Neck"].y, 1.53))
_S = Matrix.Translation(_piv) @ Matrix.Scale(HEAD_SCALE, 4) @ Matrix.Translation(-_piv)
head.data.transform(_S); mp_eyes.data.transform(_S)
brows_obj = bpy.data.objects.get("MPFB_Brows"); lashes_obj = bpy.data.objects.get("MPFB_Lashes")
for _o in (brows_obj, lashes_obj):
    if _o: _o.data.transform(_S); _o.vertex_groups.clear()
for _k in ("Mouth", "Jaw", "EyeL", "EyeR", "Head", "Head2", "Neck"): LM[_k] = _S @ LM[_k]
MOUTH = LM["Mouth"]
_st = head.modifiers.new("Stylize", 'SMOOTH'); _st.factor = 0.3; _st.iterations = 2   # a light clean-up only: semi-real
_vg = head.vertex_groups.new(name="StylizeMask")                 # leave the eyelids crisp so they hug the eyes
_vg.add([v.index for v in head.data.vertices if min((v.co - LM["EyeL"]).length, (v.co - LM["EyeR"]).length) > 0.022], 1.0, 'REPLACE')
_st.vertex_group = "StylizeMask"
activate(head); bpy.ops.object.modifier_apply(modifier="Stylize")
head.vertex_groups.clear()
# keep only a neck column below the jaw (MPFB's shoulders and collarbones would poke out of the kandura)
_bm = bmesh.new(); _bm.from_mesh(head.data)
_nax = Vector((0.0, LM["Neck"].y))
_drop = [v for v in _bm.verts if v.co.z < LM["Jaw"].z + 0.005 and (Vector((v.co.x, v.co.y)) - _nax).length > 0.068]
bmesh.ops.delete(_bm, geom=_drop, context='VERTS')
_bm.to_mesh(head.data); _bm.free()
neck = capsule("Neck", (0, 0.012, 1.47), (0, 0.004, 1.56), 0.047, 0.046, seg=28)   # down into the collar, under the MPFB neck
skin = join([head, neck], "Skin")
_face_bvh = _FaceBVH.FromObject(skin, bpy.context.evaluated_depsgraph_get())

def surf(x, z):
    """The face surface straight in front of (x, z)."""
    hit = _face_bvh.ray_cast(Vector((x, -0.4, z)), Vector((0, 1, 0)))
    return hit[0] if hit[0] is not None else Vector((x, -0.09, z))

# eyes: MakeHuman's high-poly eyes with a real brown iris texture (system assets, CC0)
eye_white = mp_eyes; eye_white.name = "EyeWhite"; eye_white.data.name = "EyeWhite"
# the mouth: a soft dark shape on the lip line, under the moustache. Unity scales it open and closed with his voice
# (GuideSpirit), the way stylized characters talk: nothing on the face stretches, so nothing can tear.
_mc = LM["Mouth"] + Vector((0.0, -0.0045, -0.0008))
mouth = ellipsoid("Mouth", (0, 0, 0), (0.0165, 0.0045, 0.0062), 24, 12)
mouth.location = _mc
eyes_white, eyes_dark, lids = [], [], []

# ---------------------------------------------------------------- beard, moustache, brows
Mz, My = MOUTH.z, MOUTH.y
def beard_top(ax):
    if ax < 0.016: return Mz - 0.0115                     # just below the lower lip
    if ax < 0.026: return Mz - 0.0115 + (ax - 0.016) * 1.2
    return min(Mz + 0.002 + (ax - 0.026) * 1.25, Mz + 0.062)   # up the cheek line to the sideburns
def in_moustache(c):
    ax = abs(c.x)
    if ax > 0.033 or c.y > My + 0.03: return False
    top = Mz + 0.0155 - 0.006 * (ax / 0.033) ** 2         # stops below the nostrils, thinner toward the corners
    bottom = Mz + 0.0035 if ax < 0.017 else Mz + 0.0035 - (ax - 0.017) * 0.9
    return bottom < c.z < top
def in_beard(c):
    if c.y > 0.03 or c.z < Mz - 0.095 or c.z > Mz + 0.07: return False
    return c.z < beard_top(abs(c.x)) or in_moustache(c)
# Beard and moustache as hair shells, the way real-time games draw short, dense hair: the beard area of the face is
# copied into stacked layers that rise off the skin, each textured with strands from one band of an atlas. The first
# layer is solid (the dense undercoat), each layer out has fewer, finer strands, so it reads as soft, fuzzy hair.
# Unity draws them with alpha clipping (cheap on the Quest; no sorting).
SHELLS = 7
bm = bmesh.new(); bm.from_mesh(skin.data)
dele = [f for f in bm.faces if not in_beard(f.calc_center_median())]
bmesh.ops.delete(bm, geom=dele, context='FACES')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
# keep the layered beard light: simplify the area to ~1300 triangles before it is stacked SHELLS times
_tmp_me = bpy.data.meshes.new("BeardArea"); bm.to_mesh(_tmp_me); bm.free()
_tmp = bpy.data.objects.new("BeardArea", _tmp_me); col.objects.link(_tmp)
_tt = sum(len(p_.vertices) - 2 for p_ in _tmp_me.polygons)
if _tt > 1300:
    _dm = _tmp.modifiers.new("Budget", 'DECIMATE'); _dm.ratio = 1300.0 / _tt; apply_mods(_tmp)
bm = bmesh.new(); bm.from_mesh(_tmp.data); bpy.data.objects.remove(_tmp, do_unlink=True)
from mathutils.bvhtree import BVHTree as _SkinBVH
_skin_bvh = _SkinBVH.FromObject(skin, bpy.context.evaluated_depsgraph_get())
for _ in range(60):                                        # soften the stepped edge of the area, staying on the skin
    newp = {}
    for v in [v for v in bm.verts if v.is_boundary]:
        nb = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
        if len(nb) == 2: newp[v] = v.co * 0.2 + (nb[0].co + nb[1].co) * 0.4
    for v, q in newp.items():
        hit = _skin_bvh.find_nearest(q)
        v.co = hit[0] if hit[0] is not None else q
import heapq
dist = {v: (0.0 if v.is_boundary else 1e9) for v in bm.verts}
heap = [(0.0, i, v) for i, v in enumerate(bm.verts) if v.is_boundary]; heapq.heapify(heap); cnt = len(heap)
while heap:
    d, _, v = heapq.heappop(heap)
    if d > dist[v]: continue
    for e in v.link_edges:
        o = e.other_vert(v); nd = d + e.calc_length()
        if nd < dist[o]: dist[o] = nd; cnt += 1; heapq.heappush(heap, (nd, cnt, o))
bm.normal_update()
base = [(v.co.copy(), v.normal.copy(), dist[v]) for v in bm.verts]
faces = [[v.index for v in f.verts] for f in bm.faces]
bm.free()
zs = [p.z for p, n, d in base]; zmin, zmax = min(zs), max(zs)
verts_out, faces_out, uvs_out = [], [], []
for k in range(SHELLS):
    f = k / (SHELLS - 1)
    off0 = len(verts_out)
    for p, n, d in base:
        must = abs(p.x) < 0.036 and p.z > Mz + 0.001
        chin = math.exp(-((p.x / 0.03) ** 2) - ((p.z - (Mz - 0.035)) / 0.035) ** 2)
        length = 0.0055 if must else 0.008 + 0.009 * chin                    # longest at the chin
        edge = min(1.0, d / (0.004 if must else 0.012)) ** 0.7               # thins out to the edges
        h = 0.0005 + length * edge * f
        droop = Vector((0, 0, -1)) * (length * edge * edge * f * f * (0.25 if not must else 0.1))   # hair hangs as it grows
        q = p + n * h + droop
        verts_out.append(q)
        ang = math.atan2(p.x, -(p.y - 0.0))
        u = ang * 3.2                                                           # strands repeat round the face
        vloc = (p.z - zmin) / max(zmax - zmin, 1e-3)
        uvs_out.append((u, (k + 0.03 + 0.94 * vloc) / SHELLS))               # each shell reads its own atlas band
    for fc in faces:
        faces_out.append([off0 + i for i in fc])
me_ = bpy.data.meshes.new("Beard"); me_.from_pydata([tuple(v) for v in verts_out], [], faces_out); me_.update()
ul = me_.uv_layers.new(name="UVMap")
for poly in me_.polygons:
    for li in poly.loop_indices: ul.data[li].uv = uvs_out[me_.loops[li].vertex_index]
beard = bpy.data.objects.new("Beard", me_); col.objects.link(beard)
for p_ in me_.polygons: p_.use_smooth = True
print("BEARD shells", SHELLS, "tris", sum(len(p_.vertices) - 2 for p_ in me_.polygons))

# the strand atlas: band 0 solid undercoat, then fewer and finer strands per band; salt-and-pepper grey and white
import numpy as _np
W, BH = 512, 128
atlas = _np.zeros((BH * SHELLS, W, 4), dtype=_np.float32)
_rng = _np.random.default_rng(11)
for k in range(SHELLS):
    band = _np.zeros((BH, W, 4), dtype=_np.float32)
    if k == 0:
        g = 0.42 + 0.12 * _rng.random((BH, W))
        band[..., 0] = g; band[..., 1] = g * 0.97; band[..., 2] = g * 0.94; band[..., 3] = 1.0
    else:
        density = int(W * (1.6 - 1.25 * k / (SHELLS - 1)))
        for _ in range(density):
            x0 = _rng.integers(0, W); y0 = _rng.integers(0, BH); ln = _rng.integers(BH // 3, BH)
            tone = _rng.choice([0.92, 0.85, 0.75, 0.55, 0.35], p=[0.3, 0.25, 0.2, 0.15, 0.1])
            wpx = 2 if k < 3 else 1
            y1 = min(BH, y0 + ln)
            band[y0:y1, x0:x0 + wpx, :3] = [tone, tone * 0.97, tone * 0.93]
            band[y0:y1, x0:x0 + wpx, 3] = 1.0
    atlas[k * BH:(k + 1) * BH] = band
_img = bpy.data.images.new("BuSaeed_Beard", W, BH * SHELLS, alpha=True)
_img.pixels = atlas.ravel()
_img.filepath_raw = os.path.join(os.path.dirname(OUT_FBX), "BuSaeed_Beard.png"); _img.file_format = 'PNG'; _img.save()

brows = brows_obj; brows.name = "Brows"; brows.data.name = "Brows"
lashes = lashes_obj; lashes.name = "Lashes"; lashes.data.name = "Lashes"
for _o in (brows, lashes):
    for p_ in _o.data.polygons: p_.use_smooth = True
set_mat(beard, "Beard")
set_mat(eye_white, "EyeWhite"); shade_smooth(eye_white)
set_mat(brows, "Beard"); set_mat(lashes, "Agal")
for o in (skin, hands):
    for p in o.data.polygons: p.use_smooth = True

# ---------------------------------------------------------------- sandals and toes
sand, toes = [], []
for s in (-1, 1):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * 0.092 + s * 0.075, v.co.y * 0.27 - 0.12, v.co.z * 0.02 + 0.01))
    o = new_obj("Sole", bm); bv = o.modifiers.new("Bevel", 'BEVEL'); bv.width = 0.008; bv.segments = 3; apply_mods(o)
    sand.append(o)
    sand.append(capsule("Strap", (s * 0.075 - 0.045, -0.2, 0.03), (s * 0.075 + 0.045, -0.2, 0.03), 0.009, 0.009))
    toes.append(ellipsoid("Toes", (s * 0.075, -0.215, 0.028), (0.04, 0.045, 0.018)))
sandals = join(sand, "Sandals"); set_mat(sandals, "Sandals"); shade_smooth(sandals)
skin = join([skin, hands] + toes + lids, "Skin"); set_mat(skin, "Skin"); shade_smooth(skin)

# ---------------------------------------------------------------- bisht: open cloak over shoulders and upper arms
# Roomier than the body underneath: deep enough front-to-back that the forearms stay inside it until they reach
# the front opening, and wide over the shoulders so the upper arms never poke through.
bisht = loft("BishtShell", [
    (0.36, 0.312, 0.232), (0.8, 0.302, 0.218), (1.05, 0.306, 0.222), (1.2, 0.306, 0.205), (1.3, 0.303, 0.178),
    (1.36, 0.292, 0.162), (1.40, 0.268, 0.15), (1.435, 0.205, 0.128), (1.462, 0.135, 0.108), (1.485, 0.09, 0.09)], seg=96, cap_bottom=False)
bm = bmesh.new(); bm.from_mesh(bisht.data)
def opening(z):
    """Half-angle of the open front: narrow at the collar, opening wide at elbow height so the forearms come
    out through the front (the cloak hangs open over them), then settling to a moderate opening at the hem."""
    if z > 1.3: d = 38
    elif z > 1.18: d = 38 + (1.3 - z) / 0.12 * 34
    elif z > 0.9: d = 72
    elif z > 0.6: d = 72 - (0.9 - z) / 0.3 * 17
    else: d = 55
    return math.radians(d)
dele = []
for f in bm.faces:
    c = f.calc_center_median()
    ang = math.degrees(math.atan2(abs(c.x), -c.y))   # 0 = straight ahead
    if ang < math.degrees(opening(c.z)) or len(f.verts) > 4: dele.append(f)
bmesh.ops.delete(bm, geom=dele, context='FACES')
bm.to_mesh(bisht.data); bm.free()
sm = bisht.modifiers.new("Smooth", 'SMOOTH'); sm.factor = 0.5; sm.iterations = 3
apply_mods(bisht)
# gold zari trim along every open edge (front edges, neckline, hem)
bm = bmesh.new(); bm.from_mesh(bisht.data)
edge_bm = bmesh.new(); vmap = {}
for e in bm.edges:
    if len(e.link_faces) == 1:
        for v in e.verts:
            if v.index not in vmap: vmap[v.index] = edge_bm.verts.new(v.co + v.normal * 0.004)
        edge_bm.edges.new((vmap[e.verts[0].index], vmap[e.verts[1].index]))
bm.free()
trim = new_obj("ZariEdges", edge_bm)
activate(trim); bpy.ops.object.convert(target='CURVE')
trim = bpy.context.view_layer.objects.active
trim.data.bevel_depth = 0.0065; trim.data.bevel_resolution = 2
activate(trim); bpy.ops.object.convert(target='MESH')
zari = bpy.context.view_layer.objects.active; zari.name = "Zari"
set_mat(zari, "Zari"); shade_smooth(zari)
so = bisht.modifiers.new("Thick", 'SOLIDIFY'); so.thickness = 0.006; so.offset = -1
apply_mods(bisht)
bisht.name = "Bisht"; set_mat(bisht, "Bisht"); shade_smooth(bisht)

# Clipping check: any robe vertex in the part of the body the cloak covers (beside or behind, below the
# collar) that sits outside the cloak surface would show through it. Count them so the build reports it.
from mathutils.bvhtree import BVHTree as _BVH
_tree = _BVH.FromObject(bisht, bpy.context.evaluated_depsgraph_get())
_clip = 0
for v in kan.data.vertices:
    p = v.co
    if not (0.4 < p.z < 1.44): continue
    ang = math.atan2(abs(p.x), -p.y)
    if ang < opening(p.z) + math.radians(4): continue          # in (or at the edge of) the open front
    d = Vector((p.x, p.y, 0.0))
    if d.length < 1e-4: continue
    d.normalize()
    hit, n, i, dist = _tree.ray_cast(Vector((0, 0, p.z)) + d * 1.0, -d, 1.0)
    if hit is not None and (hit - Vector((0, 0, p.z))).dot(d) < d.dot(Vector((p.x, p.y, 0))) - 0.001:
        _clip += 1
        if _clip <= 12:
            print(f"  clip at z={p.z:.3f} angle={math.degrees(ang):.0f} r={d.dot(Vector((p.x, p.y, 0))):.3f} cloak_r={(hit - Vector((0, 0, p.z))).dot(d):.3f}")
print("CLIP robe vertices outside the bisht:", _clip)

# ---------------------------------------------------------------- ghutra: smooth draped headcloth (procedural, clip-free)
# A cloth simulation crumpled and clipped through the bisht. Instead the ghutra is built as a smooth surface:
# a cap over the crown, then a drape falling from the agal over the ears, shoulders and back, with soft
# vertical folds. Every point is lifted to sit just outside whatever is beneath it (head, beard, kandura,
# bisht), alternating with smoothing, so it reads as one calm piece of cloth and never clips.
from mathutils.bvhtree import BVHTree
# fit the head ellipsoid the ghutra and agal are built on to the MPFB head (its cranium, above the brows)
_cr = [skin.matrix_world @ v.co for v in skin.data.vertices]
_cr = [p for p in _cr if p.z > LM["EyeL"].z + 0.035 and abs(p.x) < 0.12 and p.y > -0.25]
_top = max(p.z for p in _cr); _ymin = min(p.y for p in _cr); _ymax = max(p.y for p in _cr); _xmax = max(abs(p.x) for p in _cr)
HEAD_C = Vector((0.0, (_ymin + _ymax) / 2, LM["EyeL"].z + 0.012))
HA, HB, HC = _xmax + 0.003, (_ymax - _ymin) / 2 + 0.003, _top - HEAD_C.z + 0.002
print("HEAD FIT", tuple(round(c, 3) for c in HEAD_C), round(HA, 3), round(HB, 3), round(HC, 3))
pin_rx, pin_ry, pin_cy = HA * 0.925, HB * 0.92, HEAD_C.y
zb = HEAD_C.z + HC * math.sqrt(max(0.0, 1 - (pin_rx / HA) ** 2)) + 0.004      # agal level
deps = bpy.context.evaluated_depsgraph_get()
under = [BVHTree.FromObject(o, deps) for o in (skin, beard, kan, bisht)]
CLEAR = 0.007   # cloth sits this far above whatever is beneath it

def lift(p):
    """Move p straight out from the body axis until it is CLEAR outside the outermost surface beneath it."""
    axis = Vector((0.0, pin_cy if p.z > 1.53 else 0.0, p.z))
    d = Vector((p.x - axis.x, p.y - axis.y, 0.0))
    if d.length < 1e-5:
        return p
    d.normalize()
    outer = None
    for tree in under:
        hit, n, idx, dist = tree.ray_cast(axis + d * 1.0, -d, 1.0)
        if hit is not None:
            r = (hit - axis).dot(d)
            outer = r if outer is None else max(outer, r)
    r_now = (p - axis).dot(d)
    if outer is not None and r_now < outer + CLEAR:
        return p + d * (outer + CLEAR - r_now)
    return p

def ring_dir(phi):            # phi = 0 straight ahead (-Y), clockwise seen from above
    return Vector((math.sin(phi), -math.cos(phi), 0.0))

bm = bmesh.new()
# cap: elliptical rings from the crown down to the agal, all the way round
cap_rows, seg = 8, 48
z_top = HEAD_C.z + HC + 0.006
cap = []
for j in range(cap_rows + 1):
    z = z_top - (z_top - zb) * (j / cap_rows) ** 1.2
    s = math.sqrt(max(0.0, 1 - ((z - HEAD_C.z) / HC) ** 2))
    rx, ry = HA * s + 0.006, HB * s + 0.006
    row = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        row.append(bm.verts.new((math.sin(a) * rx, pin_cy - math.cos(a) * ry, z)))
    cap.append(row)
for row in cap[1:]:                     # the real head is not an ellipsoid: lift the cap clear of it everywhere
    for v in row: v.co = lift(v.co)
for j in range(cap_rows):
    for i in range(seg):
        bm.faces.new((cap[j][i], cap[j][(i + 1) % seg], cap[j + 1][(i + 1) % seg], cap[j + 1][i]))

# drape: open in front for the face, longest down the back, front edges falling onto the chest
phi0 = math.radians(56)
cols, rows = 52, 26
def hem_z(w):                 # w: 0 at the back, 1 at the front edges
    return 1.235 + 0.135 * math.sin(math.pi * w) - 0.035 * w ** 2
drape = []
for j in range(rows + 1):
    t = j / rows
    row = []
    for i in range(cols + 1):
        phi = phi0 + (2 * math.pi - 2 * phi0) * i / cols
        w = abs(phi - math.pi) / (math.pi - phi0)
        z = zb - (zb - hem_z(w)) * t
        e = t * t * (3 - 2 * t)
        rx = (pin_rx + 0.009) + (0.175 - pin_rx) * e
        ry = (pin_ry + 0.009) + (0.165 - pin_ry) * e
        d = ring_dir(phi)
        row.append(Vector((d.x * rx, pin_cy + d.y * ry, z)))
    drape.append(row)

# settle onto the body: lift clear, smooth, repeat (top row stays pinned under the agal)
for it in range(8):
    for j in range(1, rows + 1):
        for i in range(cols + 1):
            drape[j][i] = lift(drape[j][i])
    if it == 7:
        break
    sm_rows = [r[:] for r in drape]
    for j in range(1, rows + 1):
        for i in range(cols + 1):
            nb = [drape[j - 1][i]]
            if j < rows: nb.append(drape[j + 1][i])
            if i > 0: nb.append(drape[j][i - 1])
            if i < cols: nb.append(drape[j][i + 1])
            avg = sum(nb, Vector()) / len(nb)
            sm_rows[j][i] = drape[j][i].lerp(avg, 0.55)
    drape = sm_rows

# soft vertical folds that deepen toward the hem, then one last lift so no fold dips into the bisht
for j in range(1, rows + 1):
    t = j / rows
    for i in range(cols + 1):
        phi = phi0 + (2 * math.pi - 2 * phi0) * i / cols
        p = drape[j][i]
        out = Vector((p.x, p.y - (pin_cy if p.z > 1.53 else 0.0), 0.0))
        if out.length > 1e-5:
            out.normalize()
            fold = 0.0075 * (t ** 1.3) * (math.sin(phi * 11.0) * 0.7 + math.sin(phi * 5.0 + 1.3) * 0.3)
            drape[j][i] = lift(p + out * fold)

dv = [[bm.verts.new(p) for p in row] for row in drape]
for j in range(rows):
    for i in range(cols):
        bm.faces.new((dv[j][i], dv[j][i + 1], dv[j + 1][i + 1], dv[j + 1][i]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
ghutra = new_obj("Ghutra", bm)
# make every face point away from the head/body, then give the cloth a little thickness outward
for p in ghutra.data.polygons:
    c = p.center
    axis = Vector((0.0, pin_cy if c.z > 1.53 else 0.0, c.z if c.z < zb else HEAD_C.z))
    if p.normal.dot(c - axis) < 0:
        p.flip()
ghutra.data.update()
so = ghutra.modifiers.new("Thick", 'SOLIDIFY'); so.thickness = 0.004; so.offset = 1
apply_mods(ghutra)
ghutra = join([ghutra] + eyes_white, "Ghutra")
set_mat(ghutra, "Ghutra"); shade_smooth(ghutra)

# ---------------------------------------------------------------- agal: double black cord ring over the ghutra crown
agal_parts = []
for z, rx, ry in ((zb + 0.004, pin_rx + 0.012, pin_ry + 0.012), (zb + 0.022, pin_rx + 0.004, pin_ry + 0.004)):
    pts = []
    for i in range(65):
        a = 2 * math.pi * i / 64
        pts.append((math.sin(a) * rx, pin_cy - math.cos(a) * ry, z + 0.006 * math.cos(a) * -1))   # front sits a touch lower
    agal_parts.append(tube_curve("AgalRing", pts, 0.0085, res=4))
under.append(BVHTree.FromObject(ghutra, bpy.context.evaluated_depsgraph_get()))   # cords lie ON the ghutra
for s in (-1, 1):   # the two tassel cords hanging down the back
    cord = [Vector((s * 0.02, pin_cy + pin_ry + 0.01, zb + 0.01))]
    for k in range(1, 9):
        z = zb + 0.01 - (zb + 0.01 - 1.44) * k / 8
        cord.append(lift(Vector((s * (0.02 + 0.016 * k / 8), 0.05, z))) + Vector((0, 0.004, 0)))
    agal_parts.append(tube_curve("AgalCord", [tuple(c) for c in cord], 0.0045))
agal = join(agal_parts + eyes_dark, "Agal")
set_mat(agal, "Agal"); shade_smooth(agal)

kandura = join([kan] + kan_details, "Kandura"); set_mat(kandura, "Kandura"); shade_smooth(kandura)
beard = bpy.data.objects["Beard"]

# ---------------------------------------------------------------- hidden geometry: the crown is entirely under the ghutra cap
_bm = bmesh.new(); _bm.from_mesh(skin.data)
bmesh.ops.delete(_bm, geom=[v for v in _bm.verts if v.co.z > zb + 0.014], context='VERTS')
_bm.to_mesh(skin.data); _bm.free()
decimate(skin, 11500)                                     # Quest budget for face, neck and hands

# ---------------------------------------------------------------- skin: real skin texture (MakeHuman system assets, CC0)
# MakeHuman's aged male skins share the MPFB body's UV layout. Blending the light and dark old-male skins gives a
# weathered Gulf complexion with real pores, age spots and lip colour; a slight warm tint stands in for the sun.
import numpy as _np
_SK = os.path.join(os.environ["APPDATA"], "Blender Foundation", "Blender", "5.2", "extensions", ".user", "blender_org", "mpfb", "data", "skins")
_a = bpy.data.images.load(os.path.join(_SK, "old_caucasian_male", "old_lightskinned_male_diffuse.png"))
_b = bpy.data.images.load(os.path.join(_SK, "old_african_male", "old_darkskinned_male_diffuse.png"))
_pa = _np.array(_a.pixels[:], dtype=_np.float32).reshape(_a.size[1], _a.size[0], 4)
_pb = _np.array(_b.pixels[:], dtype=_np.float32).reshape(_b.size[1], _b.size[0], 4)
_mix = _pa * 0.45 + _pb * 0.55
_mix[..., 0] *= 1.05; _mix[..., 1] *= 0.99; _mix[..., 2] *= 0.92
_mix = _np.clip(_mix, 0, 1); _mix[..., 3] = 1.0
img = bpy.data.images.new("BuSaeed_Skin", _a.size[0], _a.size[1])
img.pixels = _mix.ravel()
SKIN_PNG = os.path.join(os.path.dirname(OUT_FBX), "BuSaeed_Skin.png")
img.filepath_raw = SKIN_PNG; img.file_format = 'PNG'; img.save()
print("SKIN", SKIN_PNG, img.size[:])
# the eye, eyebrow and eyelash textures go with the model
import shutil as _sh
_D = os.path.dirname(_SK)
for _src, _dst in (("eyes/materials/brown_eye.png", "BuSaeed_Eye.png"), ("eyebrows/eyebrow001/eyebrow001.png", "BuSaeed_Brows.png"),
                   ("eyelashes/eyelashes01/eyelashes01.png", "BuSaeed_Lashes.png")):
    _sh.copyfile(os.path.join(_D, _src), os.path.join(os.path.dirname(OUT_FBX), _dst))
# an elder's brows: the pack's dark brow hair turned salt-and-pepper grey to match the beard
_bi = bpy.data.images.load(os.path.join(os.path.dirname(OUT_FBX), "BuSaeed_Brows.png"))
_bp = _np.array(_bi.pixels[:], dtype=_np.float32).reshape(_bi.size[1], _bi.size[0], 4)
_lum = _bp[..., :3].mean(axis=2, keepdims=True)
_bp[..., :3] = _np.clip(0.42 + _lum * 0.9, 0, 1) * _np.array([1.0, 0.98, 0.95])
_bi.pixels = _bp.ravel(); _bi.save()
_tex = M["Skin"].node_tree.nodes.new("ShaderNodeTexImage"); _tex.image = img
M["Skin"].node_tree.links.new(_tex.outputs["Color"], M["Skin"].node_tree.nodes["Principled BSDF"].inputs["Base Color"])

set_mat(mouth, "Mouth"); shade_smooth(mouth)
final = {n: bpy.data.objects[n] for n in ("Kandura", "Bisht", "Zari", "Skin", "Beard", "Ghutra", "Agal", "Sandals", "EyeWhite", "Mouth", "Brows", "Lashes")}
for o in list(bpy.data.objects):
    if o.name not in final: bpy.data.objects.remove(o, do_unlink=True)

# ---------------------------------------------------------------- previews
tris = {n: sum(len(p.vertices) - 2 for p in o.data.polygons) for n, o in final.items()}
print("TRIS", tris, "TOTAL", sum(tris.values()))
world = bpy.data.worlds.new("W"); scn.world = world; world.color = (0.35, 0.33, 0.3)
scn.render.engine = 'BLENDER_WORKBENCH'
scn.display.shading.light = 'STUDIO'; scn.display.shading.color_type = 'TEXTURE'
scn.display.shading.show_cavity = True; scn.display.shading.show_shadows = True
scn.render.resolution_x = 900; scn.render.resolution_y = 1300; scn.render.film_transparent = False
camd = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", camd); col.objects.link(cam); scn.camera = cam
def shot(file, loc, target, lens=50, res=(900, 1300)):
    scn.render.resolution_x, scn.render.resolution_y = res
    cam.location = loc; camd.lens = lens
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    scn.render.filepath = os.path.join(OUT_DIR, file); bpy.ops.render.render(write_still=True)
shot("bs_front.png", (0.0, -3.4, 1.05), (0, 0, 0.92), 45)
shot("bs_threequarter.png", (1.9, -2.6, 1.3), (0, 0, 0.95), 45)
shot("bs_back.png", (0.6, 3.3, 1.2), (0, 0, 0.95), 45)
shot("bs_face.png", (0.18, -0.75, 1.68), (0, -0.05, 1.65), 60, (900, 900))
shot("bs_hands.png", (0.25, -0.75, 1.05), (0.0, -0.18, 1.0), 70, (900, 900))
shot("bs_face_close.png", (0.07, -0.46, 1.675), (0, -0.07, 1.66), 75, (900, 900))
shot("bs_face_side.png", (0.45, -0.32, 1.67), (0, -0.05, 1.65), 85, (900, 900))
bpy.data.objects.remove(cam, do_unlink=True)

# ---------------------------------------------------------------- export
for o in bpy.context.view_layer.objects: o.select_set(o.name in final)
bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                         use_mesh_modifiers=True, add_leaf_bones=False, path_mode='STRIP')
print("EXPORTED", OUT_FBX)
