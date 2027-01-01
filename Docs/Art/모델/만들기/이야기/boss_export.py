# 강도 대장(구스토의 몸, 챙모자와 안대)을 게임용으로: 모형, 얼굴 그림 넷, 색판, 동작 일곱. 저장소 맨 위에서: blender -b --factory-startup -P boss_export.py -- <결과 폴더>
#   동작의 이름과 앉는 자리는 손님(손님/acts.py)과 같다. 그래서 GuestFigure를 달면 걷기, 앉기, 표정이 부하와 같은 코드로 돈다. Assets에 넣는 것은 bandit_install.py
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/'); R_ = os.path.abspath(sys.argv[sys.argv.index('--')+1]).replace('\\', '/'); sys.argv = ['x', '--', '모형', R_]; __file__ = os.path.abspath(ME+'/../구스토/gusto_export.py')
E_ = open(__file__, encoding='utf8').read(); exec(compile(E_[:E_.index("# ---------- 모형 ----------")].replace('S0 = 2048', 'S0 = 1024'), 'gusto_export.py', 'exec')); exec(compile(open(ME+'/people.py', encoding='utf8').read(), 'people.py', 'exec')); from mathutils import Euler
SIZE, WIDE, NAME = 1.75, 1.10, 'Char_Bandit_Boss'; W = np.array((WIDE, WIDE, 1)); TO = R_
# ---------- 얼굴 그림 ----------
human_ = human; COUNT_ = []
def human(s, k, mood): human_(s, k, mood); COUNT_.append(len(s.flat))
boss = make_boss('욕심'); patch = boss.flat[COUNT_[-1]:]; flats = dict(Normal=boss.flat, Happy=make_boss('웃음').flat)      # patch: 안대와 흉터
back = with_face('3', hair=('3A3034', '241D22'), skin=('DDA67F', 'B47A57'), eye='5A3A1E'); K = '3'; F = FACE[K]; SKIN, HAIR, MZ = F['skin'], F['hair'], .7710; WR = (SKIN[1], None)
p = Pen(); lines(p, frown=.004); brows(p, (-.0060, -.0060), (-.0100, -.0100), (.0040, .0040)); eyes(p, '뜸', .30, (0, 0), 1.05, .10); mouth(p, '뾰로통'); flats['Angry'] = p.flat+patch
p = Pen(); lines(p, .005, eye_wr=False, fold=.003); brows(p, (.0045, .0045)); eyes(p, '웃음'); mouth(p, '오물1'); flats['Eat'] = p.flat+patch; back()
def save(a, n): h, w = a.shape[:2]; im = bpy.data.images.new(n, w, h); im.pixels.foreach_set(np.dstack([a, np.ones((h, w))]).astype(np.float32).ravel()); os.makedirs(TO, exist_ok=True); sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGB'; sc.view_settings.view_transform = 'Standard'; im.save_render(f'{TO}/{n}.png', scene=sc)
for n, fl in flats.items():
    a = np.empty((S0, S0, 3)); a[:] = hx(boss.skin[0] if hasattr(boss, 'skin') else 'DDA67F')
    for up, P, c in sorted(fl, key=lambda q: q[0]): fill(a, P, c)
    save(a, 'T_Bandit_Boss_Face_'+n)
# ---------- 모형: 한 메시, 재질 0 몸 / 1 얼굴 ----------
cols, V, FA, UV, MI, BW = {}, [], [], [], [], []; c0 = np.array((.002, -.024, .752)); base = 0
for p in boss.parts:
    v = np.array(p['v']); head_ = bool(p['bone'](v[0]).get('Head')); ci = cols.setdefault(tuple(p['col']), len(cols)); isf = p is boss.head
    for f in p['f']:
        for j in range(1, len(f)-1):
            t = (f[0], f[j], f[j+1]); m = np.cross(v[t[1]]-v[t[0]], v[t[2]]-v[t[0]]); q = np.linalg.norm(m); c = v[list(t)].mean(0)
            if q < 1e-10: continue
            m /= q
            if p['ink'] == 0 and 'face' not in p and m @ ((c[0], -.02, 0) if abs(c[0]) > .07 else (0, -1, .3)) <= 0: continue      # 외곽선이 없어야 하는 작은 것은 보이는 쪽 면만
            front = isf and m[1] < -.05 and c[1] < -.03; FA.append([base+i for i in t]); MI.append(int(front)); UV += [((v[i][0]-X0)/SPAN, (v[i][2]-Z0)/SPAN) if front else ((ci % 8+.5)/8, (ci//8+.5)/8) for i in t]
    V += [(c0+(q-c0)*HEAD_UP if head_ else q)*W for q in v]; BW += [p['bone'](q) for q in v]; base += len(v)
LIFT = -min(q[2] for q in V); V = [q+np.array((0, 0, LIFT)) for q in V]; assert len(cols) <= 64
C, D = (np.zeros((256, 256, 3)) for _ in range(2))
for (c, d), i in cols.items(): y, x = i//8*32, i % 8*32; C[y:y+32, x:x+32] = hx(c); D[y:y+32, x:x+32] = hx(d or c)
save(C, 'T_Bandit_Boss_Color'); save(D, 'T_Bandit_Boss_Shade')
# ---------- 뼈: 안 쓰는 것을 빼고, 모형처럼 넓히고 올린다 ----------
ARM.animation_data_clear()
for x in WOBS:
    if x.type == 'MESH': bpy.data.objects.remove(x)
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
for b in ARM.pose.bones: b.matrix_basis = Matrix(); b.rotation_mode = 'QUATERNION'
ARM.hide_render = False; ARM.name = ARM.data.name = 'Rig_BanditBoss'; bpy.context.view_layer.objects.active = ARM; ARM.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); EB = ARM.data.edit_bones
for b in list(EB):
    if b.name.startswith('Drop') or b.name in ('Food', 'Bubble'): EB.remove(b)
for b in EB: b.use_connect = False
for b in EB: h, t = b.head.copy(), b.tail.copy(); b.head = Vector(np.array(h)*W)+Vector((0, 0, LIFT)); b.tail = Vector(np.array(t)*W)+Vector((0, 0, LIFT))
bpy.ops.object.mode_set(mode='OBJECT')
me = bpy.data.meshes.new(NAME); me.from_pydata(V, [], FA); me.uv_layers.new(name='UV').data.foreach_set('uv', np.array(UV, np.float32).ravel()); me.polygons.foreach_set('use_smooth', [True]*len(FA)); body = bpy.data.objects.new(NAME, me); sc.collection.objects.link(body)
for m in ('M_Bandit_Boss_Body', 'M_Bandit_Boss_Face'): me.materials.append(bpy.data.materials.new(m))
me.polygons.foreach_set('material_index', MI); G = {}
for i, w in enumerate(BW):
    t = sum(x for x in w.values() if x > .001)
    for b, x in w.items():
        if x > .001: nm = MX+b; assert nm in ARM.data.bones, nm; (G.get(nm) or G.setdefault(nm, body.vertex_groups.new(name=nm))).add([i], x/t, 'REPLACE')
bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context='VERTS'); bm.to_mesh(me); bm.free(); body.parent = ARM; body.modifiers.new('Armature', 'ARMATURE').object = ARM
# ---------- 동작: 엉덩이, 손목, 발목의 자리를 정하고 팔다리를 맞춘다. 손목은 가슴에 딸린 자리(쉬는 자세의 좌표) ----------
X_ = open(ME+'/guard_export.py', encoding='utf8').read(); exec(X_[X_.index('def head(n)'):X_.index('REST = dict')]); exec(X_[X_.index('mixd = '):X_.index('def pose(')]); exec(X_[X_.index('ease = lambda'):X_.index('def keyed')])
REST = dict(hip=0, back=0, tip=0, lean=0, yaw=0, nod=0, look=0, L=(.200, -.050, .470), R=(-.196, -.050, .470), fistL=.4, fistR=.4, FL=(0, 0, 0), FR=(0, 0, 0)); R = math.radians; GRIPS = {}
for k in (0, 1):
    for b in ARM.pose.bones: b.matrix_basis = Matrix()
    bpy.context.view_layer.update()
    for L, d in (('Right', -1), ('Left', 1)) if k else ():
        for f in ('Index', 'Middle', 'Pinky'):
            for i, a in ((1, 55), (2, 70), (3, 45)): turn_bone(f'{L}Hand{f}{i}', d*a, 'Y')
        turn_bone(L+'HandThumb2', d*35, 'Y')
    GRIPS[k] = {b.name: b.matrix_basis.to_quaternion() for b in ARM.pose.bones}
def pose(**kw):
    P = {**REST, **kw}; PB = ARM.pose.bones
    for b in PB: b.matrix_basis = Matrix(); q = P['fistL' if 'Left' in b.name else 'fistR']; b.rotation_quaternion = GRIPS[0][b.name].slerp(GRIPS[1][b.name], q)
    bpy.context.view_layer.update(); H = PB[MX+'Hips']; H.matrix = Matrix.Translation((0, P['back'], P['hip'])) @ H.matrix; bpy.context.view_layer.update(); about(MX+'Hips', Euler((R(P['tip']), 0, 0)).to_quaternion())
    about(MX+'Spine', Euler((R(P['lean']), 0, R(P['yaw']))).to_quaternion()); about(MX+'Head', Euler((R(P['nod']), 0, R(P['look']))).to_quaternion()); ch = PB[MX+'Spine2']; chest = ch.matrix @ ch.bone.matrix_local.inverted()
    for L, d in (('Left', 1), ('Right', -1)):
        y, z, pitch = P['F'+L[0]]; rest = ARM.data.bones[MX+L+'Foot'].matrix_local; limb_to(MX+L+'UpLeg', MX+L+'Leg', MX+L+'Foot', rest.translation+Vector((0, y, z)), (d*.16, -1, .2)); b = PB[MX+L+'Foot']; h = b.head.copy(); b.matrix = Matrix.Translation(h) @ Matrix.Rotation(R(pitch), 4, 'X') @ Matrix.Translation(-rest.translation) @ rest; bpy.context.view_layer.update()
        x, y, z = P[L[0]]; limb_to(MX+L+'Arm', MX+L+'ForeArm', MX+L+'Hand', chest @ Vector((x*WIDE, y*WIDE, z+LIFT)), (d*.9, .5, -.6))
def keyed(K_):      # [(장, 값)] 사이를 부드럽게
    def at(f):
        for (a, p), (b, q) in zip(K_, K_[1:]):
            if f <= b: return mixd({**REST, **p}, {**REST, **q}, ease((f-a)/(b-a)))
        return {**REST, **K_[-1][1]}
    return at
BENCH, BACK = .42/SIZE, .24/SIZE      # 의자의 높이와 거리: 게임에서 손님과 같다 (0.42m, 0.24m)
wave = lambda f, n, p=0: math.sin(TAU*(f/n+p))
SIT = dict(hip=-.17, back=BACK, tip=-4, lean=4, L=(.120, -.190, .590), R=(-.116, -.190, .590), FL=(-.075, 0, 0), FR=(-.075, 0, 0))
for _ in range(4):
    pose(**SIT); P_ = np.empty(len(me.vertices)*3, 'f'); body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.vertices.foreach_get('co', P_); P_ = P_.reshape(-1, 3); hips = {body.vertex_groups[MX+n].index for n in ('Hips', 'LeftUpLeg', 'RightUpLeg')}
under = [i for i, v in enumerate(me.vertices) if max(v.groups, key=lambda g: g.weight).group in hips and P_[i][1] > BACK-.05]; SIT['hip'] += BENCH-float(P_[under, 2].min())
print('RESULT 앉는 높이', round(SIT['hip'], 3), '올림', round(LIFT, 4))      # 엉덩이가 의자에 닿게
idle = lambda f: dict(hip=-.004+.002*wave(f, 90), lean=-2+.9*wave(f, 90), nod=2-.6*wave(f, 90), look=4*wave(f, 90, .16), L=(.200, -.050, .470+.004*wave(f, 90)), R=(-.196, -.050, .470+.004*wave(f, 90)))
IDLE0 = idle(0); RUN, DUTY, STRIDE = 22, .42, 2.4; GO = STRIDE*RUN/30/SIZE      # STRIDE: 1배로 틀 때 발이 안 미끄러지는 빠르기(m/초)
def walk(f):
    u = f/RUN; s = math.sin(TAU*u+.5); out = dict(lean=3, nod=-2, hip=-.045+.016*math.cos(4*math.pi*(u-.46)), yaw=6*math.sin(TAU*u), L=(.205, -.050+.115*math.cos(TAU*u), .485+.02*abs(s)), R=(-.201, -.050-.115*math.cos(TAU*u), .485+.02*abs(s)), fistL=.7, fistR=.7)
    for n, ph in (('FL', 0), ('FR', .5)):
        q = (u+ph) % 1; h = GO*DUTY/2
        if q < DUTY: k = q/DUTY; out[n] = (-h+2*h*k, .028*max(0, k-.55)/.45, 20*max(0, k-.55)/.45-12*max(0, .18-k)/.18)
        else: k = (q-DUTY)/(1-DUTY); e = ease(k); out[n] = (h-2*h*e, .028*(1-k)+.085*math.sin(math.pi*k), 20*(1-e)-12*e+22*math.sin(math.pi*k)*(1-k))
    return out
BEND = dict(hip=-.095, back=BACK*.55, tip=10, lean=16, nod=-14, L=(.215, .010, .500), R=(-.211, .010, .500), FL=(-.030, 0, 0), FR=(-.075, 0, 0))
sitdown = keyed([(0, IDLE0), (5, dict(hip=-.02, back=.02, lean=4, FR=(-.045, .030, 0))), (11, BEND), (19, {**SIT, 'hip': SIT['hip']-.004, 'lean': 12, 'nod': 6, 'L': (.150, -.150, .560), 'R': (-.146, -.150, .560)}), (26, {**SIT, 'lean': -1}), (32, SIT)])
sitidle = lambda f: {**SIT, 'lean': 4+1.2*wave(f, 90), 'nod': -1.0*wave(f, 90), 'look': 9*wave(f, 90, .1)-9*math.sin(TAU*.1), 'FR': (-.075, 0, -9*max(0, wave(f, 30)))}      # 발끝을 까딱인다
HOLD = {**SIT, 'L': (.062, -.200, .665), 'R': (-.058, -.200, .665), 'fistL': .55, 'fistR': .55, 'lean': 6}; BITE = {**HOLD, 'L': (.056, -.196, .735), 'R': (-.052, -.196, .735), 'lean': 10, 'nod': 9}
def siteat(f):      # 한 입 크게 물고 우물우물. 손님과 같은 길이
    t = f/42; b = ease(t/.16)*(1-ease((t-.22)/.16)); c = ease((t-.36)/.08)*(1-ease((t-.90)/.10)); m = mixd({**REST, **HOLD}, {**REST, **BITE}, b); m['nod'] += 4*math.sin(TAU*5*t)*c; m['look'] += 5*math.sin(TAU*t)*c; return m
FULL = {**SIT, 'tip': -9, 'lean': -9, 'nod': -8, 'L': (.150, -.130, .560), 'R': (-.030, -.185, .600)}; PAT = {**FULL, 'R': (-.030, -.165, .560)}
standup = keyed([(0, SIT), (8, FULL), (13, PAT), (18, FULL), (23, PAT), (27, FULL), (36, {**BEND, 'hip': SIT['hip']+.010, 'back': BACK*.85, 'tip': 16, 'lean': 20}), (46, dict(hip=-.03, back=.03, lean=5, FL=(-.02, .012, 0))), (54, IDLE0)])      # 배를 두 번 두드리고 일어난다
MAD = dict(hip=-.022, lean=9, nod=-5, L=(.215, -.075, .505), R=(-.211, -.075, .505), fistL=1, fistR=1, FL=(-.035, 0, 0), FR=(.035, 0, 0)); UP = {**MAD, 'hip': -.010, 'lean': -7, 'nod': 2, 'yaw': -12, 'R': (-.235, -.030, .850), 'FL': (-.055, .075, -14)}; HIT = {**MAD, 'hip': -.045, 'lean': 20, 'nod': -12, 'yaw': 12, 'R': (-.105, -.215, .545)}
angry = keyed([(0, MAD), (9, UP), (11, UP), (15, HIT), (18, {**HIT, 'hip': -.034, 'R': (-.108, -.210, .570)}), (20, HIT), (24, {**HIT, 'look': 9}), (28, {**HIT, 'look': -9, 'lean': 16}), (36, MAD)])      # 주먹을 들었다 내리치며 발을 구른다. 15장에 쾅
CLIPS = (('Idle', 90, idle), ('Walk', RUN, walk), ('SitDown', 32, sitdown), ('SitIdle', 90, sitidle), ('SitEat', 42, siteat), ('StandUp', 54, standup), ('Angry', 36, angry)); ARM.animation_data_create()
for n, end, fn in CLIPS:
    a = bpy.data.actions.new(n); a.use_fake_user = True; ARM.animation_data.action = a; last = {}
    for f in range(end+1):
        pose(**fn(f))
        for b in ARM.pose.bones:
            q = b.rotation_quaternion.copy()
            if b.name in last and q.dot(last[b.name]) < 0: b.rotation_quaternion = -q
            last[b.name] = b.rotation_quaternion.copy(); [b.keyframe_insert(c, frame=f) for c in ('location', 'rotation_quaternion', 'scale')]
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); ARM.select_set(True); bpy.context.view_layer.objects.active = ARM; sc.render.fps = 30
bpy.ops.export_scene.fbx(filepath=f'{TO}/{NAME}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0, mesh_smooth_type='OFF', path_mode='STRIP')
print('RESULT 대장 삼각형', len(FA), '색', len(cols), '뼈', len(ARM.data.bones), '동작', [(a.name, tuple(a.frame_range)) for a in bpy.data.actions])
