"""Bu Saeed's head, neck, eyes and hands, generated with MPFB2 (the MakeHuman plugin for Blender, CC0 assets):
an anatomically built elderly Gulf man, posed with MPFB's own rig so his hands hang relaxed out of his sleeves,
then cut down to the parts the robes leave visible and saved for busaeed.py.

Needs the MPFB extension installed (blender --online-mode --command extension install --enable mpfb), and is run
WITHOUT --factory-startup so the extension loads:
  blender -b --python mpfb_parts.py -- <out.blend> <preview_dir>
Output objects (Z up, facing -Y, metres, placed in busaeed.py's frame): MPFB_Head (head and neck), MPFB_Hands,
MPFB_Eyes, and empties at the face landmarks (LM_Mouth, LM_Jaw, LM_EyeL, LM_EyeR, LM_Head, LM_NoseTip, LM_Chin)."""
import bpy, bmesh, sys, os, math, addon_utils
from mathutils import Vector, Matrix

OUT_BLEND = sys.argv[sys.argv.index("--") + 1]
PREVIEW = sys.argv[sys.argv.index("--") + 2]
addon_utils.enable("bl_ext.blender_org.mpfb", default_set=True)
from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService

for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)

# ---------------------------------------------------------------- the man: about seventy, lean, weathered, Gulf Arab
macro = {"gender": 1.0, "age": 0.85, "muscle": 0.45, "weight": 0.40, "proportions": 0.6, "height": 0.6,
         "cupsize": 0.5, "firmness": 0.5, "race": {"asian": 0.06, "caucasian": 0.6, "african": 0.34}}
h = HumanService.create_human(mask_helpers=False, detailed_helpers=True, macro_detail_dict=macro, scale=0.1)
details = {   # semi-real: a weathered Gulf elder with honest proportions, cleaned of anything uncanny
    "nose-hump-incr": 0.4, "nose-scale-vert-incr": 0.25, "nose-point-down": 0.2, "nose-scale-depth-incr": 0.15,
    "head-age-incr": 0.25, "head-oval": 0.3,
    "l-cheek-bones-incr": 0.35, "r-cheek-bones-incr": 0.35, "l-cheek-volume-decr": 0.15, "r-cheek-volume-decr": 0.15,
    "chin-prominent-incr": 0.15, "mouth-laugh-lines-in": 0.25, "mouth-upperlip-volume-decr": 0.15,
    "l-eye-scale-incr": 0.2, "r-eye-scale-incr": 0.2, "l-eye-bag-incr": 0.15, "r-eye-bag-incr": 0.15,
    "eyebrows-trans-down": 0.15,
}
for name, w in details.items():
    path = TargetService.target_full_path(name)
    if path: TargetService.load_target(h, path, weight=w)
    else: print("MISSING TARGET", name)

def group_center(obj, group):
    gi = obj.vertex_groups[group].index
    pts = [obj.matrix_world @ v.co for v in obj.data.vertices if any(g.group == gi and g.weight > 0.5 for g in v.groups)]
    return sum(pts, Vector()) / len(pts)

# ---------------------------------------------------------------- pose the arms with MPFB's rig
rig = HumanService.add_builtin_rig(h, "default")
MH = os.path.join(os.environ["APPDATA"], "Blender Foundation", "Blender", "5.2", "extensions", ".user", "blender_org", "mpfb", "data")
ASSET_FILES = {"Eyes": "eyes/high-poly/high-poly.mhclo", "Brows": "eyebrows/eyebrow001/eyebrow001.mhclo", "Lashes": "eyelashes/eyelashes01/eyelashes01.mhclo"}
ASSETS = {}
for _key, _f in ASSET_FILES.items():
    _before = set(bpy.data.objects)
    HumanService.add_mhclo_asset(os.path.join(MH, _f), h, asset_type={"Eyes": "eyes", "Brows": "eyebrows", "Lashes": "eyelashes"}[_key], subdiv_levels=0, material_type="MAKESKIN")
    _new = [o for o in bpy.data.objects if o not in _before and o.type == 'MESH']
    if _new: ASSETS[_key] = _new[0]
print("ASSETS", {k: v.name for k, v in ASSETS.items()})
bpy.context.view_layer.update()
deps = bpy.context.evaluated_depsgraph_get()

def joint(name):
    """Joint position on the shape-keyed (evaluated) mesh, so it matches the posed result."""
    ev = h.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    gi = h.vertex_groups[name].index
    pts = [ev.matrix_world @ me.vertices[i].co for i, v in enumerate(h.data.vertices) if any(g.group == gi and g.weight > 0.5 for g in v.groups)]
    ev.to_mesh_clear()
    return sum(pts, Vector()) / len(pts)

front = -1.0 if joint("joint-l-eye").y < joint("joint-head").y else 1.0   # which way the face points along Y
print("FACING", "-Y" if front < 0 else "+Y")

bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='POSE')

def aim(pb, target_dir):
    """Rotate a pose bone (in armature space) so its head->tail points along target_dir."""
    bpy.context.view_layer.update()
    m = pb.matrix.copy()
    cur = (m.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = cur.rotation_difference(target_dir.normalized())
    head = m.to_translation()
    pb.matrix = Matrix.Translation(head) @ (q.to_matrix() @ m.to_3x3()).to_4x4()
    bpy.context.view_layer.update()

def rot_local(pb, axis, deg):
    pb.rotation_mode = 'XYZ'
    e = pb.rotation_euler.copy(); setattr(e, axis, getattr(e, axis) + math.radians(deg)); pb.rotation_euler = e

for side, sx in (("L", 1.0), ("R", -1.0)):
    # MPFB's "L" is the character's left; the character's left is +X when he faces -Y
    if front > 0: sx = -sx
    up = rig.pose.bones["upperarm01." + side]
    aim(up, Vector((sx * 0.22, front * 0.10, -1.0)))                 # upper arm down, a little forward and out
    lo = rig.pose.bones["lowerarm01." + side]
    aim(lo, Vector((-sx * 0.45, front * 1.0, -0.55)))                # forearm forward, in and down
    wr = rig.pose.bones["wrist." + side]
    aim(wr, Vector((-sx * 0.18, front * 0.5, -0.85)))                # hand hangs forward and down
    # fingers relaxed: each joint curled a little more than the last; thumb resting along the index
    for f in range(1, 6):
        for j, a in zip((1, 2, 3), (14, 24, 18) if f > 1 else (8, 14, 10)):
            name = f"finger{f}-{j}.{side}"
            if name in rig.pose.bones: rot_local(rig.pose.bones[name], 'x', a)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.update()

# ---------------------------------------------------------------- bake shape keys + pose into a plain mesh
deps = bpy.context.evaluated_depsgraph_get()
ev = h.evaluated_get(deps)
me = bpy.data.meshes.new_from_object(ev, preserve_all_data_layers=True, depsgraph=deps)
baked = bpy.data.objects.new("MPFB_Baked", me); bpy.context.scene.collection.objects.link(baked)
baked.matrix_world = h.matrix_world.copy()
for vg in h.vertex_groups: baked.vertex_groups.new(name=vg.name)
# vertex groups are carried in the mesh data by new_from_object; names come from the object
LM = {n: group_center(baked, g) for n, g in (("Mouth", "lips"), ("Jaw", "joint-jaw"), ("EyeL", "joint-l-eye"), ("EyeR", "joint-r-eye"),
                                              ("Head", "joint-head"), ("Head2", "joint-head-2"), ("Neck", "joint-neck"),
                                              ("WristL", "joint-l-hand"), ("WristR", "joint-r-hand"))}
ASSET_BAKED = {}
for key, o in ASSETS.items():
    _ev = o.evaluated_get(deps)
    _me = bpy.data.meshes.new_from_object(_ev, preserve_all_data_layers=True, depsgraph=deps)
    _me.transform(o.matrix_world)
    _ob = bpy.data.objects.new("MPFB_" + key, _me); bpy.context.scene.collection.objects.link(_ob)
    ASSET_BAKED[key] = _ob
for o in list(ASSETS.values()): bpy.data.objects.remove(o, do_unlink=True)
bpy.data.objects.remove(h, do_unlink=True); bpy.data.objects.remove(rig, do_unlink=True)

# face -Y, scale to Bu Saeed's height, centre the head where busaeed.py expects it
if front > 0:
    baked.data.transform(Matrix.Rotation(math.pi, 4, 'Z'))
    for _ob in ASSET_BAKED.values(): _ob.data.transform(Matrix.Rotation(math.pi, 4, 'Z'))
    for k in LM: LM[k] = Matrix.Rotation(math.pi, 4, 'Z') @ LM[k]
gi_body = baked.vertex_groups["body"].index
body_pts = [v.co for v in baked.data.vertices if any(g.group == gi_body for g in v.groups)]
top = max(p.z for p in body_pts)
HEAD_C = Vector((0.0, -0.01, 1.665))
eye_mid = (LM["EyeL"] + LM["EyeR"]) / 2
s = (1.777 - 0.0) / top                                              # crown at 1.777 m, like the old head
T = Matrix.Translation(Vector((0.0, 0.0, 0.0)))
baked.data.transform(Matrix.Scale(s, 4))
for _ob in ASSET_BAKED.values(): _ob.data.transform(Matrix.Scale(s, 4))
for k in LM: LM[k] = LM[k] * s
# the eyes sit 0.019 m above the old head centre and 0.083 m in front of it
shift = Vector((-eye_mid.x * s, (HEAD_C.y - 0.083) - eye_mid.y * s, (HEAD_C.z + 0.019) - eye_mid.z * s))
baked.data.transform(Matrix.Translation(shift))
for _ob in ASSET_BAKED.values(): _ob.data.transform(Matrix.Translation(shift))
for k in LM: LM[k] = LM[k] + shift
print("SCALE", round(s, 4), "LM", {k: tuple(round(c, 3) for c in v) for k, v in LM.items()})

# ---------------------------------------------------------------- cut into parts
def part(name, keep):
    o = baked.copy(); o.data = baked.data.copy(); o.name = name; o.data.name = name
    bpy.context.scene.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(o.data)
    dl = bm.verts.layers.deform.active
    dele = [v for v in bm.verts if not keep(v, v[dl] if dl else {})]
    bmesh.ops.delete(bm, geom=dele, context='VERTS')
    bm.to_mesh(o.data); bm.free()
    return o

gi = {g.name: g.index for g in baked.vertex_groups}
def w(d, g): return d.get(gi[g], 0.0) if g in gi else 0.0
neck_cut = LM["Neck"].z - 0.03
head = part("MPFB_Head", lambda v, d: w(d, "body") > 0.5 and v.co.z > neck_cut and abs(v.co.x) < 0.12)
eyes = ASSET_BAKED.get("Eyes") or part("MPFB_Eyes", lambda v, d: w(d, "helper-l-eye") > 0.5 or w(d, "helper-r-eye") > 0.5)
eyes.name = "MPFB_Eyes"; eyes.data.name = "MPFB_Eyes"

HAND_BONES = [g for g in gi if g.startswith(("wrist.", "finger", "metacarpal"))]
def hand_keep(v, d):
    """Skin driven by the wrist, palm and finger bones of MPFB's rig (plus a little forearm for the cuff)."""
    if w(d, "body") < 0.5: return False
    hw = sum(w(d, g) for g in HAND_BONES)
    fw = sum(w(d, g) for g in gi if g.startswith("lowerarm02."))
    return hw > 0.35 or (fw > 0.2 and hw > 0.05)
hands = part("MPFB_Hands", hand_keep)
bpy.data.objects.remove(baked, do_unlink=True)

# move each hand so its wrist sits in busaeed.py's sleeve cuff (the robe sleeves end at (+-0.095, -0.2, 1.0))
bm = bmesh.new(); bm.from_mesh(hands.data)
for wk in ("WristL", "WristR"):
    c = LM[wk]
    target = Vector((math.copysign(0.095, c.x), -0.2, 1.0))
    for v in bm.verts:
        if (v.co - c).length < 0.2 and math.copysign(1, v.co.x) == math.copysign(1, c.x):
            v.co += target - c
    LM[wk] = target
bm.to_mesh(hands.data); bm.free()

for k, p in LM.items():
    e = bpy.data.objects.new("LM_" + k, None); e.location = p; bpy.context.scene.collection.objects.link(e)
for o in [head, eyes, hands] + [v for k, v in ASSET_BAKED.items() if k != 'Eyes']:
    for p in o.data.polygons: p.use_smooth = True
    print("PART", o.name, len(o.data.vertices), "verts", len(o.data.polygons), "faces")

# ---------------------------------------------------------------- previews and save
scn = bpy.context.scene
scn.render.engine = 'BLENDER_WORKBENCH'; scn.display.shading.light = 'STUDIO'; scn.display.shading.show_cavity = True
scn.render.resolution_x = scn.render.resolution_y = 800
wd = bpy.data.worlds.new("W"); scn.world = wd; wd.color = (0.35, 0.33, 0.3)
cd = bpy.data.cameras.new("C"); cd.lens = 85; cam = bpy.data.objects.new("C", cd); scn.collection.objects.link(cam); scn.camera = cam
for fname, loc, tgt in (("mp_face.png", (0.12, -0.62, 1.70), (0, -0.05, 1.66)), ("mp_hands.png", (0.15, -0.75, 1.05), (0, -0.2, 0.97))):
    cam.location = loc; cam.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    scn.render.filepath = os.path.join(PREVIEW, fname); bpy.ops.render.render(write_still=True)
bpy.data.objects.remove(cam, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
print("SAVED", OUT_BLEND)
