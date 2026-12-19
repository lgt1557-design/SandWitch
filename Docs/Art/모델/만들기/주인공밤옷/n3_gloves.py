# 장갑(손목 0.56부터 손 전체)과 팔목 보호대(아래팔 0.46~0.61, 팔꿈치 쪽이 조금 넓음). 한 오브젝트, 재질 2개
import sys;sys.path.insert(0,'C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공밤옷')
import importlib,nl;importlib.reload(nl);from nl import *

GLOVE=0.56;BR0=0.46;BR1=0.61
b=bpy.data.objects['Char_Hero_Body'];T=bvh(b)
o=cutpiece(b,'Cloth_Night_Gloves',[],keep=lambda p:abs(p.x)>GLOVE,largest=2)
P=inflate(o,T,lambda P:np.full(len(P),0.008),iters=6,inner=1)
setco(o,P)
o.data.materials.append(mat('M_Night_Gloves',COL['gloves'],0.6))
o.data.materials.append(mat('M_Night_Bracer',COL['bracer'],0.5))
set_uv(o.data,lambda f,cs:[(x+(1 if f.calc_center_median().x>0 else -1)*0.5,z) for x,z in plane(cs,(1,0,0),(0,1,0))])
# 팔목 보호대: 팔 둘레를 고른 고리(NA각 × NX줄)로 감싼 매끈한 통. 팔 모양을 그대로 떠서 줄이면 테두리가 들쭉날쭉해져서(사용자 지적 2026-12-19) 이렇게 만듦.
# 고리마다 팔 겉면까지 거리를 재어 GAP만큼 띄우고, 고리를 둥글게 다듬은 뒤 양 끝에 말아 접은 테두리를 붙인다.
NA,NX=40,10
def bracer(sx):
    bm=bmesh.new();uvb=uvlayer(bm);rows=[]
    B=co(b)
    for j in range(NX+1):
        x=BR0+(BR1-BR0)*j/NX
        sl=B[(np.abs(B[:,0]-sx*x)<0.006)]
        c=Vector((sx*x,sl[:,1].mean(),sl[:,2].mean()))
        gap=0.013+0.005*(1-j/NX)            # 팔꿈치 쪽이 조금 넓음
        ring=[]
        for i in range(NA):
            a=2*math.pi*i/NA;d=Vector((0,math.cos(a),math.sin(a)))
            h=T.ray_cast(c+d*0.12,-d)
            r=((h[0]-c).length if h[0] else 0.04)+gap
            ring.append(r)
        ring=np.array(ring)
        for _ in range(6): ring=(np.roll(ring,1)+np.roll(ring,-1)+2*ring)/4   # 둥글게
        rows.append([c+Vector((0,math.cos(2*math.pi*i/NA),math.sin(2*math.pi*i/NA)))*ring[i] for i in range(NA)])
    # 줄 방향으로도 매끈하게
    R=np.array([[tuple(v) for v in row] for row in rows])
    for _ in range(3): R[1:-1]=(R[:-2]+R[2:]+2*R[1:-1])/4
    V=[[bm.verts.new(tuple(p)) for p in row] for row in R]
    for j in range(NX):
        for i in range(NA):
            f=bm.faces.new((V[j][i],V[j][(i+1)%NA],V[j+1][(i+1)%NA],V[j+1][i]) if sx>0 else (V[j][i],V[j+1][i],V[j+1][(i+1)%NA],V[j][(i+1)%NA]))
            for l,(ii,jj) in zip(f.loops,((i,j),(i+1,j),(i+1,j+1),(i,j+1)) if sx>0 else ((i,j),(i,j+1),(i+1,j+1),(i+1,j))): l[uvb].uv=(sx*2+ii/NA*0.25,jj/NX*0.15)
    m=bpy.data.meshes.new('bracer');bm.to_mesh(m);bm.free()
    parts=[m]
    for row in (R[0],R[-1]):
        parts.append(tube('rim',row,np.tile(row.mean(0),(len(row),1)),0.0,0.0035,0.005,R=10))
    return parts
meshes=bracer(1)+bracer(-1)
bm=bmesh.new()
for m2 in meshes: bm.from_mesh(m2);bpy.data.meshes.remove(m2)
mb=bpy.data.meshes.new('bracers');bm.to_mesh(mb);bm.free()
merge(o,[(mb,1)])
result={'verts':len(o.data.vertices)}
