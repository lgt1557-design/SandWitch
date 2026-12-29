# 확정한 우리 가게 앞면(C 세모 앞면)과 광장 바닥(B 막돌), 이웃집 둘, 작은 소품, 팁 항아리(A), 진열대의 재료(A)를 게임용 파일로 저장한다. blender -b --factory-startup -P front_export.py [-- 앞면|바닥|집|소품|항아리|재료]
import sys, os, math; ME_ = os.path.dirname(os.path.abspath(__file__)); WHAT = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['앞면', '바닥', '집', '소품', '항아리', '재료']; __file__ = os.path.join(ME_, 'village_export.py')
exec(compile(open(__file__, encoding='utf-8').read().split('bpy.ops.wm.read_factory')[0], '저장', 'exec'))
import front as fr, bmesh, numpy as np
from mathutils import Matrix, Vector
SIGNS = '30485936f4f553542a755bcc78e1b55d'      # 게임의 간판·등불 재질 M_Shop_Signs
DIRT = next(l.split()[1] for l in open(ART + '/Forest/T_Forest_Dirt.png.meta') if l.startswith('guid'))
def texture(n, im): im.filepath_raw = f'{OUT}/T_Village_{n}_Color.png'; im.file_format = 'PNG'; im.save(); meta('T_Shop_Bar_Color.png.meta', f'T_Village_{n}_Color.png.meta', (BAR_TEX, gid('T' + n)))
FLOOR = open(ART + '/Shop/Materials/M_Shop_Floor_Kitchen.mat', encoding='utf-8').read(); FT = open(ART + '/Shop/T_Shop_Floor_Kitchen_Color.png.meta', encoding='utf-8').read().split('guid: ')[1][:32]
def material(n, floor=False, tex=None, tint=None):
    m = 'M_Village_' + n; meta('Materials/M_Shop_Bar.mat.meta', f'Materials/{m}.mat.meta', (BAR_MAT, gid(m)))
    if not floor: return meta('Materials/M_Shop_Bar.mat', f'Materials/{m}.mat', ('M_Shop_Bar', m), (BAR_TEX, gid('T' + n)))
    t = FLOOR.replace('M_Shop_Floor_Kitchen', m).replace(FT, tex or gid('T' + n)); assert m in t and (tex or gid('T' + n)) in t
    if tint: a = '_BaseColor: {r: 1, g: 1, b: 1, a: 1}'; assert a in t; t = t.replace(a, '_BaseColor: {r: %g, g: %g, b: %g, a: 1}' % tint)
    text(f'{OUT}/Materials/{m}.mat', t)
def fbx(name, objs, mats): export(objs, f'{OUT}/{name}.fbx'); meta('Prop_Bar.fbx.meta', name + '.fbx.meta', (ENTRY, ''.join(ENTRY.replace('M_Shop_Bar', m).replace(BAR_MAT, g) for m, g in mats)), (BAR_FBX, gid(name)))
def dress(o, m): o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m)); return o
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
if '앞면' in WHAT:
    b, c = vg.V(), vg.V(); P = fr.shop_C(b, c, random.Random(1)); L = []
    for q, old, n, st, k in ((b, '앞벽C', 'ShopFront', fr.WALL, 'wall'), (c, '지붕C', 'ShopRoof', vg.WOOD, 'prop')):      # 시안과 같은 이름으로 칠해야 선이 똑같이 나온다
        o, im = vg.bake(q, old, 2048, st, k); o.name = o.data.name = n; texture(n, im); material(n); L.append(dress(o, 'M_Village_' + n))
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=ART + '/Shop/Env_Shop.fbx'); new = [o for o in bpy.data.objects if o not in before]; sg = next(o for o in new if o.name == 'Signs')
    def piece(x0, x1):
        m = bmesh.new(); m.from_mesh(sg.data); m.transform(sg.matrix_world); bmesh.ops.delete(m, geom=[f for f in m.faces if not x0 < -f.calc_center_median().x < x1], context='FACES'); v = np.array([q.co for q in m.verts]); m.transform(Matrix.Translation(-Vector(((v[:, 0].min()+v[:, 0].max())/2, v[:, 1].min(), (v[:, 2].min()+v[:, 2].max())/2)))); return m
    X, Y, Z, t = P['sign']; out = bmesh.new()
    for m, M in [(piece(-1.8, 1.8), Matrix.Translation((X, Y, Z)) @ Matrix.Rotation(math.radians(t), 4, 'X'))] + [(piece(3.6, 4.8), Matrix.Translation((a, .1, h))) for a, h in P['lamps']]:
        m.transform(M); me = bpy.data.meshes.new('t'); m.to_mesh(me); out.from_mesh(me)
    me = bpy.data.meshes.new('ShopSign'); out.to_mesh(me); [bpy.data.objects.remove(o) for o in new]; o = bpy.data.objects.new('ShopSign', me); sc.collection.objects.link(o); L.append(dress(o, 'M_Shop_Signs'))
    fbx('Prop_ShopFront', L, [('M_Village_ShopFront', gid('M_Village_ShopFront')), ('M_Village_ShopRoof', gid('M_Village_ShopRoof')), ('M_Shop_Signs', SIGNS)]); print('RESULT 앞면', [len(o.data.loop_triangles) or o.data.calc_loop_triangles() or len(o.data.loop_triangles) for o in L])
if '바닥' in WHAT:
    b = vg.V(); fr.floor_B(b, random.Random(8)); o, im = vg.bake(b, '바닥B', 4096, fr.SHOP['A'], 'floor_stone')
    # 위에서 똑바로 내려다본 그림 한 장으로 굽는다. 빛 없이 색만
    W, HH, CY = 25.2, 13.2, .7; N = 72; ring = lambda z: [(12.35*math.cos(i/N*math.tau), CY + 6.42*math.sin(i/N*math.tau), z) for i in range(N)]
    def glow(o, img=None, col=None):
        m = bpy.data.materials.new('빛'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); e = t.nodes.new('ShaderNodeEmission'); u = t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(e.outputs[0], u.inputs[0]); i = t.nodes.new('ShaderNodeTexImage'); i.image = img; t.links.new(i.outputs[0], e.inputs[0]); o.data.materials.clear(); o.data.materials.append(m)
    base = bpy.data.images.new('이음새', 4, 4); base.pixels = [*vg.ink.hexa('695D51'), 1]*16; glow(o, im)
    me = bpy.data.meshes.new('밑'); me.from_pydata([(-W, -HH, -.02), (W, -HH, -.02), (W, HH, -.02), (-W, HH, -.02)], [], [(0, 1, 2, 3)]); me.uv_layers.new(); under = bpy.data.objects.new('밑', me); sc.collection.objects.link(under); glow(under, base)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = W; cam.location = (0, CY, 5)
    sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x, sc.render.resolution_y = 4096, round(4096*HH/W); sc.render.resolution_percentage = 100; sc.view_settings.view_transform = 'Standard'; sc.render.dither_intensity = 0; sc.render.image_settings.color_mode = 'RGB'; sc.eevee.taa_render_samples = 32
    sc.render.filepath = f'{OUT}/T_Village_Plaza_Color.png'; bpy.ops.render.render(write_still=True); meta('T_Shop_Bar_Color.png.meta', 'T_Village_Plaza_Color.png.meta', (BAR_TEX, gid('TPlaza')))
    for q in (o, under, cam): bpy.data.objects.remove(q)
    def flat(n, polys, uv, m):
        me = bpy.data.meshes.new(n); v = [p for q in polys for p in q]; f = []; k = 0
        for q in polys: f.append(tuple(range(k, k+len(q)))); k += len(q)
        me.from_pydata(v, [], f); bm = bmesh.new(); bm.from_mesh(me); [x.normal_flip() for x in bm.faces if (x.normal_update() or x.normal.z) < 0]; bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(me); l = me.uv_layers.new(name='UVMap')
        for x in me.loops: l.data[x.index].uv = uv(*me.vertices[x.vertex_index].co)
        q = bpy.data.objects.new(n, me); sc.collection.objects.link(q); return dress(q, m)
    U = lambda x, z, y: (-x, -z, y); tile = lambda x, y, z: (-x/5, -y/5)
    def band(z0, z1, s): X = np.linspace(-45, 45, 140); return [(x, z0+.12*math.sin(x*1.3+s)+.07*math.sin(x*3.1)) for x in X] + [(x, z1+.12*math.sin(x*1.1+s)+.07*math.sin(x*2.7+1)) for x in X[::-1]]
    blob = [(12.75*q*math.cos(t), -.7+6.85*q*math.sin(t)) for n in range(72) for t in [n/72*6.2832] for q in [1+.012*math.sin(5*t+2)+.012*.8*math.sin(11*t+4)]]
    L = [flat('Grass', [[U(x, z, -.03) for x, z in ((-45, -30), (45, -30), (45, 45), (-45, 45))]], tile, 'M_Village_Grass'), flat('Dirt', [[U(x, z, -.02) for x, z in P] for P in (band(-2.6, .8, 1), blob)], tile, 'M_Village_Dirt'), flat('Plaza', [ring(0)], lambda x, y, z: (x/W+.5, (y-CY)/HH+.5), 'M_Village_Plaza')]
    material('Plaza', True); material('Grass', True, DIRT, (.50, .84, .56)); material('Dirt', True, DIRT, (.74, .74, .74))
    fbx('Env_VillageGround', L, [(m, gid(m)) for m in ('M_Village_Grass', 'M_Village_Dirt', 'M_Village_Plaza')]); print('RESULT 바닥', [len(o.data.polygons) for o in L])
if '집' in WHAT:
    for n, (w, roof, *k) in fr.HOUSES.items():
        b, c = vg.V(), vg.V(); fr.house(b, c, random.Random(3), w, getattr(vg, roof, roof), *k); L = []; N = []
        for q, m, st, kind in ((b, n, fr.WALL, 'wall'), (c, n + 'Roof', vg.WOOD, 'prop')): o, im = vg.bake(q, m, 2048, st, kind); o.name = o.data.name = m; texture(m, im); material(m); L.append(dress(o, 'M_Village_' + m)); N.append(('M_Village_' + m, gid('M_Village_' + m)))
        fbx('Prop_' + n, L, N)
if '소품' in WHAT:      # 한꺼번에 칠해서 그림과 재질 하나를 함께 쓰고, 하나씩 떼어 따로 저장한다
    P = [('Bench', vg.bench), ('LampPost', vg.lamp), ('Fence', vg.fence), ('Barrel', vg.barrel), ('Crate', vg.crate)]; GAP = 10; b = vg.V(); real = vg.V.add
    for i, (n, f) in enumerate(P): vg.V.add = lambda s, v, fc, c, k=1.0, d=i*GAP: real(s, [Vector(p) + Vector((d, 0, 0)) for p in v], fc, c, k); f(b, random.Random(3))
    vg.V.add = real; o, im = vg.bake(b, 'Props', 2048); texture('Props', im); material('Props'); dress(o, 'M_Village_Props')
    for i, (n, f) in enumerate(P):
        m = bmesh.new(); m.from_mesh(o.data); bmesh.ops.delete(m, geom=[q for q in m.faces if abs(q.calc_center_median().x - i*GAP) > GAP/2], context='FACES'); m.transform(Matrix.Translation((-i*GAP, 0, 0))); me = bpy.data.meshes.new('Prop_' + n); m.to_mesh(me); q = bpy.data.objects.new('Prop_' + n, me); sc.collection.objects.link(q); dress(q, 'M_Village_Props')
        fbx('Prop_' + n, [q], [('M_Village_Props', gid('M_Village_Props'))]); me.calc_loop_triangles(); print('RESULT 소품', n, len(me.loop_triangles), [round(v, 2) for v in q.dimensions])
if '항아리' in WHAT:
    import jar, goods
    o, im = vg.bake(jar.make('A'), '항아리A', 1024, goods.FOOD); o.name = o.data.name = 'Prop_TipJar'; texture('TipJar', im); material('TipJar'); dress(o, 'M_Village_TipJar'); fbx('Prop_TipJar', [o], [('M_Village_TipJar', gid('M_Village_TipJar'))]); print('RESULT 항아리', [round(v, 3) for v in o.dimensions])
if '재료' in WHAT:      # 원점은 진열대와 같다: 진열대와 같은 자리에 놓으면 판 위에 올라간다
    import goods; L = []
    for q, n, st in zip(goods.final(), ('StallBoxes', 'StallFood'), (vg.WOOD, goods.FOOD)): o, im = vg.bake(q, n, 2048, st); o.name = o.data.name = n; texture(n, im); material(n); L.append(dress(o, 'M_Village_' + n))
    fbx('Prop_StallGoods', L, [(m, gid(m)) for m in ('M_Village_StallBoxes', 'M_Village_StallFood')])
