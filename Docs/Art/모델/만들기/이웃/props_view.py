# 일터 소품 후보를 이웃 옆에 세워 찍는다: blender -b --factory-startup -P props_view.py -- 결과폴더 모루|꽃수레|장사짐
import sys,os; NB=os.path.dirname(os.path.abspath(__file__)); OD,PN=sys.argv[sys.argv.index('--')+1:][:2]; OD=os.path.abspath(OD); VP=os.path.join(NB,'..','마을','village_view.py')
sys.argv=['x','--',OD,'B','A','광장']; __file__=VP; exec(compile(open(VP,encoding='utf-8').read().split('SIDE=')[0],'마을','exec')); sys.path.insert(0,NB)
import props, view
def flat(name,q,h,col): o=shape(name,[tuple(U(x,h,z)) for x,z in q],[tuple(range(len(q)))],(0,0,0)); o.modifiers.clear(); o.data.materials.clear(); i=bpy.data.images.new(name,4,4); i.pixels=[*vg.ink.hexa(col),1]*16; o.data.materials.append(toonmat(name,i,0)); o.data.materials[0].use_backface_culling=False
flat('풀밭',[(-20,-20),(20,-20),(20,20),(-20,20)],-.02,'B9AF9A')
def neighbour(n,x,z,turn=0,face='Normal'):
    view.src=os.path.abspath(os.path.join(NB,'..','..','이웃')); r,m=guest(n,face=face,w=.0085)
    with bpy.data.libraries.load(f'{view.src}/{n}.blend') as (a,b): b.objects=[k for k in a.objects if k.startswith('Prop_')]
    for q in b.objects: sc.collection.objects.link(q); q.parent=r; q.modifiers[0].object=r; q.data.materials[0]=m.data.materials[0]; outline(q,.0085)
    with bpy.data.libraries.load(f'{view.src}/../손님/Farmer.blend') as (a,b): b.actions=['Idle']
    d=r.animation_data_create(); d.action=b.actions[0]; d.action_slot=b.actions[0].slots[0]; sc.frame_set(1); B={p.name:p.matrix_basis.copy() for p in r.pose.bones}; r.animation_data_clear()
    for p in r.pose.bones: p.matrix_basis=B[p.name]
    r.scale=(1.5,)*3; r.location=U(x,0,z); r.rotation_euler=(0,0,math.radians(turn+180))
who,gap={'모루':('Bruno',1.35),'꽃수레':('Lily',1.75),'장사짐':('Marta',1.35)}[PN]
for i,f in enumerate(props.PROP[PN]):
    x=(i-.5)*4.9; b=vg.V(); f(b,random.Random(3)); put(b,f'{PN}_{"AB"[i]}',x+.55,0,1024); neighbour(who,x+.55-gap-(.45 if i else 0),.1,-12)
RX=sc.render; RX.resolution_x,RX.resolution_y=1800,760
def aim(pitch,dist,fov,h): t=math.radians(pitch); d=Vector((0,-math.cos(t),-math.sin(t))); c.location=U(0,h,0)-d*dist; c.rotation_euler=d.to_track_quat('-Z','Y').to_euler(); c.data.angle=math.radians(fov)
RX.resolution_y=620; aim(26,15.6,15*620/760,.85); shot(f'{OD}/일터_{PN}.png')
aim(58,27,35,.5); RX.resolution_x,RX.resolution_y=1920,1080; RX.use_border=RX.use_crop_to_border=True; RX.border_min_x,RX.border_max_x,RX.border_min_y,RX.border_max_y=.26,.74,.40,.60; shot(f'{OD}/일터_{PN}_게임.png')      # 마을 카메라의 진짜 크기
