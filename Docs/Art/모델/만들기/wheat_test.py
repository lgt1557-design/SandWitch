# 통밀 바게트 후보: 흰 빵(지금) / A 색만 / B 색 + 겨 점 / C 색 + 겨 점 + 윗면 귀리 조각
# 실행: blender -b --factory-startup -P wheat_test.py -- <출력 폴더>
import bpy, sys, os, math, random
A_ = sys.argv[sys.argv.index('--')+1:]; OUT = A_[0]; os.makedirs(OUT, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__))
sys.argv = sys.argv[:sys.argv.index('--')+1] + [OUT, 'unused.blend', 'none']
exec(compile(open(os.path.join(HERE, 'baguette.py'), encoding='utf-8').read(), 'baguette.py', 'exec'))

def cuts(m, c):   # 칼집 속은 밝은 색 (흰 빵의 paint_cuts와 같은 방식)
    nt = m.node_tree; b = nt.nodes['Principled BSDF']; src = b.inputs['Base Color'].links[0].from_socket
    at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'cut'; mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'
    nt.links.new(at.outputs['Fac'], mx.inputs[0]); nt.links.new(src, mx.inputs[6]); mx.inputs[7].default_value = (*c, 1); nt.links.new(mx.outputs[2], b.inputs['Base Color'])
def specks(m, c, scale, th):   # 작은 겨 점: 잡음의 높은 곳만 진한 갈색
    nt = m.node_tree; b = nt.nodes['Principled BSDF']; src = b.inputs['Base Color'].links[0].from_socket; N = nt.nodes.new
    tc = N('ShaderNodeTexCoord'); no = N('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = scale; no.inputs['Detail'].default_value = 1; nt.links.new(tc.outputs['Object'], no.inputs['Vector'])
    mr = N('ShaderNodeMapRange'); mr.inputs[1].default_value = th; mr.inputs[2].default_value = th+.03; nt.links.new(no.outputs['Fac'], mr.inputs[0])
    mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; nt.links.new(mr.outputs[0], mx.inputs[0]); nt.links.new(src, mx.inputs[6]); mx.inputs[7].default_value = (*c, 1); nt.links.new(mx.outputs[2], b.inputs['Base Color'])
def darker(stops, k): return [(p, (c[0]*k, c[1]*k*.95, c[2]*k*.9, c[3])) for p, c in stops]
CS = [(.30, (.86, .50, .16, 0)), (.48, (.84, .48, .14, .55)), (.62, (.70, .34, .08, .85)), (.78, (.52, .22, .05, .95)), (.92, (.38, .15, .04, 1))]
BS = [(.40, (.94, .72, .38, 0)), (.58, (.90, .62, .28, .55)), (.76, (.78, .46, .17, .85)), (.92, (.62, .32, .10, 1))]
def wheat(tag, bran):
    cr = tex('WheatCrust'+tag, (.56, .29, .11), (.43, .20, .07), (.56, .29, .11), .74, .18, .001, .32, 0, 16); cuts(cr, (.80, .58, .32))
    cm = tex('WheatCrumb'+tag, (.80, .63, .42), (.70, .53, .33), (.80, .63, .42), .9, .12, .001, .45, 0, 40)
    if bran: specks(cm, (.42, .25, .11), 150, .70); specks(cr, (.32, .16, .06), 120, .74)
    return cr, cm, toast(cr, 'WheatCrustT'+tag, darker(CS, .74), 30, .45), toast(cm, 'WheatCrumbT'+tag, darker(BS, .80), 26, .40)
WHITE = (CRUST, CRUMB, CRUST_T, CRUMB_T)
SETS = [('흰 빵', WHITE, False), ('A 색만', wheat('A', False), False), ('B 겨 점', wheat('B', True), False), ('C 귀리', wheat('C', True), True)]
OAT = food('Oat', (.92, .82, .62), (.84, .72, .50), .6)
def oats(root):   # 위 빵 껍질 위에 납작한 귀리 조각
    bt = [o for o in root.children_recursive if o.name.startswith('BreadTop')][0]; random.seed(4)
    for k in range(70):
        u = random.uniform(-.82, .82); a = random.uniform(.35, 2.8); r = taper(u); x = math.copysign(abs(u)**.86, u)*L/2
        y = -math.cos(a)*HW*r; z = TH*(math.sin(a)**.80)*(r**.75)+.0008
        o = blob('OatFlake', (.0065, .0042, .0011), (x, y, z), OAT, bt, 1); o.rotation_euler = (-(a-math.pi/2)*.9, 0, random.uniform(0, 3.14))

for i, (n, m, oat) in enumerate(SETS):
    globals().update(CRUST=m[0], CRUMB=m[1], CRUST_T=m[2], CRUMB_T=m[3])
    r = sandwich('Raw_'+str(i), meat=False, cheese=False); r.location = (-1.2+.8*i, .7, 0)
    c = sandwich('Cook_'+str(i), cooked=True, nveg=9, closed=True); c.location = (-1.2+.8*i, -.4, 0)
    if oat: oats(r); oats(c)
    label(n, -1.2+.8*i, .38)
light('AREA', (-2.2, -2.4, 2.8), 75, (1, .90, .78), 2, (0, 0, .1)); light('AREA', (2.6, -.8, 2.2), 32, (1, .82, .66), 2, (0, 0, .1))
ee = sc.eevee
for k, v in (('use_raytracing', True), ('use_gtao', True)):
    try: setattr(ee, k, v)
    except Exception: pass
sc.render.resolution_x, sc.render.resolution_y = 2000, 1150; look((0, -2.9, 2.0), (0, .12, .05), 34); shot('통밀_후보.png')
sc.render.resolution_x, sc.render.resolution_y = 1400, 800
for i in range(4): look((-1.2+.8*i+.12, -.85, .42), (-1.2+.8*i, -.4, .12), 48); shot(f'통밀_완성_{i}.png')
print('DONE')
