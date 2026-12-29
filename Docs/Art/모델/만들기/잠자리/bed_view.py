# 잠자리 후보를 지금 가게(가게펜선 + 바)에 놓고 찍는다: blender -b --factory-startup -P bed_view.py -- 결과폴더 A|B|C
import sys,os; ND=os.path.dirname(os.path.abspath(__file__)); OD,K=sys.argv[sys.argv.index('--')+1:][:2]; OD=os.path.abspath(OD); BV=os.path.join(ND,'..','바테이블','bar_view.py')
t=open(BV,encoding='utf-8').read(); t=t.split('# 주인공은')[0]+t[t.index("e=emit('밖'"):t.index("if CAM=='game': cam")]; sys.argv=['x','--',OD+'/x.png','Final','game']; __file__=BV; exec(compile(t,'가게와 바','exec')); sys.path.insert(0,ND)
import bed, village as vg, random; X,Z=-6.8,-15.35      # 잠자리의 자리
b=vg.V(); bed.BED[K](b,random.Random(5)); o,im=vg.bake(b,'잠자리'+K,1024,vg.WOOD); o.data.materials.append(toonmat('잠자리'+K,im,0)); outline(o,LINE); o.location=U(X,0,Z)
P=[v.co for v in o.data.vertices]; print('RESULT 크기',*(f'{min(p[i] for p in P):.2f}~{max(p[i] for p in P):.2f}' for i in range(3)))
r,m=guest('Witch',act='Idle',frame=1,w=.0085); r.scale=(1.5,)*3; r.location=U(-8.55,0,-16.0); r.rotation_euler=(0,0,math.radians(195))
for q in bpy.data.objects:
    if q.name.startswith('Rig_Guest') and q!=r: q.scale=(1.5,)*3
sun.data.use_shadow=False
cam((-14,15,-29.5),55,0); shot(f'{OD}/가게_{K}.png')
c.data.angle=math.radians(17); d=Vector((0,-math.cos(math.radians(38)),-math.sin(math.radians(38)))); cam((-7.45,.75+9*math.sin(math.radians(38)),-15.4-9*math.cos(math.radians(38))),38,0); sc.render.resolution_x,sc.render.resolution_y=1100,900; c.data.angle=math.radians(22); shot(f'{OD}/가까이_{K}.png')
