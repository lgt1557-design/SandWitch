# 뽑은 Char_Gusto.fbx를 다시 읽어 마녀(Char_Witch.fbx)의 동작을 입혀 본다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 뼈|동작|의자 <그림 폴더> [Char_Gusto가 있는 Art 폴더]
#   뼈: 두 FBX의 뼈 이름, 부모, 자리, 방향을 견준다 / 동작: 스물네 동작의 가운데 장면 / 의자: 성의 게임 화면 (raw_G*.png 다음에 성/game.py)
import sys, os, math; sys.dont_write_bytecode = True; MODE, SHOTS, *R_ = sys.argv[sys.argv.index('--')+1:]; SHOTS = os.path.abspath(SHOTS).replace('\\', '/'); ROOT = os.getcwd().replace('\\', '/')+'/'; MK = ROOT+'Docs/Art/모델/만들기/'; GA_ = (os.path.abspath(R_[0]).replace('\\', '/') if R_ else ROOT+'Assets/_Project/Art')+'/Characters/Gusto/'
if MODE == '뼈':
    from io_scene_fbx import parse_fbx
    def bones(p):
        root, _ = parse_fbx.parse(p); out, name, par = {}, {}, {}
        for e in root.elems:
            if e.id == b'Objects':
                for m in e.elems:
                    if m.id == b'Model' and m.props[2] in (b'LimbNode', b'Null'): name[m.props[0]] = m.props[1].split(b'\0')[0].decode(); out[m.props[0]] = {q.props[0].decode(): q.props[4:] for z in m.elems if z.id == b'Properties70' for q in z.elems if q.props[0].startswith(b'Lcl') or b'Rotation' in q.props[0]}
            if e.id == b'Connections':
                for c in e.elems: par.setdefault(c.props[1], c.props[2])
        return {name[k]: (name.get(par.get(k)), v) for k, v in out.items()}
    a, b = bones(ROOT+'Assets/_Project/Art/Characters/Witch/Char_Witch.fbx'), bones(GA_+'Char_Gusto.fbx'); worst = {}
    for n in a:
        assert n in b, ('없음', n); assert a[n][0] == b[n][0], ('부모', n)
        for k in set(a[n][1]) | set(b[n][1]):
            x, y = a[n][1].get(k), b[n][1].get(k); z = [1, 1, 1] if 'Scaling' in k else [0, 0, 0]; e = max(abs(p-q) for p, q in zip(x or z, y or z)) if not isinstance((x or z)[0], (str, bytes)) and len(x or z) == len(y or z) else 0
            if e > worst.get(k, (0,))[0]: worst[k] = (e, n)
    print('RESULT 뼈', len(a), len(b), '더 있는 것', set(b)-set(a), '가장 큰 차이', worst); sys.exit()
if MODE == '의자': sys.argv = ['--', 'A', SHOTS]; code = open(MK+'성/castle.py', encoding='utf8').read(); exec(code[:code.index('exec(src[src.index("# ---- 마녀 (앉은 모습)')])
else: src = open(MK+'목조방/지붕하늘_시안/base2.py', encoding='utf8').read().replace("P='C:/SandWitch/SandWitch_Unity/'", f"P='{ROOT}'"); exec(src[:src.index('# ---- 숲 ----')]); import bmesh; ROOM = []
exec(open(MK+'구스토/gusto.py', encoding='utf8').read()); V_ = open(MK+'구스토/face_view.py', encoding='utf8').read(); exec(V_[V_.index('LEN_, THICK_'):V_.index('def posed(')].replace('\\\\', '\\')); exec(src[src.index('# ---- 빛과 카메라 ----'):])
WITCH = []; load_rig(); old = ARM; NEW = fbx(GA_+'Char_Gusto.fbx'); GR = next(o for o in NEW if o.type == 'ARMATURE'); BODY_ = next(o for o in NEW if o.name.startswith('Char_Gusto')); BUB = next(o for o in NEW if o.name.startswith('Bubble')); ARM = GR; GR.animation_data_create()
for o in NEW: o.hide_render = True
print('RESULT 쉬는 자세의 가장 큰 차이', max(max(abs(p-q) for x, y in zip(b.matrix_local, GR.data.bones[b.name].matrix_local) for p, q in zip(x, y)) for b in old.data.bones))
fs = open(MK+'구스토/face.py', encoding='utf8').read(); K1 = fs[fs.index("skin=("):]; SK = eval(K1[5:K1.index('), hair')+1]); r_ = [min(1, b/a) for a, b in zip(lin(hx(SK[0])), lin(hx(SK[1])))]; SH = tuple(q*12.92 if q <= .0031308 else 1.055*q**(1/2.4)-.055 for q in r_)
def put(tag, face, scale, at, turn=0):
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); c, q = math.cos(turn), math.sin(turn); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); out = []
    for o, mats in ((BODY_, (toon('GBody'+tag, GA_+'T_Gusto_Color.png', edge=.12, shadow=0, shadetex=GA_+'T_Gusto_Shade.png'), toon('GFace'+tag, GA_+f'T_Gusto_Face_{face}.png', shade=SH, edge=.12, shadow=0))), (BUB, (paint('BFE3F2', '9DCCE3'), paint('FFFFFF')))):
        e = o.evaluated_get(dg); t = bpy.data.objects.new('tmp', bpy.data.meshes.new_from_object(e)); t.matrix_world = e.matrix_world
        if o is BUB and not t.data.uv_layers: t.data.uv_layers.new()
        v, n, uv, mi = tris(t); bpy.data.objects.remove(t); v = v @ Z.T*scale+np.array(at); n = n @ Z.T
        for k, m in enumerate(mats):
            g = mi == k
            if g.any(): out.append(soup(f'G_{tag}_{o.name}_{k}', v[g], n[g], uv[g], m, True, 2 if o is BODY_ else (1.5, 0)[k]).name)
    return out
def only(names):
    for o in bpy.data.objects:
        if o.name[:2] in ('G_', 'W_', 'Q_'): o.hide_render = o.name not in names
if MODE == '의자':
    for tag, a, f, face in (('G1', 'Idle', 1, 'Normal'), ('G2', 'Urge', 12, 'Hungry'), ('G3', 'Meal4', 14, 'Bite'), ('G4', 'Clear', 25, 'Joy'), ('G5', 'Sleep', 58, 'Sleep'), ('G6', 'Content', 21, 'Happy')):
        act(a, f); at = (2.75, (-1.97, 4.5, -.39675)); N = put(tag, face, *at)
        if a == 'Meal4': N += place_lord(held_food(), tag+'f', *at)
        only(N); shoot(f'{SHOTS}/raw_{tag}.png', GAME)
    N = []      # 가까이: 조는 동안 방울이 작을 때와 클 때, 깨는 순간
    for i, (a, f, face) in enumerate((('Sleep', 1, 'Sleep'), ('Sleep', 25, 'Sleep'), ('Sleep', 61, 'Sleep'), ('Wake', 5, 'Wake'), ('Wake', 7, 'Wake'), ('Wake', 20, 'Wake'))): act(a, f); only(put('Z', face, *at)); shoot(f'{SHOTS}/nap{i}.png', ((-1.80, .9, 2.02), (-.05, .985, -.055), 17.5, 0), size=(480, 480))
else:
    wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1); names = sorted({a.name.split('|')[-1] for a in bpy.data.actions}); print('RESULT 동작 수', len(names), names)
    FC_ = dict(Idle='Normal', Sit='Blink', Urge='Hungry', Content='Happy', Clear='Joy', Sleep='Sleep', SleepIn='Blink', Wake='Wake', Gaze='Normal', Whisper='Greed', Reach='Bite', Meal4='Bite', Quiet0='Yuck', Drop0='Yuck'); N = []; EXTRA = []
    LIST = [(n, .5) for n in names if n not in ('Meal4', 'Reach', 'Sleep')]+[('Reach', .9), ('Meal4', .16), ('Sleep', .6)]
    for i, (n, u) in enumerate(LIST):
        a = next(a for a in bpy.data.actions if a.name.split('|')[-1] == n); f = round(a.frame_range[0]+(a.frame_range[1]-a.frame_range[0])*u); act(n, f); at = (2.75, (i % 8*1.5, 0, -(i//8)*2.35), math.radians(-14)); N += put(f'n{i}', FC_.get(n, 'Chew1' if n.startswith('Toss') else 'Yuck'), *at)
        if n in ('Meal4', 'Reach') or n[-1] in '123' and u < .3: N += place_lord(held_food(), f'n{i}f', *at)
    only(N); shoot(f'{SHOTS}/moves.png', ((5.25, -40, -.45), (0, 40, 0), 2*math.degrees(math.atan(3.55/40)), 0), size=(2400, 1420))
    # 볼과 손, 코와 방울이 파고드는지 잰다 (게임 크기 m)
    hd = [sum(g.weight for g in v.groups if BODY_.vertex_groups[g.group].name.endswith('Head')) > .5 for v in BODY_.data.vertices]; hn = [sum(g.weight for g in v.groups if 'Hand' in BODY_.vertex_groups[g.group].name) > .5 for v in BODY_.data.vertices]
    for n in ('Idle', 'Urge', 'Content', 'Clear', 'Whisper', 'Yuck', 'Gaze', 'Sleep'):
        a = next((a for a in bpy.data.actions if a.name.split('|')[-1] == n), None)
        if not a: continue
        w = (0, 0)
        for f in range(int(a.frame_range[0]), int(a.frame_range[1])+1, 4):
            act(n, f); e = BODY_.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = e.to_mesh(); V = [e.matrix_world @ v.co for v in m.vertices]; T = BVHTree.FromPolygons(V, [tuple(p.vertices) for p in m.polygons if p.material_index == 1])
            for q, k in zip(V, hn):
                if k:
                    h = T.find_nearest(q, .05)
                    if h[0] is not None and (q-h[0]).dot(h[1]) < 0 and (q-h[0]).length > w[0] and (q-h[0]).normalized().dot(h[1]) < -.8: w = ((q-h[0]).length, f)
        print('RESULT 손이 볼에 파고든 깊이', n, round(w[0]*2.75, 3), '장', w[1])
print('RESULT 끝', MODE)
