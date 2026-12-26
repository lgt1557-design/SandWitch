# 게임용 내보내기: 자는 동작(sleep_fbx.py) + 여섯 동작을 한 FBX로. 실행: blender -b q/done.blend -P q/act_fbx.py -- 나갈파일.fbx
# 팔을 들면 허리 옆으로 다리가 비친다. 다리는 늘 조리대에 가려지므로 치마 색을 입힌다
import bpy
_o=bpy.data.objects['Char_Witch']; _m=_o.data; _n=list(_o['parts']); _p=[0]*len(_m.polygons); _c=[0]*len(_m.polygons); _m.attributes['part'].data.foreach_get('value',_p); _m.attributes['col'].data.foreach_get('value',_c); _u=_m.uv_layers['UV'].data
_k=next(i for i in range(len(_p)) if _n[_p[i]]=='Skirt' and list(_o['cols'])[_c[i]]=='black'); _b=[_u[l].uv.copy() for l in _m.polygons[_k].loop_indices]; _q=sum(_b[1:],_b[0].copy())/len(_b); _t=0
for f in _m.polygons:
    if _n[_p[f.index]]=='Legs':
        _t+=1
        for l in f.loop_indices: _u[l].uv=_q
print('LOG legs',_t,_q[:])
whole=open('q/sleep_fbx.py',encoding='utf8').read(); cut=whole.index("apply((0,)*5); print('LOG clips'")
exec(whole[:cut]); arm.animation_data_clear(); apply((0,)*5); bpy.context.view_layer.update()   # 앞서 구운 동작의 자세가 남지 않게
from act import *; import acts
# 샌드위치 뼈: 게임에서 샌드위치 모형이 이 뼈를 따라간다 (WitchMeal.cs)
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT'); _b=arm.data.edit_bones.new('Food'); _b.head=(0,0,0); _b.tail=(0,.01,0); _b.parent=arm.data.edit_bones['Root']; _b.use_connect=False; bpy.ops.object.mode_set(mode='OBJECT'); pb=arm.pose.bones; pb['Food'].rotation_mode='QUATERNION'; bpy.context.view_layer.update()
import meal; REST=pb['Food'].bone.matrix_local; ROOT=pb['Root'].bone.matrix_local
class Skip(Act):                          # 방울과 물방울 뼈는 숨긴 채로 둔다
    pass
hide={b.name:b.matrix_basis.copy() for b in pb if b.name=='Bubble' or b.name.startswith('Drop')}
act=Act(arm)
def bake(name,L_,fn,food=None):
    arm.animation_data_clear(); arm.animation_data_create(); arm.animation_data.action=bpy.data.actions.new(name); arm.animation_data.action.use_fake_user=True; last={}
    N=round(L_*FPS)
    for k in range(N+1):
        act.set(**fn(k/FPS))
        for n,m in hide.items(): pb[n].matrix_basis=m
        if food: pb['Food'].matrix_basis=(act.G['Root']@ROOT.inverted()@REST).inverted()@I@food(k/FPS)
        for b in pb:
            q=b.rotation_quaternion
            if b.name in last and last[b.name].dot(q)<0: b.rotation_quaternion=-q
            last[b.name]=b.rotation_quaternion.copy()
            for c in ('location','rotation_quaternion','scale'): b.keyframe_insert(c,frame=k+1)
    print('LOG bake',name,N)
for n,(L_,f) in acts.GAME.items(): bake(n,L_,f)
for n,(L_,f,g) in meal.MEAL.items(): bake(n,L_,f,g)
apply((0,)*5)
exec(whole[whole.index("sc.frame_start=1"):])
