# 구스토 후보를 찍는다. 실행(저장소 맨 위에서): blender -b --factory-startup --python view.py -- <seat|line|acts|turn> <그림 폴더> [A,B,C]
#   seat: 붉은 연회장의 금빛 의자(라운드 카메라 raw_*, 대화 카메라 close_*) / line: 마녀, 가게 손님과 나란히 서기 / acts: 마녀의 동작을 그대로 얹은 모습 / turn: 앞, 옆, 뒤
import sys, os, math; sys.dont_write_bytecode = True
MODE, SHOTS, *R_ = sys.argv[sys.argv.index('--')+1:]; SHOTS = os.path.abspath(SHOTS).replace('\\', '/'); WHO = (R_[0] if R_ else 'A,B,C').split(','); os.makedirs(SHOTS, exist_ok=True)
ROOT = os.getcwd().replace('\\', '/')+'/'; MK = ROOT+'Docs/Art/모델/만들기/'
if MODE == 'seat':
    sys.argv = ['--', 'A', SHOTS]; code = open(MK+'성/castle.py', encoding='utf8').read(); exec(code[:code.index('exec(src[src.index("# ---- 마녀 (앉은 모습)')])
else:
    src = open(MK+'목조방/지붕하늘_시안/base2.py', encoding='utf8').read().replace("P='C:/SandWitch/SandWitch_Unity/'", f"P='{ROOT}'"); exec(src[:src.index('# ---- 숲 ----')]); import bmesh; ROOM = []
exec(open(MK+'구스토/gusto.py', encoding='utf8').read()); load_rig(); WITCH = []; exec(src[src.index('# ---- 빛과 카메라 ----'):])
LORD = {k: MAKE_[k]() for k in WHO}; print('RESULT 삼각형', {k: sum(len(f)-2 for p in s.parts for f in p['f']) for k, s in LORD.items()})
SEAT = (2.75, (-1.97, 4.5, -.39675))      # 게임에서 앉은 마녀의 크기와 자리
def only(names):
    for o in bpy.data.objects:
        if o.name[:2] in ('G_', 'W_', 'Q_'): o.hide_render = o.name not in names
if MODE != 'seat': wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1)
if MODE == 'seat':
    act('Idle', 1); N = {k: place_lord(LORD[k], k, *SEAT) for k in WHO}
    for k in WHO: only(N[k]); shoot(f'{SHOTS}/raw_{k}.png', GAME); shoot(f'{SHOTS}/close_{k}.png', CLOSE2 if 'CLOSE2' in globals() else ((-1.75, .9, 1.9), (-.06, .985, -.1), 30, 0), size=(960, 960))
elif MODE == 'turn':
    stand(); N = []
    for i, k in enumerate(WHO):
        for j, t in enumerate((20, 90, 180)): N += place_lord(LORD[k], f'{k}{j}', 1.75, (i*3.0+j*.95, 0, .11), math.radians(t))
    only(N); n = len(WHO); W_ = 3.0*n; shoot(f'{SHOTS}/turn.png', ((W_/2-.55, -14, 1.9), (0, 14, -.95), 2*math.degrees(math.atan(1.08/14)), 0), size=(int(1000*W_/2.16), 1000))
elif MODE == 'acts':
    best = max(range(20, 80), key=lambda f: (act('Meal4', f), (lambda q: q.z+q.y*.5)(ARM.matrix_world @ ARM.pose.bones['Food'].head))[1]); print('RESULT 가장 가까이 문 때', best)
    A_ = [('Idle', 1), ('Meal4', best), ('Content', 21), ('Clear', 25), ('Sleep', 58)]
    for i, k in enumerate(WHO):
        N = []
        for j, (a, f) in enumerate(A_):
            act(a, f); N += place_lord(LORD[k], f'{k}{j}', 2.75, (j*1.35, 0, 0), math.radians(-14))
            if a == 'Meal4': q = [ARM.matrix_world @ ARM.pose.bones[MX+h+'HandMiddle2'].head for h in ('Left', 'Right')]; N += place_lord(sandwich((q[0]+q[1])/2+Vector((0, -.006, .012))), f'{k}food', 2.75, (j*1.35, 0, 0), math.radians(-14))
        only(N); shoot(f'{SHOTS}/acts_{k}.png', ((2.7, -16, 2.95), (0, 16, -.76), 2*math.degrees(math.atan(.98/16)), 0), size=(2000, int(2000*1.96/6.9)))
elif MODE == 'line':
    stand(); N = []; X = 0; GA = ART+'Characters/Guests/'; SH = 1.5
    names0 = set(bpy.data.actions); fo = fbx(GA+'Char_Guest_Farmer.fbx'); [setattr(o, 'hide_render', True) for o in fo]; idle = next(a for a in bpy.data.actions if a not in names0 and a.name.split('|')[-1].split('.')[0] == 'Idle')
    def shopper(who, x):
        ob = fbx(ROOT+f'Docs/Art/모델/손님/Char_Guest_{who}.fbx' if who == 'Witch' else GA+f'Char_Guest_{who}.fbx'); r = next(o for o in ob if o.type == 'ARMATURE'); r.animation_data_create(); r.animation_data.action = idle; r.animation_data.action_slot = idle.slots[0]; sc.frame_set(1); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); T = ROOT+'Docs/Art/모델/손님/질감/T_Guest_'+who; t = math.radians(14); c, q = math.cos(t), math.sin(t); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); out = []
        for o in ob:
            if o.type != 'MESH': continue
            e = o.evaluated_get(dg); k = bpy.data.objects.new('tmp', bpy.data.meshes.new_from_object(e)); k.matrix_world = e.matrix_world; v, n, uv, mi = tris(k); bpy.data.objects.remove(k); print('RESULT', who, o.name, v.min(0).round(2), v.max(0).round(2))
            for i, (tx, ed) in enumerate(((T+'_Color_1.png', .12), (T+'_Face_Normal.png', .05))):
                g = mi == i
                if g.any(): out.append(soup(f'Q_{who}_{o.name}_{i}', v[g] @ Z.T*SH+np.array((x, 0, 0)), n[g] @ Z.T, uv[g], toon('Q'+who+str(i), tx, shade=(.80, .74, .76), edge=ed, shadow=0), True, 1.6).name)
        for o in ob: bpy.data.objects.remove(o)
        return out
    for w in ('Farmer', 'Witch', 'Squirrel'): N += shopper(w, X); X += 1.25
    stand(); X -= .10; N += place_witch('L', 1.75, (X, 0, .06), math.radians(14)); X += 1.15
    for k in WHO: N += place_lord(LORD[k], k, 1.75, (X, 0, .11), math.radians(14)); X += 1.08
    only(N); W_ = X+.55; shoot(f'{SHOTS}/line.png', (((X-1.08)/2+.02, -16, 2.6), (0, 16, -1.65), 2*math.degrees(math.atan(1.12/16)), 0), size=(int(900*W_/2.24), 900))
print('RESULT 끝', MODE)
