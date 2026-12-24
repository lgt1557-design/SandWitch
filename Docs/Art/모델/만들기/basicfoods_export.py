# 1스테이지 재료와 빵을 Unity로 내보낸다. 모양은 basicfoods.py 그대로이고 여기서는 가볍게 만들어 묶기만 한다.
# 실행: blender -b --factory-startup -P basicfoods_export.py -- <출력 폴더> <mesh|icons>
#   mesh : Food_Basic.fbx(통에 담긴 모습 Bin_*, 키 한 번에 올라가는 한 몫 One_*, 빵 Bread*) + Food_Basic.png, Food_Basic_Toasted.png
#   icons: 주문서 아이콘 Icon_*.png (통에 담긴 모습을 위에서)
# 그림 한 장의 왼쪽 절반은 밝은 색, 오른쪽 절반은 같은 자리의 그늘 색 (Toon Prop의 _ShadeOffset = 0.5).
#   재료는 납작한 색이라 색표의 한 칸만 가리키고, 무늬가 있는 빵만 굽는다. 외곽선은 셰이더가 그리므로 뺀다.
import bpy, bmesh, sys, os, math, random
import numpy as np
from mathutils import Vector, Matrix
ARGS = sys.argv[sys.argv.index('--')+1:]; DST, WHAT = ARGS[0], ARGS[1]
HERE = os.path.dirname(os.path.abspath(__file__)); ICONS = WHAT == 'icons'
sys.argv = sys.argv[:sys.argv.index('--')+1] + [DST, 'none']
src = open(os.path.join(HERE, 'basicfoods.py'), encoding='utf-8').read()
src = src[:src.index("ONLY = None\nif MODE in")]   # 만드는 함수까지만 쓰고 장면은 만들지 않는다
SPEC = {}
src = src.replace('def toon(', 'def _toon(', 1).replace("def plain(n, c):", "def toon(n, lit, shade, lit2=None, edge=.62, layers=()): m = _toon(n, lit, shade, lit2, edge, layers); SPEC[m.name] = (lit, shade, lit2, layers); return m\ndef plain(n, c):", 1)
if not ICONS: src = src.replace("def flat(n, pts", "def ink(o, w=0, m=None): return o\ndef flat(n, pts", 1)
__file__ = os.path.join(HERE, 'basicfoods.py')
exec(compile(src, 'basicfoods.py', 'exec'))
if not ICONS:
    _lump = lump_c
    def lump_c(p, loc, s, m, rnd, w=.0010, im=None, sub=2): return _lump(p, loc, s, m, rnd, w, im, 2)   # 게임에서는 작게 보인다

if ICONS:
    sc.render.resolution_x = sc.render.resolution_y = 256; sc.render.film_transparent = True; sc.render.image_settings.color_mode = 'RGBA'
    sun(Vector((-.42, .50, 1))); cam = bpy.data.cameras.new('Icon'); cam.type = 'ORTHO'; cam.ortho_scale = .212; co = bpy.data.objects.new('Icon', cam); col.objects.link(co); co.location = (0, 0, 1); sc.camera = co
    for n, fn in FOODS + MEATS:
        e = bin_at(n, 0, 0, None); fn(e); bpy.context.view_layer.update()
        sc.render.filepath = os.path.join(DST, f'Icon_{n}.png'); bpy.ops.render.render(write_still=True)
        for o in list(e.children_recursive): bpy.data.objects.remove(o)
    print('DONE icons'); sys.exit()

# --- 키 한 번에 올라가는 한 몫: 빵의 앞뒤를 채우고 길이는 0.15m쯤. 자리와 층은 샌드위치 그림(top_filling, filling)과 같다
T_ = .10
def one_meat(n, e):
    if n == 'Ham': ham_c(e, (-.012, .034, .001), (0, 0, -.10), 0, .072); ham_c(e, (.012, -.034, .012), (0, 0, .08), 5, .070)
    elif n == 'Turkey': turkey_c(e, (-.014, .040, .001), (.04, -.03, .3), 0, .066); turkey_c(e, (.014, -.022, .012), (.04, -.03, -.4), 5, .066)
    elif n == 'RoastBeef': beef_c(e, (-.012, .046, .001), (.05, 0, -.12), 0, .074); beef_c(e, (.014, -.028, .016), (.05, 0, .10), 5, .074)
    elif n == 'Salami':
        for i in range(2): salami_c(e, (-.040+.080*i, .048, .001+.004*i), (0, 0, i*.7), i, .050); salami_c(e, (-.034+.080*i, -.026, .009+.004*i), (0, 0, i+1), i+6, .050)
    elif n == 'Pepperoni':
        for i in range(2): pepperoni_c(e, (-.034+.066*i, .064, .001+.004*i), (.05, 0, i), i, .040); pepperoni_c(e, (-.022+.066*i, .010, .010+.004*i), (.05, 0, i+.5), i+3, .040); pepperoni_c(e, (-.038+.066*i, -.044, .019+.004*i), (.05, 0, i+.2), i+6, .040)
    elif n == 'Chicken':
        for i in range(3): chicken_c(e, (.057-.057*i, .006, .008+.001*(i % 2)), (.09, -.09, -.95+.05*math.sin(i*3)), i, .092)
    elif n == 'Bacon':
        for i in range(3): bacon_c(e, (.008*(i-1), -.050+.054*i, .004+.002*i), (0, 0, math.pi/2+(.05, -.04, .03)[i]), i, .180, .046)
    elif n == 'Tuna': tuna_spread(e, .092, 14)
    elif n == 'EggMayo': egg_spread(e, X=.092, k1=20, k2=15)
    elif n == 'Mozzarella': moz_sprinkle(e, .002, X=.078, k=62)
    elif n in ('American', 'Cheddar'):
        s, f = (AMS, AMF) if n == 'American' else (CDS, CDF)
        for i in range(2): triangle_c(e, (-.054+.108*i, .004, .003*i), (0, 0, (math.pi if i else 0)+.05), s, f, .104)
def one_veg(n, e):
    if n == 'Lettuce':
        for i in range(2): leaf_c(e, (-.038+.075*i, -.045+.010*i, .010+.004*i), (T_, 0, math.pi+.25*math.sin(i*2)), .86, i, LEAF2 if i else None)
    elif n == 'Tomato':
        for i in range(2): tomato_c(e, (-.043+.086*i, -.046, .024+.003*i), (T_, .10, i*.8), .043, i)
    elif n == 'Cucumber':
        for i in range(2): cucumber_c(e, (-.040+.080*i, .014, .034+.003*i), (T_, -.10, i), i, .037)
    elif n == 'Pickle':
        for i in range(2): pickle_c(e, (-.042+.084*i, -.050, .026+.003*i), (T_, .05, i*.8), i, .040)
    elif n == 'GreenPepper':
        for i in range(2): pepper_c(e, (-.044+.088*i, .006, .038+.003*i), (T_, .05, i*.9), i, .048)
    elif n == 'Onion':
        for i in range(2): onion_c(e, (-.040+.080*i, -.030+.012*i, .046+.003*i), (T_, .06, i), i, .040)
    elif n == 'Avocado':
        for i in range(2): avocado_c(e, (-.042+.084*i, -.018, .056), (T_, 0, .3-.3*i), i, .82)
    elif n == 'Jalapeno':
        for i in range(2): jalapeno_c(e, (-.037+.074*i, -.030+.012*i, .054), (T_, 0, i*1.1), i, .029)
    elif n == 'Olive':
        for i in range(3): olive_c(e, (-.050+.050*i, -.058+.055*(i % 2), .062), (T_+.05, 0, 0), i, .019)
    else: drizzle(e, {'Mayo': MAY2, 'HoneyMustard': HONL, 'SweetChilli': CHIL}[n], .080, -.235, .235, -.022, .030)

def groups():
    for n, fn in FOODS + MEATS: e = bin_at(n, 0, 0, None); fn(e); yield 'Bin_'+n, e
    for n, _ in MEATS: e = bpy.data.objects.new(n, None); col.objects.link(e); one_meat(n, e); yield 'One_'+n, e
    for n, _ in FOODS: e = bpy.data.objects.new(n, None); col.objects.link(e); one_veg(n, e); yield 'One_'+n, e

# --- 색표: 재질마다 한 칸 (밝은 색은 왼쪽 절반, 그늘 색은 오른쪽 절반)
HALF, OVER = 1024, 2; CELL = 16; COLS = HALF//CELL; CELLS = {}
def cell(pair):
    i = CELLS.setdefault(pair, len(CELLS)); return ((i % COLS+.5)*CELL/HALF*.5, 1-(i//COLS+.5)*CELL/HALF)
def outward(name, c):   # 얇은 조각(펜 선, 납작한 도형)이 바라봐야 할 쪽
    if name.startswith('BreadTop'): return Vector((0, c.y, c.z+.02))
    if name.startswith('BreadBottom'): return Vector((0, c.y, c.z+.02))
    return Vector((0, 0, 1))
def gather(name, e, skip=()):
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); inv = e.matrix_world.inverted(); bm = bmesh.new(); uv = bm.loops.layers.uv.new('UVMap')
    for o in e.children_recursive:
        if o.type != 'MESH' or o in skip: continue
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); tone_ = [d.value for d in me.attributes['tone'].data] if 'tone' in me.attributes else None
        keep = me.uv_layers.get('Bread'); t = bmesh.new(); t.from_mesh(me); tu = t.loops.layers.uv.get('Bread'); mats = [m.name for m in me.materials]; t.faces.ensure_lookup_table()
        nu = t.loops.layers.uv.new('UVMap') if 'UVMap' not in t.loops.layers.uv else t.loops.layers.uv['UVMap']; tu = t.loops.layers.uv.get('Bread')
        for f in t.faces:
            lit, sh, l2, lay = SPEC[mats[min(f.material_index, len(mats)-1)]]
            if l2 and tone_ and sum(tone_[v.index] for v in f.verts)/len(f.verts) > .5: lit, sh = l2
            c = None if tu else cell((lit, sh))
            for l in f.loops: l[nu].uv = l[tu].uv if tu else c
        t.transform(inv @ o.matrix_world); t.normal_update()
        if any(len(ed.link_faces) == 1 for ed in t.edges) and len(t.faces) < 40 and not tu:   # 한 면짜리 조각은 뒤집혀 있으면 게임에서 안 보인다
            s = sum((f.normal*f.calc_area() for f in t.faces), Vector()); c = sum((v.co for v in t.verts), Vector())/len(t.verts)
            if s.dot(outward(name, c)) < 0: bmesh.ops.reverse_faces(t, faces=t.faces)
        edge = [ed for ed in t.edges if len(ed.link_faces) == 1]
        if name[4:] in dict(MEATS) and name.startswith('One_') and edge and max(v.co.z for v in t.verts)-min(v.co.z for v in t.verts) > .003 and len(t.faces) >= 8:   # 밑이 뚫린 조각은 덮었을 때 외곽선 색이 비쳐 까맣게 보인다 → 막는다 (야채는 고리가 메워지므로 빼고, 밑이 보일 일도 없다)
            for f in bmesh.ops.holes_fill(t, edges=edge, sides=0)['faces']:
                FILLED[name] = FILLED.get(name, 0)+1
                for l in f.loops:
                    near = [q for q in l.vert.link_loops if q.face != f]
                    if near: l[nu].uv = near[0][nu].uv
            t.normal_update()
        if tu: t.loops.layers.uv.remove(t.loops.layers.uv['Bread'])
        for x in [x for x in t.loops.layers.uv if x.name != 'UVMap']: t.loops.layers.uv.remove(x)
        me2 = bpy.data.meshes.new('t'); t.to_mesh(me2); t.free()
        for p in me2.polygons: p.material_index = 0
        bm.from_mesh(me2); bpy.data.meshes.remove(me2)
    out = bpy.data.meshes.new(name); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(out); bm.free(); out.materials.clear(); out.materials.append(FINAL)
    out.set_sharp_from_angle(angle=math.radians(50)); return out
FINAL = bpy.data.materials.new('Food_Basic'); LOW = {}; LIFT = {}; FILLED = {}
for name, e in groups():
    LOW[name] = gather(name, e)
    if name.startswith('One_'):   # 쌓이는 높이는 SandwichLook이 정하므로 모형은 바닥(z=0)에 붙인다
        z = min(v.co.z for v in LOW[name].vertices); LOW[name].transform(Matrix.Translation((0, 0, -z))); LIFT[name[4:]] = round(z, 4)
    for o in list(e.children_recursive): bpy.data.objects.remove(o)

# --- 빵: 겉면과 자른 면을 반듯하게 펼치고 굽는다. 빵 가운데 x=0, 자른 면 z=0
PPM = 1/1.32; ROW = [.0, .265, .465, .690]; H_ = [.255, .190, .215, .190]   # 겉면(위 빵), 자른 면, 겉면(아래 빵), 자른 면
def unwrap(o, top, kind):
    me = o.data; ux = me.uv_layers.new(name='Bread'); xo = .34 if kind == 'white' else 1.0; r0 = 0 if top else 2; H = TH if top else BH
    for f in me.polygons:
        cut = f.material_index == 1
        for li in f.loop_indices:
            x, y, z = me.vertices[me.loops[li].vertex_index].co
            v = (y/HW+1)/2*.18+.005 if cut else math.atan2(abs(z)/H, -y/HW)/math.pi*(H_[r0]-.01)+.005
            ux.data[li].uv = ((x+xo)*PPM, .015+(ROW[r0+(1 if cut else 0)]+v)*PPM)
IMG = {}
def bake_bread(objs, cooked):
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 1; sc.render.bake.margin = 12; sc.render.bake.use_clear = False; S = HALF*OVER; res = []
    for side in (0, 1):
        img = bpy.data.images.new(f'b{cooked}{side}', S, S)
        for o, kind in objs:
            slots = []
            for m in LOAF[kind, cooked]:
                lit, sh, l2, lay = SPEC[m.name]; c = (lit, sh)[side]; q = _toon('bake', c, c, None, .5, [(*l[:4], l[4+side], l[4+side]) for l in lay]); t = q.node_tree.nodes.new('ShaderNodeTexImage'); t.image = img; q.node_tree.nodes.active = t; slots.append(q)
            for i, q in enumerate(slots): o.data.materials[i] = q
            o.data.uv_layers.active = o.data.uv_layers['Bread']
            bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type='EMIT')
            for i, m in enumerate(LOAF[kind, 0]): o.data.materials[i] = m
        a = np.empty(S*S*4, np.float32); img.pixels.foreach_get(a); res.append(a.reshape(HALF, OVER, HALF, OVER, 4).mean((1, 3))[..., :3])
    return res
breads, todo = [], []
for kind in ('white', 'wheat'):
    root = bpy.data.objects.new('B', None); col.objects.link(root); global_mats = LOAF[kind, 0]; OAT = OATM; sh, cs = PENB[kind, 0]
    for top in (False, True):
        e = layer(root, 'E'); o = half('Loaf', top, e, list(global_mats)); pen_bread(o, top, sh, cs)
        if top and kind == 'wheat': oats(o)
        unwrap(o, top, kind); breads.append((o, kind)); todo.append(('Bread'+('Top' if top else 'Bottom')+'_'+kind.capitalize(), e, o, top))
baked = {c: bake_bread(breads, c) for c in (0, 1)}
for name, e, o, top in todo:
    d = o.modifiers.new('Less', 'DECIMATE'); d.ratio = .55 if top else .8
    if top: e.rotation_euler = (0, 0, 0)
    me = gather(name, e)
    if top: me.transform(Matrix.Rotation(math.pi, 4, 'X'))   # 펼쳤을 때의 방향: 자른 면이 위
    LOW[name] = me

# --- 그림 저장. 구운 그림에서는 고기와 치즈도 조금 노릇해진다
COOK = np.array((.94, .84, .72))

for cooked, fn in ((0, 'Food_Basic'), (1, 'Food_Basic_Toasted')):
    a = np.ones((HALF, HALF*2, 4), np.float32); raw8 = lambda h: [int(h[i:i+2], 16)/255 for i in (0, 2, 4)]
    for s in (0, 1): a[:, s*HALF:(s+1)*HALF, :3] = baked[cooked][s]   # 8비트 그림의 값은 이미 화면 색이라 바꾸지 않는다
    for pair, i in CELLS.items():
        y = HALF-(i//COLS+1)*CELL; x = (i % COLS)*CELL
        for s in (0, 1): a[y:y+CELL, s*HALF+x:s*HALF+x+CELL, :3] = np.array(raw8(pair[s]))*(COOK if cooked else 1)
    img = bpy.data.images.new(fn, HALF*2, HALF); img.pixels.foreach_set(a.ravel()); img.filepath_raw = os.path.join(DST, fn+'.png'); img.file_format = 'PNG'; img.save()

# --- 빵의 UV는 왼쪽 절반으로 (색표 칸은 이미 왼쪽)
for name, me in LOW.items():
    if name.startswith('Bread'):
        for l in me.uv_layers['UVMap'].data:
            if l.uv.y < .80: l.uv.x *= .5
objs = []
for name, me in LOW.items(): o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); objs.append(o)
bpy.ops.object.select_all(action='DESELECT')
for o in objs: o.select_set(True)
bpy.context.view_layer.objects.active = objs[0]
bpy.ops.export_scene.fbx(filepath=os.path.join(DST, 'Food_Basic.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_custom_props=False, bake_anim=False, path_mode='STRIP')
print('FILLED', FILLED); print('LIFT', LIFT); print('CELLS', len(CELLS)); print('RESULT', {n: len(m.polygons) for n, m in LOW.items()}); print('DONE mesh')
