# 조리 직원 거북이가 올라서는 나무 발판의 후보 셋과, 게임용 파일 저장. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/거북이/stool.py -- B      (고른 것의 글자. Prop_CookStool.fbx와 그림을 만든다)
# 바닥 가운데가 원점, 높이 0.30(거북이의 발 높이). 윗면은 0.8 x 0.56이고 앞(+y, Unity의 -z)이 바 쪽이다. 재질과 씬에 놓기는 Unity의 메뉴 "Sandwich > 조리 직원을 씬에 넣기"가 한다
import sys, os; SM = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(SM, '../손질'), os.path.join(SM, '../마을')]; sys.dont_write_bytecode = True
import props as pr; from props import V, BOARD, FRAME, DARK
W, D, H = .8, .56, .30
def planks(b, z, d=D, y=0, n=3, h=.045):      # 널 여러 장으로 짠 윗면
    p = d/n
    for i in range(n): b.box(0, y-d/2+p*(i+.5), z, W, p-.012, h, BOARD, 1+.06*(i % 2), .008)
def crate(b):      # A: 뒤집은 궤짝. 옆이 널로 막혀 있다
    b.box(0, 0, .01, W-.08, D-.08, H-.05, DARK, .8, 0); planks(b, H-.045)
    for y in (-D/2+.03, D/2-.03):
        for z in (.01, .135): b.box(0, y, z, W-.05, .03, .11, FRAME, 1.1, .006)
    for x in (-W/2+.03, W/2-.03):
        for z in (.01, .135): b.box(x, 0, z, .03, D-.05, .11, FRAME, 1.1, .006)
        for y in (-D/2+.035, D/2-.035): b.box(x, y, 0, .06, .06, H-.045, BOARD, .95, .008)
def stool(b):      # B: 두 옆판이 받치는 낮은 발판. 가로대 하나
    planks(b, H-.045); b.box(0, 0, .11, W-.2, .05, .07, FRAME, 1, .008)
    for x in (-W/2+.11, W/2-.11):
        b.box(x, 0, .1, .05, D-.08, H-.145, FRAME, 1.1, .008)
        for y in (-D/2+.11, D/2-.11): b.box(x, y, 0, .05, .14, .12, FRAME, 1.1, .008)
def steps(b):      # C: 뒤에 한 단이 더 있는 계단 발판
    planks(b, H-.045); planks(b, H/2-.04, .24, -D/2-.12, 1, .04)
    for x in (-W/2+.05, W/2-.05): b.box(x, 0, 0, .05, D-.04, H-.045, FRAME, 1.1, .008); b.box(x, -D/2-.11, 0, .05, .2, H/2-.04, FRAME, 1.1, .008)
    b.box(0, -D/2+.03, 0, W-.14, .03, H-.05, DARK, .9, 0)
STOOL = {'A': ('뒤집은 궤짝', crate), 'B': ('낮은 발판', stool), 'C': ('계단 발판', steps)}
def make(k): b = V(); STOOL[k][1](b); return b
if __name__ == '__main__':
    import bpy, numpy as np, uuid, village as vg; from bar_export import export
    k = sys.argv[sys.argv.index('--')+1]; OUT = os.path.abspath(SM+'/../../../../../Assets/_Project/Art/Env/Shop'); TILE, EDGE = 512, 10; IN = TILE-2*EDGE; bpy.ops.wm.read_factory_settings(use_empty=True)
    o, im = vg.bake(make(k), 'CookStool', IN*2, {**vg.WOOD, 'long': 0, 'short': 0, 'crack': 0}); a = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(a); a = a.reshape(IN, 2, IN, 2, 4)[..., :3]; has = (a.max(-1) > 0).astype(float); n = has.sum((1, 3))
    t = np.zeros((TILE, TILE, 3)); full = np.zeros((TILE, TILE), bool); t[EDGE:-EDGE, EDGE:-EDGE] = (a*has[..., None]).sum((1, 3))/np.maximum(n, 1)[..., None]; full[EDGE:-EDGE, EDGE:-EDGE] = n > 0
    while not full.all():      # 빈 곳을 옆의 색으로 채운다. 작게 보일 때 검은색이 스미지 않게
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): f2 = np.roll(full, d, ax); q = f2 & ~full; t[q] = np.roll(t, d, ax)[q]; full |= q
    L = o.data.uv_layers[0].data; uv = np.empty(len(L)*2, np.float32); L.foreach_get('uv', uv); L.foreach_set('uv', ((EDGE+uv*IN)/TILE).astype(np.float32))
    o.name = o.data.name = 'CookStool'; o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new('M_Shop_CookStool')); P = [v.co for v in o.data.vertices]; o.data.calc_loop_triangles(); print('RESULT', k, len(o.data.loop_triangles), [[round(f(p[i] for p in P), 3) for i in range(3)] for f in (min, max)])
    export([o], OUT+'/Prop_CookStool.fbx'); im = bpy.data.images.new('T', TILE, TILE, alpha=False); im.pixels.foreach_set(np.dstack([t, np.ones((TILE, TILE))]).astype(np.float32).ravel()); im.update(); im.filepath_raw = OUT+'/T_Shop_CookStool_Color.png'; im.file_format = 'PNG'; im.save()
    for src, dst in (('Prop_PrepTools.fbx', 'Prop_CookStool.fbx'), ('T_Shop_MeatPrep_Color.png', 'T_Shop_CookStool_Color.png')):      # 가져오기 설정은 같은 폴더의 앞선 소품과 같게. 이미 있으면 건드리지 않는다
        if os.path.exists(f'{OUT}/{dst}.meta'): continue
        L = open(f'{OUT}/{src}.meta', encoding='utf-8').read().split('\n'); L[1] = 'guid: '+uuid.uuid5(uuid.NAMESPACE_URL, 'shop/'+dst).hex; open(f'{OUT}/{dst}.meta', 'w', encoding='utf-8', newline='\n').write('\n'.join(L))
