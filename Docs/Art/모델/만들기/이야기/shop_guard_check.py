# 가게용 경비대를 뽑은 fbx로 다시 읽어 확인한다. 저장소 맨 위에서: blender -b --factory-startup -P shop_guard_check.py -- <그림 폴더> 나란히|돌려|동작|걷기|가게|재기 <fbx와 그림이 있는 폴더>
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); A_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(A_[0]).replace('\\', '/'); WHAT = A_[1]; FD = os.path.abspath(A_[2]).replace('\\', '/')+'/'
exec(open(HERE_+'/kit.py', encoding='utf8').read()); B_ = open(HERE_+'/big_gusto.py', encoding='utf8').read(); exec(B_[B_.index('BIG = {'):B_.index('def lord(')])
before = set(bpy.data.actions); MODEL = {n: fbx(f'{FD}Char_ShopGuard_{n}.fbx') for n in ('Captain', 'Soldier1', 'Soldier2')}; ACT = {a.name.split('|')[-1].split('.')[0]: a for a in bpy.data.actions if a not in before}; print('RESULT 동작', {n: tuple(a.frame_range) for n, a in ACT.items()}); SIZE = dict(Captain=1.6, Soldier1=1.5, Soldier2=1.5)
for ob in MODEL.values(): [setattr(o, 'hide_render', True) for o in ob]
def posed(n, clip, f): r = next(o for o in MODEL[n] if o.type == 'ARMATURE'); r.animation_data_create(); a = ACT[clip]; r.animation_data.action = a; r.animation_data.action_slot = a.slots[0]; sc.frame_set(int(a.frame_range[0])+f); bpy.context.view_layer.update(); return r
def guard(n, clip, f, x, y=0, turn=12, face='Normal'):
    posed(n, clip, f); dg = bpy.context.evaluated_depsgraph_get(); k = SIZE[n]; t = math.radians(turn); c, q = math.cos(t), math.sin(t); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); o = next(o for o in MODEL[n] if o.type == 'MESH'); e = o.evaluated_get(dg); m = bpy.data.objects.new('tmp', bpy.data.meshes.new_from_object(e)); m.matrix_world = e.matrix_world; v, nn, uv, mi = tris(m); clear_(m); COUNT[0] += 1; out = []
    for i, (tx, ed) in enumerate(((f'Color_1', .12), ('Face_'+face, .05))): g = mi == i; out.append(soup(f'G_{COUNT[0]}_{i}', v[g] @ Z.T*k+np.array((x, y, 0)), nn[g] @ Z.T, uv[g], toon(f'G{COUNT[0]}{i}', f'{FD}T_ShopGuard_{n}_{tx}.png', shade=SHADE, edge=ed, shadow=0), True, 1.2).name)
    return out+[shade(x, y)]
def shade(x, y=0): return quad('그늘', [(x+.40*math.cos(t), y+.22*math.sin(t), .004) for t in np.linspace(0, TAU, 40)[:-1]], '8D7E62')
V = lambda h, z=2.35, w=16: ((0, -16, z), (0, 16, -1.52), 2*math.degrees(math.atan(h/16)), 0); wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1); L = [quad('바닥', [(-12, -8, 0), (12, -8, 0), (12, 8, 0), (-12, 8, 0)], 'A89878')]; N3 = ('Soldier1', 'Captain', 'Soldier2')
VH = ROOT+'Docs/Art/모델/이웃/'; near = lambda w, x: shopper(w, x, 0, 0, 1.5, 12)+[shade(x)]; villager = lambda w, x: shopper(w, x, 0, 0, 1.5, 12, home=VH) if os.path.exists(VH+'T_Guest_'+w+'_Color_1.png') else []
if WHAT == '나란히':
    L += near('Farmer', -3.0)+near('OldMan', -1.95)+near('Witch', -.85)
    for n, x in zip(N3, (.35, 1.6, 2.85)): L += guard(n, 'Idle', 0, x)
    snap('나란히', L, False, V(1.50, 2.62), (2200, 800))
if WHAT == '돌려':
    for i, (n, t) in enumerate((('Captain', 0), ('Captain', 50), ('Captain', 90), ('Captain', 180), ('Captain', -50), ('Soldier1', 0), ('Soldier2', 50))): L += guard(n, 'Idle', 0, -4.1+1.36*i, turn=t)
    snap('돌려', L, False, V(1.50, 2.62), (2500, 820))
if WHAT == '동작':
    for i, (c, f, t, e) in enumerate((('Idle', 20, 12, 'Normal'), ('Point', 8, 50, 'Angry'), ('Point', 12, 50, 'Angry'), ('Point', 16, 50, 'Angry'), ('Point', 36, 50, 'Angry'), ('Point', 36, 5, 'Angry'), ('Idle', 50, 12, 'Happy'))): L += guard('Captain', c, f, -4.1+1.36*i, turn=t, face=e)
    snap('동작', L, False, V(1.50, 2.62), (2500, 820))
if WHAT == '걷기':
    for i in range(6): L += guard(N3[i % 3], 'Walk', i*2, -3.4+1.36*i, turn=60)
    snap('걷기', L, False, V(1.50, 2.62), (2200, 760))
if WHAT == '가게':      # 가게 카메라의 각도(58도 위)에서. 손님 줄 앞에 경비대가 선 모습
    L += near('Farmer', -2.6)+near('Lady', -1.5)+near('Witch', .1); [L.extend(guard(n, 'Idle', 0, x, y, turn=t)) for n, x, y, t in (('Captain', 1.5, -.1, -25), ('Soldier1', 2.6, .5, -25), ('Soldier2', 2.6, -.9, -25))]
    d = Vector((0, math.cos(math.radians(58)), -math.sin(math.radians(58)))); snap('가게', L, False, (tuple(Vector((0, 0, .7))-d*17), tuple(d), 15, 0), (1920, 1000))
if WHAT == '재기':
    o = next(o for o in MODEL['Captain'] if o.type == 'MESH'); sp = o.vertex_groups['Spear'].index; S_ = np.array([any(g.group == sp and g.weight > .5 for g in v.groups) for v in o.data.vertices])
    for c, a in ACT.items():
        n = int(a.frame_range[1]-a.frame_range[0]); lo = []; ends = []
        for f in range(0, n+1, 3 if n > 20 else 1):
            r = posed('Captain', c, f); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); z = np.array([(e.matrix_world @ v.co).z for v in e.data.vertices]); lo.append((z[~S_].min(), z[S_].min(), z.max()))
        for f in (0, n): ends.append({b.name: b.matrix.copy() for b in posed('Captain', c, f).pose.bones})
        print('RESULT', c, '장', n, '몸의 바닥, 창의 바닥, 가장 높은 곳 (최소, 최대)', [(round(float(min(q)), 3), round(float(max(q)), 3)) for q in zip(*lo)], '처음과 끝의 차이', round(max(abs(x-y) for k in ends[0] for p, q in zip(ends[0][k], ends[1][k]) for x, y in zip(p, q)), 4))
    R = [next(q for q in m if q.type == 'ARMATURE').data.bones for m in MODEL.values()]; print('RESULT 뼈', [len(b) for b in R], '자리의 차이', max((x.head_local-R[0][x.name].head_local).length for b in R for x in b))
print('RESULT 끝', WHAT)
