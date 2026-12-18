# 재료 9개(칠면조·베이컨·페퍼로니·살라미·참치·에그마요·체다·바비큐·스위트칠리)의 한 몫 모양. baguette.py 다음에 exec 한다.
# 한 몫 = 레시피의 "×1". Unity는 한 몫 모형을 개수만큼 옆으로 늘어놓는다 (SandwichModel: 간격 spacing).
# 좌표는 위 빵(TopHalf) 자른 면 기준: z=0이 자른 면, +y가 덮였을 때 앞쪽. 소스는 아래 빵 야채 층 기준.
# 맛있어 보이게(시안 5·6번)와 같은 기준: 두껍게, 가장자리 둥글게, 빵 밖으로 조금 나오게, 채도·윤기.

# --- 재질 (통 안 모양 counter.py와 같은 색, 채도를 조금 올림)
TURK, TURKE = food('TurkeyMeat2', (.92, .66, .44), (.84, .55, .34), .34), food('TurkeyEdge2', (.66, .36, .16), None, .36)
BACM, BACF = food('BaconMeat2', (.62, .10, .055), (.50, .07, .04), .30), food('BaconFat2', (.96, .66, .48), (.90, .58, .40), .26)
PEPM = tex('PepperoniMeat2', (.66, .075, .03), (.86, .30, .14), (.66, .075, .03), .30, .10, .001, .1, 0, 95); PEPR = food('PepperoniEdge2', (.40, .03, .015), None, .3); PEPC = food('Peppercorn2', (.12, .04, .02), None, .5)
SALM = tex('SalamiMeat2', (.70, .12, .085), (.96, .80, .74), (.70, .12, .085), .34, .05, .001, .1, 0, 75); SALR = food('SalamiEdge2', (.46, .08, .05), None, .35)
TUNA, TUNA2 = food('TunaMix', (.86, .62, .40), (.70, .46, .28), .38, 60), food('TunaFlake2', (.74, .48, .30), None, .42)
EGGM, EGGW, EGGY = food('EggMayoMix2', (1, .80, .30), (.96, .72, .22), .24, 60), food('EggWhite2', (.98, .95, .86), None, .25), food('EggYolk2', (1, .62, .08), None, .3)
CHED = food('CheddarMat2', (.98, .44, .05), (.92, .38, .04), .28)
BBQM = food('BBQMat2', (.34, .075, .03), (.24, .05, .02), .10)
CHIM, CHIS = food('ChilliMat2', (.95, .17, .04), (.84, .11, .03), .08), food('ChilliSeed2', (1, .78, .34), None, .2)
# 구운 모양 재질 (화덕을 지나면). 탄 색이 아니라 노릇한 반점
CHEDM = roast(food('CheddarMelted2', (1, .42, .03), (.98, .36, .02), .10), 'CheddarMeltedSpots2', (.72, .22, .02), .60, .74, 34, .60, .10)
FILL_TOAST = {TURK: roast(TURK, 'TurkeyGrilled2', (.74, .40, .17), .50, .70, 14, .55, .28), TURKE: roast(TURKE, 'TurkeyGrilledEdge2', (.46, .20, .07), .35, .60, 30, .8, .3),
              BACM: roast(BACM, 'BaconCrisp2', (.40, .06, .03), .45, .70, 18, .60, .24), BACF: roast(BACF, 'BaconFatCrisp2', (.88, .50, .22), .40, .66, 18, .75, .22),
              PEPM: roast(PEPM, 'PepperoniCrisp2', (.44, .04, .02), .50, .72, 20, .55, .22), SALM: roast(SALM, 'SalamiCrisp2', (.52, .08, .04), .50, .72, 20, .45, .26),
              TUNA: roast(TUNA, 'TunaToasted2', (.68, .40, .21), .50, .70, 16, .45, .40), EGGM: roast(EGGM, 'EggMayoToasted2', (.90, .58, .22), .50, .70, 16, .45, .26),
              CHED: CHEDM}
def T(m, cooked): return FILL_TOAST.get(m, m) if cooked else m

def leaf_pair(s, i, m, rim, rx=.100, ry=.186, wob=.03, wv=.0034):   # 반으로 접은 한 장 (햄과 같은 모양)
    for k in (0, 1):
        out = [(rx*math.cos(a)*(1+wob*math.sin(5*a+i)+.6*wob*math.sin(9*a+2*i)), -.080+(ry-.016*k)*max(0, math.sin(a))**.9+.004*math.cos(a*2)) for a in (math.pi*j/22 for j in range(23))]
        out = inside(out, .030, s.location.x)
        o = patch(s.name.split('.')[0]+'Leaf', out, lambda x, y, k=k: edge_drop(y, .0015+.0120*k+wv*math.sin(x*62+i*2+k)*min(1, (y+.085)/.06), .014), .0095, m, s, rim); bevel(o, .003)

def turkey(e, i, x, cooked=False):   # 칠면조: 햄과 같은 접힌 장, 연한 갈색, 가장자리가 더 울퉁불퉁
    s = layer(e, f'Turkey_{i+1}'); s.location = (x, 0, .006*(i % 2)); s.rotation_euler = (0, 0, (.08, -.06, .10, -.09)[i % 4])
    leaf_pair(s, i, T(TURK, cooked), T(TURKE, cooked), .098, .182, .05, .0040); return s

def bacon(e, i, x, cooked=False):   # 베이컨: 물결치는 긴 줄 두 개를 빵을 가로질러 놓는다. 줄마다 살코기·비계 띠 5개
    s = layer(e, f'Bacon_{i+1}'); s.location = (x, 0, 0); s.rotation_euler = (0, 0, (.10, -.08, .06, -.12)[i % 4])
    for b, dx in enumerate((-.030, .030)):
        wd = (.013, .008, .013, .007, .014); x0 = dx-sum(wd)/2; K = 30
        for j, w in enumerate(wd):
            vs = []; fs = []
            for k in range(K+1):
                y = -.088+.212*k/K; ph = k*.9+b*1.7+i; z = edge_drop(y, .0045+.0042*math.sin(ph)+(.0015 if cooked else 0)*math.sin(ph*2.3), .016); bx = .003*math.sin(k*.55+b+i)
                th = .0055 if j % 2 == 0 else .0045
                vs += [(x0+bx, y, z), (x0+w+bx, y, z), (x0+w+bx, y, z+th), (x0+bx, y, z+th)]
            for k in range(K):
                for q in range(4): fs.append((k*4+q, k*4+4+q, k*4+4+(q+1) % 4, k*4+(q+1) % 4))
            fs += [(0, 1, 2, 3), (K*4+3, K*4+2, K*4+1, K*4)]
            meshobj('BaconBand', vs, fs, T(BACF if j % 2 else BACM, cooked), s); x0 += w
    return s

def rounds_on(s, n, spots, r, h, m, rim, dots=None):   # 둥근 조각 여러 장 (위로 갈수록 조금씩 높게)
    out = []
    for k, (x, y) in enumerate(spots):
        o = slice_(n, r, h, (x, y, edge_drop(y, .001+.0022*k, .010)), m, s, .06*math.sin(k*2.1+x*40), rim); bevel(o, .0018); out.append(o)
        if dots: dots(o)
    return out

def pepperoni(e, i, x, cooked=False):   # 페퍼로니: 작은 원 4장 + 후추 점
    s = layer(e, f'Pepperoni_{i+1}'); s.location = (x, 0, 0)
    pc = lambda o: [blob('Peppercorn', (.0030, .0024, .0012), (math.cos(t)*r, math.sin(t)*r, .0062), PEPC, o, 1) for t, r in ((.4, .016), (2.1, .011), (3.6, .019), (5.2, .014))]
    rounds_on(s, 'Pepperoni', [(-.032, .052), (.030, .046), (-.026, -.020), (.034, -.030)][::(1 if i % 2 == 0 else -1)], .031, .0062, T(PEPM, cooked), T(PEPR, cooked), pc); return s

def salami(e, i, x, cooked=False):   # 살라미: 큰 원 2장, 흰 지방 점 (재질 무늬)
    s = layer(e, f'Salami_{i+1}'); s.location = (x, 0, 0)
    rounds_on(s, 'Salami', [(-.022, .040), (.026, -.026)][::(1 if i % 2 == 0 else -1)], .050, .0062, T(SALM, cooked), T(SALR, cooked)); return s

def lumpy_patch(s, n, m, rx, ry, cy, h, seed, bits):   # 넓게 펴 바른 속 (참치·에그마요): 가운데가 도톰하고 가장자리는 얇다
    M = 28; out = [(rx*math.cos(a)*(1+.07*math.sin(5*a+seed)+.04*math.sin(9*a+2*seed)), cy+ry*math.sin(a)*(1+.06*math.sin(4*a+seed))) for a in (2*math.pi*k/M for k in range(M))]
    out = inside(out, .022, s.location.x)
    def zf(x, y):
        d = min(1, math.hypot(x/rx, (y-cy)/ry)); return edge_drop(y, h*(1-d*d)**.5+.0045*math.sin(x*70+seed)*math.sin(y*60+seed)*(1-d*.6), .012)
    o = patch(n, out, zf, .003, m, s, None, 6, (0, cy)); bevel(o, .002)
    random.seed(seed)
    for k in range(bits[0]):
        a = random.uniform(0, 6.28); r = math.sqrt(random.uniform(0, .75)); bx, by = rx*r*math.cos(a), cy+ry*r*math.sin(a); bits[1](k, bx, by, zf(bx, by)+.002)
    return o

def scoop_mound(s, n, m, r, h, seed, bits):   # 아직 떨어지기 전의 둥근 덩어리 (스쿱)
    pr = [(.002, 0), (r*.92, 0), (r, h*.28), (r*.88, h*.62), (r*.55, h*.90), (.004, h)]; o = lathe(n, pr, (0, 0, 0), m, s, 18, wave=.06, wn=5)
    random.seed(seed)
    for k in range(bits[0]):
        a = random.uniform(0, 6.28); q = random.uniform(.1, .85); rr = r*math.sin(q*math.pi/2)*.95; z = h*math.cos(q*math.pi/2)*.95; bits[1](k, rr*math.cos(a), rr*math.sin(a), z)
    return o

def tuna_bits(s, cooked):
    return lambda k, x, y, z: blob('TunaFlake', (.015, .009, .006), (x, y, z), T(TUNA, cooked) if k % 2 else TUNA2, s, 1)
def egg_bits(s, cooked):
    return lambda k, x, y, z: box('EggBit', (.014, .013, .011), (x, y, z), EGGY if k % 3 == 0 else EGGW, .0025, [random.uniform(0, 3) for _ in range(3)]).__setattr__('parent', s)

def tuna(e, i, x, cooked=False, scoop=False):   # 참치: 떨어지기 전엔 둥근 덩어리, 쌓이면 넓게 펴 바름
    s = layer(e, f'Tuna{"Scoop" if scoop else ""}_{i+1}'); s.location = (x, 0, 0)
    if scoop: scoop_mound(s, 'TunaScoop', TUNA, .045, .040, 3+i, (20, tuna_bits(s, False)))
    else: lumpy_patch(s, 'TunaSpread', T(TUNA, cooked), .118, .090, .012, .022, 3+i, (26, tuna_bits(s, cooked)))
    return s

def eggmayo(e, i, x, cooked=False, scoop=False):
    s = layer(e, f'EggMayo{"Scoop" if scoop else ""}_{i+1}'); s.location = (x, 0, 0)
    if scoop: scoop_mound(s, 'EggMayoScoop', EGGM, .042, .036, 7+i, (12, egg_bits(s, False)))
    else: lumpy_patch(s, 'EggMayoSpread', T(EGGM, cooked), .108, .086, .012, .020, 7+i, (24, egg_bits(s, cooked)))
    return s

def cheddar(e, i, x, cooked=False):   # 체다: 작은 네모 7장이 겹쳐 모임. 구우면 모서리가 둥글어지고 가장자리로 늘어진다
    s = layer(e, f'Cheddar_{i+1}'); s.location = (x, 0, 0); random.seed(20+i)
    spots = [(-.062, .056), (-.006, .070), (.056, .050), (-.058, .000), (.004, .016), (.060, -.004), (-.034, -.048), (.030, -.050)]
    for k, (cx, cy) in enumerate(spots):
        a = random.uniform(-.5, .5); w = .064*(1.08 if cooked else 1)
        P = [(cx+math.cos(a+t)*w*.707, cy+math.sin(a+t)*w*.707) for t in (math.pi/4, 3*math.pi/4, 5*math.pi/4, 7*math.pi/4)]
        out = rounded(P, .014 if cooked else .006, 4, 3)
        if cooked: out = [(px+.003*math.sin(py*80+k), py+.003*math.sin(px*80+k)) for px, py in out]
        out = inside(out, .030, x)
        o = patch('CheddarSq', out, lambda px, py, k=k: edge_drop(py, .0012*k+.0015*math.sin(px*50+k), .026 if cooked else .010), .0042, CHEDM if cooked else CHED, s, None, 4); bevel(o, .0018)
    return s

def sauce(e, n, m, r, phase, freq, amp, seeds=None):   # 소스 줄: 빵 길이를 따라 지그재그
    pts = [(-.235+.47*k/64, amp*math.sin(k*math.pi/freq+phase)*(1-.35*abs(k/32-1)**4), .004) for k in range(65)]; o = tube(n+'_1', pts, r, m, e)
    if seeds:
        for k in range(3, 63, 5): x, y, z = pts[k]; blob(n+'Seed', (.0034, .0022, .0016), (x+.002, y, z+r*.85), seeds, e, 1).rotation_euler = (0, 0, k)
    return o
def bbq(e): return sauce(e, 'BBQ', BBQM, .0066, .9, 3.4, .050)
def chilli(e): return sauce(e, 'SweetChilli', CHIM, .0062, 2.0, 5.0, .046, CHIS)

def ham(e, i, x, cooked=False):   # 햄 한 장 (baguette.py top_half와 같은 모양)
    s = layer(e, f'Ham_{i+1}'); s.location = (x, 0, .006*(i % 2)); s.rotation_euler = (0, 0, (-.10, .07, -.05, .11)[i % 4])
    sh = .97 if cooked else 1; leaf_pair(s, i, HAM_T if cooked else HAMM, HAME_T if cooked else HAME, .100*sh, .186*sh); return s

def american(e, i, x, cooked=False):   # 아메리칸 한 장 = 세모 두 개 (baguette.py top_half와 같은 모양)
    s = layer(e, f'American_{i+1}')
    for k in (0, 1):
        j = i*2+k; x0 = x-.060+.120*k; up = 1 if k == 0 else -1; w, hh = .118, .082; y0 = .010
        P = [(x0-w, y0-hh*up*.80), (x0+w, y0-hh*up*.80), (x0+.012*up, y0+hh*up*1.12)]
        if up < 0: P = P[::-1]
        if cooked:
            cx, cy = sum(q[0] for q in P)/3, sum(q[1] for q in P)/3; P = [(cx+(px-cx)*1.10, cy+(py-cy)*1.18) for px, py in P]; out = rounded(P, .045, 6, 4); out = [(px+.005*math.sin(py*70+j), py+.008*math.sin(px*75+j*2)) for px, py in out]
            o = patch('AmericanTri', inside(out, .030), lambda px, py, k=k: edge_drop(py, .0020+.0022*k+.0022*math.sin(px*62+1)+.0010*math.sin(py*50), .030), .0080, MELT, s, None, 8)
        else: o = patch('AmericanTri', inside(rounded(P, .010, 3, 5), .026), lambda px, py, k=k, j=j: edge_drop(py, .0020+.0055*k+.0016*math.sin(px*30+j), .016), .0085, AMER, s, None, 6)
        bevel(o, .0025)
    return s

# 위 빵에 놓이는 것: 이름 → (만드는 함수, 높이, Unity 간격). 높이는 자른 면에서 잰 값
MEATS = {'Ham': (ham, .002, .132), 'Turkey': (turkey, .002, .132), 'Bacon': (bacon, .002, .110), 'Tuna': (tuna, .002, .240), 'EggMayo': (eggmayo, .002, .160),
         'Pepperoni': (pepperoni, .024, .120), 'Salami': (salami, .029, .120), 'American': (american, .036, .240), 'Cheddar': (cheddar, .019, .150)}
def place(count, spacing, span=.44):   # SandwichModel과 같은 배치: 가운데를 기준으로 고르게
    sp = min(spacing, span/(count-1)) if count > 1 else 0; return [((count-1)*.5-k)*sp for k in range(count)]
