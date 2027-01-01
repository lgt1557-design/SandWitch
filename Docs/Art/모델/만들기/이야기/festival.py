# 축제 대결의 배경(성안의 시장)과 상대 요리사를 찍는다. 저장소 맨 위에서: blender -b --factory-startup -P festival.py -- <그림 폴더> [bg,rival,...]
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); OUT, *R_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(OUT).replace('\\', '/'); WHAT = R_[0].split(',') if R_ else ['bg', 'rival']
exec(open(HERE_+'/kit.py', encoding='utf8').read()); rnd = random.Random(4)
if 'bg' in WHAT:
    B = []; GY = 0
    # 하늘, 성벽
    wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('A9D8EA')), 1)
    def stones(x0, x1, y, z0, z1, h=.42, w=1.0):
        B.append(quad('틈', [(x0, y+.01, z0), (x1, y+.01, z0), (x1, y+.01, z1), (x0, y+.01, z1)], '8A8272')); z = z0; k = 0
        while z < z1-.05:
            x = x0-(k % 2)*w*.5; t = min(h, z1-z)
            while x < x1:
                e = x+w*rnd.uniform(.8, 1.25); a, c = max(x, x0)+.012, min(e, x1)-.012
                if c > a+.05:
                    B.append(quad('돌', [(a, y, z+.012), (c, y, z+.012), (c, y, z+t-.012), (a, y, z+t-.012)], rnd.choice(('CFC5AE', 'C8BDA5', 'D5CCB7'))))
                    if rnd.random() < .22: m = (a+c)/2; B.append(ink_line('금', [(m-.16, y, z+t*.5), (m, y, z+t*.55), (m+.14, y, z+t*.46)], .010, '6F6757', (0, -1, 0)))
                x = e
            z += h; k += 1
    stones(-12, 12, 15.5, 0, 3.6)
    # 바닥: 밝은 네모 돌. 이음새는 검정이 아니라 바탕보다 어두운 갈색 (스타일가이드 1.1절 가게 바닥 규칙)
    B.append(quad('땅', [(-14, 2.5, -.02), (14, 2.5, -.02), (14, 16.5, -.02), (-14, 16.5, -.02)], 'A08F72')); y = 2.5; k = 0
    while y < 16:
        d = .72; x = -12-(k % 2)*.5
        while x < 12:
            w = rnd.uniform(.85, 1.45); B.append(quad('판석', [(x+.02, y+.02, -.01), (x+w-.02, y+.02, -.01), (x+w-.02, y+d-.02, -.01), (x+.02, y+d-.02, -.01)], rnd.choice(('C9B691', 'C3AF89', 'CFBD9A'))))
            if rnd.random() < .10: B.append(ink_line('금', [(x+w*.3, y+d*.4, -.008), (x+w*.5, y+d*.5, -.008), (x+w*.75, y+d*.45, -.008)], .009, '85745A'))
            x += w
        y += d; k += 1
    # 장터의 가판 셋
    def stall(k, name, c1, c2):
        b, c = vg.V(), vg.V(); aw = vg.awning; vg.awning = lambda b_, c_, w, y0, z0, y1, z1, n, a, d_: aw(b_, c_, w, y0, z0, y1, z1, n, c1, c2); vg.STALL[k](b, c, random.Random(6)); vg.awning = aw; L = [baked(b, name, 2048)]
        if c.v: L.append(baked(c, name+'천', 1024, vg.CLOTH))
        return L
    S1, S2 = stall('A', '가판빨강', vg.CREAM, 'B9483F'), stall('B', '가판초록', vg.CREAM, '4F8A5A'); S3 = stall('A', '가판파랑', vg.CREAM, '4A6FA5')
    for S, x, y in ((S3, -5.0, 12.3), (S2, .55, 12.9), (S1, 5.5, 12.3)): B += [put(m, x, y, 0, .82, line=.9) for m in S]
    # 줄에 매단 깃발
    for x0, x1, y, z in ((-7, -1.3, 10.6, 2.50), (-1.3, 3.6, 10.6, 2.50), (3.6, 9, 10.6, 2.50)):
        Q = spline([(x0, y, z), ((x0+x1)/2, y, z-.30), (x1, y, z)], 12); B.append(ink_line('줄', [tuple(q) for q in Q[::3]]+[tuple(Q[-1])], .014, '5B4630', (0, -1, 0)))
        for i in range(1, 12): p = Q[int(i*len(Q)/12)]; w = .15; B.append(quad('깃발틀', [(p[0]-w-.016, y-.004, p[2]+.005), (p[0]+w+.016, y-.004, p[2]+.005), (p[0], y-.004, p[2]-.335)][::-1], INK_)); B.append(quad('깃발', [(p[0]-w, y-.01, p[2]), (p[0]+w, y-.01, p[2]), (p[0], y-.01, p[2]-.30)][::-1], ('B9483F', 'E3B64A', '4A6FA5', 'F4EFE0')[i % 4]))
    # 구경꾼. 얼굴이 음식보다 눈에 띄지 않게 멀리, 작게
    for who, x, y, c, f, a in (('Squirrel', -5.75, 10.7, 1, 'Normal', 1), ('Lady', -3.25, 11.3, 2, 'Normal', 3), ('Lady', -2.25, 10.5, 1, 'Happy', 1), ('Farmer', -1.2, 11.1, 2, 'Happy', 9), ('OldMan', .9, 10.9, 1, 'Normal', 5), ('Mole', 1.9, 10.5, 1, 'Normal', 1), ('Farmer', 2.9, 11.2, 1, 'Happy', 1), ('Lady', 3.85, 10.7, 3, 'Happy', 7)): B += shopper(who, x, y, 0, 1.32, rnd.uniform(-14, 14), c, f, 'Idle', a, 1.0)
    bb = vg.V(); vg.barrel(bb, random.Random(2)); BA = baked(bb, '통', 1024); cc = vg.V(); vg.crate(cc, random.Random(2)); CR = baked(cc, '궤짝', 1024)
    for m, x, y in ((BA, -2.75, 11.7), (CR, 3.3, 12.2), (BA, 7.1, 10.3)): B.append(put(m, x, y, 0, 1))
    snap('bg', B, False)
# ---------- 상대의 조리대와 요리사. 자리마다 몸, 조리대, 샌드위치의 단계를 따로 찍어 HTML에서 겹친다 ----------
SPOT = {'1': dict(at=(-2.0, 5.5), s=1.9, turn=12), '2': dict(at=(1.80, 4.9), s=1.86, turn=-4), '3': dict(at=(2.72, 6.4), s=1.9, turn=-14), '4': dict(at=(0, 5.55), s=1.5, turn=0)}      # 4 = 사용자가 고른 정면
if 'rival' in WHAT:
    (RC, CW, _), F_ = rival_counter('상대조리대', 'B33A3E', 'E3B64A'), food_set(); print('RESULT 음식', sorted(F_)[:60]); act('Idle', 1); hz = np.mean([h[2] for h in hands()]); hy = np.mean([h[1] for h in hands()]); print('RESULT 손', hands()); pos = {}
    CH = {m: make_chef('3', m) for m in ('보통', '웃음')}
    for k in (R_[1] if len(R_) > 1 else '123'):
        q = SPOT[k]; (x, y), s, t = q['at'], q['s'], math.radians(q['turn']); cs = s*.84/1.545*1.05      # 조리대의 너비를 몸에 맞춘다
        top = 1.125*cs; z = top-hz*s+.02*s; f = lambda a, b: (x+a*math.cos(t)-b*math.sin(t), y+a*math.sin(t)+b*math.cos(t))      # a = 오른쪽, b = 뒤
        cx, cy = f(0, hy*s-.20*cs); C = [put(m, cx, cy, 0, cs, q['turn']) for m in RC]
        for m in CH: snap(f'rival{k}_{m}', place_lord(CH[m], f'{k}{m}', s, (x, y, z), t))
        snap(f'table{k}', C); bx, by = f(-.0, hy*s-.20*cs-.17*cs); n = .86
        for i in range(6): snap(f'sand{k}_{i}', stack(F_, i, bx, by, top, cs*n, q['turn']))
        pos[k] = [project((bx, by, top)), project((x, y, z+.98*s))]; print('RESULT 자리', k, pos[k])
if 'lord' in WHAT:
    act('Idle', 1); tz = np.mean([h[2] for h in hands()])*2.75-.397-.10; JT = judge_table('심사상', 2.5/tz, '35538C', 'E3B64A'); print('RESULT 상', tz); snap('judge', [put(m, -1.93, 3.86, 0, tz) for m in JT]); print('RESULT 접시', project((-1.02, 3.86, tz)), project((-.66, 3.86, tz)), project((-.95, 3.5, tz)))
    for m in ('보통', '웃음'): snap('lord_'+m, place_lord(make_H('1', m), 'L'+m, 2.75, (-1.97, 4.5, -.39675)))
