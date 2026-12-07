"""Shared helpers for the headless Blender model scripts (coffee_set.py, sambuk.py).
Usage in a script: from bkit import *   (reads <out_dir> <preview_dir> after "--")."""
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
    bpy.context.view_layer.update()
    for x in bpy.context.scene.objects:
        if x is not None: x.select_set(x.name in names)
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


