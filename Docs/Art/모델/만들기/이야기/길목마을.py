# 길목 마을의 배치 시안을 게임의 마을 모델로 찍는다. 저장소 맨 위에서: blender -b --factory-startup -P 길목마을.py -- <그림 폴더> 자리.json 1|2|3|walk
import sys, os, json; HERE_ = os.path.dirname(os.path.abspath(__file__)); OUT, LAY, WHAT = sys.argv[sys.argv.index('--')+1:][:3]; OUT = os.path.abspath(OUT).replace('\\', '/')
exec(open(HERE_+'/kit.py', encoding='utf8').read()); rnd = random.Random(7); V_ = 'Env/Village/'; a58 = math.radians(58)
VIEW = ((0, 1.3-27*math.cos(a58), 27*math.sin(a58)), (0, math.cos(a58), -math.sin(a58)), 35, 0); wd.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
def prop(f, x, z, parts, turn=0):
    return [put(m, x, z, 0, 1, turn) for o, t in parts for m in fbxpart(V_+f'Prop_{f}.fbx', t if '/' in t else V_+f'T_Village_{t}_Color.png', lambda n: n.split('.')[0] == o, line=1.1).values()]
FILE = {'가게': ('ShopFront', [('ShopFront', 'ShopFront'), ('ShopRoof', 'ShopRoof'), ('ShopSign', 'Env/Shop/T_Shop_Signs_Color.png')]), '왼쪽 집': ('HouseL', [('HouseL', 'HouseL'), ('HouseLRoof', 'HouseLRoof')]), '오른쪽 집': ('HouseR', [('HouseR', 'HouseR'), ('HouseRRoof', 'HouseRRoof')]), '의자': ('Bench', [('Prop_Bench', 'Props')]), '등불 왼쪽': ('LampPost', [('Prop_LampPost', 'Props')]), '등불 오른쪽': ('LampPost', [('Prop_LampPost', 'Props')]),
        '야채 수레': ('VegShop', [('VegShop', 'VegShop'), ('VegShopCloth', 'VegShopCloth'), ('VegShopFood', 'VegShopFood')]), '푸줏간': ('MeatShop', [('MeatShop', 'MeatShop'), ('MeatShopFood', 'MeatShopFood')]), '우물': ('Well', [('Well', 'Well')]), '화덕과 모루': ('Forge', [('Forge', 'Forge')]), '꽃수레': ('FlowerCart', [('FlowerCart', 'FlowerCart')]), '마르타의 양탄자': ('MarketRug', [('MarketRug', 'MarketRug')]), '목공대': ('Workbench', [('Workbench', 'Workbench')]), '알림판': ('NoticeBoard', [('NoticeBoard', 'NoticeBoard')])}
if WHAT == 'walk':      # 걷는 손님 넷을 네 순간으로. 가운데(0, 0)에서 오른쪽을 보고 걷는다. 왼쪽은 HTML에서 뒤집고, 화면 끝의 기울기도 HTML이 준다
    for j, w in enumerate(('Farmer', 'Lady', 'OldMan', 'Mole')):
        for i, f in enumerate((1, 5, 9, 13)): snap(f'walk_{j}_{i}', shopper(w, 0, 0, 0, 1.5, 90, 2 if j == 1 else 1, 'Normal', 'Walk', f), True, VIEW)
else:
    o = json.load(open(LAY, encoding='utf8'))['L'][WHAT]; B = []
    f = {'잎': fbxpart('Env/Forest/Env_Forest.fbx', 'Env/Forest/T_Forest_Palette.png', lambda n: any(k in n for k in ('Leaves', 'Bush', 'Flower', 'Grass')), line=0), '껍질': fbxpart('Env/Forest/Env_Forest.fbx', 'Env/Forest/T_Forest_Bark.png', lambda n: 'Trunk' in n, line=0), '돌': fbxpart('Env/Forest/Env_Forest.fbx', 'Env/Forest/T_Forest_Stone.png', lambda n: 'Rock' in n, line=0)}; W = {k: v for g in f.values() for k, v in g.items()}
    def piece(n, x, y, z, s, turn=0, line=1.1):      # s는 (가로, 깊이, 높이)
        v, nn, uv, m, _, nm = W[n]; s = np.array(s if isinstance(s, tuple) else (s,)*3); return put((v*s, nn, uv, m, line, nm), x, y, z, 1, turn)
    def tree(x, z, s=1.0, t=0):
        q = [piece('Env_Trunk_C', x, z, 0, (1.5*s, 1.5*s, .75*s), t)]
        for i, (dx, h, dz, k) in enumerate(((-.85, 2.3, .1, 2.1), (.85, 2.45, .05, 2.1), (0, 2.2, -.7, 2.0), (0, 3.2, .2, 2.4))): q.append(piece('Env_Leaves_'+'AB'[i % 2], x+dx*s, z+dz*s, h*s, k*s, t+97*i))
        return q
    def bush(x, z, s=1.0): return [piece('Env_Bush_A', x-.4*s, z, .35*s, 1.3*s, 40), piece('Env_Bush_B', x+.45*s, z-.05, .3*s, 1.15*s, 200)]
    # 땅. 맵 밖은 검은색이라 길 끝에서 땅이 끝난다
    g = lambda h, L, c, line=0: B.append(quad('땅', [(x, y, h) for x, y in L], c, line))
    g(-.08, [(-13.9, -12), (13.9, -12), (13.9, 2.2), (-13.9, 2.2)], '7FAF45'); g(-.08, [(-13.9, 2.2), (13.9, 2.2), (16.2, 2.6), (16.2, 12.6), (-16.2, 12.6), (-16.2, 2.6)], '7FAF45')
    R = np.array(o['road'], float); xs = np.linspace(-13.9, 13.9, 90); mid = np.interp(xs, R[:, 0], R[:, 1])
    if len(R) > 2: k_ = np.ones(9)/9; mid = np.convolve(np.pad(mid, 4, 'edge'), k_, 'valid')
    def band(h, up, low, c):
        q = []
        for i in range(len(xs)-1): q.append([(xs[i], mid[i]-low[i], h), (xs[i+1], mid[i+1]-low[i+1], h), (xs[i+1], mid[i+1]+up[i+1], h), (xs[i], mid[i]+up[i], h)])
        v = [p for t in q for p in t]; B.append(plain('길', v, [tuple(range(4*i, 4*i+4)) for i in range(len(q))], c))
    wob = lambda s: o['half']+.10*np.sin(xs*1.7+s)+.06*np.sin(xs*3.9+2*s)
    u, l = wob(1), wob(4); band(-.050, u+.30, l+.30, '9CA24A'); band(-.045, u+.07, l+.07, '5E4426'); band(-.040, u, l, 'C4955C'); band(-.035, u-.22, l-.22, 'CDA168')
    for d in (-.62, .62):      # 수레바퀴 자국
        for i in range(0, 84, 7):
            j = i+rnd.choice((4, 5, 6)); B.append(ink_line('자국', [(xs[q], mid[q]+d+.05*math.sin(q), -.03) for q in (i, (i+j)//2, j)], .05, 'AD7D48'))
    # 가게, 수레, 목공대에서 길까지 이어지는 흙
    for n in ('가게', '야채 수레', '푸줏간'):
        x = o['all'][n][0]; top = 4.5; y = float(np.interp(x, xs, mid))+o['half']-.1; w = 1.0 if n == '가게' else 1.5; g(-.043, [(x-w-.07, y), (x+w+.07, y), (x+w*.8+.07, top), (x-w*.8-.07, top)], '5E4426'); g(-.038, [(x-w, y-.1), (x+w, y-.1), (x+w*.8, top), (x-w*.8, top)], 'C4955C')
    for _ in range(46): x, d = rnd.uniform(-13.4, 13.4), rnd.uniform(-1, 1); y = float(np.interp(x, xs, mid))+d*o['half']*.9; r = rnd.uniform(.04, .10); B.append(quad('돌멩이', [(x+r*math.cos(t), y+r*.75*math.sin(t), -.028) for t in np.linspace(0, TAU, 9)[:-1]], rnd.choice(('B08550', 'DDBB86', '9F8F78'))))
    near = lambda x, y, r: any(math.hypot(x-p[0], y-p[1]) < r for p in list(o['all'].values())+list(o['spots'].values())+list(o['buy'].values()))
    n = 0
    while n < 34:      # 풀포기와 꽃은 길과 자리를 비켜서
        x, y = rnd.uniform(-13.3, 13.3), rnd.uniform(-6.2, 3.6)
        if abs(y-float(np.interp(x, xs, mid))) < o['half']+.45 or near(x, y, 1.5): continue
        B.append(piece('Env_Grass' if n % 4 else 'Env_Flower', x, y, 0, 2.2, rnd.uniform(0, 360), .6)); n += 1
    for k, (x, z) in o['all'].items(): B += prop(FILE[k][0], x, z, FILE[k][1])
    # 아래쪽은 나무로 채운다. 두 줄로 엇갈리고, 알림판과 목공대 앞은 낮은 덤불만 둔다
    for i, x in enumerate(np.arange(-13.4, 14, 2.15)): B += tree(x+rnd.uniform(-.3, .3), -8.55+rnd.uniform(-.25, .25), rnd.uniform(.95, 1.15), rnd.uniform(0, 360))
    gap = [o['all'][k][0] for k in ('알림판', '목공대')]
    for x in np.arange(-12.6, 13.4, 1.9):
        if min(abs(x-q) for q in gap) > 1.9 and not near(x, -6.5, 1.5): B += bush(x+rnd.uniform(-.3, .3), -6.55+rnd.uniform(-.2, .3), rnd.uniform(.9, 1.15))
    for x, z, s in ((-14.3, 2.9, 1), (14.4, 1.6, 1), (2.6, 8.6, 1.1), (8.4, 8.8, 1.2), (-9.2, 9.2, 1.1), (-13.2, -5.6, 1), (13.3, -6.9, 1)): B += tree(x, z, s, rnd.uniform(0, 360))
    for w, k in (('Bruno', '모루 옆'), ('Lily', '꽃수레 옆'), ('Marta', '장터 자리'), ('Pip', '가게 앞'), ('Beaver', '목수')): x, z = o['spots'][k]; B += shopper(w, x, z, 0, 1.5, 0, 1, 'Normal', home=ART+'Characters/Villagers/')
    B += shopper('Witch', -4.2, 2.95, 0, 1.5); snap(f'road{WHAT}', B, False, VIEW)
