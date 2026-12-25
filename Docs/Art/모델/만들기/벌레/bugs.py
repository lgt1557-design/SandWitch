# 주문서를 가리는 벌레 후보 3종: 무당벌레, 나비, 장수풍뎅이. 등 쪽에서 내려다본 모습(머리가 +Y, 보는 쪽이 +Z)이고 몸길이가 1쯤이다
# blender -b -P bugs.py -- 종류 결과폴더        (후보 그림: 주문서 위에 얹을 그림과 크게 본 그림)
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'../토끼거북이_앉기')); from stage import *
INK=(.012,.008,.005); LINE=.020
def hexa(h): return tuple((lambda c:c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4)(int(h[i:i+2],16)/255) for i in(0,2,4))
M={}
def mat(h,shade=(.60,.58,.72)):
    if h not in M: M[h]=emit(h,hexa(h),shade=shade,edge=.30)
    return M[h]
def flat(): return bpy.data.materials.get('inkline') or emit('inkline',INK,shade=None)
def make(name,me,m,parent,line=LINE):
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); me.materials.append(m); o.parent=parent
    for p in me.polygons: p.use_smooth=True
    if line: outline(o,line)
    return o
def empty(parent,at=(0,0,0)): e=bpy.data.objects.new('묶음',None); bpy.context.scene.collection.objects.link(e); e.parent=parent; e.location=at; return e
def ball(p,at,r,h,cut=0,line=LINE):
    '''납작한 공. cut이 1이나 -1이면 그쪽 반만'''
    bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=40,v_segments=24,radius=1)
    if cut: bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,0,0),plane_no=(cut,0,0),clear_inner=True); bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary])
    bmesh.ops.scale(bm,vec=r,verts=bm.verts); bmesh.ops.translate(bm,vec=at,verts=bm.verts); me=bpy.data.meshes.new('공'); bm.to_mesh(me); bm.free(); return make('공',me,mat(h),p,line)
def curve(pts,n=10,loop=False):
    q=[Vector(p) for p in pts]; q=[q[-1]]+q+q[:2] if loop else [q[0]*2-q[1]]+q+[q[-1]*2-q[-2]]; r=[]
    for i in range(1,len(q)-2):
        A,B,C,D=q[i-1:i+3]
        for k in range(n): t=k/n; r.append(.5*(2*B+(C-A)*t+(2*A-5*B+4*C-D)*t*t+(3*B-A-3*C+D)*t**3))
    return r if loop else r+[q[-2]]
def dome(c,r): return lambda x,y: c[2]+r[2]*math.sqrt(max(0,1-((x-c[0])/r[0])**2-((y-c[1])/r[1])**2))
def pen(p,pts,w,z,m=None,lift=.012):
    '''가운데가 굵고 끝이 가는 펜 선. z는 높이(수 또는 면의 식)'''
    c=curve([(x,y,0) for x,y in pts]); f=z if callable(z) else (lambda x,y:z); v=[];n=len(c)
    for i,a in enumerate(c):
        d=(c[min(n-1,i+1)]-c[max(0,i-1)]).normalized(); s=Vector((-d.y,d.x,0))*w/2*max(.12,math.sin(math.pi*i/(n-1)))**.6
        for b in(a+s,a-s): v.append((b.x,b.y,f(b.x,b.y)+lift))
    me=bpy.data.meshes.new('선'); me.from_pydata(v,[],[(2*i+1,2*i+3,2*i+2,2*i) for i in range(n-1)]); return make('선',me,m or flat(),p,0)
def patch(p,pts,z,m,lift=.010):
    '''면 위에 붙인 무늬'''
    c=curve([(x,y,0) for x,y in pts],8,True); f=z if callable(z) else (lambda x,y:z); g=sum(c,Vector())/len(c); v=[]
    K=6
    for k in range(1,K+1): v+=[(lambda b:(b.x,b.y,f(b.x,b.y)+lift))(g.lerp(a,k/K)) for a in c]
    n=len(c); F=[(k*n+i,k*n+(i+1)%n,(k+1)*n+(i+1)%n,(k+1)*n+i) for k in range(K-1) for i in range(n)]; v.append((g.x,g.y,f(g.x,g.y)+lift)); F+=[(len(v)-1,(i+1)%n,i) for i in range(n)]
    me=bpy.data.meshes.new('무늬'); me.from_pydata(v,[],F); o=make('무늬',me,m,p,0); me.calc_loop_triangles(); 
    if me.polygons[0].normal.z<0: me.flip_normals()
    return o
def disc(p,x,y,r,z,m,lift=.010): return patch(p,[(x+r*math.cos(a*math.pi/4),y+r*math.sin(a*math.pi/4)) for a in range(8)],z,m,lift)
def plate(p,pts,h,z=0,t=.03,line=LINE):
    '''날개처럼 납작한 판'''
    c=curve([(x,y,0) for x,y in pts],10,True); bm=bmesh.new(); f=bm.faces.new([bm.verts.new((a.x,a.y,z)) for a in c]); r=bmesh.ops.extrude_face_region(bm,geom=[f]); bmesh.ops.translate(bm,vec=(0,0,t),verts=[g for g in r['geom'] if isinstance(g,bmesh.types.BMVert)]); bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]); me=bpy.data.meshes.new('판'); bm.to_mesh(me); bm.free()
    o=make('판',me,mat(h),p,line); [setattr(q,'use_smooth',False) for q in me.polygons]; return o
def stick(p,pts,w,h='2E211C',z=-.02,line=LINE*.7):
    '''다리와 더듬이'''
    c=curve([(x,y,0) for x,y in pts],8); L=[];R=[]
    for i,a in enumerate(c): d=(c[min(len(c)-1,i+1)]-c[max(0,i-1)]).normalized(); s=Vector((-d.y,d.x,0))*w/2; L.append(a+s); R.append(a-s)
    ring=L+R[::-1]; bm=bmesh.new(); vs=[bm.verts.new((a.x,a.y,z)) for a in ring]; n=len(L); [bm.faces.new((vs[i],vs[i+1],vs[2*n-2-i],vs[2*n-1-i])) for i in range(n-1)]
    r=bmesh.ops.extrude_face_region(bm,geom=bm.faces[:]); bmesh.ops.translate(bm,vec=(0,0,w*.6),verts=[g for g in r['geom'] if isinstance(g,bmesh.types.BMVert)]); bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]); me=bpy.data.meshes.new('다리'); bm.to_mesh(me); bm.free(); return make('다리',me,mat(h),p,line)
def mirror(pts,s): return [(x*s,y) for x,y in pts]
def eyes(p,x,y,r,z):
    for s in(1,-1): disc(p,s*x,y,r,z,mat('FFFDF5',(1,1,1)),.02); disc(p,s*x*.94,y+r*.15,r*.62,z,flat(),.03); disc(p,s*x*.94+r*.2,y+r*.42,r*.22,z,mat('FFFDF5',(1,1,1)),.04)
def shelled(c,shell,spots,beetle,fly):
    '''딱딱한 등껍질이 둘로 갈라져 열리는 벌레 (무당벌레, 장수풍뎅이). fly 0이면 앉은 모습, 1이면 날개를 편 모습'''
    root=empty(None); r=(.44,.52,.30) if not beetle else (.38,.50,.30); C=(0,-.10,0); z=dome(C,r)
    for s in(1,-1):
        for pts in([(.25,.22),(.50,.34),(.60,.50)],[(.30,-.05),(.60,-.03),(.70,-.14)],[(.25,-.32),(.50,-.44),(.56,-.62)]): stick(root,mirror(pts,s),.075)
    if fly:
        ball(root,C,(r[0]*.72,r[1]*.92,.16),'4A3830')
        for y in(-.02,-.18,-.34): pen(root,[(-.2,y),(0,y-.03),(.2,y)],.025,dome(C,(r[0]*.72,r[1]*.92,.16)))
    for s in(1,-1):
        e=empty(root,(s*.10,.30,0)); e.rotation_euler=(0,s*math.radians(-28*fly),s*math.radians(62*fly)); k=empty(e,(-s*.10,-.30,0)); ball(k,C,r,shell,s)
        for x,y,q in spots: disc(k,s*x,y,q,z,flat())
        pen(k,mirror([(.22,.22),(.33,.08),(.36,-.08)],s) if s<0 else [(.30,-.30),(.24,-.42),(.14,-.52)],.035,z,mat('FFF6E0',(1,1,1)) if s<0 else None)
        if beetle: pen(k,mirror([(.10,.20),(.13,-.1),(.10,-.42)],s),.018,z); pen(k,mirror([(.21,.05),(.23,-.15),(.19,-.34)],s),.016,z)
        if fly:
            w=empty(root,(s*.08,.20,.02)); w.rotation_euler=(0,0,s*math.radians(10)); pts=mirror([(0,.02),(.45,.16),(.95,.10),(1.08,-.12),(.80,-.32),(.35,-.26)],s); plate(w,pts,'F3EFE2',-.05)
            pen(w,mirror([(.08,0),(.5,.05),(.98,-.02)],s),.022,-.018); pen(w,mirror([(.12,-.04),(.45,-.10),(.85,-.20)],s),.018,-.018)
    if not fly: pen(root,[(0,.36),(.004,0),(0,-.56)],.026,z)
    if beetle:
        T=(0,.42,.02); R=(.31,.20,.25); ball(root,T,R,shell); pen(root,[(-.2,.36),(0,.33),(.2,.36)],.02,dome(T,R)); ball(root,(0,.62,0),(.17,.13,.17),c); eyes(root,.125,.63,.055,dome((0,.62,0),(.19,.15,.17)))
        stick(root,[(0,.66),(0,.85),(0,1.0)],.10,c,.10,LINE); [stick(root,mirror([(0,.96),(.09,1.05),(.17,1.09)],s),.075,c,.10,LINE) for s in(1,-1)]
    else:
        H=(0,.45,0); R=(.27,.21,.22); ball(root,H,R,c); eyes(root,.125,.52,.085,dome(H,R)); [stick(root,mirror([(.10,.62),(.17,.74),(.27,.78)],s),.04) for s in(1,-1)]
    return root
def butterfly(fly):
    root=empty(None); 
    for s in(1,-1):
        w=empty(root); w.rotation_euler=(0,s*math.radians(-48 if fly else -6),0)
        lo=[(.03,-.02),(.38,-.06),(.60,-.26),(.52,-.54),(.30,-.62),(.10,-.36)]; up=[(.03,.12),(.30,.52),(.66,.66),(.78,.44),(.66,.10),(.34,-.06),(.04,-.02)]
        plate(w,mirror(lo,s),'D9762B',0); plate(w,mirror(up,s),'F09A36',.05)
        for tip,edge,z in(([(.40,.585),(.66,.66),(.78,.44),(.68,.14),(.61,.20),(.62,.42),(.55,.52)],0,.08),([(.57,-.18),(.60,-.26),(.52,-.54),(.30,-.62),(.30,-.54),(.45,-.46),(.51,-.28)],0,.03)): patch(w,mirror(tip,s),z,mat('3A2620'),.008)
        for x,y in((.68,.50),(.70,.34),(.66,.21)): disc(w,s*x,y,.028,.08,mat('FFF1D0',(1,1,1)),.02)
        for pts,q in(([(.08,.10),(.30,.30),(.54,.48)],.022),([(.10,.06),(.34,.16),(.60,.24)],.02),([(.10,.02),(.30,.02),(.48,.06)],.016)): pen(w,mirror(pts,s),q,.08)
        for pts in([(.10,-.12),(.28,-.22),(.46,-.32)],[(.09,-.18),(.20,-.34),(.32,-.48)]): pen(w,mirror(pts,s),.018,.03)
        stick(root,mirror([(.03,.36),(.12,.56),(.22,.66)],s),.03,z=.10)
    ball(root,(0,-.08,.06),(.065,.34,.09),'4A3028'); ball(root,(0,.30,.08),(.115,.115,.11),'4A3028'); eyes(root,.055,.345,.042,dome((0,.30,.08),(.115,.115,.11))); return root
KIND={'무당벌레':lambda f:shelled('332622','D9412F',[(.20,.10,.075),(.27,-.22,.085),(.10,-.40,.06)],False,f),
      '나비':butterfly,
      '장수풍뎅이':lambda f:shelled('6A3E22','8E5228',[],True,f)}
if __name__=='__main__':
    kind,out=sys.argv[-2:]; bpy.ops.wm.read_factory_settings(use_empty=True); cam,sun=setup(675,265); sun.rotation_euler=(math.radians(38),0,math.radians(40)); r=bpy.context.scene.render
    sun.rotation_euler=(math.radians(-38),math.radians(-30),0); cam.data.type='ORTHO'; cam.rotation_euler=(0,0,0)
    # 1. 주문서 위: 화면 1픽셀 = 0.01. 잘라 낸 자리는 x 725~1400, y 10~275
    at=lambda x,y:(x*.01,-y*.01,0); S=.60; bugs=[]
    def put(x,y,f,s=S,a=0): b=KIND[kind](f); b.location=at(x,y); b.scale=(s,)*3; b.rotation_euler=(0,0,math.radians(a)); bugs.append(b)
    put(919,150,0,.60,-6); k=1.0 if kind=='나비' else .92
    for i,x in enumerate((978,1033,1088,1143)): put(x,228+(3 if i%2 else -2),0,.60,(8,-10,5,-7)[i])
    put(1295,95,1,.72,35)
    cam.location=((725+337.5)*.01,-(10+132.5)*.01,8); cam.data.ortho_scale=6.75; r.resolution_percentage=200; shot(f'{out}/{kind}_ticket.png')
    for b in bugs:
        for o in b.children_recursive: o.hide_render=True
    # 2. 크게
    a,b=KIND[kind](0),KIND[kind](1); a.location=(-.85,0,0); b.location=(.95,-.05,0); cam.location=(0,.14 if kind=='장수풍뎅이' else .02,8); cam.data.ortho_scale=4.75; r.resolution_x,r.resolution_y=560,265; shot(f'{out}/{kind}_big.png')
