# 거북이 뼈대: 토끼 h3_rig.py와 같은 방법. 원본에 넣은 뼈대를 t1과 같은 식(warp)으로 옮겨 다듬은 거북이에 붙이고, 등딱지는 따로 둔 뼈(Shell)에 단단히 고정한다. Shell은 등뼈(Spine1)를 그대로 따라다니고, 돌진할 때(t4)만 몸통과 따로 움직인다
# blender -b 거북이.blend -P t3_rig.py -- 결과.blend 결과.fbx 이름=동작.glb[;시작;길이;고개;팔] ...   (동작 파일에는 뼈대도 들어 있다)
# 시작·길이는 1/30초 단위로 잘라 반복할 구간, 고개는 고개 꺾임을 남기는 비율(1이면 그대로), 팔은 배에 파묻히지 않게 바깥으로 벌리는 각도
import bpy, sys, os, math, numpy as np
from mathutils import Vector, Matrix, Quaternion
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from warp import warp; from common import HEAD, SHELL
args=sys.argv[sys.argv.index('--')+1:]; out,fbx=args[:2]; clips=[a.split('=',1) for a in args[2:]]
lo=bpy.data.objects['Char_Turtle']; OFF=np.array([0,-.0081,0])      # VARCO가 뼈대를 넣으며 가운데로 옮긴 만큼
rig=None; BACK='Shell'
def smooth(o,n):
    '''이웃한 점끼리 영향값을 섞어 접히는 곳의 잔주름을 없앤다'''
    W=np.zeros((len(o.data.vertices),len(o.vertex_groups)))
    for v in o.data.vertices:
        for g in v.groups: W[v.index,g.group]=g.weight
    e=np.array([x.vertices for x in o.data.edges]); c=np.bincount(e.ravel(),minlength=len(W))[:,None]
    for _ in range(n):
        s=np.zeros_like(W); np.add.at(s,e[:,0],W[e[:,1]]); np.add.at(s,e[:,1],W[e[:,0]]); W=.5*W+.5*s/np.maximum(c,1)
    al=list(range(len(W)))
    for j,g in enumerate(o.vertex_groups):
        g.remove(al)
        for i in np.flatnonzero(W[:,j]>.004): g.add([int(i)],float(W[i,j]),'REPLACE')
def loop(act,name,i,n,keep,arms):
    '''동작에서 i부터 n만큼 잘라 앞을 보게 돌리고, 끝을 처음과 이어 반복되는 동작으로 굽는다'''
    sc=bpy.context.scene; rig.animation_data.action=act; f0=act.frame_range[0]; k=sc.render.fps/30; pb=rig.pose.bones; m=6; src=[]
    for s in range(-m,n):
        f=f0+(i+s if i+s>=0 else i+s+n)*k; sc.frame_set(int(f),subframe=f-int(f)); src.append({b.name:(b.matrix_basis.to_quaternion(),b.location.copy()) for b in pb}|{'yaw':(lambda d:math.atan2(d.y,d.x))(pb['LeftUpLeg'].head-pb['RightUpLeg'].head)})
    yaw=round(np.mean([x['yaw'] for x in src[m:]])/(math.pi/4))*math.pi/4;   # VARCO 동작은 45도 단위로 틀어져 있다
    pose=src[m:]
    for j in range(m):      # 마지막 m칸을 시작 바로 앞 자세로 서서히 바꾼다
        a,b,w=pose[n-m+j],src[j],(j+1)/(m+1)
        pose[n-m+j]={x:(a[x][0].slerp(b[x][0],w),a[x][1].lerp(b[x][1],w)) for x in a if x!='yaw'}
    rig.animation_data.action=None; new=bpy.data.actions.new(name+'_loop'); new.use_fake_user=True; rig.animation_data.action=new; low=[]
    turn=Matrix.Rotation(-yaw,3,'Z'); sc.render.fps=30
    def put(s,dz):
        for b in pb: b.rotation_mode='QUATERNION'; b.matrix_basis.identity(); b.rotation_quaternion,b.location=pose[s%n][b.name]
        R=rig.data.bones['Root'].matrix_local.to_3x3(); b=pb['Root']; b.rotation_quaternion=(R.inverted()@turn@R).to_quaternion()@b.rotation_quaternion; b.location=R.inverted()@(turn@(R@b.location)+Vector((0,0,dz)))
        bpy.context.view_layer.update(); h=pb['Head']; H=rig.data.bones['Head'].matrix_local.to_quaternion(); d=h.matrix.to_quaternion()@H.inverted()
        h.matrix=Matrix.Translation(h.matrix.to_translation())@(Quaternion().slerp(d,keep)@H).to_matrix().to_4x4()
        for x,k in (('LeftArm',-1),('RightArm',1)): b=pb[x]; q=b.matrix.copy(); b.matrix=Matrix.Translation(q.to_translation())@Matrix.Rotation(math.radians(arms*k),4,'Y')@q.to_quaternion().to_matrix().to_4x4()
        bpy.context.view_layer.update(); k=pb['Spine1']; pb['Shell'].matrix=k.matrix@k.bone.matrix_local.inverted()@pb['Shell'].bone.matrix_local; bpy.context.view_layer.update()
    for s in range(n):
        put(s,0); e=lo.evaluated_get(bpy.context.evaluated_depsgraph_get()); low.append(min(v.co.z for v in e.data.vertices))
    for s in range(n+1):
        put(s,-min(low))
        for b in pb: b.keyframe_insert('rotation_quaternion',frame=s+1); b.keyframe_insert('location',frame=s+1)
    bpy.data.actions.remove(act); new.name=name; sc.frame_start,sc.frame_end=1,n+1
    print('loop',name,'frames',n,'yaw',round(math.degrees(yaw),1),'floor',np.round(low,3)); return new
def load(f):
    old=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f); new=[o for o in bpy.data.objects if o not in old]
    return next(o for o in new if o.type=='ARMATURE'),max((o for o in new if o.type=='MESH'),key=lambda o:len(o.data.vertices)),new
for name,spec in clips:
    f,*cut=spec.split(';')
    arm,src,new=load(f); act=arm.animation_data.action; act.name=name; act.use_fake_user=True
    if rig is None:
        rig=arm; rig.name=rig.data.name='Rig_Turtle'; rig.data.pose_position='REST'
        M=np.array(src.matrix_world); P=np.array([v.co for v in src.data.vertices])@M[:3,:3].T+M[:3,3]; mid=(P.min(0)+P.max(0))/2*[1,1,0]; Q=warp(P-mid+OFF)   # 동작 파일은 자리가 옆으로 밀려 있어 가운데로 맞춘다
        mod=[m for m in src.modifiers if m.type=='ARMATURE']; [src.modifiers.remove(m) for m in mod]
        src.parent=None; src.matrix_world.identity(); src.data.vertices.foreach_set('co',Q.astype('f').ravel()); src.data.update()
        # 뼈는 방향을 그대로 두고 자리만 옮긴다 (동작의 회전값이 그대로 맞는다)
        for o in bpy.context.selected_objects: o.select_set(False)
        rig.select_set(True); bpy.context.view_layer.objects.active=rig; bpy.ops.object.mode_set(mode='EDIT'); W=rig.matrix_world.copy(); I=W.inverted()
        eb=list(rig.data.edit_bones); 
        for b in eb: b.use_connect=False
        H=warp(np.array([(W@b.head)[:] for b in eb])-mid+OFF); L=[b.tail-b.head for b in eb]
        for b,h,l in zip(eb,H,L):
            if b.name=='Root': h=(0,0,h[2])
            b.head=I@Vector(h); b.tail=b.head+l
        s=rig.data.edit_bones.new('Shell'); s.parent=rig.data.edit_bones['Root']; s.head=I@Vector((0,SHELL['y'],SHELL['z'])); s.tail=s.head+Vector((0,0,.12))
        bpy.ops.object.mode_set(mode='OBJECT')
        for o in bpy.context.selected_objects: o.select_set(False)
        lo.select_set(True); src.select_set(True); bpy.context.view_layer.objects.active=src
        lo.vertex_groups.new(name='Shell')
        bpy.ops.object.data_transfer(data_type='VGROUP_WEIGHTS',vert_mapping='POLYINTERP_NEAREST',layers_select_src='ALL',layers_select_dst='NAME',use_create=True)
        src.select_set(False); bpy.context.view_layer.objects.active=lo
        smooth(lo,8)
        Z=np.array([v.co for v in lo.data.vertices]); head=[int(i) for i in np.flatnonzero((((abs(Z[:,0])/HEAD['rx'])**2.25+(abs(Z[:,1]-HEAD['y'])/HEAD['ry'])**2.25+(abs(Z[:,2]-HEAD['z'])/HEAD['rz'])**2.25)<1.12)&(Z[:,2]>.665))]    # 머리는 머리뼈만 따라간다
        for g in lo.vertex_groups:
            if g.name!='Head': g.remove(head)
        lo.vertex_groups['Head'].add(head,1,'REPLACE')
        q=SHELL; rr=np.hypot(Z[:,0]/q['rx'],(Z[:,2]-q['z'])/q['rz']); inhead=np.zeros(len(Z),bool); inhead[head]=True
        shell=[int(i) for i in np.flatnonzero((rr<1.2)&~inhead&(Z[:,1]>q['y']-.035*np.sqrt(np.clip(1-rr*rr,0,1))-.008-.022*np.clip(1-abs(rr-1)/.12,0,1)**.5))]    # 등딱지
        for g in lo.vertex_groups:
            if g.name!=BACK: g.remove(shell)
        lo.vertex_groups[BACK].add(shell,1,'REPLACE')
        # 등딱지와 맞닿은 살은 몇 칸에 걸쳐 서서히 등뼈를 따라가게 한다
        fix=np.zeros(len(Z),bool); fix[shell]=True; k=fix.astype(float); e=np.array([x.vertices for x in lo.data.edges]); c=np.maximum(np.bincount(e.ravel(),minlength=len(Z)),1)
        for _ in range(6): k=(np.bincount(e[:,0],k[e[:,1]],len(Z))+np.bincount(e[:,1],k[e[:,0]],len(Z)))/c; k[fix]=1; k[head]=0
        for i in np.flatnonzero((k>.02)&~fix):
            v=lo.data.vertices[int(i)]
            for g in v.groups: g.weight*=1-k[i]
            lo.vertex_groups[BACK].add([int(i)],float(k[i]),'ADD')
        bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
        lo.parent=rig; lo.modifiers.new('뼈대','ARMATURE').object=rig; rig.data.pose_position='POSE'; keep=rig
        print('bones',len(rig.data.bones),'no weight',sum(not v.groups for v in lo.data.vertices),'shell',len(shell))
    print('clip',name,act.frame_range[:])
    for o in new:
        if o is not rig: bpy.data.objects.remove(o)
    if cut: loop(act,name,int(cut[0]),int(cut[1]),float(cut[2]),float(cut[3]))
rig.animation_data_create(); rig.animation_data.action=bpy.data.actions[clips[0][0]]
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=out)
for o in bpy.context.selected_objects: o.select_set(False)
rig.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=fbx,use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
