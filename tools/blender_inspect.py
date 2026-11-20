# Headless model inspector for the ASSETS stage.
# Usage: Blender -b --factory-startup --python tools/blender_inspect.py -- [--bones] [--actions] <file> [<file> ...]
# Prints per file: meshes, armature + bone count (+ names with --bones), actions with frame ranges
# (all names with --actions, else count + first 12), world-space bounding box size in metres.
import bpy, sys, os
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
show_bones = "--bones" in argv
show_actions = "--actions" in argv
files = [a for a in argv if not a.startswith("--")]

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)

def load(p):
    ext = os.path.splitext(p)[1].lower()
    if ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=p)
    elif ext in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=p)
    elif ext == ".obj":
        bpy.ops.wm.obj_import(filepath=p)
    else:
        raise RuntimeError("unsupported " + ext)

for p in files:
    clear()
    try:
        load(p)
    except Exception as e:
        print("HLINSPECT", os.path.basename(p), "LOAD FAILED", e)
        continue
    bpy.context.view_layer.update()
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
    tris = 0
    for o in meshes:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
        tris += sum(len(pl.vertices) - 2 for pl in o.data.polygons)
    size = hi - lo if meshes else Vector((0, 0, 0))
    print("HLINSPECT FILE", os.path.basename(p))
    print("HLINSPECT  meshes=%d tris=%d mats=%s" % (len(meshes), tris, sorted({m.name for o in meshes for m in o.data.materials if m})[:8]))
    if meshes:
        print("HLINSPECT  size x=%.3f y=%.3f z=%.3f  min=(%.2f,%.2f,%.2f)" % (size.x, size.y, size.z, lo.x, lo.y, lo.z))
    for a in arms:
        bones = a.data.bones
        print("HLINSPECT  armature=%s bones=%d roots=%s" % (a.name, len(bones), [b.name for b in bones if b.parent is None]))
        if show_bones:
            print("HLINSPECT  bonelist=" + ",".join(b.name for b in bones))
        print("HLINSPECT  armobj scale=%s rot=%s" % (tuple(round(v, 3) for v in a.scale), tuple(round(v, 3) for v in a.rotation_euler)))
        # rest-pose world positions of key bones (to judge height and facing)
        for key in ("Head", "head", "Hips", "pelvis", "LeftFoot", "foot_l", "LeftToes", "ball_l", "LeftHand", "hand_l"):
            b = bones.get(key)
            if b:
                w = a.matrix_world @ b.head_local
                print("HLINSPECT   bone %s world=(%.3f,%.3f,%.3f)" % (key, w.x, w.y, w.z))
    acts = list(bpy.data.actions)
    print("HLINSPECT  actions=%d" % len(acts))
    for act in (acts if show_actions else acts[:12]):
        fr = act.frame_range
        print("HLINSPECT   action %s %d-%d" % (act.name, fr[0], fr[1]))
