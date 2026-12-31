# 샌드위치를 얹는 나무 쟁반을 게임용 파일로 저장한다(2026-12-31 사용자가 고른 "나 조금 작게"). 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/물과빵/tray_export.py
# Prop_SandwichTray.fbx(Tray)와 그림 T_Food_SandwichTray_Color.png를 만든다. 크기와 원점은 게임 그대로다. 샌드위치를 줄여 얹는 일은 Unity의 메뉴 "Sandwich > 샌드위치 쟁반을 씬에 넣기"가 한다. 칠하는 방법은 waterbread.py와 같다
import sys, os, uuid; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME, os.path.join(ME, '../손질'), os.path.join(ME, '../마을')]; sys.dont_write_bytecode = True
import bpy, numpy as np, village as vg, meal
from bar_export import export
FOOD = os.path.abspath(ME+'/../../../../../Assets/_Project/Art/Food'); OUT, FROM = FOOD+'/SandwichTray', FOOD+'/WaterBread'; os.makedirs(OUT, exist_ok=True)
TILE, EDGE = 256, 8; IN = TILE-2*EDGE
bpy.ops.wm.read_factory_settings(use_empty=True); b = meal.V(); meal.tray(b, *meal.SERVE['나'][:2])
o, im = vg.bake(b, 'Tray', IN*2, {**vg.WOOD, 'long': 0, 'short': 0, 'crack': 0}); a = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(a); a = a.reshape(IN, 2, IN, 2, 4)[..., :3]; has = (a.max(-1) > 0).astype(float); n = has.sum((1, 3))
t = np.zeros((TILE, TILE, 3)); full = np.zeros((TILE, TILE), bool); t[EDGE:-EDGE, EDGE:-EDGE] = (a*has[..., None]).sum((1, 3))/np.maximum(n, 1)[..., None]; full[EDGE:-EDGE, EDGE:-EDGE] = n > 0
while not full.all():      # 빈 곳을 옆의 색으로 채운다. 작게 보일 때 검은색이 스미지 않게
    for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): f2 = np.roll(full, d, ax); k = f2 & ~full; t[k] = np.roll(t, d, ax)[k]; full |= k
L = o.data.uv_layers[0].data; uv = np.empty(len(L)*2, np.float32); L.foreach_get('uv', uv); L.foreach_set('uv', ((EDGE+uv*IN)/TILE).astype(np.float32))
o.name = o.data.name = 'Tray'; o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new('M_Food_SandwichTray')); P = [v.co for v in o.data.vertices]; print('RESULT', [[round(f(p[i] for p in P), 3) for i in range(3)] for f in (min, max)])
export([o], OUT+'/Prop_SandwichTray.fbx'); im = bpy.data.images.new('T', TILE, TILE, alpha=False); im.pixels.foreach_set(np.dstack([t, np.ones((TILE, TILE))]).astype(np.float32).ravel()); im.update(); im.filepath_raw = OUT+'/T_Food_SandwichTray_Color.png'; im.file_format = 'PNG'; im.save()
for src, dst in (('Prop_WaterBread.fbx', 'Prop_SandwichTray.fbx'), ('T_Food_WaterBread_Color.png', 'T_Food_SandwichTray_Color.png')):      # 가져오기 설정은 물과 빵과 같게. 이미 있으면 건드리지 않는다
    if os.path.exists(f'{OUT}/{dst}.meta'): continue
    L = open(f'{FROM}/{src}.meta', encoding='utf-8').read().split('\n'); L[1] = 'guid: '+uuid.uuid5(uuid.NAMESPACE_URL, 'food/'+dst).hex; open(f'{OUT}/{dst}.meta', 'w', encoding='utf-8', newline='\n').write('\n'.join(L))
