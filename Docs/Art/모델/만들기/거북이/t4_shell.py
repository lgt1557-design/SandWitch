# 거북이가 각성제로 빨라질 때: 등딱지에 쏙 들어가 엎드리고(ShellIn), 팽이처럼 돌고(ShellSpin, 반복), 다시 튀어나와 선다(ShellOut)
# blender -b 거북이_뼈대.blend -P t4_shell.py -- 결과.blend 결과.fbx      (Walk가 들어 있는 파일에 세 동작을 더한다)
import bpy, sys, os, math, numpy as np
from mathutils import Matrix, Vector, Quaternion
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from common import SHELL
out,fbx=sys.argv[sys.argv.index('--')+1:][:2]
IN,SPIN,OUT=9,14,10          # 1/30초 단위. SPIN은 한 바퀴 도는 시간. 판 무늬가 60도마다 비슷해서 한 칸에 30도를 넘으면 거꾸로 도는 것처럼 보인다
TILT=13                      # 돌 때 기우뚱한 각도. 기운 쪽이 함께 돌아 회전이 눈에 보인다
HOP=.20                      # 들어가고 나올 때 뛰는 높이
rig=bpy.data.objects['Rig_Turtle']; body=bpy.data.objects['Char_Turtle']; pb=rig.pose.bones; sc=bpy.context.scene; sc.render.fps=30
for n in('ShellIn','ShellSpin','ShellOut'):
    if n in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[n])
walk=bpy.data.actions['Walk']; rig.animation_data.action=walk; sc.frame_set(1); start={b.name:(b.location.copy(),b.rotation_quaternion.copy()) for b in pb}
LIMBS={'LeftShoulder':(.06,.06,.50),'RightShoulder':(-.06,.06,.50),'LeftUpLeg':(.06,.06,.32),'RightUpLeg':(-.06,.06,.32),'Neck':(0,.07,.50)}   # 등딱지 속으로 숨는 자리
mid=Vector((0,SHELL['y'],SHELL['z'])); PIVOT=Vector((0,.05,.40)); FLAT=(1.12,.36,.86)      # 몸통은 앞뒤로 납작한 배판이 된다
ease=lambda t:(lambda t:t*t*(3-2*t))(min(1,max(0,t)))
mix=lambda a,b,w:a+(b-a)*w
def pose(tuck,lie,turn,air,tilt=0):
    '''tuck: 팔다리와 머리가 들어간 정도, lie: 엎드린 정도(0~1), turn: 돈 각도, air: 땅에서 뜬 높이'''
    w=ease(tuck*1.3); up=bpy.context.view_layer.update
    for b in pb: l,q=start[b.name]; b.rotation_mode='QUATERNION'; b.location=l*(1-w); b.rotation_quaternion=q.slerp(Quaternion(),w); b.scale=(1,1,1)
    up(); h=pb['Hips']; F=Matrix.Diagonal([mix(1,f,w) for f in FLAT]+[1]); h.matrix=Matrix.Translation(PIVOT)@F@Matrix.Translation(-PIVOT)@h.matrix; up()
    k=max(.02,1-tuck)
    for n,p in LIMBS.items():
        b=pb[n]; m=b.matrix.copy(); b.matrix=Matrix.LocRotScale(m.to_translation().lerp(Vector(p),w),m.to_quaternion(),(k,k,k))
    up(); r=pb['Root']; base=r.matrix_basis.copy(); L=r.bone.matrix_local; body_m=L@base@L.inverted()
    M=Matrix.Rotation(turn,4,'Z')@Matrix.Rotation(math.radians(tilt),4,'Y')@Matrix.Rotation(math.radians(90)*lie,4,'X')@Matrix.Translation(-mid*lie)
    r.matrix_basis=L.inverted()@M@body_m@L; up()
    e=body.evaluated_get(bpy.context.evaluated_depsgraph_get()); a=np.empty(len(e.data.vertices)*3,'f'); e.data.vertices.foreach_get('co',a)
    r.matrix_basis=L.inverted()@Matrix.Translation((0,0,air-a[2::3].min()))@M@body_m@L; up()
def act(name,n,f):
    a=bpy.data.actions.new(name); a.use_fake_user=True; rig.animation_data.action=a
    for i in range(n+1):
        pose(*f(i/n))
        for b in pb:
            for c in('location','rotation_quaternion','scale'): b.keyframe_insert(c,frame=i+1)
    print('act',name,n)
hop=lambda t: HOP*4*t*(1-t)
act('ShellIn',IN,lambda t:(ease(t/.6),ease((t-.15)/.75),0,hop(t),TILT*ease((t-.6)/.4)))
act('ShellSpin',SPIN,lambda t:(1,1,2*math.pi*t,.006,TILT))
def pop(t):      # 나올 때 살짝 크게 튀어나왔다가 제 크기로
    k=ease((t-.25)/.45); return 1-k*(1+.16*math.sin(math.pi*min(1,max(0,(t-.55)/.45))))
act('ShellOut',OUT,lambda t:(pop(t),1-ease(t/.7),0,hop(t),TILT*(1-ease(t/.4))))
rig.animation_data.action=walk; sc.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=out)
for o in bpy.context.selected_objects: o.select_set(False)
rig.select_set(True); body.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=fbx,use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
