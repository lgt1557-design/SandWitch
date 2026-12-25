# 게임용 내보내기: 앉은 자세(Sit) + 잠들기(SleepIn)·자기(Sleep)·깨기(Wake), 콧물 방울과 물방울까지 한 FBX로
import sys,os; S=os.getcwd().replace('\\','/'); sys.path.insert(0,S+'/q')
from lib import *
from sleep import *
from mathutils import Matrix
OUT=sys.argv[-1]; FPS=30; ND_=7; o=bpy.data.objects['Char_Witch']; arm=o.parent; me=o.data; sc=bpy.context.scene; sc.render.fps=FPS; bpy.context.view_layer.update()
I=arm.matrix_world.inverted(); cd=Vector((.149,-.977,.151)).normalized()
# --- 방울 모양과 뼈 (미리보기 sleep_view.py와 같은 값)
src=open('q/sleep_view.py',encoding='utf8').read(); exec(src[src.index('def drop('):src.index('def line(')]); ND=Vector((.95,-.24,.06)).normalized(); fr=ND.to_track_quat('X','Z').to_matrix().to_4x4()
hit=o.ray_cast(Vector((.0012,-.5,.7800)),Vector((0,1,0)),depsgraph=bpy.context.evaluated_depsgraph_get()); NOSE=hit[1]+Vector((.0015,.001,0)); assert hit[0]
pb=arm.pose.bones; HEAD=P+'Head'; W0={'Bubble':(HEAD,I@Matrix.Translation(NOSE)@fr)}; C0=(I@Matrix.Translation(NOSE)@fr)@Vector((.0335,0,0))
for i in range(ND_): W0[f'Drop{i}']=('Root',I@Matrix.Translation(C0)@Matrix.Rotation(2*math.pi*i/ND_,4,'Y'))
rest={n:pb[p].bone.matrix_local@pb[p].matrix.inverted()@M for n,(p,M) in W0.items()}
def tri(m): b=bmesh.new(); b.from_mesh(m); bmesh.ops.triangulate(b,faces=b.faces); b.to_mesh(m); b.free()
parts=[]
q=drop('Bubble',.0205,.0540,[]); parts.append((q,'Bubble',0))
h=bpy.data.objects.new('hl',bpy.data.meshes.new('hl')); b_=bmesh.new(); bmesh.ops.create_uvsphere(b_,u_segments=14,v_segments=8,radius=.0043); b_.to_mesh(h.data); b_.free(); sc.collection.objects.link(h)
# 반짝임은 자는 동안(고개를 기울였을 때) 카메라 쪽 왼쪽 위에 오도록 놓는다
rig=Rig(arm); H0=pb[HEAD].matrix.copy(); rig.set(S1); bpy.context.view_layer.update(); X=pb[HEAD].matrix@H0.inverted()@W0['Bubble'][1]; rig.set((0,)*5); bpy.context.view_layer.update()
h.data.transform(Matrix.Translation(X.inverted()@(X@Vector((.0335,0,0))+cd*.0215+Vector((.0065,0,.0085))))); parts.append((h,'Bubble',1))
for i in range(ND_): parts.append((drop('d%d'%i,.0036,.0105,[]),f'Drop{i}',0))
mats=[bpy.data.materials.new(n) for n in ('M_Witch_Bubble','M_Witch_BubbleShine')]
for q,b,m in parts:
    tri(q.data); q.data.materials.clear(); [q.data.materials.append(x) for x in mats]; q.data.polygons.foreach_set('material_index',[m]*len(q.data.polygons)); q.data.polygons.foreach_set('use_smooth',[True]*len(q.data.polygons)); q.data.transform(rest[b]); g=q.vertex_groups.new(name=b); g.add(list(range(len(q.data.vertices))),1,'REPLACE')
for x in bpy.context.selected_objects: x.select_set(False)
for q,_,_ in parts: q.select_set(True)
bub=parts[0][0]; bpy.context.view_layer.objects.active=bub; bpy.ops.object.join(); bub.name=bub.data.name='Bubble'; bub.select_set(False)
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT')
for n,(p,_) in W0.items():
    e=arm.data.edit_bones.new(n); e.head=(0,0,0); e.tail=(0,.01,0); e.matrix=rest[n]; e.length=.01; e.parent=arm.data.edit_bones[p]; e.use_connect=False
bpy.ops.object.mode_set(mode='OBJECT'); bub.parent=arm; bub.modifiers.new('뼈대','ARMATURE').object=arm; bpy.context.view_layer.update()
for n in W0: assert (pb[n].matrix-W0[n][1]).to_4x4().median_scale<2 and (pb[n].matrix.translation-W0[n][1].translation).length<1e-5,n
# --- 재질과 면 순서 (export.py와 같다)
MI=np.empty(len(me.polygons),np.int32); me.polygons.foreach_get('material_index',MI); me.materials.clear()
for n in ('M_Witch_Body','M_Witch_Face'): me.materials.append(bpy.data.materials.new(n))
me.polygons.foreach_set('material_index',MI)
for a in ('smooth_n','col','part'):
    if a in me.attributes: me.attributes.remove(me.attributes[a])
bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.sort_elements(type='MATERIAL',elements={'FACE'}); bpy.ops.object.mode_set(mode='OBJECT')
# --- 동작 굽기
for b in pb: b.rotation_mode='QUATERNION'
rig=Rig(arm); TINY=.001; INSIDE=I@Matrix.Translation((0,.01,.80)); HIDE=W0['Bubble'][1].inverted()@INSIDE    # 안 보일 때는 아주 작게 해서 머리 안에 숨긴다
def apply(v,pop=None):
    rig.set(v); bs=v[4]*1.08; pb['Bubble'].matrix_basis=Matrix.Scale(bs,4) if bs>.02 else HIDE@Matrix.Scale(TINY,4)
    for i in range(ND_):
        M=W0[f'Drop{i}'][1].inverted()@INSIDE@Matrix.Scale(TINY,4)
        if pop is not None and 0<pop<.42:
            a=2*math.pi*(i+.3)/ND_; w=Vector((math.cos(a),0,math.sin(a))); u=1-(1-pop/.42)**2
            T=I@Matrix.Translation(CW+w*(.016+.036*u)+Vector((0,-.02,-.03*(pop/.42)**2)))@(-w).to_track_quat('X','Z').to_matrix().to_4x4()
            M=W0[f'Drop{i}'][1].inverted()@T@Matrix.Scale(1.15*(1-(pop/.42)**3),4)
        pb[f'Drop{i}'].matrix_basis=M
v_=pose_wake(POP); rig.set(v_); bpy.context.view_layer.update(); CW=arm.matrix_world@(pb[HEAD].matrix@H0.inverted()@W0['Bubble'][1])@Vector((.0335,0,0))
clips={'Sit':(1.0,lambda t:((0,)*5,None)),'SleepIn':(IN,lambda t:(pose_in(t),None)),'Sleep':(LOOP,lambda t:(pose_loop(t),None)),'Wake':(WAKE,lambda t:(pose_wake(t),t-POP))}
chk={}
for n,(L_,f) in clips.items():
    arm.animation_data_clear(); arm.animation_data_create(); arm.animation_data.action=bpy.data.actions.new(n); arm.animation_data.action.use_fake_user=True; last={}
    N=round(L_*FPS)
    for k in range(N+1):
        v,p=f(k/FPS); apply(v,p)
        for b in pb:
            q=b.rotation_quaternion
            if b.name in last and last[b.name].dot(q)<0: b.rotation_quaternion=-q
            last[b.name]=b.rotation_quaternion.copy()
            for c in ('location','rotation_quaternion','scale'): b.keyframe_insert(c,frame=k+1)
    chk[n]=N
apply((0,)*5); print('LOG clips',chk,'bubble tris',len(bub.data.polygons))
sc.frame_start=1; sc.frame_end=97
for x in bpy.context.selected_objects: x.select_set(False)
for x in (o,bub,arm): x.select_set(True)
bpy.context.view_layer.objects.active=arm
bpy.ops.export_scene.fbx(filepath=OUT,use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,mesh_smooth_type='OFF',axis_forward='-Z',axis_up='Y'); print('LOG export',len(me.polygons),len(me.vertices))
