# 1장 메뉴 6개를 새 재료 모양으로 찍는다: 위 줄 = 굽기 전(위 빵), 아래 줄 = 구운 뒤 + 야채·소스. 참치·에그마요는 덩어리 → 펴 바른 모양도 따로.
# 실행: blender -b --factory-startup -P menus_test.py -- <출력 폴더>
import bpy, sys, os, math
A = sys.argv[sys.argv.index('--')+1:]; OUT = A[0]; os.makedirs(OUT, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__))
sys.argv = sys.argv[:sys.argv.index('--')+1] + [OUT, 'unused.blend', 'none']
exec(compile(open(os.path.join(HERE, 'baguette.py'), encoding='utf-8').read(), 'baguette.py', 'exec'))
exec(compile(open(os.path.join(HERE, 'fillings.py'), encoding='utf-8').read(), 'fillings.py', 'exec'))

MENUS = [('햄', {'Ham': 4, 'American': 2}, ['Cucumber', 'Pickle'], ['Mayo']),
         ('칠면조', {'Turkey': 4, 'American': 2}, ['Cucumber', 'GreenPepper'], ['SweetChilli']),
         ('베이컨', {'Bacon': 4, 'Cheddar': 2}, ['Pickle'], ['BBQ', 'Mayo']),
         ('참치', {'Tuna': 2, 'American': 2}, ['Cucumber'], ['Mayo']),
         ('에그', {'EggMayo': 3, 'American': 1}, [], ['Mayo']),
         ('이탈리안', {'Ham': 2, 'Pepperoni': 3, 'Salami': 3, 'American': 2}, ['GreenPepper', 'Pickle'], ['SweetChilli'])]
def rm(o):
    for c in list(o.children): rm(c)
    bpy.data.objects.remove(o)
def top(root, cooked, items):
    h = layer(root, 'TopHalf'); b = half('BreadTop', True, h, [CRUST_T, CRUMB_T] if cooked else None); b.rotation_euler = (math.pi, 0, 0)
    for n, c in items.items():
        f, z, sp = MEATS[n]; e = layer(h, 'Layer_'+n, z)
        for i, x in enumerate(place(c, sp)): f(e, i, x, cooked)
    return h
def menu(name, items, veg_, sauces, cooked):
    root = bpy.data.objects.new(name, None); col.objects.link(root); b = bottom_half(root, cooked)
    if cooked:
        veg(b, 9); vg = [o for o in b.children if o.name.startswith('Veg')][0]
        for l in list(vg.children):
            n = l.name.split('.')[0][6:]
            if n not in ['Lettuce', 'Tomato', 'Onion'] + veg_ and not (n == 'Sauce' and 'Mayo' in sauces): rm(l)
        for k, s in enumerate(x for x in sauces if x != 'Mayo'): (bbq if s == 'BBQ' else chilli)(layer(vg, 'Layer_'+s, .066+.004*k))
    hinge(b, cooked, [(0, TH)]); t = top(root, cooked, items); t.location, t.rotation_euler = OPEN; return root
for i, (n, it, vg_, sa) in enumerate(MENUS):
    menu('Raw_'+n, it, vg_, sa, False).location = (-3.0+1.2*i, 1.0, 0)
    menu('Cook_'+n, it, vg_, sa, True).location = (-3.0+1.2*i, -1.0, 0)
# 참치·에그마요: 덩어리 → 펴 바름
for j, (f, n) in enumerate(((tuna, 'Tuna'), (eggmayo, 'EggMayo'))):
    e = layer(bpy.data.objects.new('S'+n, None), 'L'); col.objects.link(e.parent); e.parent.location = (-.25+.5*j, -3, 0); e.parent.rotation_euler = (0, 0, 0)
    f(e, 0, -.09, False, True); f(e, 0, .09, False)
light('AREA', (-2.2, -2.4, 2.8), 75, (1, .90, .78), 2, (0, 0, .1)); light('AREA', (2.6, -.8, 2.2), 32, (1, .82, .66), 2, (0, 0, .1))
ee = sc.eevee
for k, v in (('use_raytracing', True), ('use_gtao', True), ('gtao_distance', .05), ('fast_gi_distance', .05)):
    try: setattr(ee, k, v)
    except Exception: pass
sc.render.resolution_x, sc.render.resolution_y = 900, 640
names = []
for i, (n, *_) in enumerate(MENUS):
    x = -3.0+1.2*i
    look((x+.15, 1.0-.75, .95), (x, 1.0+.10, .05), 50); shot(f'r_{i}.png')
    look((x+.15, -1.0-.75, .95), (x, -1.0+.10, .05), 50); shot(f'c_{i}.png')
look((0, -3.9, .55), (0, -3, .02), 40); sc.render.resolution_x, sc.render.resolution_y = 1400, 600; shot('scoop.png')
import numpy as np
W, H = 600, 427; img = np.ones((H*2, W*6, 4), np.float32)
for i in range(6):
    for r, p in enumerate(('c', 'r')):
        im = bpy.data.images.load(os.path.join(OUT, f'{p}_{i}.png')); im.scale(W, H)
        img[r*H:(r+1)*H, i*W:(i+1)*W] = np.array(im.pixels[:], np.float32).reshape(H, W, 4); bpy.data.images.remove(im)
cm = bpy.data.images.new('cmp', W*6, H*2); cm.pixels.foreach_set(img.ravel()); cm.filepath_raw = os.path.join(OUT, '메뉴6.png'); cm.file_format = 'PNG'; cm.save()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'menus_test.blend'))
print('DONE')
