# 강도단의 두 몸을 나란히: 가 = 구스토의 뼈대(시안 그대로), 나 = 손님의 몸. 저장소 맨 위에서: blender -b --factory-startup -P bandit_compare.py -- <그림 폴더> 가|나|부하|위에서|위에서2 <나의 fbx와 그림 폴더>
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); A_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(A_[0]).replace('\\', '/'); WHAT = A_[1]; FD = os.path.abspath(A_[2]).replace('\\', '/')+'/'
exec(open(HERE_+'/kit.py', encoding='utf8').read()); exec(open(HERE_+'/people.py', encoding='utf8').read()); B_ = open(HERE_+'/big_gusto.py', encoding='utf8').read(); exec(B_[B_.index('BIG = {'):B_.index('def lord(')])
def shade(x, y=0, r=.40): return quad('그늘', [(x+r*math.cos(t), y+.22*math.sin(t), .004) for t in np.linspace(0, TAU, 40)[:-1]], '8D7E62')
V = lambda h, z=2.35, w=16: ((0, -16, z), (0, 16, -1.52), 2*math.degrees(math.atan(h/16)), 0); wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1); L = [quad('바닥', [(-14, -9, 0), (14, -9, 0), (14, 9, 0), (-14, 9, 0)], 'A89878')]
SG = ART+'Characters/Guard/Shop/'; near = lambda w, x, y=0, t=12: shopper(w, x, y, 0, 1.5, t)+[shade(x, y)]
def one(path, tex, x, y, k, t, face='Normal', clip='Idle', f=1):      # 손님의 몸을 쓰는 사람. 동작은 농부의 것 (경비대의 창은 쉬는 자리 그대로 둔다)
    ob = fbx(path); r = next(o for o in ob if o.type == 'ARMATURE'); r.animation_data_create(); a = GACT[clip]; r.animation_data.action = a; r.animation_data.action_slot = a.slots[0]; sc.frame_set(f); bpy.context.view_layer.update(); o = next(o for o in ob if o.type == 'MESH'); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = bpy.data.objects.new('tmp', bpy.data.meshes.new_from_object(e)); m.matrix_world = e.matrix_world; v, n, uv, mi = tris(m); clear_(m); t = math.radians(t); c, q = math.cos(t), math.sin(t); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); COUNT[0] += 1; out = []
    for i, (tx, ed) in enumerate((('Color_1', .12), ('Face_'+face, .05))): g = mi == i; out.append(soup(f'B{COUNT[0]}_{i}', v[g] @ Z.T*k+np.array((x, y, 0)), n[g] @ Z.T, uv[g], toon(f'B{COUNT[0]}{i}', f'{tex}_{tx}.png', shade=SHADE, edge=ed, shadow=0), True, 1.2).name)
    [clear_(o) for o in ob]; return out+[shade(x, y)]
SIZE = lambda n: 1.62 if n == 'Boss' else 1.5; nu = lambda n, x, y=0, t=12, face='Normal', clip='Idle', f=1: one(f'{FD}Char_Guest_{n}.fbx', f'{FD}T_Guest_{n}', x, y, SIZE(n), t, face, clip, f); guard = lambda x, y=0, t=12: one(SG+'Char_ShopGuard_Captain.fbx', SG+'T_ShopGuard_Captain', x, y, 1.6, t)
def old(n, x, y=0, t=12): stand(24); return (place_lord(make_boss('욕심'), 'b', 1.75, (x, y, .11), math.radians(t), 1.10) if n == 'Boss' else place_lord(make_thug(int(n[-1]), '욕심'), 't'+n, 1.55, (x, y, .10), math.radians(t)))+[shade(x, y)]
def gusto(x, y=0): stand(36); return place_lord(fat('B'), 'gu', 1.5, (x, y, .10), math.radians(12), 1.28)+[shade(x, y)]
if WHAT in '가나':
    f = old if WHAT == '가' else nu; L += near('Farmer', -4.2)+near('Witch', -3.1)+guard(-1.9)
    for n, x in zip(('Thug0', 'Boss', 'Thug1', 'Thug2'), (-.7, .55, 1.8, 2.9)): L += f(n, x)
    L += gusto(4.2); snap('비교_'+WHAT, L, False, V(1.22, 2.44), (2700, 700))
if WHAT == '부하':
    for i in range(8): L += nu(f'Thug{i}', -4.06+1.16*i)
    snap('부하', L, False, V(1.10, 2.30), (2700, 640))
if WHAT == '표정':
    for i, (n, e, t, c, k) in enumerate((('Boss', 'Normal', 0, 'Idle', 1), ('Boss', 'Happy', -40, 'Idle', 1), ('Boss', 'Angry', 20, 'Angry', 8), ('Boss', 'Normal', 90, 'Idle', 1), ('Boss', 'Normal', 180, 'Idle', 1), ('Thug0', 'Angry', 0, 'Idle', 1), ('Thug1', 'Eat', 30, 'Idle', 1), ('Thug2', 'Happy', 90, 'Idle', 1))): L += nu(n, -4.3+1.24*i, 0, t, e, c, k)
    snap('표정', L, False, V(1.18, 2.38), (2700, 640))
if WHAT.startswith('위에서'):      # 가게 카메라처럼 58도 위에서
    f = nu if WHAT[-1] == '2' else old; L += near('Farmer', -3.6, 0, 0)+near('Witch', -2.2, 0, 0)
    for n, x, y in (('Boss', .1, -.2), ('Thug0', 1.5, .5), ('Thug1', 1.5, -.9), ('Thug2', 2.9, -.2)): L += f(n, x, y, -15)
    d = Vector((0, math.cos(math.radians(58)), -math.sin(math.radians(58)))); snap(WHAT, L, False, (tuple(Vector((-.3, 0, .6))-d*17), tuple(d), 13, 0), (1800, 860))
print('RESULT 끝', WHAT)
