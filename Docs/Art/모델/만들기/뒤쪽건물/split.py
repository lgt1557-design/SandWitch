# 확정한 뒤쪽 칸막이(시안 C를 높인 것). 앞에서 부엌으로 가는 길 하나만 열려 있고, 방은 부엌에서만 들어간다
# 그대로 부르면 게임용 파일로 저장한다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일
# 자리는 Unity 월드 좌표라서 월드 (0,0,0)에 놓으면 맞는다. 재질과 .meta는 바(Prop_Bar)의 것을 본뜨고, 다시 뽑아도 guid가 같다
import sys, os, math; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import rooms as rm; from mathutils import Matrix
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
# 기존 벽(Env_Shop)과 맞춘 후보. '색' = 색만, '짜임' = 색에 굵은 위아래 보와 비스듬한 버팀대까지 (고르기 전)
OLD, TIM, TIM2 = 'BDB5A3', '7E583A', '704D30'      # T_Shop_Wall_Left_Color에서 잰 색
def brace(b, s, p, q, y0, y1):      # 벽을 따라 p에서 q로 올라가는 버팀대. 벽의 앞뒤로 조금 나온다
    o = b.m.copy(); b.m = o @ (Matrix.Translation((-(p+q)/2, -SPLIT, (y0+y1)/2)) if s else Matrix.Translation((-DIV, -(p+q)/2, (y0+y1)/2)) @ Matrix.Rotation(math.radians(90), 4, 'Z'))
    b.m = b.m @ Matrix.Rotation(-math.atan2(y1-y0, p-q), 4, 'Y'); b.box(0, 0, -.065, math.hypot(q-p, y1-y0), .235, .13, TIM2); b.m = o
def like_old(b, h, style):
    full = style == '짜임'; cap, base, cw = (.2, .22, .34) if full else (.08, .16, TOPW); w = h-cap
    for s, a, c in RUNS:
        seg(b, s, a, c, THICK, 0, w, OLD, 1, 0); seg(b, s, a, c, .28, 0, base, TIM, 1.03); seg(b, s, a, c, cw, w, cap, TIM, 1.03); n = max(1, round((c-a)/(1.6 if full else 1.35))); Q = [a+(c-a)*i/n for i in range(n+1)]
        for q in Q[1:-1]: seg(b, s, q-.09, q+.09, .25, base, w-base, TIM2)
        e = c if c == GAP[0] else a; q0 = e-.29 if e == c else e-.01; seg(b, s, q0, q0+.3, .3, 0, w, TIM, 1.06)
        if full:
            for i, (p, q) in enumerate(zip(Q, Q[1:])):
                if i % 2 == 0: up = (p+q)/2 < (a+c)/2; brace(b, s, p+.12, q-.12, *((base+.05, w-.06) if up else (w-.06, base+.05)))
def make(h=HEIGHT, style=None): return rm.make(lambda b, r: like_old(b, h, style) if style else build(b, h))
def boxes(h=HEIGHT):      # 막아야 할 상자: 이름, 가운데(x, y, z), 크기(x, y, z). 윗판의 너비로 잡는다
    out = []
    for n, (x0, x1) in (('앞줄 왼쪽', (L_, GAP[0])), ('앞줄 오른쪽', (GAP[1], R_))): out.append((n, ((x0+x1)/2, h/2, SPLIT), (x1-x0, h, TOPW)))
    return out+[('부엌과 방 사이', (DIV, h/2, (DOOR+BACKW)/2), (TOPW, h, BACKW-DOOR))]
if __name__ == '__main__':
    import bpy, to_game, village as vg
    bpy.ops.wm.read_factory_settings(use_empty=True); to_game.save('BackSplit', *vg.bake(make(), 'Prop_BackSplit', 2048, vg.WOOD))
    for n, c, s in boxes(): print('RESULT 상자', n, '가운데', [round(q, 3) for q in c], '크기', [round(q, 3) for q in s])
