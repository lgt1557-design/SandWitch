# 불량배 역할 소품(라인업 4번 그림 기준)을 Blender로 직접 만든다. Props 컬렉션에 넣고, 이름은 Prop_Thug_*.
#  방패: 둥근 나무 방패 + 짧은 몽둥이 + 쇠모자 / 근접A: 못 박힌 몽둥이 + 손목 가죽 / 근접B: 단검 + 가죽 조끼
#  활: 짧은 활 + 화살통(화살 5개) + 두건 깃털
# 조끼·어깨끈은 사용자 결정(2026-12-18)으로 뺌: VEST, STRAP = False
# 위치는 Char_Thug_Body_Low의 T자세 기준(앞이 -y, 캐릭터 오른손이 -x). 무기는 나중에 손뼈에 붙인다.
# 각 오브젝트에 role 속성(shield/meleeA/meleeB/bow). 질감은 아직 단색.
# 실행: blender -b 불량배.blend -P t4_props.py
import bpy, bmesh, math
VEST, STRAP = False, False
from mathutils import Vector, Matrix
sc = bpy.context.scene
col = bpy.data.collections.get('Props') or bpy.data.collections.new('Props')
if col.name not in sc.collection.children: sc.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o)
BODY = bpy.data.objects['Char_Thug_Body_Low']

def mat(n, c, r=.7, m=0.):
    x = bpy.data.materials.get(n) or bpy.data.materials.new(n); x.use_nodes = True
    b = x.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = m
    return x
WOOD = mat('M_Prop_Wood', (.12, .055, .02)); WOODD = mat('M_Prop_WoodDark', (.04, .018, .007))  # 선형 색값(화면에서는 더 밝게 보임)
IRON = mat('M_Prop_Iron', (.16, .16, .17), .5, .8); LEATH = mat('M_Prop_Leather', (.075, .032, .012), .65)
LEATHL = mat('M_Prop_LeatherLight', (.16, .075, .03), .7); FEATH = mat('M_Prop_Feather', (.32, .21, .11), .8)
STR = mat('M_Prop_String', (.55, .50, .38), .8); BLADE = mat('M_Prop_Blade', (.35, .34, .33), .35, .9)

def new(name, bm, m, role, smooth=True):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    if smooth: me.shade_smooth()
    o = bpy.data.objects.new(name, me); col.objects.link(o); o['role'] = role
    if isinstance(m, list):
        for x in m: me.materials.append(x)
    else: me.materials.append(m)
    return o
def prim(fn, M=Matrix(), mi=0, **k):
    bm = bmesh.new(); r = fn(bm, **k); bmesh.ops.transform(bm, matrix=M, verts=bm.verts)
    for f in bm.faces: f.material_index = mi
    return bm
def join(bms):
    out = bmesh.new()
    for b in bms:
        me = bpy.data.meshes.new('t'); b.to_mesh(me); b.free(); out.from_mesh(me); bpy.data.meshes.remove(me)
    return out
def cyl(bm, r1, r2, d, seg=10, cap=True): bmesh.ops.create_cone(bm, cap_ends=cap, segments=seg, radius1=r1, radius2=r2, depth=d)
def sph(bm, r, u=8, v=6): bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=r)
def tor(bm, R, r, seg=24, s2=6):
    vs = []
    for i in range(seg):
        a = 2*math.pi*i/seg
        for j in range(s2):
            b = 2*math.pi*j/s2; vs.append(bm.verts.new(((R+r*math.cos(b))*math.cos(a), (R+r*math.cos(b))*math.sin(a), r*math.sin(b))))
    for i in range(seg):
        for j in range(s2):
            a, b = i*s2+j, i*s2+(j+1) % s2; c, d = ((i+1) % seg)*s2+(j+1) % s2, ((i+1) % seg)*s2+j
            bm.faces.new((vs[a], vs[b], vs[c], vs[d]))
def box(bm, sx, sy, sz): bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
T = Matrix.Translation; R = lambda a, ax: Matrix.Rotation(math.radians(a), 4, ax); S = lambda x, y, z: Matrix.Diagonal((x, y, z, 1))

RH = Vector((-.74, .04, 1.13)); LH = Vector((.74, .04, 1.13))   # 손바닥 아래(T자세)

# ---------- 방패 ----------
def shield():
    P = T((.50, -.10, 1.16))@R(90, 'X')      # 왼팔 앞, 앞을 향함
    parts = [prim(cyl, P, 0, r1=.30, r2=.30, d=.035, seg=28)]
    for k in (-.15, -.05, .05, .15):         # 판자 틈
        parts.append(prim(box, P@T((k, 0, .019)), 1, sx=.008, sy=.56*math.sqrt(max(0, 1-(k/.3)**2)), sz=.004))
    parts.append(prim(tor, P, 2, R=.30, r=.02, seg=32, s2=6))
    parts.append(prim(sph, P@T((0, 0, .02))@S(1, 1, .55), 2, r=.075, u=12, v=8))
    for i in range(12):
        a = 2*math.pi*i/12; parts.append(prim(sph, P@T((.27*math.cos(a), .27*math.sin(a), .022)), 2, r=.012, u=6, v=4))
    new('Prop_Thug_Shield', join(parts), [WOOD, WOODD, IRON], 'shield')
    # 짧은 몽둥이 (오른손, 앞으로)
    P = T(RH+Vector((0, -.12, -.03)))@R(90, 'X')
    b = join([prim(cyl, P, 0, r1=.022, r2=.045, d=.46, seg=10), prim(sph, P@T((0, 0, .23))@S(1, 1, .6), 0, r=.045)])
    new('Prop_Thug_Club', b, WOOD, 'shield')
    # 쇠모자: 둥근 머리 + 넓은 챙 + 테두리 징
    C = Vector((.01, .045, 1.62))   # 두건 뒤쪽 뾰족한 끝(y .27)을 덮도록 뒤로 옮기고 앞뒤로 늘림
    bm = bmesh.new(); sph(bm, .205, 20, 12); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -.01], context='VERTS')
    bmesh.ops.transform(bm, matrix=T(C)@S(1.02, 1.24, .95), verts=bm.verts); bmesh.ops.solidify(bm, geom=bm.faces, thickness=.008)
    for f in bm.faces: f.material_index = 0
    brim = prim(cyl, T(C+Vector((0, 0, -.005))), 0, r1=.235, r2=.21, d=.03, seg=28, cap=False); bmesh.ops.solidify(brim, geom=brim.faces, thickness=.006)
    bmesh.ops.scale(brim, vec=(1.02, 1.22, 1), verts=brim.verts, space=T(-C))
    parts = [bm, brim, prim(tor, T(C+Vector((0, 0, .015)))@S(1.02, 1.24, 1), 0, R=.205, r=.008, seg=28, s2=4)]
    for i in range(10):
        a = 2*math.pi*i/10; parts.append(prim(sph, T(C+Vector((.205*math.cos(a), .254*math.sin(a), .03))), 0, r=.009, u=6, v=4))
    new('Prop_Thug_Helmet', join(parts), IRON, 'shield')

# ---------- 근접 A: 못 박힌 몽둥이 + 손목 가죽 ----------
def melee_a():
    P = T(RH+Vector((0, -.18, -.03)))@R(90, 'X')
    parts = [prim(cyl, P, 0, r1=.024, r2=.062, d=.68, seg=10), prim(sph, P@T((0, 0, .34))@S(1, 1, .5), 0, r=.062, u=10, v=6)]
    for i in range(10):
        a = 2*math.pi*(i/5) + (i >= 5)*.6; h = .14+.11*(i >= 5)
        rr = .024+(.062-.024)*((h+.34)/.68)
        d = Vector((math.cos(a), math.sin(a), 0))
        parts.append(prim(cyl, P@T(d*(rr+.015)+Vector((0, 0, h)))@d.to_track_quat('Z', 'Y').to_matrix().to_4x4(), 1, r1=.009, r2=0, d=.04, seg=6))
    new('Prop_Thug_SpikedClub', join(parts), [WOOD, IRON], 'meleeA')
    for sgn, nm in ((-1, 'R'), (1, 'L')):
        C = Vector((sgn*.585, .043, 1.171)); parts = []
        for k, dx in enumerate((-.035, -.012, .012, .035)):
            parts.append(prim(cyl, T(C+Vector((sgn*dx, 0, 0)))@R(90, 'Y')@S(.046/.05, 1.22, 1), k % 2, r1=.05, r2=.05, d=.026, seg=12, cap=False))
        bm = join(parts); bmesh.ops.solidify(bm, geom=bm.faces, thickness=.006)
        new('Prop_Thug_Wrap_'+nm, bm, [LEATH, LEATHL], 'meleeA')

# ---------- 근접 B: 단검 + 가죽 조끼 ----------
def melee_b():
    P = T(RH+Vector((0, -.05, -.03)))@R(90, 'X')
    bl = bmesh.new()
    pts = [(-.018, 0), (.018, 0), (.020, .08), (.016, .17), (.002, .25), (-.010, .20), (-.016, .10)]
    vs = [bl.verts.new((x, -.004, y)) for x, y in pts]+[bl.verts.new((x, .004, y)) for x, y in pts]
    n = len(pts); bl.faces.new(vs[:n]); bl.faces.new(vs[n:][::-1])
    for i in range(n): bl.faces.new((vs[i], vs[(i+1) % n], vs[n+(i+1) % n], vs[n+i]))
    bmesh.ops.transform(bl, matrix=P@T((0, 0, .06))@R(90, 'Z'), verts=bl.verts)
    for f in bl.faces: f.material_index = 1
    parts = [bl, prim(box, P@T((0, 0, .055)), 2, sx=.09, sy=.022, sz=.016), prim(cyl, P@T((0, 0, -.01)), 0, r1=.016, r2=.016, d=.12, seg=8),
             prim(sph, P@T((0, 0, -.075)), 2, r=.02, u=8, v=5)]
    new('Prop_Thug_Dagger', join(parts), [LEATH, BLADE, IRON], 'meleeB', smooth=False)
    if not VEST: return
    # 조끼: 몸통을 감싸는 원통을 몸 겉면에 붙이고(shrinkwrap) 두께를 준다. 앞은 목도리 아래부터, 가운데는 벌어짐
    #  (몸 겉면을 직접 떠서 밀면 줄인 몸의 거친 면 때문에 가시가 튀어나와서 이 방식으로 바꿈)
    bm = bmesh.new(); NS, NZ = 32, 10; z0, z1 = .84, 1.33; grid = []
    for j in range(NZ+1):
        z = z0+(z1-z0)*j/NZ; row = []
        for i in range(NS):
            a = 2*math.pi*i/NS; row.append(bm.verts.new((.26*math.sin(a), .03-.22*math.cos(a), z)))
        grid.append(row)
    for j in range(NZ):
        for i in range(NS):
            a = 2*math.pi*(i+.5)/NS; x, y = .26*math.sin(a), -.22*math.cos(a); z = z0+(z1-z0)*(j+.5)/NZ
            if y < 0 and abs(x) < .06: continue                       # 앞 가운데 벌어짐
            if y < 0 and z > 1.22: continue                             # 앞은 목도리 아래
            if abs(x) > .2 and z > 1.10: continue                       # 팔 구멍
            bm.faces.new((grid[j][i], grid[j][(i+1) % NS], grid[j+1][(i+1) % NS], grid[j+1][i]))
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    o = new('Prop_Thug_Vest', bm, LEATH, 'meleeB')
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    sb = o.modifiers.new('잘게', 'SUBSURF'); sb.levels = 1; sb.subdivision_type = 'SIMPLE'
    m = o.modifiers.new('붙이기', 'SHRINKWRAP'); m.target = BODY; m.offset = .014; m.wrap_method = 'NEAREST_SURFACEPOINT'
    sm = o.modifiers.new('고르게', 'SMOOTH'); sm.iterations = 4; sm.factor = .6
    m2 = o.modifiers.new('붙이기2', 'SHRINKWRAP'); m2.target = BODY; m2.offset = .014; m2.wrap_method = 'NEAREST_SURFACEPOINT'; m2.wrap_mode = 'OUTSIDE_SURFACE'
    so = o.modifiers.new('두께', 'SOLIDIFY'); so.thickness = .007; so.offset = 1
    for md in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=md.name)
    o.select_set(False)
    # 앞 여밈 끈 4줄
    parts = []
    for z in (.92, 1.0, 1.08, 1.16):
        parts.append(prim(cyl, T((0, -.135+(z-.92)*.05, z))@R(90, 'Y'), 0, r1=.005, r2=.005, d=.13, seg=6))
    new('Prop_Thug_VestLace', join(parts), LEATHL, 'meleeB')

# ---------- 활: 활 + 화살통 + 어깨끈 + 깃털 ----------
def bow():
    cu = bpy.data.curves.new('bow', 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = .014; cu.bevel_resolution = 2; cu.resolution_u = 6
    sp = cu.splines.new('BEZIER'); pts = [(0, .06, -.46), (0, -.07, -.20), (0, -.02, 0), (0, -.07, .20), (0, .06, .46)]
    sp.bezier_points.add(len(pts)-1)
    for bp, p in zip(sp.bezier_points, pts): bp.co = p; bp.handle_left_type = bp.handle_right_type = 'AUTO'
    sp.bezier_points[2].radius = 1.4; sp.bezier_points[0].radius = sp.bezier_points[-1].radius = .6
    o = bpy.data.objects.new('Prop_Thug_Bow', cu); col.objects.link(o); o.location = LH+Vector((0, -.02, -.03)); o.data.materials.append(WOOD)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.convert(target='MESH'); o.select_set(False); o['role'] = 'bow'
    bm = bmesh.new(); bm.from_mesh(o.data)
    s = prim(cyl, T((0, .06, 0))@R(0, 'X'), 1, r1=.0025, r2=.0025, d=.92, seg=5); grip = prim(cyl, T((0, -.02, 0)), 2, r1=.024, r2=.024, d=.11, seg=10)
    me = bpy.data.meshes.new('t')
    for b in (s, grip): b.to_mesh(me); bm.from_mesh(me); b.free()
    bpy.data.meshes.remove(me); bm.to_mesh(o.data); bm.free(); o.data.materials.append(STR); o.data.materials.append(LEATH)
    # 화살통: 등 뒤, 위가 왼쪽 어깨(+x) 쪽
    Q = T((.07, .24, 1.12))@R(-22, 'Y')@R(-8, 'X')
    q = prim(cyl, Q, 0, r1=.055, r2=.065, d=.46, seg=12, cap=False); bmesh.ops.solidify(q, geom=q.faces, thickness=.006)
    parts = [q, prim(cyl, Q@T((0, 0, -.23)), 0, r1=.055, r2=.055, d=.01, seg=12), prim(tor, Q@T((0, 0, .2)), 1, R=.066, r=.007, seg=16, s2=4),
             prim(tor, Q@T((0, 0, -.18)), 1, R=.058, r=.007, seg=16, s2=4)]
    for i, (dx, dy, h) in enumerate(((-.02, -.02, .30), (.02, -.015, .33), (0, .02, .28), (-.025, .022, .26), (.028, .018, .31))):
        A = Q@T((dx, dy, h))
        parts.append(prim(cyl, A@T((0, 0, -.2)), 2, r1=.0045, r2=.0045, d=.5, seg=5))
        for a in (0, 120, 240):
            f = bmesh.new(); vs = [f.verts.new(p) for p in ((0, 0, -.02), (.022, 0, -.005), (.018, 0, .06), (0, 0, .07))]; f.faces.new(vs)
            bmesh.ops.transform(f, matrix=A@R(a, 'Z'), verts=f.verts)
            for ff in f.faces: ff.material_index = 3
            parts.append(f)
    new('Prop_Thug_Quiver', join(parts), [LEATH, LEATHL, WOOD, FEATH], 'bow')
    if STRAP: strap()
    feather()
def strap():
    # 어깨끈: 왼쪽 어깨에서 오른쪽 허리로, 몸 겉면에 붙임
    cu = bpy.data.curves.new('strap', 'CURVE'); cu.dimensions = '3D'; cu.extrude = .016; cu.bevel_depth = .004; cu.resolution_u = 12
    sp = cu.splines.new('POLY'); N = 48; sp.points.add(N-1)
    for i in range(N):
        a = 2*math.pi*i/N; p = Matrix.Rotation(math.radians(-38), 3, 'Y')@Vector((.27*math.cos(a), .22*math.sin(a), 0))
        sp.points[i].co = (*(p+Vector((0, .03, 1.08))), 1)
    sp.use_cyclic_u = True
    o = bpy.data.objects.new('Prop_Thug_Strap', cu); col.objects.link(o); o.data.materials.append(LEATH)
    m = o.modifiers.new('붙이기', 'SHRINKWRAP'); m.target = BODY; m.offset = .012; m.wrap_mode = 'OUTSIDE_SURFACE'
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.convert(target='MESH'); o.select_set(False); o['role'] = 'bow'
def feather():
    # 깃털: 두건 왼쪽에 꽂음
    f = bmesh.new(); L = .26; side = []
    for i in range(9):
        t = i/8; w = .035*math.sin(math.pi*min(1, t*1.15))**.8
        side.append((f.verts.new((-w, 0, t*L)), f.verts.new((0, .004, t*L)), f.verts.new((w, 0, t*L))))
    for i in range(8):
        for k in range(2): f.faces.new((side[i][k], side[i][k+1], side[i+1][k+1], side[i+1][k]))
    bmesh.ops.transform(f, matrix=T((.13, .06, 1.66))@R(-25, 'Y')@R(-30, 'X'), verts=f.verts)
    new('Prop_Thug_Feather', f, FEATH, 'bow')

shield(); melee_a(); melee_b(); bow()
tot = {}
dg = bpy.context.evaluated_depsgraph_get()
for o in col.objects:
    o.data.calc_loop_triangles(); tot[o['role']] = tot.get(o['role'], 0)+len(o.data.loop_triangles); print('OBJ', o.name, len(o.data.loop_triangles))
print('ROLE_TRIS', tot)
bpy.ops.wm.save_mainfile()
