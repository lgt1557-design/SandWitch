# 가게 18칸의 새 재료 여섯: 미트볼, 프로볼로네, 스위스, 당근, 머스터드, 마리나라 (2026-12-31). 그림체는 basicfoods.py(두 단 명암, 굵은 갈색 외곽선)와 같다. 예전 묶음(Prop_BinFoods)의 모형을 대신한다
# 실행: blender -b --factory-startup -P deli.py -- <출력 폴더> <bins|open>
#   bins: 통에 담아 지금 재료와 나란히 / open: 빵에 올린 모습을 지금 재료와 나란히
import bpy, bmesh, sys, os, math, random
from mathutils import Vector, Matrix
ARGS = sys.argv[sys.argv.index('--')+1:]; ARGS[0] = os.path.abspath(ARGS[0]); WHAT = ARGS[1]; HERE = os.path.dirname(os.path.abspath(__file__)); __file__ = os.path.join(HERE, 'basicfoods.py'); sys.argv = sys.argv[:sys.argv.index('--')+1]+[ARGS[0], 'none']
src, sea = (open(os.path.join(HERE, n), encoding='utf-8').read() for n in ('basicfoods.py', 'seafoods.py')); exec(compile(src[:src.index("ONLY = None\nif MODE in")], 'basicfoods.py', 'exec'))
exec(compile(sea[sea.index('def scene_bins'):sea.index("if WHAT == 'big'")], 'seafoods.py', 'exec'))
# DELI-BEGIN (내보내기 코드가 여기서부터 DELI-END까지 읽어 쓴다)
# --- 미트볼: 구운 고기 완자. 울퉁불퉁한 공에 그을린 자국과 파슬리
MBA = toon('MeatBall', 'BC6636', '84401F', edge=.36); MBD = plain('BallChar', '5A2612'); MBP = plain('BallHerb', '7DB53A'); MBL = plain('BallShine', 'F4C79A')
def meatball_c(p, loc, rot, v=0, r=.031):
    e = piece('Meatball', p, loc, rot); o = blob('Ball', (1, 1, 1), (0, 0, r*.86), MBA, e, 3)
    for q in o.data.vertices: c = q.co; f = 1+.045*math.sin(5*c.x+v)+.045*math.sin(6*c.y+v*2)+.03*math.sin(7*c.z+4*c.x); q.co = c*r*f; q.co.z *= .90
    ink(o); at = lambda a, q, up=.0012: (math.cos(a)*r*q, math.sin(a)*r*q, r*.86+math.sqrt(max(0, 1-q*q))*r*.90*1.05+up)      # 위에서 본 자리(각도, 가운데에서 거리)를 공의 겉에
    for a, q, l in ((.4+v, .50, .20), (2.3+v, .62, .16), (4.2+v, .45, .22), (5.4+v, .72, .13)):
        n = 9; P = [(a+l*2.2*math.cos(t), q+l*.42*math.sin(t)) for t in (TAU*i/n for i in range(n))]; flat('BallChar', [at(*x) for x in P], 0, MBD, e)
    for a, q in ((1.2+v, .30), (3.2+v, .74), (5.0+v, .20)): x, y, z = at(a, q, .0016); flat('BallHerb', [(px, py, z) for px, py in drop(x, y, a*2, .0040, .0018)], 0, MBP, e)
    t = [math.radians(108)-rot[2]+math.radians(46)*i/7 for i in range(8)]; w = [.055*math.sin(math.pi*i/7) for i in range(8)]; flat('Glint', [at(a, .66+k) for a, k in zip(t, w)]+[at(a, .66-k) for a, k in zip(t[::-1], w[::-1])], 0, MBL, e); return e
def bin_meatball(p): heap(meatball_c, [(-.056, .054, -.086, .2), (.002, .058, -.082, .9), (.058, .052, -.084, .4), (-.058, -.004, -.076, 1.3), (.0, .0, -.068, .1), (.058, -.006, -.074, .7), (-.052, -.060, -.066, .5), (.006, -.058, -.060, 1.6), (.060, -.060, -.066, .3), (-.028, .030, -.034, .8), (.032, .026, -.030, .2), (.002, -.028, -.022, 1.1)], p, .10)

# --- 치즈: 프로볼로네는 갈색 껍질을 두른 크고 둥근 장, 스위스는 구멍 뚫린 연한 네모 장
PVS = toon('ProRind', 'C98A3A', '94601F'); PVF = toon('ProFace', 'FFEDB0', 'E3C57A'); PVL = toon('ProLine', 'F3D88C', 'D2B064'); PVW = plain('ProShine', 'FFFBE6')
def provolone_c(p, loc, rot, v=0, r=.070, h=.010):
    e = piece('Provolone', p, loc, rot); P = lambda q: ngon(lambda a: polar(r*q*(1+.008*math.sin(3*a+v)), a), 36); plate('ProRind', P(1), h, PVS, PVS, e); flat('ProFace', P(.93), h+.0004, PVF, e)
    for q, a0, a1 in ((.66, .3, 1.5), (.42, 2.9, 4.4), (.72, 3.8, 4.7)): strip3(arc(r*q, a0+v, a1+v, h+.0009, 9), .0012, .0012, PVL, e)
    flat('Glint', crescent(r*.80, math.radians(112)-rot[2], math.radians(146)-rot[2], .0022), h+.0010, PVW, e); return e
def bin_provolone(p): heap(provolone_c, [(.0, .012, -.092, 0), (-.012, .018, -.078, .8), (.012, .012, -.062, 1.7), (-.008, .002, -.046, .4), (.004, -.012, -.028, 1.2)], p, .16)
SWS = toon('SwiSide', 'E2C15E', 'B08F36'); SWF = toon('SwiFace', 'FFF3A8', 'E6CE70'); SWH = toon('SwiHole', 'C99E3A', '9C7626'); SWI = toon('SwiHoleIn', 'E9CB6A', 'C2A047'); SWW = plain('SwiShine', 'FFFDE8')
HOLES = ((-.36, .30, .20), (.34, .44, .15), (.18, -.12, .24), (-.44, -.36, .15), (.60, -.52, .13), (-.02, .66, .10), (-.10, -.66, .11), (.68, .12, .09))
def holes(e, s, h, v, spots):
    for x, y, r in spots:
        for _ in range(v % 4): x, y = -y, x
        ring_ = lambda q, dx=0, dy=0: [(x*s+dx+math.cos(t)*r*s*q, y*s+dy+math.sin(t)*r*s*q*.94) for t in (TAU*i/16 for i in range(16))]
        flat('SwiHole', ring_(1), h+.0009, SWH, e); flat('SwiHoleIn', ring_(.72, r*s*.16, -r*s*.16), h+.0012, SWI, e)
def swiss_c(p, loc, rot, v=0, s=.064, h=.013):
    e = piece('Swiss', p, loc, rot); plate('SwiSide', square(s), h, SWS, SWS, e); flat('SwiFace', square(s*.955, .009), h+.0004, SWF, e); holes(e, s, h, v, HOLES)
    flat('Glint', [(-s*.84, s*.50), (-s*.78, s*.45), (-s*.78, s*.78), (-s*.46, s*.80), (-s*.50, s*.86), (-s*.84, s*.85)], h+.0010, SWW, e)
    for a, b in (((-.60, -.84), (.10, -.86)), ((.84, -.30), (.86, .30))): pen(e, line((a[0]*s, a[1]*s), (b[0]*s, b[1]*s), .01, z=h+.0010), 'E2C15E', .0011)
    return e
def bin_swiss(p): heap(swiss_c, [(.0, .010, -.090, .08), (-.004, .014, -.071, -.34), (.004, .004, -.050, .20), (.0, -.008, -.026, -.12)], p, .14)

# --- 당근: 도톰하게 썬 동그란 조각. 밝은 심과 결
CAS = toon('CarSkin', 'E06A14', 'A6440A'); CAF = toon('CarFace', 'FF9A35', 'DB6F16'); CAC = toon('CarCore', 'FFC25E', 'E59A35'); CAL = plain('CarLine', 'E87C1C'); CAW = plain('CarShine', 'FFE7BE')
def carrot_c(p, loc, rot, v=0, r=.036):
    e = piece('Carrot', p, loc, rot); h = .014; w = lambda a, q=1: polar(r*q*(1+.022*math.sin(5*a+v)), a); plate('CarSkin', ngon(w, 26), h, CAS, CAS, e); flat('CarFace', ngon(lambda a: w(a, .90), 26), h+.0004, CAF, e)
    flat('CarCore', ngon(lambda a: polar(r*(.36+.07*math.cos(6*a+v)), a), 24), h+.0008, CAC, e)
    for i in range(7): a = TAU*i/7+.3*v; strip3([(*polar(r*q, a+.05*math.sin(q*9)), h+.0010) for q in (.50+.30*k/5 for k in range(6))], .0009, .0009, CAL, e)
    flat('Glint', crescent(r*.80, math.radians(108)-rot[2], math.radians(154)-rot[2], .0016), h+.0013, CAW, e); return e
def bin_carrot(p): heap(carrot_c, [(.0, .0, -.084, .3), (-.054, .052, -.066, .5), (.0, .056, -.060, .9), (.054, .050, -.054, .2), (-.028, .014, -.038, .6), (.032, .010, -.032, 1.1), (-.050, -.040, -.022, .4), (.004, -.042, -.014, .8), (.054, -.044, -.020, .3)], p, .15)

# --- 소스: 머스터드는 씨 없는 샛노란 색(허니머스터드보다 레몬빛), 마리나라는 토마토 덩이와 바질이 보이는 짙은 빨강(스위트칠리보다 어둡다)
MUA = toon('MustToon', 'FFE534', 'D9AE12', ('EFC91C', 'C2960C'), .60); MRA = toon('MariToon', 'B8261A', '7C130F', ('971A13', '640E0C'), .60); MRT = toon('MariTom', 'E2503A', 'A62E20'); MRB = plain('MariHerb', '5E9A34')
def swirl(n, p, m, line_, turns, spans):
    at, ph = sauce(n, p, m, turns); pen_sauce(at, ph, SPANS, line_, p)
    for a0, a1, k in spans: a = math.radians(a0); glint_on(at, a, math.radians(a1), (k-a/TAU)/turns, turns, .017, p)
    return at
def bin_mustard(p): swirl('Mustard', p, MUA, 'C2960C', 2.0, ((108, 164, 2), (152, 198, 1), (285, 316, 2)))
def bin_marinara(p):
    at = swirl('Marinara', p, MRA, '640E0C', 2.3, ((108, 156, 2), (285, 314, 3))); rnd = random.Random(8)
    for i in range(9): o = lump_c(p, at(i*2.4+.6, .20+.62*math.sqrt((i+.5)/9), .0004), .0085+.002*(i % 3), MRT, rnd, .0010)
    for i in range(11): a, q = i*2.4+1.9, .16+.68*math.sqrt((i+.5)/11); x, y, z = at(a, q, .0036); flat('MariHerb', [(u, w, z) for u, w in drop(x, y, a*3, .0068, .0030)], 0, MRB, p)

def one_deli(n, e):      # 키 한 번에 올라가는 한 몫. 자리는 basicfoods_export.py의 one_meat, one_veg와 같은 방식
    if n == 'Meatball':
        for i in range(2): meatball_c(e, (-.036+.072*i, .030, .001), (0, 0, i*.9), i, .029); meatball_c(e, (-.030+.072*i, -.030, .001), (0, 0, i+.4), i+3, .028)
    elif n == 'Provolone':
        for i in range(2): provolone_c(e, (-.070+.140*i, .002, .004*i), (0, 0, i*1.1), i, .074, .007)      # 아메리칸 치즈처럼 한 몫이 빵 반쪽을 채운다
    elif n == 'Swiss':
        for i in range(2): c = _tri(e, (-.054+.108*i, .004, .003*i), (0, 0, (math.pi if i else 0)+.05), SWS, SWF, .104); holes(c, .104, .007, 0, ((-.40, -.24, .10), (.02, .12, .13), (.36, -.22, .11), (-.06, -.30, .07)))
    else:
        for i in range(2): carrot_c(e, (-.040+.080*i, .006, .036+.003*i), (.10, .05, i*.9), i, .037)
DELI = [('Meatball', bin_meatball), ('Provolone', bin_provolone), ('Swiss', bin_swiss), ('Mustard', bin_mustard), ('Marinara', bin_marinara), ('Carrot', bin_carrot)]
SAUCES = ('Mustard', 'Marinara')
# DELI-END
if __name__ == '__main__':
    V = dict(FOODS+MEATS); side = lambda *n: [(k, V[k]) for k in n]
    if WHAT == 'bins': scene_bins([DELI, side('Chicken', 'Mozzarella', 'American', 'HoneyMustard', 'SweetChilli', 'Cucumber')]); sc.render.resolution_x, sc.render.resolution_y = 1900, 720; look((0, -1.30, 2.05), (0, .0, .486), 50)
    else:
        ex = open(os.path.join(HERE, 'basicfoods_export.py'), encoding='utf-8').read(); exec(compile('T_ = .10\n'+ex[ex.index('def one_meat'):ex.index('def groups')], 'one', 'exec'))
        for k, (fn, n) in enumerate(((one_meat, 'American'), (one_deli, 'Meatball'), (one_deli, 'Provolone'), (one_deli, 'Swiss'), (one_veg, 'Cucumber'), (one_deli, 'Carrot'))):
            root = bpy.data.objects.new('Bread_'+n, None); col.objects.link(root); root.location = ((k % 3-1)*.62, .2-.4*(k//3), 0); b, t = baguette_c(root, 'white', True, False); veg = k > 3
            for j in (-1, 0, 1): e = layer(b, 'One', .050); e.location = (j*.17, 0, .030 if veg else .056); fn(n, e)
        sun(Vector((-.45, -.30, 1))); sc.render.resolution_x, sc.render.resolution_y = 1900, 900; look((0, -2.35, 2.0), (0, .03, .03), 54)
    sc.render.film_transparent = False; bg.inputs[0].default_value = (*rgb('C99A60'), 1); bg.inputs[1].default_value = 0
    sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.color_mode = 'RGB'; shot({'bins': '통.jpg', 'open': '빵.jpg'}[WHAT]); print('RESULT 끝', WHAT)
