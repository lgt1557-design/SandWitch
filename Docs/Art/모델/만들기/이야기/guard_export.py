# 고른 경비대(2027-01-01, B 가슴 갑옷)를 게임용 파일로 저장한다. 저장소 맨 위에서: blender -b --factory-startup -P guard_export.py -- [Assets/_Project/Art 대신 둘 폴더]
#   Characters/Guard/: 대장과 병사 둘의 fbx, 색판, 얼굴 그림 셋, 재질, 동작 표(Guard.controller), 프리팹 셋
#   뼈대는 마녀의 것에서 안 쓰는 뼈를 빼고 Helmet(투구)과 Spear(창)를 더했다. 동작 다섯은 대장의 fbx에 들어 있고 병사도 그것을 쓴다
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/'); R_ = sys.argv[sys.argv.index('--')+1:]; sys.argv = ['x', '--', '모형', *R_]; __file__ = os.path.abspath(ME+'/../구스토/gusto_export.py'); E_ = open(__file__, encoding='utf8').read(); E_ = E_[:E_.index("# ---------- 모형 ----------")].replace("'gusto/'+n", "'guard/'+n").replace("+'/Characters/Gusto'", "+'/Characters/Guard'").replace('S0 = 2048', 'S0 = 1024')
exec(compile(E_, 'gusto_export.py', 'exec')); P_ = open(ME+'/people.py', encoding='utf8').read(); exec(P_[:P_.index('def scarf_cap')]); G_ = open(ME+'/guards.py', encoding='utf8').read(); G_ = G_[G_.index('BLUE, NAVY'):G_.index('SZ = lambda')]
exec(compile(G_, 'guards.py', 'exec')); shave_ = shave; LIFT = .032      # 발바닥이 0에 오게 올린다
def shave(s, k, hair):      # 얼굴에 그리는 수염과 눈썹도 뗀다
    mid = lambda P: sum(z for _, z in P)/len(P); s.flat = [q for q in s.flat if not (q[2] in hair+(INK_,) and (mid(q[1]) > .868 or q[2] != INK_ and mid(q[1]) < .822))]; shave_(s, k, hair)
PEOPLE = (('Captain', True, 0, 1.72), ('Soldier_1', False, 0, 1.55), ('Soldier_2', False, 1, 1.55)); COLS = {}; SX, SY = -.20, -.16      # 창이 서 있는 자리 (쉬는 자세)
def mesh(name, parts, s, face):
    V, FA, UV, MI, BW = [], [], [], [], []; n0 = 0; c0 = np.array((.002, -.024, .752))
    for p in parts:
        v = np.array(p['v']); w0 = p['bone'](v[0]); head = bool(w0.get('Head')); ci = COLS.setdefault(tuple(p['col']), len(COLS)); isf = p is s.head
        for f in p['f']:
            for j in range(1, len(f)-1):
                t = (f[0], f[j], f[j+1]); m = np.cross(v[t[1]]-v[t[0]], v[t[2]]-v[t[0]]); q = np.linalg.norm(m); c = v[list(t)].mean(0)
                if q < 1e-10: continue
                m /= q
                if p['ink'] == 0 and 'face' not in p and m @ ((0, c[1]+.016, c[2]-.690) if abs(c[0]) > .07 else (0, -1, .3)) <= 0: continue      # 외곽선이 없어야 하는 것은 바깥쪽 면만: 소매의 줄무늬
                front = isf and m[1] < -.05 and c[1] < -.03; FA.append([n0+i for i in t]); MI.append(int(front)); UV += [((v[i][0]-X0)/SPAN, (v[i][2]-Z0)/SPAN) if front else ((ci % 8+.5)/8, (ci//8+.5)/8) for i in t]
        helmet = p.get('tag') == '투구'; V += [(c0+(q-c0)*HEAD_UP if head else q)+np.array((0, 0, LIFT)) for q in v]; BW += [{'Helmet': 1} if helmet else {'Spear': 1} if name == 'Mesh_Spear' else p['bone'](q) for q in v]; n0 += len(v)
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], FA); me.uv_layers.new(name='UV').data.foreach_set('uv', np.array(UV, np.float32).ravel()); me.polygons.foreach_set('use_smooth', [True]*len(FA)); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
    for m in ('M_Guard_Body', 'M_Guard_Face_'+face)[:1+max(MI)]: me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
    me.polygons.foreach_set('material_index', MI); G = {}
    for i, w in enumerate(BW):
        t = sum(x for x in w.values() if x > .001)
        for b, x in w.items():
            if x > .001: nm = b if b in ('Helmet', 'Spear') else MX+b; (G.get(nm) or G.setdefault(nm, o.vertex_groups.new(name=nm))).add([i], x/t, 'REPLACE'); assert nm in ARM.data.bones, nm
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context='VERTS'); bm.to_mesh(me); bm.free(); o.parent = ARM; o.modifiers.new('Armature', 'ARMATURE').object = ARM; return o, len(FA)
def rig():      # 뼈 정리
    ARM.animation_data_clear()
    for x in WOBS:
        x.hide_render = False
        if x.type == 'MESH': bpy.data.objects.remove(x)
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    for b in ARM.pose.bones: b.matrix_basis = Matrix(); b.rotation_mode = 'QUATERNION'
    ARM.name = ARM.data.name = 'Rig_Guard'; bpy.context.view_layer.objects.active = ARM; ARM.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); E = ARM.data.edit_bones
    for b in list(E):
        if b.name.startswith('Drop') or b.name in ('Food', 'Bubble'): E.remove(b)
    for b in E: b.use_connect = False
    for b in E: b.head.z += LIFT; b.tail.z += LIFT
    for n, at, up in (('Helmet', HELM, MX+'Head'), ('Spear', SPEAR, 'Root')): b = E.new(n); b.head = at; b.tail = at+Vector((0, 0, .1)); b.parent = E[up]
    bpy.ops.object.mode_set(mode='OBJECT')
HELM, SPEAR = Vector((.0, -.022, .905+LIFT)), Vector((SX, SY, .55+LIFT)); AXES = Vector((.13, .060, -.02))      # 왼손과 투구 가운데의 사이
# ---------- 동작: 손목, 발목의 자리를 정하고 팔다리를 맞춘다 ----------
def head(n): return ARM.pose.bones[n].head.copy()
def about(n, q):
    b = ARM.pose.bones[n]; h = b.head.copy(); b.matrix = Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ b.matrix; bpy.context.view_layer.update()
def limb_to(a, b, c, goal, pole):
    A, B, C = head(a), head(b), head(c); l1, l2 = (B-A).length, (C-B).length; d = goal-A; r = min(d.length, (l1+l2)*.998); n = d.normalized(); k = (l1*l1-l2*l2+r*r)/(2*r); p = Vector(pole); p = (p-n*p.dot(n)).normalized(); E = A+n*k+p*math.sqrt(max(0, l1*l1-k*k)); about(a, (B-A).rotation_difference(E-A)); about(b, (head(c)-head(b)).rotation_difference(A+n*r-head(b)))
REST = dict(hip=0, lean=0, yaw=0, nod=0, look=0, R=(-.168, -.150, .590), L=(.185, -.045, .480), ang=0, lift=0, off=0, tilt=0, FL=(0, 0, 0), FR=(0, 0, 0))
mixd = lambda a, b, u: {k: tuple(x+(y-x)*u for x, y in zip(a[k], b[k])) if isinstance(a[k], tuple) else a[k]+(b[k]-a[k])*u for k in a}
def pose(**kw):
    P = {**REST, **kw}; PB = ARM.pose.bones
    for b in PB: b.matrix_basis = GRIP.get(b.name, Matrix())
    bpy.context.view_layer.update(); H = PB[MX+'Hips']; H.matrix = Matrix.Translation((0, 0, P['hip'])) @ H.matrix; bpy.context.view_layer.update(); R = math.radians
    about(MX+'Spine', Euler((R(P['lean']), 0, R(P['yaw']))).to_quaternion()); about(MX+'Head', Euler((R(P['nod']), 0, R(P['look']))).to_quaternion())
    for L, d in (('Left', 1), ('Right', -1)):
        y, z, pitch = P['F'+L[0]]; rest = ARM.data.bones[MX+L+'Foot'].matrix_local; goal = rest.translation+Vector((0, y, z)); limb_to(MX+L+'UpLeg', MX+L+'Leg', MX+L+'Foot', goal, (d*.12, -1, 0)); b = PB[MX+L+'Foot']; h = b.head.copy(); b.matrix = Matrix.Translation(h) @ Matrix.Rotation(R(pitch), 4, 'X') @ Matrix.Translation(-rest.translation) @ rest; bpy.context.view_layer.update()
        limb_to(MX+L+'Arm', MX+L+'ForeArm', MX+L+'Hand', Vector(P[L[0]])+Vector((0, 0, LIFT)), (d*.9, .7, -.5))
    hand = PB[MX+'RightHand']; at = hand.matrix @ ARM.data.bones[MX+'RightHand'].matrix_local.inverted() @ Vector((-.392, -.016, .655+LIFT)); u = min(1, abs(P['ang'])/60); g = (at.z-P['lift'])*(1-u)+(.47+LIFT)*u
    PB['Spear'].matrix = Matrix.Translation(at) @ Matrix.Rotation(R(P['ang']), 4, 'X') @ Matrix.Translation((-SX, -SY, -g)) @ ARM.data.bones['Spear'].matrix_local; bpy.context.view_layer.update()
    if P['off'] > 0: PB['Helmet'].matrix = Matrix.Translation(head(MX+'LeftHand')-AXES) @ Matrix.Rotation(R(P['tilt']), 4, 'X') @ Matrix.Translation(-HELM) @ ARM.data.bones['Helmet'].matrix_local; bpy.context.view_layer.update()
def grip():      # 오른손은 창을 쥐고 왼손은 살짝 오므린다
    global GRIP; GRIP = {}
    for L, d, k in (('Right', -1, 1), ('Left', 1, .35)):
        for f in ('Index', 'Middle', 'Pinky'):
            for i, a in ((1, 55), (2, 70), (3, 45)): turn_bone(f'{L}Hand{f}{i}', d*a*k, 'Y')
        turn_bone(L+'HandThumb2', d*35*k, 'Y')
    GRIP = {b.name: b.matrix_basis.copy() for b in ARM.pose.bones}
ease = lambda u: (lambda k: k*k*(3-2*k))(max(0, min(1, u)))
def keyed(K):      # [(장, 값)] 사이를 부드럽게
    def at(f):
        for (a, p), (b, q) in zip(K, K[1:]):
            if f <= b: m = mixd({**REST, **p}, {**REST, **q}, ease((f-a)/(b-a))); m['off'] = {**REST, **p}['off'] if f < b else {**REST, **q}['off']; return m
        return {**REST, **K[-1][1]}
    return at
# 걷기: 이야기 틀이 초당 3.6m로 옮기고 1.6배로 돌린다(TaleCast.moveRate). 그때 발이 안 미끄러지게 한 바퀴에 가는 길을 맞췄다 (크기 1.6 기준)
RUN, DUTY, GO = 22, .42, 3.6*(22/30/1.6)/1.6
def run(f):
    u = f/RUN; out = dict(lean=7, nod=-4, lift=.05+.012*math.cos(4*math.pi*u), hip=-.040+.016*math.cos(4*math.pi*(u-.46)), yaw=5*math.sin(TAU*u))
    for n, ph in (('FL', 0), ('FR', .5)):
        q = (u+ph) % 1; h = GO*DUTY/2
        if q < DUTY: k = q/DUTY; out[n] = (-h+2*h*k, .028*max(0, k-.55)/.45, 20*max(0, k-.55)/.45-12*max(0, .18-k)/.18)
        else: k = (q-DUTY)/(1-DUTY); e = ease(k); out[n] = (h-2*h*e, .028*(1-k)+.085*math.sin(math.pi*k)**1.0, 20*(1-e)-12*e+22*math.sin(math.pi*k)*(1-k))
    s = math.sin(TAU*u+.5); out['L'] = (.175, -.060+.120*math.cos(TAU*u), .500+.025*abs(s)); out['R'] = (-.172, -.150, .600); return out
def idle(f): s = math.sin(TAU*f/90); return dict(hip=-.004+.002*s, lean=.9*s, nod=-.6*s, look=3*math.sin(TAU*f/90+1), L=(.185, -.045, .478+.004*s))
LOW = dict(R=(-.205, -.185, .555), ang=76, lean=8, yaw=10, look=-4, hip=-.018, FL=(-.055, 0, 0), FR=(.045, 0, 0), L=(.190, .035, .50)); point = keyed([(0, {}), (9, dict(R=(-.19, -.10, .63), ang=-6, lift=.07, lean=-4, yaw=-8)), (17, LOW), (21, {**LOW, 'ang': 82, 'R': (-.205, -.205, .55)}), (26, LOW), (40, LOW)])
def clutch(f): s, c = math.sin(TAU*f/10), math.cos(TAU*f/40); return dict(hip=-.040, lean=9, nod=6+1.2*s, look=7*c, L=(.150, -.045+.002*s, .842), R=(-.165+.003*s, -.150, .575), FL=(-.03, 0, 0), FR=(.02, 0, 0))
BARE = dict(off=1, L=(.165, -.215, .535), tilt=14); doff = keyed([(0, {}), (10, dict(L=(.13, .038, .885), nod=3)), (11, dict(off=1, L=(.13, .038, .885), nod=3)), (17, dict(off=1, L=(.125, -.020, .950), nod=-2)), (24, dict(off=1, L=(.165, -.225, .800), tilt=8)), (33, BARE), (36, {**BARE, 'nod': 2}), (47, {**BARE, 'nod': 24, 'lean': 10}), (60, {**BARE, 'nod': 24, 'lean': 10})])
CLIPS = (('StandIdle', 90, idle, 1, 7104821665312907411), ('Run', RUN, run, 1, 7104821665312907412), ('Point', 40, point, 0, 7104821665312907413), ('Clutch', 40, clutch, 1, 7104821665312907414), ('Doff', 60, doff, 0, 7104821665312907415))
def clips():
    last = {}; ARM.animation_data_create()
    for n, end, fn, loop, _ in CLIPS:
        a = bpy.data.actions.new(n); a.use_fake_user = True; ARM.animation_data.action = a; last.clear()
        for f in range(end+1):
            pose(**fn(f))
            for b in ARM.pose.bones:
                q = b.rotation_quaternion.copy()
                if b.name in last and q.dot(last[b.name]) < 0: b.rotation_quaternion = -q
                last[b.name] = b.rotation_quaternion.copy(); [b.keyframe_insert(c, frame=f) for c in ('location', 'rotation_quaternion', 'scale')]
    print('RESULT 동작', [(a.name, tuple(a.frame_range)) for a in bpy.data.actions])
from mathutils import Euler
BUILT = []
for n, chief, i, size in PEOPLE: s = make_guard('B', chief, i, '보통', None); BUILT.append((n, s, spear_shape(SX, SY, chief)))
rig(); grip()
for n, s, sp in BUILT:      # 얼굴 그림
    a = np.empty((S0, S0, 3)); a[:] = hx(s.skin[0])
    for up, P, c in sorted(s.flat, key=lambda q: q[0]): fill(a, P, c)
    save(a, 'T_Guard_Face_'+n)
g_ = lambda p: re.search(r'guid: (\w+)', read(p))[1]; GU = ART+'Characters/Gusto/'; clips_meta = ''; F_ = read(ART+'Characters/Guests/Char_Guest_Farmer.fbx.meta'); one = re.search(r'    - serializedVersion: 16\n      name: Walk\n.*?(?=    - serializedVersion: 16\n|    isReadable)', F_, re.S)[0]
for n, end, _, loop, k in CLIPS: clips_meta += re.sub(r'loopTime: \d', f'loopTime: {loop}', re.sub(r'lastFrame: \d+', f'lastFrame: {end}', re.sub(r'internalID: \S+', f'internalID: {k}', one.replace('name: Walk', 'name: '+n).replace('Rig_Guest|Walk', 'Rig_Guard|'+n))))
clips()
for n, s, sp in BUILT:
    face = n; obs = [mesh('Char_Guard', [p for p in s.parts if p.get('tag') != '투구'], s, face), mesh('Mesh_Helmet', [p for p in s.parts if p.get('tag') == '투구'], s, face), mesh('Mesh_Spear', sp.parts, s, face)]; anim = n == 'Captain'
    if not anim: ARM.animation_data_clear(); [bpy.data.actions.remove(a) for a in list(bpy.data.actions)]; pose()
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o, _ in obs]; ARM.select_set(True); bpy.context.view_layer.objects.active = ARM; sc.render.fps = 30; os.makedirs(TO, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=f'{TO}/Char_Guard_{n}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, add_leaf_bones=False, bake_anim=anim, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0, mesh_smooth_type='OFF', axis_forward='-Z', axis_up='Y', path_mode='STRIP')
    print('RESULT', n, '삼각형', [q for _, q in obs]); ext = '  externalObjects:\n'+''.join(f'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: {m}\n    second: {{fileID: 2100000, guid: {gid(m)}, type: 2}}\n' for m in ('M_Guard_Body', 'M_Guard_Face_'+n))
    t = re.sub(r'  externalObjects:\n.*?(?=  materials:\n)', lambda _: ext, F_, count=1, flags=re.S); t = re.sub(r'    clipAnimations:\n.*?(?=    isReadable)', lambda _: '    clipAnimations:\n'+clips_meta if anim else '    clipAnimations: []\n', t, count=1, flags=re.S); t = t if anim else t.replace('importAnimation: 1', 'importAnimation: 0'); text(f'{TO}/Char_Guard_{n}.fbx.meta', re.sub(r'^guid: \w+', 'guid: '+gid('Char_Guard_'+n), t, count=1, flags=re.M))
    for o, _ in obs: bpy.data.objects.remove(o)
# ---------- 색판, 재질, 동작 표, 프리팹 ----------
C, D = (np.zeros((256, 256, 3)) for _ in range(2)); assert len(COLS) <= 64
for (c, d), i in COLS.items(): y, x = i//8*32, i % 8*32; C[y:y+32, x:x+32] = hx(c); D[y:y+32, x:x+32] = hx(d or c)
save(C, 'T_Guard_Color'); save(D, 'T_Guard_Shade'); srgb = lambda q: q*12.92 if q <= .0031308 else 1.055*q**(1/2.4)-.055
def material(name, src, swaps, skin=None):
    t = read(GU+f'Materials/{src}.mat').replace(src, name)
    for a, b in swaps: assert a in t, a; t = t.replace(a, b)
    if skin: r = [srgb(min(1, b/a)) for a, b in zip(lin(hx(skin[0])), lin(hx(skin[1])))]; t = re.sub(r'_ShadeColor: \{.*?\}', '_ShadeColor: {r: %.4f, g: %.4f, b: %.4f, a: 1}' % tuple(r), t)
    text(f'{TO}/Materials/{name}.mat', t); text(f'{TO}/Materials/{name}.mat.meta', re.sub(r'^guid: \w+', 'guid: '+gid(name), read(GU+f'Materials/{src}.mat.meta'), count=1, flags=re.M))
material('M_Guard_Body', 'M_Gusto_Body', [(g_(GU+f'T_Gusto_{q}.png.meta'), gid('T_Guard_'+q)) for q in ('Color', 'Shade')])
for n, s, _ in BUILT: material('M_Guard_Face_'+n, 'M_Gusto_Face', [(g_(GU+'T_Gusto_Face_Normal.png.meta'), gid('T_Guard_Face_'+n))], s.skin)
H_ = ART+'Characters/Hare/'; hc = read(H_+'Hare.controller'); docs = re.split(r'(?=^--- !u!)', hc, flags=re.M); state = next(d for d in docs if 'AnimatorState:' in d and 'm_Name: Run' in d); mach = next(d for d in docs if 'AnimatorStateMachine:' in d); ctrl = next(d for d in docs if 'AnimatorController:' in d); sid = lambda i: 3301547120986604500+i; out = docs[0]
for i, (n, _, _, _, k) in enumerate(CLIPS): t = re.sub(r'&-?\d+', f'&{sid(i)}', state, count=1).replace('m_Name: Run', 'm_Name: '+n); t = re.sub(r'm_Speed: \S+', 'm_Speed: 1', t, count=1); t = re.sub(r'  m_Transitions:\n(  - .*\n)+', '  m_Transitions: []\n', t); out += re.sub(r'm_Motion: \{.*?\}', f'm_Motion: {{fileID: {k}, guid: {gid("Char_Guard_Captain")}, type: 3}}', t)
MID = 3301547120986604599; old = re.search(r'&(-?\d+)', mach)[1]; t = re.sub(r'  m_ChildStates:\n.*?(?=  m_ChildStateMachines)', lambda _: '  m_ChildStates:\n'+''.join(f'  - serializedVersion: 1\n    m_State: {{fileID: {sid(i)}}}\n    m_Position: {{x: 300, y: {i*60}, z: 0}}\n' for i in range(len(CLIPS))), mach, flags=re.S); out += re.sub(r'm_DefaultState: \{.*?\}', f'm_DefaultState: {{fileID: {sid(0)}}}', t.replace(old, str(MID)))
ctrl = re.sub(r'  m_AnimatorParameters:\n.*?(?=  m_AnimatorLayers)', '  m_AnimatorParameters: []\n', ctrl.replace('m_Name: Hare\n', 'm_Name: Guard\n').replace(old, str(MID)), flags=re.S); out += ctrl; text(TO+'/Guard.controller', out); text(TO+'/Guard.controller.meta', re.sub(r'^guid: \w+', 'guid: '+gid('Guard.controller'), read(H_+'Hare.controller.meta'), count=1, flags=re.M))
pf = read(H_+'Staff_Hare.prefab'); mg = re.search(r'm_SourcePrefab: \{fileID: 100100000, guid: (\w+)', pf)[1]; cg = re.search(r'm_Controller: \{fileID: 9100000, guid: (\w+)', pf)[1]
for n, _, _, size in PEOPLE: t = pf.replace(mg, gid('Char_Guard_'+n)).replace(cg, gid('Guard.controller')).replace('value: Staff_Hare', 'value: Guard_'+n); t = re.sub(r'(m_LocalScale\.[xyz]\n\s+value: )\S+', lambda m: m[1]+str(size), t); text(f'{TO}/Guard_{n}.prefab', t); text(f'{TO}/Guard_{n}.prefab.meta', re.sub(r'^guid: \w+', 'guid: '+gid('Guard_'+n), read(H_+'Staff_Hare.prefab.meta'), count=1, flags=re.M))
for d in ('', '/Materials'): text(f'{TO}{d}.meta', re.sub(r'^guid: \w+', 'guid: '+gid('폴더'+d), read(GU+'Materials.meta'), count=1, flags=re.M))
print('RESULT 끝 색', len(COLS))
