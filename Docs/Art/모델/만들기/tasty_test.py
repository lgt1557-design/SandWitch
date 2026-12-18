# 맛있어 보이게 시험: 지금 햄 샌드위치(위 줄)와 고친 판(아래 줄)을 나란히 찍는다.
# 고친 것: ① 두껍고 둥근 가장자리 ② 빵 밖으로 조금 나오고 치즈가 늘어짐 ③ 층 사이 그늘(AO) ④ 채도·윤기
# 실행: blender -b --factory-startup -P tasty_test.py -- <출력 폴더>
import bpy, sys, os, math
A = sys.argv[sys.argv.index('--')+1:]; OUT = A[0]; os.makedirs(OUT, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__))
sys.argv = sys.argv[:sys.argv.index('--')+1] + [OUT, 'unused.blend', 'none']
exec(compile(open(os.path.join(HERE, 'baguette.py'), encoding='utf-8').read(), 'baguette.py', 'exec'))

# ④ 채도를 올리고 촉촉한 재료는 윤기(거칠기 낮춤)
HAM2, HAME2 = food('HamPink2', (.95, .36, .40), (.86, .27, .32), .32), food('HamEdge2', (.72, .16, .19), None, .35)
AMER2 = food('American2', (1, .63, .06), (.96, .55, .04), .28)
LET2 = food('Lettuce2a', (.30, .66, .05), (.14, .46, .02), .55, 22)
MAYO2 = food('Mayo2', (.98, .92, .74), (.94, .86, .64), .12)
HAM2_T = roast(HAM2, 'HamGrilled2', (.80, .30, .16), .50, .70, 14, .55, .26)   # 구우면 분홍 위에 노릇한 반점만 (회갈색이 되지 않게)
HAME2_T = roast(HAME2, 'HamGrilledEdge2', (.50, .12, .05), .35, .60, 30, .80, .28)
MELT2 = food('AmericanMelted2', (1, .55, .04), (.98, .46, .03), .10)
MELT2 = roast(MELT2, 'AmericanMeltedSpots2', (.78, .27, .02), .60, .74, 34, .60, .10)

def bevel(o, w=.0022):   # ① 가장자리를 둥글게
    b = o.modifiers.new('Round', 'BEVEL'); b.width = w; b.segments = 2; b.limit_method = 'ANGLE'; return o

def top_half2(root, cooked, meat=True, cheese=True):
    h = layer(root, 'TopHalf_Toasted' if cooked else 'TopHalf_Raw'); b = half('BreadTop', True, h, [CRUST_T, CRUMB_T] if cooked else None); b.rotation_euler = (math.pi, 0, 0)
    if meat:
        e = layer(h, 'Layer_Meat', .002)
        for i in range(4):
            s = layer(e, f'Ham_{i+1}'); s.location = (-.198+.132*i, 0, .006*(i % 2)); s.rotation_euler = (0, 0, (-.10, .07, -.05, .11)[i])
            for k in (0, 1):
                rx, ry = .100-.005*k, .186-.016*k; sh = .97 if cooked else 1
                out = [(rx*sh*math.cos(a)*(1+.03*math.sin(5*a+i)), -.080+ry*sh*max(0, math.sin(a))**.9+(.004*math.cos(a*2))) for a in (math.pi*j/22 for j in range(23))]
                out = inside(out, .030, s.location.x)   # ② 빵 밖으로 더 나옴
                wv = .0034
                o = patch('HamLeaf', out, lambda x, y, k=k, i=i: edge_drop(y, .0015+.0120*k+wv*math.sin(x*62+i*2+k)*min(1, (y+.085)/.06), .014), .0095,   # ① 두께 5.5 → 9.5mm
                          HAM2_T if cooked else HAM2, e, HAME2_T if cooked else HAME2); o.parent = s; bevel(o, .003)
    if cheese:
        e = layer(h, 'Layer_Cheese', .029)
        for i in range(2):
            s = layer(e, f'American_{i+1}')
            for k in (0, 1):
                j = i*2+k; x0 = -.180+.120*j; up = 1 if j % 2 == 0 else -1; w, hh = .118, .082; y0 = .010
                P = [(x0-w, y0-hh*up*.80), (x0+w, y0-hh*up*.80), (x0+.012*up, y0+hh*up*1.12)]
                if up < 0: P = P[::-1]
                if cooked:   # ② 녹아서 가장자리로 흘러내림
                    cx, cy = sum(q[0] for q in P)/3, sum(q[1] for q in P)/3; P = [(cx+(x-cx)*1.10, cy+(y-cy)*1.18) for x, y in P]
                    out = rounded(P, .045, 6, 4); out = [(x+.005*math.sin(y*70+j), y+.008*math.sin(x*75+j*2)) for x, y in out]; out = inside(out, .030)
                    o = patch('AmericanTri', out, lambda x, y, j=j: edge_drop(y, .0020+.0022*(j % 2)+.0022*math.sin(x*62+1)+.0010*math.sin(y*50), .030), .0080, MELT2, s, None, 8)
                else:
                    o = patch('AmericanTri', inside(rounded(P, .010, 3, 5), .026), lambda x, y, j=j: edge_drop(y, .0020+.0055*(j % 2)+.0016*math.sin(x*30+j), .016), .0085, AMER2, s, None, 6)
                bevel(o, .0025)
    return h

def veg2(h, upto=9, pressed=False):
    h = layer(h, 'Veg', BH); h.scale = VSQ if pressed else (1, 1, 1)
    Z = [.001, .018, .031, .040, .047, .053, .060, .064, .071]
    for n, z in list(zip(VEG, Z))[:upto]:
        e = layer(h, 'Layer_'+n, z)
        if n == 'Lettuce':   # ② 더 넓게 삐져나오고 주름이 큼
            KX, KY = 90, 12; vs = []
            for i in range(KX+1):
                u = -1+2*i/KX
                for j in range(KY+1):
                    v = -1+2*j/KY; q = max(0, abs(v)-.5)/.5; w = (HW+.030)*(1-.40*abs(u)**5)+.006*math.sin(u*23+(v > 0)); ph = u*41+(1.3 if v > 0 else 0)
                    w = w if v < 0 else w*(HW-.010)/(HW+.030)
                    vs.append((u*(L/2-.018)+.006*q*math.cos(ph), v*w, edge_drop(min(0, v*w), .0085+q*q*.011*math.sin(ph)+.0022*math.sin(u*17+v*5), .016)))
            M = KY+1; o = meshobj('Lettuce_1', vs, [(i*M+j, (i+1)*M+j, (i+1)*M+j+1, i*M+j+1) for i in range(KX) for j in range(KY)], LET2, e); o.modifiers.new('So', 'SOLIDIFY').thickness = .005
        elif n == 'Tomato':
            fl = food('TomatoFlesh2', (.92, .08, .03), (.80, .05, .02), .16); sk = food('TomatoSkin2', (.72, .03, .012), None, .14); sd = food('TomatoSeed2', (.98, .50, .12), None, .2)
            for o in rounds(e, n, 3, -.175, .175, [-.036, -.042], .064, .015, fl, sk):   # ① 10 → 15mm
                bevel(o, .003)
                for k in range(5): an = k*2*math.pi/5; q = blob('TomatoSeed', (.015, .009, .002), (math.cos(an)*.037, math.sin(an)*.037, .0148), sd, o, 1); q.rotation_euler = (0, 0, an)
        elif n in ('Cucumber', 'Pickle'):
            cu = n == 'Cucumber'; a = food(n+'In2', (.70, .88, .38) if cu else (.56, .58, .08), (.56, .78, .28) if cu else (.44, .47, .04), .22, 45); rm = food(n+'Skin2', (.06, .32, .03) if cu else (.24, .28, .015), None, .2); sd = food(n+'Seed2', (.86, 1, .5) if cu else (.66, .68, .12))
            for o in rounds(e, n, 3, -.085 if cu else -.215, .160 if cu else .150, [-.054, .046] if cu else [-.062, -.058], .047 if cu else .039, .011, a, rm):
                bevel(o, .0025)
                for k in range(6): an = k*math.pi/3; b = blob(n+'Seed', (.008, .0035, .0014), (math.cos(an)*.020, math.sin(an)*.020, .0108), sd, o, 1); b.rotation_euler = (0, 0, an)
        elif n == 'GreenPepper':
            gp = food('PepperGreen2', (.10, .50, .03), (.05, .38, .02), .15)
            for i in range(3): tube(f'GreenPepper_{i+1}', [(.048*(1+.16*math.cos(3*a))*math.cos(a)+(-.165+.165*i), .048*(1+.16*math.cos(3*a))*math.sin(a)*1.15-.026*(1 if i % 2 == 0 else -.6), .005) for a in (k*2*math.pi/18 for k in range(18))], .0072, gp, e, closed=True)
        elif n == 'Onion':
            ow = food('OnionWhite2', (.94, .80, .90), (.86, .66, .82), .25); os_ = food('OnionSkin2', (.52, .09, .42), None, .25)
            for i in range(3):
                q = layer(e, f'Onion_{i+1}'); q.location = (-.10+.135*i, (-.034, .024, -.036)[i], .005); ring = [(math.cos(a)*.052, math.sin(a)*.052, 0) for a in (k*math.pi/6 for k in range(12))]
                tube('OnionRing', ring, .0068, ow, q, closed=True); tube('OnionRingSkin', [(x*1.08, y*1.08, .0005) for x, y, _ in ring], .0042, os_, q, closed=True)
        elif n in ('Olive', 'Jalapeno'): continue   # 1장 메뉴에 없음
        else: tube('Mayo_1', [(-.235+.47*k/64, .048*math.sin(k*math.pi/4)*(1-.35*abs(k/32-1)**4), .004) for k in range(65)], .0075, MAYO2, e)   # 굵고 윤기

def sandwich2(name, cooked=False, meat=True, cheese=True, nveg=0, closed=False):
    root = bpy.data.objects.new(name, None); col.objects.link(root); root.empty_display_size = .05
    b = bottom_half(root, cooked); veg2(b, nveg, closed); hinge(b, cooked, [(WEDGE, CLOSED+.012) if closed else (0, TH)]); t = top_half2(root, cooked, meat, cheese)
    if closed: l, a = pose(WEDGE, CLOSED+.012); t.location, t.rotation_euler = l, a
    else: t.location, t.rotation_euler = OPEN
    return root

# ⑤ 빵 구운 질감: 자국을 작게(잡음 크기 11 → 30) 쪼개고, 노릇 → 황갈 → 갈색으로 단계적으로. 가장 진한 곳도 검정이 아닌 갈색.
#    가장자리('edge': 껍질 위쪽·양 끝)일수록 더 구워진다
def toast(m, n, stops, scale, edge_w, rough=None):
    q = m.copy(); q.name = n; nt = q.node_tree; b = nt.nodes['Principled BSDF']; s = b.inputs['Base Color']; src = s.links[0].from_socket if s.links else None
    N = nt.nodes.new; tc = N('ShaderNodeTexCoord'); no = N('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = scale; no.inputs['Detail'].default_value = 4; no.inputs['Roughness'].default_value = .55
    nt.links.new(tc.outputs['Object'], no.inputs['Vector'])
    at = N('ShaderNodeAttribute'); at.attribute_name = 'edge'
    mu = N('ShaderNodeMath'); mu.operation = 'MULTIPLY_ADD'; mu.inputs[1].default_value = edge_w; nt.links.new(at.outputs['Fac'], mu.inputs[0]); nt.links.new(no.outputs['Fac'], mu.inputs[2])
    rp = N('ShaderNodeValToRGB'); r = rp.color_ramp; r.interpolation = 'B_SPLINE'
    while len(r.elements) > 1: r.elements.remove(r.elements[-1])
    r.elements[0].position, r.elements[0].color = stops[0]
    for p, c in stops[1:]: e = r.elements.new(p); e.color = c
    nt.links.new(mu.outputs[0], rp.inputs[0])
    mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; nt.links.new(rp.outputs['Alpha'], mx.inputs[0])
    if src: nt.links.new(src, mx.inputs[6])
    else: mx.inputs[6].default_value = s.default_value
    nt.links.new(rp.outputs['Color'], mx.inputs[7]); nt.links.new(mx.outputs[2], s)
    if rough is not None:
        for l in list(b.inputs['Roughness'].links): nt.links.remove(l)
        b.inputs['Roughness'].default_value = rough
    return q
CRUST2_T = toast(CRUST, 'CrustToasted2', [(.30, (.86, .50, .16, 0)), (.48, (.84, .48, .14, .55)), (.62, (.70, .34, .08, .85)), (.78, (.52, .22, .05, .95)), (.92, (.38, .15, .04, 1))], 30, .45)
CRUMB2_T = toast(CRUMB, 'CrumbToasted2', [(.40, (.94, .72, .38, 0)), (.58, (.90, .62, .28, .55)), (.76, (.78, .46, .17, .85)), (.92, (.62, .32, .10, 1))], 26, .40)

# 같은 자리에 두 벌: 위 줄 = 지금, 아래 줄 = 고친 판
ST = [('굽기 전', dict(cheese=True)), ('구운 뒤 + 야채', dict(cooked=True, nveg=9)), ('완성', dict(cooked=True, nveg=9, closed=True))]
OLD = (CRUST_T, CRUMB_T)
for i, (s, kw) in enumerate(ST):
    CRUST_T, CRUMB_T = OLD; a = sandwich('Now_'+str(i), **kw); a.location = (-2.0+2.0*i, .55, 0)
    CRUST_T, CRUMB_T = CRUST2_T, CRUMB2_T; b = sandwich2('New_'+str(i), **kw); b.location = (-2.0+2.0*i, -.55, 0)
CRUST_T, CRUMB_T = OLD
light('AREA', (-2.2, -2.4, 2.8), 75, (1, .90, .78), 2, (0, 0, .1)); light('AREA', (2.6, -.8, 2.2), 32, (1, .82, .66), 2, (0, 0, .1))
# ③ 층 사이 그늘: Eevee 레이트레이싱 + AO (Unity에서는 SSAO가 같은 일을 한다)
ee = sc.eevee
for k, v in (('use_raytracing', True), ('use_gtao', True), ('gtao_distance', .05), ('fast_gi_distance', .05)):
    try: setattr(ee, k, v)
    except Exception: pass
def pair(n, cam, t, lens, res=(1400, 1000)):
    sc.render.resolution_x, sc.render.resolution_y = res
    for tag, dy in (('a_지금', .55), ('b_고친판', -.55)):
        look((cam[0], cam[1]+dy, cam[2]), (t[0], t[1]+dy, t[2]), lens); shot(f'{n}_{tag}.png')
pair('1_굽기전', (-2.0+.15, -.75, .95), (-2.0, .10, .05), 50)
pair('2_구운뒤야채', (.15, -.75, .95), (0, .10, .05), 50)
pair('3_완성', (2.0+.22, -1.1, .50), (2.0, 0, .13), 56)
pair('4_빵가까이', (2.0+.10, -.45, .50), (2.0, .02, .12), 60)
# 한 장으로 합치기: 위 = 지금, 아래 = 고친 판
import numpy as np
names = ['1_굽기전', '2_구운뒤야채', '3_완성', '4_빵가까이']; W, H = 700, 500; img = np.ones((H*2, W*len(names), 4), np.float32)
for c, n in enumerate(names):
    for r, tag in enumerate(('a_지금', 'b_고친판')):
        im = bpy.data.images.load(os.path.join(OUT, f'{n}_{tag}.png')); im.scale(W, H)
        img[(1-r)*H:(2-r)*H, c*W:(c+1)*W] = np.array(im.pixels[:], np.float32).reshape(H, W, 4); bpy.data.images.remove(im)
cm = bpy.data.images.new('cmp', W*len(names), H*2); cm.pixels.foreach_set(img.ravel()); cm.filepath_raw = os.path.join(OUT, '비교.png'); cm.file_format = 'PNG'; cm.save()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'tasty_test.blend'))
print('DONE')
