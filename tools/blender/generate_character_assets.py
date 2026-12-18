import bpy
import math
import os
from mathutils import Vector

OUT = os.environ.get("NEXTCRIME_CHARACTER_OUT", os.path.abspath("build/characters"))
os.makedirs(OUT, exist_ok=True)

def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.meshes, bpy.data.materials, bpy.data.armatures, bpy.data.actions):
        for item in list(datablocks):
            if item.users == 0:
                datablocks.remove(item)

def material(name, color, metallic=0.0, roughness=0.65):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    return mat

def make_armature(name):
    data = bpy.data.armatures.new(name + " Skeleton")
    rig = bpy.data.objects.new(name + " | Armature", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bones = {
        "root": ((0, 0, 0.90), (0, 0, 1.02), None),
        "hips": ((0, 0, 0.90), (0, 0, 1.12), "root"),
        "spine": ((0, 0, 1.12), (0, 0, 1.36), "hips"),
        "chest": ((0, 0, 1.36), (0, 0, 1.60), "spine"),
        "neck": ((0, 0, 1.60), (0, 0, 1.76), "chest"),
        "head": ((0, 0, 1.76), (0, 0, 2.06), "neck"),
        "upper_arm.L": ((-.27, 0, 1.50), (-.43, 0, 1.28), "chest"),
        "forearm.L": ((-.43, 0, 1.28), (-.49, 0, 1.04), "upper_arm.L"),
        "hand.L": ((-.49, 0, 1.04), (-.50, -.02, .94), "forearm.L"),
        "upper_arm.R": ((.27, 0, 1.50), (.43, 0, 1.28), "chest"),
        "forearm.R": ((.43, 0, 1.28), (.49, 0, 1.04), "upper_arm.R"),
        "hand.R": ((.49, 0, 1.04), (.50, -.02, .94), "forearm.R"),
        "thigh.L": ((-.13, 0, .94), (-.14, 0, .54), "hips"),
        "calf.L": ((-.14, 0, .54), (-.14, 0, .16), "thigh.L"),
        "foot.L": ((-.14, 0, .16), (-.14, -.20, .08), "calf.L"),
        "thigh.R": ((.13, 0, .94), (.14, 0, .54), "hips"),
        "calf.R": ((.14, 0, .54), (.14, 0, .16), "thigh.R"),
        "foot.R": ((.14, 0, .16), (.14, -.20, .08), "calf.R"),
    }
    created = {}
    for bone_name, (head, tail, parent_name) in bones.items():
        bone = data.edit_bones.new(bone_name)
        bone.head = Vector(head)
        bone.tail = Vector(tail)
        created[bone_name] = bone
        if parent_name:
            bone.parent = created[parent_name]
    bpy.ops.object.mode_set(mode="OBJECT")
    rig.select_set(False)
    return rig

def bind_to_bone(obj, rig, bone_name, mat):
    if mat:
        obj.data.materials.append(mat)
    group = obj.vertex_groups.new(name=bone_name)
    group.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    modifier = obj.modifiers.new("NextCrime Character Skin", "ARMATURE")
    modifier.object = rig
    modifier.use_vertex_groups = True
    obj.parent = rig
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj

def ellipsoid(name, location, scale, bone, rig, mat, segments=24, rings=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return bind_to_bone(obj, rig, bone, mat)

def rounded_box(name, location, scale, bone, rig, mat, bevel=0.06):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bevel_mod = obj.modifiers.new("Soft tailored edges", "BEVEL")
    bevel_mod.width = bevel
    bevel_mod.segments = 3
    obj.modifiers.new("Weighted corner normals", "WEIGHTED_NORMAL")
    return bind_to_bone(obj, rig, bone, mat)

def capsule_part(name, location, scale, bone, rig, mat):
    return ellipsoid(name, location, scale, bone, rig, mat, 20, 14)

def build_character(character_id, jacket_rgb, pants_rgb, skin_rgb, hair_rgb, shirt_rgb, accent_rgb):
    clear_scene()
    rig = make_armature(character_id.upper())
    jacket = material(character_id + " Tailored Jacket", jacket_rgb, .08, .48)
    pants = material(character_id + " Trousers", pants_rgb, .02, .72)
    skin = material(character_id + " Skin", skin_rgb, 0.0, .74)
    hair = material(character_id + " Hair", hair_rgb, 0.0, .82)
    shirt = material(character_id + " Shirt", shirt_rgb, 0.0, .62)
    shoes = material(character_id + " Leather Shoes", (.018,.022,.03), .12, .35)
    metal = material(character_id + " Hardware", accent_rgb, .72, .26)
    dark = material(character_id + " Facial Detail", (.025,.018,.016), 0.0, .8)

    # Tailored upper body, shirt front, lapels, seams and pockets.
    ellipsoid("Torso | sculpted jacket", (0,0,1.36), (.31,.19,.43), "chest", rig, jacket, 28, 18)
    rounded_box("Shirt | front panel", (0,-.176,1.36), (.19,.025,.36), "chest", rig, shirt, .025)
    rounded_box("Jacket | left lapel", (-.105,-.195,1.48), (.12,.035,.31), "chest", rig, jacket, .025)
    rounded_box("Jacket | right lapel", (.105,-.195,1.48), (.12,.035,.31), "chest", rig, jacket, .025)
    rounded_box("Jacket | zipper", (0,-.212,1.30), (.012,.012,.34), "chest", rig, metal, .004)
    rounded_box("Jacket | left pocket", (-.205,-.183,1.25), (.11,.026,.09), "chest", rig, jacket, .018)
    rounded_box("Jacket | right pocket", (.205,-.183,1.25), (.11,.026,.09), "chest", rig, jacket, .018)
    rounded_box("Collar | left", (-.06,-.202,1.62), (.09,.025,.11), "chest", rig, shirt, .02)
    rounded_box("Collar | right", (.06,-.202,1.62), (.09,.025,.11), "chest", rig, shirt, .02)

    # Head and facial silhouette.
    ellipsoid("Head | face", (0,0,1.88), (.175,.16,.225), "head", rig, skin, 32, 20)
    ellipsoid("Hair | crown", (0,.005,2.015), (.185,.17,.115), "head", rig, hair, 28, 16)
    ellipsoid("Hair | back", (0,.095,1.88), (.17,.095,.19), "head", rig, hair, 24, 16)
    for side in (-1,1):
        ellipsoid("Ear", (side*.174,0,1.87), (.04,.055,.065), "head", rig, skin, 16, 10)
        ellipsoid("Eye white", (side*.063,-.148,1.91), (.032,.018,.021), "head", rig, shirt, 16, 10)
        ellipsoid("Eye pupil", (side*.063,-.164,1.91), (.014,.009,.016), "head", rig, dark, 12, 8)
        rounded_box("Eyebrow", (side*.064,-.151,1.955), (.07,.014,.018), "head", rig, hair, .008)
    ellipsoid("Nose", (0,-.166,1.86), (.035,.045,.055), "head", rig, skin, 16, 10)
    rounded_box("Mouth", (0,-.155,1.795), (.07,.012,.012), "head", rig, dark, .004)

    # Sleeves, forearms and hands, each bound to its own bone.
    for side, suffix in ((-1,"L"),(1,"R")):
        capsule_part("Upper sleeve " + suffix, (side*.36,0,1.40), (.15,.15,.27), "upper_arm."+suffix, rig, jacket)
        capsule_part("Forearm " + suffix, (side*.47,-.005,1.16), (.125,.12,.24), "forearm."+suffix, rig, jacket)
        ellipsoid("Hand " + suffix, (side*.50,-.02,1.00), (.085,.07,.105), "hand."+suffix, rig, skin, 20, 12)
        # Tailored cuff and watch detail.
        rounded_box("Cuff " + suffix, (side*.48,-.01,1.055), (.22,.19,.055), "forearm."+suffix, rig, shirt, .018)
        if side == -1:
            rounded_box("Watch strap", (side*.50,-.088,1.09), (.09,.025,.055), "forearm."+suffix, rig, metal, .015)

    # Belt, trousers, articulated legs and shoes.
    rounded_box("Belt", (0,0,.99), (.49,.22,.065), "hips", rig, dark, .02)
    rounded_box("Belt buckle", (0,-.12,.99), (.075,.025,.05), "hips", rig, metal, .012)
    for side, suffix in ((-1,"L"),(1,"R")):
        capsule_part("Trouser thigh " + suffix, (side*.14,0,.72), (.16,.155,.30), "thigh."+suffix, rig, pants)
        capsule_part("Trouser calf " + suffix, (side*.14,0,.34), (.125,.13,.27), "calf."+suffix, rig, pants)
        rounded_box("Shoe " + suffix, (side*.14,-.075,.105), (.22,.38,.16), "foot."+suffix, rig, shoes, .045)
        rounded_box("Shoe sole " + suffix, (side*.14,-.075,.045), (.225,.39,.035), "foot."+suffix, rig, dark, .012)

    # Small shoulder panels and visible jacket stitching.
    for side in (-1,1):
        rounded_box("Shoulder seam", (side*.285,-.12,1.56), (.12,.018,.035), "chest", rig, metal, .01)

    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    for obj in rig.children:
        if obj.type == "MESH":
            obj.select_set(True)
    output = os.path.join(OUT, "nextcrime-" + character_id.lower() + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=output,
        use_selection=True,
        object_types={"ARMATURE","MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        add_leaf_bones=False,
        bake_anim=False,
        axis_forward="-Z",
        axis_up="Y",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        path_mode="AUTO",
    )
    print("Exported rigged character:", output)

build_character("Rafi", (.035,.19,.34), (.035,.05,.075), (.57,.37,.27), (.025,.018,.014), (.78,.80,.78), (.42,.57,.72))
build_character("Kamran", (.24,.065,.055), (.045,.052,.065), (.47,.29,.21), (.065,.032,.018), (.84,.82,.74), (.72,.48,.24))

for character in ("rafi", "kamran"):
    exported = os.path.join(OUT, "nextcrime-" + character + ".fbx")
    if not os.path.isfile(exported) or os.path.getsize(exported) < 64 * 1024:
        raise RuntimeError("Character FBX export is missing or unexpectedly small: " + exported)
    print("Validated rigged character FBX:", exported, os.path.getsize(exported), "bytes")
