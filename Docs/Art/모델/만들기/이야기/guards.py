# 경비대 후보: 대장 하나와 말없는 병사 둘. 저장소 맨 위에서: blender -b --factory-startup -P guards.py -- <그림 폴더> 안|나란히|구분|맨머리 [A|B|C]
#   영주의 뼈대와 얼굴 틀을 빌리고 옷만 새로 그렸다. 영주의 파랑과 금색이라 가죽옷의 강도와 갈린다. 투구는 tag='투구'인 부품이라 벗길 수 있다 (villa_win2)
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); A_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(A_[0]).replace('\\', '/'); WHAT = A_[1]; WHICH = A_[2] if len(A_) > 2 else 'A'
exec(open(HERE_+'/kit.py', encoding='utf8').read()); exec(open(HERE_+'/people.py', encoding='utf8').read()); B_ = open(HERE_+'/big_gusto.py', encoding='utf8').read(); exec(B_[B_.index('BIG = {'):B_.index('def lord(')])
BLUE, NAVY, IRON, GOLD_, CLOTH, RED, DARK_ = ('3E63A0', '294473'), ('2C3F66', '1D2A48'), ('AEB6BE', '767F8A'), (GOLD, GOLDS), ('EFE6D2', 'C4B8A6'), ('B33A3E', '7E2530'), ('3A2A22', '231813')
MEN = (('1', ('4A3326', '2F2019'), ('E9B48E', 'C4835F')), ('3', ('C08A4A', '8A5F2E'), ('F0C7A6', 'CE9575')), ('2', ('5A3A28', '3A251A'), ('E6AE86', 'BE7E5A')))      # 병사 둘, 대장
def on_body(z, r=.006): a, b, c = interp(z, BODY); return z, a+r, b+r, c
def helm(s, T, prof, col, ink=1.8, sq=.96, n=60, wave=lambda a: 0):
    s.rings([[np.array(T @ Vector((r*math.cos(a), r*sq*math.sin(a), z+wave(a)*(k[0] if k else 0)))) for a in (TAU*i/n for i in range(n))] for r, z, *k in prof], col, 'Head', ink); s.parts[-1]['tag'] = '투구'
def tagged(s, n0, tag='투구'):
    for p in s.parts[n0:]: p['tag'] = tag
def plume(s, T, P, W, col): s.sweep([tuple(T @ Vector(p)) for p in P], W, col, 'Head', 1.6, side=(1, 0, 0), n=18)
def moustache(s, col, big=1.0):
    for d in (-1, 1): s.sweep([(.002+d*.002, -.144, .803), (.002+d*.026*big, -.143, .803), (.002+d*.050*big, -.128, .797), (.002+d*.066*big, -.112, .806)], [(.006, .006), (.0115, .009), (.0080, .007), (.0015, .0015)], col, 'Head', 1.5, side=(0, 0, 1))
def shave(s, k, hair):      # 얼굴 틀에 딸린 수염과 눈썹을 뗀다. 강도와 같은 수염이라 헷갈린다
    def out(p):
        c = p['v'].mean(0); flat = p.get('face') is not None
        return p['col'][0] in (hair[0], hair[1], INK_) and ((c[1] < -.055 and c[2] < .822 and p['col'][0] != INK_) or (flat and c[2] > .868 and p['col'][0] in (hair[0], INK_)))
    s.parts = [p for p in s.parts if not out(p)]; cx, cz = FACE[k]['at']; b = FACE[k]['size'][1]
    s.brow = lambda P, w: [(s.stroke(s.head, Q, w+.0011, (INK_, None), .0038), s.stroke(s.head, Q, w, hair, .0046)) for Q in (P, mirror(P))]; s.at = cx, cz, b
    if k != '2': s.brow([(cx-.022, cz+b+.010), (cx-.006, cz+b+.0145), (cx+.011, cz+b+.014), (cx+.026, cz+b+.006)], .0040)
def scowl(s, k, hair, w):      # 딱딱한 얼굴: 가운데로 몰린 굵은 눈썹
    cx, cz, b = s.at; s.brow([(cx-.030, cz+b-.001), (cx-.012, cz+b+.0065), (cx+.010, cz+b+.013), (cx+.030, cz+b+.010)], .0058*w)
def cape(s, col):
    w = lambda p: ({'Spine2': 1} if p[2] > .62 else {'Spine2': .5, 'Spine': .5}); R = []
    for z, rx, ry, cy, g in ((.736, .062, .056, -.020, 0), (.712, .112, .086, -.016, 0), (.66, .146, .120, -.008, .3), (.52, .160, .146, .002, .8), (.33, .172, .166, .012, 1), (.325, .166, .160, .012, 1), (.52, .153, .139, .002, .8), (.66, .139, .113, -.008, .3), (.712, .105, .079, -.016, 0)): R.append([np.array((.002+rx*(1+.035*g*math.sin(8*a))*math.cos(a), cy+ry*(1+.035*g*math.sin(8*a))*math.sin(a), z)) for a in (math.radians(-24)+math.radians(228)*i/50 for i in range(51))])
    s.rings(R, col, w, 1.7, False)
def pads(s, col, r=1.0):      # 어깨 갑옷
    for d in (-1, 1): L = ('Left' if d > 0 else 'Right')+'Arm'; s.ball((.002+d*.112, -.016, .703), (.050*r, .052*r, .034*r), col, L, 1.7); s.sweep([(.002+d*.160, -.016+.050*math.cos(a), .690+.050*math.sin(a)) for a in np.linspace(-.5, math.pi+.5, 9)], [(.006, .004)]*9, (GOLD, GOLDS) if col != IRON else IRON, L, 1.3, side=(1, 0, 0), n=8, k=3)
def make_guard(kind, chief=False, i=0, mood='보통', bare=False):
    k, hair, skin = MEN[2 if chief else i]; back = with_face(k, hair=hair, hair2=(hair[1], None), skin=skin, eye='3A3A44'); s = Lord(); human(s, k, mood); back(); shave(s, k, hair)
    if chief or mood == '화남': scowl(s, k, hair, 1.25 if chief else .8)
    s.ball((.002, -.018, .895), (.094, .088, .048), hair, 'Head', 1.6)      # 투구 아래의 머리카락. 벗었을 때만 보인다
    hm = s.parts[-1]; hm['tag'] = '머리'
    T = Matrix.Translation((.000, -.024, .888)) @ Matrix.Rotation(math.radians(-6), 4, 'X')
    if kind == 'A':      # 문장 조끼와 둥근 투구
        torso(s, IRON if not chief else BLUE, hem=.31); arms(s, NAVY, IRON, r=(.042, .040, .036, .033), end=.318, cuffr=.040); legs(s, NAVY, DARK_, .050); b = s.body
        s.loft([on_body(.318, .005), on_body(.40, .007), on_body(.52, .007), on_body(.64, .007), on_body(.700, .004)], BLUE, skirted, 1.7, 24, e=2.15); t = s.parts[-1]
        s.decal(t, [(-.052, .335), (.056, .335), (.056, .655), (-.052, .655)], CLOTH, .0016, .0014); crest(s, t, .002, .565, .050, .0034, GOLD_); s.loft([on_body(.443, .0115), on_body(.455, .0135), on_body(.467, .0115)], DARK_, skirted, 1.5, 6, e=2.15); y_ = -interp(.455, BODY)[1]+interp(.455, BODY)[2]-.014; s.ball((.002, y_, .455), (.021, .006, .017), GOLD_, by_height, 1.4); s.ball((.002, y_-.004, .455), (.012, .005, .009), DARK_, by_height, 0)
        s.loft([(.690, .092, .080, -.020), (.706, .086, .078, -.024), (.730, .066, .062, -.026), (.744, .054, .052, -.026)], IRON, 'Spine2', 1.6, 8)
        helm(s, T, [(.104, -.022), (.109, -.014), (.110, .010), (.103, .042), (.080, .074), (.044, .094), (.006, .099)], IRON); helm(s, T, [(.110, -.024), (.1155, -.020), (.1155, .000), (.110, .004)], GOLD_ if chief else BLUE, 1.5); n0 = len(s.parts)
        s.sweep([tuple(T @ Vector(p)) for p in ((.002, -.108, .010), (.002, -.113, -.018), (.002, -.114, -.046))], [(.011, .005), (.010, .005), (.007, .004)], GOLD_ if chief else IRON, 'Head', 1.5, side=(1, 0, 0)); s.ball(tuple(T @ Vector((0, 0, .100))), (.014, .014, .014), GOLD_ if chief else IRON, 'Head', 1.5)
        if chief: plume(s, T, [(.0, .0, .098), (.0, .010, .140), (.0, .060, .165), (.0, .118, .120), (.0, .136, .050)], [(.010, .010), (.020, .018), (.028, .022), (.024, .020), (.003, .003)], RED)
        tagged(s, n0)
        if chief: cape(s, RED); pads(s, GOLD_, .95)
        else: pads(s, IRON, .9)
    if kind == 'B':      # 배 모양 투구와 가슴 갑옷, 부푼 줄무늬 소매
        torso(s, BLUE, hem=.33); arms(s, BLUE, CLOTH, r=(.052, .056, .040, .034), end=.318, cuffr=.040); legs(s, CLOTH if chief else NAVY, DARK_, .050)
        for d in (-1, 1):
            for x in (.085, .125, .165): s.sweep([(.002+d*x, -.016+.0560*math.cos(a), .690+.0560*math.sin(a)) for a in np.linspace(0, TAU, 13)], [(.008, .003)]*13, GOLD_, limb([('Left' if d > 0 else 'Right')+q for q in ('Shoulder', 'Arm', 'ForeArm', 'Hand')], [.062, .198, .346], 0), 0, side=(1, 0, 0), n=8, k=3)
        s.loft([on_body(.452, .004), on_body(.462, .012), on_body(.52, .013), on_body(.58, .014), on_body(.64, .012), on_body(.690, .006), on_body(.708, .002)], IRON, by_height, 1.8, 24, e=2.15); t = s.parts[-1]
        s.stroke(t, [(.002, .690), (.002, .58), (.002, .47)], .0022, (IRON[1], None), .0016); crest(s, t, .050, .640, .026, .0024, GOLD_)
        s.decal(t, [(-.074, .676), (-.046, .692), (.104, .515), (.096, .478)], RED if chief else NAVY, .0036, .0016); belt(s, .448, DARK_, DARK_)
        s.loft([(.694, .070, .066, -.022), (.712, .092, .086, -.028), (.728, .088, .082, -.030), (.742, .056, .054, -.028)], CLOTH, 'Spine2', 1.6, 8)
        up = lambda a: abs(math.sin(a))**3; helm(s, T, [(.094, -.004, 0), (.124, -.006, .030), (.146, -.006, .062), (.146, .001, .062), (.122, .004, .032), (.098, .006, 0)], GOLD_ if chief else IRON, 1.7, 1.0, wave=up); helm(s, T, [(.099, -.004), (.101, .016), (.092, .050), (.068, .082), (.036, .098), (.005, .102)], IRON); n0 = len(s.parts)
        s.sweep([tuple(T @ Vector((0, .092*math.cos(a), .020+.100*math.sin(a)))) for a in np.linspace(.15, math.pi-.15, 9)], [(.004, .004), (.005, .016), (.006, .026), (.006, .032), (.006, .034), (.006, .032), (.006, .026), (.005, .016), (.004, .004)], GOLD_ if chief else IRON, 'Head', 1.6, side=(1, 0, 0), n=12, k=4)
        if chief: plume(s, T, [(-.088, .030, .030), (-.112, .060, .080), (-.120, .110, .110), (-.116, .160, .085)], [(.006, .006), (.022, .012), (.026, .014), (.002, .002)], RED)
        tagged(s, n0)
    if kind == 'C':      # 눈까지 덮는 큰 투구와 누빈 코트
        torso(s, BLUE, hem=.25); arms(s, BLUE, DARK_, r=(.046, .046, .040, .036), end=.322, cuffr=.040); legs(s, CLOTH, DARK_, .050); b = s.body
        for x in (-.075, -.040, .044, .079): s.stroke(b, [(x*.9, .690), (x, .56), (x, .42), (x, .27)], .0016, (BLUE[1], None), .0016, True)
        s.decal(b, [(-.014, .26), (.018, .26), (.018, .70), (-.014, .70)], GOLD_, .0026, .0012); belt(s, .462, DARK_, DARK_); R_ = RED if chief else CLOTH
        s.loft([(.692, .080, .074, -.022), (.710, .094, .088, -.028), (.732, .084, .080, -.030), (.748, .058, .056, -.028)], R_, 'Spine2', 1.7, 8)
        if chief:
            T = Matrix.Translation((.000, -.014, .896)) @ Matrix.Rotation(math.radians(-14), 4, 'X'); helm(s, T, [(.110, -.034), (.116, -.026), (.117, .010), (.108, .046), (.082, .078), (.044, .096), (.006, .100)], IRON); helm(s, T, [(.117, -.038), (.123, -.034), (.123, -.016), (.117, -.012)], GOLD_, 1.5); n0 = len(s.parts)
            s.sweep([tuple(T @ Vector((0, .108*math.cos(a), .004+.104*math.sin(a)))) for a in np.linspace(.35, math.pi+.10, 9)], [(.005, .004), (.007, .020), (.009, .030), (.010, .036), (.010, .038), (.010, .036), (.009, .032), (.008, .024), (.005, .005)], RED, 'Head', 1.6, side=(1, 0, 0), n=12, k=4); tagged(s, n0); cape(s, NAVY)
        else:
            T = Matrix.Translation((.000, -.026, .872)) @ Matrix.Rotation(math.radians(-3), 4, 'X') @ Matrix.Rotation(math.radians((-5, 6)[i]), 4, 'Y'); helm(s, T, [(.122, -.046), (.128, -.040), (.129, .000), (.122, .044), (.098, .082), (.054, .106), (.006, .112)], IRON); helm(s, T, [(.129, -.050), (.135, -.046), (.135, -.026), (.129, -.022)], BLUE, 1.5); n0 = len(s.parts)
            s.ball(tuple(T @ Vector((0, 0, .113))), (.016, .016, .016), GOLD_, 'Head', 1.5); tagged(s, n0)
    if chief: moustache(s, hair, 1.2)
    if bare is not None: s.parts = [p for p in s.parts if p.get('tag') != ('투구' if bare else '머리')]      # None이면 둘 다 남긴다 (게임용)
    return s
def spear(tag, scale, at, turn, wide, chief, low=False):      # 창: 쥔 손 자리에 세운다
    hx_, hy, hz = hands()[1]; return place_lord(spear_shape(hx_-.014, hy-.030, chief), tag+'창', scale, at, turn, wide)
def spear_shape(x, y, chief):
    s = Lord(); top = 1.16 if chief else 1.10
    s.sweep([(x, y, -.035), (x, y, .5), (x, y, top)], [(.0085, .0085)]*3, ('8A5E38', '5E3E25'), 'Hips', 1.5, side=(1, 0, 0), n=10); s.sweep([(x, y, top-.01), (x, y, top+.035), (x, y, top+.125)], [(.010, .007), (.030, .009), (.001, .001)], IRON, 'Hips', 1.6, side=(1, 0, 0), n=10); s.ball((x, y, top-.012), (.015, .015, .012), (GOLD, GOLDS), 'Hips', 1.4)
    if chief: s.sweep([(x+.004, y-.004, top-.03), (x+.060, y-.006, top-.045), (x+.125, y-.004, top-.040)], [(.006, .003), (.032, .003), (.004, .002)], RED, 'Hips', 1.5, side=(0, 0, 1), n=10)
    return s
SZ = lambda chief: (1.72, 1.06) if chief else (1.55, 1.0)
def guard(kind, tag, x, y=0, chief=False, i=0, mood='보통', turn=12, bare=False, arm=True):
    k, w = SZ(chief); stand(26); g = make_guard(kind, chief, i, mood, bare); at = (x, y, (.096-RIG[MX+'LeftFoot'][0][2])*k); t = math.radians(turn); return place_lord(g, tag, k, at, t, w)+(spear(tag, k, at, t, w, chief) if arm else [])
def gusto(x, tag='gu'): stand(36); return place_lord(fat('B'), tag, 1.5, (x, 0, .10), math.radians(12), 1.28)
def shade(x, r=.42, y=0): return quad('그늘', [(x+r*math.cos(t), y+.22*math.sin(t), .004) for t in np.linspace(0, TAU, 40)[:-1]], '8D7E62')
V = lambda h, z=2.35: ((0, -16, z), (0, 16, -1.52), 2*math.degrees(math.atan(h/16)), 0)
wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1); L = [quad('바닥', [(-9, -3, 0), (9, -3, 0), (9, 6, 0), (-9, 6, 0)], 'A89878')]
if WHAT == '안': L += guard(WHICH, 'c', 0, -.1, True)+guard(WHICH, 's0', -1.25, .35, False, 0)+guard(WHICH, 's1', 1.25, .35, False, 1)+[shade(0, y=-.1), shade(-1.25, y=.35), shade(1.25, y=.35)]; snap('안_'+WHICH, L, False, V(1.36, 2.49), (1300, 980))
if WHAT == '나란히': L += shopper('Farmer', -2.75, 0, 0, 1.5, 12)+shopper('OldMan', -1.7, 0, 0, 1.5, 12)+guard(WHICH, 's0', -.55, 0, False, 0)+guard(WHICH, 'c', .75, 0, True)+gusto(2.35)+[shade(x) for x in (-2.75, -1.7, -.55, .75, 2.35)]; snap('나란히_'+WHICH, L, False, V(1.36, 2.49), (2200, 900))
if WHAT == '구분':      # 강도 대장과 부하 옆에
    X = (-2.9, -1.75, -.45, .85, 2.15); stand(24); L += place_lord(make_thug(1, '욕심'), 't', 1.55, (X[0], 0, .10), math.radians(12))+place_lord(make_boss('욕심'), 'b', 1.75, (X[1], 0, .11), math.radians(12), 1.10)
    for k, x in zip('ABC', X[2:]): L += guard(k, k, x, 0, True)
    L += [shade(x) for x in X]; snap('구분', L, False, V(1.36, 2.49), (2200, 900))
if WHAT == '맨머리':      # 투구를 벗은 모습
    for k, x in zip('ABC', (-1.9, 0, 1.9)): L += guard(k, k, x-.42, 0, True, bare=True, arm=False)+guard(k, k+'s', x+.48, .3, False, 0, bare=True, arm=False)+[shade(x-.42), shade(x+.48, y=.3)]
    snap('맨머리', L, False, V(1.05), (2200, 800))
