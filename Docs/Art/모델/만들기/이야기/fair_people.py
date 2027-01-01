# 축제의 두 사람 후보 셋씩 (그림만): 상대 요리사 스타카토와 다른 성의 영주 포르테. 구스토의 뼈대와 얼굴 틀을 빌리고 머리, 옷, 모자는 새로 그렸다
# 저장소 맨 위에서: blender -b --factory-startup -P fair_people.py -- <그림 폴더> 요리사|영주 나란히|얼굴|시장 [A|B|C]
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); A_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(A_[0]).replace('\\', '/'); WHO_, WHAT = A_[1:3]; WHICH = A_[3] if len(A_) > 3 else 'ABC'
exec(open(HERE_+'/kit.py', encoding='utf8').read()); exec(open(HERE_+'/people.py', encoding='utf8').read()); B_ = open(HERE_+'/big_gusto.py', encoding='utf8').read(); exec(B_[B_.index('BIG = {'):B_.index('def lord(')])
WHITE, RED, RED2, DARK_, GOLD_, STEEL = ('F7F1E4', 'CFC6BD'), ('B9373B', '82262F'), ('8E2B33', '5F1C26'), ('3A2A22', '231813'), (GOLD, GOLDS), ('BFC6CC', '838C96')
def face(k, mood, hair, young=True, **new):
    """얼굴 틀에서 수염과 주름을 떼고 눈, 코, 입, 귀, 눈썹만 남긴다"""
    back = with_face(k, hair=hair, hair2=(hair[1], None), **new); s = Lord(); human(s, k, mood); skin = FACE[k]['skin']; s.at = (*FACE[k]['at'], FACE[k]['size'][1]); back()
    def drop(p):
        flat = p.get('face') is not None; c = p['v'].mean(0)
        if p['col'][0] in hair[:2]: return True
        if flat and p['col'][0] == INK_ and c[2] > s.at[1]+s.at[2]+.006: return True      # 눈썹의 테두리
        if flat and p['col'][0] == INK_ and c[2] < .790 and (young and mood == '보통'): return True      # 한쪽만 올라간 입
        return young and flat and p['col'] == (skin[1], None)
    s.parts = [p for p in s.parts if not drop(p)]; s.hair = hair; s.skin = skin; return s
def brows(s, inn, out, w=.0042, up=0):      # 눈썹: 안쪽과 바깥쪽의 높이
    cx, cz, b = s.at; P = [(cx-.022, cz+b+.0085+inn), (cx-.004, cz+b+.0120+(inn+out)/2), (cx+.014, cz+b+.0110+out), (cx+.027, cz+b+.0050+out)]
    for Q in (P, mirror(P)): s.stroke(s.head, Q, w+.0011, (INK_, None), .0038); s.stroke(s.head, Q, w, s.hair, .0046)
def flat_mouth(s, w=.013, bend=0, z=.7725): s.stroke(s.head, [(.002-w, z-bend), (.002-w*.4, z), (.002+w*.4, z), (.002+w, z-bend)], .0019, up=.0028)
def roar(s, w=.036, dp=.030, z=.7745):      # 크게 웃는 입
    top = [(.002-w, z+.008), (.002-w*.5, z+.001), (.002, z-.001), (.002+w*.5, z+.001), (.002+w, z+.008)]; bot = [(.002+w*.84, z-dp*.5), (.002+w*.45, z-dp*.92), (.002, z-dp), (.002-w*.45, z-dp*.92), (.002-w*.84, z-dp*.5)]; M = [tuple(p) for p in spline(top, 5)[:-1]]+[tuple(p) for p in spline([top[-1], *bot, top[0]], 5)[:-1]]
    s.decal(s.head, M, ('7E2A2A', None), .0050, .0022); s.decal(s.head, clip(M, 0, -1, -(z-.0055)), ('FFFDF4', None), .0058); s.decal(s.head, clip(clip(oval(.002, z-dp*.98, w*.62, dp*.40), 0, -1, -(z-dp*.95)), 0, 1, z), ('E2706A', None), .0058)
def cap_hair(s, r=(.100, .094, .052), c=(.002, -.016, .893)):      # 정수리와 뒷머리
    s.ball(c, r, s.hair, 'Head', 1.7); s.ball((.002, .020, .852), (.096, .070, .074), s.hair, 'Head', 1.6)
def lock(s, P, W, side=(1, 0, 0), col=None, ink=1.6): s.sweep(P, W, col or s.hair, 'Head', ink, side=side, n=16)
def both(f):
    for d in (-1, 1): f(d, lambda x, y, z: (.002+d*x, y, z))
def rolled(s, col, cuff, r=(.041, .042, .036, .030), end=.235):      # 걷어 올린 소매와 맨 팔뚝
    arms(s, col, cuff, r=r, end=end, cuffr=.049)
    for d in (-1, 1): L = 'Left' if d > 0 else 'Right'; s.sweep([(.002+d*x, -.016, .684) for x in (end-.02, .29, .352)], [(.029, .029), (.027, .026), (.023, .021)], s.skin, limb([L+'Arm', L+'ForeArm', L+'Hand'], [.198, .346], 0), 1.6, side=(0, 0, 1), n=18)
def scarf(s, col):
    s.loft([(.700, .064, .060, -.020), (.716, .068, .064, -.022), (.738, .058, .056, -.024), (.746, .046, .044, -.024)], col, 'Spine2', 1.6, 8); s.ball((.002, -.088, .712), (.016, .012, .014), col, 'Spine2', 1.4)
    for d in (-1, 1): s.sweep([(.002+d*.006, -.092, .708), (.002+d*.022, -.108, .684), (.002+d*.030, -.116, .655)], [(.006, .004), (.015, .005), (.004, .003)], col, 'Spine2', 1.4, side=(1, 0, 0))
def front_y(z): a = interp(z, BODY); return a[2]-a[1]
def buttons(s, zs, x, col):
    for d in (-1, 1):
        for z in zs: s.ball((.002+d*x, front_y(z)+.003, z), (.0085, .006, .0085), col, by_height, 1.2)
def round_hat(s, T, prof, col, ink=1.8, n=64, sq=.95, up=0, wob=0, k=10):
    s.rings([[np.array(T @ Vector(((r+wob*g*math.cos(k*a))*math.cos(a), (r+wob*g*math.cos(k*a))*sq*math.sin(a), z+up*g*abs(math.cos(a))**2.5))) for a in (TAU*i/n for i in range(n))] for r, z, g in prof], col, 'Head', ink)
def sandwich_mark(s, on, x, z, k, up):      # 수놓은 샌드위치
    D = lambda P, c, u: s.decal(on, [(x+a*k, z+b*k) for a, b in P], (c, None), up+u, 0, .012)
    E = lambda a, b, z0, up_: [(a*math.cos(t), z0+b*math.sin(t)) for t in np.linspace(*((0, math.pi) if up_ else (math.pi, TAU)), 15)]
    D(E(2.02, .50, .10, True)+E(2.02, .44, -.14, False), INK_, 0); D(E(1.92, .33, -.18, False), 'DE9A45', .0008); D([(-1.95, -.18), (1.95, -.18), (1.95, -.02), (-1.95, -.02)], '8FBF4A', .0008); D([(-1.90, -.01), (1.90, -.01), (1.90, .11), (-1.90, .11)], 'D8483C', .0008); D(E(1.92, .38, .12, True), 'E8AE5A', .0008)
    for q in (-1.05, -.35, .35, 1.05): D([(q-.16, .20), (q-.04, .18), (q+.20, .38), (q+.06, .40)], 'B9742F', .0016)      # 바게트의 칼집
# ---------- 스타카토 ----------
def chef_A(mood='보통'):      # 바람에 쓸린 머리와 붉은 머리띠, 걷어 올린 소매, 허리에 꽂은 칼
    s = face('1', mood, ('3B3236', '241D22'), skin=('F3CBA8', 'D09873'), eye='6E3A22', lid=(.17, .24), size=(.0205, .0165), slant=.26, cheek='EFA48A'); cap_hair(s)
    for x, y, z, a, l in ((-.084, -.040, .915, -62, .060), (-.062, -.062, .928, -34, .072), (-.030, -.074, .936, -10, .084), (.006, -.078, .938, 14, .094), (.040, -.070, .934, 38, .090), (.070, -.050, .922, 62, .078), (-.040, -.010, .942, -24, .070), (.010, -.010, .946, 8, .078), (.056, -.006, .936, 44, .074)):
        t = math.radians(a+16); d_ = np.array((math.sin(t), .22, math.cos(t))); q_ = np.array((.002+x, y, z)); lock(s, [tuple(q_-d_*.022), tuple(q_+d_*l*.45), tuple(q_+d_*l+np.array((.014, .004, -.004)))], [(.024, .018), (.020, .014), (.0015, .0015)])
    both(lambda d, q: lock(s, [q(.096, -.040, .890), q(.102, -.040, .862), q(.098, -.046, .836)], [(.014, .010), (.012, .008), (.002, .002)], (0, 1, 0)))
    K = []
    for z, e in ((.897, .0), (.900, .004), (.913, .005), (.916, .0)): a = interp(z, [(.897, .0985, .0925), (.920, .0900, .0850)]); K.append([np.array((.002+(a[0]+e)*math.cos(t), -.029+(a[1]+e)*math.sin(t), z+.008*math.sin(t))) for t in (TAU*i/60 for i in range(60))])
    s.rings(K, RED, 'Head', 1.6, False)
    for P in (((.088, .020, .908), (.126, .034, .920), (.166, .050, .906)), ((.088, .020, .904), (.118, .038, .892), (.148, .056, .866))): lock(s, P, [(.008, .005), (.014, .005), (.003, .003)], (0, .3, 1), RED, 1.4)
    torso(s, WHITE, hem=.30); brows(s, -.004, .004, .0050); mood == '보통' and flat_mouth(s, .013, .0015); rolled(s, WHITE, RED); legs(s, ('4A4450', '322E38'), DARK_, .046); s.decal(s.body, [(.006, .715), (.076, .690), (.060, .50), (.050, .302), (.036, .302), (.040, .50), (.050, .66)], RED, .0024, .0014); buttons(s, (.52, .575, .63), .034, RED); belt(s, .455, DARK_, DARK_)
    for x, h in ((-.072, .060), (-.052, .070), (-.032, .058)): y = front_y(.455); s.sweep([(x, y-.006, .447), (x, y-.011, .447+h*.5), (x, y-.010, .447+h)], [(.0075, .005), (.0065, .005), (.0078, .005)], ('7A4A2C', '52301B'), by_height, 1.4, side=(1, 0, 0), n=10); s.ball((x, y-.008, .447), (.009, .006, .004), STEEL, by_height, 1.0)
    scarf(s, RED); return s
def chef_B(mood='보통'):      # 아주 높고 반듯한 모자, 먹빛 조리복과 긴 앞치마, 무표정
    s = face('3', mood, ('C98E4A', '94632C'), skin=('F7D3B5', 'D89F7E'), eye='3F5F54', lid=(.34, .42), size=(.0205, .0180), slant=.04, cheek='EE9F88'); cap_hair(s, (.101, .094, .040), (.002, -.016, .884))
    both(lambda d, q: lock(s, [q(.094, -.050, .890), q(.108, -.046, .850), q(.108, -.046, .806), q(.092, -.056, .776)], [(.018, .012), (.021, .014), (.019, .013), (.004, .004)], (0, 1, 0)))
    s.decal(s.head, [(-.088, .896), (.092, .896), (.094, .882), (.072, .889), (.044, .892), (.002, .893), (-.040, .892), (-.068, .889), (-.090, .882)], s.hair, .0056, .0014); brows(s, .0, -.001, .0036); mood == '보통' and flat_mouth(s, .013, 0)
    T = Matrix.Translation((.000, -.020, .900)) @ Matrix.Rotation(math.radians(-5), 4, 'X') @ Matrix.Rotation(math.radians(4), 4, 'Y'); round_hat(s, T, [(.090, -.012, 0), (.095, .0, 0), (.094, .042, 0), (.089, .046, 0)], WHITE); round_hat(s, T, [(.086, .040, .2), (.092, .090, .6), (.100, .140, 1), (.105, .172, 1), (.097, .190, .8), (.050, .200, .3), (.008, .202, 0)], WHITE, wob=.0045, k=12)
    K = ('4A4652', '302C38'); torso(s, K, hem=.28); arms(s, K, WHITE, r=(.039, .037, .034, .030), end=.318, cuffr=.039); legs(s, ('5A5560', '3B3742'), DARK_, .045); b = s.body; buttons(s, (.575, .63), .030, GOLD_)
    s.loft([(z, *[a+e for a, e in zip(interp(z, BODY), (.006, .006, 0))]) for z in (.262, .30, .36, .42, .48, .505)], WHITE, skirted, 1.7, 20, e=2.15); ap = s.parts[-1]; s.stroke(ap, [(.040, .44), (.044, .36), (.042, .29)], .0018, (WHITE[1], None), .0016); s.stroke(ap, [(-.046, .42), (-.050, .35), (-.046, .28)], .0018, (WHITE[1], None), .0016); belt(s, .500, WHITE); scarf(s, RED)
    y = front_y(.45); s.sweep([(.050, y-.010, .500), (.062, y-.014, .455), (.058, y-.012, .400)], [(.012, .004), (.018, .005), (.016, .003)], RED, skirted, 1.4, side=(1, 0, 0), n=10); return s
def chef_C(mood='보통'):      # 올리브 꼬치를 꽂은 납작모자, 샌드위치를 수놓은 붉은 앞치마
    s = face('3', mood, ('8C4A2A', '5F2F1A'), skin=('E6AE84', 'BE7F58'), eye='4A2C1A', lid=(.12, .20), size=(.0225, .0200), slant=.0, cheek='E48566'); cap_hair(s, (.103, .096, .044), (.002, -.016, .886))
    for x, y, z, r in ((-.098, -.040, .880, .026), (-.108, -.030, .848, .025), (-.102, -.030, .818, .022), (.098, -.040, .880, .026), (.108, -.030, .848, .025), (.102, -.030, .818, .022), (-.070, -.076, .904, .020), (-.040, -.092, .908, .020), (-.006, -.098, .910, .020), (.030, -.094, .909, .020), (.066, -.078, .905, .020)): s.ball((.002+x, y, z), (r, r*.9, r), s.hair, 'Head', 1.6)
    T = Matrix.Translation((.006, -.022, .908)) @ Matrix.Rotation(math.radians(-10), 4, 'Y') @ Matrix.Rotation(math.radians(-10), 4, 'X'); round_hat(s, T, [(.092, -.010, 0), (.097, .0, 0), (.096, .014, 0), (.090, .018, 0)], RED); round_hat(s, T, [(.086, .012, 0), (.114, .022, .5), (.130, .038, 1), (.126, .056, 1), (.096, .072, .6), (.050, .080, .2), (.008, .081, 0)], WHITE, wob=.003)
    P = [T @ Vector(q) for q in ((-.050, -.060, .050), (-.078, -.076, .100), (-.106, -.090, .150))]; lock(s, [tuple(p) for p in P], [(.0035, .0035)]*3, (0, 1, 0), ('D9B27C', 'A8824E'), 1.2); u = (P[2]-P[0]).normalized(); R_ = u.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    for t, r, c in ((.34, (.020, .020, .007), ('D8483C', '9A2C26')), (.48, (.022, .022, .006), ('F4D35E', 'C29A30')), (.72, (.0165, .0165, .021), ('7FA23E', '55722A'))): s.ball(tuple(P[0].lerp(P[2], t)), r, c, 'Head', 1.5, R_)
    s.ball(tuple(P[0].lerp(P[2], .915)), (.007, .007, .005), ('D8483C', '9A2C26'), 'Head', 1.1)
    torso(s, WHITE, hem=.29); brows(s, .002, .001, .0044); mood == '보통' and flat_mouth(s, .015, -.0016); rolled(s, WHITE, WHITE); legs(s, ('6E5A45', '4B3C2D'), DARK_, .049); b = s.body; L_ = [on_ for on_ in (.276, .32, .40, .48, .56, .628)]
    s.decal(b, [(-.072, .300), (.076, .300), (.082, .48), (.070, .650), (-.066, .650), (-.078, .48)], RED, .0030, .0016); [s.decal(b, P_ if d > 0 else mirror(P_), RED, .0030, .0010) for d in (-1, 1) for P_ in ([(.050, .645), (.066, .645), (.058, .715), (.046, .715)],)]; sandwich_mark(s, b, .002, .560, .034, .0046); belt(s, .462, RED2); s.stroke(b, [(-.050, .400), (.002, .394), (.054, .400)], .0020, (RED[1], None), .0046, True)
    s.loft([(.694, .066, .060, -.020), (.712, .070, .064, -.022), (.732, .060, .057, -.024), (.744, .048, .046, -.024)], ('F0C14B', 'BB8E2C'), 'Spine2', 1.6, 8); s.ball((.002, -.086, .716), (.014, .010, .012), ('F0C14B', 'BB8E2C'), 'Spine2', 1.3); return s
# ---------- 포르테 ----------
def coat(s, col, lapel, vest, trim=GOLD_, hem=.27, pants=('EFE6D2', 'C4B8A6')):
    torso(s, col, hem=hem); arms(s, col, trim, r=(.042, .040, .035, .030), end=.318, cuffr=.041); legs(s, pants, DARK_, .047); b = s.body; s.decal(b, [(-.032, .30), (.036, .30), (.042, .52), (.038, .70), (-.034, .70), (-.038, .52)], vest, .0014, .0016)
    for d in (-1, 1): P = [(.038, .70), (.042, .52), (.036, .30), (.050, .30), (.056, .52), (.052, .70)]; s.decal(b, P if d > 0 else mirror(P), trim, .0022, .0008); Q = [(.034, .722), (.066, .706), (.086, .660), (.064, .626), (.042, .596)]; s.decal(b, Q if d > 0 else mirror(Q), lapel, .0032, .0016)
    for z in (.40, .47, .54, .61): s.ball((.002, front_y(z)-.001, z), (.0075, .005, .0075), trim, by_height, 1.2)
def ruff(s, col, r=1.0, k=9):      # 부채처럼 접힌 둥근 깃
    R = []
    for z, rx, g in ((.708, .052, 0), (.716, .100*r, .8), (.726, .116*r, 1), (.738, .102*r, .8), (.746, .054, 0)): R.append([np.array((.002+rx*math.cos(a), -.024+rx*.90*math.sin(a), z+.0085*g*math.cos(k*2*a))) for a in (TAU*i/108 for i in range(108))])
    s.rings(R, col, 'Spine2', 1.6)
def mane(s, big=1.0):      # 갈기 같은 머리와 턱수염
    for t in np.linspace(-1, 1, 13):
        a = -math.pi/2+t*math.radians(112); z = .738+.105*abs(t)**1.5; rx, ry, cy = interp(max(z, .741), s.H_); p = np.array((.002+rx*.96*math.cos(a), cy+ry*.98*math.sin(a), z)); o = np.array((math.cos(a)*(.35+.65*abs(t)), math.sin(a)*.55, -.95+1.05*abs(t)**1.5)); o /= np.linalg.norm(o); l = (.050+.012*(1-abs(t)))*big
        lock(s, [tuple(p-o*.012), tuple(p+o*l*.5+np.array((0, -.004, 0))), tuple(p+o*l)], [(.019, .012), (.020, .014), (.002, .002)], tuple(np.cross(o, (0, -1, .01))), None, 1.5)
def tache(s, col, k=1.0, curl=1):
    both(lambda d, q: s.sweep([q(.002, -.143, .796), q(.024*k, -.143, .794), q(.050*k, -.128, .792), q(.072*k, -.112, .806), q(.074*k, -.112, .806+.018*curl), q(.062*k, -.118, .806+.022*curl)], [(.007, .006), (.0125, .009), (.0095, .007), (.0060, .005), (.0035, .003), (.001, .001)], col, 'Head', 1.5, side=(0, 0, 1), n=12))
def lord_A(mood='웃음'):      # 붉은 코트, 사자 갈기 같은 주황 머리와 수염, 작은 금관
    H_ = ('C9692C', '8F4420'); s = face('2', mood, H_, skin=('F2C29C', 'CC8D68'), eye='4B5B2E', lid=(.22, .3), slant=0, cheek='E88A6C'); s.H_ = FACE['2']['head']; cap_hair(s, (.104, .096, .050), (.002, -.014, .890)); mane(s); brows(s, .002, .003, .0068); mood == '웃음' and roar(s, .034, .026, .7760)
    both(lambda d, q: [lock(s, [q(.092, y, z), q(.120, y+.004, z+.004), q(.146, y+.010, z-.016)], [(.022, .014), (.022, .014), (.002, .002)], (0, .4, 1)) for y, z in ((-.036, .892), (-.030, .862), (-.034, .832))]); tache(s, H_, 1.0, .5)
    coat(s, RED, ('F0E6D0', 'C6B8A0'), ('F0CF8A', 'C59E5C')); s.loft([(.694, .084, .078, -.022), (.712, .104, .094, -.026), (.732, .092, .084, -.028), (.746, .056, .054, -.026)], ('F4EFE0', 'D3CBC0'), 'Spine2', 1.7, 8); col = s.parts[-1]; [s.decal(col, [(x-.0045, z+.009), (x+.0045, z+.009), (x+.003, z-.004), (x, z-.012), (x-.003, z-.004)], ('3A2A22', None), .0016) for x, z in ((-.074, .722), (-.040, .712), (.046, .712), (.078, .722))]
    crown(s, (.002, -.026, .925), .060, .050, 5, 6); return s
def lord_B(mood='웃음'):      # 초록 코트, 깃털 꽂은 높은 모자, 둥근 안경, 부채 깃
    H_ = ('6A3D26', '452616'); s = face('3', mood, H_, skin=('F7D2B6', 'D9A083'), eye='5A3A22', lid=(.22, .3), cheek='EF8F7C'); cap_hair(s, (.101, .094, .040), (.002, -.016, .882)); G = ('3F7D5A', '29563D')
    both(lambda d, q: [s.ball(q(x, y, z), (r, r, r), H_, 'Head', 1.6) for x, y, z, r in ((.104, -.030, .864, .024), (.112, -.026, .828, .025), (.104, -.028, .794, .023))]); tache(s, H_, .92, 1.4); brows(s, .002, .003, .0052); mood == '웃음' and roar(s, .036, .030, .7760)
    T = Matrix.Translation((.000, -.022, .906)) @ Matrix.Rotation(math.radians(8), 4, 'Y') @ Matrix.Rotation(math.radians(-8), 4, 'X'); round_hat(s, T, [(.086, -.006, 0), (.126, -.008, 1), (.142, -.004, 1), (.140, .004, 1), (.122, .004, 1), (.090, .008, 0)], G, up=.016); round_hat(s, T, [(.090, .002, 0), (.092, .010, 0), (.090, .034, 0), (.086, .036, 0)], GOLD_); round_hat(s, T, [(.085, .030, 0), (.084, .070, 0), (.090, .112, 0), (.086, .122, 0), (.050, .128, 0), (.008, .129, 0)], G)
    f = [tuple(T @ Vector(q)) for q in ((.082, -.040, .024), (.112, -.030, .078), (.128, .006, .136), (.158, .050, .160), (.190, .078, .140))]; s.sweep(f, [(.006, .005), (.020, .007), (.028, .009), (.024, .008), (.002, .002)], ('E9B93C', 'B4842C'), 'Head', 1.6, side=(.8, -.1, .5))
    coat(s, G, ('2A5A44', '1B3C2D'), ('F2DDB0', 'C9AE78')); ruff(s, (CREAM, CREAMS), 1.0); return s
def lord_C(mood='웃음'):      # 자주 코트, 금술이 늘어진 둥근 모자, 대머리와 긴 콧수염, 넓은 어깨띠
    H_ = ('E9E1D2', 'B7ACA0'); P_ = ('7B4A8C', '533061'); s = face('2', mood, H_, skin=('E3A67E', 'B97753'), eye='3E4E6A', lid=(.22, .3), slant=.05, cheek='DB7B60'); s.ball((.002, .006, .876), (.092, .082, .056), s.skin, 'Head', 1.6); tache(s, H_, 1.22, 1.5); brows(s, .002, .003, .0064); mood == '웃음' and roar(s, .040, .030, .7720)
    T = Matrix.Translation((.000, -.020, .906)) @ Matrix.Rotation(math.radians(-7), 4, 'Y') @ Matrix.Rotation(math.radians(-9), 4, 'X'); round_hat(s, T, [(.092, -.014, 0), (.104, -.008, .6), (.109, .008, 1), (.103, .024, .6), (.090, .028, 0)], ('F0E6D0', 'C6B8A0'), wob=.003, k=14); round_hat(s, T, [(.089, .020, 0), (.092, .046, 0), (.080, .078, 0), (.050, .098, 0), (.008, .104, 0)], P_)
    f = [tuple(T @ Vector(q)) for q in ((.0, .0, .104), (.050, -.010, .116), (.104, -.020, .088), (.126, -.024, .040))]; s.sweep(f, [(.0035, .0035)]*4, GOLD_, 'Head', 1.2, side=(0, 1, 0), n=8); s.ball(f[0], (.013, .013, .010), GOLD_, 'Head', 1.4); s.ball(f[3], (.011, .011, .012), GOLD_, 'Head', 1.3); s.sweep([f[3], (f[3][0]+.002, f[3][1], f[3][2]-.020), (f[3][0]+.003, f[3][1], f[3][2]-.046)], [(.008, .008), (.014, .012), (.017, .014)], GOLD_, 'Head', 1.4, side=(1, 0, 0), n=12)
    coat(s, P_, ('5B3568', '3C2246'), ('EFE0BC', 'C3AE80')); s.decal(s.body, [(-.082, .682), (-.050, .700), (.108, .470), (.098, .420)], GOLD_, .0044, .0016); s.decal(s.body, oval(.040, .570, .019, .019), ('F0E6D0', None), .0062, .0016); s.loft([(.706, .056, .052, -.020), (.720, .062, .058, -.022), (.744, .054, .052, -.024)], (CREAM, CREAMS), 'Spine2', 1.5, 6); return s
CHEF, LORD = dict(A=chef_A, B=chef_B, C=chef_C), dict(A=lord_A, B=lord_B, C=lord_C); BODY_K = dict(A='C', B='A', C='B')
def forte(k, tag, scale, at, turn=0, mood='웃음'): s = fatten(LORD[k](mood), BODY_K[k]); return place_lord(s, 'F'+k+tag, scale, at, math.radians(turn), s.wide)
def laugh(k): stand({'A': 52, 'B': 58, 'C': 46}[k]); turn_bone('Spine', -5, 'X'); turn_bone('Head', -5, 'X')
def knife(x, y, z, tag, scale, at, turn):      # 손에 든 칼. 넓은 면이 앞을 본다
    s = Lord(); s.sweep([(x-.004, y, z+.036), (x, y, z-.026)], [(.0090, .0080)]*2, ('7A4A2C', '52301B'), 'Hips', 1.4, side=(1, 0, 0), n=10); s.sweep([(x, y, z-.022), (x-.003, y, z-.030)], [(.013, .009)]*2, STEEL, 'Hips', 1.2, side=(1, 0, 0), n=10); s.sweep([(x-.003, y, z-.030), (x-.006, y, z-.090), (x+.008, y, z-.165)], [(.0165, .0028), (.0195, .0028), (.002, .001)], STEEL, 'Hips', 1.5, side=(1, 0, 0), n=10); return place_lord(s, tag+'칼', scale, at, turn)
FOOT = lambda k: (.096-RIG[MX+'LeftFoot'][0][2])*k
def shade(x, r=.42, y=0): return quad('그늘', [(x+r*math.cos(t), y+.22*math.sin(t), .004) for t in np.linspace(0, TAU, 40)[:-1]], '8D7E62')
V = lambda h, z=2.35, x=0: ((x, -16, z), (0, 16, -1.52), 2*math.degrees(math.atan(h/16)), 0)
wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1); FL = [quad('바닥', [(-9, -3, 0), (9, -3, 0), (9, 6, 0), (-9, 6, 0)], 'A89878')]; r12 = math.radians(12)
def gusto(x, k=1.75, turn=12): stand(36); return place_lord(fat('B'), 'gu', k, (x, 0, .11), math.radians(turn), 1.28)
def morae(x): return shopper('Witch', x, 0, 0, 1.5, 12, home=GA)      # 가게의 모래
if WHO_ == '요리사' and WHAT == '나란히':
    X = (-3.10, -1.95, -.85, .25, 1.35, 2.75); L = FL+shopper('Farmer', X[0], 0, 0, 1.5, 12)+morae(X[1])
    for k, x in zip('ABC', X[2:]): stand(22); h = hands()[1]; L += place_lord(CHEF[k](), k, 1.55, (x, 0, FOOT(1.55)), r12)+knife(h[0]-.022, h[1]-.020, h[2]-.060, k, 1.55, (x, 0, FOOT(1.55)), r12)
    snap('요리사_나란히', L+gusto(X[5])+[shade(x) for x in X], False, V(1.36, 2.46), (2560, 900))
if WHO_ == '영주' and WHAT == '나란히':
    X = (-3.35, -2.05, -.45, 1.20, 2.85); L = FL+morae(X[0])+gusto(X[1])
    for k, x in zip('ABC', X[2:]): laugh(k); L += forte(k, 'l', 1.75, (x, 0, FOOT(1.75)), 12)
    snap('영주_나란히', L+[shade(x, .5) for x in X], False, V(1.36, 2.52, -.28), (2760, 920))
if WHAT == '얼굴':      # 위는 보통과 웃음(요리사), 웃음과 보통(영주)
    L = []; stand(20)
    for i, k in enumerate('ABC'):
        for j, m in enumerate(('보통', '웃음')): at = (-2.0+1.55*i+.72*j+(.0 if WHO_ == '요리사' else .02), 0, FOOT(1.55)); L += place_lord(CHEF[k](m), k+m, 1.55, at, math.radians(8)) if WHO_ == '요리사' else forte(k, m, 1.45, (at[0]*1.15, 0, FOOT(1.45)), 8, m)
    snap(WHO_+'_얼굴', L, False, ((-.10 if WHO_ == '요리사' else -.12, -16, 1.62), (0, 16, -.22), 2*math.degrees(math.atan((.52 if WHO_ == '요리사' else .60)/16)), 0), (2400, 540))
if WHAT == '시장':      # 숲의 카메라로 본 시장. 요리사는 정면, 두 영주는 뒤에 선다
    exec(open(HERE_+'/market_load.py', encoding='utf8').read()); M = load('Env_Market.fbx')+load('Prop_RivalCounter.fbx', RIVAL_AT, True); F_ = food_set(); S_ = stack(F_, 4, 0, 4.9677, .9633, .7364)
    for k in WHICH:
        act('Idle', 1); c_ = k if WHO_ == '요리사' else 'A'; L = place_lord(CHEF[c_](), 'm'+k, 1.5, (0, 5.55, .1244), 0)
        if WHO_ == '영주': stand(36); L += place_lord(fat('B', '웃음'), 'gg', 1.5, (-2.35, 7.6, FOOT(1.5)), math.radians(10), 1.28); laugh(k); L += forte(k, 'm', 1.5, (2.35, 7.6, FOOT(1.5)), -10)
        snap(f'{WHO_}_시장_{k}', M+S_+L, False)
