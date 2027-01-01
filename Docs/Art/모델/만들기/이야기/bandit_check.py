# Assets에 넣은 강도단을 다시 읽어 확인한다. 저장소 맨 위에서: blender -b --factory-startup -P bandit_check.py -- <그림 폴더> 나란히|대장동작|옆|걷기|앉기|위에서|부하|재기
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); A_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(A_[0]).replace('\\', '/'); WHAT = A_[1]
exec(open(HERE_+'/kit.py', encoding='utf8').read()); import re; B_ = open(HERE_+'/big_gusto.py', encoding='utf8').read(); exec(B_[B_.index('BIG = {'):B_.index('def lord(')]); BD = ART+'Characters/Bandit/'; SG = ART+'Characters/Guard/Shop/'
before = set(bpy.data.actions); MODEL = {'Boss': fbx(BD+'Char_Bandit_Boss.fbx')}; BACT = {a.name.split('|')[-1].split('.')[0]: a for a in bpy.data.actions if a not in before}; print('RESULT 동작', {n: tuple(a.frame_range) for n, a in BACT.items()}); MODEL.update({k: fbx(BD+f'Char_Bandit_Thug_{k}.fbx') for k in 'ABC'}); MODEL['Guard'] = fbx(SG+'Char_ShopGuard_Captain.fbx')
for ob in MODEL.values(): [setattr(o, 'hide_render', True) for o in ob]
rat = tuple(float(x) for x in re.search(r'_ShadeColor: \{r: (\S+), g: (\S+), b: (\S+),', open(BD+'Materials/M_Bandit_Boss_Face.mat', encoding='utf8').read()).groups()); LOOK = 'ABCACBAC'
def posed(m, clip, f): r = next(o for o in MODEL[m] if o.type == 'ARMATURE'); r.animation_data_create(); a = (BACT if m == 'Boss' else GACT)[clip]; r.animation_data.action = a; r.animation_data.action_slot = a.slots[0]; sc.frame_set(int(a.frame_range[0])+f); bpy.context.view_layer.update(); return r
def shade(x, y=0): return quad('그늘', [(x+.40*math.cos(t), y+.22*math.sin(t), .004) for t in np.linspace(0, TAU, 40)[:-1]], '8D7E62')
def who(n, clip='Idle', f=0, x=0, y=0, turn=12, face='Normal', z=0):      # n = Boss, Guard, 1~8
    m = n if isinstance(n, str) else LOOK[n-1]; posed(m, clip, f); k = {'Boss': 1.75, 'Guard': 1.6}.get(m, 1.5); t = math.radians(turn); c, q = math.cos(t), math.sin(t); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); o = next(o for o in MODEL[m] if o.type == 'MESH'); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); w = bpy.data.objects.new('tmp', bpy.data.meshes.new_from_object(e)); w.matrix_world = e.matrix_world; v, nn, uv, mi = tris(w); clear_(w); COUNT[0] += 1; i_ = COUNT[0]
    if n == 'Boss': M = (toon(f'B{i_}', BD+'T_Bandit_Boss_Color.png', edge=.12, shadow=0, shadetex=BD+'T_Bandit_Boss_Shade.png'), toon(f'F{i_}', BD+f'T_Bandit_Boss_Face_{face}.png', shade=rat, edge=.12, shadow=0))
    else: T = SG+'T_ShopGuard_Captain_' if n == 'Guard' else BD+f'T_Bandit_Thug{n}_'; M = (toon(f'B{i_}', T+('Color_1' if n == 'Guard' else 'Color')+'.png', shade=SHADE, edge=.12, shadow=0), toon(f'F{i_}', T+f'Face_{face}.png', shade=SHADE, edge=.05, shadow=0))
    return [soup(f'W_{i_}_{i}', v[mi == i] @ Z.T*k+np.array((x, y, z)), nn[mi == i] @ Z.T, uv[mi == i], M[i], True, 1.2 if n != 'Boss' else 2).name for i in (0, 1)]+([shade(x, y)] if z == 0 else [])
def stool(x, y=0, turn=0):      # 손님이 앉는 의자의 높이 0.42m. 발 디딘 자리에서 0.24m 뒤
    t = math.radians(turn); P = [(dx, dy, z) for z in (.0, .42) for dx, dy in ((-.16, .10), (.16, .10), (.16, .38), (-.16, .38))]; V_ = [(x+a*math.cos(t)-b*math.sin(t), y+a*math.sin(t)+b*math.cos(t), z) for a, b, z in P]; return [plain('의자', V_, [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], '9A6B42', '6E4A2C', line=1.2)]
V = lambda h, z=2.35, w=16: ((0, -16, z), (0, 16, -1.52), 2*math.degrees(math.atan(h/16)), 0); wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1); L = [quad('바닥', [(-14, -9, 0), (14, -9, 0), (14, 9, 0), (-14, 9, 0)], 'A89878')]; near = lambda w, x, y=0, t=12: shopper(w, x, y, 0, 1.5, t)+[shade(x, y)]; top = lambda a, z, o: (lambda d: (tuple(Vector(a)-d*17), tuple(d), z, 0))(Vector((0, math.cos(math.radians(o)), -math.sin(math.radians(o)))))
if WHAT == '나란히':
    L += near('Farmer', -5.2)+near('Witch', -4.15)+who('Guard', x=-3.0)+who('Boss', x=-1.75)+[n for i in range(1, 7) for n in who(i, x=-1.75+1.08*i)]; stand(36); L += place_lord(fat('B'), 'gu', 1.5, (5.9, 0, .10), math.radians(12), 1.28)+[shade(5.9)]; snap('나란히', L, False, V(1.50, 2.55), (3000, 690))
if WHAT == '대장동작':
    for i, (c, f, e) in enumerate((('Idle', 20, 'Normal'), ('Idle', 20, 'Happy'), ('Angry', 0, 'Angry'), ('Angry', 10, 'Angry'), ('Angry', 15, 'Angry'), ('Angry', 28, 'Angry'), ('Idle', 20, 'Eat'))): L += who('Boss', c, f, -3.9+1.3*i, turn=6, face=e)
    snap('대장동작', L, False, V(1.25, 2.40), (2400, 640))
if WHAT == '옆':
    for i, (c, f, e) in enumerate((('SitDown', 5, 'Normal'), ('SitDown', 11, 'Normal'), ('SitDown', 19, 'Normal'), ('SitIdle', 0, 'Normal'), ('SitEat', 8, 'Eat'), ('StandUp', 13, 'Happy'), ('StandUp', 36, 'Happy'), ('StandUp', 54, 'Happy'), ('Angry', 10, 'Angry'), ('Angry', 15, 'Angry'))): x = -5.4+1.2*i; L += who('Boss', c, f, x, turn=65, face=e)+(stool(x, 0, 65) if i < 7 else [])
    snap('옆', L, False, V(1.25, 2.40), (3000, 620))
if WHAT == '걷기':
    for i in range(8): L += who('Boss', 'Walk', round(i*22/8), -4.6+1.3*i, turn=62)
    snap('걷기', L, False, V(1.25, 2.40), (2600, 620))
if WHAT == '앉기':      # 한 줄 상처럼: 대장과 부하 셋
    for i, (n, c, f, e) in enumerate((('Boss', 'SitIdle', 30, 'Normal'), (1, 'SitIdle', 20, 'Normal'), (2, 'SitEat', 7, 'Eat'), (3, 'SitEat', 25, 'Happy'), ('Boss', 'SitEat', 8, 'Eat'), ('Boss', 'StandUp', 13, 'Happy'))): x = -3.4+1.35*i; L += who(n, c, f, x, turn=0, face=e)+stool(x)
    snap('앉기', L, False, V(1.20, 2.20), (2500, 660))
if WHAT == '위에서':
    L += near('Farmer', -3.6, 0, 0)+near('Witch', -2.3, 0, 0)+who('Boss', x=-.6, y=-.2, turn=-15); [L.extend(who(i+1, x=x, y=y, turn=-15)) for i, (x, y) in enumerate(((.8, .8), (.8, -.6), (1.9, .8), (1.9, -.6), (3.0, .8), (3.0, -.6), (4.1, .8), (4.1, -.6)))]; snap('위에서', L, False, top((.3, 0, .6), 15, 58), (2200, 1000))
if WHAT == '부하':
    for i in range(1, 9): L += who(i, x=-4.9+1.1*i, turn=8, face=('Normal', 'Happy', 'Angry', 'Eat')[(i-1) % 4])
    snap('부하', L, False, V(1.20, 2.30), (2500, 600))
if WHAT == '재기':
    o = next(o for o in MODEL['Boss'] if o.type == 'MESH'); pt = lambda: np.array([tuple(o.matrix_world @ v.co) for v in o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.vertices]); nm = {g.index: g.name for g in o.vertex_groups}; hip = np.array([nm[max(v.groups, key=lambda g: g.weight).group] in (MX+'Hips', MX+'LeftUpLeg', MX+'RightUpLeg') for v in o.data.vertices]); ENDS = {}
    for c, a in BACT.items():
        n = int(a.frame_range[1]-a.frame_range[0]); lo = []; jump = 0; old = None
        for f in range(0, n+1, 3 if n > 50 else 2): r = posed('Boss', c, f); z = pt(); lo.append((z[:, 2].min(), z[:, 2].max()))
        for f in (0, n): ENDS[c, f == 0] = {b.name: b.matrix.copy() for b in posed('Boss', c, f).pose.bones}
        dif = lambda p, q: round(max(abs(x-y) for k in p for s, t in zip(p[k], q[k]) for x, y in zip(s, t)), 4); print('RESULT', c, '장', n, '바닥', round(float(min(q[0] for q in lo)), 3), '~', round(float(max(q[0] for q in lo)), 3), '높이', round(float(max(q[1] for q in lo))*1.75, 2), '처음과 끝의 차이', dif(ENDS[c, True], ENDS[c, False]))
    print('RESULT 이어짐: 서기→앉기', dif(ENDS['Idle', True], ENDS['SitDown', True]), '앉기→앉아있기', dif(ENDS['SitDown', False], ENDS['SitIdle', True]), '앉아있기→일어나기', dif(ENDS['SitIdle', True], ENDS['StandUp', True]), '일어나기→서기', dif(ENDS['StandUp', False], ENDS['Idle', True]))
    posed('Boss', 'SitIdle', 0); z = pt(); s = lambda u: round(float(z[hip & (z[:, 1] > .24/1.75-u), 2].min())*1.75, 3); print('RESULT 앉은 엉덩이의 높이(m)', s(.03), '의자 앞 끝의 코트 자락', s(.05), '손 높이', [round(MODEL['Boss'][0].id_data and next(q for q in MODEL['Boss'] if q.type == 'ARMATURE').pose.bones[MX+h+'Hand'].head.z*1.75, 2) for h in ('Left', 'Right')]); g = posed('A', 'SitIdle', 0); print('RESULT 손님의 앉은 손 높이', [round((g.matrix_world @ g.pose.bones[h+'Hand'].head).z*1.5, 2) for h in ('Left', 'Right')], '손 앞뒤', round((g.matrix_world @ g.pose.bones['LeftHand'].head).y*1.5, 2), '대장', round(next(q for q in MODEL['Boss'] if q.type == 'ARMATURE').pose.bones[MX+'LeftHand'].head.y*1.75, 2))
    step = 2.4/1.75/30; slip = []
    for h in ('Left', 'Right'): P = [(lambda b: (b.head.y, b.head.z))(posed('Boss', 'Walk', f).pose.bones[MX+h+'Foot']) for f in range(23)]; m = min(p[1] for p in P); slip += [abs((b[0]-a_[0])-step) for a_, b in zip(P, P[1:]) if a_[1] < m+.006 and b[1] < m+.006]
    print('RESULT 딛는 발이 한 장에 미끄러지는 길', round(max(slip), 4), '딛는 장', len(slip), '뼈대가 손님과 같은가', [sorted(b.name for b in next(q for q in MODEL[k] if q.type == 'ARMATURE').data.bones) == sorted(b.name for b in next(q for q in _f if q.type == 'ARMATURE').data.bones) for k in 'ABC'], '대장의 배율', tuple(round(x, 3) for x in next(q for q in MODEL['Boss'] if q.type == 'ARMATURE').scale))
print('RESULT 끝', WHAT)
