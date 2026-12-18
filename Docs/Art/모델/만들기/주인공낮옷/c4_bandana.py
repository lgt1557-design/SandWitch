# 두건: 머리 위를 덮는 모자 모양(머리 표면에서 띄움) + 단 + 뒤 왼쪽 매듭과 늘어진 두 자락.
# 머리카락(Char_Hero_Hair)은 두건에 가려지므로 숨긴다.
import sys;sys.path.insert(0,'C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공낮옷')
import importlib,cl;importlib.reload(cl);from cl import *

C=Vector((0,0.0,1.55))  # 머리 중심(비추는 기준)
HEM_F=1.612  # 앞 단 높이(눈썹 위)
HEM_B=1.535  # 뒤 단 높이
GAP=0.013    # 머리에서 떨어진 거리
KNOT=Vector((0.075,0.135,1.555))  # 매듭 위치(캐릭터 왼쪽 = +X, 뒤 = +Y)

H=bpy.data.objects['Char_Hero_Head'];T=bvh(H)
if 'Cloth_Hero_Bandana' in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects['Cloth_Hero_Bandana'])
def hem(y): return HEM_F+(HEM_B-HEM_F)*np.clip((y+0.15)/0.30,0,1)

bm=bmesh.new();bmesh.ops.create_uvsphere(bm,u_segments=64,v_segments=40,radius=0.3)
for v in bm.verts: v.co+=C
for v in bm.verts:
    d=(v.co-C).normalized();h=T.ray_cast(C+d*0.4,-d)
    v.co=(h[0]+d*GAP) if h[0] else C+d*0.17
me=bpy.data.meshes.new('Cloth_Hero_Bandana');bm.to_mesh(me);bm.free()
o=bpy.data.objects.new('Cloth_Hero_Bandana',me);H.users_collection[0].objects.link(o)
# 닫힌 공 상태에서 매끈하게(얼굴 굴곡을 덜 따름) → 머리 안으로 안 들어가게
P=co(o);E=np.array([e.vertices[:] for e in me.edges]);N=len(P)
a=np.r_[E[:,0],E[:,1]];b2=np.r_[E[:,1],E[:,0]];deg=np.maximum(np.bincount(a,minlength=N),1)
for it in range(8):
    for _ in range(6):
        Q=np.stack([np.bincount(a,P[b2,k],N) for k in range(3)],1)/deg[:,None];P+=.5*(Q-P)
    for i in range(N):
        q,_,_,d=T.find_nearest(Vector(P[i]))
        if q is not None and d<GAP:
            v=P[i]-np.array(q);P[i]=np.array(q)+v/max(np.linalg.norm(v),1e-6)*GAP
setco(o,P)
# 단: 앞(HEM_F)에서 뒤(HEM_B)로 기운 평면으로 잘라 깨끗한 경계를 만든다
k=(HEM_B-HEM_F)/0.30
bm=bmesh.new();bm.from_mesh(me)
bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,-0.15,HEM_F),plane_no=Vector((0,-k,1)).normalized(),clear_inner=True)
bm.to_mesh(me);bm.free()
set_uv(me,lambda f,cs:dome(cs,C,0.15))  # UV: 정수리를 가운데 두고 둥글게

parts=[]
P=co(o);L=boundary_loops(o)[0]
ring=smooth_loop(resample(P[L],90),3)
cen=np.c_[np.zeros(len(ring)),np.zeros(len(ring)),ring[:,2]+0.0]
cen[:,1]=0.0
parts.append(tube('hem',ring,cen,0.0,0.007,0.011,R=10))
# 매듭: 납작한 공
bk=bmesh.new();uvlayer(bk);bmesh.ops.create_uvsphere(bk,u_segments=14,v_segments=10,radius=0.032,calc_uvs=True)
out=(KNOT-C);out.z=0;out.normalize()
for v in bk.verts:
    p=v.co.copy();v.co=KNOT+out*(p.y*0.55+0.012)+Vector((-out.y,out.x,0))*p.x*1.1+Vector((0,0,p.z*0.9))
mk=bpy.data.meshes.new('knot');bk.to_mesh(mk);bk.free();parts.append(mk)
# 늘어진 두 자락: 매듭에서 아래·바깥으로 가늘어지는 납작한 천
side=Vector((-out.y,out.x,0))
for k,(dx,ln) in enumerate(((-0.6,0.12),(0.7,0.10))):
    bt=bmesh.new();rows=[];M=8
    for i in range(M+1):
        t=i/M;w=0.028*(1-t)+0.016*t
        c=KNOT+out*(0.02+0.03*t)+side*(dx*0.03*t)+Vector((0,0,-ln*t))
        rows.append([bt.verts.new(c+side*w*s+out*0.004*abs(s)) for s in (-1,-0.5,0,0.5,1)])
    for i in range(M):
        for j in range(4): bt.faces.new((rows[i][j],rows[i][j+1],rows[i+1][j+1],rows[i+1][j]))
    mt=bpy.data.meshes.new('tail');bt.to_mesh(mt);bt.free();set_uv(mt,lambda f,cs:plane(cs,side,(0,0,1)));parts.append(mt)
bm=bmesh.new();bm.from_mesh(me)
for m2 in parts: bm.from_mesh(m2);bpy.data.meshes.remove(m2)
bm.to_mesh(me);bm.free()
for p in me.polygons: p.use_smooth=True
sol=o.modifiers.new('두께','SOLIDIFY');sol.thickness=0.004;sol.offset=1
m=bpy.data.materials.get('M_Hero_Bandana') or bpy.data.materials.new('M_Hero_Bandana');rgb=(0.48,0.09,0.05)
m.diffuse_color=(*rgb,1);m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(*rgb,1)
me.materials.append(m)
hair=bpy.data.objects['Char_Hero_Hair'];hair.hide_render=True;hair.hide_viewport=True
result={'verts':len(me.vertices)}
