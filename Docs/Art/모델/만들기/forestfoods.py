# 숲 재료 (2026-12-24): 썬 조각 하나를 만들어 통에는 여러 개 담고, 샌드위치에도 같은 조각을 올린다.
# 실행: blender -b --factory-startup -P forestfoods.py -- <출력 폴더> <bin|mushroom|berry>
#   bin: 통.png (위 줄 = 숲 재료, 아래 줄 = 지금 재료) / mushroom, berry: 샌드위치 그림
# 기준 그림: Docs/Art/시안/숲재료/D_썰어서_통.png. 맛있어 보이게: 도톰하게, 가장자리 둥글게, 노릇한 자국, 촉촉한 윤기
import bpy, sys, os, math, random
A = sys.argv[sys.argv.index('--')+1:]; OUT = A[0]; os.makedirs(OUT, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__))
sys.argv = sys.argv[:sys.argv.index('--')+1] + [OUT, 'unused.blend', 'none']
exec(compile(open(os.path.join(HERE, 'baguette.py'), encoding='utf-8').read(), 'baguette.py', 'exec'))
ns = open(os.path.join(HERE, 'binfoods.py'), encoding='utf-8').read()
exec(ns[ns.index('W_, H_ ='):ns.index("if mode == 'preview'")])   # tray, bin_at

def slab(n, poly, t, m, p, z=0, r=.003):   # 납작한 조각. 가장자리는 둥글게
    M = len(poly); vs = [(a, b, z) for a, b in poly]+[(a, b, z+t) for a, b in poly]
    o = meshobj(n, vs, [tuple(range(M))[::-1], tuple(range(M, 2*M))]+[(j, (j+1) % M, (j+1) % M+M, j+M) for j in range(M)], m, p)
    b = o.modifiers.new('Round', 'BEVEL'); b.width = r; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(50); o.modifiers.new('WN', 'WEIGHTED_NORMAL'); return o
def dab(n, s, loc, m, p, rz=0, sub=2): o = blob(n, s, loc, m, p, sub); o.rotation_euler = (0, 0, rz); return o

def grad(m, n, c, ax, lo, hi, amt):   # 한쪽 끝으로 갈수록 다른 색 (노릇하게 구운 끝, 과즙이 밴 가장자리). 물체 좌표 기준
    q = m.copy(); q.name = n; nt = q.node_tree; bs = nt.nodes['Principled BSDF']; s = bs.inputs['Base Color']; src_ = s.links[0].from_socket; N = nt.nodes.new
    tc = N('ShaderNodeTexCoord'); se = N('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Object'], se.inputs[0]); mr = N('ShaderNodeMapRange'); mr.interpolation_type = 'SMOOTHSTEP'
    mr.inputs[1].default_value = lo; mr.inputs[2].default_value = hi; mr.inputs[4].default_value = amt; nt.links.new(se.outputs[ax], mr.inputs[0])
    mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; nt.links.new(mr.outputs[0], mx.inputs[0]); nt.links.new(src_, mx.inputs[6]); mx.inputs[7].default_value = (*c, 1); nt.links.new(mx.outputs[2], s); return q
def wet(m, w=.6):   # 버터·과즙 윤기
    m.node_tree.nodes['Principled BSDF'].inputs['Coat Weight'].default_value = w; m.node_tree.nodes['Principled BSDF'].inputs['Coat Roughness'].default_value = .12; return m

# --- 재질
CHAN = wet(grad(grad(roast(food('ChanMat', (1, .52, .07), (.98, .42, .035), .28), 'ChanGolden', (.62, .17, .015), .48, .72, 30, .60, .24), 'ChanStem', (1, .74, .30), 1, -.004, -.046, .75), 'ChanTop', (.95, .28, .01), 1, .008, .040, .65))
CHRIM = wet(roast(food('ChanRim', (1, .37, .015), (.95, .28, .01), .18), 'ChanRimGolden', (.55, .13, .01), .50, .70, 40, .55, .18)); CHGILL = food('ChanGill', (.78, .23, .012), (.68, .17, .01), .3)
TFLESH = wet(grad(roast(food('ToadFlesh', (1, .86, .60), (.97, .78, .48), .34), 'ToadGolden', (.74, .34, .07), .46, .70, 26, .70, .28), 'ToadFoot', (.80, .42, .12), 1, -.022, -.050, .75), .5)
TCAP = wet(food('ToadCap', (.88, .035, .02), (.72, .02, .012), .12), .8); TDOT = food('ToadDot', (1, .90, .70), None, .3); TGILL = food('ToadGill', (.72, .38, .13), (.60, .28, .08), .4)
BDRU = wet(food('BerryDrupe', (.115, .010, .150), (.060, .005, .085), .10), .8); BCUT = wet(food('BerryCut', (.27, .010, .105), (.19, .006, .080), .22), .35)
BRAY = food('BerryRay', (.42, .035, .19), None, .2); BCORE = food('BerryCore', (.66, .20, .36), (.52, .10, .27), .25); SHINE = food('BerryShine', (.62, .34, .74), None, .2); GLINT = food('Glint', (1, .80, .46), None, .15); GLINTR = food('GlintRed', (1, .42, .32), None, .15)

def piece(n, p, loc, rot, s=1):
    e = layer(p, n); e.location = loc; e.rotation_euler = rot; e.scale = (s, s, s); return e
def chanterelle(p, loc=(0, 0, 0), rot=(0, 0, 0), s=1, v=0):   # 꾀꼬리버섯: 세로로 썬 나팔 모양 + 갈라지는 주름 + 말린 갓 가장자리
    e = piece('Chanterelle', p, loc, rot, s); T = .018; sk = (.006, -.005, .004, -.007)[v % 4]; w = (.050, .046, .052, .048)[v % 4]
    top = lambda x: .024+.012*math.cos(x/w*math.pi/2)+.0042*math.sin(x*150+v*1.7)+.0018*math.sin(x*330+v)
    bend = lambda x, y: (x+sk*((y+.05)/.08)**2, y); hw = lambda t: .0135+.002*math.cos(t*5)+(w-.0155)*t**2.4
    side = [bend(hw(t), -.050+.074*t) for t in (k/16 for k in range(17))]; other = [bend(-hw(t), -.050+.074*t) for t in (k/16 for k in range(17))]
    xs = [w-2*w*k/30 for k in range(31)]; edge = [bend(x, top(x)) for x in xs]
    slab('ChanFlesh', [bend(-.007, -.054), bend(.007, -.054)]+side+edge[1:-1]+other[::-1], T, CHAN, e, 0, .005)
    for k in (-2, -1, 0, 1, 2):
        x1 = k*w*.36; wob = .0016*math.sin(k*2+v); a, b_, c = (k*.0036, -.026+.005*abs(k)), (x1*.42+wob, -.002), (x1, top(x1)-.007)
        tube('ChanGill', [(*bend(*q), z) for q, z in zip((a, b_, c), (T-.0016, T-.0002, T+.0004))], .0019, CHGILL, e)
        if abs(k) < 2: f = (x1+w*.16, top(x1+w*.16)-.008); tube('ChanFork', [(*bend(*b_), T-.0010), (*bend((b_[0]+f[0])/2+.001, (b_[1]+f[1])/2), T-.0003), (*bend(*f), T)], .0013, CHGILL, e)
    tube('ChanRim', [(x, y-.001, T*.66+.0024*math.sin(k*1.1+v)) for k, (x, y) in enumerate(edge[::2])], .0092, CHRIM, e)
    for i0 in (3, 9): tube('Glint', [(x, y+.0002, T*.66+.0100) for x, y in edge[i0*2-(v % 2):i0*2+5]], .0011, GLINT, e)
    return e
def toadstool(p, loc=(0, 0, 0), rot=(0, 0, 0), s=1, v=0):   # 빨간 버섯: 세로 단면. 노릇하게 구운 흰 속살 + 도톰한 빨간 갓 + 큰 흰 점 몇 개
    e = piece('Toadstool', p, loc, rot, s); T = .017; A = lambda d, rx, ry: (math.cos(math.radians(d))*rx, .004+math.sin(math.radians(d))*ry)
    arc = [A(180*k/24, .044, .038) for k in range(25)]; U = [(-.038, -.002), (-.030, .001), (-.021, .001), (-.0155, -.003), (-.0135, -.012), (-.0140, -.024), (-.0170, -.036), (-.0165, -.044), (-.0110, -.049)]
    slab('ToadFlesh', arc+U+[(-x, y) for x, y in U[::-1]], T, TFLESH, e, 0, .0045)
    for q in (-1, 1):   # 주름: 갓 아래를 따라 휜 초승달
        up = [(q*(.0165+.0205*t), .0045+.0075*math.sin(math.pi*t**.8)) for t in (k/8 for k in range(9))]; dn = [(q*(.0165+.0205*t), .0035-.0010*t) for t in (k/8 for k in range(9))]
        g = dn+up[::-1]; slab('ToadGill', g if q > 0 else g[::-1], .0010, TGILL, e, T-.0003, .0003)
    N = 34; an = [-7+194*k/N for k in range(N+1)]
    slab('ToadCap', [A(d, .0555, .0520) for d in an]+[A(d, .0415, .0355) for d in an[::-1]], T+.005, TCAP, e, -.0025, .006)
    for k, (d, r) in enumerate([(24, .0062), (63, .0080), (108, .0068), (150, .0076)]):
        d += 9*math.sin(v*2+k); x, y = A(d, .0500, .0465); dab('ToadDot', (r, r*.78, .0030), (x, y, T+.0022), TDOT, e, math.radians(d+90), 3)
    tube('GlintR', [(*A(d, .0515, .0480), T+.0026) for d in (82+9*math.sin(v*2), 87, 92)], .0012, GLINTR, e)
    return e
def blackberry(p, loc=(0, 0, 0), rot=(0, 0, 0), s=1, v=0):   # 블랙베리: 반으로 가른 단면. 통통한 알갱이 + 과즙이 밴 진한 속
    e = piece('Blackberry', p, loc, rot, s); rx, ry = .0255, .0325; rnd = random.Random(v*7+3)
    for n, q, z, r in ((11, 1.0, .0100, .0103), (11, 1.02, -.001, .0100)):
        for k in range(n):
            a = 2*math.pi*(k+(0 if z > 0 else .5))/n+rnd.uniform(-.09, .09); rr = r*rnd.uniform(.90, 1.10); x, y = math.cos(a)*rx*q*rnd.uniform(.96, 1.05), math.sin(a)*ry*q*rnd.uniform(.96, 1.05)
            dab('BerryDrupe', (rr, rr, rr*.95), (x, y, z), BDRU, e)
            if z > 0: dab('BerryShine', (.0024, .0015, .0010), (x-rr*.30, y+rr*.42, z+rr*.80), SHINE, e, .5, 1)
    dab('BerryCut', (.0215, .0285, .0060), (0, 0, .0125), BCUT, e, 0, 3)
    for k in range(9):
        a = 2*math.pi*k/9+rnd.uniform(-.2, .2); l = rnd.uniform(.0045, .0070); dab('BerryRay', (l, .0024, .0010), (math.cos(a)*.0125, math.sin(a)*.0175, .0168), BRAY, e, math.atan2(math.sin(a)*1.3, math.cos(a)), 2)
    dab('BerryCore', (.0050, .0125, .0024), (0, 0, .0175), BCORE, e, .15, 2); return e

# --- 통에 담기: 조각 여러 개를 겹쳐 가득 (F = 통 바닥)
def bin_chanterelle(p):
    for i, (x, y, r) in enumerate([(-.040, .044, .25), (.038, .046, -.22), (.0, .018, .06), (-.040, -.030, .30), (.040, -.032, -.26)]): chanterelle(p, (x, y, F+.012+.012*i), (.16, 0, r), 1.02, i)
def bin_toadstool(p):
    for i, (x, y, r) in enumerate([(-.036, .042, .12), (.036, .044, -.10), (.0, .016, .0), (-.036, -.032, .14), (.038, -.034, -.16)]): toadstool(p, (x, y, F+.012+.012*i), (.18, 0, r), .98, i)
def bin_blackberry(p):
    for i, (x, y, r) in enumerate([(-.050, .046, .3), (.004, .050, -.2), (.054, .044, .35), (-.050, -.036, -.3), (.004, -.034, .2), (.054, -.038, -.25)]): blackberry(p, (x, y, F+.022+.003*i), (.12, 0, r), 1.02, i)
    for i, (x, y, r) in enumerate([(-.024, .004, .5), (.030, .004, -.4)]): blackberry(p, (x, y, F+.046), (.14, 0, r), 1.02, i+6)
NEW = [('Chanterelle', bin_chanterelle), ('Toadstool', bin_toadstool), ('Blackberry', bin_blackberry)]

def forest_sandwich(name, kinds):   # 구운 햄·치즈 위 빵 + 양상추 + 숲 재료. 앞으로 조금 삐져나오게 겹쳐 놓는다
    root = bpy.data.objects.new(name, None); col.objects.link(root); b = bottom_half(root, True); veg(b, 1); hinge(b, True, [(0, TH)])
    t = top_half(root, True); t.location, t.rotation_euler = OPEN; e = layer(b, 'Layer_Forest', BH+.020)
    if kinds == [blackberry]:
        for i in range(14): r = i % 2; blackberry(e, (-.222+.074*(i//2)+.022*r, (.018, -.062)[r], .006+.008*r), (.16, 0, .35*math.sin(i*2.1)), 1.22, i)
    else:
        for i in range(8): k = kinds[i*len(kinds)//8]; k(e, (-.232+.066*i, -.046+.006*(i % 2), .006+.003*(i % 2)), (.22, -.16, -.16+.05*(i % 3)), 1.38, i)
    return root
MODE = A[1] if len(A) > 1 else 'bin'   # bin / mushroom / berry. 하나씩 따로 돌리면 동시에 렌더할 수 있다
light('AREA', (-2.2, -2.4, 2.8), 75, (1, .92, .82), 1.2, (0, 0, .1)); light('AREA', (2.6, -.8, 2.2), 32, (1, .82, .66), 2, (0, 0, .1)); light('AREA', (-.3, 1.6, 1.6), 22, (1, .95, .85), .6, (0, 0, .1))
for k, v in (('use_raytracing', True), ('use_gtao', True), ('gtao_distance', .05), ('fast_gi_distance', .05)):
    try: setattr(sc.eevee, k, v)
    except Exception: pass
if MODE == 'bin':
    sl = bpy.data.objects.new('Slope', None); col.objects.link(sl); sl.location = (0, 0, .5); sl.rotation_euler = (math.pi/4, 0, 0)
    for r, row in enumerate([NEW, [('Tomato', tomato), ('Cucumber', cucumber), ('Pickle', pickle)]]):
        for k, (n, fn) in enumerate(row): e = bin_at(n, (k-1)*PX*1.12, (.5-r)*PV*1.12, sl); tray(e); random.seed(sum(map(ord, n))); fn(e)
    sc.render.resolution_x, sc.render.resolution_y = 1200, 860; look((0, -.95, 1.45), (0, 0, .47), 50); shot('통.png')
else:
    forest_sandwich('Forest', [chanterelle, toadstool] if MODE == 'mushroom' else [blackberry])
    sc.render.resolution_x, sc.render.resolution_y = 1200, 800; look((.08, -.85, .80), (0, .03, .05), 54); shot(f'샌드위치_{MODE}.png')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, f'forestfoods_{MODE}.blend')); print('DONE')