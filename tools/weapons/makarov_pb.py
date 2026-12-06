"""Q33 — our silenced pistol from the CC0 Makarov (3dmodelscc0 "Free CC0 Guns & Explosives Pack", Pistol_MK): Blender,
headless.
  * the magazine (laid out beside the gun in the pack) is put into the grip: its base flush with the grip's bottom,
    its middle under the grip's;
  * a suppressor (a bevelled tube, 2.8 cm across, 9 cm long — no taller than the slide, the sights stay clear) on the bore
    axis from the muzzle, its own material ("Suppressor": plain dark matte metal, no textures);
  * the parts stay separate (the slide can move back on a shot); metres, +Y the muzzle, +Z up in Blender → FBX.
Textures: tools/weapons/makarov_textures.py (the grip medallions removed) → Makarov_PB_*.png.

usage: blender -b --python tools/weapons/makarov_pb.py -- <Makarov.fbx> <out Makarov_PB.fbx>
"""
import math
import sys

import bmesh
import bpy
import mathutils

argv = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT = argv[0], argv[1]
SUP_R, SUP_L = .014, .09

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
objs = {o.name: o for o in bpy.context.scene.objects if o.type == 'MESH'}


def world_verts(o):
    return [o.matrix_world @ v.co for v in o.data.vertices]


body, mag, barrel = objs["Body"], objs["Magazine"], objs["Barrel"]

# the magazine into the grip: the lowest 1.5 cm of each — middle (y) of the body's grip bottom and of the magazine's
bv = world_verts(body); mv = world_verts(mag)
bz = min(p.z for p in bv); mz = min(p.z for p in mv)
grip = [p for p in bv if p.z < bz + .015]; base = [p for p in mv if p.z < mz + .015]
gy = (min(p.y for p in grip) + max(p.y for p in grip)) / 2; my = (min(p.y for p in base) + max(p.y for p in base)) / 2
gx = (min(p.x for p in grip) + max(p.x for p in grip)) / 2; mx = (min(p.x for p in base) + max(p.x for p in base)) / 2
d = mathutils.Vector((gx - mx, gy - my, bz - mz))
mag.matrix_world = mathutils.Matrix.Translation(d) @ mag.matrix_world
print("BQ magazine moved", [round(v, 4) for v in d])

# the bore: the barrel's front end
rv = world_verts(barrel)
front = max(p.y for p in rv)
ring = [p for p in rv if p.y > front - .004]
cx = (min(p.x for p in ring) + max(p.x for p in ring)) / 2; cz = (min(p.z for p in ring) + max(p.z for p in ring)) / 2
print("BQ muzzle", round(cx, 4), round(front, 4), round(cz, 4))

# the suppressor: a tube with bevelled ends and a dark bore
me = bpy.data.meshes.new("Suppressor"); bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=SUP_R, radius2=SUP_R, depth=SUP_L)
bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces) == 2 and abs(e.calc_face_angle()) > 1.0],
                offset=.0015, segments=2, affect='EDGES')
bm.to_mesh(me); bm.free()
sup = bpy.data.objects.new("Suppressor", me); bpy.context.scene.collection.objects.link(sup)
# the cone is along Z: turn it to +Y, its back end on the muzzle (1 mm over the barrel)
sup.matrix_world = mathutils.Matrix.Translation((cx, front - .001 + SUP_L / 2, cz)) @ mathutils.Matrix.Rotation(math.radians(-90), 4, 'X')
for p in me.polygons:
    p.use_smooth = True
mat = bpy.data.materials.new("Suppressor"); mat.use_nodes = True
b = mat.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (.035, .036, .038, 1)
b.inputs["Metallic"].default_value = .6; b.inputs["Roughness"].default_value = .55
me.materials.append(mat)

bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         object_types={'MESH', 'EMPTY'}, mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP')
print("BQ exported", OUT)
