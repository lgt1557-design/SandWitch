# 물과 빵: 재료가 없을 때 손님이 받는 것의 쟁반과 물컵. 빵은 샌드위치에 쓰는 바게트(Sandwich_Baguette.fbx)를 줄여 쓰므로 여기서 만들지 않는다(2026-12-31 사용자). 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/물과빵/waterbread.py
# Prop_WaterBread.fbx(Tray)와 그림 T_Food_WaterBread_Color.png를 만든다. 크기는 게임에서의 크기 그대로다. 빵을 얹는 일은 Unity의 메뉴 "Sandwich > 물과 빵을 씬에 넣기"가 한다
import sys, os, uuid; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME, os.path.join(ME, '../손질'), os.path.join(ME, '../마을')]; sys.dont_write_bytecode = True
import bpy, numpy as np, props as pr, village as vg
from bar_export import export
from goods import ic
ROOT = os.path.abspath(ME+'/../../../../..'); OUT = ROOT+'/Assets/_Project/Art/Food/WaterBread'; SHOP = ROOT+'/Assets/_Project/Art/Env/Shop'
WATER, SHINE, GLASS = map(ic, ('6DBDE6', 'A9DDF3', 'E4F4F8'))

def tray():
    b = pr.V(); b.box(0, 0, 0, .42, .28, .018, pr.FRAME, .8, .005)
    for s in (1, -1): b.box(0, s*.133, .006, .42, .018, .028, pr.DARK, 1, .004); b.box(s*.203, 0, .006, .018, .26, .028, pr.DARK, 1, .004)
    b.at(-.13, -.062, .018)      # 물컵: 화면 위쪽 구석. 앞자리는 빵의 자리다
    b.turn(0, 0, [(.043, 0), (.05, .1)], WATER, 1, 20); pr.hoop(b, [(.05, .1), (.055, .15), (.047, .15), (.044, .1)], GLASS, 1, 20)
    b.disc(.046, .108, SHINE, 1, 20, .006); pr.hoop(b, [(.0545, .146), (.0565, .152), (.0465, .152), (.0465, .146)], ic('FFFFFF'), 1, 20); b.at(); return b

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); mat = bpy.data.materials.new('M_Food_WaterBread')
    TILE, EDGE = 256, 8; IN = TILE-2*EDGE; sheet = np.zeros((TILE, TILE, 3)); made = []; STYLE = {**vg.WOOD, 'long': 0, 'short': 0, 'crack': 0}      # 작게 보여서 결을 긋지 않는다
    for c, (name, b) in enumerate((('Tray', tray()),)):      # 칠하는 방법은 손질/props_export.py와 같다
        o, im = vg.bake(b, name, IN*2, STYLE); a = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(a); a = a.reshape(IN, 2, IN, 2, 4)[..., :3]; has = (a.max(-1) > 0).astype(float); n = has.sum((1, 3))
        a = (a*has[..., None]).sum((1, 3))/np.maximum(n, 1)[..., None]; t = np.zeros((TILE, TILE, 3)); full = np.zeros((TILE, TILE), bool); t[EDGE:-EDGE, EDGE:-EDGE] = a; full[EDGE:-EDGE, EDGE:-EDGE] = n > 0
        while not full.all():
            for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): f2 = np.roll(full, d, ax); k = f2 & ~full; t[k] = np.roll(t, d, ax)[k]; full |= k
        sheet[:, c*TILE:(c+1)*TILE] = t; L = o.data.uv_layers[0].data; uv = np.empty(len(L)*2, np.float32); L.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
        L.foreach_set('uv', ((np.array([c, 0])*TILE+EDGE+uv*IN)/np.array([TILE, TILE])).astype(np.float32).ravel()); o.name = o.data.name = name; o.data.materials.clear(); o.data.materials.append(mat); made.append(o)
        print('RESULT', name, [round(max(v.co[i] for v in o.data.vertices)-min(v.co[i] for v in o.data.vertices), 3) for i in range(3)])
    export(made, OUT+'/Prop_WaterBread.fbx'); im = bpy.data.images.new('T', TILE, TILE, alpha=False); im.pixels.foreach_set(np.dstack([sheet, np.ones((TILE, TILE))]).astype(np.float32).ravel()); im.update()
    im.filepath_raw = OUT+'/T_Food_WaterBread_Color.png'; im.file_format = 'PNG'; im.save()
    for src, dst in (('Prop_PrepWare.fbx', 'Prop_WaterBread.fbx'), ('T_Shop_PrepWare_Color.png', 'T_Food_WaterBread_Color.png')):      # 가져오기 설정은 손질 소품과 같게. 이미 있으면 건드리지 않는다
        if os.path.exists(f'{OUT}/{dst}.meta'): continue
        L = open(f'{SHOP}/{src}.meta', encoding='utf-8').read().split('\n'); L[1] = 'guid: '+uuid.uuid5(uuid.NAMESPACE_URL, 'food/'+dst).hex; open(f'{OUT}/{dst}.meta', 'w', encoding='utf-8', newline='\n').write('\n'.join(L))
