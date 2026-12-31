# 물과 빵: 재료가 없을 때 손님이 받는 것. 말풍선의 그림(식빵과 물컵, 2026-12-30 사용자)과 같은 모양이다. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/물과빵/waterbread.py
# Prop_WaterBread.fbx(Bread 식빵, Tray 나무 쟁반과 물컵)와 그림 T_Food_WaterBread_Color.png를 만든다. 크기는 게임에서의 크기 그대로다. 식빵은 먹는 동안 줄어들어서 따로 나눴다
import sys, os, math, uuid; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME, os.path.join(ME, '../손질'), os.path.join(ME, '../마을')]; sys.dont_write_bytecode = True
import bpy, numpy as np, props as pr, village as vg
from bar_export import export
from goods import ic, INK
ROOT = os.path.abspath(ME+'/../../../../..'); OUT = ROOT+'/Assets/_Project/Art/Food/WaterBread'; SHOP = ROOT+'/Assets/_Project/Art/Env/Shop'
CRUST, CRUMB, RIM, WATER, SHINE, GLASS = map(ic, ('C98540', 'F8DFA8', 'E9B873', '6DBDE6', 'A9DDF3', 'E4F4F8'))

def outline(w, h, n=7):      # 위가 봉긋한 식빵의 둘레. 가운데가 원점, 위가 +y
    p = [(-.38*w, -.5*h), (.38*w, -.5*h), (.38*w, .12*h)]
    p += [(.3*w+.2*w*math.cos(t), .29*h+.21*h*math.sin(t)) for t in (math.radians(-50+140*i/(n-1)) for i in range(n))]
    return p+[(-x, y) for x, y in p[:1:-1]]
def slab(b, p, z0, z1, c, e=0.):      # 둘레를 위로 세운 판. 위쪽 모서리는 e만큼 안으로 깎는다
    n = len(p); k = lambda q, s: [(x*s, y*s) for x, y in q]; m = max(abs(x) for x, y in p); s = 1-e/m
    v = [(x, y, z0) for x, y in k(p, s)]+[(x, y, z0+e) for x, y in p]+[(x, y, z1-e) for x, y in p]+[(x, y, z1) for x, y in k(p, s)]
    b.add(v, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(3) for i in range(n)]+[tuple(range(n))[::-1], tuple(range(3*n, 4*n))], c, 1)
def bread():      # 위쪽이 -y다. 게임에서 바 위에 놓으면 화면 위쪽이 된다. 맨 아래의 넓은 판은 쟁반에 그은 펜 선이다
    b = pr.V(); b.at(rz=180); slab(b, outline(.274, .264), 0, .006, INK); slab(b, outline(.256, .246), .004, .055, CRUST, .008); slab(b, outline(.21, .2), .05, .0575, CRUMB, .002); return b
def tray():
    b = pr.V(); b.box(0, 0, 0, .46, .3, .018, pr.FRAME, .8, .005)
    for s in (1, -1): b.box(0, s*.143, .006, .46, .018, .028, pr.DARK, 1, .004); b.box(s*.223, 0, .006, .018, .28, .028, pr.DARK, 1, .004)
    b.at(-.15, 0, .018)      # 물컵
    b.turn(0, 0, [(.043, 0), (.05, .1)], WATER, 1, 20); pr.hoop(b, [(.05, .1), (.055, .15), (.047, .15), (.044, .1)], GLASS, 1, 20)
    b.disc(.046, .108, SHINE, 1, 20, .006); pr.hoop(b, [(.0545, .146), (.0565, .152), (.0465, .152), (.0465, .146)], ic('FFFFFF'), 1, 20); b.at(); return b

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); mat = bpy.data.materials.new('M_Food_WaterBread')
    TILE, EDGE = 256, 8; IN = TILE-2*EDGE; sheet = np.zeros((TILE, 2*TILE, 3)); made = []; STYLE = {**vg.WOOD, 'long': 0, 'short': 0, 'crack': 0}      # 작게 보여서 결을 긋지 않는다
    for c, (name, b) in enumerate((('Bread', bread()), ('Tray', tray()))):      # 칠하는 방법은 손질/props_export.py와 같다
        o, im = vg.bake(b, name, IN*2, STYLE); a = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(a); a = a.reshape(IN, 2, IN, 2, 4)[..., :3]; has = (a.max(-1) > 0).astype(float); n = has.sum((1, 3))
        a = (a*has[..., None]).sum((1, 3))/np.maximum(n, 1)[..., None]; t = np.zeros((TILE, TILE, 3)); full = np.zeros((TILE, TILE), bool); t[EDGE:-EDGE, EDGE:-EDGE] = a; full[EDGE:-EDGE, EDGE:-EDGE] = n > 0
        while not full.all():
            for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): f2 = np.roll(full, d, ax); k = f2 & ~full; t[k] = np.roll(t, d, ax)[k]; full |= k
        sheet[:, c*TILE:(c+1)*TILE] = t; L = o.data.uv_layers[0].data; uv = np.empty(len(L)*2, np.float32); L.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
        L.foreach_set('uv', ((np.array([c, 0])*TILE+EDGE+uv*IN)/np.array([2*TILE, TILE])).astype(np.float32).ravel()); o.name = o.data.name = name; o.data.materials.clear(); o.data.materials.append(mat); made.append(o)
        print('RESULT', name, [round(max(v.co[i] for v in o.data.vertices)-min(v.co[i] for v in o.data.vertices), 3) for i in range(3)])
    export(made, OUT+'/Prop_WaterBread.fbx'); im = bpy.data.images.new('T', 2*TILE, TILE, alpha=False); im.pixels.foreach_set(np.dstack([sheet, np.ones((TILE, 2*TILE))]).astype(np.float32).ravel()); im.update()
    im.filepath_raw = OUT+'/T_Food_WaterBread_Color.png'; im.file_format = 'PNG'; im.save()
    for src, dst in (('Prop_PrepWare.fbx', 'Prop_WaterBread.fbx'), ('T_Shop_PrepWare_Color.png', 'T_Food_WaterBread_Color.png')):      # 가져오기 설정은 손질 소품과 같게. 이미 있으면 건드리지 않는다
        if os.path.exists(f'{OUT}/{dst}.meta'): continue
        L = open(f'{SHOP}/{src}.meta', encoding='utf-8').read().split('\n'); L[1] = 'guid: '+uuid.uuid5(uuid.NAMESPACE_URL, 'food/'+dst).hex; open(f'{OUT}/{dst}.meta', 'w', encoding='utf-8', newline='\n').write('\n'.join(L))
