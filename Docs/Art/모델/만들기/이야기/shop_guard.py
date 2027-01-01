# 가게 컷신용 경비대(2027-01-01 사용자: 별장의 것은 그대로 두고 가게 컷신용은 따로). 고른 B 가슴 갑옷의 차림을 손님의 몸(2등신)에 입힌다
# 손님/model.py의 몸과 뼈대, 이웃/model.py의 도구를 그대로 쓴다. 저장소 맨 위에서:
# blender -b --factory-startup -P shop_guard.py -- Captain|Soldier1|Soldier2 결과.blend 표정시트.png 질감폴더      표정시트는 shop_faces.html을 2048x1536으로 찍은 그림
import os
ME_=os.path.dirname(os.path.abspath(__file__)).replace('\\','/'); __file__=ME_+'/../이웃/model.py'; T_=open(__file__,encoding='utf-8').read()
T_=T_[:T_.index("neck(S0)\nif kind=='Bruno'")].replace("[kind]; PROPS","['Bruno']; PROPS").replace("[f'{kind}_{ver}']","['Bruno_A']"); exec(compile(T_,'이웃_앞','exec'))
chief=who=='Captain'; SK,HR,BLUE,CLOTH,LE,IRON,GOLD,SASH=range(8)     # 7은 대장이 빨강, 병사가 남색
PAL[who]=[dict(Captain=('E6AE86','5A3A28','3E63A0','EFE6D2','3A2A22','AEB6BE','E0AE3E','B33A3E'),Soldier1=('E9B48E','4A3326','3E63A0','EFE6D2','3A2A22','AEB6BE','E0AE3E','2C3F66'),Soldier2=('F0C7A6','C08A4A','3E63A0','EFE6D2','3A2A22','AEB6BE','E0AE3E','2C3F66'))[who]]
neck(SK); fat=.022 if chief else .008
for v in src.data.vertices:     # 가슴이 넓은 몸
    k=min(1,abs(v.co.x)/.10); v.co.x+=math.copysign(fat*k,v.co.x) if abs(v.co.x)>1e-4 else 0; v.co.y=-.05+(v.co.y+.05)*(1+(.13 if chief else .05)*max(0,1-abs(v.co.z-.30)/.18)*(abs(v.co.x)<.17))
arm=.212+fat*.6; skin=from_body(SK,0,x0=arm-.012); drop(skin,lambda a,z:z<.10); from_body(LE,.015,z1=.105,soft=6)
low=from_body(CLOTH if chief else SASH,.009,z0=.085,z1=.250,soft=3); top=from_body(BLUE,.015,z0=.165,z1=.468,x1=arm,soft=2,flare=.10)
for x in(.150,.172,.194): from_body(GOLD,.0195,z0=.374,x0=x+fat*.6-.004,x1=x+fat*.6+.004,soft=1)     # 소매의 줄무늬
from_body(CLOTH,.022,z0=.366,x0=arm-.016,x1=arm+.008,soft=1)                                          # 소맷부리
plate=from_body(IRON,.027,z0=.262,z1=.452,x1=.128+fat*.5,soft=4); T=tree([top,low,plate])
for n_ in('LeftUpLeg','RightUpLeg'):     # 걸을 때 갑옷이 다리를 따라 허리띠 아래로 나오지 않게
    g_=plate.vertex_groups[n_].index
    for v in plate.data.vertices:
        for q in v.groups:
            if q.group==g_: plate.vertex_groups['Hips'].add([v.index],q.weight,'ADD')
    plate.vertex_groups[n_].remove(range(len(plate.data.vertices)))
firm(patch(T,rect(-179,179,.236,.264,41,3),LE,.009)); T2=tree([top,plate]); block(Vector((0,T[0].ray_cast(Vector((0,-.8,.249)),Vector((0,1,0)))[0].y-.020,.249)),(.050,.012,.036),GOLD,'Hips')
patch(T2,[[(-34+70*t,.436-.150*t+w) for w in(-.019,.019)] for t in[i/12 for i in range(13)]],SASH,.007,.008)     # 어깨띠
c_=[[Vector(((R_+.030*math.cos(b))*math.cos(a),-.058+(R_+.030*math.cos(b))*math.sin(a),.468+.024*math.sin(b))) for a in[2*math.pi*i/28 for i in range(28)]] for b in[2*math.pi*j/10 for j in range(11)]] if (R_:=.104) else 0; grid(c_,CLOTH,'Spine1')     # 목의 깃
# ---- 머리 ----
ears(); cap(lambda a:-.52+(.50+.52)*front(a),HR,1.07)
for d in(1,-1):
    if chief:
        for k,(x,z,r) in enumerate(((.98,.10,.13),(1.02,-.12,.14),(1.00,-.36,.13))): ell((d*x,-.34,z),(r,r,r*.9),HR,seg=12,ring=8)     # 곱슬한 구레나룻
        lock([(d*.01,-1.05,-.30,.075),(d*.24,-1.10,-.34,.115),(d*.50,-1.00,-.40,.085),(d*.68,-.90,-.26,.050),(d*.70,-.86,-.12,.004)])      # 말아 올린 콧수염
    else: lock([(d*.90,-.46,.42,.09),(d*.99,-.40,.05,.10),(d*.97,-.40,-.22,.004)])
if chief: ell((0,-1.04,-.13),(.115,.13,.10),SK,seg=14,ring=8)
M,P=tilted(6,(0,.04,.02)); N=56; mx=1.0
def helm(prof,cell):     # 배 모양 챙: 앞뒤가 길고 위로 들린다. 칸은 (옆 반지름, 앞뒤로 더 긴 만큼, 높이, 앞뒤가 들린 높이)
    grid([[P(max(r,1e-5)*math.cos(a),(max(r,1e-5)+e*abs(math.sin(a))**2)*math.sin(a)*1.10,z+up*abs(math.sin(a))**3) for a in(2*math.pi*i/N for i in range(N))] for r,e,z,up in prof],cell)
BR=GOLD if chief else IRON
helm([(1.02,0,.50,0),(1.16,.16,.46,.14),(1.24,.34,.47,.34),(1.24,.34,.53,.34),(1.15,.16,.54,.15),(1.02,0,.60,0)],BR)
helm([(1.03,0,.54,0),(1.08,0,.62,0),(1.02,0,.84,0),(.80,0,1.08,0),(.46,0,1.24,0),(0,0,1.30,0)],IRON)
bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=32,v_segments=12,radius=1); bm.transform(Matrix.Translation(P(0,.02,.92))@M.to_4x4()@Matrix.Diagonal((.060*H[3],.90*H[3],.70*H[5],1))); finish(bm,BR,'Head')     # 가운데 볏
if chief: tube([(*P(-.92,.30,.62),.020),(*P(-1.12,.62,1.02),.038),(*P(-1.14,1.06,1.30),.040),(*P(-1.08,1.50,1.20),.026),(*P(-1.04,1.72,.98),.002)],SASH,'Head',N=14,M=20,flat=.55); ball(P(-1.02,.26,.60),.026,GOLD,'Head')
else: ball(P(-1.03,.0,.66),.018,GOLD,'Head'); ball(P(1.03,.0,.66),.018,GOLD,'Head')
# ---- 창: 본체와 한 덩어리라서 문에서 스르르 나타날 때 함께 잘린다. 뼈 Spear가 움직인다 ----
NAMES.append('Spear'); SX,SY=-.285,-.10; top_=1.10 if chief else 1.03
for o_ in parts: o_.vertex_groups.new(name='Spear')
lathe_=lambda prof,cell: grid([[Vector((SX+r*math.cos(2*math.pi*i/12),SY+r*math.sin(2*math.pi*i/12),z)) for i in range(12)] for r,z in prof],cell,'Spear')
lathe_([(.0005,0),(.0115,0),(.0115,top_)],LE); lathe_([(.0005,top_-.022),(.021,top_-.016),(.021,top_+.002),(.0005,top_+.008)],GOLD)
bm=bmesh.new(); vs=[bm.verts.new((SX+x,SY+y,top_+z)) for x,y,z in((0,-.014,.05),(.036,0,.05),(0,.014,.05),(-.036,0,.05),(0,0,.155),(0,0,-.004))]
for i in range(4): bm.faces.new((vs[i],vs[(i+1)%4],vs[4])); bm.faces.new((vs[(i+1)%4],vs[i],vs[5]))
finish(bm,IRON,'Spear')
if chief: tube([(SX+.004,SY,top_-.045,.010),(SX+.055,SY+.006,top_-.050,.034),(SX+.115,SY-.004,top_-.055,.026),(SX+.160,SY+.004,top_-.040,.002)],SASH,'Spear',N=10,M=14,flat=.28)
final=False; exec(compile(ENDING.replace("r=['Farmer','Lady','OldMan'].index(who)","r=['Captain','Soldier1','Soldier2'].index(who)"),'기본손님_뒤','exec'))
# ---- 창의 뼈 ----
bpy.context.view_layer.objects.active=rig; bpy.ops.object.mode_set(mode='EDIT'); b_=rig.data.edit_bones.new('Spear'); b_.head=(SX*SCALE,SY*SCALE,.42*SCALE); b_.tail=b_.head+Vector((0,0,.1)); b_.parent=rig.data.edit_bones['Root']; bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(out))
