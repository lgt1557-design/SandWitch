# 확정한 뒤쪽 칸막이(시안 C를 높인 것). 앞에서 부엌으로 가는 길 하나만 열려 있고, 방은 부엌에서만 들어간다
# 그대로 부르면 게임용 파일로 저장한다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일
# 자리는 Unity 월드 좌표라서 월드 (0,0,0)에 놓으면 맞는다. 재질과 .meta는 바(Prop_Bar)의 것을 본뜨고, 다시 뽑아도 guid가 같다
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import rooms as rm
from rooms import SPLIT, DIV, BACKW, L_, R_, DOOR, PLASTER, FRAME, BOARD, seg
HEIGHT, THICK, TOPW = 1.4, .2, .36                 # 윗판까지의 높이, 회벽 두께, 윗판 너비
GAP = (-16.95, -14.35)                             # 앞에서 부엌으로 가는 길 (x)
RUNS = ((1, L_, GAP[0]), (1, GAP[1], R_), (0, DOOR, BACKW))      # (가로인가, 시작, 끝)
def build(b, h=HEIGHT):
    w = h-.08                                      # 회벽의 높이. 그 위가 판
    for s, a, c in RUNS:
        seg(b, s, a, c, THICK, 0, w, PLASTER, 1, 0); seg(b, s, a, c, .26, 0, .16, FRAME, .85); seg(b, s, a, c, TOPW, w, .08, BOARD, .92)
        n = max(1, round((c-a)/1.35))
        for i in range(1, n): q = a+(c-a)*i/n; seg(b, s, q-.07, q+.07, .25, .16, w-.16, FRAME, .88)
        q = c if c == GAP[0] else a      # 길에 닿는 끝의 기둥. 윗판 밑에서 끝나 벽 위로 튀어나오지 않는다
        q0 = q-.23 if q == c else q-.01; seg(b, s, q0, q0+.24, .27, 0, w, FRAME, .82)      # 회벽보다 0.01m 나와 끝면이 겹치지 않는다
def make(h=HEIGHT): return rm.make(lambda b, r: build(b, h))
def boxes(h=HEIGHT):      # 막아야 할 상자: 이름, 가운데(x, y, z), 크기(x, y, z). 윗판의 너비로 잡는다
    out = []
    for n, (x0, x1) in (('앞줄 왼쪽', (L_, GAP[0])), ('앞줄 오른쪽', (GAP[1], R_))): out.append((n, ((x0+x1)/2, h/2, SPLIT), (x1-x0, h, TOPW)))
    return out+[('부엌과 방 사이', (DIV, h/2, (DOOR+BACKW)/2), (TOPW, h, BACKW-DOOR))]
if __name__ == '__main__':
    import bpy, to_game, village as vg
    bpy.ops.wm.read_factory_settings(use_empty=True); to_game.save('BackSplit', *vg.bake(make(), 'Prop_BackSplit', 2048, vg.WOOD))
    for n, c, s in boxes(): print('RESULT 상자', n, '가운데', [round(q, 3) for q in c], '크기', [round(q, 3) for q in s])
