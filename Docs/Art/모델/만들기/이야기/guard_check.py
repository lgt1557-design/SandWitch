# 뽑은 경비대를 다시 읽어 확인한다. 저장소 맨 위에서: blender -b --factory-startup -P guard_check.py -- <그림 폴더> 동작|옆|나란히|걷기|재기 [Art 폴더]
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); A_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(A_[0]).replace('\\', '/'); WHAT = A_[1]
exec(open(HERE_+'/kit.py', encoding='utf8').read()); B_ = open(HERE_+'/big_gusto.py', encoding='utf8').read(); exec(B_[B_.index('BIG = {'):B_.index('def lord(')]); GD = (os.path.abspath(A_[2]).replace('\\', '/')+'/' if len(A_) > 2 else ART)+'Characters/Guard/'; import re
before = set(bpy.data.actions); MODEL = {n: fbx(f'{GD}Char_Guard_{n}.fbx') for n in ('Captain', 'Soldier_1', 'Soldier_2')}; ACT = {a.name.split('|')[-1].split('.')[0]: a for a in bpy.data.actions if a not in before}; print('RESULT 동작', {n: tuple(a.frame_range) for n, a in ACT.items()})
def srgb_(n): t = open(f'{GD}Materials/M_Guard_Face_{n}.mat', encoding='utf8').read(); return tuple(float(x) for x in re.search(r'_ShadeColor: \{r: (\S+), g: (\S+), b: (\S+),', t).groups())
MAT = {n: (toon('GB'+n, GD+'T_Guard_Color.png', edge=.12, shadow=0, shadetex=GD+'T_Guard_Shade.png'), toon('GF'+n, GD+f'T_Guard_Face_{n}.png', shade=srgb_(n), edge=.12, shadow=0)) for n in MODEL}
for ob in MODEL.values(): [setattr(o, 'hide_render', True) for o in ob]
def posed(n, clip, f):
    r = next(o for o in MODEL[n] if o.type == 'ARMATURE'); r.animation_data_create(); a = ACT[clip]; r.animation_data.action = a; r.animation_data.action_slot = a.slots[0]; sc.frame_set(int(a.frame_range[0])+f); bpy.context.view_layer.update(); return r
def guard(n, clip, f, x, y=0, turn=12):
    posed(n, clip, f); dg = bpy.context.evaluated_depsgraph_get(); k = 1.72 if n == 'Captain' else 1.55; t = math.radians(turn); c, q = math.cos(t), math.sin(t); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); out = []
    for o in MODEL[n]:
        if o.type != 'MESH': continue
        e = o.evaluated_get(dg); m = bpy.data.objects.new('tmp', bpy.data.meshes.new_from_object(e)); m.matrix_world = e.matrix_world; v, nn, uv, mi = tris(m); clear_(m); COUNT[0] += 1
        for i in range(2):
            g = mi == i
            if g.any(): out.append(soup(f'G_{COUNT[0]}_{i}', v[g] @ Z.T*k+np.array((x, y, 0)), nn[g] @ Z.T, uv[g], MAT[n][i], True, 2).name)
    return out+[quad('그늘', [(x+.42*math.cos(t), y+.22*math.sin(t), .004) for t in np.linspace(0, TAU, 40)[:-1]], '8D7E62')]
V = lambda h, z=2.35, w=16: ((0, -16, z), (0, 16, -1.52), 2*math.degrees(math.atan(h/16)), 0); wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1); L = [quad('바닥', [(-12, -3, 0), (12, -3, 0), (12, 6, 0), (-12, 6, 0)], 'A89878')]
if WHAT == '동작':
    for i, (c, f) in enumerate((('StandIdle', 0), ('Point', 9), ('Point', 30), ('Clutch', 5), ('Doff', 11), ('Doff', 17), ('Doff', 24), ('Doff', 33), ('Doff', 55))): L += guard('Captain', c, f, -5.6+1.4*i)
    snap('동작', L, False, V(1.36, 2.49), (2400, 510))
if WHAT == '옆':
    for i, (c, f) in enumerate((('Point', 0), ('Point', 9), ('Point', 14), ('Point', 30), ('Clutch', 5), ('Doff', 20), ('Doff', 55))): L += guard('Captain', c, f, -5+1.65*i, turn=62)
    snap('옆', L, False, V(1.36, 2.49), (2400, 560))
if WHAT == '걷기':
    for i in range(8): L += guard('Soldier_1', 'Run', round(i*22/8), -4.9+1.4*i, turn=62)
    snap('걷기', L, False, V(1.36, 2.49), (2200, 560))
if WHAT == '나란히': L += shopper('Farmer', -3.1, 0, 0, 1.5, 12)+shopper('OldMan', -2.0, 0, 0, 1.5, 12)+guard('Soldier_1', 'StandIdle', 0, -.85)+guard('Captain', 'StandIdle', 0, .35)+guard('Soldier_2', 'StandIdle', 0, 1.55); stand(36); L += place_lord(fat('B'), 'gu', 1.5, (2.9, 0, .10), math.radians(12), 1.28); snap('나란히', L, False, V(1.36, 2.49), (2200, 900))
if WHAT == '재기':
    def low(n): dg = bpy.context.evaluated_depsgraph_get(); return [(o.name.split('.')[0], min((o.matrix_world @ v.co).z for v in o.evaluated_get(dg).data.vertices)) for o in MODEL[n] if o.type == 'MESH']
    for c, a in ACT.items():
        N = int(a.frame_range[1]-a.frame_range[0]); z = []; ends = []
        for f in sorted({0, N, *range(0, N+1, max(1, N//10))}):
            r = posed('Captain', c, f); z.append([q for _, q in low('Captain')])
            if f in (0, N): ends.append({b.name: b.matrix.copy() for b in r.pose.bones})
        print('RESULT', c, '장', N, '가장 낮은 점(몸, 투구, 창)', [(round(min(q), 3), round(max(q), 3)) for q in zip(*z)], '처음과 끝의 차이', round(max(abs(x-y) for n in ends[0] for p, q in zip(ends[0][n], ends[1][n]) for x, y in zip(p, q)), 4))
    step = 3.6/1.6/(30*1.6); slip = []      # 모형이 한 장에 나아가는 길 (모형의 크기에서)
    for L_ in ('Left', 'Right'):
        P = [posed('Captain', 'Run', f).pose.bones[MX+L_+'Foot'].head.copy() for f in range(23)]; m = min(p.z for p in P); slip += [abs((b.y-a.y)-step) for a, b in zip(P, P[1:]) if a.z < m+.006 and b.z < m+.006]
    print('RESULT 딛는 발이 한 장에 미끄러지는 길', round(max(slip), 4), '나아가는 길', round(step, 4), '딛는 장', len(slip))
    r = posed('Captain', 'StandIdle', 0); print('RESULT 뼈', len(r.data.bones), [n for n in MODEL if [b.name for b in next(o for o in MODEL[n] if o.type == 'ARMATURE').data.bones] != [b.name for b in r.data.bones]])
print('RESULT 끝', WHAT)
