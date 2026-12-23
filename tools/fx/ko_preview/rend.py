import bpy,sys,struct,numpy as np,os,math
d,out,frames,W,H=sys.argv[sys.argv.index('--')+1:][:5]; want=None if frames=='all' else set(map(int,frames.split(','))); only=sys.argv[sys.argv.index('--')+6:]
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.012,.022,.06,1)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.sensor_fit='VERTICAL'; c.data.angle=math.radians(38); D=1/math.tan(math.radians(19)); c.location=(1.68,-D,0); c.rotation_euler=(math.pi/2,0,0)
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=8; sc.render.resolution_x=int(W); sc.render.resolution_y=int(H); sc.view_settings.view_transform='Standard'; sc.render.image_settings.file_format='JPEG'
# the shader's look: stepped light on the vertex colour, glow lifts it
m=bpy.data.materials.new('m'); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); e=nt.nodes.new('ShaderNodeEmission'); o=nt.nodes.new('ShaderNodeOutputMaterial'); a=nt.nodes.new('ShaderNodeVertexColor'); a.layer_name='c'; nt.links.new(a.outputs[0],e.inputs[0]); nt.links.new(e.outputs[0],o.inputs[0]); m.use_backface_culling=True
L=np.array([-.35,.75,-.56]); L/=np.linalg.norm(L)
def lin(x): return np.where(x<=.04045,x/12.92,((x+.055)/1.055)**2.4)
def mesh(v,f,col):
    me=bpy.data.meshes.new('k'); me.vertices.add(len(v)); me.vertices.foreach_set('co',v[:,[0,2,1]].astype('f4').ravel()); n=len(f)
    me.loops.add(n*3); me.loops.foreach_set('vertex_index',f.ravel()); me.polygons.add(n); me.polygons.foreach_set('loop_start',np.arange(0,n*3,3)); me.update()
    ca=me.color_attributes.new('c','FLOAT_COLOR','POINT'); ca.data.foreach_set('color',np.c_[lin(np.clip(col,0,1)),np.ones(len(col))].astype('f4').ravel()); me.materials.append(m); ob=bpy.data.objects.new('k',me); sc.collection.objects.link(ob); return ob
for fn in sorted(os.listdir(d)):
    if not fn.endswith('.bin') or (only and fn[:-4] not in only): continue
    b=open(d+'/'+fn,'rb').read(); p=0
    while p<len(b):
        f,nv,nt_=struct.unpack_from('<3i',b,p); p+=12
        q=np.frombuffer(b,'<f4',nv*13,p); p+=nv*52; t=np.frombuffer(b,'<i4',nt_,p).reshape(-1,3); p+=nt_*4
        if want and f not in want: continue
        v,n,h=(q[i*nv*3:(i+1)*nv*3].reshape(-1,3) for i in range(3)); c4=q[nv*9:].reshape(-1,4)
        nl=n@L; lit=np.where(nl>.35,1.08,np.where(nl>-.15,.86,.62)); g=c4[:,3]; k=(lit*(1-g)+1.12*g)[:,None]; rim=np.clip(1+n[:,2],0,1)**3*.25
        obs=[]
        if nv:
            obs.append(mesh(v,t[:,::-1],c4[:,:3]*k+rim[:,None]*(1-g)[:,None]))
            obs.append(mesh(v+h*.011,t,c4[:,:3]*.22))
        sc.render.filepath=f'{out}/{fn[:-4]}_{f:03d}.jpg'; bpy.ops.render.render(write_still=True)
        for ob in obs: me=ob.data; bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
