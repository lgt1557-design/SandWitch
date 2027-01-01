# 강도단 먹이기의 배경(모래의 가게 안)과 강도 넷을 찍는다. 저장소 맨 위에서: blender -b --factory-startup -P bandits.py -- <그림 폴더> bg|1|2|3
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); OUT, WHAT = sys.argv[sys.argv.index('--')+1:][:2]; OUT = os.path.abspath(OUT).replace('\\', '/')
exec(open(HERE_+'/kit.py', encoding='utf8').read()); exec(open(HERE_+'/people.py', encoding='utf8').read()); rnd = random.Random(4)
if WHAT == 'bg':
    B = []; Y = 10.2; H = 5.4; wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('2A1C14')), 1); wall, post, dark = 'C9BEA6', '7E5233', '5C3A22'
    B.append(quad('마루밑', [(-H, 2.4, -.02), (H, 2.4, -.02), (H, Y, -.02), (-H, Y, -.02)], '7C5E3E')); x = -H      # 마루: 가게처럼 가로로 길게
    y = 2.4; k = 0
    while y < Y:
        x = -H-rnd.uniform(0, 2)
        while x < H:
            w = rnd.uniform(1.8, 3.0); a, c = max(x, -H)+.008, min(x+w, H)-.008
            if c > a+.1:
                B.append(quad('마루', [(a, y+.010, -.01), (c, y+.010, -.01), (c, min(y+.37, Y), -.01), (a, min(y+.37, Y), -.01)], rnd.choice(('B08C62', 'A8845B', 'B69369'))))
                if rnd.random() < .42: m = rnd.uniform(a+.2, c-.2); B.append(ink_line('결', [(max(a, m-.35), y+.17, -.008), (m, y+.20, -.008), (min(c, m+.4), y+.17, -.008)], .007, '7C5E3E'))
            x += w
        y += .38; k += 1
    B.append(quad('벽', [(-H, Y, 0), (H, Y, 0), (H, Y, 3.6), (-H, Y, 3.6)], wall))
    for s_ in (-1, 1): B.append(quad('옆벽', [(s_*H, 2.4, 0), (s_*H, Y, 0), (s_*H, Y, 3.6), (s_*H, 2.4, 3.6)][::-s_], 'B8AD96'))
    b = vg.V(); r = random.Random(4); F = vg.FRAME
    for x in (-5.3, -3.35, -1.35, 1.05, 3.1, 5.3): b.box(x, .06, 0, .22, .14, 3.5, F, .82)
    b.box(0, .05, 1.02, 10.8, .10, .16, F, .86); b.box(0, .07, 0, 10.8, .12, .22, F, .72); b.box(0, .09, 2.34, 10.8, .2, .26, F, .74)
    for x0, x1 in ((-5.2, -3.46), (3.2, 5.2)): b.rod((x0, .05, .25), (x1, .05, 1.0), .06, F, .86, 6)
    for x in (-2.35, 2.08):      # 창
        b.box(x, .08, 1.18, 1.36, .12, 1.14, F, .72); b.box(x, .15, 1.29, 1.14, .05, .93, '8FBFD0', 1, 0); b.box(x, .19, 1.29, .07, .04, .93, F, .72); b.box(x, .19, 1.72, 1.14, .04, .07, F, .72)
    x = -.15; b.box(x, .09, 0, 1.72, .16, 2.34, F, .66); [b.box(x-.60+.30*i, .18, .02, .288, .06, 2.14, 'B0713F', r.choice((.95, 1, 1.05))) for i in range(5)]      # 문
    for z in (.45, 1.65): b.box(x-.28, .22, z, .9, .03, .09, vg.IRON, .9)
    b.at(x+.52, .24, 1.05, 90); b.turn(0, 0, [(.055, -.02), (.085, -.02), (.085, .02), (.055, .02)], vg.IRON, 1, 14); b.at()
    for x in (-3.35, 1.05): b.box(x, .18, 1.62, .07, .12, .07, vg.IRON); b.box(x, .24, 1.42, .17, .17, .24, 'F0C66A'); b.turn(x, .24, [(.15, 1.66), (.03, 1.78)], vg.IRON, 1, 8); b.box(x, .24, 1.39, .2, .2, .04, vg.IRON)
    B.append(put(baked(b, '벽틀', 4096, {**vg.WOOD, 'crack': .08}), 0, Y, 0, 1))
    T = next(iter(fbxpart('Env/Shop/Prop_GuestTable.fbx', 'Env/Shop/T_Shop_GuestTable_Color.png', lambda n: True).values()))
    for x, y, t in ((-3.9, 9.0, 4), (3.9, 9.1, -5)): B.append(put(T, x, y, 0, 1.0, t, flip=0))
    snap('bg', B, False)
elif WHAT == '8':      # 정한 안: 부하 여덟. 상에 앉은 모습과 뒤에 선 모습을 가운데서 찍고, HTML이 자리로 옮긴다. 셋째 인자 = 부하 번호들
    I = [int(c) for c in sys.argv[-1]]; act('Idle', 1); hz = np.mean([h[2] for h in hands()]); z = 1.06-hz*1.85+.03; M = {(i, m): make_thug(i, m) for i in I for m in ('욕심', '웃음')}
    for (i, m), t in M.items(): snap(f'sit{i}_{m}', place_lord(t, f'a{i}{m}', 1.85, (0, 6.1, z), 0))
    stand(24); print('RESULT 머리', project((0, 6.1, z+1.1*1.85)), project((0, 6.1, z+.72*1.85)), project((0, 7.4, 1.1*1.55+.1)), project((0, 7.4, .72*1.55+.1)))
    for (i, m), t in M.items(): snap(f'std{i}_{m}', place_lord(t, f'b{i}{m}', 1.55, (0, 7.4, .10), 0))
else:      # 자리마다 강도, 상. (이름, 크기, x, y, 보는 쪽)
    act('Idle', 1); hz = np.mean([h[2] for h in hands()]); hy = np.mean([h[1] for h in hands()])
    L = {'1': [('boss', 2.15, -2.62, 5.9, 12), ('0', 1.85, -1.20, 6.1, 5), ('1', 1.85, 1.20, 6.1, -5), ('2', 1.85, 2.62, 6.0, -12)], '2': [('boss', 2.75, -1.97, 4.5, 0), ('0', 1.55, 1.36, 6.3, -8), ('1', 1.55, 2.36, 6.5, -12), ('2', 1.55, 3.34, 6.3, -18)], '3': [('boss', 1.95, -1.95, 6.9, 8), ('0', 1.55, -.85, 7.3, 4), ('1', 1.55, .55, 7.3, -2), ('2', 1.55, 1.70, 7.2, -6)]}[WHAT]; top = {'1': 1.06, '2': .92, '3': .98}[WHAT]
    if WHAT == '1': J = judge_table('강도상', 7.4/top, '5A2F35', 'B98A3A'); snap('bar1', [put(J[0], 0, 5.35, 0, top)])
    if WHAT == '2': J = judge_table('강도상2', 3.3/top, '5A2F35', 'B98A3A'); snap('bar2', [put(J[0], 2.42, 5.55, 0, top, -4)]); tz = hz*2.75-.397-.10; J = judge_table('대장상', 2.1/tz, '5A2F35', 'B98A3A'); snap('bar2b', [put(m, -2.0, 3.86, 0, tz) for m in J])
    if WHAT == '3': J = judge_table('강도상3', 4.9/top, '5A2F35', 'B98A3A'); snap('bar3', [put(J[0], -.15, 6.45, 0, top)])
    for n, s, x, y, t in L:
        z = -.39675 if (n == 'boss' and WHAT == '2') else top-hz*s+.03
        for m in ('욕심', '웃음'):
            snap(f'b{WHAT}_{n}_{m}', place_lord(make_boss(m) if n == 'boss' else make_thug(int(n), m), n+m, s, (x, y, z), math.radians(t)))
        print('RESULT 자리', WHAT, n, [round(q) for q in (*project((x, y, z+1.1*s)), *project((x, y, z+.72*s)), *project((x, y+hy*s, z+hz*s)))])
