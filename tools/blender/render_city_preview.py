import bpy, math, os
from mathutils import Vector
out=os.environ.get("NEXTCRIME_PREVIEW_EXPORT","/tmp/nextcrime-city-preview.png")
os.makedirs(os.path.dirname(out) or ".",exist_ok=True)
scene=bpy.context.scene
scene.render.engine="CYCLES"
scene.cycles.device="CPU"
scene.cycles.samples=32
scene.render.resolution_x=1440
scene.render.resolution_y=810
scene.render.resolution_percentage=100
scene.render.image_settings.file_format="PNG"
scene.render.image_settings.color_mode="RGB"
scene.render.filepath=out
world=scene.world or bpy.data.worlds.new("NextCrime Preview Sky")
scene.world=world
world.use_nodes=True
bg=world.node_tree.nodes.get("Background")
bg.inputs["Color"].default_value=(0.28,0.39,0.56,1.0)
bg.inputs["Strength"].default_value=0.85
ld=bpy.data.lights.new("NextCrime Warm Sun","SUN")
ld.energy=2.7
ld.angle=math.radians(22)
sun=bpy.data.objects.new("NextCrime Warm Sun",ld)
scene.collection.objects.link(sun)
sun.rotation_euler=(math.radians(28),math.radians(-24),math.radians(-32))
cd=bpy.data.cameras.new("NextCrime Preview Camera")
cam=bpy.data.objects.new("NextCrime Preview Camera",cd)
scene.collection.objects.link(cam)
cam.location=Vector((64,-92,62))
target=Vector((0,0,8))
cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler()
cd.lens=48
scene.camera=cam
scene.view_settings.view_transform="AgX"
scene.view_settings.look="AgX - Medium High Contrast"
bpy.ops.render.render(write_still=True)
print("NEXTCRIME_PREVIEW_RENDERED="+out)
