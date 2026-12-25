# 주문서를 가리는 벌레 셋 (2026-12-25 사용자): 무당벌레, 나비, 장수풍뎅이. 모형과 동작을 만들고, 게임에 넣을 그림 한 장(가로 6칸, 세로 5칸)의 칸들을 찍는다. 칸 순서는 셋이 같다
# blender -b -P make_bugs.py -- 무당벌레 결과.blend 칸그림폴더
# 칸: 0~15 앉아서 꼼지락(초당 15칸, 반복) · 16~19 날갯짓(초당 30칸, 반복) · 20~25 내려앉으며 날개 접기(초당 30칸) · 26~29 화들짝 놀라 날개 펴기(초당 30칸, 다음은 날갯짓)
import sys, os, math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy; from bugs import *
CELL,SPANS=256,{'무당벌레':2.9,'나비':2.0,'장수풍뎅이':3.0}       # 한 칸의 크기(픽셀)와 거기에 담긴 넓이. 몸길이(머리에서 꽁무니)는 약 1.28
RED,DARK='D9412F','332622'

C=(0,-.10,0)
def pivot(p,at):
    '''at을 중심으로 도는 묶음. 안쪽 묶음을 돌려준다'''
    e=empty(p,at); return e,empty(e,tuple(-c for c in at))
def thicken(root):
    '''작게 보여도 숲과 같은 굵기의 외곽선'''
    for o in root.children_recursive:
        for m in o.modifiers:
            if m.type=='SOLIDIFY': m.thickness*=1.35
class Butterfly:
    def __init__(s):
        s.root=empty(None); s.body=empty(s.root); b=s.body; s.up,s.lo,s.horn,s.eye,s.pupil=[],[],[],[],[]; dark=mat('3A2620'); white=mat('FFF1D0',(1,1,1))
        for k in(1,-1):
            lo=empty(b); up=empty(b); s.lo.append((lo,k)); s.up.append((up,k))
            plate(lo,mirror([(.03,-.02),(.38,-.06),(.62,-.24),(.55,-.52),(.32,-.62),(.10,-.38)],k),'D9762B',0); plate(up,mirror([(.02,.10),(.26,.52),(.64,.68),(.80,.46),(.68,.10),(.36,-.08),(.02,-.04)],k),'F09A36',.05)
            patch(up,mirror([(.42,.605),(.64,.68),(.80,.46),(.70,.15),(.63,.21),(.64,.42),(.56,.54)],k),.08,dark,.008); patch(lo,mirror([(.59,-.17),(.62,-.24),(.55,-.52),(.32,-.62),(.32,-.54),(.47,-.45),(.53,-.27)],k),.03,dark,.008)
            for x,y in((.69,.52),(.715,.36),(.675,.22)): disc(up,k*x,y,.030,.08,white,.02)
            for p,w in(([(.08,.10),(.30,.30),(.55,.49)],.024),([(.10,.06),(.34,.16),(.61,.25)],.022),([(.10,.01),(.30,.01),(.50,.05)],.018)): pen(up,mirror(p,k),w,.08)
            for p in([(.10,-.12),(.28,-.22),(.48,-.32)],[(.09,-.18),(.20,-.34),(.34,-.48)]): pen(lo,mirror(p,k),.020,.03)
        A,AR=(0,-.08,.08),(.075,.34,.10); ball(b,A,AR,'4A3028'); [pen(b,[(-.05,y),(0,y-.015),(.05,y)],.016,dome(A,AR)) for y in(-.10,-.20,-.30)]
        H,HR=(0,.30,.12),(.145,.135,.13); s.head,h=pivot(b,(0,.20,0)); ball(h,H,HR,'4A3028'); Q=dome(H,(HR[0]*1.15,HR[1]*1.15,HR[2]))
        for k in(1,-1):
            e,i=pivot(h,(k*.04,.40,0)); stick(i,mirror([(.04,.38),(.12,.56),(.23,.66)],k),.034,z=.12); s.horn.append((e,k))
            e,i=pivot(h,(k*.072,.345,0)); disc(i,k*.072,.345,.060,Q,mat('FFFDF5',(1,1,1)),.02); s.eye.append(e)
            f,j=pivot(i,(k*.068,.352,0)); disc(j,k*.068,.352,.037,Q,flat(),.05); disc(j,k*.068+.012,.368,.013,Q,mat('FFFDF5',(1,1,1)),.06); s.pupil.append(f)
        thicken(s.root)
    def pose(s,fold=6,blink=0,wide=0,look=(0,0),tilt=0,horn=0,rise=0,puff=1):
        '''fold 날개를 위로 접은 각도'''
        d=math.radians; s.body.scale=((2-puff)*(1+.08*rise),puff*(1+.08*rise),1); s.head.rotation_euler=(0,0,d(tilt))
        for e,k in s.up: e.rotation_euler=(0,k*d(-fold),0)
        for e,k in s.lo: e.rotation_euler=(0,k*d(-fold*.8),0)
        for e,k in s.horn: e.rotation_euler=(0,0,k*d(horn*k if abs(horn)<=14 else -abs(horn)))
        for e in s.eye: e.scale=(1+.38*wide,(1+.38*wide)*(1-.9*blink),1)
        for e in s.pupil: e.scale=(1-.35*wide,)*2+(1,); e.location=(e['x']+look[0]*.018,e['y']+look[1]*.018,0)
    def parts(s): return [s.body,s.head]+[e for e,_ in s.up+s.lo+s.horn]+s.eye+s.pupil
    seam=None
class Bug:
    def __init__(s,beetle=False):
        R,H,HR=((.38,.50,.30),(0,.62,0),(.17,.13,.17)) if beetle else ((.44,.52,.30),(0,.45,0),(.27,.21,.22)); Z,ZH=dome(C,R),dome(H,HR); shell='8E5228' if beetle else RED
        mat('F3EFE2',(1,1,1))      # 날개는 그늘 없이 한 색
        s.root=empty(None); s.body=empty(s.root); b=s.body; s.legs,s.shell,s.wing,s.horn,s.eye,s.pupil=[],[],[],[],[],[]
        for k in(1,-1):
            for n,pts in enumerate(([(.25,.22),(.50,.34),(.60,.50)],[(.30,-.05),(.60,-.03),(.70,-.14)],[(.25,-.32),(.50,-.44),(.56,-.62)])): e,i=pivot(b,(k*pts[0][0],pts[0][1],0)); stick(i,mirror(pts,k),.075); s.legs.append((e,k,n))
        A=(R[0]*.80,R[1]*.95,.16); ball(b,C,A,'4A3830'); [pen(b,[(-.22,y),(0,y-.03),(.22,y)],.025,dome(C,A)) for y in(-.02,-.18,-.34,-.48)]
        for k in(1,-1):
            e,i=pivot(b,(k*.08,.20,-.03)); w=[(0,.02),(.45,.16),(.95,.10),(1.08,-.12),(.80,-.32),(.35,-.26)]; w=[(x+.08,y+.20) for x,y in w]; plate(i,mirror(w,k),'F3EFE2',-.05)
            pen(i,mirror([(.16,.20),(.58,.25),(1.06,.18)],k),.022,-.018); pen(i,mirror([(.20,.16),(.53,.10),(.93,0)],k),.018,-.018); s.wing.append((e,k))
            e,i=pivot(b,(k*.10,.30,0)); ball(i,C,R,shell,k); s.shell.append((e,k))
            if beetle: pen(i,mirror([(.10,.20),(.13,-.1),(.10,-.42)],k),.018,Z); pen(i,mirror([(.21,.05),(.23,-.15),(.19,-.34)],k),.016,Z)
            for x,y,q in() if beetle else((.20,.10,.075),(.27,-.22,.085),(.10,-.40,.06)): disc(i,k*x,y,q,Z,flat())
            if k<0: pen(i,[(-.19,.22),(-.28,.08),(-.31,-.08)] if beetle else [(-.22,.22),(-.33,.08),(-.36,-.08)],.035,Z,mat('FFF6E0',(1,1,1)))
            else: pen(i,[(.25,-.30),(.20,-.41),(.12,-.51)] if beetle else [(.30,-.30),(.24,-.42),(.14,-.52)],.030,Z)
        if beetle: T,TR=(0,.42,.02),(.31,.20,.25); ball(b,T,TR,shell); pen(b,[(-.2,.36),(0,.33),(.2,.36)],.02,dome(T,TR))
        s.head,h=pivot(b,(0,.50 if beetle else .36,0)); ball(h,H,HR,'6A3E22' if beetle else DARK)
        if beetle:
            stick(h,[(0,.66),(0,.85),(0,1.0)],.10,'6A3E22',.10,LINE); [stick(h,mirror([(0,.96),(.09,1.05),(.17,1.09)],k),.075,'6A3E22',.10,LINE) for k in(1,-1)]
        ex,ey,er=(.125,.63,.062) if beetle else (.125,.52,.085); q=er/.085
        for k in(1,-1):
            f=.12 if beetle else 0; e,i=pivot(h,(k*(.10+f*.3),.62+f*.5,0)); stick(i,mirror([(.10+f*.3,.62+f*.5),(.17+f*.4,.74+f*.3),(.27+f*.3,.78+f*.3)],k),.04); s.horn.append((e,k))
            e,i=pivot(h,(k*ex,ey,0)); disc(i,k*ex,ey,er,dome(H,(HR[0]*1.12,HR[1]*1.2,HR[2])) if beetle else ZH,mat('FFFDF5',(1,1,1)),.02); s.eye.append(e)
            f,j=pivot(i,(k*ex*.944,ey+.013*q,0)); disc(j,k*ex*.944,ey+.013*q,.053*q,dome(H,(HR[0]*1.12,HR[1]*1.2,HR[2])) if beetle else ZH,flat(),.075); disc(j,k*ex*.944+.017*q,ey+.036*q,.019*q,dome(H,(HR[0]*1.12,HR[1]*1.2,HR[2])) if beetle else ZH,mat('FFFDF5',(1,1,1)),.09); s.pupil.append(f)
        s.seam=pen(b,[(0,.36),(.004,0),(0,-.56)],.026,Z); thicken(s.root)
    def pose(s,open=0,flap=0,blink=0,wide=0,look=(0,0),tilt=0,puff=1,step=0,horn=0,rise=0):
        '''open 등껍질이 열린 정도, flap 날개 각도, blink 눈 감기, wide 놀란 눈, look 눈길, tilt 고개, puff 몸의 납작함, step 발 꼼지락, horn 더듬이, rise 종이에서 뜬 정도'''
        d=math.radians; s.body.scale=((2-puff)*(1+.10*rise),puff*(1+.10*rise),1); s.head.rotation_euler=(0,0,d(tilt))
        for e,k in s.shell: e.rotation_euler=(0,k*d(-28*open),k*d(62*open))
        for e,k in s.wing: g=max(.02,min(1,(open-.25)/.6)); e.scale=(g,g,1); e.rotation_euler=(0,k*d(-abs(flap)*.9),k*d(8+flap-60*(1-g)))
        for e,k,n in s.legs: e.rotation_euler=(0,0,k*d((step*(9 if (n+(k>0))%2 else -9))-open*(34,26,14)[n]*rise)); e.scale=(1-.12*rise,)*3
        for e,k in s.horn: e.rotation_euler=(0,0,k*d(horn*k if abs(horn)<=14 else -abs(horn)))
        for e in s.eye: e.scale=(1+.38*wide,(1+.38*wide)*(1-.9*blink),1)
        for e in s.pupil: e.scale=(1-.35*wide,)*2+(1,); b=e; e.location=(b['x']+look[0]*.026,b['y']+look[1]*.026,0) if 'x' in b else e.location
        s.seam.hide_render=open>.02; s.seam.hide_viewport=open>.02
    def parts(s): return [s.body,s.head]+[e for e,_ in s.shell+s.wing+s.horn]+[x[0] for x in s.legs]+s.eye+s.pupil
def frames(kind):
    r=[]; w=lambda t,c=1,p=0: math.sin(2*math.pi*(t*c+p))
    if kind=='나비':
        for i in range(16):
            t=i/16; q=1 if 5<=i<=8 else -1 if 11<=i<=14 else 0; r.append(dict(fold=11-9*math.cos(2*math.pi*t),horn=9*w(t,2),tilt=4*w(t),blink=1 if i==3 else .5 if i in(2,4) else 0,look=(q,.2 if q else 0)))
        r+=[dict(fold=a,rise=1,horn=18) for a in(4,42,66,30)]+[dict(fold=a,rise=b,horn=c) for a,b,c in((58,.8,18),(20,.5,16),(44,.25,14),(14,.1,-8),(24,0,6),(2,0,0))]+[dict(fold=a,rise=b,puff=p,wide=v,horn=26) for a,b,p,v in((0,0,.90,1),(52,.4,1.06,1),(66,.8,1.03,1),(28,1,1,.6))]
        return r
    for i in range(16):
        t=i/16; q=1 if 5<=i<=8 else -1 if 11<=i<=14 else 0
        r.append(dict(horn=11*w(t,2),tilt=4*w(t),puff=1+.018*w(t,2,.2),step=w(t,4) if 9<=i<=13 else 0,blink=1 if i==3 else .5 if i in(2,4) else 0,look=(q,.2 if q else 0)))
    for i in range(4): r.append(dict(open=1,flap=(26,6,-20,4)[i],rise=1,puff=1+(.01,-.01,.0,.01)[i],horn=20))
    for i in range(6): o=(1,.92,.70,.40,.12,0)[i]; r.append(dict(open=o,flap=(18,-14,8,0,0,0)[i],rise=(.8,.45,.15,0,0,0)[i],puff=(1,1,.95,.90,.96,1.02)[i],horn=(18,16,14,-10,8,0)[i]))
    for i in range(4): r.append(dict(open=(.12,.55,.9,1)[i],flap=(0,22,-18,16)[i],rise=(0,.35,.75,1)[i],puff=(.88,1.10,1.05,1)[i],wide=(1,1,1,.6)[i],horn=(26,30,26,22)[i],step=(1,-1,0,0)[i]))
    return r
if __name__=='__main__':
    kind,blend,out=sys.argv[-3:]; bpy.ops.wm.read_factory_settings(use_empty=True); cam,sun=setup(CELL,CELL); sun.rotation_euler=(math.radians(-38),math.radians(-30),0); sc=bpy.context.scene
    cam.data.type='ORTHO'; cam.data.ortho_scale=SPANS[kind]; cam.rotation_euler=(0,0,0); cam.location=(0,0,8); b=Butterfly() if kind=='나비' else Bug(kind=='장수풍뎅이'); b.root.name=kind
    for e in b.pupil: e['x'],e['y']=e.location[:2]
    F=frames(kind)
    for i,p in enumerate(F):
        b.pose(**p)
        for e in b.parts(): [e.keyframe_insert(c,frame=i) for c in('location','rotation_euler','scale')]
        if b.seam: b.seam.keyframe_insert('hide_render',frame=i); b.seam.keyframe_insert('hide_viewport',frame=i)
    for n,i in(('앉아서 꼼지락',0),('날갯짓',16),('내려앉기',20),('놀라기',26)): sc.timeline_markers.new(n,frame=i)
    sc.frame_start,sc.frame_end=0,len(F)-1; sc.render.fps=30
    for i in range(len(F)): sc.frame_set(i); shot(f'{out}/c{i:02d}.png')
    sc.frame_set(0); bpy.ops.wm.save_as_mainfile(filepath=blend)
