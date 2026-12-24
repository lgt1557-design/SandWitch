# 1스테이지 기본 재료 (2026-12-24, 그림체 C "두 단 명암"): 굵은 외곽선, 납작한 색, 두 단으로 끊은 명암, 조각마다 하이라이트 하나
# 실행: blender -b --factory-startup -P basicfoods.py -- <출력 폴더> <veg|meat|bread>
#   veg: 야채·소스 12개 / meat: 고기·치즈 12개 / bread: 바게트(흰 빵·통밀, 굽기 전·후)와 재료를 올린 모습
# 기준 그림: Docs/Art/시안/기본재료/C_두단명암.png. 명암은 게임의 Sandwich/Toon Prop처럼 빛 방향으로 끊는다
import bpy, bmesh, sys, os, math, random
A = sys.argv[sys.argv.index('--')+1:]; OUT = A[0]; MODE = A[1] if len(A) > 1 else 'veg'; os.makedirs(OUT, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__))
sys.argv = sys.argv[:sys.argv.index('--')+1] + [OUT, 'unused.blend', 'none']
exec(compile(open(os.path.join(HERE, 'baguette.py'), encoding='utf-8').read(), 'baguette.py', 'exec'))
ns = open(os.path.join(HERE, 'binfoods.py'), encoding='utf-8').read()
exec(ns[ns.index('W_, H_ ='):ns.index("if mode == 'preview'")])   # tray, bin_at

def rgb(h): return tuple((v/12.92 if v <= .04045 else ((v+.055)/1.055)**2.4) for v in (int(h[i:i+2], 16)/255 for i in (0, 2, 4)))
def toon(n, lit, shade, lit2=None, edge=.62, layers=()):   # 밝은 색/그늘 색 두 단. lit2 = 'tone' 값이 .5를 넘는 곳의 (밝은 색, 그늘 색). layers = (값 이름, 잡음 크기, 잡음 세기, 문턱, 밝은 색, 그늘 색)을 차례로 덧칠
    m = bpy.data.materials.new(n); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
    def mix(f, a, b):
        x = N('ShaderNodeMix'); x.data_type = 'RGBA'; L(f, x.inputs[0])
        for i, c in ((6, a), (7, b)):
            if isinstance(c, str): x.inputs[i].default_value = (*rgb(c), 1)
            else: L(c, x.inputs[i])
        return x.outputs[2]
    def step(v, t): g = N('ShaderNodeMath'); g.operation = 'GREATER_THAN'; L(v, g.inputs[0]); g.inputs[1].default_value = t; return g.outputs[0]
    d = N('ShaderNodeBsdfDiffuse'); d.inputs[0].default_value = (1, 1, 1, 1); s = N('ShaderNodeShaderToRGB'); L(d.outputs[0], s.inputs[0])
    b = N('ShaderNodeRGBToBW'); L(s.outputs[0], b.inputs[0]); f = step(b.outputs[0], edge); c = mix(f, shade, lit)
    if lit2: at = N('ShaderNodeAttribute'); at.attribute_name = 'tone'; c = mix(step(at.outputs['Fac'], .5), c, mix(f, lit2[1], lit2[0]))
    for name, ns, amt, th, a, b_ in layers:
        no = N('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = ns; no.inputs['Detail'].default_value = 1; tc = N('ShaderNodeTexCoord'); L(tc.outputs['Object'], no.inputs['Vector'])
        ad = N('ShaderNodeMath'); ad.operation = 'MULTIPLY_ADD'; L(no.outputs[0], ad.inputs[0]); ad.inputs[1].default_value = amt; ad.inputs[2].default_value = 0
        if name: at = N('ShaderNodeAttribute'); at.attribute_name = name; L(at.outputs['Fac'], ad.inputs[2])
        c = mix(step(ad.outputs[0], th), c, mix(f, b_, a))
    e = N('ShaderNodeEmission'); L(c, e.inputs[0]); o = N('ShaderNodeOutputMaterial'); L(e.outputs[0], o.inputs[0]); return m
def plain(n, c): return toon(n, c, c)
INK = plain('Ink', '38190F'); INK.use_backface_culling = True   # 갈색 외곽선 (게임 값 0.22, 0.11, 0.07)

def ink(o, w=.0021, m=None):   # 외곽선: 조금 부풀려 뒤집은 껍데기. 게임에서는 셰이더가 그리므로 내보낼 때는 뺀다
    if o.modifiers: bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    else: me = o.data.copy()
    bm = bmesh.new(); bm.from_mesh(me); bm.normal_update()
    for v, n in [(v, v.normal.copy()) for v in bm.verts]: v.co += n*w
    bmesh.ops.reverse_faces(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.materials.clear(); me.materials.append(m or INK)
    for p in me.polygons: p.material_index = 0
    q = bpy.data.objects.new('Ink', me); col.objects.link(q); q.parent = o; q.visible_shadow = False; return o
def flat(n, pts, z, m, p): return meshobj(n, [(*q[:2], q[2] if len(q) > 2 else z) for q in pts], [tuple(range(len(pts)))], m, p, False)
def sp(v, e): return math.copysign(abs(v)**e, v)
def crescent(r, a0, a1, w, k=9):   # 끝이 뾰족한 하이라이트
    t = [i/(k-1) for i in range(k)]; at = lambda q, rr: (math.cos(a0+(a1-a0)*q)*rr, math.sin(a0+(a1-a0)*q)*rr)
    return [at(q, r+w*math.sin(math.pi*q)) for q in t]+[at(q, r-w*math.sin(math.pi*q)*.6) for q in t[::-1]]
def piece(n, p, loc, rot): e = layer(p, n); e.location = loc; e.rotation_mode = 'ZYX'; e.rotation_euler = rot; return e

# --- 토마토: 도톰한 조각 + 씨방 5개 + 노란 씨
SKIN = toon('TomSkin', 'E8351F', 'B31D14'); FLESH = toon('TomFlesh', 'F2583F', 'C9301F'); GEL = toon('TomGel', 'BE2415', '97180F'); CORE = toon('TomCore', 'FA8A68', 'D9553C'); SEED = toon('TomSeed', 'F6C04A', 'CF8A2C'); WHITE = plain('Glint', 'FFF6EA')
def tomato_c(p, loc, rot, r=.052, v=0):
    e = piece('Tomato', p, loc, rot); h = .017; rnd = random.Random(v)
    ink(lathe('TomSkin', [(r*.93, 0), (r, .004), (r, h-.004), (r*.955, h)], (0, 0, 0), SKIN, e, 32))
    flat('TomFlesh', [(math.cos(k*math.pi/18)*r*.925, math.sin(k*math.pi/18)*r*.925) for k in range(36)], h+.0004, FLESH, e)
    flat('TomCore', [(math.cos(k*math.pi/20)*r*(.24 if k % 8 else .33), math.sin(k*math.pi/20)*r*(.24 if k % 8 else .33)) for k in range(40)], h+.0008, CORE, e)
    for i in range(5):
        c = (i+.5)*2*math.pi/5+rnd.uniform(-.06, .06); w = .53*rnd.uniform(.95, 1.04)
        pol = lambda a, q: (math.cos(a)*r*q, math.sin(a)*r*q)
        flat('TomGel', [pol(c+w*sp(math.cos(t), .55)*(.86+.18*math.sin(t)), .56+.285*sp(math.sin(t), .55)) for t in (k*math.pi/16 for k in range(32))], h+.0012, GEL, e)
        for da, q in ((-.36, .70), (-.13, .755), (.12, .75), (.35, .69), (.24, .47)):
            x, y = pol(c+da, q); a = c+da*.6; sl, sw = .0046, .0021
            flat('TomSeed', [(x+math.cos(a)*sl*math.cos(t)-math.sin(a)*sw*math.sin(t), y+math.sin(a)*sl*math.cos(t)+math.cos(a)*sw*math.sin(t)) for t in (k*math.pi/4 for k in range(8))], h+.0016, SEED, e)
    flat('Glint', crescent(r*.885, math.radians(108)-rot[2], math.radians(152)-rot[2], .0021), h+.0020, WHITE, e); return e
def bin_tomato(p):
    for i, (x, y, z, r, s) in enumerate([(.000, .010, -.075, .9, .056), (-.036, .036, -.056, .3, .054), (.038, .034, -.042, 1.1, .054), (.036, -.034, -.028, .7, .054), (-.032, -.030, -.013, 1.5, .057)]): tomato_c(p, (x, y, z), (.10, -.05 if x < 0 else .06, r), s, i)

# --- 양상추: 주름진 잎. 가운데 굵은 심과 갈라지는 잎맥
LEAF = toon('Leaf', '97D233', '5DA524', edge=.60); LEAF2 = toon('LeafBack', '76B92B', '43871D', edge=.60); VEIN = toon('LeafVein', 'DDF09A', 'A9CE5C', edge=.70)
def leaf_c(p, loc, rot, s=1, v=0, m=None):
    e = piece('Lettuce', p, loc, rot); n, S = 96, (0, .30, .60, .82, 1); ph = v*1.7
    def at(a, q):   # a: 각도(-90도 = 밑동), q: 가운데 0 ~ 가장자리 1
        up = math.sin(a); wide = .056*(1-.46*max(0, -up)**1.5); long = .066 if up > 0 else .072
        R = 1+q**4*(1-.8*max(0, -up)**4)*(.080*math.sin(7*a+ph)+.060*math.sin(16*a+ph*2))
        z = .008*q*q+(1-.8*max(0, -up)**4)*(.0050*q**3*math.sin(7*a+ph+.9)+.0040*q**4*math.sin(16*a+ph*2+.6))+.0020*q*math.sin(3*a+ph)
        return (math.cos(a)*wide*R*q*s, math.sin(a)*long*R*q*s, z*s)
    top = [at(0, 0)]+[at(2*math.pi*k/n, q) for q in S[1:] for k in range(n)]; M = len(top); vs = top+[(x, y, z-.0030) for x, y, z in top]; J = len(S)-1
    fs = [(0, 1+k, 1+(k+1) % n) for k in range(n)]+[(1+j*n+k, 1+(j+1)*n+k, 1+(j+1)*n+(k+1) % n, 1+j*n+(k+1) % n) for j in range(J-1) for k in range(n)]
    b = 1+(J-1)*n; fs += [(b+k, b+k+M, b+(k+1) % n+M, b+(k+1) % n) for k in range(n)]+[(b+k+M, b-n+k+M, b-n+(k+1) % n+M, b+(k+1) % n+M) for k in range(n)]   # 아랫면은 안 보이므로 가장자리 한 줄만 만들어 외곽선을 만든다
    ink(meshobj('Leaf', vs, fs, m or LEAF, e))
    def strip(pts, w0, w1):   # 잎 위에 얹은 납작한 잎맥
        q = [at(*(u+(v_-u)*j/4 for u, v_ in zip(pts[i], pts[i+1]))) for i in range(len(pts)-1) for j in range(4)]+[at(*pts[-1])]; K = len(q)-1; l, r = [], []
        for i, c in enumerate(q):
            d = Vector(q[min(K, i+1)])-Vector(q[max(0, i-1)]); d.z = 0; d.normalize(); w = (w0+(w1-w0)*i/K)*s
            l.append((c[0]-d.y*w, c[1]+d.x*w, c[2]+.0016)); r.append((c[0]+d.y*w, c[1]-d.x*w, c[2]+.0016))
        meshobj('Vein', l+r, [(i+K+1, i+K+2, i+1, i) for i in range(K)], VEIN, e)
    dn, upa = -math.pi/2, math.pi/2
    strip([(dn, q) for q in (.97, .75, .5, .25, .02)], .0062, .0030); strip([(upa, q) for q in (0, .2, .4, .6, .8)], .0030, .0008)
    for sd in (-1, 1):
        for a, b_, c in (((dn, .45), (dn+sd*.75, .50), (dn+sd*1.05, .80)), ((dn, .12), (dn+sd*1.45, .38), (dn+sd*1.75, .80)), ((upa, .22), (upa-sd*.55, .50), (upa-sd*.62, .82))): strip([a, b_, c], .0017, .0006)
    for a, q0, q1 in ((.35, .62, .93), (1.05, .70, .92), (2.15, .66, .94), (2.75, .74, .90), (3.55, .60, .90), (5.75, .62, .88)): pen(e, [tuple(c+(.0014 if i == 2 else 0) for i, c in enumerate(at(a+v*.4+.10*math.sin(q*6), q))) for q in (q0+(q1-q0)*k/8 for k in range(9))], '5DA524', .0011)
    return e
def bin_lettuce(p):
    for i, (x, y, z, r, s, tx, ty) in enumerate([(.000, .006, -.058, .10, 1.0, .05, 0), (.034, .024, -.042, -.35, .96, .08, .06), (-.036, .028, -.038, .40, .96, .08, -.06), (.032, -.014, -.022, -.42, 1.0, .05, .04), (-.030, -.010, -.006, .30, 1.06, .05, -.03)]): leaf_c(p, (x, y, z), (tx, ty, r), s, i, LEAF2 if i == 0 else None)

# --- 스위트 칠리: 통을 채운 둥근 소용돌이 + 고추 조각 + 하이라이트
CHI = toon('Chilli', 'DE3A12', 'B32409', ('BE2A0C', '981B08'), .60); FLAKE = toon('ChiFlake', 'A3130B', '7E0D08'); FLAKE2 = toon('ChiSeed', 'F58A2C', 'CF5F17')
def sauce(n, p, m, turns=2.6, H=.042, base=-.046, groove=1, lump=0):
    R = lambda a: .0915/((abs(math.cos(a))**3.4+abs(math.sin(a))**3.4)**(1/3.4)); phase = lambda a, q: a+2*math.pi*turns*q*(1-(1-q)*(1-R(a)/.104))
    def at(a, q, up=0): f = min(1, q*5)*min(1, (1-q)*6); return (math.cos(a)*R(a)*q, math.sin(a)*R(a)*.98*q, base+H*(1-q**3.2)+.0055*groove*f*math.cos(phase(a, q))+lump*min(1, (1-q)*5)*min(1, q*2.2)**2*(math.sin(3*a+1+q*4)+.7*math.sin(5*a-q*7))+up)
    n_, J = 60, 26; vs = [at(0, 0)]+[at(2*math.pi*k/n_, j/J) for j in range(1, J+1) for k in range(n_)]
    fs = [(0, 1+k, 1+(k+1) % n_) for k in range(n_)]+[(1+j*n_+k, 1+(j+1)*n_+k, 1+(j+1)*n_+(k+1) % n_, 1+j*n_+(k+1) % n_) for j in range(J-1) for k in range(n_)]
    b = len(vs)-n_; vs += [(x*.97, y*.97, z-.030) for x, y, z in vs[b:]]; fs += [(b+k, b+n_+k, b+n_+(k+1) % n_, b+(k+1) % n_) for k in range(n_)]   # 옆면: 외곽선이 생기게 아래로 이어 준다
    o = meshobj(n, vs, fs, m, p); t = o.data.attributes.new('tone', 'FLOAT', 'POINT')
    t.data.foreach_set('value', [0]+[0 if not groove else .5+.5*(-math.cos(phase(2*math.pi*k/n_, j/J))-.72+max(0, .25-j/J)*3*-1)*min(1, (J-j)/3) for j in range(1, J+1) for k in range(n_)]+[0]*n_); ink(o); return at, phase
def glint_on(at, a0, a1, q0, turns, w, p):   # 소용돌이 능선을 따라가는 하이라이트
    k = 9; P = [(a0+(a1-a0)*i/(k-1), q0-(a1-a0)*i/(k-1)/(2*math.pi*turns), w*math.sin(math.pi*i/(k-1))) for i in range(k)]
    flat('Glint', [at(a, q+d, .0012) for a, q, d in P]+[at(a, q-d, .0012) for a, q, d in P[::-1]], 0, WHITE, p)
def bin_chilli(p):
    at, ph = sauce('SweetChilli', p, CHI); rnd = random.Random(4)
    pen_sauce(at, ph, SPANS, 'A3230A', p)
    for a0, a1, k in ((108, 160, 2), (150, 200, 1), (285, 318, 3)): a = math.radians(a0); glint_on(at, a, math.radians(a1), (k-a/(2*math.pi))/2.6, 2.6, .017, p)
    for i in range(20):
        a, q = i*2.4+.5, .16+.70*math.sqrt((i+.5)/20); o = blob('ChiFlake', (.0056, .0042, .0022) if i % 3 else (.0036, .0028, .0018), at(a, q, .0008), FLAKE if i % 3 else FLAKE2, p, 1); o.rotation_euler = (0, 0, rnd.uniform(0, 3))

# --- 공통: 납작한 도형 여러 겹
TAU = 2*math.pi
def ngon(fn, k=28): return [fn(TAU*i/k) for i in range(k)]
def polar(r, a): return (math.cos(a)*r, math.sin(a)*r)
def drop(x, y, a, l, w, k=8): return [(x+math.cos(a)*l*math.cos(t)-math.sin(a)*w*math.sin(t), y+math.sin(a)*l*math.cos(t)+math.cos(a)*w*math.sin(t)) for t in (TAU*i/k for i in range(k))]
def plate(n, pts, h, side, top, p):   # 두께가 있는 납작한 조각 (옆면 색, 윗면 색)
    M = len(pts); o = meshobj(n, [(x, y, 0) for x, y in pts]+[(x, y, h) for x, y in pts], [(j, (j+1) % M, (j+1) % M+M, j+M) for j in range(M)]+[tuple(range(M, 2*M))], [side, top], p)
    o.data.polygons[M].material_index = 1; o.data.set_sharp_from_angle(angle=math.radians(50)); return ink(o)
def band(n, out, inn, h, skin, face, inner, p, bev=.0028, k=36):   # 고리: 껍질 / 윗면 / 안쪽 벽. out, inn = 각도 → 반지름
    loops = [[(*polar(f(TAU*i/k)-d, TAU*i/k), z) for i in range(k)] for f, d, z in ((out, 0, 0), (out, 0, h*.72), (out, bev, h), (inn, 0, h), (inn, 0, 0))]
    o = meshobj(n, sum(loops, []), [(j*k+i, j*k+(i+1) % k, (j+1)*k+(i+1) % k, (j+1)*k+i) for j in range(4) for i in range(k)], [skin, face, inner], p)
    for q in o.data.polygons: q.material_index = (0, 0, 1, 2)[q.index//k]
    o.data.set_sharp_from_angle(angle=math.radians(40)); return ink(o)
def shine(r, z, e, rot, a0=112, a1=152, w=.0018): flat('Glint', crescent(r, math.radians(a0)-rot[2], math.radians(a1)-rot[2], w), z, WHITE, e)
def heap(fn, spots, p, tilt=.10):   # (x, y, z, 돌림) 자리마다 조각 하나
    for i, (x, y, z, r) in enumerate(spots): fn(p, (x, y, z), (tilt, -1.2*x, r), i)

# --- 오이
CSKIN = toon('CucSkin', '3C9130', '1F5E1F'); CFACE = toon('CucFace', 'DCEFA2', 'A9CB68'); CMID = toon('CucMid', 'C6E283', '95BC55'); CSEED = toon('CucSeed', 'F6FBD6', 'C9DD95')
def cucumber_c(p, loc, rot, v=0, r=.043):
    e = piece('Cucumber', p, loc, rot); h = .013; plate('CucSkin', ngon(lambda a: polar(r, a)), h, CSKIN, CSKIN, e); flat('CucFace', ngon(lambda a: polar(r*.89, a)), h+.0004, CFACE, e)
    flat('CucMid', ngon(lambda a: polar(r*(.50+.045*math.cos(3*a)), a)), h+.0008, CMID, e)
    for k in range(6): a = TAU*(k+.5)/6+.1*math.sin(k*3+v); flat('CucSeed', drop(*polar(r*.32, a), a, r*.135, r*.062), h+.0012, CSEED, e)
    shine(r*.80, h+.0012, e, rot); return e
def bin_cucumber(p): heap(cucumber_c, [(.004, .0, -.080, 0), (-.046, .046, -.060, .4), (.004, .050, -.052, 1.2), (.049, .044, -.046, .2), (.046, -.012, -.034, .9), (-.040, -.004, -.030, .5), (.030, -.047, -.018, .3), (-.036, -.046, -.012, 1.4)], p)

# --- 양파
OSKIN = toon('OniSkin', 'A54AA6', '6F2A78'); OFACE = toon('OniFace', 'FBF2FA', 'CDB2D6'); OIN = toon('OniIn', 'D9BEE0', 'A583B4'); OLINE = toon('OniLine', 'DDB9E2', 'B08ABD')
def onion_c(p, loc, rot, v=0, r=.046):
    r *= (1, .90, 1.04, .82)[v % 4]; e = piece('Onion', p, loc, rot); w = lambda a: 1+.025*math.cos(2*a+v); h = .011; band('OnionRing', lambda a: r*w(a), lambda a: (r-.0145)*w(a), h, OSKIN, OFACE, OIN, e)
    L_ = 36; q = [(*polar((r-d)*w(TAU*i/L_), TAU*i/L_), h+.0004) for d in (.0076, .0092) for i in range(L_)]; meshobj('OnionLine', q, [(i, (i+1) % L_, (i+1) % L_+L_, i+L_) for i in range(L_)][::1], OLINE, e, False); return e
def bin_onion(p): heap(onion_c, [(-.040, .0, -.092, .2), (.040, .004, -.090, .2), (.0, -.046, -.086, .6), (.0, .010, -.078, 0), (.0, .052, -.074, .4), (-.040, .040, -.066, .4), (.040, .042, -.060, 1), (.044, -.034, -.050, 2), (-.044, -.036, -.044, .3), (.004, .036, -.032, 1.5), (-.030, -.006, -.020, .8), (.026, -.026, -.010, 2.2)], p, .14)

# --- 피망: 세 갈래로 오목한 고리, 만나는 곳에 연한 속살
GSKIN = toon('PepSkin', '2A7F24', '154F18'); GFACE = toon('PepFace', '62AE33', '35791F'); GIN = toon('PepIn', '3F8C28', '205C1A'); GPITH = toon('PepPith', 'E0F0A8', 'A9CB68')
def pepper_c(p, loc, rot, v=0, r=.053):
    e = piece('GreenPepper', p, loc, rot); h = .014; n_ = lambda a: max(0, math.cos(1.5*a))**10+max(0, -math.cos(1.5*a))**10; out = lambda a: r*(1-.20*n_(a)+.02*math.sin(a+v)); inn = lambda a: out(a)-.0165-.0050*n_(a)
    band('PepperRing', out, inn, h, GSKIN, GFACE, GIN, e, k=42)
    for k in range(3):
        a = TAU*k/3; R = inn(a); flat('PepPith', [polar(R+.0070, a-.10), polar(R+.0070, a+.10), polar(R+.0010, a+.20), polar(R-.0050, a+.07), polar(R-.0050, a-.07), polar(R+.0010, a-.20)][::1], h+.0004, GPITH, e)
    return e
def bin_pepper(p): heap(pepper_c, [(-.030, -.012, -.092, .2), (.034, .004, -.086, 1.0), (.0, .044, -.074, .1), (.0, -.040, -.068, .8), (-.036, .034, -.054, .5), (.038, .034, -.044, 1.4), (.036, -.032, -.028, .1), (-.032, -.030, -.014, .9)], p, .12)

# --- 피클: 물결 모양 가장자리와 줄무늬
PSKIN = toon('PicSkin', '8C8E22', '5E6114'); PFACE = toon('PicFace', 'D2C63F', '9F9A28'); PLINE = toon('PicLine', 'A9A42B', '7F7D1C')
def pickle_c(p, loc, rot, v=0, r=.038):
    e = piece('Pickle', p, loc, rot); h = .013; edge = lambda a, q=1: polar(r*q*(1+.030*math.sin(18*a)), a); plate('PickleSkin', ngon(edge, 72), h, PSKIN, PSKIN, e); flat('PickleFace', ngon(lambda a: edge(a, .92), 72), h+.0004, PFACE, e)
    for k in range(5):
        y = r*.335*(k-2); c = lambda d: math.sqrt((r*.86)**2-(y+d)**2); w = r*.060; N_ = 6
        up = [(-c(w)+2*c(w)*i/N_, y+w+.0007*math.sin(i*2+k)) for i in range(N_+1)]; dn = [(-c(-w)+2*c(-w)*i/N_, y-w+.0007*math.sin(i*2+k)) for i in range(N_+1)]; flat('PickleLine', dn+up[::-1], h+.0008, PLINE, e)
    return e
def bin_pickle(p): heap(pickle_c, [(.0, .0, -.080, .3), (-.052, .050, -.062, .5), (.0, .054, -.056, .9), (.052, .048, -.050, .2), (-.026, .014, -.036, .6), (.040, .004, -.032, 1.1), (-.048, -.036, -.020, .4), (.004, -.040, -.014, .8), (.052, -.046, -.018, .3)], p, .14)

# --- 올리브
VSKIN = toon('OliSkin', '2C2530', '151018'); VFACE = toon('OliFace', '463C48', '29222C'); VIN = toon('OliIn', '1D1620', '120C14')
def olive_c(p, loc, rot, v=0, r=.0265):
    e = piece('Olive', p, loc, rot); h = .015; band('OliveRing', lambda a: r, lambda a: r*.42, h, VSKIN, VFACE, VIN, e, .004, 24); flat('Glint', crescent(r*.74, math.radians(108)-rot[2], math.radians(158)-rot[2], .0013), h+.0005, OSHINE, e); return e
OSHINE = plain('OliShine', 'CFC4D6')
def bin_olive(p):
    rnd = random.Random(6); S = [(x*.045+(.022 if y % 2 else 0)-.066, y*.036-.056, -.066+.010*((x*2+y) % 4)) for y in range(4) for x in range(4)]
    heap(olive_c, [(x+rnd.uniform(-.004, .004), y+rnd.uniform(-.004, .004), z, 0) for x, y, z in S if abs(x) < .072]+[(-.026, -.010, -.016, 0), (.030, .016, -.012, 0), (.016, -.050, -.012, 0)], p, .20)

# --- 할라피뇨: 밝은 벽, 어두운 씨방 3개, 큼직한 씨
JSKIN = toon('JalSkin', '4FAE2B', '2A7420'); JFACE = toon('JalFace', '9BD64A', '62A52E'); JHOLE = toon('JalHole', '2E7A22', '1C5418'); JPITH = toon('JalPith', 'E6F4B0', 'B3D274'); JSEED = toon('JalSeed', 'FFF3C4', 'D8C384')
def jalapeno_c(p, loc, rot, v=0, r=.037):
    e = piece('Jalapeno', p, loc, rot); h = .013; plate('JalSkin', ngon(lambda a: polar(r, a), 26), h, JSKIN, JSKIN, e); flat('JalFace', ngon(lambda a: polar(r*.90, a), 26), h+.0004, JFACE, e); flat('JalPith', ngon(lambda a: polar(r*.30, a), 12), h+.0006, JPITH, e)
    for k in range(3):
        c = TAU*(k+.5)/3; flat('JalHole', [polar(r*(.46+.25*sp(math.sin(t), .6)), c+.80*sp(math.cos(t), .6)*(.88+.12*math.sin(t))) for t in (TAU*i/24 for i in range(24))], h+.0009, JHOLE, e)
        for d in (-.42, .30): flat('JalSeed', drop(*polar(r*.43, c+d), c+d*1.4, r*.150, r*.095), h+.0013, JSEED, e)
    return e
def bin_jalapeno(p): heap(jalapeno_c, [(.0, .0, -.080, .3), (-.052, .050, -.062, .5), (.0, .054, -.056, 1.3), (.052, .048, -.050, .2), (-.028, .012, -.036, .9), (.034, .008, -.030, 1.7), (-.048, -.042, -.020, .1), (.006, -.044, -.012, .8), (.054, -.044, -.018, 1.2)], p, .14)

# --- 아보카도: 초승달 조각. 가장자리 초록 → 안쪽 노랑
ASKIN = toon('AvoSkin', '4C8F28', '2C611A'); AEDGE = toon('AvoEdge', '9CCB3F', '6A9E2C'); AMID = toon('AvoMid', 'CFE06A', '9FB945'); AIN = toon('AvoIn', 'F5E78C', 'CDBB5C')
def avocado_c(p, loc, rot, v=0, s=1):
    e = piece('Avocado', p, loc, rot); h = .018; K = 18; rc = .060*s
    def shape(o0, i0, t0=0): T = [t0+(1-2*t0)*i/K for i in range(K+1)]; ang = lambda t: math.radians(28+124*t); w = lambda t: (.0070+.0150*math.sin(math.pi*t)**.8)*s; return [(x, y-.046*s) for x, y in [polar(rc+w(t)*o0, ang(t)) for t in T]+[polar(rc-w(t)*i0, ang(t)) for t in T[::-1]]]
    plate('AvoBody', shape(1, 1), h, ASKIN, AEDGE, e); flat('AvoMid', shape(.62, 1, .004), h+.0004, AMID, e); flat('AvoIn', shape(.28, 1, .008), h+.0008, AIN, e); return e
def bin_avocado(p): heap(avocado_c, [(.040, -.040, -.092, .8), (-.004, -.050, -.094, .8), (-.046, .020, -.088, .9), (.036, .044, -.082, .7), (-.030, .044, -.070, .75), (-.018, .018, -.056, .85), (.004, .000, -.042, .75), (.026, -.018, -.028, .85), (.044, -.038, -.014, .75), (-.040, -.036, -.030, .95)], p, .10)

# --- 마요네즈, 허니 머스타드
MAY = toon('MayoToon', 'FFF7E2', 'E3CDA2', ('F1E0BC', 'D6BD8E'), .60); HON = toon('HoneyToon', 'F7C02E', 'CF8B14', ('E3A31C', 'BC780F'), .60); MSEED = toon('MusSeed', '9A5E16', '74430E')
def bin_mayo(p):
    at, ph = sauce('Mayo', p, MAY, 2.2)
    pen_sauce(at, ph, SPANS, 'D6BD8E', p)
    for a0, a1, k in ((108, 160, 2), (285, 312, 2)): a = math.radians(a0); glint_on(at, a, math.radians(a1), (k-a/TAU)/2.2, 2.2, .017, p)
def bin_honey(p):
    at, ph = sauce('HoneyMustard', p, HON, 2.4)
    pen_sauce(at, ph, SPANS, 'C78612', p)
    for a0, a1, k in ((108, 158, 2), (150, 195, 1), (285, 314, 3)): a = math.radians(a0); glint_on(at, a, math.radians(a1), (k-a/TAU)/2.4, 2.4, .017, p)
    for i in range(15): a, q = i*2.4+1.1, .15+.72*math.sqrt((i+.5)/15); blob('MusSeed', (.0030, .0030, .0020), at(a, q, .0006), MSEED, p, 1)

# --- 바게트: 모양은 baguette.py 그대로(half, hinge), 색만 두 단 명암으로
def loaf(n, lit, shade, brown, brownS, cut, cutS, line, crumb, crumbS, hole, toasted, tan=None):
    crust = [('edge', 9, .55, .78 if toasted else 1.02, brown, brownS), ('cut', 1, 0, .16, line, line), ('cut', 1, 0, .42, cut, cutS)]
    inner = [('edge', 14, 1.0, .72, tan, crumbS)] if toasted else []
    if toasted: inner = [(None, 24, 1, .60, tan, crumbS)]
    return toon(n+'Crust', lit, shade, edge=.50, layers=crust), toon(n+'Crumb', crumb, crumbS, edge=.50, layers=inner+[(None, 95, 1, .675, hole, hole)])
LOAF = {('white', 0): loaf('White', 'E9A64C', 'BE7430', 'D48A38', 'A96426', 'FBE0A6', 'E2B774', 'A9642A', 'FFEFC6', 'E4C48C', 'EBCB90', 0),
        ('white', 1): loaf('WhiteT', 'DC8F38', 'AB5F22', 'B56426', '874317', 'F9D592', 'D9A45C', '8C4A1C', 'FFE7B0', 'DDB06C', 'D89E52', 1, 'FAD48C'),
        ('wheat', 0): loaf('Wheat', 'B97A42', '8C5429', 'A3652F', '7A4621', 'EBCB98', 'C49C66', '74421F', 'EBCDA0', 'C39D6B', 'A87844', 0),
        ('wheat', 1): loaf('WheatT', 'B06F36', '824A21', '945425', '683718', 'E3BA7E', 'B98B52', '5F3014', 'E6C08A', 'B98D55', '94602F', 1, 'DBAA6C')}
OATM = toon('OatToon', 'F7E7C0', 'D3B987', edge=.4)
CREASE = {'white': plain('CreaseW', 'E4C48C'), 'wheat': plain('CreaseB', 'B98D5E')}
PENB = {('white', 0): ('BE7430', 'E4C48C'), ('white', 1): ('AB5F22', 'DDB06C'), ('wheat', 0): ('8C5429', 'C39D6B'), ('wheat', 1): ('824A21', 'B98D55')}   # 펜 선 옆 그늘 색 (겉면, 자른 면)
def baguette_c(root, kind, cooked, shut=False):   # 위 빵과 아래 빵이 뒤쪽 모서리에서 바로 맞닿는다. 잇는 띠는 없다 (2026-12-24 사용자 결정)
    global CRUST, CRUST_T, OAT; mats = list(LOAF[kind, int(cooked)]); CRUST = CRUST_T = mats[0]; OAT = OATM
    b = layer(root, 'BottomHalf'); o = half('BreadBottom', False, b, mats); o.location = (0, 0, BH); ink(o, .0026)
    t = layer(root, 'TopHalf'); q = half('BreadTop', True, t, mats); q.rotation_euler = (math.pi, 0, 0); ink(q, .0026)
    if not shut: flat('Crease', [(.150*math.cos(a), HW-JOIN*.5+.0016*math.sin(a), BH+.0009) for a in (TAU*i/24 for i in range(24))], 0, CREASE[kind], b)   # 접힌 자리의 옅은 주름
    sh, cs = PENB[kind, int(cooked)]; pen_bread(o, False, sh, cs); pen_bread(q, True, sh, cs)
    if kind == 'wheat': oats(q)
    (x, y, z), t.rotation_euler = pose(WEDGE, BH+.082) if shut else pose(TILT, BH); t.location = (x, y-(.004 if shut else JOIN), z); return b, t
TILT, JOIN = math.radians(17), .007   # 펼쳤을 때 위 빵이 앞을 보게 기운 각도, 두 빵이 겹치는 폭
def drizzle(p, m, z, x0, x1, y, amp, n=9, r=.0048):
    N_ = n*5; ink(tube('Drizzle', [(x0+(x1-x0)*i/N_, y-amp*math.cos(math.pi*i/5), z) for i in range(N_+1)], r, m, p))
def filling(b, squash=1):   # 통과 같은 조각을 그대로 올린다
    e = layer(b, 'Fill', BH); e.scale = (1, 1, squash); T_ = .10
    for i in range(7): leaf_c(e, (-.225+.075*i, -.045+.010*(i % 2), .010+.004*(i % 2)), (T_, 0, math.pi+.25*math.sin(i*2)), .86, i, LEAF2 if i % 2 else None)
    for i in range(6): tomato_c(e, (-.215+.086*i, -.046, .024+.003*(i % 2)), (T_, .10, i*.8), .043, i)
    for i in range(6): cucumber_c(e, (-.180+.080*i, .014, .034+.003*(i % 2)), (T_, -.10, i), i, .037)
    for i in range(4): onion_c(e, (-.170+.115*i, -.030, .046), (T_, .06, i), i, .040)
    for i in range(3): avocado_c(e, (-.120+.125*i, -.018, .056), (T_, 0, .3-.3*i), i, .82)
    for i in range(7): olive_c(e, (-.225+.075*i, -.058+.055*(i % 2), .062), (T_+.05, 0, 0), i, .019)
    drizzle(e, MAY2, .080, -.235, .235, -.024, .030)
MAY2 = toon('MayoLine', 'FFF7E2', 'E3CDA2')

# --- 고기와 치즈 (모양은 2026-12-21에 고른 안을 따른다: 닭고기 그릴 줄, 로스트비프 접힌 장, 모차렐라 둥근 장)
def wavy(r, ry, v, amt=.03, f=5): return lambda a, q=1: (math.cos(a)*r*q*(1+amt*math.sin(f*a+v)+amt*.5*math.sin((2*f+1)*a+v*2)), math.sin(a)*ry*q*(1+amt*math.sin(f*a+v)+amt*.5*math.sin((2*f+1)*a+v*2)))
def slab2(n, fn, h, skin, face, p, inset=.91, k=36): plate(n, ngon(fn, k), h, skin, skin, p); flat(n+'Face', ngon(lambda a: fn(a, inset), k), h+.0004, face, p)
def vein(n, r0, a0, a1, w, z, m, p, c=(0, 0)): flat(n, [(x+c[0], y+c[1]) for x, y in crescent(r0, a0, a1, w)], z, m, p)
# 햄: 반으로 접은 분홍 장. 둥근 쪽이 +y
HAMS = toon('HamSkin', 'DC6A72', 'A8434F'); HAMF = toon('HamFace', 'FBB0AE', 'E08388'); HAML = toon('HamFat', 'FFD6CE', 'EBA6A4')
def ham_c(p, loc, rot, v=0, r=.074):
    e = piece('Ham', p, loc, rot); h = .010
    for k in (0, 1):
        rr = r*(1-.10*k); half_ = lambda q: [(math.cos(a)*rr*q*(1+.022*math.sin(6*a+v+k)), -.030+(1-q)*rr*.45+math.sin(a)*rr*1.10*q*(1+.022*math.sin(6*a+v+k))) for a in (math.pi*i/20 for i in range(21))]+[(-rr*q*.55, -.0355+(1-q)*rr*.45), (rr*q*.55, -.0355+(1-q)*rr*.45)]
        s = layer(e, 'Leaf', h*1.05*k); s.rotation_euler = (0, 0, .06*k); plate('HamLeaf', half_(1), h, HAMS, HAMS, s); flat('HamFace', half_(.92), h+.0004, HAMF, s)
    vein('HamFat', r*.52, .5+.2*v % .5, 1.35, .0022, h+.0010, HAML, s, (0, -.022)); vein('HamFat', r*.30, 1.5, 2.5, .0018, h+.0010, HAML, s, (0, -.022)); vein('HamFat', r*.66, 1.9, 2.45, .0016, h+.0010, HAML, s, (0, -.022)); return e
def bin_ham(p): heap(ham_c, [(.0, .022, -.092, 0), (-.030, .030, -.076, .30), (.034, .020, -.056, -.35), (-.026, -.012, -.036, .22), (.018, -.040, -.014, -.12)], p, .10)
# 칠면조: 타원 장, 노릇한 가장자리
TURS = toon('TurSkin', 'BF7A40', '8A5028'); TURF = toon('TurFace', 'FADCC6', 'DFB298'); TURL = toon('TurLine', 'F0C4A6', 'D09C80')
def turkey_c(p, loc, rot, v=0, r=.064):
    e = piece('Turkey', p, loc, rot); h = .011; slab2('Turkey', wavy(r, r*.86, v, .018, 3), h, TURS, TURF, e)
    for q, a, b in ((.62, .3, 1.7), (.40, 2.0, 3.5), (.66, 3.6, 4.7), (.30, 5.0, 6.1)): vein('TurLine', r*q, a+v*.3, b+v*.3, .0019, h+.0008, TURL, e)
    return e
def bin_turkey(p): heap(turkey_c, [(.0, .0, -.092, 0), (-.026, .030, -.076, .3), (.026, .026, -.058, -.4), (-.022, -.012, -.040, .5), (.020, -.026, -.020, -.2)], p, .12)
# 로스트비프: 접힌 장. 진한 갈색 겉면, 가운데가 붉다
RBS = toon('BeefSkin', '6E3A26', '472114'); RBF = toon('BeefFace', 'B9605A', '8C403E'); RBP = toon('BeefPink', 'D9807A', 'AE5653'); RBL = toon('BeefFat', 'F0B7A6', 'C98678')
def beef_c(p, loc, rot, v=0, r=.070):
    e = piece('RoastBeef', p, loc, rot); h = .009; slab2('Beef', wavy(r, r*.62, v, .045, 4), h, RBS, RBF, e, .90); fn = wavy(r, r*.62, v+.7, .05, 3); flat('BeefPink', ngon(lambda a: fn(a, .64), 28), h+.0008, RBP, e)
    s = layer(e, 'Fold', h); f2 = wavy(r*.90, r*.36, v+2, .05, 4); s.location = (.004, -r*.20, h); s.rotation_euler = (.10, 0, .08); slab2('BeefFold', f2, h*.9, RBS, RBF, s, .86); fn2 = wavy(r*.90, r*.36, v+3, .05, 3); flat('BeefPink', ngon(lambda a: fn2(a, .55), 24), h*.9+.0008, RBP, s)
    for x, y, a, l in ((-.030, .001, .3, .010), (.012, -.004, -.2, .012), (.036, .004, .4, .007)): flat('BeefFat', drop(x*r/.07, y, a, l, .0014), h*.9+.0012, RBL, s)
    return e
def bin_beef(p): heap(beef_c, [(.0, -.030, -.092, .1), (.006, .050, -.080, .15), (-.012, .024, -.060, -.18), (.012, -.012, -.038, .20), (-.006, -.046, -.016, -.10)], p, .14)
# 살라미, 페퍼로니
SALS = toon('SalSkin', '9C2B26', '6A1917'); SALF = toon('SalFace', 'D8584C', 'A73A34'); SALW = toon('SalFat', 'FBD9C8', 'D9A08F')
PEPS = toon('PepeSkin', '8C1F12', '5C120B'); PEPF = toon('PepeFace', 'CF3A20', '9C2413'); PEPD = toon('PepeDark', '9A2110', '6E150A'); PEPL = toon('PepeLight', 'F08A58', 'BE5A34')
def specks_c(n, r, k, s0, s1, z, m, e, v):
    rnd = random.Random(v*13+k)
    for i in range(k): a = i*2.4+v; q = r*math.sqrt((i+.6)/k); s = rnd.uniform(s0, s1); flat(n, drop(*polar(q, a), rnd.uniform(0, 3), s*1.35, s, 6), z, m, e)
def salami_c(p, loc, rot, v=0, r=.046):
    e = piece('Salami', p, loc, rot); h = .010; slab2('Salami', wavy(r, r, v, .010, 4), h, SALS, SALF, e, .92, 30); specks_c('SalFat', r*.82, 17, .0022, .0044, h+.0008, SALW, e, v); return e
def bin_salami(p): heap(salami_c, [(.0, .0, -.092, 0), (-.044, .042, -.074, .3), (.042, .044, -.068, .2), (-.042, .004, -.052, .5), (.044, .004, -.046, .9), (-.040, -.038, -.026, .1), (.042, -.038, -.020, .7)], p, .16)
def pepperoni_c(p, loc, rot, v=0, r=.034):
    e = piece('Pepperoni', p, loc, rot); h = .010; slab2('Pepperoni', lambda a, q=1: polar(r*q, a), h, PEPS, PEPF, e, .88, 24); specks_c('PepeDark', r*.72, 7, .0020, .0032, h+.0008, PEPD, e, v); specks_c('PepeLight', r*.66, 5, .0014, .0022, h+.0009, PEPL, e, v+2); shine(r*.78, h+.0012, e, rot, w=.0013); return e
def bin_pepperoni(p): heap(pepperoni_c, [(-.026, .020, -.092, 0), (.030, -.016, -.090, 0), (-.054, .054, -.074, .5), (.002, .056, -.068, .9), (.054, .050, -.064, .2), (-.036, .010, -.050, .6), (.022, .014, -.044, 1.1), (.060, -.006, -.052, .7), (-.054, -.042, -.030, .4), (.0, -.040, -.022, .8), (.052, -.050, -.026, .3)], p, .16)
# 베이컨: 물결치는 줄. 살코기와 비계 띠
BM = [toon('BacMeat', 'C03A28', '8A2219'), toon('BacFat', 'FBD3A6', 'D99B6E'), toon('BacMeat2', 'D9553B', 'A33527'), toon('BacEdge', '94281B', '651710')]
def bacon_c(p, loc, rot, v=0, l=.172, w=.044):
    e = piece('Bacon', p, loc, rot); K = 30; W = [0, .20, .34, .60, .74, 1]; M_ = [0, 1, 2, 1, 0]; J = len(W); t = .006; vs = []
    for i in range(K+1):
        y = -l/2+l*i/K; bx = .0045*math.sin(i*.62+v*2); z = .0052*math.sin(i*.78+v*1.3); vs += [(-w/2+w*q+bx+(.0022*math.sin(i*1.1+j*2+v) if 0 < j < J-1 else 0), y, z) for j, q in enumerate(W)]+[(-w/2+w*q+bx, y, z-t) for q in (0, 1)]
    S = J+2; fs = []; mi = []
    for i in range(K):
        a, b = i*S, (i+1)*S
        for j in range(J-1): fs.append((a+j, a+j+1, b+j+1, b+j)); mi.append(M_[j])
        fs += [(a+J, a, b, b+J), (a+J-1, a+J+1, b+J+1, b+J-1), (a+J+1, a+J, b+J, b+J+1)]; mi += [3, 3, 3]
    for b in (0, K*S): f = tuple(b+q for q in [J]+list(range(J))+[J+1]); fs.append(f if b else f[::-1]); mi.append(3)
    o = meshobj('Bacon', vs, fs, BM, e)
    for q, m in zip(o.data.polygons, mi): q.material_index = m
    o.data.set_sharp_from_angle(angle=math.radians(55)); ink(o); return e
def bin_bacon(p): heap(bacon_c, [(-.024, .0, -.086, .05), (.030, .0, -.082, -.04), (-.058, .0, -.056, .04), (-.004, .002, -.044, -.06), (.056, -.002, -.052, .05), (.026, .0, -.022, .10)], p, .0)
# 닭고기: 그릴 자국 줄
CHS = toon('ChiSkin', 'B9713A', '7F4722'); CHF = toon('ChiFace', 'F7D3A4', 'D8A368'); CHG = toon('ChiGrill', '6A3517', '4A220E')
def chicken_c(p, loc, rot, v=0, l=.128, w=.084):   # 물방울 모양 가슴살. 그릴 자국은 끝에서 끝까지 (가운데만 그으면 바게트로 보인다)
    e = piece('Chicken', p, loc, rot); h = .018; wid = lambda y: 1-.42*(y/(l/2)+.15)**2*(1 if y > -.15*l/2 else .55)-.16*y/(l/2)
    def fn(a, q=1): y = math.sin(a)*l/2; return (sp(math.cos(a), .9)*w/2*q*wid(y)*(1+.035*math.sin(3*a+v)), y*(1-(1-q)*w/l)+.003*math.sin(2*a+v))
    slab2('Chicken', fn, h, CHS, CHF, e, .90, 36)
    for k in range(4):
        y = -l*.30+l*.185*k; hw = lambda yy: .89*w/2*wid(yy)*math.sqrt(max(.05, 1-(yy/(l/2*.95))**2)); a, b = hw(y-.010), hw(y+.010)
        flat('ChiGrill', [(-a, y-.0125), (0, y-.0030), (b, y+.0070), (b*.98, y+.0125), (0, y+.0030), (-a*.98, y-.0070)], h+.0009, CHG, e)
    return e
def bin_chicken(p): heap(chicken_c, [(-.024, .0, -.092, .1), (.034, .006, -.086, -.1), (-.040, .024, -.066, .35), (.040, .022, -.050, -.30), (.0, -.022, -.024, .12)], p, .10)
# 치즈: 네모 장(아메리칸, 체더)과 둥근 장(모차렐라)
AMS = toon('AmeSide', 'E3A128', 'B3761A'); AMF = toon('AmeFace', 'FFD658', 'E5AA34'); CDS = toon('CheSide', 'D96F14', 'A34C0C'); CDF = toon('CheFace', 'FF9E33', 'DE7518'); CDL = toon('CheLine', 'EE8420', 'C8640F'); AML = plain('AmeShine', 'FFF3BC'); CDW = plain('CheShine', 'FFD9A0')
def square(s, c=.010): return [(sx*(s-c)+c*math.cos(a), sy*(s-c)+c*math.sin(a)) for sx, sy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)) for a in (math.radians(a0+30*i) for i in range(4))]
def american_c(p, loc, rot, v=0, s=.066, h=.009, side=None, face=None, sh=None):
    e = piece('Cheese', p, loc, rot); plate('CheeseSide', square(s), h, side or AMS, side or AMS, e); flat('CheeseFace', square(s*.955, .009), h+.0004, face or AMF, e); flat('Glint', [(-s*.80, s*.35), (-s*.74, s*.30), (-s*.74, s*.72), (-s*.32, s*.76), (-s*.36, s*.82), (-s*.80, s*.80)], h+.0008, sh or AML, e); return e
def cheddar_c(p, loc, rot, v=0, s=.064):
    e = american_c(p, loc, rot, v, s, .014, CDS, CDF, CDW)
    for x, y, a, l in ((.018, .014, .5, .011), (-.012, -.022, -.3, .009), (.030, -.030, .9, .007), (-.034, .004, 1.1, .006)): flat('CheLine', drop(x, y, a, l, .0016), .0148, CDL, e)
    return e
def bin_american(p): heap(american_c, [(.0, .010, -.090, .05), (.004, .014, -.076, -.12), (-.006, .008, -.060, .16), (.008, .000, -.044, -.20), (-.004, -.010, -.026, .10)], p, .14)
def bin_cheddar(p): heap(cheddar_c, [(.0, .010, -.090, .10), (-.004, .014, -.070, .42), (.004, .004, -.048, -.12), (.0, -.008, -.024, .22)], p, .14)
MZS = toon('MozSide', 'F1E9DA', 'C3BBB4'); MZF = toon('MozFace', 'FFFDF5', 'DDD8D2'); MZL = toon('MozLine', 'EDE6D8', 'CDC6BE')
def mozzarella_c(p, loc, rot, v=0, r=.047):
    e = piece('Mozzarella', p, loc, rot); h = .015; slab2('Mozzarella', wavy(r, r*.95, v, .012, 3), h, MZS, MZF, e, .92, 32)
    vein('MozLine', r*.62, 3.6+v, 5.2+v, .0022, h+.0008, MZL, e); vein('MozLine', r*.36, 1.0+v, 2.3+v, .0018, h+.0008, MZL, e); return e
def bin_mozzarella(p): heap(mozzarella_c, [(.0, .0, -.094, 0), (-.042, .040, -.074, .3), (.042, .042, -.064, .2), (-.040, -.002, -.048, .5), (.042, -.002, -.040, .9), (-.036, -.040, -.022, .1), (.042, -.042, -.014, .7)], p, .16)
# 참치마요·에그마요: 둥근 더미 위에 덩어리
def pile(n, p, base, bits, k, seed, chunk):
    at, _ = sauce(n, p, base, 1, .036, -.050, 0); rnd = random.Random(seed)
    for i in range(k):
        a, q = i*2.4+.3, .92*math.sqrt((i+.4)/k); s = rnd.uniform(.8, 1.2); x, y, z = at(a, q); o = chunk(p, s, bits[i % len(bits)]); o.location = (x*.96, y*.96, z-.001); o.rotation_euler = (-.5*q*math.sin(a)+rnd.uniform(-.2, .2), .5*q*math.cos(a), rnd.uniform(0, 6)); ink(o, .0014)
TUB = toon('TunaBase', 'F0CBB0', 'CC9C80'); TUN = [toon('Tuna1', 'F3D2B8', 'C99A7E'), toon('Tuna2', 'E0AA8C', 'B57E60'), toon('Tuna3', 'E8BC9E', 'BC8767')]
EGB = toon('EggBase', 'FFF0B8', 'E3C67E'); EGG = [toon('EggWhite', 'FFFDF2', 'D8D3C6'), toon('EggYolk', 'FFB02A', 'D98212'), toon('EggWhite2', 'FFF8E2', 'D6CBB0')]
def flake(p, s, m): return meshobj('Flake', [(math.cos(TAU*i/7)*.0165*s*q*(1+.12*math.sin(i*2.6)), math.sin(TAU*i/7)*.0105*s*q*(1+.10*math.sin(i*4.1)), z) for q, z in ((1, 0), (.95, .005), (.55, .0085)) for i in range(7)], [(j*7+i, j*7+(i+1) % 7, (j+1)*7+(i+1) % 7, (j+1)*7+i) for j in range(2) for i in range(7)]+[tuple(range(14, 21))], m, p)
def egg(p, s, m): return flake(p, s*(.62 if m is EGG[1] else 1.05), m)   # 삶은 달걀 조각: 흰자는 크게, 노른자는 작은 덩어리
def bin_tuna(p): pile('Tuna', p, TUB, TUN, 34, 3, flake)
def bin_eggmayo(p): pile('EggMayo', p, EGB, EGG, 26, 5, egg)
MEATS = [('Ham', bin_ham), ('Turkey', bin_turkey), ('Tuna', bin_tuna), ('Chicken', bin_chicken), ('American', bin_american), ('Cheddar', bin_cheddar), ('EggMayo', bin_eggmayo), ('Mozzarella', bin_mozzarella),
         ('Bacon', bin_bacon), ('Pepperoni', bin_pepperoni), ('Salami', bin_salami), ('RoastBeef', bin_beef)]
def triangle_c(p, loc, rot, side, face, s=.092, h=.007):   # 샌드위치에 올리는 치즈: 네모 장을 반으로 자른 세모
    e = piece('CheeseTri', p, loc, rot); P = lambda q: rounded([(-s*q, -s*.5*q), (s*q, -s*.5*q), (0, s*.62*q)], .008, 4, 1); plate('TriSide', P(1), h, side, side, e); flat('TriFace', P(.95), h+.0004, face, e); return e
def top_filling(t, kind):   # 위 빵(자른 면이 위로): 고기 → 치즈. 빵을 가득 채우고(2026-12-24 사용자 의견) 덮었을 때 앞이 되는 +y 가장자리만 살짝 넘긴다
    e = layer(t, 'TopFill', .002)
    if kind == 'white':
        for i in range(5): ham_c(e, (-.196+.098*i, .034, .003+.006*(i % 2)), (0, 0, (-.12, .08, -.05, .10, -.06)[i]), i, .072)
        for i in range(4): ham_c(e, (-.150+.100*i, -.034, .014+.006*(i % 2)), (0, 0, (.08, -.10, .06, -.08)[i]), i+5, .070)
        for i in range(4): triangle_c(e, (-.165+.110*i, .004, .032+.003*(i % 2)), (0, 0, (math.pi if i % 2 else 0)+.05), AMS, AMF, .104)
    else:
        for i in range(4): triangle_c(e, (-.165+.110*i, .004, .002+.003*(i % 2)), (0, 0, (math.pi if i % 2 else 0)+.05), CDS, CDF, .108)
        for i in range(3): bacon_c(e, (.012*(i-1), -.050+.054*i, .022+.002*i), (0, 0, math.pi/2+(.05, -.04, .03)[i]), i, .50, .046)
# --- 펜 선 (2026-12-24 사용자 결정, 아트 가이드 1.1절): 가운데가 굵고 양 끝이 가는 선 + 한쪽에만 붙는 그늘 한 단. 조각마다 2~4개만
PEN = plain('Pen', '24110A'); TONES = {}
def tone(c): return TONES.setdefault(c, plain('Tone'+c, c))
def strip3(pts, w0, w1, m, p, lift=0):   # 점들을 잇는 띠. 왼쪽 폭 w0, 오른쪽 폭 w1, 양 끝은 뾰족하게
    P = [Vector(q) for q in pts]; K = len(P)-1; l, r = [], []
    for i, c in enumerate(P):
        d = P[min(K, i+1)]-P[max(0, i-1)]; d.z = 0; d.normalize(); t = math.sin(math.pi*min(1, max(0, i/K)))**.75; n = Vector((-d.y, d.x, 0)); l.append(c+n*w0*t+Vector((0, 0, lift))); r.append(c-n*w1*t+Vector((0, 0, lift)))
    return meshobj('Pen', [tuple(q) for q in l+r], [(i+K+1, i+K+2, i+1, i) for i in range(K)], m, p, False)
def pen(p, pts, shade=None, w=.0013, side=1, up=.0004):
    if shade: strip3(pts, w*3.4 if side > 0 else 0, w*3.4 if side < 0 else 0, tone(shade), p)
    strip3(pts, w, w, PEN, p, up)
def line(a, b, bow=0, k=8, z=0): return [(a[0]+(b[0]-a[0])*i/k-(b[1]-a[1])*bow*math.sin(math.pi*i/k), a[1]+(b[1]-a[1])*i/k+(b[0]-a[0])*bow*math.sin(math.pi*i/k), z) for i in range(k+1)]
def arc(rf, a0, a1, z, k=8, c=(0, 0), sy=1): rf = rf if callable(rf) else (lambda a, r=rf: r); return [(c[0]+math.cos(a)*rf(a), c[1]+math.sin(a)*rf(a)*sy, z) for a in (a0+(a1-a0)*i/k for i in range(k+1))]
def penned(fn, add):   # 조각을 만든 뒤 펜 선을 얹는다
    def g(p, loc, rot, v=0, *a, **k): e = fn(p, loc, rot, v, *a, **k); add(e, v, k.get('r', a[0] if a else None)); return e
    return g
def arcs(shade, r0, z, spans, q=1, w=.0013, sy=1):
    def add(e, v, r):
        r = r or r0
        for k, (rr, a, b) in enumerate(spans): o = v*2.1; pen(e, arc(r*rr, a+o, b+o, z, sy=sy), shade, w*(1 if k == 0 else .85))
    return add
_tom = tomato_c
def tomato_c(p, loc, rot, r=.052, v=0):
    e = _tom(p, loc, rot, r, v)
    for k, (a, b, q) in enumerate(((3.7, 4.7, .885), (5.0, 5.35, .885), (.1, .45, .875))): pen(e, arc(r*q, a-rot[2]+.3*v, b-rot[2]+.3*v, .0186), 'C9301F', .0012, 1)
    for a in (.2, 2.7): a += v; pen(e, line(polar(r*.30, a), polar(r*.52, a), .1, z=.0190), None, .0008)
    return e
cucumber_c = penned(cucumber_c, arcs('A9CB68', .043, .0144, ((.80, 3.6, 4.5), (.80, 4.8, 5.1), (.56, .2, .8))))
onion_c = penned(onion_c, lambda e, v, r: [pen(e, arc(lambda a: ((r or .046)*(1, .90, 1.04, .82)[v % 4]-.0112)*(1+.025*math.cos(2*a+v)), a+v*1.3, b+v*1.3, .0118), 'C9A6D3', .0009) for a, b in ((3.4, 4.5), (4.9, 5.3), (1.0, 1.5))])
def _pep(e, v, r):
    n_ = lambda a: max(0, math.cos(1.5*a))**10+max(0, -math.cos(1.5*a))**10; rf = lambda a: (r or .053)*(1-.20*n_(a)+.02*math.sin(a+v))-.0085
    for a, b in ((.45, 1.30), (2.65, 3.10), (3.25, 3.75), (4.7, 5.6)): pen(e, arc(rf, a, b, .0146), '3F8C28', .0012)
pepper_c = penned(pepper_c, _pep)
def _pic(e, v, r):
    r = r or .038
    for k, x0, x1 in ((0, -.55, .15), (1, -.10, .70), (2, -.72, -.30), (3, -.30, .35)): y = r*.335*(k-1.5); pen(e, line((x0*r, y), (x1*r, y+.0008), .01, z=.0142), None, .0009)
pickle_c = penned(pickle_c, _pic)
jalapeno_c = penned(jalapeno_c, arcs('62A52E', .037, .0146, ((.81, 3.5, 4.4), (.81, 4.7, 5.0))))
_avo = avocado_c
def avocado_c(p, loc, rot, v=0, s=1):
    e = _avo(p, loc, rot, v, s); c = (0, -.046*s)
    for q, a, b in ((.0745, 1.15, 1.75), (.0740, 1.90, 2.05)): pen(e, arc(q*s, a, b, .0192, c=c), '7FB233', .0011, -1)   # 노란 속살에 그으면 바나나로 보여 초록 가장자리에만
    return e
def _ham(e, v, r):
    s = [c for c in e.children if c.name.startswith('Leaf')][-1]; q = (r or .074)/.074; z = .0112
    for a, b, rr in ((.45, 1.25, .066), (1.45, 1.75, .064), (2.0, 2.65, .060)): pen(s, arc(rr*q, a, b, z, c=(0, -.026), sy=.95), 'E88D90', .0014)
    pen(s, line((-.036*q, -.026), (.014*q, -.0275), .03, z=z), 'E88D90', .0013); pen(s, line((.006*q, .002), (.030*q, .012), -.15, z=z), 'E88D90', .0011)
ham_c = penned(ham_c, _ham)
turkey_c = penned(turkey_c, arcs('E9BC9E', .064, .0122, ((.78, 3.6, 4.7), (.78, 5.0, 5.35), (.50, .4, 1.1), (.76, 1.6, 2.0)), sy=.86))
def _beef(e, v, r):
    s = [c for c in e.children if c.name.startswith('Fold')][-1]; q = (r or .070)/.070; z = .0096
    for a, b, bow in (((-.044, .006), (-.004, .012), .12), ((.006, -.009), (.040, -.004), .12), ((.014, .013), (.034, .010), .1), ((-.030, -.009), (-.014, -.011), .1)): pen(s, line((a[0]*q, a[1]*q), (b[0]*q, b[1]*q), bow, z=z), '8C403E', .0013)
beef_c = penned(beef_c, _beef)
salami_c = penned(salami_c, arcs('A73A34', .046, .0114, ((.84, 3.5, 4.4), (.84, 4.7, 5.05), (.84, 1.2, 1.5))))
pepperoni_c = penned(pepperoni_c, arcs('9C2413', .034, .0116, ((.76, 3.6, 4.6), (.76, 4.9, 5.2))))
_bac = bacon_c
def bacon_c(p, loc, rot, v=0, l=.172, w=.044):
    e = _bac(p, loc, rot, v, l, w); K = 30
    at = lambda i, q: (-w/2+w*q+.0045*math.sin(i*.62+v*2)+.0022*math.sin(i*1.1+4+v), -l/2+l*i/K, .0052*math.sin(i*.78+v*1.3)+.0010)
    for q, a, b in ((.12, 3, 12), (.12, 16, 21), (.48, 1, 8), (.48, 13, 24), (.88, 6, 15), (.88, 20, 28)): pen(e, [at(a+(b-a)*k/14, q) for k in range(15)], None, .0012)
    return e
_ame = american_c
def american_c(p, loc, rot, v=0, s=.066, h=.009, side=None, face=None, sh=None):
    e = _ame(p, loc, rot, v, s, h, side, face, sh); c = 'DE7518' if side else 'E5AA34'; z = h+.0009
    for a, b, bow in (((-.55, -.84), (.35, -.86), .01), ((.52, -.85), (.74, -.84), .0), ((.84, -.45), (.85, .30), .01), ((-.86, -.62), (-.85, -.30), .01)): pen(e, line((a[0]*s, a[1]*s), (b[0]*s, b[1]*s), bow, z=z), c, .0013)
    return e
mozzarella_c = penned(mozzarella_c, arcs('D9D2CB', .047, .0164, ((.80, 3.5, 4.5), (.80, 4.8, 5.15), (.48, .3, 1.0))))
_tri = triangle_c
def triangle_c(p, loc, rot, side, face, s=.092, h=.007):
    e = _tri(p, loc, rot, side, face, s, h); c = 'DE7518' if side is CDS else 'E5AA34'; z = h+.0009
    for a, b in (((-.62, -.40), (.10, -.42)), ((.28, -.41), (.50, -.40))): pen(e, line((a[0]*s, a[1]*s), (b[0]*s, b[1]*s), .01, z=z), c, .0012)
    return e
def pen_sauce(at, ph, spans, shade, p, w=.0013):   # 소용돌이 골을 따라가는 펜 선. (시작 각도, 끝 각도, 몇 번째 골)
    def solve(a, t):
        lo, hi = 0, 1
        for _ in range(24): m = (lo+hi)/2; lo, hi = (m, hi) if ph(a, m) < t else (lo, m)
        return lo
    for a0, a1, k in spans:
        P = []
        for i in range(13): a = math.radians(a0+(a1-a0)*i/12); q = solve(a, TAU*k+math.pi*.80); P.append(at(a, q, .0012))
        pen(p, P, shade, w)
SPANS = ((20, 95, 1), (110, 135, 1), (215, 290, 1), (310, 330, 1), (150, 205, 2), (40, 70, 2), (330, 356, 0))
# 닭고기: 구운 가슴살을 결대로 썬 조각. 위쪽은 노릇한 겉면과 그릴 자국, 속은 흰 살과 펜 선 결
CKS = toon('CkSkin', 'B5682C', '7D431B'); CKF = toon('CkFace', 'FFEBD2', 'E3BF9A'); CKG = plain('CkGrill', '4E2410')
def chicken_c(p, loc, rot, v=0, r=.070):
    e = piece('Chicken', p, loc, rot); h = .013; top = lambda a: .034+.004*math.sin(2*a+v)
    out = lambda a: (sp(math.cos(a), .85)*r*(1+.03*math.sin(3*a+v)), math.sin(a)*(top(a) if math.sin(a) > 0 else .024)-.006*math.cos(a)**2)
    inn = lambda a: (out(a)[0]*.90, out(a)[1]*(.70 if math.sin(a) > 0 else .90)-.0005); plate('CkSkin', ngon(out, 36), h, CKS, CKS, e); flat('CkFace', ngon(inn, 36), h+.0004, CKF, e)
    for x in (-.044, -.022, .0, .022, .044):   # 겉면의 그릴 자국
        a = math.acos(max(-1, min(1, x/r))); y1 = out(a)[1]*.985; y0 = inn(a)[1]+.0008; flat('CkGrill', [(x-.0050, y0), (x+.0015, y0), (x+.0062, y1), (x-.0008, y1)], h+.0007, CKG, e)
    for (x0, y0), (x1, y1) in (((-.046, -.004), (-.018, .009)), ((-.030, -.013), (-.012, -.005)), ((-.006, -.010), (.022, .006)), ((.012, -.015), (.026, -.008)), ((.034, -.006), (.050, .003))): pen(e, line((x0, y0), (x1, y1), .10, z=h+.0009), 'EBC9A4', .0011)
    return e
def bin_chicken(p): heap(chicken_c, [(.0, .052, -.074, .06), (-.008, .030, -.060, -.08), (.008, .008, -.046, .07), (-.006, -.014, -.032, -.05), (.004, -.036, -.018, .06), (-.002, -.058, -.006, -.03)], p, .16)
# 참치마요: 부드러운 더미. 결은 부드러운 살 조각과 펜 선 몇 개로만 (많이 넣으면 과하다)
TUB = toon('TunaSoft', 'E3BE98', 'BF9470')
def bin_tuna(p):
    at, _ = sauce('Tuna', p, TUB, 1, .040, -.050, 0, .0034)
    for i, (cx, cy, d, l) in enumerate(((-.050, .052, .5, .020), (-.004, .056, .1, .022), (.046, .050, -.3, .020), (-.030, .026, .2, .024), (.022, .026, .6, .022), (.062, .014, .3, .018), (-.058, .000, -.2, .019), (-.010, -.004, .45, .025), (.036, -.014, .0, .024), (-.040, -.032, .4, .022), (.008, -.040, .15, .023), (.052, -.046, .5, .019), (-.052, -.060, .0, .017), (-.012, -.064, .3, .016))):
        def S(off, k, sh=0): return [surf(at, cx+math.cos(d)*(t*l*k+sh)-math.sin(d)*(off+.004*(1-t*t)), cy+math.sin(d)*(t*l*k+sh)+math.cos(d)*(off+.004*(1-t*t))) for t in (-1+j/5 for j in range(11))]
        strip3(S(-.0020, 1), .0085, .0085, tone('C79C78'), p, .0001); strip3(S(.0004, 1), .0080, .0080, tone(('F6DEC2', 'EFD0AE')[i % 2]), p, .0005)   # 살 조각: 아래쪽에 그늘 한 단
        if i % 2 == 0: pen(p, S(-.0072, .62), None, .0010, -1, .0012)
        if i % 4 == 1: pen(p, S(.0010, .35, .004), None, .0008, -1, .0012)
def surf(at, x, y, up=.0014):   # (x, y) 바로 위 더미 표면의 점
    a = math.atan2(y, x); R = .0915/((abs(math.cos(a))**3.4+abs(math.sin(a))**3.4)**(1/3.4)); return at(a, min(.97, math.hypot(x, y)/R), up)
# 에그마요: 몽글몽글한 덩어리를 한 스쿱 봉긋하게. 노른자는 노란 소스가 되고 흰자 조각이 사이사이 박혀 있다 (2026-12-24 사용자 사진)
EGB = toon('EggCurd', 'FFE978', 'F0C44E', edge=.58); EGI = plain('EggInk', 'A8741C'); EGI.use_backface_culling = True; EWH = toon('EggW', 'FFFFF8', 'E6DDBE')
def mound(prof, curds, n_=84, J=34):   # 위에서 본 둥근 네모 더미. prof(중심에서의 거리) = 높이, curds = (x, y, 반지름, 높이) 덩어리들
    R = lambda a: .0895/((abs(math.cos(a))**3.4+abs(math.sin(a))**3.4)**(1/3.4))
    def z(x, y, q): return prof(math.hypot(x, y), q)+min(1, (1-q)*7)*max([0]+[h*math.sqrt(1-d) for cx, cy, r, h in curds for d in [((x-cx)**2+(y-cy)**2)/r**2] if d < 1])
    def at(x, y, up=0): a = math.atan2(y, x); return (x, y, z(x, y, min(1, math.hypot(x, y)/R(a)))+up)
    vs = [at(0, 0)]+[at(math.cos(a)*R(a)*j/J, math.sin(a)*R(a)*j/J) for j in range(1, J+1) for a in (TAU*k/n_ for k in range(n_))]
    fs = [(0, 1+k, 1+(k+1) % n_) for k in range(n_)]+[(1+j*n_+k, 1+(j+1)*n_+k, 1+(j+1)*n_+(k+1) % n_, 1+j*n_+(k+1) % n_) for j in range(J-1) for k in range(n_)]
    b = len(vs)-n_; vs += [(x*.97, y*.97, w-.03) for x, y, w in vs[b:]]; fs += [(b+k, b+n_+k, b+n_+(k+1) % n_, b+(k+1) % n_) for k in range(n_)]; return vs, fs, at
def lump_c(p, loc, s, m, rnd, w=.0010, im=None, sub=2):   # 울퉁불퉁한 작은 조각
    o = blob('EggW', (1, 1, 1), loc, m, p, sub); o.rotation_euler = (rnd.uniform(-.4, .4), rnd.uniform(-.4, .4), rnd.uniform(0, 6)); k = [rnd.uniform(-1, 1) for _ in range(4)]
    for v in o.data.vertices: c = v.co; f = 1+.16*math.sin(3*c.x+k[0]*3)+.14*math.sin(4*c.y+k[1]*3); v.co = (c.x*s*1.35*f, c.y*s*.85*f, c.z*s*.70)
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -s*.70*.35], context='VERTS'); bm.to_mesh(o.data); bm.free()   # 파묻혀 안 보이는 아랫부분
    ink(o, w, im); return o
def bin_eggmayo(p):   # 봉긋한 스쿱 위에 크기가 제각각인 부드러운 덩어리를 불규칙하게. 줄을 맞추면 꽃처럼 보인다
    rnd = random.Random(21); D, H = .060, .046; prof = lambda d, q: -.056+.016*(1-q**4)+(H*math.sqrt(1-(d/D)**2) if d < D else 0)
    vs, fs, at = mound(prof, [], 44, 14); ink(meshobj('EggMayo', vs, fs, EGB, p))
    def scatter(k, gap, lim):   # 서로 gap 이상 떨어진 아무 자리
        out = []
        for _ in range(6000):
            x, y = rnd.uniform(-lim, lim), rnd.uniform(-lim, lim)
            if len(out) < k and (abs(x)/lim)**3.4+(abs(y)/lim)**3.4 < 1 and all(math.hypot(x-a, y-b) > gap for a, b in out): out.append((x, y))
        return out
    for x, y in scatter(60, .0165, .078): o = lump_c(p, at(x, y, -.0035), rnd.uniform(.0090, .0140), EGB, rnd, .0006, EGI, 3); o.name = 'EggCurd'
    for x, y in scatter(30, .0215, .074): lump_c(p, at(x, y, .0048), rnd.uniform(.0050, .0088), EWH, rnd, .0007, EGI)
# 모차렐라: 가늘게 채 썬 치즈를 수북이 (사용자 사진). 가닥 전체가 한 모형
MZA = toon('MozShred', 'FFF3C6', 'EACB82', edge=.60); MZB = toon('MozShred2', 'FFE9A4', 'DDB65E', edge=.60); MZD = plain('MozUnder', 'C99E50'); MZI = plain('MozInk', '7A4E1E'); MZI.use_backface_culling = True
def shreds(p, at, k, seed, spread=.080, l=(.016, .027), w=.0040, up=.005, spots=None, box=(-.088, .088, -.088, .082)):   # spots = 가닥마다 놓을 자리, box = 넘지 않을 테두리
    rnd = random.Random(seed); vs, fs, mi = [], [], []
    for i in range(k):
        cx, cy = polar(spread*math.sqrt((i+.5)/k), i*2.4+rnd.uniform(-.3, .3)); cx, cy = spots[i] if spots else (cx, cy); d = rnd.uniform(0, math.pi); L_ = rnd.uniform(*l); b = rnd.uniform(-.006, .006); lift = up*rnd.uniform(.2, 1.6); tz = rnd.uniform(-.10, .10); S = len(vs); ux, uy = math.cos(d), math.sin(d); K = 4
        c0 = at(cx, cy); gx = (at(cx+.006, cy)[2]-at(cx-.006, cy)[2])/.012; gy = (at(cx, cy+.006)[2]-at(cx, cy-.006)[2])/.012; g = max(-.9, min(.9, gx*ux+gy*uy))
        for j in range(K+1):
            t = -1+2*j/K; o_ = b*(1-t*t); x = cx+ux*t*L_-uy*o_; y = cy+uy*t*L_+ux*o_; z = c0[2]+lift+(g+tz)*t*L_; q = w*(1 if 0 < j < K else .72); x = max(box[0], min(box[1], x)); y = max(box[2], min(box[3], y))
            vs += [(x-uy*q*s, y+ux*q*s, z+h) for s, h in ((-1, -q*.7), (1, -q*.7), (.85, q*.8), (-.85, q*.8))]
        fs += [(S+j*4+c, S+j*4+(c+1) % 4, S+j*4+4+(c+1) % 4, S+j*4+4+c) for j in range(K) for c in range(4)]+[(S+3, S+2, S+1, S), tuple(S+K*4+c for c in range(4))]; mi += [i % 3 == 0]*(K*4+2)
    o = meshobj('Mozzarella', vs, fs, [MZA, MZB], p); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    for q, m in zip(o.data.polygons, mi): q.material_index = int(m)
    o.data.set_sharp_from_angle(angle=math.radians(50)); ink(o, .0008, MZI); return o
def bin_mozzarella(p):
    prof = lambda d, q: -.056+.050*(1-min(1, d/.094)**1.7); vs, fs, at = mound(prof, [], 40, 10); o = meshobj('MozUnder', vs, fs, MZD, p); o.scale = (.86, .86, 1); shreds(p, at, 165, 3)
# 샌드위치에 올린 에그마요와 모차렐라 (2026-12-24): 에그마요는 길게 펴 올리고, 모차렐라는 솔솔 뿌린다
def scatter2(rnd, k, gap, X, Y, cy, n=3.0):   # 길쭉한 자리 안에 서로 gap 이상 떨어진 점들
    out = []
    for _ in range(9000):
        x, y = rnd.uniform(-X, X), rnd.uniform(-Y, Y)
        if len(out) < k and abs(x/X)**n+abs(y/Y)**n < 1 and all(math.hypot(x-a, y+cy-b) > gap for a, b in out): out.append((x, y+cy))
    return out
def spread(e, name, m, cy, X, Y, H):   # 길게 펴 올린 더미. at(x, y) = 표면의 점
    R = lambda x, y: min(1, (abs(x/X)**3+abs((y-cy)/Y)**3)**(1/3))
    at = lambda x, y, up=0: (x, y, .002+H*(1-R(x, y)**3)**.5*(1+.16*math.sin(x*42+1)+.10*math.sin(x*71+y*40))+up)
    N, J = 72, 8; U = lambda a: 1/(abs(math.cos(a))**3+abs(math.sin(a))**3)**(1/3)*(1+.035*math.sin(7*a)+.03*math.sin(11*a+1))
    vs = [at(0, cy)]+[at(math.cos(a)*U(a)*X*j/J, cy+math.sin(a)*U(a)*Y*j/J) for j in range(1, J+1) for a in (TAU*i/N for i in range(N))]
    fs = [(0, 1+i, 1+(i+1) % N) for i in range(N)]+[(1+j*N+i, 1+(j+1)*N+i, 1+(j+1)*N+(i+1) % N, 1+j*N+(i+1) % N) for j in range(J-1) for i in range(N)]
    ink(meshobj(name, vs, fs, m, e), .0024); return at
def egg_spread(e, cy=.008, X=.262, Y=.090, H=.030, k1=58, k2=42):
    rnd = random.Random(4); at = spread(e, 'EggMayo', EGB, cy, X, Y, H)
    for x, y in scatter2(rnd, k1, .0215, X*.97, Y*.95, cy): o = lump_c(e, at(x, y, -.002), rnd.uniform(.0110, .0165), EGB, rnd, .0008, EGI, 3); o.name = 'EggCurd'
    for x, y in scatter2(rnd, k2, .0245, X*.93, Y*.88, cy): lump_c(e, at(x, y, .0075), rnd.uniform(.0062, .0100), EWH, rnd, .0008, EGI)
def moz_sprinkle(e, z, cy=.008, X=.246, Y=.088, H=.016, k=200):
    rnd = random.Random(9); at = lambda x, y, up=0: (x, y, z+H*max(0, 1-abs(x/X)**4-abs((y-cy)/Y)**2)+up)
    shreds(e, at, k, 6, w=.0036, up=.004, spots=[(rnd.uniform(-X, X), cy+Y*rnd.uniform(-1, 1)*rnd.uniform(.55, 1)) for _ in range(k)], box=(-.268, .268, -.092, .108))
def top_filling2(t, kind):
    e = layer(t, 'TopFill', .002)
    if kind == 'white': egg_spread(e)
    else:
        for i in range(6): salami_c(e, (-.205+.082*i, .048, .003+.004*(i % 2)), (0, 0, i*.7), i, .050)
        for i in range(5): salami_c(e, (-.164+.082*i, -.026, .010+.004*(i % 2)), (0, 0, i*.7+1), i+6, .050)
        moz_sprinkle(e, .016)
# 나머지 재료를 올린 모양 (2026-12-24): 참치는 펴 올리고, 썬 재료는 통과 같은 조각을 겹쳐 놓는다
def tuna_spread(e, X=.262, k=38):
    rnd = random.Random(12); Y, cy = .090, .008; at = spread(e, 'Tuna', TUB, cy, X, Y, .028)
    for i, (cx, y0) in enumerate(scatter2(rnd, k, .036, X*.90, Y*.80, cy)):
        d = rnd.uniform(-.35, .65); l = rnd.uniform(.020, .028)
        S = lambda off, k, sh=0: [at(cx+math.cos(d)*(t*l*k+sh)-math.sin(d)*(off+.004*(1-t*t)), y0+math.sin(d)*(t*l*k+sh)+math.cos(d)*(off+.004*(1-t*t)), .0014) for t in (-1+j/5 for j in range(11))]
        strip3(S(-.0024, 1), .0095, .0095, tone('C79C78'), e, .0002); strip3(S(.0004, 1), .0090, .0090, tone(('F6DEC2', 'EFD0AE')[i % 2]), e, .0010)
        if i % 3 != 1: pen(e, S(-.0092, .70), None, .0014, -1, .0032)
def rest_top(t, n):
    e = layer(t, 'TopFill', .002)
    if n == 'Turkey':
        for i in range(5): turkey_c(e, (-.196+.098*i, .040, .003+.006*(i % 2)), (.04, -.03, .5*math.sin(i*2)), i, .066)
        for i in range(4): turkey_c(e, (-.150+.100*i, -.022, .014+.006*(i % 2)), (.04, -.03, .5*math.sin(i*2+1)), i+5, .066)
    elif n == 'Tuna': tuna_spread(e)
    elif n == 'Chicken':
        for i in range(8): chicken_c(e, (.198-.057*i, .006, .008+.001*(i % 2)), (.09, -.09, -.95+.05*math.sin(i*3)), i, .092)   # 비스듬히 부채꼴로. 세워 놓으면 비스킷처럼 보인다
    elif n == 'Pepperoni':
        for i in range(7): pepperoni_c(e, (-.198+.066*i, .064, .003+.004*(i % 2)), (.05, 0, i), i, .040)
        for i in range(8): pepperoni_c(e, (-.231+.066*i, .010, .012+.004*(i % 2)), (.05, 0, i+.5), i+3, .040)
        for i in range(5): pepperoni_c(e, (-.132+.066*i, -.044, .021+.004*(i % 2)), (.05, 0, i+.2), i+6, .040)
    elif n == 'RoastBeef':
        for i in range(5): beef_c(e, (-.196+.098*i, .046, .003+.008*(i % 2)), (.05, 0, (-.12, .14, -.06, .10, -.10)[i]), i, .074)
        for i in range(4): beef_c(e, (-.150+.100*i, -.028, .018+.008*(i % 2)), (.05, 0, (.10, -.12, .08, -.06)[i]), i+5, .074)
HONL = toon('HoneyLine', 'F7BE2E', 'CB8A12'); CHIL = toon('ChilliLine', 'E43D16', 'A8240C')
def rest_veg(b, m, squash=1):   # 피망, 피클, 할라피뇨 + 소스
    e = layer(b, 'Fill', BH); e.scale = (1, 1, squash); T_ = .10
    for i in range(7): leaf_c(e, (-.225+.075*i, -.045+.010*(i % 2), .010+.004*(i % 2)), (T_, 0, math.pi+.25*math.sin(i*2)), .86, i, LEAF2 if i % 2 else None)
    for i in range(6): pickle_c(e, (-.210+.084*i, -.050, .026+.003*(i % 2)), (T_, .05, i*.8), i, .040)
    for i in range(5): pepper_c(e, (-.190+.095*i, .006, .038+.003*(i % 2)), (T_, .05, i*.9), i, .050)
    for i in range(6): jalapeno_c(e, (-.170+.074*i, -.030+.012*(i % 2), .054), (T_, 0, i*1.1), i, .029)
    drizzle(e, m, .080, -.235, .235, -.020, .030)
REST = [('white', 'Turkey'), ('wheat', 'Tuna'), ('white', 'Chicken'), ('wheat', 'Pepperoni'), ('white', 'RoastBeef')]
# 빵: 겉면은 길이를 따라 긴 선과 짧은 선, 자른 면은 짧은 선 몇 개
def pen_bread(o, top, shade, crumb_shade):
    H = TH if top else BH; sg = 1 if top else -1
    def P(u, a): r = taper(u); return (math.copysign(abs(u)**.86, u)*L/2, -math.cos(a)*(HW*r+.0016), sg*(H*max(0, math.sin(a))**.80*r**.75+.0022*math.sin(a)+(.0030 if top else 0)*math.sin(a)))
    S = ((-.62, -.30, .62), (-.20, -.08, .56), (.10, .50, .60), (.58, .68, .52), (-.76, -.68, .8), (.72, .80, .8), (-.42, -.28, .98), (.24, .34, 1.0), (-.10, .02, 1.12))
    for side in ((0,) if top else (0, 1)):   # 위 빵은 덮었을 때 앞이 되는 쪽만
        for u0, u1, a in (S if top else S[:6]): f = lambda t: P(u0+(u1-u0)*t, (math.pi-a if side else a)+.03*math.sin(t*3+u0*9)); wide(o, [f(i/10) for i in range(11)], shade, .0017)
    z = -.0009*sg
    for x, y, l, d in ((-.20, .030, .022, .1), (-.165, .022, .010, .1), (-.06, -.042, .020, -.05), (.05, .038, .016, .08), (.16, -.020, .022, .06), (.195, -.028, .009, 0), (-.13, -.030, .012, .1), (.09, .000, .010, .1), (-.02, .008, .013, -.1)): pen_flat(o, line((x-l, y-l*d), (x+l, y+l*d), .05, z=z), crumb_shade, z)
def wide(o, pts, shade, w):   # 둥근 겉면 위의 선: 폭을 표면을 따라(위아래로) 벌린다
    P = [Vector(q) for q in pts]; K = len(P)-1
    def rib(w0, w1, m, lift):
        A_, B_ = [], []
        for i, c in enumerate(P):
            n = Vector((0, c.y/HW**2, c.z/TH**2)).normalized(); t = Vector((0, -n.z, n.y)); q = math.sin(math.pi*i/K)**.75; A_.append(c+t*w0*q+n*lift); B_.append(c-t*w1*q+n*lift)
        me = meshobj('Pen', [tuple(q) for q in A_+B_], [(i, i+1, i+K+2, i+K+1) for i in range(K)], m, o, False); return me
    rib(w*3.4, 0, tone(shade), 0); rib(w, w, PEN, .0005)
def pen_flat(o, pts, shade, z): strip3(pts, .0040, 0, tone(shade), o); strip3(pts, .0013, .0013, PEN, o, .0004*(1 if z > 0 else -1))
MEATS = [(n, globals()[f.__name__]) for n, f in MEATS]   # 위에서 새로 만든 참치·에그마요·닭고기로
DARK = plain('TrayFloor', '4A2A18'); WOOD = toon('TrayToon', '8A5530', '4A2A18')
FOODS = [('Lettuce', bin_lettuce), ('Tomato', bin_tomato), ('Cucumber', bin_cucumber), ('Onion', bin_onion), ('GreenPepper', bin_pepper), ('Pickle', bin_pickle), ('Olive', bin_olive), ('Jalapeno', bin_jalapeno),
         ('Avocado', bin_avocado), ('Mayo', bin_mayo), ('HoneyMustard', bin_honey), ('SweetChilli', bin_chilli)]
def tris(e):
    d = bpy.context.evaluated_depsgraph_get(); c = 0
    for o in e.children_recursive:
        if o.type == 'MESH' and o.name.split('.')[0] not in ('Ink', 'Tray'): m = o.evaluated_get(d).to_mesh(); m.calc_loop_triangles(); c += len(m.loop_triangles)
    return c
def sun(d): bg.inputs[1].default_value = 0; s = bpy.data.lights.new('Sun', 'SUN'); s.energy = math.pi; s.angle = 0; q = bpy.data.objects.new('Sun', s); col.objects.link(q); q.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
if 'Ground' in bpy.data.objects: bpy.data.objects['Ground'].hide_render = True
sc.render.film_transparent = True; sc.render.image_settings.color_mode = 'RGBA'
ONLY = None
if MODE in ('rest', 'restshut'):   # 나머지 고기 5개를 올린 빵: 펼친 모습 / 덮은 모습
    for k, (kind, n) in enumerate(REST):
        shut = MODE == 'restshut'; root = bpy.data.objects.new('Bread_'+n, None); col.objects.link(root); root.location = ((k-1)*.70 if k < 3 else (k-3.5)*.72, -(k//3)*(.38 if shut else .48), 0); b, t = baguette_c(root, kind, True, shut)
        rest_veg(b, CHIL if k % 2 else HONL, .72 if shut else 1); rest_top(t, n); bpy.context.view_layer.update(); print('TOPTRIS', n, tris(t))
    sun(Vector((-.45, -.30, 1))); sc.render.resolution_x, sc.render.resolution_y = 1900, 720 if shut else 1000; look((0, -2.35, 2.0), (0, -.15 if shut else -.17, .03), 48)
elif MODE != 'bread':
    sl = bpy.data.objects.new('Slope', None); col.objects.link(sl); sl.location = (0, 0, .5); sl.rotation_euler = (math.pi/4, 0, 0)
    ONLY = A[2].split(',') if len(A) > 2 else None   # 셋째 값으로 이름을 주면 그 통만 크게 찍는다 (예: EggMayo,Mozzarella)
    for k, (n, fn) in enumerate(f for f in (FOODS if MODE == 'veg' else MEATS) if not ONLY or f[0] in ONLY): e = bin_at(n, (k-(len(ONLY)-1)/2)*PX*1.04 if ONLY else (k % 4-1.5)*PX*1.04, 0 if ONLY else (1-k//4)*PV*1.04, sl); fn(e); bpy.context.view_layer.update(); print('TRIS', n, tris(e)); tray(e)
    for o in list(bpy.data.objects):
        if o.type == 'MESH' and o.name.startswith('Tray'):
            o.data.materials.clear(); o.data.materials.append(WOOD); o.data.materials.append(DARK); o.data.polygons[1].material_index = 1; o.modifiers.clear(); o.data.polygons.foreach_set('use_smooth', [False]*len(o.data.polygons)); ink(o)
    sun(sl.rotation_euler.to_matrix() @ Vector((-.42, .50, 1)))   # 왼쪽 위에서
    sc.render.resolution_x, sc.render.resolution_y = 1500, 1140; look((0, -1.30, 2.05), (0, .0, .486), 62)
    if ONLY: sc.render.resolution_y = 760; look((0, -.86, 1.52), (0, .004, .490), 96)
else:
    ONLY = len(A) > 2   # 셋째 값을 주면 에그마요(흰 빵)와 살라미+모차렐라(통밀)를 올린 빵을 찍는다
    for k, kind in enumerate(('white', 'wheat')):
        for r in range(3):
            root = bpy.data.objects.new(f'Bread_{kind}_{r}', None); col.objects.link(root); root.location = ((k-.5)*.70, -.42*r+(.0, .0, .06)[r], 0); b, t = baguette_c(root, kind, r > 0 or ONLY, r == 2)
            if r == 0: bpy.context.view_layer.update(); print('TRIS', kind, tris(root))
            if r: filling(b, 1 if r == 1 else .72)
            if ONLY: top_filling2(t, kind); bpy.context.view_layer.update(); print('TOPTRIS', kind, tris(t))
            elif r: top_filling(t, kind)
    sun(Vector((-.45, -.30, 1))); sc.render.resolution_x, sc.render.resolution_y = 1500, 1140; look((0, -2.35, 2.0), (0, -.32, .03), 62)
shot(('3D_bread2.png' if MODE == 'bread' else '3D_close.png') if ONLY else f'3D_{MODE}.png'); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, f'basicfoods_{MODE}.blend')); print('DONE')
