# 지붕 3안 + 뒤쪽(플레이어 쪽) 벽 2안. room.py의 널빤지·각재 함수와 나무 질감을 그대로 쓴다
import sys
O=sys.argv[sys.argv.index('--')+1]; sys.argv+=[O+'/dummy.blend',O+'/dummy.png']
src=open('C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/목조방/room.py',encoding='utf8').read().split('# ---------- 저장 ----------')[0]
src=src.replace('def planks(part, place, cuts,','def planks(part, place, cuts,').replace('planks(None, lambda a, c, b: (c, a, -b), seams(-HALF, HALF, 0.42, 0.03)','FC=seams(-HALF, HALF, 0.42, 0.03)\nplanks(None, lambda a, c, b: (c, a, -b), FC')
exec(src)
old=set(bpy.data.objects); up0=upright; UP=['id']
def upright(p):
    if UP[0]=='id': return Vector(p)
    y=max(p.y,UP[0]); q=up0(Vector((p.x,y,p.z))); return Vector((q.x,p.y,q.z))
def made(tag):
    global old
    for o in set(bpy.data.objects)-old: o['tag']=tag
    old=set(bpy.data.objects)
REAR=-1.7
def beam(a,b,wide,tall,row,name,up=(0,0,1)):
    """a에서 b까지의 각재. up 쪽이 윗면"""
    a,b,up=Vector(a),Vector(b),Vector(up); x=(b-a).normalized(); y=up.cross(x).normalized(); z=x.cross(y); L=(b-a).length
    p=Part(); p.box((0,-wide/2,-tall),(L,wide/2,0),0,row); M=lambda v:x*v.x+y*v.y+z*v.z
    p.v=[a+M(v) for v in p.v]; p.n=[M(v) for v in p.n]; p.build(name)
def slab(p0,along,across,width,length,normal,name,step=.36,pieces=1):
    """널빤지로 덮은 평평한 면. along = 결 방향"""
    p0,along,across,n=Vector(p0),Vector(along).normalized(),Vector(across).normalized(),Vector(normal).normalized()
    planks(None,lambda a,c,b:tuple(p0+along*a+across*c-n*b),seams(0,width,step,.02),0,length,FLOOR if 0 else [2,3,4],tuple(n),name)
# ---- 뒤쪽 공통: 바닥과 옆벽 이어 붙이기 ----
UP[0]=NEAR; planks(None,lambda a,c,b:(c,a,-b),FC,REAR-.05,NEAR,FLOOR,(0,0,1),'Env_Room_FloorRear')
UP[0]=SIDE
stacked(lambda a,c,b:(-HALF-b,a,c),levels,REAR,SIDE,1.25,(1,0,0),(0,1,0),'Env_Room_RearLeft')
stacked(lambda a,c,b:(HALF+b,a,c),levels,REAR,SIDE,1.25,(-1,0,0),(0,1,0),'Env_Room_RearRight')
for s in (-1,1):
    p=Part(); a,b=sorted((s*HALF,s*(HALF-.27))); p.box((a,REAR-.02,-.02),(b,REAR+.24,BEAM[0]+.02),2,POST[0]); p.build('Env_Room_PostRear'+str(s))
    p=Part(); a,b=sorted((s*HALF,s*(HALF-.16))); p.box((a,REAR,BEAM[0]),(b,NEAR,BEAM[1]),1,POST[1]); p.build('Env_Room_SideBeamRear'+str(s))
p=Part(); p.box((-HALF,REAR-.02,BEAM[0]),(HALF,REAR+.2,BEAM[1]),0,POST[2]); p.build('Env_Room_BeamRear'); made('common')
rear=lambda a,c,b:(a,REAR-b,c)
stacked(rear,levels,-HALF,HALF,1.42,(0,1,0),(1,0,0),'Env_Room_RearWall'); made('w1')
G0,G1=-2.9,-1.7
stacked(rear,levels,-HALF,G0-FRAME/2,1.42,(0,1,0),(1,0,0),'Env_Room_RearWall'); stacked(rear,levels,G1+FRAME/2,HALF,1.42,(0,1,0),(1,0,0),'Env_Room_RearWall')
stacked(rear,[DOOR_H]+[h for h in levels if h>DOOR_H+.1],G0-FRAME/2,G1+FRAME/2,1.42,(0,1,0),(1,0,0),'Env_Room_RearWall')
p=Part(); p.box((G0-FRAME,REAR-.1,-.02),(G0,REAR+.13,BEAM[0]),2,POST[1]); p.box((G1,REAR-.1,-.02),(G1+FRAME,REAR+.13,BEAM[0]),2,POST[0]); p.box((G0-.01,REAR-.1,DOOR_H),(G1+.01,REAR+.11,BEAM[0]),0,POST[2])
p.build('Env_Room_PostRearFrame')
p=Part(); p.quad([(G0-.2,REAR-.12,0),(G1+.2,REAR-.12,0),(G1+.2,REAR-.12,2.2),(G0-.2,REAR-.12,2.2)],[uv_at(INK,0,0)]*4,(0,1,0)); p.build('Env_Room_RearDark'); made('w2')
# ---- 지붕 ----
UP[0]='id'; W=4.2; D0,D1=REAR-.1,BACK+.15; T=2.955
# R1 평천장: 가로 널빤지 + 굵은 들보 다섯
slab((-W,D0,T),(1,0,0),(0,1,0),D1-D0,2*W,(0,0,-1),'Env_Room_RoofBoard')
for i in range(5): beam((-W,.4+i*1.72,T),(W,.4+i*1.72,T),.24,.26,POST[i%3],f'Env_Room_RoofBeam{i}')
made('r1')
# R2 박공지붕: 가운데가 높은 세모. 앞뒤 세모 벽, 서까래, 마룻대
H=1.7; sl=math.hypot(W,H)
for s in (-1,1):
    n=Vector((-s*H,0,-W)).normalized()
    slab((s*W,D0,T),(0,1,0),(-s*W,0,H),sl,D1-D0,n,'Env_Room_RoofBoard')
    for i in range(7): y=REAR+.35+i*1.58; beam((s*W,y,T),(0,y,T+H),.15,.17,POST[i%3],f'Env_Room_RoofRafter{s}{i}',-n)
beam((0,D0,T+H-.02),(0,D1,T+H-.02),.22,.3,POST[1],'Env_Room_RoofRidgeBeam')
def gable(y,s):
    z=[T-.01]+[T+.245*k for k in range(1,7)]+[T+H]
    for k in range(7):
        w=W*(1-(z[k]-T)/H)-.02 if k else W
        if w<.25: continue
        stacked(lambda a,c,b:(a,y+s*b,c),[z[k],z[k+1]],-w,w,1.42,(0,-s,0),(1,0,0),'Env_Room_RoofGable')
gable(BACK,1); gable(REAR,-1); made('r2')
# R3 외쪽지붕: 뒷벽에서 낮고 플레이어 쪽으로 높아진다
H3=1.5; L3=D1-D0; n=Vector((0,-H3,-L3)).normalized()
slab((-W,D1,T),(1,0,0),(0,-L3,H3),math.hypot(L3,H3),2*W,n,'Env_Room_RoofBoard')
for i in range(6): x=-3.55+i*1.42; beam((x,D1,T),(x,D0,T+H3),.15,.19,POST[i%3],f'Env_Room_RoofRafter{i}',-n)
for k in range(6):
    y1=D1-L3*(.245*k)/H3; z0=T+.245*k
    for s,nm in((-1,'L'),(1,'R')): stacked(lambda a,c,b:(s*(3.57+b),a,c),[z0,z0+.25],D0,y1,1.25,(-s,0,0),(0,1,0),'Env_Room_RoofSide')
    stacked(rear,[z0,z0+.25],-HALF,HALF,1.42,(0,1,0),(1,0,0),'Env_Room_RoofRear')
made('r3')
for o in list(bpy.data.objects):
    if 'tag' not in o: bpy.data.objects.remove(o)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=O+'/extra.blend')
