# 토끼 달리기의 절뚝임 없애기: 원래 동작은 네 걸음 중 마지막 한 걸음이 낮았다. 고른 두 걸음(FIRST부터 N칸)만 남기고, 왼쪽과 오른쪽을 거울처럼 똑같이 맞춘다
# blender -b 토끼_뼈대.blend -P h5_even_run.py -- 결과.blend 결과.fbx      (네 걸음짜리 Run이 들어 있는 파일에 한 번만 쓴다. h4_hop 다음)
import bpy, sys, numpy as np
from mathutils import Matrix, Quaternion, Vector
out,fbx=sys.argv[sys.argv.index('--')+1:]
FIRST,N,M=5,20,4        # 잘라 낼 첫 칸, 한 바퀴(두 걸음)의 칸 수, 끝을 처음과 잇는 칸 수
rig=bpy.data.objects['Rig_Hare']; body=bpy.data.objects['Char_Hare']; pb=rig.pose.bones; sc=bpy.context.scene; sc.render.fps=30; up=bpy.context.view_layer.update
old=bpy.data.actions['Run']; assert old.frame_range[1]>30,'이미 고친 달리기'
order=[b.name for b in rig.data.bones if b.name!='Root']; rest={b.name:b.matrix_local.to_quaternion() for b in rig.data.bones}
other=lambda n: n.replace('Left','#').replace('Right','Left').replace('#','Right')
rig.animation_data.action=old
def read(f):
    '''뼈마다 서 있는 자세에서 얼마나 돌았나(몸 전체 기준)와 엉덩이의 자리'''
    sc.frame_set(f); return {n:pb[n].matrix.to_quaternion()@rest[n].inverted() for n in order},pb['Hips'].head.copy()
def mix(a,b,w): return {n:a[0][n].slerp(b[0][n],w) for n in order},a[1].lerp(b[1],w)
def mirror(p): return {n:Quaternion((p[0][other(n)].w,p[0][other(n)].x,-p[0][other(n)].y,-p[0][other(n)].z)) for n in order},Vector((-p[1].x,p[1].y,p[1].z))
src=[read(FIRST+i) for i in range(N)]
for j in range(M): src[N-M+j]=mix(src[N-M+j],read(FIRST-M+j),(j+1)/(M+1))
even=[mix(src[i],mirror(src[(i+N//2)%N]),.5) for i in range(N)]
bpy.data.actions.remove(old); new=bpy.data.actions.new('Run'); new.use_fake_user=True; rig.animation_data.action=new
def put(p,dz):
    for b in pb: b.rotation_mode='QUATERNION'; b.matrix_basis.identity()
    up()
    for n in order:
        at=p[1]+Vector((0,0,dz)) if n=='Hips' else pb[n].matrix.to_translation()
        pb[n].matrix=Matrix.Translation(at)@(p[0][n]@rest[n]).to_matrix().to_4x4(); up()
def low():
    e=body.evaluated_get(bpy.context.evaluated_depsgraph_get()); a=np.empty(len(e.data.vertices)*3,'f'); e.data.vertices.foreach_get('co',a); return float(a[2::3].min())
floor=[]
for p in even: put(p,0); floor.append(low())
last={}
for i in range(N+1):
    put(even[i%N],-min(floor))
    for b in pb:
        q=b.rotation_quaternion.copy()
        if b.name in last and q.dot(last[b.name])<0: b.rotation_quaternion=q=-q     # 같은 회전의 부호가 뒤집혀 한 칸 튀지 않게
        last[b.name]=q; b.keyframe_insert('rotation_quaternion',frame=i+1); b.keyframe_insert('location',frame=i+1)
sc.frame_start,sc.frame_end=1,N+1; sc.frame_set(1); print('run',N,'floor',np.round(floor,3))
bpy.ops.wm.save_as_mainfile(filepath=out)
for o in bpy.context.selected_objects: o.select_set(False)
rig.select_set(True); body.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=fbx,use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
