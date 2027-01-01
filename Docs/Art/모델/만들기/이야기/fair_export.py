# 고른 스타카토(C)와 포르테(B)(2027-01-01)를 게임용으로 저장한다. 저장소 맨 위에서: blender -b --factory-startup -P fair_export.py -- Staccato|Forte [Assets/_Project/Art 대신 둘 폴더]
#   Characters/Fair/: fbx(동작 포함), 색판과 그늘판, 얼굴 그림 넷, 재질 둘, 동작 표, 프리팹. 프리팹에는 GuestFigure가 달려 있어 손님, 강도와 같은 코드로 움직인다
#   그림은 fair_people.py의 것 그대로이고, 뼈대와 동작의 도구는 boss_export.py, .meta와 재질은 강도 대장의 것에서 만든다
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/'); WHO, *R_ = sys.argv[sys.argv.index('--')+1:]; sys.argv = ['x', '--', '모형', *R_]; __file__ = os.path.abspath(ME+'/../구스토/gusto_export.py')
E_ = open(__file__, encoding='utf8').read(); exec(compile(E_[:E_.index("# ---------- 표정 ----------")].replace('S0 = 2048', 'S0 = 1024'), 'gusto_export.py', 'exec')); from mathutils import Euler
X_ = lambda f, a, b: (lambda t: t[t.index(a):t.index(b)])(open(f'{ME}/{f}.py', encoding='utf8').read())
exec(X_('people', 'def with_face', 'def scarf_cap')); exec(X_('big_gusto', 'BIG = {', 'def lord(')); exec(compile(X_('fair_people', 'WHITE, RED,', 'def forte('), 'fair_people.py', 'exec'))
CHEF_ = WHO == 'Staccato'; SIZE, WIDE, NAME = 1.5, 1.0, 'Char_'+WHO; N_ = 'Fair_'+WHO; W = np.array((1., 1., 1.)); TO = TO.replace('/Characters/Gusto', '/Characters/Fair'); BD = ART+'Characters/Bandit/'; os.makedirs(TO+'/Materials', exist_ok=True)
U_ = {}; exec(read(MK+'unity_id.py'), U_); fid = U_['fid']; gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'fair/'+n).hex; cid = lambda n: fid('AnimationClip', f'Rig_{WHO}|{n}')
# ---------- 얼굴: 머리에 붙는 그림은 모형이 아니라 s.flat에 모인다. 수염과 주름을 떼는 규칙도 거기에 맞춘다 ----------
def face(k, mood, hair, young=True, **new):
    back = with_face(k, hair=hair, hair2=(hair[1], None), **new); s = Lord(); human(s, k, mood); skin = FACE[k]['skin']; s.at = (*FACE[k]['at'], FACE[k]['size'][1]); back(); s.hair, s.skin = hair, skin; s.parts = [p for p in s.parts if p['col'][0] not in hair[:2]]; brow = s.at[1]+s.at[2]+.006
    def drop(q): z = sum(p[1] for p in q[1])/len(q[1]); return q[2] in (hair[0], hair[1], skin[1]) or q[2] == INK_ and (z > brow or z < .790 and mood == '보통')
    s.flat = [q for q in s.flat if not drop(q)]; return s
make = chef_C if CHEF_ else lord_B; brows_, flat_ = brows, flat_mouth
def mood_of(m):
    """표정 넷. 화난 얼굴은 눈썹을 모으고 입꼬리를 내린다. 먹는 얼굴은 눈을 감고 오물거린다"""
    global brows, flat_mouth
    try:
        if m == 'Angry': brows = lambda s, i, o, w=.0042, up=0: brows_(s, -.0075, .0035, w*1.1); flat_mouth = lambda s, w=.013, b=0, z=.7725: flat_(s, .015, .0042, z)
        s = make('웃음' if m in ('Happy', 'Eat') else '보통')
    finally: brows, flat_mouth = brows_, flat_
    if m == 'Eat': s.flat = [q for q in s.flat if q[2] not in ('7E2A2A', 'FFFDF4', 'E2706A') and not (q[2] == INK_ and sum(p[1] for p in q[1])/len(q[1]) < .795)]; s.stroke(s.head, [(-.009, .7745), (-.003, .7705), (.003, .7735), (.009, .7700), (.015, .7745)], .0021, up=.0028); [s.decal(s.head, P, (s.skin[1], None), .0012) for P in (oval(.044, .783, .0045, .0075),)]
    if m == 'Normal' and not CHEF_: s.stroke(s.head, [(-.012, .7725), (.002, .7700), (.016, .7725)], .0019, up=.0028)
    return s
def save(a, n): h, w = a.shape[:2]; im = bpy.data.images.new(n, w, h); im.pixels.foreach_set(np.dstack([a, np.ones((h, w))]).astype(np.float32).ravel()); sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGB'; sc.view_settings.view_transform = 'Standard'; im.save_render(f'{TO}/{n}.png', scene=sc)
for m in ('Normal', 'Happy', 'Angry', 'Eat'):
    s = mood_of(m); a = np.empty((S0, S0, 3)); a[:] = hx(s.skin[0])
    for up, P, c in sorted(s.flat, key=lambda q: q[0]): fill(a, P, c)
    save(a, f'T_{N_}_Face_{m}')
# ---------- 모형 ----------
boss = mood_of('Normal'); old = [p['v'].copy() for p in boss.parts]; BIG['F'] = {**BIG['A'], '몸': [(.27, 1.24, 1.30, 1.06), (.38, 1.42, 1.48, 1.14), (.49, 1.56, 1.60, 1.20), (.60, 1.40, 1.40, 1.14), (.73, 1.08, 1.04, 1.03)]}; CHEF_ or fatten(boss, 'F'); cols, V, FA, UV, MI, BW = {}, [], [], [], [], []; c0 = np.array((.002, -.024, .752)); base = 0; K0 = Vector((-.392, -.016, .655))      # 오른손이 쥐는 자리
if CHEF_:      # 칼: 쉬는 자세에서 자루가 손에 있고 날이 앞(-y)을 본다
    k = len(boss.parts); x, y, z = K0; B_ = lambda p: {'Knife': 1}
    boss.sweep([(x, y+.034, z), (x, y-.028, z)], [(.0090, .0080)]*2, ('7A4A2C', '52301B'), B_, 1.4, n=10, k=2); boss.sweep([(x, y-.024, z), (x, y-.033, z)], [(.013, .009)]*2, STEEL, B_, 1.2, n=10, k=2); boss.sweep([(x, y-.032, z-.002), (x, y-.095, z-.004), (x, y-.170, z+.008)], [(.0165, .0030), (.0200, .0030), (.002, .001)], STEEL, B_, 1.5, n=10, k=4); old += [p['v'].copy() for p in boss.parts[k:]]
for i_, p in enumerate(boss.parts):
    v = np.array(old[i_] if i_ < len(old) else p['v']); big = np.array(p['v']); w0 = p['bone'](v[0]); head_ = bool(w0.get('Head')); ci = cols.setdefault(tuple(p['col']), len(cols)); isf = p is boss.head
    for f in p['f']:
        for j in range(1, len(f)-1):
            t = (f[0], f[j], f[j+1]); m = np.cross(v[t[1]]-v[t[0]], v[t[2]]-v[t[0]]); q = np.linalg.norm(m); c = v[list(t)].mean(0)
            if q < 1e-10: continue
            m /= q
            if p['ink'] == 0 and 'face' not in p and m @ ((c[0], -.02, 0) if abs(c[0]) > .07 else (0, -1, .3)) <= 0: continue      # 외곽선이 없어야 하는 작은 것은 보이는 쪽 면만
            front = isf and m[1] < -.05 and c[1] < -.03; FA.append([base+i for i in t]); MI.append(int(front)); UV += [((v[i][0]-X0)/SPAN, (v[i][2]-Z0)/SPAN) if front else ((ci % 8+.5)/8, (ci//8+.5)/8) for i in t]
    V += [c0+(q-c0)*HEAD_UP if head_ else q for q in big]; BW += [p['bone'](q) for q in v]; base += len(v)
LIFT = -min(q[2] for q, w in zip(V, BW) if 'Knife' not in w); V = [q+np.array((0, 0, LIFT)) for q in V]; assert len(cols) <= 64, len(cols)
C, D = (np.zeros((256, 256, 3)) for _ in range(2))
for (c, d), i in cols.items(): y, x = i//8*32, i % 8*32; C[y:y+32, x:x+32] = hx(c); D[y:y+32, x:x+32] = hx(d or c)
save(C, f'T_{N_}_Color'); save(D, f'T_{N_}_Shade')
exec(X_('boss_export', 'ARM.animation_data_clear()', 'me = bpy.data.meshes.new(NAME)').replace('Rig_BanditBoss', 'Rig_'+WHO))
if CHEF_:
    bpy.ops.object.mode_set(mode='EDIT'); b = ARM.data.edit_bones.new('Knife'); b.head = K0+Vector((0, 0, LIFT)); b.tail = b.head+Vector((0, 0, .1)); b.parent = ARM.data.edit_bones[MX+'RightHand']; bpy.ops.object.mode_set(mode='OBJECT'); ARM.pose.bones['Knife'].rotation_mode = 'QUATERNION'
exec(X_('boss_export', 'me = bpy.data.meshes.new(NAME)', '# ---------- 동작: ').replace('M_Bandit_Boss', 'M_'+N_).replace('nm = MX+b', "nm = b if b == 'Knife' else MX+b"))
# ---------- 동작. 좌표는 쉬는 자세의 것이다. 조리대의 윗면은 1배로 TOP (자리의 크기 1.5) ----------
exec(compile(X_('boss_export', "X_ = open(ME+'/guard_export.py'", 'BENCH, BACK').replace('X_ = open', 'G_ = open').replace('X_[X_.index', 'G_[G_.index').replace('X_.index', 'G_.index').replace('REST = dict(', 'REST = dict(ky=0, kp=0, '), 'boss_export.py', 'exec'))
if CHEF_:
    REST |= dict(L=(.165, -.040, .470), R=(-.161, -.040, .470)); body_pose = pose
    def pose(**kw):      # 칼은 손에 붙어 다니되 방향은 따로 정한다: ky 옆으로, kp 끝을 아래로
        body_pose(**kw); P = {**REST, **kw}; h = ARM.pose.bones[MX+'RightHand']; at = h.matrix @ h.bone.matrix_local.inverted() @ (K0+Vector((0, 0, LIFT))); b = ARM.pose.bones['Knife']; b.matrix = Matrix.Translation(at) @ Matrix.Rotation(R(P['ky']), 4, 'Z') @ Matrix.Rotation(R(P['kp']), 4, 'X') @ Matrix.Translation(-K0-Vector((0, 0, LIFT))) @ b.bone.matrix_local; bpy.context.view_layer.update()
TOP = .9633/SIZE-LIFT; wave = lambda f, n, p=0: math.sin(TAU*(f/n+p)); exec(X_('boss_export', 'IDLE0 = idle(0)', 'BEND = dict').replace('IDLE0 = idle(0); ', '').replace('.205, -.050', '.178, -.050').replace('-.201, -.050', '-.174, -.050'))
if CHEF_:      # 서 있을 때는 두 손을 조리대에 얹고, 만들 때는 빠르게 탁탁탁 썰고 왼손으로 얹는다
    REST |= dict(ky=38, kp=4); WAIT = dict(L=(.115, -.225, TOP+.040), R=(-.120, -.215, TOP+.046), fistL=.25, fistR=1, lean=3, nod=3)
    idle = lambda f: {**WAIT, 'hip': -.003+.002*wave(f, 90), 'lean': 3+.8*wave(f, 90), 'nod': 3-.6*wave(f, 90), 'look': 4*wave(f, 90, .16)-4*wave(0, 90, .16)}
    HOLD = dict(L=(.062, -.238, TOP+.050), R=(-.085, -.222, TOP+.050), fistL=.7, fistR=1, lean=10, nod=12, hip=-.012, ky=55, kp=6); CUT = lambda x: {**HOLD, 'R': (-.085+x, -.222, TOP+.050), 'L': (.062+x, -.238, TOP+.050)}; RAISE = lambda x: {**HOLD, 'R': (-.090+x, -.215, TOP+.115), 'L': (.066+x, -.238, TOP+.050), 'kp': -16, 'lean': 8}
    PUT = {**HOLD, 'L': (.020, -.262, TOP+.100), 'R': (-.120, -.200, TOP+.060), 'fistL': .5, 'look': 4, 'lean': 13}; GRAB = {**HOLD, 'L': (.150, -.205, TOP+.055), 'R': (-.120, -.200, TOP+.060), 'look': 14, 'nod': 8, 'yaw': 5}
    make_ = keyed([(0, RAISE(0)), (3, CUT(0)), (6, RAISE(.010)), (9, CUT(.010)), (12, RAISE(.020)), (15, CUT(.020)), (20, GRAB), (26, PUT), (29, {**PUT, 'L': (.020, -.262, TOP+.070)}), (34, RAISE(0))]); CLIPS = (('Idle', 90, idle), ('Walk', RUN, walk), ('Make', 34, make_))
else:      # 배에 손을 얹고 서 있다가, 몸을 젖히고 어깨를 들썩이며 크게 웃는다
    WAIT = dict(L=(.190, -.120, .520), R=(-.186, -.120, .520), fistL=.35, fistR=.35, lean=-4, nod=2)
    idle = lambda f: {**WAIT, 'hip': -.004+.002*wave(f, 90), 'lean': -4+1.0*wave(f, 90), 'nod': 2-.6*wave(f, 90), 'look': 5*wave(f, 90, .16)-5*wave(0, 90, .16)}
    def laugh_(f):
        u = ease(f/10)*(1-ease((f-58)/14)); h = math.sin(TAU*f/8)*ease((f-8)/4)*(1-ease((f-54)/6)); m = mixd({**REST, **WAIT}, {**REST, 'L': (.285, -.120, .610), 'R': (-.281, -.120, .610), 'fistL': .1, 'fistR': .1, 'lean': -12, 'nod': -9, 'hip': -.014}, u); m['lean'] += 2.2*h; m['hip'] += .006*h; m['nod'] -= 2.5*h; m['L'] = (m['L'][0], m['L'][1], m['L'][2]+.010*h); m['R'] = (m['R'][0], m['R'][1], m['R'][2]+.010*h); return m
    CLIPS = (('Idle', 90, idle), ('Walk', RUN, walk), ('Laugh', 72, laugh_))
ARM.animation_data_create(); exec(X_('boss_export', 'for n, end, fn in CLIPS:', "print('RESULT 대장 삼각형'")); print('RESULT', WHO, '삼각형', len(FA), '색', len(cols), '뼈', len(ARM.data.bones), '올림', round(LIFT, 4), '키', round(max(q[2] for q, w in zip(V, BW) if 'Knife' not in w)*SIZE, 2), '동작', [(a.name, tuple(a.frame_range)) for a in bpy.data.actions])
# ---------- .meta, 재질, 동작 표, 프리팹: 강도 대장의 것에서 이름과 번호만 바꾼다 ----------
OLD = {'AC_BanditBoss.controller': f'AC_{WHO}.controller', 'Bandit_Boss.prefab': N_+'.prefab', 'Char_Bandit_Boss.fbx': NAME+'.fbx', **{f'T_Bandit_Boss_{q}.png': f'T_{N_}_{q}.png' for q in ('Color', 'Shade', 'Face_Normal', 'Face_Happy', 'Face_Angry', 'Face_Eat')}, **{f'Materials/M_Bandit_Boss_{q}.mat': f'Materials/M_{N_}_{q}.mat' for q in ('Body', 'Face')}}
g_of = lambda p: re.search(r'^guid: (\w+)', read(p), re.M)[1]; MAP = {g_of(BD+a+'.meta'): gid(b) for a, b in OLD.items()}
def conv(t):
    for a, b in MAP.items(): t = t.replace(a, b)
    return t.replace('Char_Bandit_Boss', NAME).replace('AC_BanditBoss', 'AC_'+WHO).replace('Rig_BanditBoss', 'Rig_'+WHO).replace('Bandit_Boss', N_)
for a, b in OLD.items():
    m = conv(read(BD+a+'.meta'))
    if a.endswith('.fbx'):
        one = re.search(r'    - serializedVersion: 16\n      name: Walk\n.*?(?=    - serializedVersion: 16\n|    isReadable)', m, re.S)[0]; c_ = ''.join(re.sub(r'lastFrame: \d+', f'lastFrame: {k}', re.sub(r'internalID: \S+', f'internalID: {cid(c)}', one.replace('name: Walk', 'name: '+c).replace('|Walk', '|'+c))) for c, k, _ in CLIPS); m = re.sub(r'    clipAnimations:\n.*?(?=    isReadable)', lambda _: '    clipAnimations:\n'+c_, m, count=1, flags=re.S)
    text(f'{TO}/{b}.meta', m)
smr = lambda n: str(fid('SkinnedMeshRenderer', f'//RootNode/root/{n}/SkinnedMeshRenderer')); p = read(BD+'Bandit_Boss.prefab'); assert smr('Char_Bandit_Boss') in p; p = conv(p.replace(smr('Char_Bandit_Boss'), smr(NAME))); p = re.sub(r'(m_LocalScale\.[xyz]\n\s+value: )\S+', lambda m: m[1]+str(SIZE), p); p = re.sub(r'strideSpeed: \S+', 'strideSpeed: %.3f' % (STRIDE/SIZE), p); text(f'{TO}/{N_}.prefab', p)      # FairStage가 자리의 크기(보통 1)를 여기에 곱한다
srgb = lambda q: q*12.92 if q <= .0031308 else 1.055*q**(1/2.4)-.055; rat = [srgb(min(1, b/a)) for a, b in zip(lin(hx(boss.skin[0])), lin(hx(boss.skin[1])))]
for q in ('Body', 'Face'): t = conv(read(f'{BD}Materials/M_Bandit_Boss_{q}.mat')); text(f'{TO}/Materials/M_{N_}_{q}.mat', re.sub(r'_ShadeColor: \{.*?\}', '_ShadeColor: {r: %.4f, g: %.4f, b: %.4f, a: 1}' % tuple(rat), t) if q == 'Face' else t)
# 동작 표: 대장의 것에서 상태 셋만 남긴다
docs = re.split(r'(?=^--- !u!)', read(BD+'AC_BanditBoss.controller'), flags=re.M); st = {re.search(r'  m_Name: (\w+)', d)[1]: d for d in docs if d.startswith('--- !u!1102')}; id_ = lambda d: re.match(r'--- !u!\d+ &(-?\d+)', d)[1]; third = CLIPS[2][0]; keep = {'Idle': st['Idle'], 'Walk': st['Walk'], third: st['SitIdle'].replace('m_Name: SitIdle', 'm_Name: '+third)}
keep = {n: re.sub(r'  m_Motion: \{.*?\}', f'  m_Motion: {{fileID: {cid(n)}, guid: {gid(NAME+".fbx")}, type: 3}}', d) for n, d in keep.items()}; sm = next(d for d in docs if d.startswith('--- !u!1107')); ids = [id_(d) for d in keep.values()]; kids = ''.join(f'  - serializedVersion: 1\n    m_State: {{fileID: {i}}}\n    m_Position: {{x: 300, y: {70*k}, z: 0}}\n' for k, i in enumerate(ids)); sm = re.sub(r'  m_ChildStates:\n.*?(?=  m_ChildStateMachines)', '  m_ChildStates:\n'+kids, sm, flags=re.S); assert f'm_DefaultState: {{fileID: {ids[0]}}}' in sm
text(f'{TO}/AC_{WHO}.controller', docs[0]+conv(next(d for d in docs if d.startswith('--- !u!91')))+sm+''.join(keep.values()))
for d, q in ((TO, '폴더'), (TO+'/Materials', '재질폴더')): text(d+'.meta', re.sub(r'^guid: \w+', 'guid: '+gid(q), read(ART+'Characters/Guests/Materials.meta'), count=1, flags=re.M))
print('RESULT 끝', WHO)
