import bpy
import math
import os
from mathutils import Vector

# Render a phone-friendly preview from the generated native Blender scene.
out = os.environ.get("NEXTCRIME_PREVIEW_EXPORT", "/tmp/nextcrime-city-preview.png")
os.makedirs(os.path.dirname(out) or ".", exist_ok=True)

scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.eevee.taa_render_samples = 96
scene.render.resolution_x = 1600
scene.render.resolution_y = 900
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.film_transparent = False
scene.render.filepath = out
scene.render.resolution_percentage = 100

# A clean sky environment and warm late-afternoon sun.
world = scene.world or bpy.data.worlds.new("NextCrime | blue-hour sky")
scene.world = world
world.use_nodes = True
background = world.node_tree.nodes.get("Background")
background.inputs["Color"].default_value = (0.22, 0.32, 0.46, 1.0)
background.inputs["Strength"].default_value = 0.55

sun_data = bpy.data.lights.new("NextCrime | warm key sunlight", type="SUN")
sun_data.energy = 2.2
sun_data.angle = math.radians(18)
sun = bpy.data.objects.new("NextCrime | warm key sunlight", sun_data)
scene.collection.objects.link(sun)
sun.rotation_euler = (math.radians(28), math.radians(-24), math.radians(-32))

# Frame all three authored buildings and the street apron.
camera_data = bpy.data.cameras.new("NextCrime | architectural preview camera")
camera = bpy.data.objects.new("NextCrime | architectural preview camera", camera_data)
scene.collection.objects.link(camera)
target = Vector((0.0, 0.0, 8.0))
camera.location = Vector((64.0, -92.0, 62.0))
direction = target - camera.location
camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
camera_data.lens = 48
camera_data.dof.use_dof = False
scene.camera = camera

scene.render.image_settings.color_mode = "RGB"
scene.view_settings.view_transform = "Standard"
scene.view_settings.look = "Medium High Contrast"
scene.view_settings.exposure = 0.0
scene.view_settings.gamma = 1.0
scene.render.filepath = out

bpy.ops.render.render(write_still=True)
print("NEXTCRIME_PREVIEW_RENDERED=" + out)
