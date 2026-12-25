# 토끼와 거북이가 함께 쓰는 자세 잡기 도구. 각도로 적은 자세를 뼈에 입히고, 가장 낮은 곳을 바닥에 붙인다
import bpy, math, numpy as np
from mathutils import Matrix, Vector
# 자세의 칸: hips·spine 몸을 앞으로 숙인 각도, head (숙임, 왼쪽으로 돌림, 옆으로 갸웃),
# 다리와 팔은 (앞으로 든 각도, 바깥으로 벌린 각도). 아래가 0, 앞이 90, 위가 180, 뒤가 -90. foot은 발끝을 숙인 각도 (0이면 바닥에 납작)
# 팔다리 이름 끝에 L이나 R을 붙이면 그쪽만 다르게. fold는 등딱지에 목과 팔이 묻히지 않게 어깨를 앞으로 모으는 각도
BASE=dict(hips=0,spine=0,head=(0,0,0),yaw=0,thigh=(0,6),shin=(0,4),foot=0,arm=(20,35),fore=(35,20),fold=0,y=0,z=0,sway=0)
class Body:
    def __init__(s,rig,mesh):
        s.rig,s.mesh,s.pb=rig,mesh,rig.pose.bones; s.turtle='Shell' in s.pb
        P=np.array([v.co for v in mesh.data.vertices]); s.names=[g.name for g in mesh.vertex_groups]; s.part=np.array([max(v.groups,key=lambda g:g.weight).group for v in mesh.data.vertices])
    def up(s): bpy.context.view_layer.update()
    def turn(s,n,M):
        '''서 있을 때의 방향에서 M만큼 돌린다 (자리는 그대로)'''
        b=s.pb[n]; s.up(); b.matrix=Matrix.Translation(b.matrix.to_translation())@(M.to_3x3()@b.bone.matrix_local.to_3x3()).to_4x4(); s.up()
    def aim(s,n,child,d,twist=None):
        '''뼈가 child 쪽으로 뻗는 방향을 d로 돌린다'''
        r=s.pb[child].bone.head_local-s.pb[n].bone.head_local; s.turn(n,r.rotation_difference(d).to_matrix())
    def points(s):
        e=s.mesh.evaluated_get(bpy.context.evaluated_depsgraph_get()); a=np.empty(len(e.data.vertices)*3,'f'); e.data.vertices.foreach_get('co',a); return a.reshape(-1,3)[:len(s.part)]     # 뒤쪽 절반은 미리보기의 외곽선
    def pose(s,p,floor=None):
        p={**BASE,**p}; pb=s.pb; rx=lambda a,ax='X': Matrix.Rotation(math.radians(a),4,ax)
        for b in pb: b.rotation_mode='QUATERNION'; b.matrix_basis.identity()
        s.up(); T=rx(p['yaw'],'Z'); side=rx(p['sway'],'Y')
        s.turn('Hips',T@side@rx(p['hips'])); s.turn('Spine1',T@side@rx(p['spine'])); h=p['head']
        s.turn('Neck',T@side@rx(h[1]*.3,'Z')@rx((p['spine']+h[0])/2)); s.turn('Head',T@rx(h[1],'Z')@rx(h[2],'Y')@rx(h[0]))
        for k,n in((1,'Left'),(-1,'Right')):
            g=lambda q: p.get(q+n[0],p[q])
            def d(q): a,w=map(math.radians,g(q)); return T.to_3x3()@Vector((k*math.sin(w),-math.sin(a)*math.cos(w),-math.cos(a)*math.cos(w)))
            s.turn(n+'Shoulder',T@rx(-k*g('fold'),'Z'))
            s.aim(n+'Arm',n+'ForeArm',d('arm')); s.aim(n+'ForeArm',n+'Hand',d('fore')); s.aim(n+'Hand',n+'Hand',d('fore')) if 0 else None
            s.aim(n+'UpLeg',n+'Leg',d('thigh')); s.aim(n+'Leg',n+'Foot',d('shin')); s.turn(n+'Foot',T@rx(k*g('shin')[1]*.6,'Z')@rx(g('foot')))
        if s.turtle: b=pb['Spine1']; pb['Shell'].matrix=b.matrix@b.bone.matrix_local.inverted()@pb['Shell'].bone.matrix_local; s.up()
        dz=-float(s.points()[:,2].min()) if floor is None else floor
        r=pb['Root']; L=r.bone.matrix_local; r.matrix_basis=L.inverted()@Matrix.Translation((0,p['y'],dz+p['z']))@L; s.up(); return dz
    def lows(s):
        z=s.points()[:,2]; return {n:round(float(z[s.part==i].min()),3) for i,n in enumerate(s.names) if (s.part==i).any()}
