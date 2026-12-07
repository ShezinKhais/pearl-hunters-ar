"""Emirati coffee set and incense burner, built headless in Blender and exported as FBX for Unity:
  Dallah.fbx    brass coffee pot: flared foot, bulbous belly, engraved waist belt, tall neck, tiered minaret
                lid with finial, long crescent beak spout with crest and hinge, scrolled riveted handle
  Finjan.fbx    handleless porcelain cup with foot ring and rolled rim (decor band is a Unity texture)
  Tray.fbx      round brass seeniya with rolled lip and an engraved face (pattern is a Unity texture)
  Mabkhara.fbx  wooden incense burner: ball feet, stepped plinth, tapered body with brass studs, corner
                strips and mirror inlays, flared crown, metal bowl with glowing coals
Object names are material slots read by Unity (Editor/PropModels.cs). Z up, front = -Y (Unity +Z).
Usage: blender -b --factory-startup --python coffee_set.py -- <out_dir> <preview_dir>"""
import bpy, bmesh, math, sys, os
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index("--") + 1]
PREVIEW = sys.argv[sys.argv.index("--") + 2]
TAU = math.tau


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def obj(name, bm, smooth=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    if smooth:
        for p in me.polygons: p.use_smooth = True
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def activate(o):
    for x in bpy.context.view_layer.objects: x.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o


def apply_mods(o):
    activate(o)
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)


def join(objs, name):
    objs = [o for o in objs if o is not None]
    for x in bpy.context.view_layer.objects: x.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = name; o.data.name = name
    return o


def lathe(name, profile, seg=40, uv_v=None, cap=False):
    """Revolve (r, z) points round Z. UV: u = angle, v = given per profile point (default: arc length)."""
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    if uv_v is None:
        acc = [0.0]
        for i in range(1, len(profile)):
            acc.append(acc[-1] + math.dist(profile[i], profile[i - 1]))
        uv_v = [a / max(acc[-1], 1e-6) for a in acc]
    rings = []
    for (r, z) in profile:
        rings.append([bm.verts.new((math.cos(TAU * i / seg) * r, math.sin(TAU * i / seg) * r, z)) for i in range(seg)])
    for j in range(len(profile) - 1):
        for i in range(seg):
            i2 = (i + 1) % seg
            f = bm.faces.new((rings[j][i], rings[j][i2], rings[j + 1][i2], rings[j + 1][i]))
            for loop, (uu, vv) in zip(f.loops, ((i / seg, uv_v[j]), ((i + 1) / seg, uv_v[j]), ((i + 1) / seg, uv_v[j + 1]), (i / seg, uv_v[j + 1]))):
                loop[uvl].uv = (uu, vv)
    # No normal recalculation: a profile drawn upward/outward faces out, one drawn downward/inward faces in,
    # which is exactly what inner walls (cup, bowl, rolled lips) need.
    return obj(name, bm)


def torus(name, R, r, z, seg=40, side=6, center=(0, 0)):
    bm = bmesh.new()
    rings = []
    for i in range(seg):
        a = TAU * i / seg
        c = Vector((center[0] + math.cos(a) * R, center[1] + math.sin(a) * R, z))
        out = Vector((math.cos(a), math.sin(a), 0))
        rings.append([bm.verts.new(c + out * math.cos(TAU * k / side) * r + Vector((0, 0, math.sin(TAU * k / side) * r))) for k in range(side)])
    for i in range(seg):
        for k in range(side):
            bm.faces.new((rings[i][k], rings[(i + 1) % seg][k], rings[(i + 1) % seg][(k + 1) % side], rings[i][(k + 1) % side]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj(name, bm)


def sphere(name, c, r, s=(1, 1, 1), seg=8, rings=5):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1)
    for v in bm.verts: v.co = Vector((v.co.x * r * s[0], v.co.y * r * s[1], v.co.z * r * s[2])) + Vector(c)
    return obj(name, bm)


def box(name, c, size, bevel=0.0, taper_top=1.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        k = taper_top if v.co.z > 0 else 1.0
        v.co = Vector((v.co.x * size[0] * k, v.co.y * size[1] * k, v.co.z * size[2])) + Vector(c)
    o = obj(name, bm, smooth=False)
    if bevel > 0:
        b = o.modifiers.new("Bevel", 'BEVEL'); b.width = bevel; b.segments = 2; b.limit_method = 'ANGLE'
        apply_mods(o)
    box_uv(o)
    return o


def box_uv(o, tile=0.1):
    """Box projection (1 UV unit = tile metres) so wood grain and textures map onto box-built parts."""
    me = o.data
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    for p in me.polygons:
        n = p.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            a, b = [co[i] for i in range(3) if i != ax]
            uv[li].uv = (a / tile, b / tile)


def tube(name, pts, r0, r1, res=4, flat=1.0):
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'
    sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts):
        t = i / (len(pts) - 1)
        sp.points[i].co = (*p, 1); sp.points[i].radius = (r0 + (r1 - r0) * t) / r0
    cu.bevel_depth = r0; cu.bevel_resolution = res; cu.use_fill_caps = True
    o = bpy.data.objects.new(name, cu); bpy.context.scene.collection.objects.link(o)
    activate(o); bpy.ops.object.convert(target='MESH')
    o = bpy.context.view_layer.objects.active
    for p in o.data.polygons: p.use_smooth = True
    return o


def catmull(pts, steps=8):
    out = []
    for i in range(len(pts) - 1):
        p0 = Vector(pts[max(0, i - 1)]); p1 = Vector(pts[i]); p2 = Vector(pts[i + 1]); p3 = Vector(pts[min(len(pts) - 1, i + 2)])
        for s in range(steps):
            t = s / steps; t2 = t * t; t3 = t2 * t
            out.append(tuple(0.5 * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3)))
    out.append(tuple(pts[-1]))
    return out


def empty(name, loc):
    e = bpy.data.objects.new(name, None)
    e.location = loc; bpy.context.scene.collection.objects.link(e)
    return e


def export(path, names):
    for x in bpy.context.view_layer.objects: x.select_set(x.name in names)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                             object_types={'MESH', 'EMPTY'}, add_leaf_bones=False, path_mode='STRIP')
    print("EXPORTED", path, sorted(names))


def tris(names):
    return sum(sum(len(p.vertices) - 2 for p in bpy.data.objects[n].data.polygons) for n in names if bpy.data.objects[n].type == 'MESH')


def preview(file, size, target, dist, elev=18, azim=-35, lens=60, res=(900, 900)):
    """Quick Workbench render with per-object colours so the shape reads."""
    scn = bpy.context.scene
    if scn.world is None: scn.world = bpy.data.worlds.new("W")
    scn.world.color = (0.18, 0.17, 0.16)
    scn.render.engine = 'BLENDER_WORKBENCH'
    sh = scn.display.shading
    sh.light = 'STUDIO'; sh.color_type = 'OBJECT'; sh.show_cavity = True; sh.cavity_type = 'BOTH'; sh.show_shadows = True
    scn.render.resolution_x, scn.render.resolution_y = res
    cd = bpy.data.cameras.new("C"); cd.lens = lens
    cam = bpy.data.objects.new("C", cd); scn.collection.objects.link(cam); scn.camera = cam
    a, e = math.radians(azim), math.radians(elev)
    cam.location = Vector(target) + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * dist
    cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scn.render.filepath = os.path.join(PREVIEW, file)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)


COL = {"Brass": (0.80, 0.62, 0.28, 1), "Copper": (0.72, 0.40, 0.22, 1), "Engraved": (0.62, 0.46, 0.20, 1),
       "Dark": (0.12, 0.09, 0.06, 1), "Porcelain": (0.95, 0.94, 0.90, 1), "Decor": (0.30, 0.42, 0.72, 1),
       "Wood": (0.30, 0.18, 0.10, 1), "Mirror": (0.70, 0.85, 0.95, 1), "Coal": (0.9, 0.35, 0.1, 1), "Bowl": (0.35, 0.33, 0.30, 1)}


def tint(o):
    o.color = COL.get(o.name.split("_")[0], (0.7, 0.7, 0.7, 1))


# =====================================================================================================  DALLAH
reset()
# Outer body as one continuous revolved profile (r, z). Foot, belly, waist, shoulder, neck, rim.
body_profile = [
    (0.0005, 0.000), (0.058, 0.000), (0.064, 0.002), (0.066, 0.006), (0.064, 0.011),      # foot ring
    (0.056, 0.016), (0.049, 0.022), (0.048, 0.028),                                         # foot neck
    (0.056, 0.036), (0.068, 0.046), (0.079, 0.060), (0.086, 0.076), (0.088, 0.092),         # lower belly
    (0.085, 0.108), (0.078, 0.122), (0.068, 0.133), (0.061, 0.140),                         # into the waist
    (0.060, 0.152), (0.066, 0.162), (0.073, 0.174), (0.076, 0.186), (0.074, 0.198),         # upper body
    (0.066, 0.209), (0.056, 0.218), (0.047, 0.228), (0.042, 0.240), (0.039, 0.255),         # shoulder into neck
    (0.039, 0.268), (0.041, 0.279), (0.046, 0.289), (0.051, 0.296), (0.052, 0.300),         # flaring mouth
    (0.049, 0.302), (0.045, 0.297), (0.041, 0.284)]                                         # rolled inner lip
body = lathe("Brass_Body", body_profile, seg=56)

# Engraved belt round the waist (the hizam) and a narrower engraved band on the neck.
belt = lathe("Engraved_Belt", [(0.0628, 0.1395), (0.0640, 0.1410), (0.0642, 0.1460), (0.0640, 0.1510), (0.0628, 0.1525)],
             seg=56, uv_v=[0.0, 0.08, 0.5, 0.92, 1.0])
neckband = lathe("Engraved_Neck", [(0.0404, 0.2550), (0.0414, 0.2565), (0.0416, 0.2615), (0.0414, 0.2665), (0.0404, 0.2680)],
                 seg=56, uv_v=[0.0, 0.08, 0.5, 0.92, 1.0])
# Copper bead rings marking each section, as on hand-beaten dallahs.
beads = [torus("Copper_Bead", R, r, z) for (R, r, z) in
         ((0.0655, 0.0028, 0.0060), (0.0490, 0.0022, 0.0275), (0.0635, 0.0025, 0.1385), (0.0635, 0.0025, 0.1535),
          (0.0575, 0.0022, 0.2165), (0.0410, 0.0020, 0.2530), (0.0410, 0.0020, 0.2700), (0.0515, 0.0024, 0.2985))]

# Lid: a stepped minaret dome on a seat ring, with three bead tiers and a pointed finial.
lid_profile = [
    (0.0525, 0.3010), (0.0535, 0.3040), (0.0520, 0.3070), (0.0470, 0.3090),                 # seat ring
    (0.0450, 0.3140), (0.0420, 0.3220), (0.0380, 0.3280),                                   # first dome
    (0.0355, 0.3300), (0.0360, 0.3330), (0.0330, 0.3350),                                   # tier
    (0.0300, 0.3400), (0.0260, 0.3480), (0.0225, 0.3530),                                   # second dome
    (0.0210, 0.3550), (0.0215, 0.3580), (0.0190, 0.3600),                                   # tier
    (0.0160, 0.3650), (0.0120, 0.3720), (0.0090, 0.3770),                                   # third dome
    (0.0085, 0.3800), (0.0095, 0.3830), (0.0080, 0.3860),                                   # finial collar
    (0.0055, 0.3900), (0.0040, 0.3980), (0.0026, 0.4080), (0.0012, 0.4170), (0.0002, 0.4210)]   # spire
lid = lathe("Brass_Lid", lid_profile, seg=40)
lid_beads = [torus("Copper_LidBead", R, r, z, seg=32, side=6) for (R, r, z) in
             ((0.0530, 0.0022, 0.3040), (0.0355, 0.0018, 0.3318), (0.0212, 0.0015, 0.3568), (0.0090, 0.0014, 0.3815))]
finial_ball = sphere("Copper_FinialBall", (0, 0, 0.3925), 0.0058, seg=20, rings=12)

# Spout: the long crescent "beak" from the lower belly, rising past the shoulder and hooking forward.
spout_path = catmull([(0, -0.080, 0.070), (0, -0.104, 0.092), (0, -0.124, 0.130), (0, -0.136, 0.180),
                      (0, -0.146, 0.226), (0, -0.160, 0.262), (0, -0.181, 0.288), (0, -0.204, 0.300), (0, -0.224, 0.302)], 5)
spout = tube("Brass_Spout", spout_path, 0.0175, 0.0062, res=3)
# a raised crest along the top of the beak, tallest near the tip, like the dallah's "bird" spout
crest_pts = []
bm = bmesh.new()
n = len(spout_path)
prev_top = prev_bot = None
i0 = int(n * 0.55)   # the crest runs along the upper, outward-curving part toward the tip
for i in range(i0, n):
    p = Vector(spout_path[i]); t = (i - i0) / (n - 1 - i0)
    tangent = (Vector(spout_path[min(n - 1, i + 1)]) - Vector(spout_path[max(0, i - 1)])).normalized()
    # the spout lies in the YZ plane, so "up" is the in-plane perpendicular pointing skyward at the tip
    up = Vector((0.0, tangent.z, -tangent.y)).normalized()
    if up.z < 0: up = -up
    r = 0.0175 + (0.0062 - 0.0175) * (i / (n - 1))
    h = 0.0015 + 0.0055 * math.sin(math.pi * min(1.0, t * 1.1)) ** 0.7
    bot = bm.verts.new(p + up * (r * 0.6)); top = bm.verts.new(p + up * (r + h))
    if prev_top is not None: bm.faces.new((prev_bot, bot, top, prev_top))
    prev_top, prev_bot = top, bot
crest = obj("Brass_Crest", bm)
sm = crest.modifiers.new("Thick", 'SOLIDIFY'); sm.thickness = 0.0022; sm.offset = 0
apply_mods(crest)
# lip ring at the mouth of the beak and a dark opening so it reads hollow
tip = Vector(spout_path[-1]); tip_dir = (Vector(spout_path[-1]) - Vector(spout_path[-3])).normalized()
lip = tube("Copper_SpoutLip", [tuple(tip - tip_dir * 0.004), tuple(tip + tip_dir * 0.0015)], 0.0072, 0.0072, res=3)
mouth = sphere("Dark_SpoutMouth", (0, 0, 0), 0.0052, (1, 0.35, 1), seg=16, rings=8)
mouth.data.transform(Matrix.Translation(tip + tip_dir * 0.0012) @ tip_dir.to_track_quat('Y', 'Z').to_matrix().to_4x4())
# collar where the spout meets the belly, and a strut tying the spout to the neck
collar = tube("Copper_SpoutCollar", [(0, -0.074, 0.066), (0, -0.090, 0.080)], 0.0215, 0.020, res=4)
strut = tube("Brass_Strut", catmull([(0, -0.044, 0.236), (0, -0.090, 0.238), (0, -0.142, 0.226)], 6), 0.0035, 0.0035, res=3)
strut_ends = [sphere("Copper_Rivet", (0, -0.044, 0.236), 0.0045), sphere("Copper_Rivet", (0, -0.142, 0.226), 0.0042)]

# Handle: a scrolled strap on the back, from the neck down to the belly, with a thumb rest and riveted plates.
handle_path = catmull([(0, 0.040, 0.276), (0, 0.078, 0.286), (0, 0.112, 0.268), (0, 0.124, 0.230), (0, 0.118, 0.186),
                       (0, 0.104, 0.146), (0, 0.094, 0.114), (0, 0.088, 0.094)], 5)
handle = tube("Brass_Handle", handle_path, 0.0068, 0.0058, res=2)
handle.scale = (0.55, 1, 1); apply_mods(handle)   # flatten into a strap
activate(handle); bpy.ops.object.transform_apply(scale=True)
scroll = tube("Brass_HandleScroll", catmull([(0, 0.088, 0.094), (0, 0.080, 0.084), (0, 0.090, 0.074), (0, 0.098, 0.082), (0, 0.092, 0.090)], 6), 0.0042, 0.0030, res=3)
thumb = sphere("Copper_ThumbRest", (0, 0.084, 0.292), 0.0075, (0.9, 1.1, 0.7))
plates = [sphere("Copper_HandlePlate", (0, 0.042, 0.274), 0.012, (0.75, 0.25, 1.0)),
          sphere("Copper_HandlePlate", (0, 0.086, 0.100), 0.013, (0.75, 0.25, 1.0))]
rivets = [sphere("Copper_Rivet", (sx, y, z), 0.0024) for (sx, y, z) in
          ((-0.005, 0.045, 0.278), (0.005, 0.045, 0.270), (-0.005, 0.089, 0.104), (0.005, 0.089, 0.096))]
# lid hinge on the back of the rim, linking lid to handle
hinge = tube("Copper_Hinge", [(-0.009, 0.052, 0.3035), (0.009, 0.052, 0.3035)], 0.0034, 0.0034, res=3)
hinge_tab = box("Brass_HingeTab", (0, 0.046, 0.3045), (0.012, 0.014, 0.003), bevel=0.0008)

parts = {}
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': continue
    parts.setdefault(o.name.split("_")[0].split(".")[0], []).append(o)
final = []
for key, objs in parts.items():
    final.append(join(objs, key).name)
spout_tip = empty("SpoutTip", tuple(tip + tip_dir * 0.006))
for nme in final: tint(bpy.data.objects[nme])
print("DALLAH TRIS", tris(final), "spout tip (blender)", tuple(round(c, 4) for c in spout_tip.location))
preview("cs_dallah.png", None, (0, -0.04, 0.2), 0.85, elev=12, azim=-60)
preview("cs_dallah_detail.png", None, (0, -0.10, 0.27), 0.38, elev=20, azim=-80)
for _n in list(final):                                   # Quest budget: the pot stays smooth at about 7k triangles
    _o = bpy.data.objects[_n]; _t = sum(len(p.vertices) - 2 for p in _o.data.polygons)
    if _t > 2500:
        _d = _o.modifiers.new("Budget", 'DECIMATE'); _d.ratio = max(0.35, 2500.0 / _t if _n != "Brass" else 4200.0 / _t); apply_mods(_o)
print("DALLAH TRIS AFTER", tris(final))
export(os.path.join(OUT, "Dallah.fbx"), set(final) | {"SpoutTip"})

# =====================================================================================================  FINJAN
reset()
outer = [(0.0150, 0.0000), (0.0172, 0.0008), (0.0180, 0.0030), (0.0172, 0.0055),          # foot ring
         (0.0185, 0.0065), (0.0215, 0.0120), (0.0250, 0.0220), (0.0282, 0.0340),
         (0.0302, 0.0430), (0.0312, 0.0480), (0.0316, 0.0502)]                              # flaring to the rim
rim = [(0.0316, 0.0502), (0.0318, 0.0512), (0.0310, 0.0520), (0.0300, 0.0516)]               # rolled rim
inner = [(0.0300, 0.0516), (0.0292, 0.0470), (0.0272, 0.0370), (0.0240, 0.0250), (0.0200, 0.0140),
         (0.0160, 0.0085), (0.0005, 0.0075)]
base = [(0.0005, 0.0010), (0.0140, 0.0010), (0.0150, 0.0000)]
# outer wall carries the decoration (v runs foot 0 -> rim 1)
lathe("Decor_Outer", outer, seg=40, uv_v=[min(1.0, max(0.0, (z - 0.004) / 0.047)) for _, z in outer])
lathe("Porcelain_Rim", rim, seg=40)
lathe("Porcelain_Inner", inner, seg=40)
lathe("Porcelain_Base", base, seg=40)   # drawn outward along the underside: faces down
final = [join([o for o in bpy.context.scene.objects if o.name.startswith(k)], k).name for k in ("Decor", "Porcelain")]
for nme in final: tint(bpy.data.objects[nme])
print("FINJAN TRIS", tris(final))
preview("cs_finjan.png", None, (0, 0, 0.026), 0.2, elev=22, azim=-30)
export(os.path.join(OUT, "Finjan.fbx"), set(final))

# =====================================================================================================  TRAY
reset()
R = 0.28
# engraved face: a flat disc with planar UVs (pattern texture in Unity), slightly dished
bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
seg, rings = 64, 10
center = bm.verts.new((0, 0, 0.0055))
ring_vs = []
for j in range(1, rings + 1):
    rr = (R - 0.012) * j / rings
    z = 0.0055 + 0.0012 * (rr / R) ** 2
    ring_vs.append([bm.verts.new((math.cos(TAU * i / seg) * rr, math.sin(TAU * i / seg) * rr, z)) for i in range(seg)])
def puv(v): return (v.co.x / (2 * (R - 0.012)) + 0.5, v.co.y / (2 * (R - 0.012)) + 0.5)
for i in range(seg):
    f = bm.faces.new((center, ring_vs[0][i], ring_vs[0][(i + 1) % seg]))
    for l in f.loops: l[uvl].uv = puv(l.vert)
for j in range(rings - 1):
    for i in range(seg):
        f = bm.faces.new((ring_vs[j][i], ring_vs[j + 1][i], ring_vs[j + 1][(i + 1) % seg], ring_vs[j][(i + 1) % seg]))
        for l in f.loops: l[uvl].uv = puv(l.vert)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
face = obj("Engraved_Face", bm)
for p in face.data.polygons:
    if p.normal.z < 0: p.flip()
# rim wall, rolled lip and underside
rim = lathe("Brass_Rim", [(R + 0.008, 0.0275), (R + 0.004, 0.0240), (R - 0.001, 0.0160), (R - 0.006, 0.0085), (R - 0.012, 0.0067)], seg=64)
sm = rim.modifiers.new("T", 'SOLIDIFY'); sm.thickness = 0.0016; sm.offset = 1; apply_mods(rim)   # seen from inside and out
torus("Brass_Lip", R + 0.009, 0.0042, 0.0285, seg=64, side=8)
lathe("Brass_Under", [(0.0005, 0.0000), (R - 0.020, 0.0000), (R - 0.006, 0.0020), (R + 0.002, 0.0150), (R + 0.006, 0.0250)], seg=64)
torus("Copper_RimBead", R - 0.008, 0.0016, 0.0080, seg=64, side=8)
final = [join([o for o in bpy.context.scene.objects if o.name.startswith(k)], k).name for k in ("Engraved", "Brass", "Copper")]
for nme in final: tint(bpy.data.objects[nme])
print("TRAY TRIS", tris(final))
preview("cs_tray.png", None, (0, 0, 0.01), 0.9, elev=35, azim=-20)
for _n in list(final):                                   # Quest budget
    _o = bpy.data.objects[_n]; _t = sum(len(p.vertices) - 2 for p in _o.data.polygons); _share = _t / max(1, tris(final))
    if _t > 600 and tris(final) > 2600:
        _d = _o.modifiers.new("Budget", 'DECIMATE'); _d.ratio = max(0.3, 2600 / max(1, tris(final))); apply_mods(_o)
print("TRAY TRIS AFTER", tris(final))
export(os.path.join(OUT, "Tray.fbx"), set(final))

# =====================================================================================================  MABKHARA
reset()
W = 0.165
for (x, y) in ((1, 1), (1, -1), (-1, 1), (-1, -1)):                                     # ball feet
    sphere("Brass_Foot", (x * (W / 2 - 0.012), y * (W / 2 - 0.012), 0.009), 0.0095, (1, 1, 0.95))
box("Wood_Plinth", (0, 0, 0.026), (W, W, 0.018), bevel=0.003)
box("Wood_Plinth2", (0, 0, 0.040), (W - 0.016, W - 0.016, 0.012), bevel=0.002)
box("Wood_Body", (0, 0, 0.106), (0.128, 0.128, 0.120), bevel=0.003, taper_top=0.86)   # tapers upward
box("Wood_Neck", (0, 0, 0.172), (0.112, 0.112, 0.014), bevel=0.002)
box("Wood_Crown", (0, 0, 0.196), (0.112, 0.112, 0.036), bevel=0.003, taper_top=1.34)  # flares outward
box("Wood_Lip", (0, 0, 0.2185), (0.152, 0.152, 0.009), bevel=0.002)
# brass corner strips running up the tapered body
for (x, y) in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
    bm = bmesh.new()
    p0 = Vector((x * 0.064, y * 0.064, 0.046)); p1 = Vector((x * 0.055, y * 0.055, 0.166))
    s = Vector((-y, x, 0)).normalized() * 0.006
    a, b, c, d = (bm.verts.new(p0 - s), bm.verts.new(p0 + s), bm.verts.new(p1 + s), bm.verts.new(p1 - s))
    bm.faces.new((a, b, c, d))
    o = obj("Brass_Corner", bm)
    sm = o.modifiers.new("T", 'SOLIDIFY'); sm.thickness = 0.0016; sm.offset = 1; apply_mods(o)
# each face: a diamond of brass studs round a little mirror inlay, plus a stud border
for f in range(4):
    rot = Matrix.Rotation(f * math.pi / 2, 4, 'Z')
    def onface(u, z, out=0.0):
        k = 1.0 - (z - 0.046) / 0.120 * (1 - 0.86)        # follow the taper
        return tuple(rot @ Vector((u * k, -(0.064 * k) - out, z)))
    def faced(o, c):
        c = Vector(c)
        o.data.transform(Matrix.Translation(c) @ rot @ Matrix.Translation(-c))
        return o
    def at(u, z, out=0.0):
        # position on the un-rotated front face; faced() then turns it round to face f
        k = 1.0 - (z - 0.046) / 0.120 * (1 - 0.86)
        return (u * k, -(0.064 * k) - out, z)
    o = sphere("Mirror_Inlay", at(0, 0.106, 0.001), 0.011, (1.0, 0.18, 1.35), seg=4, rings=2); faced(o, (0, 0, 0))
    for (u, z) in ((0, 0.130), (0.022, 0.106), (0, 0.082), (-0.022, 0.106)):
        faced(sphere("Brass_Stud", at(u, z, 0.001), 0.0042, (1, 0.6, 1)), (0, 0, 0))
    for i in range(7):
        u = -0.045 + i * 0.015
        faced(sphere("Brass_Stud", at(u, 0.058, 0.001), 0.0026, (1, 0.6, 1)), (0, 0, 0))
        faced(sphere("Brass_Stud", at(u * 0.88, 0.154, 0.001), 0.0026, (1, 0.6, 1)), (0, 0, 0))
# metal bowl sunk into the crown, coals and incense chips inside
lathe("Bowl_Bowl", [(0.057, 0.2300), (0.060, 0.2290), (0.056, 0.2260), (0.046, 0.2140), (0.030, 0.2060), (0.0005, 0.2050)], seg=32)   # inside of the bowl faces up
torus("Brass_BowlRim", 0.0595, 0.0028, 0.2295, seg=32, side=6)
import random
rnd = random.Random(7)
for i in range(16):
    a = rnd.random() * TAU; r = rnd.random() ** 0.5 * 0.040
    sphere("Coal_Ember", (math.cos(a) * r, math.sin(a) * r, 0.2185 + rnd.random() * 0.004), 0.008 + rnd.random() * 0.004,
           (1, 0.85, 0.6), seg=6, rings=4)
for i in range(6):
    a = rnd.random() * TAU; r = rnd.random() * 0.030
    box("Wood_Bakhoor", (math.cos(a) * r, math.sin(a) * r, 0.2215), (0.009, 0.006, 0.004), bevel=0.001)
final = [join([o for o in bpy.context.scene.objects if o.name.startswith(k)], k).name for k in ("Wood", "Brass", "Mirror", "Bowl", "Coal")]
for nme in final: tint(bpy.data.objects[nme])
print("MABKHARA TRIS", tris(final))
preview("cs_mabkhara.png", None, (0, 0, 0.11), 0.62, elev=18, azim=-35)
for _n in list(final):                                   # Quest budget
    _o = bpy.data.objects[_n]; _t = sum(len(p.vertices) - 2 for p in _o.data.polygons); _share = _t / max(1, tris(final))
    if _t > 600 and tris(final) > 3800:
        _d = _o.modifiers.new("Budget", 'DECIMATE'); _d.ratio = max(0.3, 3800 / max(1, tris(final))); apply_mods(_o)
print("MABKHARA TRIS AFTER", tris(final))
export(os.path.join(OUT, "Mabkhara.fbx"), set(final))

# =====================================================================================================  LANTERN
# Gulf brass lantern (fanoos): hexagonal frame on ball feet, amber glass panes, a pierced brass band (the
# cut-out pattern is an alpha texture in Unity), faceted hexagonal dome, finial and ring handle, candle + flame.
reset()
HEX = 6
def hex_ring(r, z, rot=0.0):
    return [Vector((math.cos(TAU * i / HEX + rot) * r, math.sin(TAU * i / HEX + rot) * r, z)) for i in range(HEX)]

def prism(name, r0, r1, z0, z1, cap_bottom=True, cap_top=True):
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    lo = [bm.verts.new(p) for p in hex_ring(r0, z0)]; hi = [bm.verts.new(p) for p in hex_ring(r1, z1)]
    for i in range(HEX):
        f = bm.faces.new((lo[i], lo[(i + 1) % HEX], hi[(i + 1) % HEX], hi[i]))
        for l, uv in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uvl].uv = uv
    if cap_bottom: bm.faces.new(list(reversed(lo)))
    if cap_top: bm.faces.new(hi)
    return obj(name, bm, smooth=False)

R = 0.085
for i, p in enumerate(hex_ring(R * 0.95, 0.011)):                     # ball feet
    sphere("Brass_Foot", tuple(p), 0.011, seg=10, rings=6)
prism("Brass_Base", R * 1.12, R * 1.05, 0.018, 0.032)                  # stepped base plate
prism("Brass_BaseBand", R * 1.02, R * 1.0, 0.032, 0.062)
prism("Glass_Panes", R * 0.97, R * 0.97, 0.062, 0.252, cap_bottom=False, cap_top=False)
prism("Brass_MidBand", R * 1.03, R * 1.03, 0.252, 0.268)
prism("Pierced_Band", R * 1.01, R * 0.98, 0.268, 0.318, cap_bottom=False, cap_top=False)
prism("Brass_TopRim", R * 1.06, R * 1.04, 0.318, 0.328)
for i, p in enumerate(hex_ring(R * 1.0, 0.0)):                         # corner posts with a bead at each end
    tube("Brass_Post", [(p.x, p.y, 0.032), (p.x, p.y, 0.268)], 0.0042, 0.0042, res=2)
    sphere("Brass_PostBead", (p.x, p.y, 0.062), 0.0058, seg=8, rings=5)
    sphere("Brass_PostBead", (p.x, p.y, 0.252), 0.0058, seg=8, rings=5)
# faceted dome: six curved panels rising to a collar
bm = bmesh.new()
rows = 6
rings = []
for j in range(rows + 1):
    t = j / rows
    r = R * 1.04 * math.cos(t * math.pi * 0.47) ** 0.9
    z = 0.328 + 0.11 * math.sin(t * math.pi * 0.5)
    rings.append([bm.verts.new(p) for p in hex_ring(max(r, 0.012), z)])
for j in range(rows):
    for i in range(HEX):
        bm.faces.new((rings[j][i], rings[j][(i + 1) % HEX], rings[j + 1][(i + 1) % HEX], rings[j + 1][i]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
obj("Brass_Dome", bm, smooth=False)
lathe("Brass_Collar", [(0.016, 0.436), (0.019, 0.442), (0.012, 0.452), (0.010, 0.458)], seg=16)
lathe("Brass_Finial", [(0.010, 0.458), (0.014, 0.466), (0.006, 0.478), (0.0035, 0.492), (0.0008, 0.505)], seg=16)
sphere("Brass_FinialBall", (0, 0, 0.468), 0.012, seg=12, rings=8)
torus("Brass_Ring", 0.026, 0.0035, 0.535, seg=28, side=6)              # hanging ring, stood upright below
bpy.data.objects["Brass_Ring"].data.transform(Matrix.Translation((0, 0, 0.535)) @ Matrix.Rotation(math.pi / 2, 4, 'X') @ Matrix.Translation((0, 0, -0.535)))
tube("Brass_RingStem", [(0, 0, 0.503), (0, 0, 0.512)], 0.003, 0.003, res=2)
# candle on a little dish, flame as its own part
lathe("Brass_Dish", [(0.0005, 0.032), (0.03, 0.032), (0.034, 0.038), (0.031, 0.039)], seg=24)
lathe("Wax_Candle", [(0.0005, 0.036), (0.014, 0.036), (0.014, 0.118), (0.011, 0.122), (0.0005, 0.121)], seg=20)
tube("Dark_Wick", [(0, 0, 0.12), (0, 0, 0.128)], 0.0012, 0.001, res=2)
lathe("Flame_Flame", [(0.0005, 0.124), (0.0055, 0.13), (0.0062, 0.138), (0.004, 0.148), (0.0005, 0.162)], seg=12)

final = [join([o for o in bpy.context.scene.objects if o.type == 'MESH' and o.name.startswith(k)], k).name
         for k in ("Brass", "Glass", "Pierced", "Wax", "Dark", "Flame")]
COL.update({"Glass": (0.95, 0.7, 0.35, 1), "Pierced": (0.75, 0.58, 0.25, 1), "Wax": (0.95, 0.9, 0.78, 1), "Flame": (1, 0.8, 0.3, 1)})
for nme in final: tint(bpy.data.objects[nme])
# the flame pivots at its own base so it can stretch and sway in place
_fl = bpy.data.objects["Flame"]; _base = Vector((0, 0, 0.124))
_fl.data.transform(Matrix.Translation(-_base)); _fl.location = _base
empty("FlameTip", (0, 0, 0.14))
print("LANTERN TRIS", tris(final))
preview("cs_lantern.png", None, (0, 0, 0.26), 0.85, elev=14, azim=-28)
export(os.path.join(OUT, "Lantern.fbx"), set(final) | {"FlameTip"})
