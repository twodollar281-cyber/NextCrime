import bpy, math, os
from mathutils import Vector

OUT_DIR=os.environ.get("NEXTCRIME_VEHICLE_OUT","build/vehicles")
os.makedirs(OUT_DIR,exist_ok=True)
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(use_global=False)

def mat(name,color,metallic=0.0,rough=0.35):
    m=bpy.data.materials.new(name); m.diffuse_color=(*color,1); m.use_nodes=True
    p=m.node_tree.nodes.get("Principled BSDF"); p.inputs["Base Color"].default_value=(*color,1); p.inputs["Metallic"].default_value=metallic; p.inputs["Roughness"].default_value=rough
    return m
paint_blue=mat("NC Paint | midnight police blue",(0.018,0.055,0.15),0.72,0.22)
paint_black=mat("NC Paint | obsidian metallic",(0.012,0.016,0.023),0.8,0.19)
paint_red=mat("NC Paint | racing crimson",(0.48,0.018,0.025),0.68,0.2)
paint_silver=mat("NC Paint | titanium silver",(0.38,0.43,0.48),0.82,0.2)
paint_yellow=mat("NC Paint | hyper yellow",(0.95,0.58,0.015),0.62,0.22)
glass=mat("NC Glass | smoked blue glass",(0.012,0.055,0.085),0.78,0.12)
rubber=mat("NC Rubber | performance tyre",(0.012,0.014,0.016),0,0.86)
alloy=mat("NC Alloy | forged aluminium",(0.48,0.55,0.61),0.92,0.2)
dark=mat("NC Trim | carbon graphite",(0.025,0.031,0.038),0.45,0.3)
white=mat("NC Light | LED white",(0.82,0.92,1.0),0.15,0.18)
red=mat("NC Light | tail red",(0.7,0.012,0.018),0.12,0.2)
police_white=mat("NC Police | ceramic white",(0.82,0.86,0.9),0.22,0.24)
siren_red=mat("NC Emergency | red lens",(0.95,0.015,0.012),0.15,0.18)
siren_blue=mat("NC Emergency | blue lens",(0.015,0.12,0.95),0.18,0.18)
seat=mat("NC Interior | leather",(0.035,0.028,0.025),0.08,0.58)
chrome=mat("NC Trim | bright chrome",(0.72,0.78,0.82),0.95,0.14)

def cube(name,loc,dim,ma,bev=0.04):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc); o=bpy.context.object; o.name=name; o.dimensions=dim
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if ma:o.data.materials.append(ma)
    if bev:
        b=o.modifiers.new("Precision edge radii","BEVEL"); b.width=bev; b.segments=3
        o.modifiers.new("Weighted studio normals","WEIGHTED_NORMAL")
    return o
def uv(name,loc,scale,ma):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,radius=1,location=loc); o=bpy.context.object; o.name=name; o.scale=scale; o.data.materials.append(ma); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); return o
def cyl(name,loc,r,depth,ma,verts=32,rot=(0,0,0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=depth,location=loc,rotation=rot); o=bpy.context.object;o.name=name;o.data.materials.append(ma)
    b=o.modifiers.new("Machined rim edge","BEVEL");b.width=min(.035,r*.12);b.segments=2;o.modifiers.new("Weighted normals","WEIGHTED_NORMAL");return o
def mesh_obj(name,verts,faces,ma):
    me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.materials.append(ma);me.update();ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob)
    for p in me.polygons:p.use_smooth=True
    return ob
def parent(o,root):
    o.parent=root; return o
def root(name,loc):
    r=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(r);r.location=loc;return r

def wheel_set(r, length, width, radius=.43, count=4, motorcycle=False):
    positions=[(-length*.31,-width*.53), (length*.31,-width*.53)] if count==2 else [(-length*.32,-width*.55),(length*.32,-width*.55),(-length*.32,width*.55),(length*.32,width*.55)]
    for i,(x,y) in enumerate(positions):
        z=radius
        w=cyl("Wheel | high-grip tyre",(x,y,z),radius,.24 if not motorcycle else .18,rubber,40,(math.pi/2,0,0));parent(w,r)
        outer_y=y+(-.14 if y<0 else .14)
        rim=cyl("Wheel | forged multi-spoke rim",(x,outer_y,z),radius*.67,.035,alloy,40,(math.pi/2,0,0));parent(rim,r)
        hub=cyl("Wheel | centre lock hub",(x,outer_y+(-.025 if y<0 else .025),z),radius*.18,.045,dark,24,(math.pi/2,0,0));parent(hub,r)
        for s in range(10):
            a=s*math.tau/10
            spoke=cube("Wheel | precision spoke",(x+math.cos(a)*radius*.39,outer_y,z+math.sin(a)*radius*.39),(.045,.045,radius*.62),chrome,.012);spoke.rotation_euler[1]=-a;parent(spoke,r)
        disc=cyl("Wheel | ventilated brake disc",(x,y+(-.18 if y<0 else .18),z),radius*.48,.025,chrome,32,(math.pi/2,0,0));parent(disc,r)

def car(name,paint,police=False,shape="sport"):
    r=root("NEXTCRIME VEHICLE | "+name,(0,0,0))
    # Local forward is +X; front and rear are separately sculpted volumes.
    suv=shape=="suv"; supercar=shape=="super"
    L=4.95 if suv else (4.55 if supercar else 4.7); W=2.02 if suv else 1.98
    body_h=.82 if not suv else 1.08
    parent(cube("Body | sculpted lower shell",(0,0,.86),(L,W,body_h),paint,.28),r)
    parent(cube("Body | front splitter",(L*.47,0,.48),(.28,W*1.04,.12),dark,.05),r)
    parent(cube("Body | rear diffuser",(-L*.48,0,.48),(.24,W*1.02,.2),dark,.04),r)
    # Long bonnet, shoulder line and rear haunches.
    parent(uv("Body | bonnet sculpt",(L*.27,0,1.22),(L*.23,W*.48,.22),paint),r)
    parent(uv("Body | rear deck sculpt",(-L*.31,0,1.22),(L*.19,W*.49,.20),paint),r)
    if suv:
        parent(cube("Cabin | panoramic SUV greenhouse",(-.08,0,1.86),(2.45,1.72,1.15),glass,.28),r)
        parent(cube("Cabin | roof panel",(-.08,0,2.47),(2.35,1.7,.12),paint,.08),r)
        parent(cube("Cabin | roof rails",(-.05,-.78,2.57),(2.2,.055,.07),chrome,.025),r)
        parent(cube("Cabin | roof rail opposite",(-.05,.78,2.57),(2.2,.055,.07),chrome,.025),r)
    else:
        # Low sloping windshield and rear glass, with a fastback roof profile.
        parent(mesh_obj("Glass | panoramic sloped windshield",[(.68,-.79,1.25),(.68,.79,1.25),(.12,.66,2.03),(.12,-.66,2.03)],[(0,1,2,3)],glass),r)
        parent(mesh_obj("Glass | fastback rear screen",[(-.58,-.68,2.0),(-.58,.68,2.0),(-1.45,.78,1.25),(-1.45,-.78,1.25)],[(0,1,2,3)],glass),r)
        parent(cube("Cabin | floating roof",(-.28,0,2.04),(1.15,1.38,.14),paint,.12),r)
        for sy in (-1,1):
            parent(cube("Cabin | side window",(-.27,sy*.704,1.68),(1.28,.035,.54),glass,.08),r)
            parent(cube("Cabin | window belt trim",(-.27,sy*.73,1.38),(1.62,.045,.055),chrome,.018),r)
    # Doors with explicit hinge pivots for open/close gameplay animation.
    for side in (-1,1):
        hinge=bpy.data.objects.new("DOOR_HINGE | "+("left" if side<0 else "right"),None);bpy.context.collection.objects.link(hinge);hinge.parent=r;hinge.location=(.12,side*W*.51,1.12)
        door=cube("Door | animated side door",(-.48,side*.29,.12),(1.28,.09,.68),paint,.1);door.parent=hinge;door.location=(-.48,side*.29,.12)
        win=cube("Door | framed glass",(-.45,side*.30,.57),(1.05,.045,.38),glass,.065);win.parent=hinge;win.location=(-.45,side*.30,.57)
        handle=cube("Door | flush handle",(-.12,side*.35,.23),(.22,.035,.045),chrome,.018);handle.parent=hinge;handle.location=(-.12,side*.35,.23)
        hinge["interaction"]="VehicleDoor"; hinge["open_angle_degrees"]=62.0
        # Door hinge open/close demonstration action.
        hinge.rotation_euler[2]=0;hinge.keyframe_insert(data_path="rotation_euler",frame=1)
        hinge.rotation_euler[2]=side*math.radians(62);hinge.keyframe_insert(data_path="rotation_euler",frame=18)
        hinge.rotation_euler[2]=side*math.radians(62);hinge.keyframe_insert(data_path="rotation_euler",frame=42)
        hinge.rotation_euler[2]=0;hinge.keyframe_insert(data_path="rotation_euler",frame=58)
    # Interior seats, dashboard, steering, console and headrests.
    for sx in (-.58,.42):
        for sy in (-.43,.43):
            parent(cube("Interior | leather bucket seat",(sx,sy,1.43),(.62,.56,.18),seat,.08),r)
            parent(cube("Interior | seat back",(sx-.12,sy,1.72),(.2,.56,.62),seat,.09),r)
            parent(cube("Interior | head rest",(sx-.22,sy,2.06),(.18,.32,.22),seat,.07),r)
    parent(cube("Interior | dashboard",(L*.23,0,1.48),(.34,1.68,.32),dark,.09),r)
    parent(cube("Interior | centre console",(.05,0,1.31),(.85,.32,.15),dark,.05),r)
    steering=cyl("Interior | steering wheel",(.55,-.48,1.68),.23,.045,dark,32,(math.pi/2,0,0));parent(steering,r)
    # Lighting, grille, intakes and mirrors.
    for sy in (-1,1):
        parent(cube("Lighting | laser LED headlamp",(L*.48,sy*.63,1.03),(.12,.48,.16),white,.06),r)
        parent(cube("Lighting | rear LED blade",(-L*.49,sy*.53,1.04),(.10,.62,.11),red,.035),r)
        parent(uv("Body | side mirror",(.34,sy*1.02,1.64),(.24,.14,.12),paint),r)
        parent(cube("Body | side intake",(-.05,sy*1.0,.91),(.58,.045,.24),dark,.06),r)
    parent(cube("Front | wide mesh grille",(L*.495,0,.72),(.045,.88,.32),dark,.08),r)
    parent(cube("Rear | diffuser centre",( -L*.5,0,.57),(.05,.78,.22),dark,.04),r)
    wheel_set(r,L,W,.43,4)
    if supercar:
        parent(cube("Aero | rear active wing",(-L*.43,0,1.72),(1.12,1.68,.09),dark,.035),r)
        for sy in (-.62,.62): parent(cube("Aero | wing pedestal",(-L*.43,sy,1.48),(.08,.08,.42),chrome,.02),r)
        parent(cube("Aero | front carbon splitter",(L*.5,0,.48),(.42,2.12,.08),dark,.025),r)
    if police:
        parent(cube("POLICE | roof lightbar",(-.12,0,2.62),(1.05,.32,.15),dark,.045),r)
        for xx in (-.42,.18):
            for sy,ma in ((-.12,siren_red),(.12,siren_blue)):
                parent(cyl("POLICE | emergency LED module",(xx,sy,2.73),.105,.12,ma,20),r)
        for sy in (-1,1):
            parent(cube("POLICE | reflective side stripe",(-.1,sy*1.015,.99),(2.35,.025,.13),white,.02),r)
            parent(cube("POLICE | door shield emblem",(-.05,sy*1.035,1.13),(.48,.025,.36),chrome,.035),r)
        parent(cube("POLICE | front push bar",(L*.52,0,.65),(.18,1.45,.28),chrome,.04),r)
        # Police SUV uses the same detailed body with taller greenhouse and rugged wheels.
    r["vehicle_class"]="police_suv" if police else shape
    r["door_animation"]="Open 1-18; hold 18-42; close 42-58"
    r["forward_axis"]="X"
    return r

def bike(name,paint,police=False):
    r=root("NEXTCRIME MOTORCYCLE | "+name,(0,0,0))
    # Bike faces +X; two wheels on longitudinal axis.
    for x in (-1.05,1.05):
        w=cyl("Motorcycle | sport tyre",(x,0,.58),.57,.22,rubber,40,(math.pi/2,0,0));parent(w,r)
        rim=cyl("Motorcycle | alloy wheel",(x,-.13,.58),.37,.04,alloy,32,(math.pi/2,0,0));parent(rim,r)
        hub=cyl("Motorcycle | hub",(x,-.16,.58),.12,.05,dark,24,(math.pi/2,0,0));parent(hub,r)
        for s in range(8):
            a=s*math.tau/8
            sp=cube("Motorcycle | wheel spoke",(x+math.cos(a)*.23,-.16,.58+math.sin(a)*.23),(.035,.035,.43),chrome,.01);sp.rotation_euler[1]=-a;parent(sp,r)
    parent(cube("Motorcycle | sculpted fuel tank",(.05,0,1.34),(1.05,.62,.56),paint,.22),r)
    parent(cube("Motorcycle | frame and engine",(-.08,0,.96),(.72,.48,.55),dark,.12),r)
    parent(uv("Motorcycle | engine casing",(-.1,-.27,.94),(.32,.12,.28),alloy),r)
    parent(cube("Motorcycle | seat",(-.55,0,1.48),(.88,.48,.18),seat,.09),r)
    parent(cube("Motorcycle | tail fairing",(-.88,0,1.47),(.48,.5,.24),paint,.1),r)
    parent(cube("Motorcycle | front fairing",(.72,0,1.55),(.55,.65,.62),paint,.18),r)
    parent(uv("Motorcycle | headlight",(.99,-.01,1.55),(.12,.24,.18),white),r)
    for sy in (-1,1):
        bar=cyl("Motorcycle | handlebar",(.77,sy*.43,1.83),.045,.6,chrome,16,(math.pi/2,0,0));parent(bar,r)
        parent(uv("Motorcycle | mirror",(.72,sy*.58,2.12),(.09,.07,.15),dark),r)
        parent(cube("Motorcycle | side fairing",(.15,sy*.31,1.12),(.72,.08,.38),paint,.1),r)
    # Front fork pair and rear swingarm.
    for sy in (-1,1):
        fork=cube("Motorcycle | inverted front fork",(.86,sy*.13,1.13),(.09,.09,1.0),chrome,.025);fork.rotation_euler[1]=-.28;parent(fork,r)
        arm=cube("Motorcycle | rear swingarm",(-.62,sy*.13,.82),(.92,.08,.1),alloy,.03);parent(arm,r)
    parent(cube("Motorcycle | exhaust silencer",(-.55,-.34,.88),(.82,.16,.18),chrome,.07),r)
    parent(cube("Motorcycle | rear LED",( -1.13,0,1.42),(.08,.32,.12),red,.03),r)
    if police:
        parent(cube("POLICE BIKE | windshield",(.8,0,2.0),(.12,.55,.48),glass,.08),r)
        parent(cube("POLICE BIKE | emergency lightbar",(.72,0,2.28),(.58,.18,.12),dark,.03),r)
        for sy,ma in ((-.12,siren_red),(.12,siren_blue)):
            parent(cyl("POLICE BIKE | siren lens",(.72,sy,2.37),.09,.1,ma,16),r)
        parent(cube("POLICE BIKE | side pannier",(-.62,-.42,1.25),(.5,.22,.42),police_white,.09),r)
        parent(cube("POLICE BIKE | side pannier opposite",(-.62,.42,1.25),(.5,.22,.42),police_white,.09),r)
    r["vehicle_class"]="police_motorcycle" if police else "sport_motorcycle"
    r["forward_axis"]="X"
    return r

# Each vehicle is isolated in its own collection and exported independently for modular Unity loading.
specs=[
 ("Police SUV",lambda:car("Police SUV",paint_blue,True,"suv")),
 ("Police Interceptor Sedan",lambda:car("Police Interceptor Sedan",police_white,True,"sedan")),
 ("Police Motorcycle I",lambda:bike("Police Motorcycle I",paint_blue,True)),
 ("Street Sport Bike",lambda:bike("Street Sport Bike",paint_red,False)),
 ("Hypercar",lambda:car("Original Hypercar",paint_yellow,False,"super")),
 ("Luxury Sports Coupe",lambda:car("Original Luxury Sports Coupe",paint_silver,False,"sport")),
 ("Performance Sedan",lambda:car("Original Performance Sedan",paint_red,False,"sedan")),
 ("Urban SUV",lambda:car("Original Urban SUV",paint_black,False,"suv")),
]
created=[]
for idx,(name,fn) in enumerate(specs):
    before=set(bpy.context.scene.objects)
    obj=fn(); created.append((name,obj))
    # Place on a studio plinth for combined preview, but export each at origin separately.
    obj.location=(idx%4*9.0,(idx//4)*8.0,0)
    obj["catalog_name"]=name

# Add a simple dark studio floor and area lights for a useful catalogue render.
floor=mat("Studio | charcoal",(0.025,.032,.045),.25,.5)
cube("Studio floor",(13.5,2.5,-.16),(42,25,.25),floor,.08)
world=bpy.context.scene.world
if world: world.color=(.12,.12,.12)
bpy.ops.object.select_all(action="DESELECT")
for name,obj in created:
    # Export each vehicle around its own origin; keep the catalogue layout for the final preview.
    catalogue_location=obj.location.copy()
    obj.location=(0,0,0)
    # Select all geometry belonging to this root, including nested door hinges.
    descendants=set()
    stack=[obj]
    while stack:
        p=stack.pop()
        for ch in p.children:
            descendants.add(ch);stack.append(ch)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in [obj,*descendants]:
        if ob.type in {"MESH","EMPTY"}: ob.select_set(True)
    bpy.context.view_layer.objects.active=obj
    safe=name.lower().replace(" ","_")
    # Keep per-vehicle FBX and GLB exports, plus one master blend.
    # Blender exporter properties vary between versions; filter unsupported options.
    fbx_props=bpy.ops.export_scene.fbx.get_rna_type().properties
    fbx_options={
        "filepath":os.path.join(OUT_DIR,safe+".fbx"),
        "use_selection":True,
        "object_types":{"MESH","EMPTY"},
        "bake_anim":True,
        "add_leaf_bones":False,
    }
    fbx_options={k:v for k,v in fbx_options.items() if k in fbx_props}
    try:
        bpy.ops.export_scene.fbx(**fbx_options)
    except Exception as exc:
        print("FBX_EXPORT_WARNING", name, str(exc))
        # Keep the pipeline alive; GLB and editable BLEND are still deliverables.
    try:
        gltf_props=bpy.ops.export_scene.gltf.get_rna_type().properties
        gltf_options={
            "filepath":os.path.join(OUT_DIR,safe+".glb"),
            "export_format":"GLB",
            "use_selection":True,
            "export_animations":True,
        }
        gltf_options={k:v for k,v in gltf_options.items() if k in gltf_props}
        bpy.ops.export_scene.gltf(**gltf_options)
    except Exception as e:
        print("GLB_OPTIONAL_SKIP",name,str(e))
    obj.location=catalogue_location

# Combined scene and preview camera.
bpy.ops.object.select_all(action="SELECT")
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_DIR,"nextcrime-vehicle-catalog.blend"))
scene=bpy.context.scene
scene.render.engine="CYCLES";scene.cycles.device="CPU";scene.cycles.samples=20
scene.render.resolution_x=1600;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
bpy.ops.object.camera_add(location=(20,-33,28));cam=bpy.context.object;cam.name="Vehicle catalogue camera"
target=Vector((13.5,2.5,.6));cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler();cam.data.lens=48;scene.camera=cam
for loc,power,size in [((5,-10,18),4200,12),((25,10,14),3200,10),((-5,8,10),2600,8)]:
    bpy.ops.object.light_add(type="AREA",location=loc);light=bpy.context.object;light.data.energy=power;light.data.shape="DISK";light.data.size=size;light.rotation_euler=(Vector((13,2,1))-light.location).to_track_quat("-Z","Y").to_euler()
scene.render.image_settings.file_format="PNG";scene.render.filepath=os.path.join(OUT_DIR,"nextcrime-vehicle-catalog.png")
bpy.ops.render.render(write_still=True)
print("VEHICLE_CATALOG_EXPORTED",len(created),OUT_DIR)
