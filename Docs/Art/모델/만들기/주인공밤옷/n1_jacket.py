# 밤 윗옷: 몸에 딱 붙는 일체복 윗부분(사용자 2026-12-19: 뜨지 않게). 몸통+팔(손목 0.60까지), 아랫단 0.78
import sys;sys.path.insert(0,'C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공밤옷')
import importlib,nl;importlib.reload(nl);from nl import *

HEM=0.78     # 아랫단 높이(엉덩이 위, 바지와 겹쳐 한 벌처럼)
WRIST=0.60   # 소매 끝 |x| (손목 가장 가는 곳 0.62 조금 안쪽, 팔목 보호대가 덮음)
GAP=0.009    # 몸에 딱 붙게(면을 줄여도 몸이 뚫고 나오지 않을 만큼)
b=bpy.data.objects['Char_Hero_Body'];T=bvh(b)
o=cutpiece(b,'Cloth_Night_Jacket',[((0,0,HEM),(0,0,1),1),((WRIST,0,0),(1,0,0),-1),((-WRIST,0,0),(1,0,0),1)])
P=inflate(o,T,lambda P:np.full(len(P),GAP),iters=4,inner=3)
# 허리(0.86) 아래로 갈수록 퍼짐: 몸 가운데 축에서 바깥으로
low=np.clip((0.86-P[:,2])/(0.86-HEM),0,1)
c=np.array([0,0.02])
d=P[:,:2]-c;r=np.linalg.norm(d,axis=1)
P[:,:2]+=d/np.maximum(r,1e-6)[:,None]*(0.0*low)[:,None]  # 퍼지지 않음
_,_,bnd,avg=graph(o)
for _ in range(4):
    Q=avg(P);P[~bnd]+=.4*(Q[~bnd]-P[~bnd])
setco(o,P)
ARM=0.25
arm={sx:P[(P[:,0]*sx>0.30)].mean(0) for sx in (1,-1)}
def uvf(f,cs):
    c=f.calc_center_median()
    if abs(c.x)>ARM:
        sx=1 if c.x>0 else -1;u=cyl(cs,arm[sx],(sx,0,0),(0,0,1),0.07);return [(a+sx*3,h) for a,h in u]
    return cyl(cs,(0,0.0,0),(0,0,1),(0,-1,0),0.18)
set_uv(o.data,uvf)
o.data.materials.append(mat('M_Night_Jacket',COL['jacket']))
parts=[]
P=co(o)
# 아랫단
L=boundary_loops(o,lambda p:p[2]<HEM+0.03);q=smooth_loop(resample(P[L[0]],72),3)
parts.append((tube('hem',q,q.mean(0),0.0,0.003,0.006,R=8),0))
# 소매 끝
for sx in (1,-1):
    L=boundary_loops(o,lambda p,sx=sx:p[0]*sx>WRIST-0.02);q=smooth_loop(resample(P[L[0]],40),3)
    parts.append((tube('cuff',q,q.mean(0),0.0,0.003,0.005,R=8),0))
# 목: 낮은 세운 깃(두건 망토가 위를 덮음)
L=boundary_loops(o,lambda p:p[2]>1.15 and abs(p[0])<0.24);q=smooth_loop(resample(P[L[0]],64),4)
parts.append((tube('collar',q,q.mean(0),0.0,0.003,0.006,R=8),0))
merge(o,parts);thick(o,0.002)
result={'verts':len(o.data.vertices)}
