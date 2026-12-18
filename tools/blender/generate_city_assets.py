import bpy
import math
import os
import random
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
            if col in (0,2) and floor>0:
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


# ---------------------------------------------------------------------------
# NEXTCRIME ART PASS 02 — richer material response and street-level identity.
# This adds detail; it does not remove or simplify any existing geometry.
# ---------------------------------------------------------------------------
def add_micro_surface(material_data, scale=38.0, strength=0.12, distance=0.025):
    nodes = material_data.node_tree.nodes
    links = material_data.node_tree.links
    shader = nodes.get("Principled BSDF")
    if shader is None:
        return
    tex = nodes.new("ShaderNodeTexNoise")
    tex.inputs["Scale"].default_value = scale
    tex.inputs["Detail"].default_value = 3.0
    tex.inputs["Roughness"].default_value = 0.72
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = strength
    bump.inputs["Distance"].default_value = distance
    links.new(tex.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], shader.inputs["Normal"])

for surface in (concrete, white_concrete, dark_concrete, asphalt, stone, roofmat, wood):
    add_micro_surface(surface, 42.0 if surface == asphalt else 28.0,
                      0.10 if surface == asphalt else 0.075,
                      0.035 if surface == asphalt else 0.018)

# Slightly varied architectural palettes stop every block reading as a clone.
facade_variants = [
    material("PBR | warm sand limestone variation", (0.56, 0.49, 0.39), 0.0, 0.82),
    material("PBR | cool urban concrete variation", (0.39, 0.44, 0.46), 0.0, 0.84),
    material("PBR | pale ivory stone variation", (0.67, 0.64, 0.57), 0.0, 0.78),
    material("PBR | muted clay facade variation", (0.43, 0.31, 0.25), 0.0, 0.82),
]
for surface in facade_variants:
    add_micro_surface(surface, 24.0, 0.07, 0.018)

# Reassign only the large residential facade masses, keeping trim and glazing intact.
for obj in bpy.data.objects:
    if obj.name == "Limestone facade mass" and obj.type == "MESH":
        seed = int(abs(obj.matrix_world.translation.x * 17 + obj.matrix_world.translation.y * 31)) % len(facade_variants)
        obj.data.materials.clear()
        obj.data.materials.append(facade_variants[seed])

# Fine urban furniture: bollards, litter/recycling stations, planters and sign pylons.
def create_bollard(x, y):
    cylinder("Street detail | brushed steel bollard", (x, y, 0.58), 0.105, 1.16, metal, 16)
    cylinder("Street detail | bollard reflective cap", (x, y, 1.13), 0.108, 0.10, white_concrete, 16)

def create_street_planter(x, y, width=2.2):
    cube("Street detail | stone planter body", (x, y, 0.48), (width, 1.15, 0.82), dark_concrete, 0.10)
    cube("Street detail | planter soil", (x, y, 0.91), (width-0.18, 0.94, 0.08), roofmat, 0.02)
    for offset in (-width*0.27, 0, width*0.27):
        create_tree(x+offset, y, 0.48)

def create_wayfinding_sign(x, y, rotation=0.0):
    pole = cylinder("Street detail | wayfinding sign pole", (x, y, 2.0), 0.055, 4.0, metal, 12)
    pole.rotation_euler[2] = rotation
    plate = cube("Street detail | wayfinding sign panel", (x, y, 3.35), (1.35, 0.12, 0.62), dark_concrete, 0.045)
    plate.rotation_euler[2] = rotation
    stripe = cube("Street detail | sign accent strip", (x, y-0.075, 3.35), (0.88, 0.035, 0.07), green, 0.012)
    stripe.rotation_euler[2] = rotation

# Street furniture is deliberately concentrated on sidewalks and plaza edges.
for x, y in [(-54,-68), (6,-68), (66,-68), (-114,52), (-54,52), (66,112), (114,-8)]:
    create_street_planter(x, y, 2.4)
for x, y in [(-68,-52), (-8,68), (52,-52), (112,68)]:
    for side in (-1, 1):
        create_bollard(x + side*4.8, y - 2.0)
for x, y, rot in [(-58,-58,0), (2,62,math.pi/2), (62,-58,0), (118,62,math.pi/2)]:
    create_wayfinding_sign(x, y, rot)

# Distinctive shopfront awnings and illuminated sign bands are anchored to actual retail facades.
shopfront_colors = [
    material("PBR | burgundy shop awning", (0.28, 0.055, 0.045), 0.0, 0.68),
    material("PBR | deep teal shop awning", (0.025, 0.20, 0.22), 0.0, 0.62),
    material("PBR | ochre shop awning", (0.58, 0.29, 0.075), 0.0, 0.72),
]
retail_facades = [o for o in list(bpy.data.objects) if o.name == "Retail upper facade"]
for index, facade in enumerate(retail_facades):
    pos = facade.matrix_world.translation
    x, y = pos.x, pos.y
    awning_mat = shopfront_colors[index % len(shopfront_colors)]
    cube("Retail identity | projecting awning", (x, y-6.25, 3.45), (5.8, 1.15, 0.18), awning_mat, 0.06)
    for dx in (-2.65, 2.65):
        cylinder("Retail identity | awning support", (x+dx, y-6.15, 2.65), 0.045, 1.5, metal, 10)
    cube("Retail identity | backlit sign panel", (x, y-6.15, 4.05), (4.9, 0.16, 0.52), dark_concrete, 0.035)
    cube("Retail identity | luminous sign insert", (x, y-6.245, 4.05), (4.35, 0.035, 0.10), white_concrete, 0.015)

# Rooftop silhouettes are placed relative to real roof surfaces, never floating over streets.
roof_surfaces = [o for o in list(bpy.data.objects) if o.name == "Roof membrane"]
for index, roof in enumerate(roof_surfaces):
    pos = roof.matrix_world.translation
    x, y, z = pos.x, pos.y, pos.z + 0.9
    cylinder("Roof detail | water tank", (x+3.0, y+1.8, z), 0.82, 1.65, metal, 24)
    cylinder("Roof detail | tank top cap", (x+3.0, y+1.8, z+0.86), 0.78, 0.12, white_concrete, 24)
    cylinder("Roof detail | antenna mast", (x-3.0, y+1.8, z+0.8), 0.035, 3.6, metal, 10)
    for dz in (-0.4, 0.4, 1.2):
        cube("Roof detail | antenna crossbar", (x-3.0, y+1.8, z+0.8+dz), (0.85, 0.045, 0.045), metal, 0.01)

# Plaza upgrades: layered paving bands, lighting plinths and seating islands.
for ring_size in (18.0, 20.0):
    half = ring_size * 0.5
    for side in (-1, 1):
        cube("Central plaza | inlaid paving border", (side*half, 0, 0.225),
             (0.22, ring_size, 0.055), white_concrete, 0.025)
        cube("Central plaza | inlaid paving border", (0, side*half, 0.225),
             (ring_size, 0.22, 0.055), white_concrete, 0.025)
for x, y in [(-12,0), (12,0), (0,-12), (0,12)]:
    cube("Central plaza | low lighting plinth", (x, y, 0.55), (1.1, 1.1, 0.7), dark_concrete, 0.12)
    cylinder("Central plaza | light diffuser", (x, y, 0.93), 0.38, 0.08, white_concrete, 20)



# ---------------------------------------------------------------------------
# NEXTCRIME ART PASS 03 — architectural identity, landscaped streets and finish.
# Geometry is additive: preserve the original block layout and all prior detail.
# ---------------------------------------------------------------------------
# Give repeated residential shells distinct vertical rhythm and balcony depth.
residential_shells = [o for o in list(bpy.data.objects)
                      if o.type == "MESH" and o.name == "Limestone facade mass"]
for index, shell in enumerate(residential_shells):
    p = shell.matrix_world.translation
    x, y = p.x, p.y
    base_z = p.z - shell.dimensions.z * 0.5
    front = y - 6.12
    facade_mat = facade_variants[index % len(facade_variants)]
    # Sculpted corner pilasters and a subtle entrance-level stone belt.
    for side in (-1, 1):
        cube("Architecture 03 | residential stone pilaster",
             (x + side*6.62, front-0.08, base_z+9.45),
             (0.34, 0.34, 18.9), white_concrete, 0.055)
    for floor in range(1, 6):
        cube("Architecture 03 | residential floor shadow reveal",
             (x, front-0.16, base_z+floor*3.15),
             (13.85, 0.12, 0.075), dark_concrete, 0.018)
    # Planter boxes make balconies feel occupied without adding heavy geometry.
    for floor in range(1, 6):
        for side in (-1, 1):
            bx = x + side*4.5
            cube("Architecture 03 | balcony planter",
                 (bx, front-1.40, base_z+floor*3.15+0.18),
                 (1.35, 0.34, 0.28), dark_concrete, 0.045)
            cube("Architecture 03 | balcony foliage",
                 (bx, front-1.40, base_z+floor*3.15+0.39),
                 (1.12, 0.22, 0.18), green, 0.07)

# Tower crowns and curtain-wall fins create recognizable skyline silhouettes.
tower_shells = [o for o in list(bpy.data.objects)
                if o.type == "MESH" and o.name == "Office tower core"]
for index, shell in enumerate(tower_shells):
    p = shell.matrix_world.translation
    x, y = p.x, p.y
    base_z = p.z - shell.dimensions.z * 0.5
    front = y - 7.12
    for side in (-1, 1):
        cube("Architecture 03 | tower edge fin",
             (x+side*8.32, front-0.12, base_z+19.5),
             (0.32, 0.34, 39.0), metal, 0.045)
    for col in range(5):
        xx = x - 7.0 + col*3.5
        cube("Architecture 03 | tower vertical mullion",
             (xx, front-0.16, base_z+19.2),
             (0.075, 0.16, 38.4), white_concrete, 0.012)
    # A stepped crown lip and a small mechanical screen add roofline variation.
    cube("Architecture 03 | tower crown cornice",
         (x, y, base_z+39.15), (17.8, 14.8, 0.42), metal, 0.08)
    cube("Architecture 03 | rooftop mechanical screen",
         (x+3.2, y+1.2, base_z+40.0), (5.4, 4.2, 1.25), dark_concrete, 0.08)
    for fin in range(5):
        cube("Architecture 03 | rooftop screen louvre",
             (x+1.2+fin*0.82, y-0.94, base_z+40.0),
             (0.10, 0.08, 1.0), metal, 0.015)

# Retail corners receive layered canopies and a contrasting stone base trim.
retail_shells = [o for o in list(bpy.data.objects)
                 if o.type == "MESH" and o.name == "Retail upper facade"]
for index, shell in enumerate(retail_shells):
    p = shell.matrix_world.translation
    x, y, z = p.x, p.y, p.z
    front = y - 6.08
    accent = shopfront_colors[index % len(shopfront_colors)]
    cube("Architecture 03 | retail projecting canopy",
         (x, front-0.78, z-1.05), (14.8, 1.55, 0.20), accent, 0.07)
    cube("Architecture 03 | retail stone sill",
         (x, front-0.16, z-2.42), (15.8, 0.30, 0.22), white_concrete, 0.04)
    for side in (-1, 1):
        cube("Architecture 03 | retail corner pier",
             (x+side*7.55, front-0.10, z-0.10), (0.32, 0.28, 4.8), metal, 0.04)

# Better street surface reading: subtle service covers, drainage channels and
# raised tactile paving near selected crossings (small, low-cost geometry).
for x, y in [(-60,-9), (0,51), (60,-69), (120,51), (-120,111), (0,-129)]:
    cube("Street finish 03 | utility access cover", (x+3.8,y,0.018),
         (0.92,0.92,0.055), metal, 0.06)
    for offset in (-0.24, 0.0, 0.24):
        cube("Street finish 03 | access cover groove",
             (x+3.8+offset,y,0.049), (0.035,0.58,0.012), dark_concrete, 0.004)
    cube("Street finish 03 | storm drain",
         (x-3.6,y+5.6,0.025), (1.45,0.34,0.06), dark_concrete, 0.025)
    for slot in range(8):
        cube("Street finish 03 | drain slot",
             (x-4.22+slot*0.18,y+5.6,0.061), (0.055,0.24,0.012), metal, 0.004)

# More convincing green edges: low hedges and planted beds around the plaza.
for x, y in [(-15,-15),(15,-15),(-15,15),(15,15),(-24,0),(24,0),(0,-24),(0,24)]:
    cube("Landscape 03 | raised planting bed", (x,y,0.36),
         (5.2,1.65,0.62), dark_concrete, 0.10)
    cube("Landscape 03 | dense hedge", (x,y,0.88),
         (4.75,1.22,0.48), green, 0.16)
    for offset in (-1.55,0,1.55):
        cube("Landscape 03 | flowering accent",
             (x+offset,y-0.12,1.15), (0.48,0.36,0.16),
             facade_variants[(int(abs(x+y))+int(abs(offset)))%len(facade_variants)], 0.07)

# Warm architectural accents make the city less monochrome in golden-hour light.
for index, surface in enumerate((glass, metal, wood, stone)):
    nodes = surface.node_tree.nodes
    shader = nodes.get("Principled BSDF")
    if shader:
        shader.inputs["Roughness"].default_value = (0.20,0.30,0.48,0.72)[index]



# ---------------------------------------------------------------------------
# NEXTCRIME ART PASS 04 — stronger material identity and street composition.
# Procedural PBR surface variation plus recognizable facade and road features.
# ---------------------------------------------------------------------------
def enrich_pbr_surface(mat, dark_color, light_color, noise_scale, bump_strength, bump_distance):
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    shader = nodes.get("Principled BSDF")
    if shader is None:
        return
    texcoord = nodes.new("ShaderNodeTexCoord")
    noise = nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = noise_scale
    noise.inputs["Detail"].default_value = 4.0
    noise.inputs["Roughness"].default_value = 0.78
    links.new(texcoord.outputs["Generated"], noise.inputs["Vector"])
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.20
    ramp.color_ramp.elements[0].color = (*dark_color, 1.0)
    ramp.color_ramp.elements[1].position = 0.82
    ramp.color_ramp.elements[1].color = (*light_color, 1.0)
    links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
    links.new(ramp.outputs["Color"], shader.inputs["Base Color"])
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = bump_strength
    bump.inputs["Distance"].default_value = bump_distance
    links.new(noise.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    rough = nodes.new("ShaderNodeMapRange")
    rough.inputs["From Min"].default_value = 0.0
    rough.inputs["From Max"].default_value = 1.0
    rough.inputs["To Min"].default_value = max(0.18, mat.node_tree.nodes.get("Principled BSDF").inputs["Roughness"].default_value * 0.72)
    rough.inputs["To Max"].default_value = min(0.98, mat.node_tree.nodes.get("Principled BSDF").inputs["Roughness"].default_value * 1.18)
    links.new(noise.outputs["Fac"], rough.inputs["Value"])
    links.new(rough.outputs["Result"], shader.inputs["Roughness"])

enrich_pbr_surface(asphalt, (0.018,0.024,0.031), (0.105,0.115,0.125), 155.0, 0.24, 0.045)
enrich_pbr_surface(stone, (0.22,0.22,0.21), (0.49,0.47,0.42), 48.0, 0.16, 0.025)
enrich_pbr_surface(concrete, (0.29,0.25,0.20), (0.63,0.56,0.45), 32.0, 0.13, 0.022)
enrich_pbr_surface(white_concrete, (0.43,0.43,0.40), (0.82,0.79,0.70), 36.0, 0.10, 0.018)
enrich_pbr_surface(roofmat, (0.025,0.031,0.036), (0.14,0.16,0.17), 82.0, 0.20, 0.025)
enrich_pbr_surface(wood, (0.09,0.035,0.014), (0.39,0.20,0.075), 28.0, 0.14, 0.018)

# Stronger facade identity: varied accent panels and deep window reveals.
residential_shells = [o for o in list(bpy.data.objects)
                      if o.type == "MESH" and o.name == "Limestone facade mass"]
for index, shell in enumerate(residential_shells):
    p = shell.matrix_world.translation
    x, y = p.x, p.y
    base_z = p.z - shell.dimensions.z * 0.5
    front = y - 6.20
    accent = facade_variants[index % len(facade_variants)]
    # Vertical accent bays frame the facade without hiding windows or balconies.
    for side in (-1, 1):
        cube("Architecture 04 | coloured vertical facade bay",
             (x+side*5.85, front-0.10, base_z+9.45),
             (0.42,0.22,18.9), accent, 0.045)
    # Distinctive entrance surrounds and address plaques.
    cube("Architecture 04 | entrance stone surround",
         (x, front-0.22, base_z+1.45), (2.85,0.30,2.85), accent, 0.07)
    cube("Architecture 04 | entrance dark inset",
         (x, front-0.40, base_z+1.42), (1.65,0.12,2.35), glass_dark, 0.025)
    cube("Architecture 04 | entrance canopy trim",
         (x, front-0.68, base_z+2.92), (3.5,0.95,0.16), metal, 0.04)

# Give towers alternating spandrel tones and a more legible crown silhouette.
tower_shells = [o for o in list(bpy.data.objects)
                if o.type == "MESH" and o.name == "Office tower core"]
for index, shell in enumerate(tower_shells):
    p = shell.matrix_world.translation
    x, y = p.x, p.y
    base_z = p.z - shell.dimensions.z * 0.5
    front = y - 7.18
    accent = facade_variants[(index+1) % len(facade_variants)]
    for floor in range(1, 11, 2):
        z = base_z + 1.9 + floor*3.55
        cube("Architecture 04 | tower accent spandrel",
             (x,front-0.255,z+1.56),(16.7,0.07,0.12),accent,0.018)
    # Crown parapet fins create a stepped, recognizable roofline.
    for side in (-1,1):
        for n in range(4):
            cube("Architecture 04 | stepped tower crown fin",
                 (x+side*(6.4+n*0.72),y-6.1,base_z+40.2+n*0.18),
                 (0.20,0.28,1.8-n*0.22),metal,0.025)

# Real road language: directional arrows and stop bars at major approaches.
for cx, cy in [(-60,-60),(0,0),(60,60),(-120,0),(120,0),(0,120)]:
    for side in (-1,1):
        ax = cx + side*3.3
        ay = cy - 3.6
        cube("Road marking 04 | lane direction arrow shaft",
             (ax,ay,0.018),(0.16,2.1,0.025),white_concrete,0.008)
        # Two diagonal arrow-head strokes, angled in plan.
        left = cube("Road marking 04 | lane arrow head",
                    (ax-0.32,ay+0.68,0.02),(0.14,0.88,0.025),white_concrete,0.008)
        left.rotation_euler[2] = math.radians(-35)
        right = cube("Road marking 04 | lane arrow head",
                     (ax+0.32,ay+0.68,0.02),(0.14,0.88,0.025),white_concrete,0.008)
        right.rotation_euler[2] = math.radians(35)

# Add low-profile pavement joints for scale and believable pedestrian space.
for c in street_centres:
    for side in (-1,1):
        for pos in range(-108,109,12):
            cube("Sidewalk finish 04 | paving joint",
                 (pos,c+side*9.1,0.306),(0.045,5.35,0.012),dark_concrete,0.003)
            cube("Sidewalk finish 04 | paving joint",
                 (c+side*9.1,pos,0.306),(5.35,0.045,0.012),dark_concrete,0.003)

# Small color variation in the planting palette makes green areas less synthetic.
foliage_variants = [
    material("PBR | deep evergreen foliage", (0.025,0.105,0.045), 0.0, 0.92),
    material("PBR | sunlit olive foliage", (0.12,0.22,0.065), 0.0, 0.90),
    material("PBR | blue spruce foliage", (0.035,0.12,0.105), 0.0, 0.88),
]
for foliage in foliage_variants:
    add_micro_surface(foliage, 18.0, 0.08, 0.035)
for obj in list(bpy.data.objects):
    if obj.name == "Street tree | dense foliage crown" and obj.type == "MESH":
        mat = foliage_variants[int(abs(obj.location.x*7+obj.location.y*13)) % len(foliage_variants)]
        obj.data.materials.clear()
        obj.data.materials.append(mat)

print("NEXTCRIME_ART_PASS_04_COMPLETE | pbr=procedural | architecture=accented | roads=marked | foliage=varied", flush=True)

print("NEXTCRIME_ART_PASS_03_COMPLETE | architecture=varied | street_finish=expanded | landscape=expanded", flush=True)

print("NEXTCRIME_ART_PASS_02_COMPLETE | facade_variants=4 | street_detail=expanded", flush=True)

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
            # Add each source object's vertices once per material bucket, not once
            # per polygon. The previous per-face duplication multiplied city mesh
            # memory by the polygon count on every source object.
            local_bases={}
            for poly in mesh.polygons:
                mat=slots[poly.material_index] if poly.material_index < len(slots) else None
                mat_key=mat.name if mat else "__NC_DEFAULT__"
                key=(sx,sy,mat_key)
                if mat_key not in local_bases:
                    bucket=buckets.setdefault(key,{"material":mat,"verts":[],"faces":[]})
                    base=len(bucket["verts"])
                    bucket["verts"].extend((v.x,v.y,v.z) for v in transformed)
                    local_bases[mat_key]=base
                bucket=buckets[key]
                base=local_bases[mat_key]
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
