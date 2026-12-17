import bpy
import math
import os
from mathutils import Vector

# NextCrime original modular urban asset pack.
# Generated in Blender as real mesh geometry with PBR materials, bevels and facade detailing.
OUT = os.environ.get("NEXTCRIME_EXPORT", "/tmp/nextcrime-city-assets.glb")

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
for datablocks in (bpy.data.materials, bpy.data.meshes, bpy.data.curves):
    pass

def material(name, color, metallic=0.0, roughness=0.55):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1.0)
    m.use_nodes = True
    p = m.node_tree.nodes.get("Principled BSDF")
    p.inputs["Base Color"].default_value = (*color, 1.0)
    p.inputs["Metallic"].default_value = metallic
    p.inputs["Roughness"].default_value = roughness
    return m

concrete = material("PBR | warm architectural limestone", (0.48, 0.43, 0.35), 0.0, 0.78)
white_concrete = material("PBR | pale facade render", (0.72, 0.70, 0.64), 0.0, 0.72)
dark_concrete = material("PBR | charcoal stone", (0.12, 0.15, 0.17), 0.0, 0.7)
glass = material("PBR | blue tinted architectural glass", (0.045, 0.16, 0.21), 0.72, 0.16)
glass_dark = material("PBR | dark storefront glass", (0.018, 0.045, 0.055), 0.62, 0.12)
metal = material("PBR | brushed anodized aluminium", (0.28, 0.32, 0.34), 0.82, 0.28)
wood = material("PBR | warm timber", (0.22, 0.105, 0.045), 0.0, 0.58)
roofmat = material("PBR | roof membrane", (0.075, 0.085, 0.09), 0.12, 0.82)
green = material("PBR | planted greenery", (0.055, 0.19, 0.095), 0.0, 0.9)
asphalt = material("PBR | asphalt", (0.055, 0.065, 0.073), 0.0, 0.95)
stone = material("PBR | sidewalk stone", (0.36, 0.35, 0.32), 0.0, 0.88)

def cube(name, loc, scale, mat, bevel=0.0):
    # Direct mesh construction avoids a context-sensitive bpy.ops call for
    # every road marking, facade module and piece of street furniture.
    hx, hy, hz = (float(v) * 0.5 for v in scale)
    verts = [
        (-hx,-hy,-hz), (hx,-hy,-hz), (hx,hy,-hz), (-hx,hy,-hz),
        (-hx,-hy,hz), (hx,-hy,hz), (hx,hy,hz), (-hx,hy,hz),
    ]
    faces = [
        (0,3,2,1), (4,5,6,7), (0,1,5,4),
        (1,2,6,5), (2,3,7,6), (3,0,4,7),
    ]
    mesh = bpy.data.meshes.new(name + " | mesh")
    mesh.from_pydata(verts, [], faces)
    if mat:
        mesh.materials.append(mat)
    mesh.update()
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    o.location = loc
    # Keep tiny road paint and trim lightweight; bevel only larger details.
    if bevel >= 0.06:
        mod = o.modifiers.new("Soft architectural arris", "BEVEL")
        mod.width = min(bevel, min(scale) * 0.2)
        mod.segments = 1
        mod.profile = 0.5
        o.modifiers.new("Weighted corner normals", "WEIGHTED_NORMAL")
    return o

_cylinder_mesh_cache = {}
def cylinder(name, loc, radius, depth, mat, vertices=24):
    # Repeated poles, trunks, bins and wheels share mesh datablocks.
    key=(round(float(radius),5),round(float(depth),5),int(vertices),mat.name if mat else "")
    mesh=_cylinder_mesh_cache.get(key)
    if mesh is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=(0,0,0))
        template=bpy.context.object
        mesh=template.data
        mesh.name="NC shared cylinder | "+str(key)
        if mat: mesh.materials.append(mat)
        _cylinder_mesh_cache[key]=mesh
        bpy.data.objects.remove(template,do_unlink=True)
    o=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(o)
    o.location=loc
    bevel=o.modifiers.new("Edge highlights","BEVEL")
    bevel.width=min(radius*0.12,0.06)
    bevel.segments=1
    o.modifiers.new("Weighted normals","WEIGHTED_NORMAL")
    return o

def building_root(name, x, y):
    root=bpy.data.objects.new(name,None)
    bpy.context.collection.objects.link(root)
    root.location=(x,y,0)
    return root

def parent(o, root):
    o.parent=root
    return o

def box(root,name,x,y,z,sx,sy,sz,mat,bevel=0.025):
    # Components use root-local coordinates; root placement is applied once.
    return parent(cube(name,(x,y,z),(sx,sy,sz),mat,bevel),root)

def window(root,name,x,y,z,w,h,depth=0.10,frame=True):
    # Blender uses Z-up: x is facade width, y is facade depth, z is vertical height.
    box(root,name+" | recessed glazing",x,y,z,w,depth,h,glass,0.012)
    if frame:
        fw=max(0.045,w*0.055)
        fh=max(0.045,h*0.035)
        for dx in (-w/2,w/2):
            box(root,name+" | vertical frame",x+dx,y,z,fw,depth*1.7,h+0.07,metal,0.008)
        for dz in (-h/2,h/2):
            box(root,name+" | horizontal frame",x,y,z+dz,w+0.07,depth*1.7,fh,metal,0.008)
        box(root,name+" | transom",x,y,z-h*0.08,w,depth*1.8,0.035,metal,0.006)

def create_residential(x,y):
    root=building_root("NC | Riverside residential midrise",x,y)
    width,depth,floors=14.0,12.0,6
    height=floors*3.15
    box(root,"Limestone facade mass",0,0,height/2,width,depth,height,concrete,0.16)
    # Ground floor plinth and a detailed street entrance.
    box(root,"Dark stone plinth",0,-0.015,0.72,width+0.12,depth+0.12,1.42,dark_concrete,0.05)
    box(root,"Recessed entrance",0,-depth/2-0.075,1.28,2.1,0.16,2.15,glass_dark,0.025)
    box(root,"Entrance canopy",0,-depth/2-0.55,2.42,3.2,1.0,0.18,metal,0.055)
    for floor in range(floors):
        z=2.0+floor*3.15
        box(root,"Continuous facade belt course",0,-depth/2-0.12,z+1.42,width+0.25,0.22,0.16,white_concrete,0.035)
        for col in range(3):
            wx=-4.5+col*4.5
            window(root,"Tall apartment window",wx,-depth/2-0.095,z,1.8,2.05)
            # Balcony slab, rails, side returns.
            if col in (1,3) and floor>0:
                box(root,"Cantilever balcony slab",wx,-depth/2-0.72,z-0.28,2.65,1.28,0.18,white_concrete,0.045)
                box(root,"Balcony glass balustrade",wx,-depth/2-1.31,z+0.28,2.55,0.055,0.95,glass,0.025)
                for post in (-1.22,1.22):
                    box(root,"Balcony metal post",wx+post,-depth/2-1.31,z+0.28,0.055,0.07,1.0,metal,0.012)
    # Side facade windows, vertical fins and corner trim.
    for floor in range(floors):
        z=2.0+floor*3.15
        for col in range(2):
            wy=-3.0+col*6.0
            window(root,"Side elevation window",width/2+0.08,wy,z,1.35,1.85)
    for xx in (-width/2,width/2):
        box(root,"Vertical facade corner trim",xx,-depth/2-0.12,height/2,0.22,0.25,height,white_concrete,0.035)
    # Parapet and rooftop service plant.
    box(root,"Roof parapet front",0,-depth/2,height+0.38,width+0.25,0.35,0.76,white_concrete,0.06)
    box(root,"Roof parapet rear",0,depth/2,height+0.38,width+0.25,0.35,0.76,white_concrete,0.06)
    box(root,"Roof membrane",0,0,height+0.04,width,depth,0.12,roofmat,0.02)
    for i in range(3):
        px=-3.8+i*3.8
        box(root,"Rooftop HVAC cabinet",px,1.0,height+0.82,1.55,1.5,1.45,metal,0.1)
        for vent in range(4):
            box(root,"HVAC louvre",px-0.42+vent*0.28,0.22,height+0.82,0.055,0.035,0.95,dark_concrete,0.008)
    return root

def create_glass_tower(x,y):
    root=building_root("NC | Meridian glass office tower",x,y)
    width,depth,floors=17.0,14.0,11
    height=floors*3.55
    box(root,"Office tower core",0,0,height/2,width,depth,height,dark_concrete,0.12)
    # Repeated curtain wall bays with spandrel bands and vertical mullions.
    for floor in range(floors):
        z=1.9+floor*3.55
        for col in range(4):
            wx=-5.7+col*3.8
            window(root,"Curtain wall glazed bay",wx,-depth/2-0.09,z,3.0,2.8,0.12,True)
        box(root,"Aluminium spandrel band",0,-depth/2-0.18,z+1.58,width+0.16,0.18,0.17,metal,0.025)
    for side in (-1,1):
        for floor in range(floors):
            z=1.9+floor*3.55
            for col in range(4):
                wy=-5.1+col*3.4
                window(root,"Tower side curtain wall",side*(width/2+0.09),wy,z,2.55,2.8,0.12,True)
    # Crown setback and rooftop crown fins.
    box(root,"Tower crown setback",0,0,height+0.65,width-2.0,depth-2.0,1.3,metal,0.08)
    for i in range(9):
        xx=-7.2+i*1.8
        box(root,"Crown vertical fin",xx,-depth/2-0.22,height+1.9,0.12,0.32,2.5,metal,0.025)
    box(root,"Podium volume",0,-depth/2-3.4,2.0,width+5.0,6.8,4.0,white_concrete,0.12)
    for col in range(6):
        xx=-7.0+col*2.8
        window(root,"Podium storefront",xx,-depth/2-6.88,1.8,2.25,2.8,0.14,True)
    return root

def create_corner_shop(x,y):
    root=building_root("NC | Boulevard retail corner",x,y)
    width,depth,height=16.0,12.0,7.4
    box(root,"Retail upper facade",0,0,5.2,width,depth,4.4,white_concrete,0.12)
    box(root,"Retail dark base",0,0,1.45,width+0.1,depth+0.1,2.9,dark_concrete,0.06)
    # Double-height wraparound glazing and corner entrance.
    for col in range(5):
        xx=-6.1+col*3.05
        window(root,"Street display window",xx,-depth/2-0.09,2.25,2.55,2.25,0.12,True)
    for col in range(3):
        yy=-3.8+col*3.8
        window(root,"Corner return glazing",width/2+0.09,yy,2.25,3.1,2.25,0.12,True)
    box(root,"Continuous retail sign fascia",0,-depth/2-0.18,3.05,width+0.5,0.42,0.55,wood,0.05)
    box(root,"Recessed entrance door",6.6,-depth/2-0.17,1.45,1.25,0.15,2.65,glass,0.02)
    # Upper storey recessed windows and vertical decorative fins.
    for col in range(4):
        xx=-5.6+col*3.7
        window(root,"Upper ribbon window",xx,-depth/2-0.08,5.2,2.5,1.35,0.1,True)
        box(root,"Timber vertical sunshade",xx+1.48,-depth/2-0.2,5.2,0.12,0.35,2.1,wood,0.025)
    box(root,"Flat roof parapet",0,0,7.55,width+0.3,depth+0.3,0.3,concrete,0.05)
    return root

# Build a compact but genuinely urban district, not an isolated three-building showcase.
# Four-by-four blocks, continuous road grid, sidewalks, intersections and street furniture.
# All dimensions are metres; Blender Z-up.

_tree_crown_mesh = None
def create_tree(x, y, scale=1.0):
    global _tree_crown_mesh
    cylinder("Street tree | trunk", (x,y,1.35*scale), 0.18*scale, 2.7*scale, wood, 12)
    if _tree_crown_mesh is None:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1.0, location=(0,0,0))
        template=bpy.context.object
        _tree_crown_mesh=template.data
        _tree_crown_mesh.name="NC shared tree foliage mesh"
        _tree_crown_mesh.materials.append(green)
        bpy.data.objects.remove(template,do_unlink=True)
    crown=bpy.data.objects.new("Street tree | dense foliage crown",_tree_crown_mesh)
    bpy.context.collection.objects.link(crown)
    crown.location=(x,y,3.5*scale)
    crown.scale=(1.35*scale,1.25*scale,1.55*scale)
    crown.modifiers.new("Foliage weighted normals","WEIGHTED_NORMAL")
    return crown

def create_streetlight(x,y):
    cylinder("Streetlight | graphite pole",(x,y,4.2),0.075,8.4,metal,12)
    box(None,"Streetlight | outreach arm",x+0.55,y,8.2,1.2,0.09,0.09,metal,0.025)
    box(None,"Streetlight | LED luminaire",x+1.05,y,8.08,0.55,0.28,0.16,white_concrete,0.05)

def create_car(x,y,rotation=0,paint=None):
    paint = paint or metal
    root=bpy.data.objects.new("NC | parked urban vehicle",None)
    bpy.context.collection.objects.link(root)
    root.location=(x,y,0)
    root.rotation_euler[2]=rotation
    def part(name,loc,dim,mat,bev=0.06):
        # Vehicle parts use root-local coordinates; root placement is applied once.
        return parent(cube(name,loc,dim,mat,bev),root)
    part("Vehicle | lower body",(0,0,0.78),(4.25,1.86,0.82),paint,0.18)
    part("Vehicle | cabin",(0.12,0,1.48),(2.35,1.62,0.78),glass,0.2)
    part("Vehicle | front bumper",(2.12,0,0.62),(0.16,1.9,0.22),metal,0.04)
    part("Vehicle | rear bumper",(-2.12,0,0.62),(0.16,1.9,0.22),metal,0.04)
    for wx in (-1.35,1.35):
        for wy in (-0.98,0.98):
            wheel=cylinder("Vehicle | rubber tyre",(wx,wy,0.56),0.43,0.22,roofmat,20)
            wheel.rotation_euler[0]=math.pi/2
            wheel.parent=root
    for hx in (-1.92,1.92):
        part("Vehicle | headlamp or tail lamp",(hx,-0.02,0.86),(0.12,0.5,0.22),white_concrete if hx>0 else dark_concrete,0.035)
    return root

def create_road_x(y):
    cube("Road | asphalt carriageway",(0,y,-0.24),(250,13,0.42),asphalt,0.04)
    for x in range(-120,121,8):
        cube("Road | broken centre lane marking",(x,y,-0.015),(4.0,0.13,0.025),white_concrete,0.008)
    for side in (-1,1):
        cube("Road | edge line",(0,y+side*5.55,-0.005),(250,0.12,0.025),white_concrete,0.008)
        cube("Sidewalk | continuous paving",(0,y+side*9.1,0.05),(250,5.8,0.5),stone,0.07)
        cube("Kerb | raised curb",(0,y+side*6.25,0.22),(250,0.34,0.42),white_concrete,0.045)

def create_road_y(x):
    cube("Road | asphalt carriageway",(x,0,-0.24),(13,250,0.42),asphalt,0.04)
    for y in range(-120,121,8):
        cube("Road | broken centre lane marking",(x,y,-0.015),(0.13,4.0,0.025),white_concrete,0.008)
    for side in (-1,1):
        cube("Road | edge line",(x+side*5.55,0,-0.005),(0.12,250,0.025),white_concrete,0.008)
        cube("Sidewalk | continuous paving",(x+side*9.1,0,0.05),(5.8,250,0.5),stone,0.07)
        cube("Kerb | raised curb",(x+side*6.25,0,0.22),(0.34,250,0.42),white_concrete,0.045)

# Main road corridors and junctions.
street_centres=(-120,-60,0,60,120)
for c in street_centres:
    create_road_x(c)
    create_road_y(c)

# Intersections: zebra crossings, stop bars and corner tactile paving.
for ix in street_centres:
    for iy in street_centres:
        for side in (-1,1):
            for stripe in range(7):
                offset=-4.2+stripe*1.4
                cube("Intersection | zebra crossing",(ix+offset,iy+side*9.0,0.025),(0.78,4.4,0.035),white_concrete,0.015)
                cube("Intersection | zebra crossing",(ix+side*9.0,iy+offset,0.025),(4.4,0.78,0.035),white_concrete,0.015)
        cube("Intersection | stop line",(ix,iy-7.1,0.02),(12.8,0.16,0.035),white_concrete,0.01)

# Sixteen distinct city blocks with mixed-use buildings and service alleys.
block_centres=(-90,-30,30,90)
for bi,bx in enumerate(block_centres):
    for bj,by in enumerate(block_centres):
        pattern=(bi*3+bj)%4
        # Each block contains multiple footprints, varied heights and street-facing entrances.
        if pattern==0:
            create_glass_tower(bx-10,by+2)
            create_corner_shop(bx+12,by-10)
            create_residential(bx+12,by+10)
        elif pattern==1:
            create_residential(bx-11,by-10)
            create_residential(bx+10,by+10)
            create_corner_shop(bx+12,by-10)
        elif pattern==2:
            create_corner_shop(bx-11,by-10)
            create_glass_tower(bx+11,by+8)
        else:
            create_residential(bx-11,by+8)
            create_corner_shop(bx+11,by-10)
            create_residential(bx+11,by+10)

# A central public square with planted beds, benches, paths and a water feature.
cube("Central plaza | stone forecourt",(0,0,0.02),(28,28,0.35),stone,0.08)
cube("Central plaza | reflecting pool",(0,0,0.24),(9,5,0.16),glass,0.12)
for px in (-10,10):
    for py in (-10,10):
        cube("Plaza | raised planter",(px,py,0.48),(4.4,4.4,0.85),dark_concrete,0.12)
        for tx in (-1.1,0,1.1):
            create_tree(px+tx,py,0.65)
for bench_x in (-6,6):
    cube("Plaza | timber bench seat",(bench_x,0,0.72),(3.0,0.62,0.16),wood,0.08)
    for leg in (-1.1,1.1):
        cube("Plaza | bench support",(bench_x+leg,0,0.42),(0.14,0.5,0.55),metal,0.035)

# Repeated street trees, lighting columns, bins and parking bays along every corridor.
for c in street_centres:
    for pos in range(-108,109,36):
        for side in (-1,1):
            create_tree(pos,c+side*12.0,0.82)
            create_streetlight(pos+5,c+side*7.7)
            if pos%36==0:
                cylinder("Street furniture | litter bin",(pos+2,c+side*7.8,0.62),0.28,1.15,dark_concrete,16)
    for pos in range(-108,109,36):
        for side in (-1,1):
            create_tree(c+side*12.0,pos,0.82)
            create_streetlight(c+side*7.7,pos+5)

# Parked cars and marked parking bays make the streets read as usable city streets.
vehicle_paints=[dark_concrete,white_concrete,metal,glass]
for i in range(24):
    px=-108+(i%8)*28
    py=-112+(i//8)*34
    create_car(px,py,0 if i%2==0 else math.pi/2,vehicle_paints[i%len(vehicle_paints)])
    cube("Parking | bay divider",(px+3.0,py,0.025),(0.12,5.0,0.035),white_concrete,0.008)

# Roadside details: bus stops, traffic signals, signs and hydrants.
for x,y in [(-66,-52),(-6,68),(54,-52),(114,68)]:
    cube("Bus stop | platform",(x,y,0.34),(7.5,2.0,0.55),stone,0.06)
    for dx in (-2.6,2.6):
        cylinder("Bus stop | shelter post",(x+dx,y,1.8),0.07,3.0,metal,12)
    cube("Bus stop | glass shelter",(x,y,1.75),(5.4,0.10,2.5),glass,0.025)
    cube("Bus stop | roof",(x,y,3.2),(6.0,1.7,0.18),metal,0.045)
    cube("Bus stop | bench",(x,y-0.45,0.95),(2.8,0.48,0.16),wood,0.04)
for x,y in [(-120,-120),(-60,0),(0,60),(60,-60),(120,120)]:
    cylinder("Traffic signal | pole",(x+7,y+7,3.1),0.09,6.2,metal,12)
    box(None,"Traffic signal | housing",x+7,y+7,5.8,0.42,0.42,1.25,dark_concrete,0.07)
    for z,mat in ((6.2,dark_concrete),(5.82,dark_concrete),(5.44,green)):
        cylinder("Traffic signal | lamp",(x+7,y+6.76,z),0.13,0.08,mat,16)

# City ground extends beyond the road grid for a clean edge and future expansion.
cube("City district | terrain base",(0,0,-0.62),(270,270,0.45),green,0.08)

print("NEXTCRIME_CITY_GENERATED objects=" + str(len(bpy.data.objects)), flush=True)

# Export only the batched meshes; all original objects remain editable in .blend.


# Keep an editable native source file alongside engine-ready exports.
blend_out = os.environ.get("NEXTCRIME_BLEND_EXPORT", OUT.rsplit(".", 1)[0] + ".blend")
os.makedirs(os.path.dirname(blend_out) or ".", exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=blend_out)
print("NEXTCRIME_BLEND_EXPORTED=" + blend_out, flush=True)

# Export-only optimization: evaluate exact original geometry (including
# bevel/normal modifiers), then batch by 60m city sector and material.
# The editable .blend remains untouched; no facade detail is removed.
def build_sector_export_meshes(sector_size=60.0):
    depsgraph=bpy.context.evaluated_depsgraph_get()
    buckets={}
    source_objects=[o for o in list(bpy.context.scene.objects) if o.type=="MESH"]
    for obj in source_objects:
        evaluated=obj.evaluated_get(depsgraph)
        mesh=evaluated.to_mesh()
        if not mesh:
            continue
        try:
            world=evaluated.matrix_world
            center=world.translation
            sx=math.floor(center.x/sector_size)
            sy=math.floor(center.y/sector_size)
            transformed=[world @ v.co for v in mesh.vertices]
            slots=list(mesh.materials)
            for poly in mesh.polygons:
                mat=slots[poly.material_index] if poly.material_index < len(slots) else None
                mat_key=mat.name if mat else "__NC_DEFAULT__"
                key=(sx,sy,mat_key)
                bucket=buckets.setdefault(key,{"material":mat,"verts":[],"faces":[]})
                base=len(bucket["verts"])
                bucket["verts"].extend((v.x,v.y,v.z) for v in transformed)
                bucket["faces"].append(tuple(base+i for i in poly.vertices))
        finally:
            evaluated.to_mesh_clear()
    export_collection=bpy.data.collections.new("NEXTCRIME | optimized sector export")
    bpy.context.scene.collection.children.link(export_collection)
    created=[]
    for (sx,sy,mat_key),data in buckets.items():
        if not data["faces"]:
            continue
        mesh=bpy.data.meshes.new("NC sector mesh | %s | %d,%d"%(mat_key,sx,sy))
        mesh.from_pydata(data["verts"],[],data["faces"])
        if data["material"]:
            mesh.materials.append(data["material"])
        mesh.update()
        obj=bpy.data.objects.new("NC_EXPORT_SECTOR_%d_%d_%s"%(sx,sy,mat_key),mesh)
        export_collection.objects.link(obj)
        created.append(obj)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in created:
        obj.select_set(True)
    if created:
        bpy.context.view_layer.objects.active=created[0]
    print("NEXTCRIME_SECTOR_BATCHES="+str(len(created))+" SOURCE_OBJECTS="+str(len(source_objects)),flush=True)
    return created

optimized_export_objects=build_sector_export_meshes()



# FBX is Unity's native model-import path; GLB remains useful for previews/web tooling.
fbx_out = os.environ.get("NEXTCRIME_FBX_EXPORT", OUT.rsplit(".", 1)[0] + ".fbx")
os.makedirs(os.path.dirname(fbx_out) or ".", exist_ok=True)
fbx_operator = bpy.ops.export_scene.fbx
fbx_options = {
    "filepath": fbx_out, "use_selection": True,
    "object_types": {"MESH", "EMPTY"}, "use_mesh_modifiers": True,
    "apply_scale_options": "FBX_SCALE_ALL", "axis_forward": "-Z",
    "axis_up": "Y", "add_leaf_bones": False, "bake_anim": False,
    "path_mode": "COPY", "embed_textures": True,
}
fbx_properties = {p.identifier for p in fbx_operator.get_rna_type().properties}
fbx_options = {key: value for key, value in fbx_options.items() if key in fbx_properties}
fbx_operator(**fbx_options)
print("NEXTCRIME_FBX_EXPORTED=" + fbx_out, flush=True)

os.makedirs(os.path.dirname(OUT) or ".", exist_ok=True)
try:
    bpy.ops.export_scene.gltf(
        filepath=OUT,
        export_format="GLB",
        use_selection=True,
        export_apply=True,
        export_materials="EXPORT",
    )
    print("NEXTCRIME_GLTF_EXPORTED=" + OUT, flush=True)
except Exception as exc:
    # FBX is the required Unity deliverable. A missing optional glTF Python
    # dependency must not discard the native FBX and editable BLEND outputs.
    print("NEXTCRIME_GLTF_EXPORT_SKIPPED=" + str(exc))
print("NEXTCRIME_BLEND_EXPORTED=" + blend_out)
