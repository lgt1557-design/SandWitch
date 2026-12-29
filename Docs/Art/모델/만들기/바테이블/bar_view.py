# 바 시안을 180도 돌린 가게 카메라로 찍는다. 가게 그림은 이미 펜 선으로 바뀐 것을 그대로 읽는다
# blender -b --factory-startup -P bar_view.py -- 결과.png A|B|C game|front|back
import sys,os; HERE_=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE_); sys.dont_write_bytecode=True
OUT_,KIND_,CAM=sys.argv[sys.argv.index('--')+1:]; OUT_=os.path.abspath(OUT_); __file__=os.path.join(HERE_,'..','가게펜선','shop_ink.py'); sys.argv=['x','--',OUT_,'A','1920','wide']
exec(compile(open(__file__,encoding='utf-8').read().split('KIND={')[0],'가게','exec'))
import bar
LINE=.0115 if CAM=='game' else .006
def bring_in(p): b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=R+'/'+p); return [o for o in bpy.data.objects if o not in b]
def tex(p): return bpy.data.images.load(R+'/'+p,check_existing=True)
HOME=U(-14,0,-18.3)
for o in bring_in('Env/Shop/Env_Shop.fbx'):
    n=o.name
    if n in('Wall_Front','Signs','Wall_Mid','Wall_Back','Lamps','Pickup'): bpy.data.objects.remove(o); continue
    o.data.materials[0]=toonmat(n,tex(f'Env/Shop/T_Shop_{n}_Color.png'),0); o.location+=HOME
    if not n.startswith('Floor'): outline(o,LINE)
for n,L in {'ChopBlock':[(6.6,5.5,0)],'BreadShelf':[(-7.37,3.3,90)],'Pantry':[(-3.4,4.68,0)],'GuestTable':[(x,z,0) for z in(-1.6,-5) for x in(2.8,-.2,-3.2)]}.items():
    o=next(x for x in bring_in(f'Env/Shop/Prop_{n}.fbx') if x.type=='MESH'); o.data.materials[0]=toonmat(n,tex(f'Env/Shop/T_Shop_{n}_Color.png'),0); outline(o,LINE); M=o.matrix_world.copy()
    for i,(x,z,t) in enumerate(L): p=o if i==0 else o.copy(); (i and sc.collection.objects.link(p)); p.matrix_world=Matrix.Translation(HOME+U(x,0,z))@Matrix.Rotation(math.radians(-t),4,'Z')@M
o,im=bar.make(KIND_); o.data.materials.append(toonmat('bar',im,0)); outline(o,LINE); o.location=U(-13.7,0,-16.31)
if KIND_=='Final':          # 가운데의 조리대와 재료
    for x in bring_in('Props/Counter_Vegetable/Prop_Counter_Vegetable.fbx'):
        if x.type!='MESH': continue
        food=x.name.startswith('Food'); x.data.materials[0]=toonmat(x.name,tex('Props/Counter_Vegetable/Prop_Counter_Vegetable_BaseColor.png' if food else 'Env/Shop/T_Shop_Counter_Color.png'),0); outline(x,LINE*(.6 if food else 1)); x.location+=U(-13.7,0,-16.31)
s=sandwich(); s.scale=(1.6,)*3; s.location=U(-12.6,1.22,-16.7) if KIND_=='Final' else U(-12.6,1.22,-16.3)
w=.0115 if CAM=='game' else .0065
for i,(who,x,z) in enumerate((('Mole',-17.2,-19.9),('Squirrel',-14.2,-19.9),('Farmer',-11.2,-19.9),('OldMan',-17.2,-23.3),('Lady',-11.2,-23.3))):
    r,m=guest(who,act='SitEat' if i%2 else 'SitIdle',face='Eat' if i%2 else 'Happy',frame=12,w=w); r.location=U(x,.05,z+.62); r.rotation_euler=(0,0,math.radians(180))
r,m=guest('Lady',act='Idle',frame=1,color=2,w=w); r.location=U(-15.6,0,-17.6); r.rotation_euler=(0,0,math.radians(0))   # 바 앞에 선 손님
# 주인공은 바 뒤에서 이쪽을 본다
H=bring_in('Characters/Hero/Char_Hero_Day.fbx'); rig=next(x for x in H if x.type=='ARMATURE')
rig.animation_data_clear()      # 파일에 든 동작이 자리를 되돌리지 않게. 자세는 남는다
for x in H:
    if x.type!='MESH': continue
    for i,mm in enumerate(x.data.materials):
        k=mm.name if mm else x.name; t='Head' if 'Head' in k or 'Hair' in k else 'Body' if 'Body' in k else 'DayCloth'; x.data.materials[i]=emit(k+'t',(1.13,1.09,1.03),R+f'/Characters/Hero/T_Hero_{t}_Color.png')
    outline(x,w)
root=rig.parent or rig; root.matrix_world=Matrix.Translation(U(-13.7,0,-15.1))@Matrix.Rotation(math.radians(180),4,'Z')@root.matrix_world; bpy.context.view_layer.update(); print('RESULT 주인공',[tuple(round(v,2) for v in rig.matrix_world@rig.pose.bones[i].head) for i in(0,5)])
e=emit('밖',(.107,.055,.025),shade=None); e.use_backface_culling=False; g=shape('밖',[(-60,-60,-.4),(90,-60,-.4),(90,90,-.4),(-60,90,-.4)],[(0,1,2,3)],(0,0,0)); g.modifiers.clear(); g.data.materials[0]=e
bpy.data.materials['ink'].use_backface_culling_shadow=True      # 외곽선 껍질이 물건에 그림자를 드리우지 않게
def cam(p,pitch,yaw): c.location=U(*p); t,y=math.radians(pitch),math.radians(yaw); c.rotation_euler=U(math.sin(y)*math.cos(t),-math.sin(t),math.cos(y)*math.cos(t)).to_track_quat('-Z','Y').to_euler()
if CAM=='game': cam((-14,15,-29.5),55,0)
if CAM=='front': cam((-10.4,3.6,-23.2),24,-24)
if CAM=='back': cam((-17.5,3.9,-11.2),32,145)
shot(OUT_); print('RESULT',KIND_,CAM)
