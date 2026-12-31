# 고른 BBQ 통 A(2026-12-31 사용자)를 Unity로 내보낸다. 모양은 BBQ통/bbq.py의 bin_a, 묶는 방법은 freshveg_export.py 그대로. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/bbq_export.py -- <출력 폴더> <mesh|icons>
#   mesh : Food_BBQ.fbx(Bin_BBQ, 원점 = 통의 원점) + Food_BBQ.png(왼쪽 절반은 밝은 색, 오른쪽 절반은 그늘 색). 자리는 Assets/_Project/Art/Food/Food_BBQ
#   icons: 주문서 아이콘 Icon_BBQ_Pepper.png (통에 담긴 모습을 위에서). 자리는 Assets/_Project/Art/UI/Icons/Ingredients
# 샌드위치에 짜는 모습은 소스들이 함께 쓰는 모형이라 만들지 않는다.
import sys, os
DST, WHAT_ = os.path.abspath(sys.argv[sys.argv.index('--')+1]), sys.argv[sys.argv.index('--')+2]; HERE_ = os.path.dirname(os.path.abspath(__file__))
sys.argv = sys.argv[:sys.argv.index('--')+1]+[DST, WHAT_]; read = lambda n: open(os.path.join(HERE_, n), encoding='utf-8').read()
ex, ss = read('basicfoods_export.py'), read('BBQ통/bbq.py'); cut = lambda s, a, b: s[s.index(a):s.index(b)]
__file__ = os.path.join(HERE_, 'basicfoods_export.py'); exec(compile(ex[:ex.index('if ICONS:\n    sc.render')], 'export_head', 'exec'))
exec(compile(cut(ss, '# BBQ-BEGIN', '# BBQ-END'), 'bbq.py', 'exec'))
FOODS, MEATS = [('BBQ_Pepper', bin_a)], []
if ICONS: exec(compile(cut(ex, 'if ICONS:\n    sc.render', '# --- 키 한 번에'), 'icons', 'exec'))   # 여기서 끝난다
exec(compile(cut(ex, '# --- 색표', 'for name, e in groups():').replace('HALF, OVER = 1024, 2', 'HALF, OVER = 128, 2'), 'export_gather', 'exec'))
e = bpy.data.objects.new('BBQ', None); col.objects.link(e); bin_a(e); me = gather('Bin_BBQ', e); FINAL.name = 'Food_BBQ'
a = np.ones((HALF, HALF*2, 4), np.float32); raw8 = lambda h: [int(h[i:i+2], 16)/255 for i in (0, 2, 4)]
for pair, i in CELLS.items():
    y = HALF-(i//COLS+1)*CELL; x = (i % COLS)*CELL
    for s in (0, 1): a[y:y+CELL, s*HALF+x:s*HALF+x+CELL, :3] = raw8(pair[s])
img = bpy.data.images.new('Food_BBQ', HALF*2, HALF); img.pixels.foreach_set(a.ravel()); img.filepath_raw = os.path.join(DST, 'Food_BBQ.png'); img.file_format = 'PNG'; img.save()
bpy.ops.object.select_all(action='DESELECT'); o = bpy.data.objects.new('Bin_BBQ', me); sc.collection.objects.link(o); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=os.path.join(DST, 'Food_BBQ.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_custom_props=False, bake_anim=False, path_mode='STRIP')
print('RESULT Bin_BBQ', len(me.polygons), [[round(f(v.co[i] for v in me.vertices), 3) for f in (min, max)] for i in range(3)], len(CELLS), '색', list(CELLS))
