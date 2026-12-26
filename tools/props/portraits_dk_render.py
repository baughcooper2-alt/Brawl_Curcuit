# blender -b --python portraits_dk_render.py -- <fighter.glb> <a> "<job>;<job>..." [dome: cx,cy,cz,rx,ry,rz,cut]
#   job: name,clip,frame at 60 a second (or a share: "50%"),yaw,pitch,x,z,distance,width,height      (jobs used: portraits_dk.sh)
import bpy,sys,math
from mathutils import Vector
src,out,jobs,*dome=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
import os; sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','fighters','kit')); import lamps; lamps.light()
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); sc=bpy.context.scene
for o in bpy.data.objects:
    if o.type=='MESH' and o.name!='Sphere' and o.parent!=arm and not any(m.type=='ARMATURE' for m in o.modifiers): o.hide_render=True
sc.render.engine='BLENDER_EEVEE'; sc.render.film_transparent=True; sc.view_settings.view_transform='Standard'; sc.eevee.taa_render_samples=48
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.72,.95,1); w.node_tree.nodes['Background'].inputs[1].default_value=.55
def lamp(loc,e,c,s):
    l=bpy.data.lights.new('l','AREA'); l.energy=e; l.color=c; l.size=s; o=bpy.data.objects.new('l',l); sc.collection.objects.link(o); o.location=loc; o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((-2.2,-3.6,3.2),175,(1,.96,.9),2); lamp((3,-2.5,1.4),60,(.8,.75,1),2); lamp((2.6,2.6,2.8),330,(.75,.45,1),1.2); lamp((-2.8,2.4,2.2),230,(.6,.7,1),1.2)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.lens=100
arm.animation_data_create()
for t in list(arm.animation_data.nla_tracks): t.mute=True
for o in bpy.data.objects:
    if o.type=='MESH' and o.data.shape_keys: print('KEYS',o.name,[k.name for k in o.data.shape_keys.key_blocks])
if dome:   # Darwin's glass, over the brain (the game draws its own: FighterView.Dome)
    from mathutils import Matrix
    import bmesh
    cx,cy,cz,rx,ry,rz,cut=map(float,dome[0].split(',')); bpy.ops.mesh.primitive_uv_sphere_add(segments=96,ring_count=48); D=bpy.context.object; D.data.transform(Matrix.Diagonal((rx,ry,rz,1)))
    bm=bmesh.new(); bm.from_mesh(D.data); bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,0,cut-cz),plane_no=(0,0,1),clear_inner=True); bm.to_mesh(D.data)
    for q in D.data.polygons: q.use_smooth=True
    m=bpy.data.materials.new('glass'); m.use_nodes=True; n=m.node_tree; n.nodes.clear(); O,T,E,G,X,L,A=(n.nodes.new('ShaderNode'+k) for k in('OutputMaterial','BsdfTransparent','Emission','BsdfGlossy','MixShader','LayerWeight','AddShader'))
    L.inputs[0].default_value=.3; E.inputs[0].default_value=(.55,.62,.80,1); E.inputs[1].default_value=.9; G.inputs[0].default_value=(.16,.16,.16,1); G.inputs[1].default_value=.12
    n.links.new(L.outputs[1],X.inputs[0]); n.links.new(T.outputs[0],X.inputs[1]); n.links.new(E.outputs[0],X.inputs[2]); n.links.new(X.outputs[0],A.inputs[0]); n.links.new(G.outputs[0],A.inputs[1]); n.links.new(A.outputs[0],O.inputs[0])
    m.surface_render_method='BLENDED'; D.data.materials.append(m); D.visible_shadow=False; off=(arm.matrix_world@arm.data.bones['brain_dome'].matrix_local).inverted()@Matrix.Translation((cx,cy,cz))
import os
KV=dict(x.split('=') for x in os.environ.get('KEYS','').split(',') if x)
for job in jobs.split(';'):
    P=job.split(',')+['','']; name,clip,f,yaw,pitch,cx,cz,dist,W,H,keys,hide=P[:12]; a=bpy.data.actions[clip]; f=float(f[:-1])/100*(a.frame_range[1])*60/sc.render.fps if f.endswith('%') else float(f); yaw,pitch,cx,cz,dist=map(float,(yaw,pitch,cx,cz,dist)); arm.animation_data.action=a
    if hasattr(arm.animation_data,'action_slot') and a.slots: arm.animation_data.action_slot=a.slots[0]
    fps=sc.render.fps; sc.frame_set(int(round(f/60*fps)),subframe=0) if fps!=60 else sc.frame_set(int(f))
    import wear; wear.wear(arm,src,*name.split('_'))   # (its expression: tools/fighters/kit/wear.py)
    if dome: bpy.context.view_layer.update(); D.matrix_world=arm.matrix_world@arm.pose.bones['brain_dome'].matrix@off
    y=math.radians(yaw); p=math.radians(pitch); at=Vector((cx*math.cos(y),cx*math.sin(y),cz))
    cam.location=at+Vector((math.sin(y)*math.cos(p),-math.cos(y)*math.cos(p),math.sin(p)))*dist; cam.rotation_euler=(at-cam.location).to_track_quat('-Z','Y').to_euler()
    for o in bpy.data.objects:
        if o.type=='MESH' and o.data.shape_keys and keys:
            sk=o.data.shape_keys; sk.animation_data_clear()
            for kb in sk.key_blocks[1:]: kb.value=0
            for kv in keys.split('&'):
                n,v=kv.split('=')
                for kb in sk.key_blocks:
                    if n in kb.name: kb.value=float(v)
        if o.type=='MESH' and o.find_armature() is not None or o.parent==arm: o.hide_render=bool(hide) and any(h in o.name for h in hide.split('&'))
    print('KV',name,[(kb.name,round(kb.value,2)) for o in bpy.data.objects if o.type=='MESH' and o.data.shape_keys for kb in o.data.shape_keys.key_blocks if kb.value])
    sc.render.resolution_x,sc.render.resolution_y=int(W),int(H); sc.render.filepath=f'{out}/{name}.png'; bpy.ops.render.render(write_still=True)
