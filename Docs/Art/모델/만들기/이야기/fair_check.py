# Assets에 넣은 스타카토와 포르테를 다시 읽어 확인한다. 저장소 맨 위에서: blender -b --factory-startup -P fair_check.py -- <그림 폴더> 나란히|스타카토|포르테|시장|재기
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); A_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(A_[0]).replace('\\', '/'); WHAT = A_[1]
exec(open(HERE_+'/kit.py', encoding='utf8').read()); import re; FD = ART+'Characters/Fair/'; PEO, ACT, RAT = {}, {}, {}
for w in ('Staccato', 'Forte'):
    was = set(bpy.data.actions); PEO[w] = fbx(FD+f'Char_{w}.fbx'); ACT[w] = {a.name.split('|')[-1].split('.')[0]: a for a in bpy.data.actions if a not in was}; [setattr(o, 'hide_render', True) for o in PEO[w]]; RAT[w] = tuple(float(x) for x in re.search(r'_ShadeColor: \{r: (\S+), g: (\S+), b: (\S+),', open(FD+f'Materials/M_Fair_{w}_Face.mat', encoding='utf8').read()).groups()); print('RESULT', w, {n: tuple(a.frame_range) for n, a in ACT[w].items()})
def posed(w, clip, f): r = next(o for o in PEO[w] if o.type == 'ARMATURE'); r.animation_data_create(); a = ACT[w][clip]; r.animation_data.action = a; r.animation_data.action_slot = a.slots[0]; sc.frame_set(int(a.frame_range[0])+f); bpy.context.view_layer.update(); return r
def who(w, clip='Idle', f=0, x=0, y=0, turn=0, face='Normal', k=1.5, z=0):
    posed(w, clip, f); t = math.radians(turn); c, q = math.cos(t), math.sin(t); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); o = next(o for o in PEO[w] if o.type == 'MESH'); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); d = bpy.data.objects.new('tmp', bpy.data.meshes.new_from_object(e)); d.matrix_world = e.matrix_world; v, nn, uv, mi = tris(d); clear_(d); COUNT[0] += 1; i_ = COUNT[0]
    M = (toon(f'B{i_}', FD+f'T_Fair_{w}_Color.png', edge=.12, shadow=0, shadetex=FD+f'T_Fair_{w}_Shade.png'), toon(f'F{i_}', FD+f'T_Fair_{w}_Face_{face}.png', shade=RAT[w], edge=.12, shadow=0)); return [soup(f'W_{i_}_{i}', v[mi == i] @ Z.T*k+np.array((x, y, z)), nn[mi == i] @ Z.T, uv[mi == i], M[i], True, 1.8).name for i in (0, 1)]
def shade(x, y=0): return quad('그늘', [(x+.40*math.cos(t), y+.22*math.sin(t), .004) for t in np.linspace(0, TAU, 40)[:-1]], '8D7E62')
V = lambda h, z=2.35, x=0: ((x, -16, z), (0, 16, -1.52), 2*math.degrees(math.atan(h/16)), 0)
if WHAT in ('나란히', '스타카토', '포르테'): wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1); L = [quad('바닥', [(-9, -3, 0), (9, -3, 0), (9, 6, 0), (-9, 6, 0)], 'A89878')]
if WHAT == '나란히':
    L += shopper('Witch', -2.7, 0, 0, 1.5, 12, home=GA)+[shade(-2.7)]; X = iter(np.arange(-1.55, 7, .98))
    for w in PEO:
        for f in ('Normal', 'Happy', 'Angry', 'Eat'): x = next(X); L += who(w, 'Idle', 0, x, 0, 10, f)+[shade(x)]
    snap('게임용_나란히', L, False, V(1.20, 2.40, 1.35), (3200, 760))
if WHAT == '스타카토':
    exec(open(HERE_+'/market_load.py', encoding='utf8').read()); P_ = [('Idle', 0)]+[('Make', f) for f in (0, 3, 6, 9, 15, 20, 26, 30)]
    for i, (c, f) in enumerate(P_): x = -5.4+1.35*i; L += who('Staccato', c, f, x)+load('Prop_RivalCounter.fbx', (x, -.4367, 0), True)
    snap('게임용_스타카토_동작', L, False, V(.95, 2.72), (3200, 560))
if WHAT == '포르테':
    for i, (c, f) in enumerate([('Idle', 0), ('Idle', 45)]+[('Laugh', f) for f in (6, 12, 18, 30, 62)]+[('Walk', f) for f in (0, 5, 11, 16)]): x = -5.3+1.06*i; L += who('Forte', c, f, x, 0, 50 if c == 'Walk' else 8, 'Happy' if c == 'Laugh' else 'Normal')+[shade(x)]
    snap('게임용_포르테_동작', L, False, V(1.20, 2.40), (3200, 600))
if WHAT == '시장':
    exec(open(HERE_+'/market_load.py', encoding='utf8').read()); M = load('Env_Market.fbx')+load('Prop_RivalCounter.fbx', RIVAL_AT, True); S_ = stack(food_set(), 4, 0, 4.9677, .9633, .7364); snap('게임용_대결', M+S_+who('Staccato', 'Make', 9, 0, 5.55), False)
    snap('게임용_대화', M+S_+who('Staccato', 'Idle', 0, 0, 5.55)+who('Forte', 'Laugh', 18, 2.35, 7.6, -10, 'Happy'), False)
if WHAT == '재기':
    for w in PEO:
        o = next(o for o in PEO[w] if o.type == 'MESH'); ends = {}
        for c, a in ACT[w].items():
            n = int(a.frame_range[1]-a.frame_range[0]); lo = []
            for f in range(0, n+1, max(1, n//12)): posed(w, c, f); z = [(o.matrix_world @ v.co).z for v in o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.vertices]; lo.append(min(z))
            for f in (0, n): ends[f == 0] = {b.name: b.matrix.copy() for b in posed(w, c, f).pose.bones}
            print('RESULT', w, c, '가장 낮은 곳(m)', round(min(lo)*1.5, 3), round(max(lo)*1.5, 3), '처음과 끝의 차이', round(max(abs(x-y) for k in ends[True] for s, t in zip(ends[True][k], ends[False][k]) for x, y in zip(s, t)), 4))
        b = posed(w, 'Idle', 0).pose.bones; print('RESULT', w, '손 높이', [round(b[MX+h+'Hand'].head.z*1.5, 3) for h in ('Left', 'Right')])
