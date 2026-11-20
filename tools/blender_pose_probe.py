# Probe poses of actions in an animation FBX (pelvis/hips height and root travel).
# Usage: Blender -b --factory-startup --python tools/blender_pose_probe.py -- <file.fbx> <substring> [<substring> ...]
import bpy, sys
a = sys.argv[sys.argv.index("--") + 1:]
path, keys = a[0], a[1:]
bpy.ops.import_scene.fbx(filepath=path)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
hip = arm.pose.bones.get("pelvis") or arm.pose.bones.get("Hips")
root = arm.pose.bones.get("root") or hip
if arm.animation_data is None:
    arm.animation_data_create()
for act in bpy.data.actions:
    if not any(k in act.name for k in keys):
        continue
    arm.animation_data.action = act
    if hasattr(arm.animation_data, "action_slot") and act.slots:
        arm.animation_data.action_slot = act.slots[0]
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    out = []
    for f in (f0, (f0 + f1) // 2, f1):
        bpy.context.scene.frame_set(f)
        hw = arm.matrix_world @ hip.head
        rw = arm.matrix_world @ root.head
        out.append("f%d hipZ=%.2f root=(%.2f,%.2f)" % (f, hw.z, rw.x, rw.y))
    print("HLPOSE", act.name.split("|")[-1], " | ".join(out))
