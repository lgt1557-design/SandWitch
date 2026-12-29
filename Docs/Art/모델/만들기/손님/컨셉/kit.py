# 손님 컨셉용 부품: 토끼(또는 주인공)의 몸과 뼈대를 그대로 쓰고 머리·옷·소품만 바꿔 끼운다. 시안 전용이라 게임 모델은 아니다
import os,sys,math,bmesh
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,os.path.join(HERE,'..','..','토끼거북이_앉기'))
from stage import *
from poser import Body
INK=.006
def hx(h): f=lambda c:c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4; return tuple(f(int(h[i:i+2],16)/255) for i in(0,2,4))
def mat(h):
    return bpy.data.materials.get('c'+h) or emit('c'+h,hx(h))
def link(o): bpy.context.scene.collection.objects.link(o); return o
def smooth(P,R,n=5):
    Q=[];S=[]; g=lambda i: P[max(0,min(len(P)-1,i))]
    for i in range(len(P)-1):
        a,b,c,d=g(i-1),g(i),g(i+1),g(i+2)
        for j in range(n):
            t=j/n; Q.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)); S.append(R[i]+(R[i+1]-R[i])*t)
    return Q+[P[-1]],S+[R[-1]]
def dominant(o): return [o.vertex_groups[max(v.groups,key=lambda g:g.weight).group].name for v in o.data.vertices]

class Guest:
    '''kind: small(토끼 몸) / tall(주인공 몸). skin: 몸 색, scale: 게임에서의 배율'''
    def __init__(s,kind,skin,scale,wide=1,hands=None,feet=None):
        s.kind,s.scale=kind,scale; old=set(bpy.data.objects); old_a=set(bpy.data.actions)
        bpy.ops.import_scene.fbx(filepath=CHAR+('/Hare/Char_Hare.fbx' if kind=='small' else '/Hero/Char_Hero_Day.fbx'))
        new=[o for o in bpy.data.objects if o not in old]; s.rig=next(o for o in new if o.type=='ARMATURE'); s.rig.animation_data_clear()
        for b in s.rig.data.bones: b.name=b.name.replace('mixamorig:','')
        for b in s.rig.pose.bones: b.matrix_basis.identity()
        get=lambda n: next((o for o in new if n in o.name and o.type=='MESH'),None)
        s.body=get('Char_Hare') or get('Hero_Body'); s.extra=[]
        for o in new:
            for g in o.vertex_groups: g.name=g.name.replace('mixamorig:','')
        if kind=='tall':
            bpy.context.view_layer.objects.active=s.rig; bpy.ops.object.mode_set(mode='EDIT'); e=s.rig.data.edit_bones; r=e.new('Root'); r.head=(0,0,.5); r.tail=(0,0,.6); e['Hips'].parent=r; bpy.ops.object.mode_set(mode='OBJECT')
            for n in('Head.','Head','Apron','Bandana'):
                o=get(n)
                if o and o is not s.body: new.remove(o); bpy.data.objects.remove(o)
            s.shirt,s.pants,s.shoes=get('Shirt'),get('Pants'),get('Shoes'); s.H=(0,-.02,1.53,.150,.165,.190)
        else:
            d=dominant(s.body); P=[v.co.copy() for v in s.body.data.vertices]; bm=bmesh.new(); bm.from_mesh(s.body.data); bm.verts.ensure_lookup_table()
            bmesh.ops.delete(bm,geom=[bm.verts[i] for i,n in enumerate(d) if n=='Head' and P[i].z>.478],context='VERTS'); bm.to_mesh(s.body.data); bm.free(); s.H=(0,-.055,.648,.205,.175,.185)
        s.paint(s.body,skin); s.skin=skin; s.wide=wide
        if hands: s.wear(hands,0.004,x0=.20 if kind=='small' else .5)
        if feet: s.wear(feet,.004,z1=.075)
        s.ell((0,0,0),(1,1,1),skin,head=True)
    def paint(s,o,h):
        o.data.materials.clear(); o.data.materials.append(mat(h))
        for p in o.data.polygons: p.material_index=0
        outline(o,INK/s.scale)
    def bind(s,o,w):
        '''w: 뼈 이름, 또는 점마다 {뼈:무게}를 돌려주는 함수'''
        n=len(o.data.vertices)
        for i,v in enumerate(o.data.vertices):
            for b,k in ({w:1} if isinstance(w,str) else w(v.co)).items():
                (o.vertex_groups.get(b) or o.vertex_groups.new(name=b)).add([i],k,'REPLACE')
        o.parent=s.rig; m=o.modifiers.new('a','ARMATURE'); m.object=s.rig
        if o.modifiers[0].name!='a': o.modifiers.move(len(o.modifiers)-1,0)
        s.extra.append(o); return o
    def mesh(s,bm,h,bone,smooth=True):
        me=bpy.data.meshes.new('p'); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); o=link(bpy.data.objects.new('p',me))
        for p in me.polygons: p.use_smooth=smooth
        s.paint(o,h); return s.bind(o,bone)
    def h(s,p):   # 머리 좌표(-1~1) → 몸 좌표
        c=s.H; return Vector((c[0]+p[0]*c[3],c[1]+p[1]*c[4],c[2]+p[2]*c[5]))
    def ell(s,c,r,h,bone='Head',head=False,rot=(0,0,0),cut=None):
        '''둥근 덩어리. head면 c와 r이 머리 좌표. cut=(축 방향, 자리)이면 그쪽을 잘라 낸다'''
        if head: c=s.h(c); r=[r[i]*s.H[3+i] for i in range(3)]
        bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=28,v_segments=18,radius=1)
        if cut: bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=Vector(cut[0])*cut[1],plane_no=cut[0],clear_outer=True)
        M=Matrix.Translation(c)@Matrix.Rotation(math.radians(rot[2]),4,'Z')@Matrix.Rotation(math.radians(rot[1]),4,'Y')@Matrix.Rotation(math.radians(rot[0]),4,'X')@Matrix.Diagonal((*r,1)); bm.transform(M); return s.mesh(bm,h,bone)
    def lathe(s,prof,c,h,bone='Head',head=False,rot=(0,0,0),flat=1):
        '''옆모습 [(반지름,높이)]을 돌려 만든 모양'''
        k=s.H[3] if head else 1; c=s.h(c) if head else Vector(c); bm=bmesh.new(); N=32; R=[]
        for r,z in prof: R.append([bm.verts.new((max(r,1e-4)*k*math.cos(a*2*math.pi/N),max(r,1e-4)*k*flat*math.sin(a*2*math.pi/N),z*(s.H[5]*1.1 if head else 1))) for a in range(N)])
        for a,b in zip(R,R[1:]):
            for i in range(N): bm.faces.new((a[i],a[(i+1)%N],b[(i+1)%N],b[i]))
        bm.transform(Matrix.Translation(c)@Matrix.Rotation(math.radians(rot[2]),4,'Z')@Matrix.Rotation(math.radians(rot[1]),4,'Y')@Matrix.Rotation(math.radians(rot[0]),4,'X')); return s.mesh(bm,h,bone)
    def tube(s,pts,rad,h,bone='Head',head=False):
        '''점들을 잇는 굵기 있는 줄'''
        P=[s.h(p) if head else Vector(p) for p in pts]; rad=[r*(s.H[3] if head else 1) for r in(rad if isinstance(rad,(list,tuple)) else [rad]*len(P))]; bm=bmesh.new(); N=14; R=[]; q=None
        if len(P)>2: P,rad=smooth(P,rad)
        for i,p in enumerate(P):
            t=(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized(); q=t.to_track_quat('Z','X').to_matrix() if q is None else (q@Vector((0,0,1))).rotation_difference(t).to_matrix()@q; R.append([bm.verts.new(p+q@Vector((math.cos(a*2*math.pi/N),math.sin(a*2*math.pi/N),0))*rad[i]) for a in range(N)])
        for a,b in zip(R,R[1:]):
            for i in range(N): bm.faces.new((a[i],a[(i+1)%N],b[(i+1)%N],b[i]))
        bm.faces.new(R[0]); bm.faces.new(R[-1]); return s.mesh(bm,h,bone)
    def ring(s,c,r,t,h,head=True,rot=0):
        c=s.h(c); k=s.H[3]; a=math.radians(rot); pts=[c+Matrix.Rotation(a,3,'Z')@Vector((r*k*math.cos(i*math.pi/12),0,r*k*math.sin(i*math.pi/12))) for i in range(25)]; return s.tube(pts,t*k,h)
    def wear(s,h,off,z0=-9,z1=9,x1=9,x0=0,front=None,src=None,drape=0):
        '''몸에서 한 부분을 떠서 조금 부풀린 옷. 무게도 같이 따라온다. x1은 소매 길이, x0은 그 바깥만(손), front는 앞을 여는 너비'''
        a=src or s.body; me=a.data.copy(); o=link(bpy.data.objects.new('cloth',me))
        for g in a.vertex_groups: o.vertex_groups.new(name=g.name)
        bm=bmesh.new(); bm.from_mesh(me); G=lambda: bm.verts[:]+bm.edges[:]+bm.faces[:]
        for co,no in(((0,0,z0),(0,0,-1)),((0,0,z1),(0,0,1)),((x1,0,0),(1,0,0)),((-x1,0,0),(-1,0,0))):
            if max(map(abs,co))<8: bmesh.ops.bisect_plane(bm,geom=G(),plane_co=co,plane_no=no,clear_outer=True)
        if x0:
            for k in(1,-1): bmesh.ops.bisect_plane(bm,geom=G(),plane_co=(k*x0,0,0),plane_no=(1,0,0))
            bmesh.ops.delete(bm,geom=[f for f in bm.faces if abs(f.calc_center_median().x)<x0],context='FACES')
        if front:
            for k in(1,-1): bmesh.ops.bisect_plane(bm,geom=G(),plane_co=(k*front,0,0),plane_no=(1,0,0))
            bmesh.ops.delete(bm,geom=[f for f in bm.faces if abs(f.calc_center_median().x)<front and f.normal.y<.2],context='FACES')
        bm.normal_update()
        for v in bm.verts:
            v.co+=v.normal*off
            if drape and v.co.z<z0+.12: v.co.xy*=1+drape*(z0+.12-v.co.z)/.12
        bm.to_mesh(me); bm.free(); s.paint(o,h); q=o.modifiers[0]; q.use_rim=True; q.material_offset_rim=len(me.materials)-1; o.parent=s.rig; m=o.modifiers.new('a','ARMATURE'); m.object=s.rig; o.modifiers.move(1,0); s.extra.append(o); return o
    def skirt(s,h,top,bot,r0,r1):
        n=8; z=lambda i: top+(bot-top)*i/n
        def w(v):
            t=min(1,max(0,(top-v.z)/(top-bot)*1.6)); l=min(1,max(0,.5+v.x/(r1*.9))); return {'Hips':1-t,'LeftUpLeg':t*l,'RightUpLeg':t*(1-l)}
        return s.lathe([(r0+(r1-r0)*(i/n)**.8,z(i)) for i in range(n+1)]+[(.02,bot+.02)],(0,s.H[1]+(.0 if s.kind=='tall' else .012),0),h,w,flat=.92)
    # ---- 얼굴 ----
    def face(s,brow='241711',iris='2B1A12',eye=.115,z=-.08,x=.40,nose=None,mouth=True,angry=False,white=True):
        k=.19/.205 if s.kind=='small' else .8
        for d in(1,-1):
            q=lambda px,pz: -math.sqrt(max(0,1-px*px-pz*pz))
            y=q(x,z)
            if white: s.ell((d*x,y+.03,z),(eye*1.35*k,.06,eye*1.75*k),'FFFDF8',head=True,rot=(0,0,d*22))
            s.ell((d*(x-.01),y-.015,z-.01),(eye*k,.06,eye*1.45*k),iris,head=True,rot=(0,0,d*22)); s.ell((d*x+.03,y-.075,z+.07),(eye*.33*k,.02,eye*.4*k),'FFFFFF',head=True)
            zb=z+.33; a,b=(-.10,.10) if angry else (.02,.02); s.tube([(d*(x-.17),q(x-.17,zb+a)-.02,zb+a),(d*x,q(x,zb+.05)-.02,zb+.04+(a+b)/2),(d*(x+.17),q(x+.17,zb+b)-.02,zb+b)],.028,brow,head=True)
        if nose: s.ell((0,q(0,-.28)-.05,-.28),(.09,.08,.06),nose,head=True)
        if mouth:
            c=-.10 if angry else .07; s.tube([(x,q(x,-.5)-.015,-.55+c*(x/.16)**2*(1 if not angry else 1)+(0 if not angry else .08)) for x in(-.16,-.1,-.05,0,.05,.1,.16)],.02,'241711',head=True)
    def ears(s,h,inner,c,r,rot,muzzle=None):
        for d in(1,-1): s.ell((d*c[0],c[1],c[2]),r,h,head=True,rot=(rot[0],d*rot[1],0)); s.ell((d*c[0],c[1]-r[1]*.75,c[2]-.02),(r[0]*.6,r[1]*.5,r[2]*.68),inner,head=True,rot=(rot[0],d*rot[1],0))
    def hair(s,h,back=.35,fringe=.42,thick=1.09):
        '''머리통을 덮는 단발: 앞은 이마에서, 뒤는 목까지'''
        c=s.H; bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=40,v_segments=26,radius=1); L=[]
        for f in bm.faces:
            m=f.calc_center_median(); fr=max(0,min(1,(-m.y+.05)/.5)); lim=(-back)*(1-fr)+fringe*fr
            if m.z<lim: L.append(f)
        bmesh.ops.delete(bm,geom=L,context='FACES'); bm.transform(Matrix.Translation(c[:3])@Matrix.Diagonal((c[3]*thick,c[4]*thick,c[5]*thick,1))); return s.mesh(bm,h,'Head')
    def hold(s,make,pose):
        '''서 있는 자세에서 오른손에 쥔 것처럼 만든 뒤 손뼈에 붙인다. make(손 자리)'''
        s.pose(pose); s.rig.scale=(1,1,1); bpy.context.view_layer.update(); b=s.rig.pose.bones['RightHand']; M=b.matrix@b.bone.matrix_local.inverted(); n=len(s.extra); make(b.matrix.to_translation())
        for o in s.extra[n:]: o.data.transform(M.inverted()); s.held=getattr(s,'held',[])+[o]
    # ---- 자세 ----
    def pose(s,p,at=(0,0),turn=0,seat=None):
        b=Body(s.rig,s.body); hip=s.rig.data.bones['Hips'].head_local.z; low=.175 if s.kind=='small' else .80
        b.pose(p,None if seat is None else seat/s.scale-low); s.rig.scale=(s.scale*s.wide,s.scale*s.wide if s.wide<1 else s.scale,s.scale); s.rig.location=(*at,0); s.rig.rotation_mode='XYZ'; s.rig.rotation_euler=(0,0,math.radians(turn)); return s
    def all(s): return [s.body]+s.extra+([s.shirt,s.pants,s.shoes] if s.kind=='tall' else [])

STAND=dict(head=(-16,0,0),arm=(4,24),fore=(18,10)); WALK=dict(spine=4,head=(-18,0,0),thighL=(30,5),shinL=(6,3),footL=-18,thighR=(-20,5),shinR=(-48,3),footR=35,armL=(-26,24),foreL=(2,14),armR=(30,22),foreR=(60,6))
SIT=dict(head=(-16,0,0),thigh=(84,12),shin=(4,8),arm=(40,18),fore=(78,-12)); EAT=dict(spine=2,head=(-12,0,0),thigh=(84,12),shin=(4,8),arm=(82,20),fore=(122,-26)); ANGRY=dict(spine=6,head=(-12,0,0),thigh=(0,10),arm=(-10,64),fore=(20,-34))
