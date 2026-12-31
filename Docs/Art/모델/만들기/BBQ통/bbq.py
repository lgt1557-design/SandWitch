# BBQ 소스 통의 후보 셋 (2026-12-31). 지금 것(Prop_BinFoods의 Bin_BBQ), 이웃한 소스 통과 나란히 찍는다. 소용돌이, 두 단 명암, 펜 선은 basicfoods.py의 sauce()를 그대로 쓴다
# 실행(저장소 맨 위에서): blender -b --factory-startup -P bbq.py -- <출력 폴더> <near|big|save>
#   near: 지금 것, 후보 셋, 이웃 소스 / big: 후보만 크게 / save: 후보만 담은 bbq.blend (game_view.py가 읽는다)
import bpy, bmesh, sys, os, math, random
from mathutils import Vector, Matrix
ARGS = sys.argv[sys.argv.index('--')+1:]; ARGS[0] = os.path.abspath(ARGS[0]); WHAT = ARGS[1]; HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); ROOT = os.path.abspath(os.path.join(HERE, '../../../..'))
__file__ = os.path.join(HERE, 'basicfoods.py'); sys.argv = sys.argv[:sys.argv.index('--')+1]+[ARGS[0], 'none']
src, sea = (open(os.path.join(HERE, n), encoding='utf-8').read() for n in ('basicfoods.py', 'seafoods.py')); exec(compile(src[:src.index("ONLY = None\nif MODE in")], 'basicfoods.py', 'exec'))
exec(compile(sea[sea.index('def scene_bins'):sea.index("if WHAT == 'big'")], 'seafoods.py', 'exec'))
# BBQ-BEGIN (내보내기 코드가 여기서부터 BBQ-END까지 읽어 쓴다)
BQA = toon('BBQToon', 'A8461C', '6E2410', ('8E3614', '5C1C0C'), .60); BQP = toon('BBQPepper', '2E120A', '1F0B06'); BQS = toon('BBQSpice', 'F0A03C', 'C6741E')
BQB = toon('BBQGlaze', '8E2F16', '571508', ('74220E', '481006'), .60); BQL = toon('BBQLight', 'CF6A2C', 'A84A1C')
def glints(at, turns, spans, w=.017):
    for a0, a1, k in spans: a = math.radians(a0); glint_on(at, a, math.radians(a1), (k-a/TAU)/turns, turns, w, globals()['_p'])
def bbq_base(p, m, line, turns, spans, w=.017):      # 소스 한 통: 소용돌이, 골의 펜 선, 능선의 하이라이트
    global _p; _p = p; at, ph = sauce('BBQ', p, m, turns); pen_sauce(at, ph, SPANS, line, p); glints(at, turns, spans, w); return at, ph
def bin_a(p):      # A 후추가 보이는 붉은 갈색
    at, _ = bbq_base(p, BQA, '6E2410', 2.4, ((108, 160, 2), (150, 198, 1), (285, 316, 3)))
    for i in range(22):
        a, q = i*2.4+.8, .14+.72*math.sqrt((i+.5)/22); o = blob('Pepper', (.0050, .0036, .0020) if i % 3 else (.0032, .0032, .0018), at(a, q, .0007), BQP if i % 4 else BQS, p, 1); o.rotation_euler = (0, 0, i*1.7)
def bin_b(p):      # B 진하고 윤기 나는 소스. 능선을 따라 밝은 주황 띠를 한 단 더 얹는다
    global _p; _p = p; at, ph = sauce('BBQ', p, BQB, 1.9); pen_sauce(at, ph, SPANS, '571508', p)
    def ridge(a0, a1, k, w, m, up): n = 22; P = [(math.radians(a0+(a1-a0)*i/n), w*math.sin(math.pi*i/n)**.6) for i in range(n+1)]; f = lambda a: (k-a/TAU)/1.9; flat('Ridge', [at(a, f(a)+d, up) for a, d in P]+[at(a, f(a)-d, up) for a, d in P[::-1]], 0, m, p)
    for s in ((70, 235, 2), (262, 345, 2), (60, 250, 1)): ridge(*s, .034, BQL, .0009)
    for s in ((104, 168, 2), (285, 325, 2), (120, 190, 1)): ridge(*s, .017, WHITE, .0015)
WDN = toon('BrushWood', 'E0B36A', 'B07F3E'); BRS = toon('Bristle', 'F6E3B4', 'CFAE74'); TWN = toon('Twine', 'D8483C', '98281F')
def bin_c(p):      # C 소스 솔이 꽂힌 통
    at, _ = bbq_base(p, BQA, '6E2410', 2.4, ((108, 160, 2), (285, 316, 3)))
    e = piece('Brush', p, (.000, .004, .004), (.16, 0, -.62))
    def bar(n, x0, x1, w0, w1, h, m, z=0): P = [(x0, -w0), (x1, -w1), (x1, w1), (x0, w0)]; o = plate_c(n, P, h, m, e, .0016); o.location = (0, 0, z)
    bar('Bristle', .052, .010, -.022, -.017, .013, BRS); bar('Dip', .066, .040, -.024, -.0215, .0145, BQA, -.0006); bar('Handle', .014, -.076, -.0165, -.0075, .015, WDN); bar('Twine', .016, .006, -.0185, -.018, .0165, TWN)
    for y in (-.012, -.004, .005, .013): strip3([(.017+.020*i/5, y*(1+.02*i), .0134) for i in range(6)], .0010, .0010, tone('B08A4E'), e)
    strip3([(-.066+.062*i/7, .0035+.004*i/7, .0154) for i in range(8)], .0011, .0011, WHITE, e); strip3([(-.058+.034*i/6, -.0035, .0154) for i in range(7)], .0009, .0009, tone('8A5C28'), e)
# BBQ-END
fr = open(os.path.join(HERE, 'freshveg.py'), encoding='utf-8').read(); exec(compile(fr[fr.index('def inset'):fr.index('# --- 버섯')], 'freshveg.py', 'exec'))
OLD_SRC = {}
def bin_old(p):      # 지금 게임의 모형과 그림. 재질의 밝은 면, 그늘 값은 counter12_view.py에서 게임에 맞춘 것
    if not OLD_SRC:
        b = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=ROOT+'/Assets/_Project/Art/Props/BinFoods/Prop_BinFoods.fbx'); new = [o for o in bpy.data.objects if o not in b]
        s = next(o for o in new if o.type == 'MESH' and 'BBQ' in o.name); OLD_SRC['me'] = s.data.copy(); OLD_SRC['me'].transform(s.matrix_world.to_3x3().to_4x4()); [bpy.data.objects.remove(o) for o in new]
    m = toon('OldBBQ', 'FFFFFF', 'FFFFFF', edge=.45); nt = m.node_tree; img = nt.nodes.new('ShaderNodeTexImage'); img.image = bpy.data.images.load(ROOT+'/Assets/_Project/Art/Props/BinFoods/Prop_BinFoods_BaseColor.png', check_existing=True)
    mix = next(n for n in nt.nodes if n.type == 'MIX')
    for i, c in ((7, (1.62, 1.56, 1.48)), (6, (.8, .68, .7))):
        k = nt.nodes.new('ShaderNodeVectorMath'); k.operation = 'MULTIPLY'; k.inputs[1].default_value = c; nt.links.new(img.outputs[0], k.inputs[0]); nt.links.new(k.outputs[0], mix.inputs[i])
    me = OLD_SRC['me'].copy(); me.materials.clear(); me.materials.append(m); o = bpy.data.objects.new('OldBBQ', me); col.objects.link(o); o.parent = p; ink(o)
V = dict(FOODS); CAND = [('BBQ_A', bin_a), ('BBQ_B', bin_b), ('BBQ_C', bin_c)]; SIDE = lambda *n: [(k, V[k]) for k in n]
if WHAT == 'big': scene_bins([CAND]); sc.render.resolution_x, sc.render.resolution_y = 1800, 660; look((0, -.86, 1.52), (0, .004, .490), 62)
elif WHAT == 'near': scene_bins([[('BBQ_old', bin_old)]+CAND, SIDE('Mayo', 'HoneyMustard', 'SweetChilli', 'Avocado')]); sc.render.resolution_x, sc.render.resolution_y = 1500, 760; look((0, -1.30, 2.05), (0, .0, .486), 62)
elif WHAT == 'save':      # 명암을 빛 대신 면의 방향으로 셈하게 바꿔서, 다른 장면에 가져가도 같은 두 단이 나온다
    for n, fn in CAND: fn(bin_at(n, 0, 0, None))
    light = (Matrix.Rotation(math.pi/4, 3, 'X') @ Vector((-.42, .50, 1))).normalized()
    for m in bpy.data.materials:
        for s in [n for n in (m.node_tree.nodes if m.node_tree else ()) if n.type == 'SHADERTORGB']:
            nt = m.node_tree; b = s.outputs[0].links[0].to_node; g = nt.nodes.new('ShaderNodeNewGeometry'); d = nt.nodes.new('ShaderNodeVectorMath'); d.operation = 'DOT_PRODUCT'; d.inputs[1].default_value = light; nt.links.new(g.outputs['Normal'], d.inputs[0])
            for l in list(b.outputs[0].links): nt.links.new(d.outputs['Value'], l.to_socket)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ARGS[0], 'bbq.blend')); print('RESULT 저장'); os._exit(0)
shot({'big': '가까이.png', 'near': '나란히.png'}[WHAT]); print('RESULT 끝', WHAT)
