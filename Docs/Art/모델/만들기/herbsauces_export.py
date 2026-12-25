# 약초 소스 두 가지를 Unity로 내보낸다 (2026-12-25). 모양은 herbsauces.py, 묶는 방법은 basicfoods_export.py 그대로
# 실행: blender -b --factory-startup -P herbsauces_export.py -- <출력 폴더>
#   Food_Herbs.fbx: Bin_*(통에 담긴 모습) One_*(뿌린 소스, 바닥이 z=0) Drip_*(덮은 뒤, 가운데 = 아래 빵 자른 면의 가운데)
#                   Star_<위의 이름>_번호 (Zippy의 반짝임. 따로 깜빡이게 하나씩, 가운데가 별의 가운데)
#   Food_Herbs.png: 왼쪽 절반은 밝은 색, 오른쪽 절반은 그늘 색 (Food_Basic과 같은 방식, _ShadeOffset 0.5)
import sys, os
DST = os.path.abspath(sys.argv[sys.argv.index('--')+1]); HERE_ = os.path.dirname(os.path.abspath(__file__))
sys.argv = sys.argv[:sys.argv.index('--')+1]+[DST, 'mesh']; read = lambda n: open(os.path.join(HERE_, n), encoding='utf-8').read()
ex, hs = read('basicfoods_export.py'), read('herbsauces.py')
__file__ = os.path.join(HERE_, 'basicfoods_export.py'); exec(compile(ex[:ex.index('if ICONS:\n    sc.render')], 'export_head', 'exec'))
exec(compile(hs[hs.index('NAVY = '):hs.index("if WHAT == 'bins'")], 'herbsauces.py', 'exec'))
exec(compile(ex[ex.index('# --- 색표'):ex.index('for name, e in groups():')].replace('HALF, OVER = 1024, 2', 'HALF, OVER = 128, 2'), 'export_gather', 'exec'))
_melt = melt
def melt(*a):   # 녹여 붙인 소스는 면이 많아 줄인다
    o = _melt(*a); d = o.modifiers.new('Less', 'DECIMATE'); d.ratio = .22; return o
OBJ = []
for kind in ('Sleepy', 'Zippy'):
    for what in ('Bin', 'One', 'Drip'):
        e = bpy.data.objects.new(kind, None); col.objects.link(e); name = f'{what}_{kind}'
        if what == 'Bin': bin_herb(kind)(e)
        elif what == 'One': herb_drizzle(e, kind)
        else: herb_drip(e, kind)
        bpy.context.view_layer.update(); stars = [o for o in e.children_recursive if o.name.startswith('Sparkle')]
        me = gather(name, e, stars); down = min(v.co.z for v in me.vertices) if what == 'One' else BH if what == 'Drip' else 0; T = Matrix.Translation((0, 0, -down)); me.transform(T)
        if what == 'One': print('LIFT', name, round(down, 4))
        OBJ.append((name, me, None))
        for i, s in enumerate(stars):
            q = layer(e, 'S'); q.matrix_world = s.matrix_world.copy(); c = sum((v.co for v in s.data.vertices), Vector())/len(s.data.vertices); s.data.transform(Matrix.Translation(-c)); q.matrix_world = s.matrix_world @ Matrix.Translation(c)
            bpy.context.view_layer.update(); s.parent = q; s.matrix_parent_inverse.identity(); s.matrix_basis.identity(); bpy.context.view_layer.update()
            OBJ.append((f'Star_{name}_{i}', gather(f'Star_{name}', q), T @ e.matrix_world.inverted() @ q.matrix_world))
        for o in list(e.children_recursive): bpy.data.objects.remove(o)
a = np.ones((HALF, HALF*2, 4), np.float32); raw8 = lambda h: [int(h[i:i+2], 16)/255 for i in (0, 2, 4)]
for pair, i in CELLS.items():
    y = HALF-(i//COLS+1)*CELL; x = (i % COLS)*CELL
    for s in (0, 1): a[y:y+CELL, s*HALF+x:s*HALF+x+CELL, :3] = raw8(pair[s])
img = bpy.data.images.new('Food_Herbs', HALF*2, HALF); img.pixels.foreach_set(a.ravel()); img.filepath_raw = os.path.join(DST, 'Food_Herbs.png'); img.file_format = 'PNG'; img.save()
FINAL.name = 'Food_Herbs'; bpy.ops.object.select_all(action='DESELECT')
for name, me, mat in OBJ:
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); o.select_set(True); bpy.context.view_layer.objects.active = o
    if mat: o.matrix_world = mat
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=os.path.join(DST, 'Food_Herbs.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_custom_props=False, bake_anim=False, path_mode='STRIP')
print('CELLS', len(CELLS)); print('RESULT', {n: len(m.polygons) for n, m, _ in OBJ}); print('DONE')
