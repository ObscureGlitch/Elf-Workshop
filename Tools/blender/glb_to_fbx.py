"""Modeler's GLB elves -> FBX for Unity (same convention as kit.export_fbx: bake_space_transform off, Unity bakes axes).
glTF faces +Z; after Blender's glTF import that is -Y, so the root is turned 180 deg about Z to face Blender +Y (= Unity +Z),
then the root's rotation/scale are applied so children ("Arm R", "Arm L", Elf_Hat pivots) keep their world placement.
  blender -b --python Tools/blender/glb_to_fbx.py -- <in.glb> <out.fbx> <RootName>
"""
import math, sys, os
import bpy

sys.path.insert(0, os.path.dirname(__file__))
from kit import export_fbx

src, dst, name = sys.argv[sys.argv.index("--") + 1:][:3]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
tops = [o for o in bpy.context.scene.objects if o.parent is None]
root = bpy.data.objects.new(name, None)
bpy.context.scene.collection.objects.link(root)
for o in tops:
    o.parent = root
root.rotation_euler = (0, 0, math.pi)
bpy.context.view_layer.update()
for o in bpy.context.selected_objects:
    o.select_set(False)
for o in tops:   # push the turn into the top objects; the root stays identity for Unity
    mw = o.matrix_world.copy()
    o.parent = None
    o.matrix_world = mw
    o.select_set(True)
root.rotation_euler = (0, 0, 0)
bpy.context.view_layer.objects.active = tops[0]
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True, properties=False)   # children keep world placement
for o in tops:
    mw = o.matrix_world.copy(); o.parent = root; o.matrix_world = mw
bpy.context.view_layer.update()
arms = [o.name for o in root.children_recursive if o.name.startswith("Arm")]
print("ELF_OK", name, "objects", len(root.children_recursive), "arms", arms)
export_fbx(dst, root)
