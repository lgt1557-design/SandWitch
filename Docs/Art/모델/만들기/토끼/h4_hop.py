# 토끼가 각성제로 빨라질 때의 점프. Leap: 몸을 쭉 뻗는 점프(반복), Flip: 앞으로 한 바퀴 도는 공중제비(반복)
# blender -b 토끼_뼈대.blend -P h4_hop.py -- 결과.blend 결과.fbx Leap Flip     (Run이 들어 있는 파일에 고른 동작을 더한다)
import bpy, sys, math, numpy as np
from mathutils import Matrix, Vector
args=sys.argv[sys.argv.index('--')+1:]; out,fbx=args[:2]; want=args[2:]
N=15; UP,DOWN=.16,.90        # 한 번 뛰는 시간(1/30초 단위), 발이 떨어지는 때와 닿는 때
rig=bpy.data.objects['Rig_Hare']; body=bpy.data.objects['Char_Hare']; pb=rig.pose.bones; sc=bpy.context.scene; sc.render.fps=30; up=bpy.context.view_layer.update
for n in('Leap','Flip'):
    if n in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[n])
# 자세: 몸 숙임, 고개 숙임, 허벅지, 종아리, 위팔, 아래팔 (각도. 아래가 0, 앞이 +), 팔 벌림
KEY={'Leap':[(0,34,6,72,-42,-55,-30,30),(.16,46,4,-30,-48,100,110,32),(.42,68,8,-66,-82,128,138,34),(.70,44,4,38,-46,62,86,30),(.90,20,2,58,2,-10,14,30),(1,34,6,72,-42,-55,-30,30)],
     'Flip':[(0,34,6,72,-42,-55,-30,30),(.16,30,0,-22,-34,130,140,34),(.34,52,34,92,-34,58,96,22),(.72,52,34,92,-34,58,96,22),(.90,20,2,56,0,20,40,34),(1,34,6,72,-42,-55,-30,30)]}
HEIGHT={'Leap':.36,'Flip':.52}
ease=lambda t:(lambda t:t*t*(3-2*t))(min(1,max(0,t)))
def at(k,t):
    for a,b in zip(k,k[1:]):
        if t<=b[0]: w=ease((t-a[0])/(b[0]-a[0])); return [x+(y-x)*w for x,y in zip(a[1:],b[1:])]
def aim(bone,child,d):
    '''뼈가 child 쪽으로 뻗는 방향을 d로 돌린다'''
    b=pb[bone]; r=(rig.data.bones[child].head_local-b.bone.head_local); q=r.rotation_difference(d); up(); b.matrix=Matrix.Translation(b.matrix.to_translation())@q.to_matrix().to_4x4()@b.bone.matrix_local.to_quaternion().to_matrix().to_4x4(); up()
def face(bone,deg):
    b=pb[bone]; up(); b.matrix=Matrix.Translation(b.matrix.to_translation())@Matrix.Rotation(math.radians(deg),4,'X')@b.bone.matrix_local.to_quaternion().to_matrix().to_4x4(); up()
def low():
    e=body.evaluated_get(bpy.context.evaluated_depsgraph_get()); a=np.empty(len(e.data.vertices)*3,'f'); e.data.vertices.foreach_get('co',a); return float(a[2::3].min())
def pose(k,t,spin,z=None):
    lean,head,thigh,shin,arm,fore,wide=at(k,t)
    for b in pb: b.rotation_mode='QUATERNION'; b.matrix_basis.identity()
    face('Hips',lean*.75); face('Spine1',lean); face('Head',head)
    for s,n in((1,'Left'),(-1,'Right')):
        d=lambda a,w: Vector((s*math.sin(math.radians(w)),-math.sin(math.radians(a))*math.cos(math.radians(w)),-math.cos(math.radians(a))*math.cos(math.radians(w))))
        aim(n+'Arm',n+'ForeArm',d(arm,wide)); aim(n+'ForeArm',n+'Hand',d(fore,wide*.5)); aim(n+'UpLeg',n+'Leg',d(thigh+s*4,8)); aim(n+'Leg',n+'Foot',d(shin-s*4,4))
    r=pb['Root']; L=r.bone.matrix_local; c=pb['Spine'].head.copy(); T=Matrix.Translation(c)@Matrix.Rotation(spin,4,'X')@Matrix.Translation(-c)
    r.matrix_basis=L.inverted()@T@L; up(); dz=-low() if z is None else z-c.z
    r.matrix_basis=L.inverted()@Matrix.Translation((0,-.05-c.y*0,dz))@T@L; up(); return c.z+dz
rest=rig.data.bones['Spine'].head_local.copy()
for name in want:
    k=KEY[name]; z0=pose(k,UP,0); z1=pose(k,DOWN,0); a=bpy.data.actions.new(name); a.use_fake_user=True; rig.animation_data.action=a
    for i in range(N+1):
        t=i/N; w=(t-UP)/(DOWN-UP); air=0<w<1
        pose(k,t,2*math.pi*ease((t-.20)/.62) if name=='Flip' else 0,z0+(z1-z0)*w+HEIGHT[name]*4*w*(1-w) if air else None)
        for b in pb:
            for c in('location','rotation_quaternion'): b.keyframe_insert(c,frame=i+1)
    print('act',name,N,round(z0,3),round(z1,3))
rig.animation_data.action=bpy.data.actions['Run']; sc.frame_set(1); bpy.ops.wm.save_as_mainfile(filepath=out)
for o in bpy.context.selected_objects: o.select_set(False)
rig.select_set(True); body.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=fbx,use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
