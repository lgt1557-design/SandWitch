# 판(화면의 4분의 1)에 얹힐 그림을 투명 배경으로 찍고 통의 자리를 json으로 적는다. blender -b --factory-startup -P counter12_view.py -- 결과폴더 지금|A|B|C
import sys,os,re,json,random; HERE_=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE_); sys.dont_write_bytecode=True
OUT_,K=sys.argv[sys.argv.index('--')+1:]; OUT_=os.path.abspath(OUT_); __file__=os.path.join(HERE_,'..','가게펜선','shop_ink.py'); sys.argv=['x','--',OUT_,'A','1920','wide']
exec(compile(open(__file__,encoding='utf-8').read().split('KIND={')[0],'가게','exec'))
from bpy_extras.object_utils import world_to_camera_view as w2c
t,y=math.radians(65),math.radians(20); sun.rotation_euler=U(math.sin(y)*math.cos(t),-math.sin(t),math.cos(y)*math.cos(t)).to_track_quat('-Z','Y').to_euler(); sun.data.use_shadow=False
sc.render.resolution_x,sc.render.resolution_y=960,2160; sc.render.film_transparent=True; sc.render.image_settings.color_mode='RGBA'
INK=R+'/Props/Counter_Ink/'; LINE=.0045; tex=lambda p: bpy.data.images.load(R+'/'+p,check_existing=True)
def tinted(name,img,col):
    i=bpy.data.images.new(name,*img.size); a=np.empty(len(img.pixels),np.float32); img.pixels.foreach_get(a); a=a.reshape(-1,4); a[:,:3]*=np.array(col)**(1/2.2); i.pixels.foreach_set(a.ravel()); i.update(); return i
def flatimg(n,col): i=bpy.data.images.new(n,4,4); i.pixels=[*col,1]*16; return i
def scaled(m,s): # 그림이 되풀이되는 크기
    t=m.node_tree; i=next(n for n in t.nodes if n.type=='TEX_IMAGE'); u=t.nodes.new('ShaderNodeUVMap'); v=t.nodes.new('ShaderNodeMapping'); v.inputs['Scale'].default_value=(*s,1); t.links.new(u.outputs[0],v.inputs[0]); t.links.new(v.outputs[0],i.inputs[0]); return m
def real(name,img,lit,shade,edge):      # 게임 재질의 밝은 면, 그늘, 경계 값을 그대로
    m=toonmat(name,img,0,edge); q=next(n for n in m.node_tree.nodes if n.type=='VALTORGB').color_ramp.elements; q[0].color=(*shade,1); q[1].color=(*lit,1); return m
inkmat=lambda n,i: real(n,i,(1.62,1.36,1.2),(.74,.52,.5),.7)
M={'Tray':scaled(inkmat('Tray',tex('Props/Counter_Ink/T_CounterInk_Tray.png')),(1.1111,4)),'Lid':scaled(inkmat('Lid',tex('Props/Counter_Ink/T_CounterInk_Lid.png')),(1.1111,4))}
def unity_mesh(name):      # 유니티가 저장한 모형 파일을 읽는다
    t=open(INK+name+'.asset',encoding='utf-8').read(); n=int(re.search(r'm_VertexCount: (\d+)',t)[1]); v=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',t)[1]),'<f4').reshape(n,-1); f=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',t)[1]),'<u2').reshape(-1,3)
    me=bpy.data.meshes.new(name); me.from_pydata([(-p[0],-p[2],p[1]) for p in v],[],[tuple(int(i) for i in q) for q in f]); uv=me.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv',v[[l.vertex_index for l in me.loops],10:12].ravel())
    a=0
    for s,c in enumerate(re.findall(r'indexCount: (\d+)',t)):
        for i in range(a,a+int(c)//3): me.polygons[i].material_index=s
        a+=int(c)//3
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bm.to_mesh(me); return me
import bmesh
def bring_in(p): b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=R+"/"+p); return [o for o in bpy.data.objects if o not in b]
def add(me,mats,mat,line=LINE): o=bpy.data.objects.new(me.name,me); sc.collection.objects.link(o); o.matrix_world=mat; me.materials.clear() if o.data.users<2 or not me.materials else None; [me.materials.append(m) for m in mats] if not len(me.materials) else None; line and outline(o,line); return o
BIN=[unity_mesh(f'Counter_Ink_Bin{i}') for i in range(3)]; LID=[unity_mesh(f'Counter_Ink_Lid{i}') for i in range(3)]
FO={o.name:o for o in bring_in('Food/Food_Basic/Food_Basic.fbx') if o.type=='MESH'}; FM=real('음식',tex('Food/Food_Basic/Food_Basic.png'),(1,1,1),(1,1,1),.45)
FO2={o.name.replace('Food_food','Bin'):o for o in bring_in('Props/BinFoods/Prop_BinFoods.fbx') if o.type=='MESH'}; FM2=real('소스',tex('Props/BinFoods/Prop_BinFoods_BaseColor.png'),(1.62,1.56,1.48),(.8,.68,.7),.45)      # BBQ
for o in [*FO.values(),*FO2.values()]: o.hide_render=True
def food(n,mat,line=.0025): s=FO.get(n) or FO2[n]; o=s.copy(); o.hide_render=False; o.data=o.data.copy(); o.data.materials.clear(); o.data.materials.append(FM if n in FO else FM2); sc.collection.objects.link(o); o.matrix_world=mat@s.matrix_world.to_3x3().to_4x4(); outline(o,line)
VEG=dict(zip('QWEASDZXCRFV',('Lettuce','Tomato','Onion','Pickle','Cucumber','GreenPepper','Mayo','BBQ','SweetChilli','Jalapeno','Olive','HoneyMustard')))
import counter12 as ct
if K=='지금':      # 게임의 조리대, 게임의 카메라 (Lunch 씬에서 읽은 값)
    Q=Quaternion((.99254614,.12186935,0,0)); G=lambda v: U(*(Q@Vector(v))); ROOT=Matrix([[*(G((-x,z,-y))),0] for x,y,z in ((1,0,0),(0,1,0),(0,0,1))]+[[0,0,0,1]]).transposed()
    T=lambda n,s,c: scaled(inkmat(n,tinted(n+'색',tex(f'Props/Counter_Ink/T_CounterInk_{n}.png'),c)),s)
    add(unity_mesh('Counter_Ink_Body'),[T('Frame',(.714,2.597),(1,1,1)),T('Board',(.3226,1.0526),(.481,.374,.374)),inkmat('Inside',flatimg('안',(.21,.13,.09)))],ROOT)
    SL={k:(x0+.2225*i,y,z,45) for ks,x0,y,z in (('QWERTYU',-1.224,-.082,.965),('ASDFGHJ',-1.168,-.246,.801),('ZXCVBNM',-1.057,-.41,.637)) for i,k in enumerate(ks)}; TOP=(-.81,.048,1.125)
    c.data.angle=math.radians(37.6); c.location=U(.77,2.7315,3.809); q=Quaternion((0,0,.9864293,-.16418684)); c.rotation_euler=(U(*(q@Vector((0,0,1))))).to_track_quat('-Z','Y').to_euler()
else:
    ROOT=Matrix(); b=ct.V(); SL,TOP,W=ct.KINDS[K](b,random.Random(3)); o,im=ct.bake(b,'조리대'+K,4096,{**ct.WOOD,'crack':.1,'thick':.0075}); o.data.materials.append(toonmat('틀'+K,im,0)); outline(o,LINE)
    c.data.angle=math.radians(37.6); a=math.radians(33); F=Vector((0,math.cos(a),-math.sin(a))); c.rotation_euler=F.to_track_quat('-Z','Y').to_euler(); mid=Vector((0,-.35,.72)); dist=W/(2*math.tan(math.radians(18.8))*4/9*.97); up=Vector((0,math.sin(a),math.cos(a))); c.location=mid-F*dist+up*(dist*math.tan(math.radians(18.8))*(.60 if K=='B' else .68))
BI=Matrix(); n=0; J={}
for k,(x,y,z,tilt) in SL.items():
    m=ROOT@Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(tilt),4,'X'); add(BIN[n%3],[M['Tray']],m)
    if k in VEG: food('Bin_'+VEG[k],m)
    else:
        add(LID[n%3],[M['Lid']],m)
    n+=1; J[k]=m
m=ROOT@Matrix.Translation(TOP); h=0      # 만드는 중인 샌드위치: 빵, 재료 한 겹씩
food('BreadBottom_White',m); 
for i,(f,x) in enumerate((('One_Lettuce',-.17),('One_Lettuce',0),('One_Lettuce',.17),('One_Tomato',-.15),('One_Tomato',.02),('One_Tomato',.18),('One_Cucumber',-.1),('One_Cucumber',.09))): food(f,m@Matrix.Translation((x,-.01,.055+(i//3)*.022)))
bpy.context.view_layer.update(); right=c.matrix_world.to_3x3()@Vector((1,0,0)); pos={}
for k in 'QWERASDFZXCV': p=J[k].translation; u=w2c(sc,c,p); v=w2c(sc,c,p+right*.21); pos[k]=[round(u.x,4),round(1-u.y,4),round(v.x-u.x,4)]
json.dump({'keys':pos,'names':VEG},open(f'{OUT_}/조리대_{K}.json','w',encoding='utf-8'),ensure_ascii=False); shot(f'{OUT_}/조리대_{K}.png'); print('RESULT 끝',K,'통 폭',round(pos['S'][2]*480,1),'px')
