# 고른 그릇(B), 소스 병(B), 재료 덩어리(C)를 게임용 파일로 저장한다. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/손질/props_export.py
# Prop_PrepWare.fbx(그릇 넷, 병 둘), Prop_PrepChunks.fbx(덩어리 21개), 함께 쓰는 그림 T_Shop_PrepWare_Color.png. 재질 만들기와 씬에 잇기는 Unity의 메뉴 "Sandwich > 손질 소품을 씬에 넣기"가 한다.
# 크기와 원점은 임시 모형(Prop_PrepTools.fbx)과 같다. 덩어리는 게임이 길이와 두께를 곱하므로 길이 0.42, 두께 0.2(고기)와 0.16(야채)으로 나눠 둔다. 재료를 더하면 이름을 Chunk_<재료 에셋 이름>으로 한다.
import sys, os, uuid; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME, os.path.join(ME, '../마을')]; sys.dont_write_bytecode = True
import bpy, numpy as np, props as pr, village as vg
from mathutils import Matrix; from bar_export import export
OUT = os.path.abspath(ME+'/../../../../../Assets/_Project/Art/Env/Shop'); STYLE = {**vg.WOOD, 'long': 0, 'short': 0, 'crack': 0}      # 화면에서 40픽셀쯤이라 결을 긋지 않는다
TILE, EDGE, COLS, ROWS = 256, 8, 8, 4; IN = TILE-2*EDGE; sheet = np.zeros((ROWS*TILE, COLS*TILE, 3)); count = 0
bpy.ops.wm.read_factory_settings(use_empty=True); mats = {n: bpy.data.materials.new(n) for n in ('M_Shop_PrepWare', 'M_Shop_PrepPlain')}
def named(o, name, mat): o.name = o.data.name = name; o.data.materials.clear(); o.data.materials.append(mats[mat]); o.data.calc_loop_triangles(); P = [v.co for v in o.data.vertices]; print('RESULT', name, len(o.data.loop_triangles), [[round(f(p[a] for p in P), 3) for a in range(3)] for f in (min, max)]); return o
def painted(b, name):      # 물건마다 그림의 한 칸을 쓴다
    global count
    o, im = vg.bake(b, name, IN*2, STYLE); a = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(a); a = a.reshape(IN, 2, IN, 2, 4)[..., :3]; has = (a.max(-1) > 0).astype(float)
    n = has.sum((1, 3)); a = (a*has[..., None]).sum((1, 3))/np.maximum(n, 1)[..., None]; t = np.zeros((TILE, TILE, 3)); full = np.zeros((TILE, TILE), bool); t[EDGE:-EDGE, EDGE:-EDGE] = a; full[EDGE:-EDGE, EDGE:-EDGE] = n > 0
    while not full.all():      # 빈 곳을 옆의 색으로 채운다. 작게 보일 때 검은색이 스미지 않게
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): f2 = np.roll(full, d, ax); k = f2 & ~full; t[k] = np.roll(t, d, ax)[k]; full |= k
    c, r = count % COLS, count//COLS; count += 1; sheet[r*TILE:(r+1)*TILE, c*TILE:(c+1)*TILE] = t; L = o.data.uv_layers[0].data; uv = np.empty(len(L)*2, np.float32); L.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    L.foreach_set('uv', ((np.array([c, r])*TILE+EDGE+uv*IN)/np.array([COLS*TILE, ROWS*TILE])).astype(np.float32).ravel()); return named(o, name, 'M_Shop_PrepWare')
ware = [painted(pr.ware(t, 'B', zone), f'{n}_{en}') for n, t in (('Dish', pr.DISH), ('Bowl', pr.BOWL)) for zone, en in (('고기', 'Meat'), ('야채', 'Vegetable'))]
body, sauce = pr.jar('B', 'Mayo'); ware.append(painted(body, 'JarBody')); s = sauce.mesh('JarSauce'); s.data.uv_layers.new() if not s.data.uv_layers else None; ware.append(named(s, 'JarSauce', 'M_Shop_PrepPlain'))      # 소스 부분은 게임이 재료의 색을 입힌다
chunks = []
for f in pr.FOODS:
    q = .2 if f in pr.MEATS else .16; b = pr.chunk('C', f); o = painted(b, 'Chunk_'+f); o.data.transform(Matrix.Diagonal((1/.42, 1/q, 1/q, 1))); o.data.update(); chunks.append(o)
export(ware, OUT+'/Prop_PrepWare.fbx'); export(chunks, OUT+'/Prop_PrepChunks.fbx')
im = bpy.data.images.new('T_Shop_PrepWare_Color', COLS*TILE, ROWS*TILE, alpha=False); im.pixels.foreach_set(np.dstack([sheet, np.ones(sheet.shape[:2])]).astype(np.float32).ravel()); im.update(); im.filepath_raw = OUT+'/T_Shop_PrepWare_Color.png'; im.file_format = 'PNG'; im.save()
# 가져오기 설정은 같은 폴더의 앞선 소품과 같게 둔다. 이미 있으면 Unity가 고친 것일 수 있어 건드리지 않는다
for src, dst in (('Prop_PrepTools.fbx', 'Prop_PrepWare.fbx'), ('Prop_PrepTools.fbx', 'Prop_PrepChunks.fbx'), ('T_Shop_MeatPrep_Color.png', 'T_Shop_PrepWare_Color.png')):
    if os.path.exists(f'{OUT}/{dst}.meta'): continue
    L = open(f'{OUT}/{src}.meta', encoding='utf-8').read().split('\n'); assert L[1].startswith('guid: '); L[1] = 'guid: '+uuid.uuid5(uuid.NAMESPACE_URL, 'shop/'+dst).hex; open(f'{OUT}/{dst}.meta', 'w', encoding='utf-8', newline='\n').write('\n'.join(L))
print('RESULT 끝', count, '칸')
