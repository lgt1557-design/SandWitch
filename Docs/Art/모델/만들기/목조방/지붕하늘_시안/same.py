import bpy,numpy as np
P='C:/SandWitch/SandWitch_Unity/'
def load(f):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=P+f); d={}
    for o in bpy.data.objects:
        me=o.data; v=np.array([o.matrix_world@q.co for q in me.vertices]); uv=np.array([l.uv for l in me.uv_layers[0].data]); me.calc_loop_triangles(); d[o.name]=(v,uv,len(me.loop_triangles))
    return d
a=load('Assets/_Project/Art/Env/Room/Env_Room.fbx'); b=load('Docs/Art/모델/목조방/Env_Room.fbx')
bad=[n for n in a if n not in b or a[n][0].shape!=b[n][0].shape or np.abs(a[n][0]-b[n][0]).max()>1e-4 or np.abs(a[n][1]-b[n][1]).max()>1e-4]
new=[n for n in b if n not in a]
print('OK old',len(a),'changed',bad,'new',len(new),'tris',sum(x[2] for x in a.values()),'->',sum(x[2] for x in b.values())); print('OK Wall in new:',[n for n in new if 'Wall' in n])
import collections; print('OK',collections.Counter(n.rstrip('0123456789').rstrip('_') for n in new))
