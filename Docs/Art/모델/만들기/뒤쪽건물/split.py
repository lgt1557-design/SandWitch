# 확정한 뒤쪽 칸막이(시안 C를 높인 것). 앞에서 부엌으로 가는 길 하나만 열려 있고, 방은 부엌에서만 들어간다
# 그대로 부르면 게임용 파일로 저장한다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일
# 자리는 Unity 월드 좌표라서 월드 (0,0,0)에 놓으면 맞는다. 재질과 .meta는 바(Prop_Bar)의 것을 본뜨고, 다시 뽑아도 guid가 같다
import sys, os, uuid; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import rooms as rm
from rooms import SPLIT, DIV, BACKW, L_, R_, DOOR, PLASTER, FRAME, BOARD, seg, post
HEIGHT, THICK, TOPW = 1.4, .2, .36                 # 윗판까지의 높이, 회벽 두께, 윗판 너비
GAP = (-16.95, -14.35)                             # 앞에서 부엌으로 가는 길 (x)
LAMPS, LAMP_H = (GAP[0]-.12, -7.73), 2.2           # 건물의 등불이 걸린 기둥 둘의 x와 높이. 시안 C와 같은 자리
RUNS = ((1, L_, LAMPS[0]), (1, GAP[1]+.12, LAMPS[1]), (1, LAMPS[1], R_), (0, DOOR+.12, BACKW))      # (가로인가, 시작, 끝). 끝은 기둥 속에 묻는다
def build(b, h=HEIGHT):
    w = h-.08                                      # 회벽의 높이. 그 위가 판
    for s, a, c in RUNS:
        seg(b, s, a, c, THICK, 0, w, PLASTER, 1, 0); seg(b, s, a, c, .26, 0, .16, FRAME, .85); seg(b, s, a, c, TOPW, w, .08, BOARD, .92)
        n = max(1, round((c-a)/1.35))
        for i in range(1, n): q = a+(c-a)*i/n; seg(b, s, q-.07, q+.07, .25, .16, w-.16, FRAME, .88)
    for x in LAMPS: post(b, x, SPLIT, LAMP_H)
    post(b, GAP[1]+.12, SPLIT, h+.12); post(b, DIV, DOOR+.12, h+.12)
def make(h=HEIGHT): return rm.make(lambda b, r: build(b, h))
def boxes(h=HEIGHT):      # 막아야 할 상자: 이름, 가운데(x, y, z), 크기(x, y, z). 윗판의 너비로 잡는다
    out = []
    for n, (x0, x1) in (('앞줄 왼쪽', (L_, GAP[0])), ('앞줄 오른쪽', (GAP[1], R_))): out.append((n, ((x0+x1)/2, h/2, SPLIT), (x1-x0, h, TOPW)))
    return out+[('부엌과 방 사이', (DIV, h/2, (DOOR+BACKW)/2), (TOPW, h, BACKW-DOOR))]

def save(name='BackSplit'):
    import bpy, village as vg; from bar_export import export
    SHOP = os.path.abspath(HERE+'/../../../../../Assets/_Project/Art/Env/Shop'); m, t = f'M_Shop_{name}', f'T_Shop_{name}_Color'
    BAR_FBX, BAR_TEX, BAR_MAT = 'fa48200113864851b62a15dd2b44d01a', '32fe485ec7e64c2998aac3ec2341cc4d', '603d1d4845444ea99501296ac7f1b200'
    gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'foodshop/'+n).hex
    def meta(src, dst, *ab):
        s = open(f'{SHOP}/{src}', encoding='utf-8').read()
        for a, b in ab: assert a in s, a; s = s.replace(a, b)
        open(f'{SHOP}/{dst}', 'w', encoding='utf-8', newline='\n').write(s)
    bpy.ops.wm.read_factory_settings(use_empty=True); o, im = vg.bake(make(), 'Prop_'+name, 2048, vg.WOOD); o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new(m))
    im.filepath_raw = f'{SHOP}/{t}.png'; im.file_format = 'PNG'; im.save(); export([o], f'{SHOP}/Prop_{name}.fbx')
    meta('T_Shop_Bar_Color.png.meta', t+'.png.meta', (BAR_TEX, gid(t)))
    meta('Materials/M_Shop_Bar.mat', f'Materials/{m}.mat', ('M_Shop_Bar', m), (BAR_TEX, gid(t))); meta('Materials/M_Shop_Bar.mat.meta', f'Materials/{m}.mat.meta', (BAR_MAT, gid(m)))
    meta('Prop_Bar.fbx.meta', f'Prop_{name}.fbx.meta', ('M_Shop_Bar', m), (BAR_MAT, gid(m)), (BAR_FBX, gid('Prop_'+name)))
    for n, c, s in boxes(): print('RESULT 상자', n, '가운데', [round(q, 3) for q in c], '크기', [round(q, 3) for q in s])
if __name__ == '__main__': save()
