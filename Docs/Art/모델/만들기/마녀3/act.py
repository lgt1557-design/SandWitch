# 마녀 동작의 자세 도구: 몸·고개를 돌리고, 손을 원하는 곳에 놓는다(팔꿈치는 저절로 접힌다). 미리보기와 내보내기가 같이 쓴다
import math
from mathutils import Matrix,Vector
from sleep import key,sm,P
SIDE={'L':'Left','R':'Right'}
def frame(a,n): a=a.normalized(); n=(n-a*n.dot(a)).normalized(); return Matrix((a,n,a.cross(n))).transposed()
def about(p,R): return Matrix.Translation(p)@R.to_4x4()@Matrix.Translation(-p)
class Act:
    def __init__(s,arm):
        s.arm=arm; s.bones=list(arm.pose.bones); s.g0={b.name:b.matrix.copy() for b in s.bones}; s.par={b.name:b.parent.name if b.parent else None for b in s.bones}
        s.ml={b.name:b.bone.matrix_local.copy() for b in s.bones}; s.rel={n:(s.g0[p].inverted()@s.g0[n] if p else s.g0[n]) for n,p in s.par.items()}
        s.pre={n:(s.ml[p].inverted()@s.ml[n] if p else s.ml[n]) for n,p in s.par.items()}
        for b in s.bones: b.rotation_mode='QUATERNION'
        s.rest={}
        for k,S in SIDE.items():
            h=lambda n:s.g0[P+S+n].translation.copy(); sh,el,wr=h('Arm'),h('ForeArm'),h('Hand'); f=(h('HandMiddle1')-wr).normalized(); w=(h('HandIndex1')-h('HandPinky1')).normalized(); pn=f.cross(w)*(1 if k=='L' else -1); pn=-pn if pn.z>0 else pn
            s.rest[k]=dict(sh=sh,el=el,wr=wr,f=f,p=pn.normalized(),w=w,up=(el-sh),fo=(wr-el),n=(el-sh).cross(wr-el).normalized())
    # body: 숙이기, 기울이기(화면 왼쪽+), 돌리기 / head: 숙이기, 기울이기, 돌리기 / lift: 가슴 들기(숨) / hands: {'L':(손목 자리, 손끝 방향, 손바닥 방향, 팔꿈치 쪽, 섞기 0~1)} / move: 몸 전체 옮기기
    def set(s,body=(0,0,0),head=(0,0,0),lift=0,hands={},move=(0,0,0),curl={},plant=True,follow=False):   # follow: 손이 머리를 따라 움직인다 (볼을 감쌀 때)
        G={}; eul=lambda p,r,y:Matrix.Rotation(math.radians(y),3,'Z')@Matrix.Rotation(math.radians(-r),3,'Y')@Matrix.Rotation(math.radians(p),3,'X')
        for b in s.bones:
            n=b.name; p=s.par[n]; M=(G[p] if p else Matrix.Identity(4))@s.rel[n]; q=n.replace(P,'')
            if q=='Spine1': M=about(M.translation,eul(*body))@Matrix.Translation(Vector(move))@M
            if q=='Spine2' and lift: M=Matrix.Translation((0,-lift*.35,lift))@M
            if q=='Neck': M=about(M.translation,eul(*[a*.35 for a in head]))@M
            if q=='Head': M=about(M.translation,eul(*[a*.65 for a in head]))@M
            for k,S in SIDE.items():
                if not q.startswith(S) or q.endswith(('Leg','Foot','ToeBase')): continue
                r=s.rest[k]
                if q==S+'Arm':
                    D=G[p]@s.g0[p].inverted(); sh=M.translation.copy(); h=hands.get(k); H=G[P+'Head']@s.g0[P+'Head'].inverted() if follow and h else None; h=(H@Vector(h[0]),H.to_3x3()@Vector(h[1]),H.to_3x3()@Vector(h[2]),h[3],h[4]) if H else h; w0=r['wr'].copy() if plant else D@r['wr']; t=h[4] if h else 0
                    wr=w0.lerp(Vector(h[0]),t) if h else w0; pole0=(r['el']-(r['sh']+r['wr'])/2); pole=(pole0.normalized().lerp(Vector(h[3]).normalized(),t)) if h else pole0
                    L1,L2=r['up'].length,r['fo'].length; d=wr-sh; L=min(d.length,(L1+L2)*.995); wr=sh+d.normalized()*L; d=d.normalized(); a=(L1*L1-L2*L2+L*L)/(2*L); hh=math.sqrt(max(L1*L1-a*a,0)); pv=(pole-d*pole.dot(d)).normalized(); el=sh+d*a+pv*hh
                    N=(el-sh).cross(wr-el); r['c']=(sh,el,wr,N,h,t); R=frame(el-sh,N)@frame(r['up'],r['n']).inverted(); M=about(sh,R)@Matrix.Translation(sh-r['sh'])@s.g0[n]
                elif q==S+'ForeArm':
                    sh,el,wr,N,h,t=r['c']; R=frame(wr-el,N)@frame(r['fo'],r['n']).inverted(); M=Matrix.Translation(el-r['el'])@about(r['el'],R)@s.g0[n]
                elif q==S+'Hand':
                    sh,el,wr,N,h,t=r['c']; B=frame(r['f'],r['p']); q0=Matrix.Identity(3).to_quaternion(); R=(frame(Vector(h[1]),Vector(h[2]))@B.inverted()).to_quaternion() if h else q0; R=q0.slerp(R,t) if h else q0; M=Matrix.Translation(wr-r['wr'])@about(r['wr'],R.to_matrix())@s.g0[n]
                elif k in curl and 'Thumb' in q:      # 주먹: 엄지는 접은 손가락 위에 얹는다
                    c=curl[k]; c=min(max(c)/95 if isinstance(c,(tuple,list)) else c/95,1); Hd=(G[P+S+'Hand']@s.g0[P+S+'Hand'].inverted()).to_3x3(); f0,p0,w0_=r['f'],r['p'],r['w']; i=int(q[-1])-1
                    to=(f0*.75+p0*.85+w0_*.1,f0*.45+p0*.25-w0_*.75,f0*.15-p0*.05-w0_)[i].normalized(); d0=(s.g0[n].to_3x3()@Vector((0,1,0))).normalized(); Q=Vector.rotation_difference(d0,to); Q=Matrix.Identity(3).to_quaternion().slerp(Q,c)
                    M=Matrix.Translation(M.translation)@(Hd@Q.to_matrix()@s.g0[n].to_3x3().normalized()).to_4x4()
                elif k in curl and q[-1] in '123':
                    c=curl[k]; c=c[['Index','Middle','Ring','Pinky'].index(q[len(S)+4:-1])] if isinstance(c,(tuple,list)) else c
                    Hd=G[P+S+'Hand']@s.g0[P+S+'Hand'].inverted(); f=(Hd.to_3x3()@r['f']); pn=(Hd.to_3x3()@r['p']); ax=f.cross(pn).normalized(); M=about(M.translation,Matrix.Rotation(math.radians(c),3,ax))@M
            G[n]=M
        for b in s.bones:
            p=s.par[b.name]; b.matrix_basis=((G[p] if p else Matrix.Identity(4))@s.pre[b.name]).inverted()@G[b.name]
        s.G=G
