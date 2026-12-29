# 모루와 꽃수레 후보를 확정한 마을에 놓고 게임의 마을 카메라로 찍는다. blender -b --factory-startup -P trade_view.py -- 결과폴더 A|B|C 이웃모델폴더(Bruno·Lily·Farmer.blend와 질감)
import sys,os; HERE_=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE_); NB_=os.path.abspath(sys.argv[-1]); __file__=os.path.join(HERE_,'goods_view.py'); T0=open(__file__,encoding='utf-8').read(); exec(compile(T0[:T0.index('w,f=gd.make(K)')],'마을 차리기','exec'))
import trade as td
place('Prop_StallGoods',5.6,4.2); place('Prop_TipJar',3.75,4.15); bpy.context.view_layer.update()
for o in sc.objects:
    if 'TipJar' in o.name: o.matrix_world=Matrix.Translation((0,0,.91))@o.matrix_world
b=vg.V(); td.ANVIL[K](b,random.Random(4)); put(b,'모루'+K,-11,-3,1024,gd.FOOD,line=.009)
b,w=vg.V(),vg.V(); td.CART[K](b,w,random.Random(4)); put(b,'꽃수레'+K,9,-3.8,2048,gd.FOOD,line=.009)
if w.v: put(w,'꽃수레천막'+K,9,-3.8,512,vg.CLOTH,line=.009)
guest.__globals__['src']=NB_
for who,x,z,t in (('Bruno',-9.6,-3,-25),('Lily',7,-3,20)):
    r,m=guest(who,act=None,face='Happy',w=.0115)
    with bpy.data.libraries.load(f'{NB_}/{who}.blend') as (a,q): q.objects=[n for n in a.objects if n.startswith('Prop_')]
    for p in q.objects: sc.collection.objects.link(p); p.parent=r; p.modifiers[0].object=r; p.data.materials[0]=m.data.materials[0]; outline(p,.0115)
    with bpy.data.libraries.load(f'{NB_}/Farmer.blend') as (a,q): q.actions=['Idle']
    d=r.animation_data_create(); d.action=q.actions[0]; d.action_slot=q.actions[0].slots[0]; sc.frame_set(1); P_={p.name:p.matrix_basis.copy() for p in r.pose.bones}; r.animation_data_clear()
    for p in r.pose.bones: p.matrix_basis=P_[p.name]
    r.location=U(x,.02,z); r.rotation_euler=(0,0,math.radians(t+180)); r.scale=r.scale*1.5
ph=math.radians(55); cam((0,27*math.sin(ph),1.3-27*math.cos(ph)),55,0); shot(f'{A_[0]}/일터_마을_{K}.png')
cam((-10.7,4.4,-7.7),42,0,34); shot(f'{A_[0]}/모루_가까이_{K}.png')
cam((8.3,5.0,-8.9),42,0,34); shot(f'{A_[0]}/꽃수레_가까이_{K}.png'); print('RESULT 끝',K)
