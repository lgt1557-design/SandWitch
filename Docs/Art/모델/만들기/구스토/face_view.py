# 구스토의 얼굴 후보를 찍는다. 실행(저장소 맨 위에서): blender -b --factory-startup --python face_view.py -- <seat|line|acts|turn|faces> <그림 폴더> [1,2,3]
#   view.py와 같고 얼굴만 face.py의 것이다. faces: 의자에 앉은 채로 보통, 욕심, 웃음 (face_1_보통.png ...). seat 다음에 성/game.py로 게임 화면을 얹는다
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); A_ = sys.argv[sys.argv.index('--')+1:]; FACES = A_[0] == 'faces'
if FACES: A_[0] = 'seat'
if len(A_) < 3: A_.append('1,2,3')
sys.argv = ['x', '--', *A_]; V_ = open(HERE_+'/view.py', encoding='utf8').read()
def sw(a, b): global V_; assert V_.count(a) >= 1, a; V_ = V_.replace(a, b)
sw("exec(open(MK+'구스토/gusto.py', encoding='utf8').read());", "exec(open(MK+'구스토/gusto.py', encoding='utf8').read()); exec(open(MK+'구스토/face.py', encoding='utf8').read());")
sw("act(a, f); N += place_lord(LORD[k]", "act(a, f); N += place_lord(make_H(k, {'Idle': '욕심', 'Meal4': '먹기', 'Content': '웃음', 'Clear': '웃음', 'Sleep': '웃음'}[a])")
# 샌드위치: 게임(WitchMeal.cs)처럼 Food 뼈의 자리에 세워 든다. 뼈의 x가 입 쪽, z가 빵 윗면 쪽이고 원점은 바닥 가운데다 (길이와 두께는 마녀3/meal.py와 Food_Basic.fbx의 값)
FOOD_ = """
LEN_, THICK_, WIDE_ = .62*.85/2.75, .21*.85/2.75, .19*.85/2.75      # Food_Basic.fbx에서 잰 빵과 속재료 한 겹씩
def food_frame():
    M = np.array(ARM.matrix_world @ ARM.pose.bones['Food'].matrix); X, Y, Z = (M[:3, i]/np.linalg.norm(M[:3, i]) for i in range(3)); return M[:3, 3], -X, -Y, Z      # Unity와 Blender는 뼈의 x가 반대다
def held_food():
    s = Lord(); O, X, Y, Z = food_frame(); sg = lambda c, e: math.copysign(abs(c)**e, c)
    for z0, z1, k, c in ((0, .36, 1., ('DE9A45', 'A9662A')), (.34, .46, 1.05, ('F2C14E', 'C9952E')), (.44, .60, 1.08, ('8FBF4A', '5E9B3A')), (.58, 1., 1., ('DE9A45', 'A9662A'))):
        R = [[O+X*(LEN_/2*k*q*sg(math.cos(a), .75))+Y*(WIDE_/2*k*q*sg(math.sin(a), .75))+Z*(THICK_*z) for a in (TAU*i/40 for i in range(40))] for z, q in ((z0, .90), (z0+(z1-z0)*.25, 1.), (z0+(z1-z0)*.7, 1.), (z1, .90))]; s.rings(R, c, 'Root', 1.4)
    return s
def posed(p, P):      # 부품 하나를 지금 자세로 (place_lord와 같은 셈. 키우고 옮기기 전)
    v = p['v']; v = np.array((.002, -.024, .752))+(v-np.array((.002, -.024, .752)))*HEAD_UP if p['bone'](v[0]).get('Head') else v; hv = np.c_[v, np.ones(len(v))]; out = np.zeros_like(v)
    for k, x in enumerate(p['v']):
        for b, w in p['bone'](x).items():
            if w: out[k] += w*(P[b] @ hv[k])[:3]
    return out
def bones_(): return {b.name.replace(MX, ''): np.array(ARM.matrix_world @ b.matrix @ b.bone.matrix_local.inverted() @ ARM.matrix_world.inverted()) for b in ARM.pose.bones}
MOUTH_Z = {'1': .769, '2': .760, '3': .768}
def reach():      # 첫 입에서 입 쪽 끝이 입에 가장 가까운 때와 거리. 1배 기준의 값에 2.75를 곱하면 게임의 크기다
    act('Meal4', 1); out = {}; W = {}
    for k in WHO:
        s = LORD[k]; j = s.parts.index(s.head); i = min(range(len(s.head['v'])), key=lambda i: np.linalg.norm(s.head['v'][i]-np.array((.002, -.13, MOUTH_Z[k])))); lip = {'v': s.head['v'][i:i+1], 'bone': s.head['bone']}; row = []
        for f in range(11, 20):      # 입으로 올린 뒤, 첫 입까지
            act('Meal4', f); O, X, Y, Z = food_frame(); m = posed(lip, bones_())[0]; e = m-O; row.append((float(LEN_/2-e@X), f, float(e@Y), float(e@Z/THICK_)))
        best = max(row); out[k] = best; act('Meal4', best[1]); O, X, Y, Z = food_frame(); P = bones_(); hide = []
        for p in s.parts:
            if p['bone'](p['v'][0]).get('Head') and p['ink']:
                q = posed(p, P)-O; inn = (abs(q@X) < LEN_/2)*(abs(q@Y) < WIDE_/2)*(q@Z > 0)*(q@Z < THICK_)
                if inn.any(): hide.append((s.parts.index(p), p['col'][0], int(inn.sum()), len(q), round(float((LEN_/2-(q@X)[inn]).max()*2.75), 3)))
        print('RESULT', k, '때', best[1], '| 샌드위치 끝이 입술을 지난 깊이(게임 m)', round(best[0]*2.75, 3), '| 옆으로', round(best[2]*2.75, 3), '| 두께의 어디', round(best[3], 2), '| 샌드위치 안에 든 부품(번호, 색, 점, 전체, 깊이)', hide)
    act('Meal4', best[1]); O, X, Y, Z = food_frame(); dg = bpy.context.evaluated_depsgraph_get(); o = next(o for o in WOBS if o.name.startswith('Char_Witch')); e = o.evaluated_get(dg); me = e.to_mesh(); V = [e.matrix_world @ v.co for v in me.vertices]; gi = {o.vertex_groups[MX+'Head'].index}; hd = [sum(g.weight for g in v.groups if g.group in gi) > .5 for v in me.vertices]; T = BVHTree.FromPolygons(V, [tuple(p.vertices) for p in me.polygons if all(hd[i] for i in p.vertices)])
    hv = [sum(g.weight for g in v.groups if 'Hand' in o.vertex_groups[g.group].name) > .5 for v in me.vertices]; up_ = lambda Q: round(max((float((q-O)@Z) for q in Q if abs((q-O)@X) < LEN_*.45 and abs((q-O)@Y) < WIDE_*.4), default=0)/THICK_, 2)
    print('RESULT 손이 빵을 뚫은 높이 (0 = 바닥, 1 = 윗면)', {'마녀': up_([np.array(v) for v, k in zip(V, hv) if k]), **{k: up_([q for p in LORD[k].parts if any('Hand' in b for b in p['bone'](p['v'][-1])) for q in posed(p, bones_())]) for k in WHO}})
    for tag, z in (('빵 바닥', .15), ('가운데', .5), ('빵 윗면', .85)):      # 샌드위치 안의 세 높이에서 입 쪽으로 쏘아 얼굴까지 재고, 샌드위치 끝을 뺀다. 음수면 끝이 얼굴 안에 들어가 있다
        o_ = O-X*(LEN_*.5)+Z*THICK_*z; g = {}
        h = T.ray_cast(Vector(o_), Vector(X)); g['마녀'] = h[3]
        for k in WHO:
            P = bones_(); h = [BVHTree.FromPolygons([Vector(q) for q in posed(p, P)], p['f']).ray_cast(Vector(o_), Vector(X))[3] for p in LORD[k].parts if p['bone'](p['v'][0]).get('Head') and p['ink']]; g[k] = min((q for q in h if q is not None), default=None)
        print('RESULT 틈(게임 m)', tag, {k: v if v is None else round((v-LEN_)*2.75, 3) for k, v in g.items()})
    return {k: v[1] for k, v in out.items()}
"""
sw("LORD = {k: MAKE_[k]() for k in WHO}", FOOD_+"LORD = {k: MAKE_[k]() for k in WHO}")
sw("best = max(range(20, 80)", "RE_ = reach(); best = RE_[WHO[0]]; _ = max(range(20, 21)")
sw("if a == 'Meal4': q = [ARM.matrix_world @ ARM.pose.bones[MX+h+'HandMiddle2'].head for h in ('Left', 'Right')]; N += place_lord(sandwich((q[0]+q[1])/2+Vector((0, -.006, .012))),", "if a == 'Meal4': N += place_lord(held_food(),")
if FACES:
    i = V_.index("if MODE == 'seat':\n    act('Idle', 1)"); j = V_.index("elif MODE == 'turn'"); V_ = V_[:i]+"""if MODE == 'seat':
    act('Idle', 1)
    for k in WHO:
        for m in ('보통', '욕심', '웃음'): only(place_lord(make_H(k, m), k+m, *SEAT)); shoot(f'{SHOTS}/face_{k}_{m}.png', FC, size=(720, 720))
"""+V_[j:]; V_ = V_.replace("def only(names):", "FC = ((-1.80, .9, 2.02), (-.05, .985, -.055), 17.5, 0)\ndef only(names):")
exec(compile(V_, 'view.py', 'exec'))
