# 버섯과 루꼴라를 Unity로 내보낸다 (2026-12-31 사용자가 시안을 고름). 모양은 freshveg.py, 묶는 방법은 basicfoods_export.py 그대로. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/freshveg_export.py -- <출력 폴더> <mesh|icons>
#   mesh : Food_Fresh.fbx: Bin_*(통에 담긴 모습, 원점 = 통의 원점) One_*(키 한 번에 올라가는 한 몫, 바닥이 z=0) + Food_Fresh.png(왼쪽 절반은 밝은 색, 오른쪽 절반은 그늘 색). 자리는 Assets/_Project/Art/Food/Food_Fresh
#   icons: 주문서 아이콘 Icon_*.png (통에 담긴 모습을 위에서). 자리는 Assets/_Project/Art/UI/Icons/Ingredients
import sys, os
DST, WHAT_ = os.path.abspath(sys.argv[sys.argv.index('--')+1]), sys.argv[sys.argv.index('--')+2]; HERE_ = os.path.dirname(os.path.abspath(__file__))
sys.argv = sys.argv[:sys.argv.index('--')+1]+[DST, WHAT_]; read = lambda n: open(os.path.join(HERE_, n), encoding='utf-8').read()
ex, ss = read('basicfoods_export.py'), read('freshveg.py')
__file__ = os.path.join(HERE_, 'basicfoods_export.py'); exec(compile(ex[:ex.index('if ICONS:\n    sc.render')], 'export_head', 'exec'))
exec(compile(ss[ss.index('# FRESH-BEGIN'):ss.index('# FRESH-END')], 'freshveg.py', 'exec'))
FOODS, MEATS = FRESH, []
if ICONS: exec(compile(ex[ex.index('if ICONS:\n    sc.render'):ex.index('# --- 키 한 번에')], 'icons', 'exec'))   # 여기서 끝난다
exec(compile(ex[ex.index('# --- 색표'):ex.index('for name, e in groups():')].replace('HALF, OVER = 1024, 2', 'HALF, OVER = 128, 2'), 'export_gather', 'exec'))
OBJ = []
for n, fn in FRESH:
    for what in ('Bin', 'One'):
        e = bpy.data.objects.new(n, None); col.objects.link(e); name = f'{what}_{n}'
        if what == 'Bin': fn(e)
        else: one_fresh(n, e)
        me = gather(name, e)
        if what == 'One': me.transform(Matrix.Translation((0, 0, -min(v.co.z for v in me.vertices))))
        OBJ.append((name, me)); [bpy.data.objects.remove(o) for o in list(e.children_recursive)]; bpy.data.objects.remove(e)
a = np.ones((HALF, HALF*2, 4), np.float32); raw8 = lambda h: [int(h[i:i+2], 16)/255 for i in (0, 2, 4)]
for pair, i in CELLS.items():
    y = HALF-(i//COLS+1)*CELL; x = (i % COLS)*CELL
    for s in (0, 1): a[y:y+CELL, s*HALF+x:s*HALF+x+CELL, :3] = raw8(pair[s])
img = bpy.data.images.new('Food_Fresh', HALF*2, HALF); img.pixels.foreach_set(a.ravel()); img.filepath_raw = os.path.join(DST, 'Food_Fresh.png'); img.file_format = 'PNG'; img.save()
FINAL.name = 'Food_Fresh'; bpy.ops.object.select_all(action='DESELECT')
for name, me in OBJ: o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=os.path.join(DST, 'Food_Fresh.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_custom_props=False, bake_anim=False, path_mode='STRIP')
for n, m in OBJ: print('RESULT', n, len(m.polygons), [[round(f(v.co[i] for v in m.vertices), 3) for f in (min, max)] for i in range(3)])
print('RESULT 끝', len(CELLS), '색')
