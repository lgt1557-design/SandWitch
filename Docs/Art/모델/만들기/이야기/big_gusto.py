# 큰 풍채의 구스토 후보 셋. 지금 구스토(얼굴 1번, B의 옷)를 그대로 만든 다음 몸과 얼굴의 살만 부풀린다. 뼈대와 동작은 그대로다
# 저장소 맨 위에서: blender -b --factory-startup -P big_gusto.py -- <그림 폴더> line|turn|seat|acts|jump [A|B|C]
# 몸 = [(높이, 옆, 앞, 뒤)] 배율, 팔 = 굵기 배율, 넓이 = 다리와 팔까지 함께 옆과 앞뒤로 늘리는 배율(Unity에서는 뿌리의 x, z 크기), 볼 = 얼굴 아래쪽의 배율
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); OUT, WHAT, *R_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(OUT).replace('\\', '/')
exec(open(HERE_+'/kit.py', encoding='utf8').read())
BIG = {'지금': None,
       'A': dict(몸=[(.27, 1.20, 1.16, 1.06), (.49, 1.62, 1.80, 1.22), (.73, 1.08, 1.04, 1.03)], 팔=1.14, 다리=1.12, 넓이=1.0, 볼=1.22, 턱=.80, 머리=1.0),
       'B': dict(몸=[(.27, 1.12, 1.06, 1.04), (.36, 1.20, 1.24, 1.06), (.46, 1.30, 1.44, 1.10), (.54, 1.28, 1.42, 1.10), (.62, 1.20, 1.20, 1.08), (.73, 1.14, 1.04, 1.02)], 팔=1.16, 다리=1.04, 넓이=1.28, 볼=1.30, 턱=1.0, 머리=1.10),
       'C': dict(몸=[(.27, 1.00, 1.02, 1.00), (.61, 1.54, 1.52, 1.24), (.71, 1.40, 1.16, 1.12), (.735, 1.20, 1.05, 1.05)], 팔=1.42, 다리=1.02, 넓이=1.10, 볼=1.14, 턱=.66, 머리=1.02)}
# 게임용: B를 뿌리의 크기 없이 살에만 구워 넣은 것. 뼈의 자리가 마녀와 같아야 동작, 손의 샌드위치, 카메라가 그대로 맞는다
# 배의 앞쪽은 1.28보다 덜 늘린다: 쉴 때 무릎 위에 모은 손이 배에 묻히지 않게
BIG['G'] = dict(몸=[(z, a*1.28, f, b*1.25) for (z, a, _, b), f in zip(BIG['B']['몸'], (1.20, 1.34, 1.60, 1.46, 1.40, 1.28))], 팔=1.45, 다리=1.30, 벌림=1.22, 넓이=1.0, 볼=1.30, 턱=1.0, 머리=1.10)
sm = lambda t: (lambda u: u*u*(3-2*u))(max(0, min(1, t)))
def fat(k, mood='보통'):
    return fatten(make_H('1', mood), k)
def fatten(s, k):
    o = BIG[k]; s.wide = 1.0
    if not o: return s
    s.wide = o['넓이']; HEADK = [(.715, 1.0), (.735, 1+(o['볼']-1)*1.25), (.760, 1+(o['볼']-1)*1.35), (.790, o['볼']), (.822, 1+(o['볼']-1)*.62), (.855, 1+(o['볼']-1)*.34), (.892, 1+(o['볼']-1)*.16), (.93, 1.0)]
    for p in s.parts:
        w = p['bone'](p['v'][0]); n = ' '.join(w); v = p['v']
        if 'Head' in w:      # 얼굴 가운데(코, 콧수염의 뿌리)는 두고 볼만 부풀린다. 몸을 넓힌 만큼 머리는 되좁힌다
            for q in v:
                c = interp(q[2], HEADK)[0]; x = q[0]-.002; q[0] = .002+x*(1+(c-1)*sm(abs(x)/.055)); q[1] = -.030+(q[1]+.030)*(1+(c-1)*.25*sm(abs(x)/.04))
                for a, m in ((0, .002), (1, -.030)): q[a] = m+(q[a]-m)*o['머리']/s.wide
                q[2] = .752+(q[2]-.752)*o['머리']
        elif 'Hand' in n and 'Arm' not in n and 'Shoulder' not in n: v[:, 1] = -.016+(v[:, 1]+.016)/s.wide**.5
        elif 'Arm' in n or 'Shoulder' in n:
            for q in v: t = 1+(o['팔']-1)*(1-.45*sm((abs(q[0])-.10)/.24)); q[2] = .687+(q[2]-.687)*t; q[1] = -.016+(q[1]+.016)*t
        elif ('Leg' in n or 'Foot' in n) and 'Hips' not in w:
            c = np.array((RIG[MX+('Left' if v[:, 0].mean() > 0 else 'Right')+'Leg'][0][0], -.016, 0)); v[:, :2] = c[:2]*(o.get('벌림', 1), 1)+(v[:, :2]-c[:2])*o['다리']
        else:
            for q in v: a, f, b = interp(q[2], o['몸']); cy = interp(min(max(q[2], .30), .73), BODY)[2]; q[0] = .002+(q[0]-.002)*a; q[1] = cy+(q[1]-cy)*(f if q[1] < cy else b)
    t = o['턱']*o['머리']; s.ball((.002, -.060, .7405), (.066*t/s.wide, .050*t/s.wide, .026*t), s.skin, 'Head', 1.5)      # 접힌 턱: 턱 아래로 조금만 보인다
    return s
def lord(k, tag, scale, at, turn=0, mood='보통'): s = fat(k, mood); return place_lord(s, k+tag, scale, at, math.radians(turn), s.wide)
def open_arms(k): stand({'지금': 20, 'A': 40, 'B': 32, 'C': 36, 'G': 44}[k])
wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1); SEAT = (2.75, (-1.97, 4.5, -.39675)); ALL = ['지금', 'B', 'G'] if 'G' in R_ else ['지금', 'A', 'B', 'C']
def floor(w, d=6): return quad('바닥', [(-w, -3, 0), (w, -3, 0), (w, d, 0), (-w, d, 0)], 'A89878')
def shade(x, y, r, c='8D7E62'): return quad('그늘', [(x+r*math.cos(t), y+r*.6*math.sin(t), .004) for t in np.linspace(0, TAU, 40)[:-1]], c)
if WHAT == 'line':      # 마녀, 지금, 후보 셋
    N = [floor(9)]; stand(); N += place_witch('L', 1.75, (-3.0, 0, .06), math.radians(12))
    for i, k in enumerate(ALL): open_arms(k); N += lord(k, 'l', 1.75, (-1.55+1.5*i, 0, .11), 12)
    N += [shade(-3.0+1.5*i+(-.05 if i else 0), 0, .48) for i in range(len(ALL)+1)]; snap('line', N, False, ((0, -16, 2.6), (0, 16, -1.62), 2*math.degrees(math.atan(1.18/16)), 0), (2400, 800))
if WHAT == 'turn':      # 옆모습
    N = [floor(9)]
    for i, k in enumerate(ALL): open_arms(k); N += lord(k, 't', 1.75, (-2.3+1.5*i, 0, .11), 78)+[shade(-2.3+1.5*i, 0, .48)]
    snap('turn', N, False, ((0, -16, 2.6), (0, 16, -1.62), 2*math.degrees(math.atan(1.18/16)), 0), (2000, 800))
if WHAT == 'seat':      # 라운드 카메라의 앉은 자리
    act('Idle', 1); 'G' in R_ or snap('seat_마녀', place_witch('S', *SEAT))
    for k in ALL: snap('seat_'+k, lord(k, 's', *SEAT))
k = R_[0] if R_ else 'A'
if WHAT == 'acts':      # 먹는 동작을 그대로 얹어 손이 배에 묻히는지 본다
    hand = lambda: max((lambda q: (q.z+q.y*.5))(ARM.matrix_world @ ARM.pose.bones['Food'].head) for _ in (0,)); best = max(range(20, 80, 2), key=lambda f: (act('Meal4', f), hand())[1]); N = [floor(9)]
    for j, (a, f, m) in enumerate((('Idle', 1, '보통'), ('Meal4', best, '먹기'), ('Content', 21, '웃음'), ('Clear', 25, '웃음'), ('Sleep', 58, '보통'))):
        act(a, f); s = fat(k, m); N += place_lord(s, f'{k}{j}', 2.75, (-3.3+j*1.65, 0, 0), math.radians(-12), s.wide)
    snap('acts_'+k, N, False, ((0, -16, 2.95), (0, 16, -.95), 2*math.degrees(math.atan(1.22/16)), 0), (2100, 620))
if WHAT == 'jump':      # 웅크림, 뛰어오름, 내려옴
    N = [floor(9)]
    def pose(up, arm, fore, leg, knee, spine, turn):
        act(None, 1)
        for L, d in (('Left', 1), ('Right', -1)):
            turn_bone(L+'Arm', -d*arm, 'Y'); turn_bone(L+'ForeArm', -d*fore, 'Y'); turn_bone(L+'UpLeg', leg[d < 0], 'X'); turn_bone(L+'UpLeg', -d*10, 'Y'); turn_bone(L+'Leg', knee[d < 0], 'X')
        turn_bone('Spine', spine, 'X'); return up
    for j, (up, arm, fore, leg, knee, sp, m) in enumerate(((.0, -42, -12, (-62, -62), (78, 78), 16, '욕심'), (1.25, 48, 18, (-52, -12), (74, 46), -6, '웃음'), (.72, 16, 22, (-20, -30), (30, 38), 5, '웃음'))):
        pose(up, arm, fore, leg, knee, sp, 0); low = min((ARM.matrix_world @ ARM.pose.bones[MX+L+'ToeBase'].head).z for L in ('Left', 'Right')); s = fat(k, m); x = -1.9+1.9*j; N += place_lord(s, f'{k}j{j}', 1.75, (x, 0, up-low*1.75+.05), math.radians(12), s.wide); N.append(shade(x, 0, .55-.14*up))
    snap('jump_'+k, N, False, ((0, -16, 2.9), (0, 16, -1.30), 2*math.degrees(math.atan(1.72/16)), 0), (1500, 900))
