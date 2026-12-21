# 조리대 통 속 재료 모형을 재료마다 따로 만든다 (2026-12-21, 플레이테스트 3.3)
# counter.py의 재료 함수(햄·칠면조 ...)를 그대로 쓰고, 플레이테스트 새 재료 12개를 같은 방식으로 더한다.
# 실행: blender -b --factory-startup -P binfoods.py -- 결과폴더 저장.blend 모드
#   preview : 새 재료 후보(A/B)를 기존 재료와 나란히 통에 담아 렌더 (meat_preview.png, veg_preview.png)
#   export  : 고른 후보로 재료 30개를 Bin_food_<재료> 아래에 만들어 저장 → lowpoly.py로 Prop_BinFoods.fbx
#             골라 둔 후보는 환경 변수 PICK (예: "Chicken=A,RoastBeef=B"). 없으면 A
import os
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'counter.py'), encoding='utf-8').read()
exec(src)   # 모드가 meat·veg·line이 아니면 조리대는 만들지 않고 도우미·재료 함수·조명 도우미만 준비된다

# --- 새 재료 12개. 통 좌표: x 가로, y 비탈 위쪽, z 통 밖(플레이어 쪽). F = 통 바닥
def slab(n, poly, t, m, p):   # 납작한 다각형 판 (xy 모양, z 두께)
    M = len(poly); vs = [(a, b, 0) for a, b in poly]+[(a, b, t) for a, b in poly]
    return meshobj(n, vs, [tuple(range(M))[::-1], tuple(range(M, 2*M))]+[(j, (j+1) % M, (j+1) % M+M, j+M) for j in range(M)], m, p, True, min(.003, t*.4))
def chicken_a(p):   # 구운 닭가슴살 줄 + 그릴 자국
    m = food('ChickenMeat', (.92, .64, .32), (.80, .50, .22), .5); g = food('ChickenGrill', (.30, .13, .05))
    for i in range(5):
        o = box('Chicken', (.026, .150, .016), (-.056+i*.028, random.uniform(-.006, .006), F+.016+.007*(i % 2)), m, .006, (.12, 0, random.uniform(-.10, .10))); o.parent = p
        for k in range(3): b = box('ChickenGrill', (.027, .007, .003), (0, -.045+k*.045, .0068), g, 0); b.parent = o
def chicken_b(p):   # 깍둑 썬 닭고기 더미
    a = food('ChickenMeat', (.93, .72, .46), (.85, .60, .36), .5); mound('Chicken', a, p)
    scatter('ChickenBit', [a, food('ChickenBrown', (.80, .52, .26))], 24, .015, p, True)
def roastbeef_a(p):   # 접힌 얇은 장, 가장자리 갈색 겉면
    stack('RoastBeef', .070, .010, 5, food('BeefPink', (.52, .14, .12), (.40, .09, .08)), p, food('BeefCrust', (.36, .17, .09)), y0=.032, dy=.016)
def roastbeef_b(p):   # 돌돌 만 장
    a = food('BeefPink', (.52, .14, .12), (.40, .09, .08)); c = food('BeefCrust', (.36, .17, .09))
    for i in range(6):
        x = (-.05, 0, .05)[i % 3]; y = (.036, -.036)[i//3]
        o = lathe('RoastBeef', [(.004, -.034), (.022, -.034), (.022, .034), (.004, .034)], (x, y, F+.030+.004*(i//3)), a, p, 14, rot=(math.pi/2, 0, random.uniform(-.15, .15)))
        lathe('RoastBeefRim', [(.0225, -.03), (.024, -.02), (.024, .02), (.0225, .03)], (0, 0, 0), c, o, 14)
def meatball_a(p):   # 동그란 미트볼 무더기
    a = food('MeatballMeat', (.42, .20, .10), (.30, .13, .06), .5); s = food('MeatballSear', (.30, .14, .06))
    pts = [(-.05, .05, 0), (0, .052, 0), (.05, .05, 0), (-.05, 0, 0), (0, 0, 0), (.05, 0, 0), (-.05, -.05, 0), (0, -.05, 0), (.05, -.05, 0), (-.025, .025, 1), (.025, .025, 1), (-.025, -.025, 1), (.025, -.025, 1)]
    for i, (x, y, l) in enumerate(pts): blob('Meatball', (.026, .026, .023), (x, y, F+.026+.032*l), a if i % 3 else s, p, 2)
def meatball_b(p):   # 마리나라에 잠긴 미트볼
    swirl('MeatballSauce', food('MarinaraMat', (.48, .05, .03), (.38, .03, .02), .25), p)
    a = food('MeatballMeat', (.42, .20, .10), (.30, .13, .06), .5)
    for i, (x, y) in enumerate([(-.04, .04), (.04, .04), (-.04, -.04), (.04, -.04), (0, 0)]): blob('Meatball', (.027, .027, .024), (x, y, F+.040+.012*(i == 4)), a, p, 2)
def mozzarella_a(p):   # 둥근 흰 장
    for sx in (-1, 1): stack('Mozzarella', .043, .012, 4, food('MozzMat', (.98, .96, .90), (.92, .90, .82), .3), p, None, sx*.044, .046, .026)
def mozzarella_b(p):   # 작은 생모차렐라 공
    a = food('MozzMat', (.98, .96, .90), (.92, .90, .82), .3)
    for i in range(14):
        an = i*2.4; r = .075*math.sqrt((i+.5)/14); blob('Mozzarella', (.019, .019, .016), (math.cos(an)*r, math.sin(an)*r, F+.030+.016*(1-r/.075)), a, p, 2)
def holes(o, c, k, h):
    for _ in range(k): b = blob('SwissHole', (.010, .009, .002), (random.uniform(-.06, .06), random.uniform(-.055, .055), h/2+.0005), c, o, 1); b.rotation_euler = (0, 0, 0)
def swiss_a(p):   # 연노랑 네모 장 + 구멍
    m = food('SwissMat', (.98, .88, .55), (.94, .82, .46), .4); hc = food('SwissHole', (.80, .64, .28))
    for i in range(4):
        o = box('Swiss', (.150, .140, .010), (random.uniform(-.005, .005), .018-.014*i, F+.012+i*.011), m, .005, (.10, 0, random.uniform(-.07, .07))); o.parent = p
        if i == 3: holes(o, hc, 7, .010)
def swiss_b(p):   # 세모로 자른 장
    m = food('SwissMat', (.98, .88, .55), (.94, .82, .46), .4); hc = food('SwissHole', (.80, .64, .28))
    for i in range(6):
        o = slab('Swiss', [(-.06, -.065), (.06, -.065), (0, .07)], .010, m, p); o.location = ((-.03, .03)[i % 2], .0, F+.012+.011*(i//2)); o.rotation_euler = (.1, 0, (0, math.pi)[i % 2])
        if i >= 4: holes(o, hc, 3, .020)   # 판은 바닥이 원점이라 윗면 = 두께
def provolone_a(p):   # 크고 얇은 둥근 장, 연한 크림색 + 껍질 띠
    stack('Provolone', .078, .009, 5, food('ProvMat', (.98, .84, .48), (.92, .76, .38), .4), p, food('ProvRind', (.76, .52, .18)), y0=.026, dy=.014)
def provolone_b(p):   # 반달로 접은 장
    m = food('ProvMat', (.98, .84, .48), (.92, .76, .38), .4)
    for i in range(5):
        o = lathe('Provolone', [(0, 0), (.075, 0), (.075, .009), (0, .009)], (0, .03-.016*i, F+.014+.01*i), m, p, 20, rot=(.16, 0, 0)); o.scale = (1, .55, 1)
def olive_a(p):   # 검은 올리브 고리
    a = food('OliveBlack', (.10, .08, .09), (.06, .05, .06), .25)
    for i in range(20):
        an = i*2.4; r = .070*math.sqrt((i+.5)/20); lathe('Olive', [(.008, 0), (.019, 0), (.020, .007), (.019, .013), (.008, .013)], (math.cos(an)*r, math.sin(an)*r, F+.022+.02*(1-r/.074)), a, p, 14, rot=(random.uniform(-.3, .3), random.uniform(-.3, .3), 0))
def olive_b(p):   # 통 녹색 올리브
    a = food('OliveGreen', (.44, .50, .14), (.34, .40, .09), .2); pim = food('Pimento', (.85, .12, .05))
    for i in range(12):
        an = i*2.4; r = .07*math.sqrt((i+.5)/12); o = blob('Olive', (.020, .015, .014), (math.cos(an)*r, math.sin(an)*r, F+.026+.02*(1-r/.07)), a, p, 2)
        q = blob('Pimento', (.35, .45, .5), (1.0, 0, 0), pim, o, 1)
def jalapeno_a(p): green('Jalapeno', (.20, .42, .07), (.13, .32, .04), (.05, .18, .02), p, .030)
def jalapeno_b(p):   # 길쭉한 할라피뇨 조각
    ms = [food('JalapenoSkin', (.16, .40, .06), (.10, .30, .04), .3)]
    for i in range(24):
        x = (-.05, 0, .05)[i % 3]+random.uniform(-.012, .012); y = -.06+.12*((i*5) % 24)/23; a0 = random.uniform(-.5, .5)
        tube('Jalapeno', [(x-math.sin(a0)*.03, y-math.cos(a0)*.03, F+.02+.003*i), (x, y, F+.026+.003*i), (x+math.sin(a0)*.03, y+math.cos(a0)*.03, F+.02+.003*i)], .011, ms[0], p)
def mushroom_slice(n, loc, m, gill, p, rot):
    # 버섯 세로 단면: 갓(반원) + 줄기
    vs = []; K = 10
    for k in range(K+1): a = math.pi*k/K; vs.append((math.cos(a)*.030, .010+math.sin(a)*.022))
    vs += [(-.009, .010), (-.009, -.022), (.009, -.022), (.009, .010)]
    o = slab(n, vs, .006, m, p); o.location = loc; o.rotation_euler = rot; return o
def mushroom_a(p):   # 얇게 썬 단면
    m = food('MushroomIn', (.86, .76, .62), (.78, .66, .52), .5); g = food('MushroomGill', (.50, .38, .28))
    for i in range(10): mushroom_slice('Mushroom', ((-.05, 0, .05)[i % 3]+random.uniform(-.01, .01), (.045, 0, -.045)[(i//3) % 3], F+.018+.006*(i//3)), m, g, p, (0, 0, random.uniform(-.4, .4)))
def mushroom_b(p):   # 통 양송이 갓
    c = food('MushroomCap', (.70, .55, .40), (.58, .44, .30), .5)
    for i in range(9): lathe('Mushroom', [(0, .022), (.020, .018), (.028, .008), (.026, 0), (.010, 0)], ((-.05, 0, .05)[i % 3], (.05, 0, -.05)[i//3], F+.014+.004*i), c, p, 16, rot=(random.uniform(-.3, .3), random.uniform(-.3, .3), 0))
def arugula_leaf(o_n, m, p, loc, rot, s=1):
    vs = []; fs = []; K = 12
    for k in range(K+1):
        t = k/K; w = .010*s*math.sin(math.pi*t)*(1+.45*math.sin(5*math.pi*t))   # 톱니 같은 잎 가장자리
        vs += [(-w, t*.075*s-.035*s, .004*math.sin(math.pi*t)), (w, t*.075*s-.035*s, .004*math.sin(math.pi*t))]
    for k in range(K): fs.append((k*2, k*2+1, k*2+3, k*2+2))
    o = meshobj(o_n, vs, fs, m, p); o.modifiers.new('So', 'SOLIDIFY').thickness = .002; o.location = loc; o.rotation_euler = rot; return o
def arugula_a(p):   # 잎 무더기
    ms = [food('Arugula1', (.20, .44, .08), (.12, .32, .04), .5), food('Arugula2', (.28, .52, .10), (.18, .40, .06), .5)]
    for i in range(26):
        an = i*2.4; r = .062*math.sqrt((i+.5)/26); arugula_leaf('Arugula', ms[i % 2], p, (math.cos(an)*r, math.sin(an)*r, F+.020+.035*(1-r/.062)+.001*i), (random.uniform(-.3, .3), random.uniform(-.3, .3), random.uniform(0, 6.28)))
def arugula_b(p):   # 크게 펼친 잎
    ms = [food('Arugula1', (.20, .44, .08), (.12, .32, .04), .5), food('Arugula2', (.28, .52, .10), (.18, .40, .06), .5)]
    for i in range(12): arugula_leaf('Arugula', ms[i % 2], p, ((-.04, 0, .04)[i % 3], (.03, -.03)[(i//3) % 2], F+.018+.004*i), (random.uniform(-.2, .2), random.uniform(-.2, .2), random.uniform(0, 6.28)), 1.5)
def mustard_a(p): swirl('Mustard', food('MustardMat', (.95, .70, .08), (.85, .58, .04), .25), p)
def mustard_b(p):   # 알갱이 머스터드
    swirl('Mustard', food('MustardMat', (.86, .62, .14), (.74, .50, .08), .3), p); s = food('MustardSeed', (.55, .34, .08))
    for i in range(22): an = i*2.4; r = .075*math.sqrt((i+.5)/22); blob('MustardSeed', (.003, .003, .0025), (math.cos(an)*r, math.sin(an)*r, F+.064-.5*r), s, p, 1)
def marinara_a(p): swirl('Marinara', food('MarinaraMat', (.48, .05, .03), (.38, .03, .02), .25), p)
def marinara_b(p):   # 허브와 토마토 건더기
    swirl('Marinara', food('MarinaraMat', (.48, .05, .03), (.38, .03, .02), .25), p); h = food('Herb', (.12, .30, .05)); t = food('TomatoBit', (.80, .12, .05))
    for i in range(18): an = i*2.4; r = .075*math.sqrt((i+.5)/18); blob('MarinaraBit', (.004, .0035, .0015) if i % 2 else (.006, .005, .004), (math.cos(an)*r, math.sin(an)*r, F+.064-.5*r), h if i % 2 else t, p, 1)

NEW = {'meat': ['Chicken', 'RoastBeef', 'Meatball', 'Mozzarella', 'Swiss', 'Provolone'],
       'veg': ['Olive', 'Jalapeno', 'Mushroom', 'Arugula', 'Mustard', 'Marinara']}
def new_fn(name, v): return globals()[name.lower()+'_'+v.lower()]
# 기존 재료: Unity 재료 에셋 이름 → counter.py 함수
OLD = {'meat': dict(Ham=ham, Turkey=turkey, Bacon=bacon, American=american, Cheddar=cheddar, Tuna=tuna, EggMayo=eggmayo, Pepperoni=pepperoni, Salami=salami),
       'veg': dict(Lettuce=lettuce, Tomato=tomato, Cucumber=cucumber, Pickle=pickle, Onion=onion, GreenPepper=pepper, Mayo=mayo, BBQ=bbq, SweetChilli=chilli)}

W_, H_ = (PX-.010)/2, (PV-.030)/2
def tray(e):
    w, h, d, t = W_, H_, DEPTH+.022, .013; i1, i2 = w-t, h-t; fl = -DEPTH
    q = lambda X_, Y_, z: [(-X_, -Y_, z), (X_, -Y_, z), (X_, Y_, z), (-X_, Y_, z)]
    vs = q(w, h, -d)+q(w, h, 0)+q(i1, i2, 0)+q(i1*.95, i2*.95, fl); fs = [(3, 2, 1, 0), (12, 13, 14, 15)]
    for c in (0, 4, 8): fs += [(c+j, c+(j+1) % 4, c+4+(j+1) % 4, c+4+j) for j in range(4)]
    meshobj('Tray', vs, fs, WT, e, True, .005, (2*w, 2*h, 2*d), (.12, 1., 1.))

def bin_at(name, x, y, parent):
    e = bpy.data.objects.new(f'Bin_food_{name}', None); col.objects.link(e); e.parent = parent; e.location = (x, y, 0); e.empty_display_size = .03; return e

if mode == 'preview':
    light('AREA', (-2.5, -3, 4.5), 175, (1, .90, .78)); light('AREA', (3.5, -1, 3), 60, (1, .82, .66))
    for zone in ('meat', 'veg'):
        for o in [o for o in sc.objects if o.type not in ('LIGHT', 'CAMERA') and o.name != 'Ground']: bpy.data.objects.remove(o)
        sl = bpy.data.objects.new('Slope', None); col.objects.link(sl); sl.location = (0, 0, .8); sl.rotation_euler = (math.pi/4, 0, 0)
        rows = [list(OLD[zone].items()), [(n, new_fn(n, 'A')) for n in NEW[zone]], [(n, new_fn(n, 'B')) for n in NEW[zone]]]
        for r, row in enumerate(rows):
            for k, (n, fn) in enumerate(row):
                e = bin_at(n, (k-4)*PX*1.15, (1-r)*PV*1.25, sl); tray(e); random.seed(sum(map(ord, n))); fn(e)
        look((0, -1.75, 2.25), (0, 0, .80), 34); sc.render.resolution_x, sc.render.resolution_y = 1600, 1000
        shot(f'{zone}_preview.png')
elif mode == 'export':
    pick = dict(kv.split('=') for kv in os.environ.get('PICK', '').split(',') if '=' in kv)
    root = bpy.data.objects.new('BinFoods', None); col.objects.link(root)
    i = 0
    for zone in ('meat', 'veg'):
        items = list(OLD[zone].items()) + [(n, new_fn(n, pick.get(n, 'A'))) for n in NEW[zone]]
        for n, fn in items:
            e = bin_at(n, (i % 6)*.3, (i//6)*.3, root); random.seed(sum(map(ord, n))); fn(e); i += 1
    bpy.ops.wm.save_as_mainfile(filepath=blend)
