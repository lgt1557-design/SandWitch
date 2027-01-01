# 이야기의 임시 인물: 강도 셋과 대장. kit.py 다음에 exec 한다. 얼굴은 영주의 얼굴 틀(face.py)에 머리색과 옷만 바꿨다
def with_face(k, **new):      # 얼굴 틀의 색과 눈매를 잠깐 바꿔 쓴다
    old = dict(FACE[k]); FACE[k].update(new); return lambda: FACE[k].update(old)
def scarf_cap(s, col, tilt=-8):      # 머리에 두른 두건과 옆의 매듭
    T = Matrix.Translation((.000, -.024, .888)) @ Matrix.Rotation(math.radians(tilt), 4, 'Y') @ Matrix.Rotation(math.radians(-8), 4, 'X')
    s.rings([[np.array(T @ Vector((r*math.cos(a), r*.95*math.sin(a), z+.004*math.sin(3*a)*g))) for a in (TAU*i/60 for i in range(60))] for r, z, g in ((.096, -.012, 0), (.1035, -.004, 0), (.1045, .012, .5), (.096, .038, 1), (.070, .060, 1), (.036, .070, .5), (.006, .072, 0))], col, 'Head', 1.8)
    for q in (((.098, .010, .004), (.128, .016, .018), (.150, .020, .006)), ((.098, .010, .000), (.124, .020, -.022), (.136, .026, -.052))): s.sweep([tuple(T @ Vector(p)) for p in q], [(.010, .006), (.017, .007), (.003, .003)], col, 'Head', 1.5, side=(0, .3, 1))
    s.ball(tuple(T @ Vector((.100, .008, .002))), (.013, .012, .013), col, 'Head', 1.5)
def neck_wrap(s, col):
    s.loft([(.692, .078, .072, -.022), (.708, .086, .080, -.026), (.728, .076, .072, -.028), (.744, .056, .054, -.028)], col, 'Spine2', 1.7, 8)
    s.sweep([(.030, -.094, .712), (.046, -.114, .680), (.040, -.122, .640)], [(.016, .006), (.026, .007), (.004, .003)], col, 'Spine2', 1.5, side=(1, 0, 0))
LEATHER, SHIRT = ('7A5334', '573820'), ('D9C7A0', 'B39C77')
def make_thug(i, mood='보통'):
    """부하 i = 0~7. 몸은 같고 얼굴, 두건, 조끼의 색이 다르다"""
    k, hair, skin, cap, vest = (('2', ('4A3326', '2F2019'), ('E9B48E', 'C4835F'), ('8C3B3B', '612630'), ('6E5A3E', '4B3C2A')), ('3', ('2F2A2B', '1F1B1E'), ('D9A077', 'B0754F'), ('5E7A4A', '405634'), ('7A5334', '573820')), ('1', ('9A5A2E', '6E3D1E'), ('F0C7A6', 'CE9575'), ('C08A3A', '8C6026'), ('4F5B6B', '363F4C')),
        ('2', ('B9502E', '85361F'), ('F2C9A8', 'D09877'), ('4A6A86', '31495F'), ('5A4A3C', '3E3229')), ('1', ('3A2E2A', '261D1B'), ('C98F66', '9F6A47'), ('7A5A86', '543C5E'), ('6B4A30', '4A3220')), ('3', ('C9A25A', '96753A'), ('F0C7A6', 'CE9575'), ('3E7A78', '295553'), ('7A3E36', '552A26')),
        ('2', ('8A8580', '5F5B58'), ('DDA67F', 'B47A57'), ('B8692F', '834819'), ('4F6148', '364432')), ('1', ('6B4630', '4A2F20'), ('E9B48E', 'C4835F'), ('A8A08C', '78715F'), ('7E3B40', '57272C')))[i]
    back = with_face(k, hair=hair, hair2=(hair[1], None), skin=skin, eye='3A2A1E'); s = Lord(); human(s, k, mood); back(); torso(s, SHIRT, hem=.34); arms(s, SHIRT, None, r=(.040, .040, .036, .033), end=.30); legs(s, ('5A4A3C', '3E3229'), ('3A2A22', '231813')); b = s.body
    for d in (-1, 1): P = [(.030, .712), (.080, .706), (.106, .62), (.112, .50), (.110, .44), (.052, .44), (.044, .56)]; s.decal(b, P if d > 0 else mirror(P), vest, .0030, .0016)
    belt(s, .462, LEATHER, LEATHER); neck_wrap(s, cap); scarf_cap(s, cap, (-8, 7, -5)[i % 3]); return s
def make_boss(mood='보통', big=1.0):
    """대장: 챙 넓은 검은 모자와 붉은 깃, 털깃, 안대"""
    back = with_face('3', hair=('3A3034', '241D22'), hair2=('241D22', None), skin=('DDA67F', 'B47A57'), eye='5A3A1E', lid=(.26, .34)); s = Lord(); human(s, '3', mood); H = s.head
    C = ('5A2F35', '3B1E27'); torso(s, C, hem=.28); arms(s, C, LEATHER, r=(.046, .044, .038, .034), end=.318, cuffr=.043); legs(s, ('3E3A44', '29262F'), ('2E211B', '1B1310'), .050); b = s.body
    cx, cz = FACE['3']['at']; back()      # 안대: 인물의 오른쪽 눈
    s.decal(H, mirror([(cx-.027, cz+.017), (cx+.027, cz+.021), (cx+.028, cz-.006), (cx+.006, cz-.026), (cx-.020, cz-.015)]), ('231C22', None), .0062, .0012); s.stroke(H, [(.000-cx+.020, cz+.012), (.0, cz+.030), (.052, cz+.058)], .0028, ('231C22', None), .0060, True); s.stroke(H, [(.000-cx-.020, cz+.012), (-.088, cz+.016)], .0028, ('231C22', None), .0060, True)
    s.stroke(H, [(.060, .826), (.066, .812), (.062, .798)], .0018, ('A8604A', None), .0040)
    belt(s, .480, LEATHER, LEATHER); s.decal(b, [(-.085, .69), (-.060, .70), (.100, .50), (.088, .478)], LEATHER, .0040, .0016)
    F1 = ('B79A74', '8C7150'); R = []      # 털깃
    for z, rx, ry, cy in ((.752, .052, .048, -.024), (.758, .070, .064, -.024), (.742, .096, .086, -.022), (.712, .128, .104, -.020), (.682, .150, .118, -.020), (.662, .150, .116, -.021), (.655, .134, .104, -.021)):
        low = max(0, min(1, (.745-z)/.05)); R.append([np.array((.002+(rx+.007*low*abs(math.sin(8*a)))*math.cos(a), cy+(ry+.007*low*abs(math.sin(8*a)))*math.sin(a), z-.012*low*abs(math.sin(8*a)))) for a in (TAU*i/128 for i in range(128))])
    fur = s.rings(R, F1, lambda p: ({'Spine2': 1} if abs(p[0]) < .06 else {'Spine2': 1-min(.40, (abs(p[0])-.06)*5), ('Left' if p[0] > 0 else 'Right')+'Arm': min(.40, (abs(p[0])-.06)*5)}), 1.8, False)
    for x, z in ((-.10, .695), (-.06, .678), (-.025, .700), (.03, .676), (.07, .698), (.11, .690)): s.stroke(fur, [(x, z+.010), (x+.003, z), (x-.001, z-.012)], .0022, (F1[1], None), .0016)
    s.ball((.002, -.128, .712), (.018, .010, .018), (GOLD, GOLDS), 'Spine2', 1.5)
    T = Matrix.Translation((.000, -.022, .902)) @ Matrix.Rotation(math.radians(7), 4, 'Y') @ Matrix.Rotation(math.radians(-7), 4, 'X'); K = ('332C34', '201A22')
    def hat(prof, col, ink=1.8): s.rings([[np.array(T @ Vector((r*math.cos(a), r*.90*math.sin(a), z+up*abs(math.cos(a))**2.5))) for a in (TAU*i/72 for i in range(72))] for r, z, up in prof], col, 'Head', ink)
    hat([(.080, -.004, 0), (.150, -.002, .026), (.172, .004, .046), (.170, .011, .046), (.148, .008, .026), (.090, .012, 0)], K); hat([(.088, .004, 0), (.091, .012, 0), (.089, .032, 0), (.085, .034, 0)], ('B33A3E', '7E2530')); hat([(.084, .028, 0), (.086, .050, 0), (.078, .078, 0), (.050, .090, 0), (.008, .088, 0)], K)
    f = [T @ Vector(q) for q in ((-.080, -.040, .026), (-.108, -.016, .070), (-.128, .024, .104), (-.158, .062, .112), (-.190, .088, .090))]; s.sweep(f, [(.006, .005), (.018, .007), (.027, .009), (.024, .008), (.002, .002)], ('B33A3E', '7E2530'), 'Head', 1.6, side=(.5, -.1, .85)); return s
def make_chief(mood='보통'):
    """대장을 다르게 보이게 하는 둘째 방법: 부하와 같은 차림에 몸집만 크게, 뿔 투구와 붉은 망토. 놓을 때 넓이 1.3, 키 1.2배"""
    s = make_thug(1, mood); IR, HN = ('8F969C', '5F666E'), ('E9DFC6', 'B8A888'); R_ = ('B33A3E', '7E2530')
    T = Matrix.Translation((.000, -.024, .890)) @ Matrix.Rotation(math.radians(-8), 4, 'X'); ring = lambda prof, col, ink=1.8: s.rings([[np.array(T @ Vector((r*math.cos(a), r*.95*math.sin(a), z))) for a in (TAU*i/60 for i in range(60))] for r, z in prof], col, 'Head', ink)
    s.parts = [p for p in s.parts if p['col'] != ('5E7A4A', '405634')]      # 두건과 목수건은 뺀다
    ring([(.100, -.016), (.108, -.008), (.109, .012), (.100, .044), (.074, .074), (.038, .090), (.006, .093)], IR); ring([(.108, -.020), (.114, -.016), (.114, .004), (.108, .008)], ('B98A3A', '8A6428'))
    for d in (-1, 1): s.sweep([tuple(T @ Vector((d*x, y, z))) for x, y, z in ((.098, .0, .020), (.140, -.004, .030), (.172, -.010, .062), (.176, -.016, .108))], [(.024, .024), (.021, .021), (.014, .014), (.002, .002)], HN, 'Head', 1.7, side=(0, 1, 0), n=18)
    w = lambda p: ({'Spine2': 1} if p[2] > .62 else {'Spine2': .5, 'Spine': .5}); rag = lambda a, k: 1+.05*k*math.sin(7*a)
    s.rings([[np.array((.002+rx*rag(a, g)*math.cos(a), cy+ry*rag(a, g)*math.sin(a), z)) for a in (math.radians(-28)+math.radians(236)*i/50 for i in range(51))] for z, rx, ry, cy, g in ((.742, .060, .055, -.022, 0), (.715, .110, .085, -.018, 0), (.66, .146, .120, -.010, .4), (.52, .165, .150, .000, .8), (.36, .178, .170, .010, 1), (.355, .172, .164, .010, 1), (.52, .158, .143, .000, .8), (.66, .139, .113, -.010, .4), (.715, .103, .078, -.018, 0))], R_, w, 1.7, False)
    s.ball((.050, -.104, .700), (.016, .010, .016), (GOLD, GOLDS), 'Spine2', 1.4); s.ball((-.046, -.104, .700), (.016, .010, .016), (GOLD, GOLDS), 'Spine2', 1.4); return s
