# 불량배 아지트: 강도단 은신처다운 소품 (사용자 요청 2026-12-20: 불법 의뢰서, 무기, 재화).
# hideout.py 다음에 exec(장면을 새로 만들지 않고 위에 얹는다). 물건은 붙은 벽의 Side_* 묶음에 들어가 카메라 쪽 벽과 함께 숨겨진다.
#  - 북쪽 벽: 의뢰서 게시판(종이 7장 + 밀랍 봉인, 가운데는 샌드위치 가게 간판 그림에 빨간 X = 1장의 리뷰 테러 의뢰, 단검이 꽂힘)
#  - 동쪽 벽: 무기 걸이(불량배 소품 몽둥이·못 몽둥이·활·화살통 그대로 + 짧은 칼), 옆에 방패, 오크통 위에 쇠모자
#  - 서쪽 벽: 문 옆 걸이에 빨간 두건(가문 색)
#  - 게시판 왼쪽: 주인공 얼굴 수배지(확정 초상화를 종이에 찍은 그림)
#  (보물 상자·훔친 물건은 일반 강도단에게 과해서 뺌, 사용자 2026-12-20. 재화는 탁자 위 동전만)
#  - 남쪽 벽: 동네 지도(골목 선, 빨간 X·동그라미)와 쪽지
#  - 탁자: 동전 더미와 가죽 돈주머니
# 무기는 불량배.blend의 Prop_Thug_*를 쉬는 자세 그대로 세상 크기로 굽고 가운데를 기준점으로 옮겨 쓴다.
import bpy, math, random, os
from mathutils import Vector, Matrix
HERE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\만들기"
p_src=open(HERE+r"\가게\packing.py",encoding='utf-8').read()
exec(p_src[:p_src.index('# --- 탁자')].replace("bpy.ops.wm.read_homefile(use_empty=True)\n",""))   # 장면은 그대로 두고 도우미만
def part(path,a,b,extra=None):
    s=open(HERE+path,encoding='utf-8').read(); ns=dict(globals()); ns.update(extra or {}); exec(s[s.index(a):s.index(b)],ns); return ns
# 이미 장면에 있는 같은 이름의 재질을 쓴다(새로 만든 사본은 끝에 정리)
def same(m): return bpy.data.materials.get(m.name.split('.')[0]) or m
W1,W2=same(W1),same(W2); IRON=bpy.data.materials['IronBand']; RED=bpy.data.materials['GangCloth']; BEAM=bpy.data.materials['WoodBeam']
T=part(r"\가게\tables.py","IRON=tex","# 배치"); P=part(r"\가게\pantry.py","IRON=tex","# --- 1.",{'root':None}); S=part(r"\가게\signlights.py","IRON=tex","# 배치(비교용)")   # 재질을 맞춘 뒤에 불러와 같은 나무를 씀
random.seed(91); ROOM=4.5; SIDES={k:bpy.data.objects['Side_'+k] for k in 'NESW'}
PARCH=tex('Parchment',(.80,.68,.47),(.66,.53,.34),(.90,.81,.62),.9,.10,.004,.25,0,9)
INK=mat('Ink',(.10,.06,.04),.8); INKR=mat('InkRed',(.60,.06,.04),.7); SEAL=food('WaxSeal',(.55,.05,.04),(.40,.03,.03),.4)
GOLD=tex('Gold',(.92,.50,.05),(.62,.28,.02),(1,.78,.25),.35,.06,.02,.2,.35,8); SILV=tex('Silver',(.78,.78,.80),(.55,.56,.60),(.92,.92,.94),.3,.06,.02,.2,.35,8)   # 금속 정도를 낮춰 어두운 방에서도 금빛이 보이게
LEATH=food('PouchLeather',(.40,.20,.09),(.28,.13,.06),.75,14,.1); ROPE=food('PouchString',(.70,.58,.38),(.55,.44,.28),.9)
BLADE=mat('SwordBlade',(.62,.63,.66),.35,0,None,.8); GEM=mat('Gem',(.15,.45,.95),.15); GEMR=mat('GemRed',(.85,.08,.10),.15)
def grp(n,loc=(0,0,0),p=None,rz=0):
    e=bpy.data.objects.new(n,None); col.objects.link(e); e.location=loc; e.rotation_euler=(0,0,rz)
    if p: e.parent=p
    return e
# 벽 기준 묶음: 지역 x = 벽 따라, -y = 방 쪽, z = 높이
def wall_grp(n,side,t,z=0):
    k={'N':((t,ROOM-.06,z),0),'S':((t,-ROOM+.06,z),math.pi),'E':((ROOM-.06,t,z),-math.pi/2),'W':((-ROOM+.06,t,z),math.pi/2)}[side]
    return grp(n,k[0],SIDES[side],k[1])
# --- 종이: 얇은 판 + 글씨 줄(읽히지 않는 끄적임) + 밀랍 봉인/못
def paper(n,p,loc,w,h,tilt=0,lines=6,seal=True,nail=True,y=0):
    e=grp(n,loc,p); e.rotation_euler=(math.pi/2,tilt,0)   # 지역 xy 평면 종이를 벽(xz)에 세움, 앞면이 -y
    wbox('Paper',(w,h,.003),(0,0,0),PARCH,.001,None,e)
    for i in range(lines):
        lw=w*random.uniform(.45,.8); wbox('InkLine',(lw,.008,.001),(-w/2+.04+lw/2,h/2-.06-i*(h-.12)/max(lines,1),.002),INK,0,None,e)
    if seal: lathe('Seal',[(0,0),(.022,0),(.024,.004),(.018,.007),(0,.007)],(w*.28,-h/2+.05,.0015),SEAL,e,12)
    if nail: lathe('Nail',[(0,0),(.009,0),(.009,.006),(0,.008)],(0,h/2-.025,.0015),IRON,e,8)
    return e
# --- 불량배 소품 불러오기(쉬는 자세로 세상 크기를 구워 넣음)
def thug_props(names):
    fp=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\불량배.blend"
    with bpy.data.libraries.load(fp,link=False) as (src,dst): dst.objects=names
    tmp=bpy.data.collections.new('TMP'); sc.collection.children.link(tmp); rig=None
    for o in dst.objects: tmp.objects.link(o); rig=o.parent
    tmp.objects.link(rig); rig.data.pose_position='REST'
    if rig.animation_data: rig.animation_data.action=None
    bpy.context.view_layer.update(); out={}
    for o in dst.objects:
        M=o.matrix_world.copy(); me=o.data.copy(); me.transform(M)
        vs=[v.co for v in me.vertices]; c=Vector([(min(v[i] for v in vs)+max(v[i] for v in vs))/2 for i in range(3)])
        me.transform(Matrix.Translation(-c)); n=o.name; me.name=n
        no=bpy.data.objects.new(n,me); col.objects.link(no); out[n]=no
    for o in list(dst.objects)+[rig]: bpy.data.objects.remove(o)
    bpy.data.collections.remove(tmp); return out
def upright(o,axis='y',head_up=True):   # 긴 축을 세우고, 굵은 끝(머리)을 위로
    me=o.data; i={'x':0,'y':1,'z':2}[axis]
    def r(v): return math.hypot(*(v.co[j] for j in range(3) if j!=i))
    pos=max((r(v) for v in me.vertices if v.co[i]>0),default=0); neg=max((r(v) for v in me.vertices if v.co[i]<0),default=0)
    R={'x':Matrix.Rotation(math.pi/2,4,'Y'),'y':Matrix.Rotation(-math.pi/2,4,'X'),'z':Matrix.Identity(4)}[axis]
    me.transform(R)   # +축 → +z
    if (pos<neg)==head_up: me.transform(Matrix.Rotation(math.pi,4,'X'))
    return o
def bottom(o): return -min(v.co.z for v in o.data.vertices)
TP=thug_props(["Prop_Thug_SpikedClub","Prop_Thug_Club","Prop_Thug_Bow","Prop_Thug_Quiver","Prop_Thug_Shield","Prop_Thug_Helmet","Prop_Thug_Dagger"])
# ============ 북쪽 벽: 의뢰서 게시판 ============
bd=wall_grp('JobBoard','N',.25)
BW,BH,BZ=1.30,.90,1.70
for k in range(5): wbox('BoardPlank',(BW,.03,BH/5-.006),(0,-.015,BZ-BH/2+BH/5*(k+.5)),random.choice((W1,W2)),.006,None,bd)
for s in(-1,1):
    wbox('BoardFrame',(BW+.10,.05,.06),(0,-.03,BZ+s*(BH/2+.02)),BEAM,.01,None,bd); wbox('BoardFrame',(.06,.05,BH+.10),(s*(BW/2+.02),-.03,BZ),BEAM,.01,None,bd)
wbox('BoardSign',(.50,.03,.10),(0,-.06,BZ+BH/2+.13),W1,.01,None,bd)   # 머리판(글씨 대신 빨간 띠)
wbox('BoardSignBand',(.42,.004,.03),(0,-.077,BZ+BH/2+.13),INKR,0,None,bd)
POS=[(-.47,.20,.30,.38,.10),(-.12,.24,.26,.32,-.06),(.45,.22,.30,.36,.05),(-.50,-.22,.26,.30,-.08),(.47,-.20,.28,.34,.09),(-.20,-.25,.22,.26,.12)]
for i,(x,z,w,h,t) in enumerate(POS): paper('JobNote',bd,(x,-.045-.002*i,BZ+z),w,h,t,random.randint(4,7),random.random()<.7)
# 가운데: 1장 의뢰(리뷰 테러) — 샌드위치 가게 간판(바게트) 그림 위에 빨간 X, 큰 봉인, 단검이 꽂힘
tg=paper('JobNote_Target',bd,(.12,-.06,BZ+.02),.36,.44,-.03,3,True,False)
for k,(x,y) in enumerate(((0,.02),)):
    o=lathe('TargetLoaf',[(0,0),(.035,.01),(.045,.06),(.045,.16),(.035,.21),(0,.22)],(-.11,.04,.003),food('InkLoaf',(.72,.42,.15),None,.7),tg,12,rot=(0,math.pi/2,0)); o.scale=(.08,1,1)
for a in(.75,-.75): wbox('TargetX',(.30,.022,.002),(0,.04,.005),INKR,0,(0,0,a),tg)
for i in range(3): wbox('InkLine',(.22,.008,.001),(-.01,-.07-i*.04,.002),INK,0,None,tg)
dg=TP['Prop_Thug_Dagger']; upright(dg,'y',True); dg.parent=bd; dg.location=(.12,-.17,BZ+.24); dg.rotation_euler=(math.radians(70),0,0)   # 칼끝이 종이를 뚫고 판에 박힘
# ============ 게시판 왼쪽: 주인공 수배지 ============
# 확정 초상화(시안/초상화/확정_주인공.png)의 얼굴 부분을 잘라 색을 빼고 종이 색을 곱해 찍은 그림처럼
FACE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\시안\초상화\확정_주인공.png"
def print_mat(name,img,u0,u1,v0,v1):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; N=nt.nodes; L=nt.links
    bs=N['Principled BSDF']; bs.inputs['Roughness'].default_value=.9
    tc=N.new('ShaderNodeTexCoord'); mp=N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(u1-u0,v1-v0,1); mp.inputs['Location'].default_value=(u0,v0,0)
    it=N.new('ShaderNodeTexImage'); it.image=bpy.data.images.load(img,check_existing=True); it.extension='CLIP'
    hs=N.new('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value=.35; hs.inputs['Value'].default_value=1.05
    mx=N.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1; mx.inputs[7].default_value=(.92,.80,.60,1)
    L.new(tc.outputs['UV'],mp.inputs['Vector']); L.new(mp.outputs['Vector'],it.inputs['Vector']); L.new(it.outputs['Color'],hs.inputs['Color'])
    L.new(hs.outputs['Color'],mx.inputs[6]); L.new(mx.outputs[2],bs.inputs['Base Color']); return m
wp=wall_grp('WantedPoster','N',-.72)
pp=paper('Wanted',wp,(0,-.03,1.72),.42,.56,.04,0,True,True)
wbox('WantedBand',(.34,.045,.002),(0,.235,.002),INKR,0,None,pp)    # 머리 띠(글씨 대신)
ph=meshobj('WantedFace',[(-.115,-.035,.0025),(.115,-.035,.0025),(.115,.185,.0025),(-.115,.185,.0025)],[(0,1,2,3)],print_mat('WantedPrint',FACE,.21,.79,.47,.89),pp,False)   # 잘라낸 얼굴과 같은 가로세로 비
ph.data.uv_layers.new(); [setattr(l,'uv',uv) for l,uv in zip(ph.data.uv_layers[0].data,[(0,0),(1,0),(1,1),(0,1)])]
for a,b in(((-.12,-.04),(.12,.19)),):   # 그림 테두리
    for (sx,sy,x,y) in((.248,.008,0,a[1]),(.248,.008,0,b[1]),(.008,.238,a[0],.075),(.008,.238,b[0],.075)): wbox('WantedFrame',(sx,sy,.001),(x,y,.003),INK,0,None,pp)
for i in range(2): wbox('InkLine',(.26-.08*i,.01,.001),(0,-.09-.04*i,.002),INK,0,None,pp)
for k in range(3):   # 현상금 표시: 금화 그림(납작한 원)
    o=lathe('BountyCoin',[(0,0),(.022,0),(.022,.0015),(0,.0015)],(-.06+.06*k,-.20,.002),GOLD,pp,14); o.rotation_euler=(0,0,0)
# ============ 동쪽 벽: 무기 걸이 + 방패 + 쇠모자 ============
rk=wall_grp('WeaponRack','E',-.40)
RW=1.50
wbox('RackLedge',(RW,.22,.05),(0,-.11,.95),W1,.01,None,rk)
for s in(-1,1): wbox('RackBracket',(.05,.20,.16),(s*(RW/2-.10),-.10,.86),W2,.008,None,rk)
wbox('RackRail',(RW,.06,.08),(0,-.06,1.78),W1,.01,None,rk)
for k in range(7): lathe('RackPeg',[(0,0),(.016,0),(.016,.13),(.022,.15),(0,.15)],(-RW/2+.15+k*(RW-.3)/6,-.09,1.80),W2,rk,8,rot=(math.pi/2,0,0))
for x in(-.55,-.25,.05,.35): wbox('RackNotch',(.08,.06,.02),(x,-.16,.985),W2,.004,None,rk)
def stand(o,x,lean=.10):   # 선반 홈에 세우고 위 막대에 기댐
    o.parent=rk; o.location=(x,-.15,.97+bottom(o)*math.cos(lean)); o.rotation_euler=(-lean,0,0); return o
stand(upright(TP['Prop_Thug_Club'],'y'),-.62); stand(upright(TP['Prop_Thug_SpikedClub'],'y'),-.34)
# 짧은 칼(새로 만듦): 날·칼코등이·손잡이·끝 장식
sw=grp('ShortSword',(0,0,0),rk)
meshobj('Blade',[(-.032,-.008,0),(.032,-.008,0),(.032,.008,0),(-.032,.008,0),(-.02,-.004,.50),(.02,-.004,.50),(.02,.004,.50),(-.02,.004,.50),(0,0,.58)],
        [(0,3,2,1),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,8),(5,6,8),(6,7,8),(7,4,8)],BLADE,sw,False,.003,(9,9,9))
wbox('Guard',(.20,.04,.035),(0,0,-.015),IRON,.008,None,sw); lathe('Grip',[(0,0),(.018,0),(.018,.14),(0,.14)],(0,0,-.17),LEATH,sw,10)
lathe('Pommel',[(0,0),(.028,.01),(.03,.03),(.02,.05),(0,.05)],(0,0,-.215),IRON,sw,10)
sw.location=(-.04,-.15,.97+.22); sw.rotation_euler=(-.10,0,0)   # 칼끝 위로
bw=upright(TP['Prop_Thug_Bow'],'y'); bw.parent=rk; bw.location=(.26,-.10,1.42)
qv=TP['Prop_Thug_Quiver']; qv.parent=rk; qv.location=(.62,-.13,1.50); qv.rotation_euler=(0,-.15,0)
# 방패: 가장 얇은 축을 벽에 수직으로(앞면이 방 쪽), 걸이 오른쪽 벽에 걸림
sh=TP['Prop_Thug_Shield']; me=sh.data
import numpy as np
V=np.array([v.co[:] for v in me.vertices]); C=np.cov((V-V.mean(0)).T); w_,vec=np.linalg.eigh(C); n=Vector(vec[:,0])
if max(Vector(v).dot(n) for v in V)<-min(Vector(v).dot(n) for v in V): n=-n   # 볼록한 쪽(손잡이 반대, 쇠 혹)이 n
me.transform(n.to_track_quat('-Y','Z').to_matrix().to_4x4().inverted())
sh.parent=rk; sh.location=(1.15,-.06-bottom(sh)*0,1.45)
hm=TP['Prop_Thug_Helmet']; hm.location=(4.08,-3.2,.80+bottom(hm)); hm.rotation_euler=(0,.12,.5); hm.parent=SIDES['E']   # 오크통 위
# ============ 동전 ============
def coin(p,loc,m,rot=None):
    return lathe('Coin',[(0,0),(.022,0),(.022,.0045),(0,.0045)],loc,m,p,12,rot=rot or (random.uniform(-.25,.25),random.uniform(-.25,.25),random.uniform(0,6)))
def coin_stack(p,x,y,z,k,m):
    for i in range(k): coin(p,(x+random.uniform(-.003,.003),y+random.uniform(-.003,.003),z+i*.0046),m,(0,0,random.uniform(0,6)))
# ============ 탁자: 동전 더미와 돈주머니 ============
tb=SIDES['W']; TZ=.75
coin_stack(tb,-3.95,3.00,TZ,7,GOLD); coin_stack(tb,-3.90,2.93,TZ,4,SILV); coin_stack(tb,-4.02,2.92,TZ,5,GOLD)
pu=P['sack']('Pouch',(-3.72,2.98,TZ),.16,.075,tb); pu.data.materials[0]=LEATH; pu.rotation_euler=(0,0,.5)
for o in tb.children:
    if o.name.startswith('SackTie') and (o.location-Vector((-3.72,2.98,TZ+.15))).length<.1: o.data.materials[0]=ROPE
for k in range(6): coin(tb,(-3.66+random.uniform(-.06,.10),3.05+random.uniform(-.10,.05),TZ+.002),GOLD,(0,0,random.uniform(0,6)))
# ============ 서쪽 벽: 문 옆 걸이에 빨간 두건 ============
hk=wall_grp('HoodPegs','W',-1.05)
wbox('PegBoard',(.55,.03,.08),(0,-.015,1.62),W1,.008,None,hk)
for i,x in enumerate((-.16,.16)):
    lathe('HoodPeg',[(0,0),(.014,0),(.014,.10),(.02,.12),(0,.12)],(x,-.03,1.62),W2,hk,8,rot=(math.pi/2,0,0))
    nx,nz=6,8; vs=[];fs=[]; w,h=.26,.48
    for j in range(nz+1):
        for ii in range(nx+1):
            u=ii/nx; v=j/nz; vs.append(((u-.5)*w*(1-.35*(1-v)),-.10-.04*math.sin(u*math.pi)*(1-v)-.02*v,-(v*h)+.02*math.sin(u*9+i)*v))
    for j in range(nz):
        for ii in range(nx): a=j*(nx+1)+ii; fs.append((a,a+1,a+nx+2,a+nx+1))
    o=meshobj('HangingHood',vs,fs,RED,hk,True); o.location=(x,0,1.66); o.modifiers.new('Solid','SOLIDIFY').thickness=.01
# ============ 남쪽 벽: 동네 지도 + 쪽지 ============
mp=wall_grp('TownMap','S',0)
m=paper('Map',mp,(0,-.03,1.75),1.00,.70,0,0,False,False)
BLOCK=food('MapBlock',(.55,.42,.26),(.45,.33,.19),.9)   # 집 덩어리(길은 그 사이 빈 곳)
for i in range(6):
    for j in range(4):
        if random.random()<.15: continue
        bx=-.40+i*.16+random.uniform(-.02,.02); by=.24-j*.15+random.uniform(-.02,.02)
        if -.27<by<-.13: continue   # 강 자리
        wbox('MapBlock',(random.uniform(.09,.12),random.uniform(.07,.10),.001),(bx,by,.0018),BLOCK,0,(0,0,random.uniform(-.08,.08)),m)
wbox('MapWall',(.95,.008,.001),(0,.32,.0022),INK,0,None,m); wbox('MapWall',(.008,.62,.001),(-.47,0,.0022),INK,0,None,m)   # 성벽 선
wbox('River',(.98,.03,.001),(0,-.20,.0025),mat('InkBlue',(.15,.30,.55),.7),0,(0,0,.12),m)
for x,y in((-.25,.12),(.30,-.05),(.08,.22)):
    for a in(.75,-.75): wbox('MapX',(.07,.012,.001),(x,y,.003),INKR,0,(0,0,a),m)
S['ring']('MapCircle',.07,.004,(.15,.05,.003),INKR,m,None,20)   # 1장 목표(가게 자리) 표시
for x,y in((-.48,.33),(.48,.33),(-.48,-.33),(.48,-.33)): lathe('Nail',[(0,0),(.009,0),(.009,.006),(0,.008)],(x,y,.002),IRON,m,8)
paper('MapNote',mp,(.68,-.04,1.55),.22,.28,.10,4,True); paper('MapNote',mp,(-.70,-.04,1.90),.20,.26,-.08,4,False)
# 정리: 이번에 새로 만든 재질 사본 중 안 쓰는 것
bpy.ops.outliner.orphans_purge(do_recursive=True)
result={'ok':True,'objects':len(bpy.data.objects)}
