# 가게 잠자리 후보 셋. 가운데가 원점, 발치가 +y (카메라 쪽), 머리맡이 -y. 폭 약 1.25, 길이 약 2.2
import sys, os, math; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '마을'))
from village import V, TAU, BOARD, FRAME, DARK, STONE, IRON, CREAM, ROPE
from mathutils import Vector
RED, YEL, GREEN, BLUE, WHITE, NAVY, PURPLE, GOLD, WAX, FIRE = 'C9584A', 'E8BE5A', '7FA05A', '5F87A8', 'F4ECDA', '3A4573', '6B4A86', 'E8B84A', 'F3E6C4', 'FFB347'
W, L = 1.16, 2.06

def slab(b, pts, y0, y1, c, k=1.0):
    '''xz 평면의 모양을 앞뒤로 두껍게'''
    n = len(pts); b.add([(x, y, z) for y in (y0, y1) for x, z in pts], [tuple(range(n)), tuple(range(n, 2*n))[::-1]] + [(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], c, k)
def star(b, x, y, z, R, c, a=0):
    '''이불 위에 눕힌 별'''
    p = [(x+math.cos(TAU*i/10+a)*R*(1 if i % 2 == 0 else .45), y+math.sin(TAU*i/10+a)*R*(1 if i % 2 == 0 else .45)) for i in range(10)]
    b.add([(u, v, h) for h in (z, z+.018) for u, v in p], [tuple(range(10)), tuple(range(10, 20))[::-1]] + [(i, (i+1) % 10, 10+(i+1) % 10, 10+i) for i in range(10)], c)
def frame(b, r, z=.30, w=W, l=L, c=FRAME):
    for s in (-1, 1): b.box(s*w/2, 0, z-.10, .08, l, .2, c, .95, .02)
    b.box(0, l/2, z-.10, w, .08, .2, c, .95, .02); b.box(0, 0, z, w-.06, l-.06, .06, DARK, .9, 0)
def mattress(b, z, w=W-.1, l=L-.1, pc=WHITE):
    b.box(0, 0, z, w, l, .16, WHITE, .93, .05); b.box(0, -l/2+.27, z+.14, w*.76, .40, .15, pc, 1.04, .065)
def fold(b, z, w=W-.06, y=-.40): b.box(0, y, z+.13, w+.02, .2, .085, WHITE, 1.02, .035)      # 접어 넘긴 하얀 시트
def quilt(b, r, z, cols, nx=4, ny=5, w=W-.06, y0=-.36, y1=L/2-.06):
    '''조각보: 볼록한 네모를 잇고 옆과 발치로 늘어뜨린다'''
    b.box(0, (y0+y1)/2, z, w-.02, y1-y0-.02, .19, cols[0], .7, .02); p, q = w/nx, (y1-y0)/ny
    for j in range(ny):
        for i in range(nx): b.box(-w/2+p*(i+.5), y0+q*(j+.5), z+.15, p-.008, q-.008, .075, cols[(i+j*2) % len(cols)], r.choice([.95, 1, 1.05]), .028)
        for s in (-1, 1): b.box(s*(w/2+.045), y0+q*(j+.5), z-.13, .045, q-.008, .33, cols[(j*2+(0 if s < 0 else nx-1)) % len(cols)], .93, .018)
    for i in range(nx): b.box(-w/2+p*(i+.5), y1+.075, z-.13, p-.008, .045, .33, cols[(i+ny*2) % len(cols)], .97, .018)
def posts(b, h0, h1, z=0, w=W, l=L, c=FRAME, R=.05):
    for s in (-1, 1):
        for y, h in ((-l/2, h0), (l/2, h1)): b.box(s*w/2, y, z, .11, .11, h, c, .85, .015); b.ball(s*w/2, y, z+h+.035, R+.012, c, 1.05)
def candle(b, x, y, z, h=.12):
    b.turn(x, y, [(.075, z), (.085, z+.015)], GOLD, .9, 10); b.turn(x, y, [(.036, z+.015), (.034, z+h)], WAX, 1, 8); b.ball(x, y, z+h+.045, .026, FIRE, 1, 1.7)
def books(b, x, y, z, L_):
    for i, (c, a) in enumerate(L_): b.at(x, y, z+i*.055, 0, 0, a); b.box(0, 0, 0, .24, .17, .05, c, 1, .006); b.box(.012, 0, .008, .235, .16, .034, CREAM, 1, 0); b.at()

def bed_A(b, r):      # 나무 침대와 조각보 이불
    posts(b, .86, .50); frame(b, r); n = 6
    for i in range(n): b.box(-W/2+.09+(W-.18)*(i+.5)/n, -L/2, .30, (W-.18)/n-.012, .05, .46, FRAME, r.choice([.98, 1.05, 1.12]))
    b.box(0, -L/2, .74, W, .08, .09, FRAME, .9, .02)
    mattress(b, .34); fold(b, .34); quilt(b, r, .34, [RED, CREAM, YEL, BLUE, GREEN])
def bed_B(b, r):      # 다락 침대: 아래는 창고, 사다리로 오른다
    z = 1.18; posts(b, 1.68, 1.62); frame(b, r, z)
    for s in (-1, 1): b.box(s*W/2, -.18, z+.30, .05, L*.78, .06, FRAME, 1.05); [b.box(s*W/2, y, z+.08, .05, .05, .25, FRAME, .95) for y in (-.6, -.1, .4)]
    b.box(0, -L/2, z+.12, W, .05, .30, FRAME, 1.05); mattress(b, z+.04); fold(b, z+.04); quilt(b, r, z+.04, [GREEN, CREAM, YEL], 4, 5, W-.14)
    for s in (-1, 1): b.rod((-.02+s*.17-.30, L/2+.36, 0), (-.02+s*.17-.30, L/2+.08, 1.62), .032, FRAME, 1.12)
    for i in range(5): t = (i+.7)/5.6; b.rod((-.52, L/2+.36-.28*t, 1.62*t), (-.12, L/2+.36-.28*t, 1.62*t), .024, BOARD, .95)
    b.at(.24, .62); [b.turn(0, 0, [(.24+.05*math.sin(math.pi*t), .66*t) for t in (0, .25, .5, .75, 1)], FRAME, 1.05, 14)]; [b.turn(0, 0, [(.262+.02*(t > .3), q), (.262+.02*(t > .3), q+.04)], IRON, 1.1, 14) for t, q in ((.2, .09), (.5, .53))]; b.disc(.21, .67, DARK, 1.1, 14); b.at()
    for x, y, c in ((-.30, .30, 'D8C49A'), (.22, -.10, 'CDB687'), (-.22, -.35, 'D8C49A')): b.ball(x, y, .24, .27, c, 1, .9); b.turn(x, y, [(.07, .45), (.05, .5), (.10, .57)], c, .9, 9)
def bed_C(b, r):      # 마녀의 달 침대: 초승달 머리판, 별 이불, 머리맡의 책과 초
    posts(b, .70, .46, c=DARK, R=.055); frame(b, r, c=DARK); b.box(0, -L/2, .28, W, .07, .40, DARK, 1.15, .02)
    n = 18; R = .43; out = [(R*math.cos(t), R*math.sin(t)) for t in [math.radians(-62)+math.radians(-236)*i/n for i in range(n+1)]]      # 바깥 호
    tip0, tip1 = out[0], out[-1]; o = Vector((.17, .045)); r2 = (Vector(tip0)-o).length; a0, a1 = [math.atan2(p[1]-o.y, p[0]-o.x) for p in (tip1, tip0)]
    a1 = a1 if a1 > a0 else a1+TAU
    inn = [(o.x+r2*math.cos(a0+(a1-a0)*i/n), o.y+r2*math.sin(a0+(a1-a0)*i/n)) for i in range(1, n)]
    for i in range(n):      # 초승달은 오목해서 네모로 나눠 붙인다
        q = [out[i], out[i+1], ([out[-1]]+inn+[out[0]])[::-1][i+1], ([out[-1]]+inn+[out[0]])[::-1][i]]; slab(b, [(x+.12, z+.98) for x, z in q], -L/2-.035, -L/2+.035, GOLD, 1.02)
    p = [(.24+.13*(1 if i % 2 == 0 else .45)*math.sin(TAU*i/10), 1.02+.13*(1 if i % 2 == 0 else .45)*math.cos(TAU*i/10)) for i in range(10)]; slab(b, p, -L/2-.02, -L/2+.02, GOLD, 1.12); b.box(.24, -L/2, .66, .025, .025, .28, GOLD, .8, 0)
    mattress(b, .34, pc='E9DFF0'); b.box(0, .335, .34, W-.05, 1.33, .215, NAVY, 1.15, .06); b.box(0, -.36, .47, W-.04, .2, .10, PURPLE, 1.25, .04)
    for s in (-1, 1): b.box(s*(W/2+.03), .33, .20, .05, 1.32, .30, NAVY, 1.05, .02); b.box(s*(W/2+.034), .33, .19, .055, 1.33, .05, GOLD, .95, .01)
    b.box(0, L/2+.02, .20, W+.06, .05, .30, NAVY, 1.05, .02); b.box(0, L/2+.024, .19, W+.07, .055, .05, GOLD, .95, .01)
    for x, y, R, a in ((-.33, -.05, .11, .2), (.12, .10, .15, .7), (.40, -.12, .07, 0), (-.38, .42, .08, .5), (-.08, .55, .11, .1), (.36, .50, .12, .4), (-.30, .82, .13, .9), (.14, .86, .075, .3), (.42, .86, .07, .6)): star(b, x, y, .553, R, GOLD, a)
    b.box(W/2+.30, -L/2+.22, 0, .40, .40, .42, DARK, 1.1, .02); b.box(W/2+.30, -L/2+.22, .42, .46, .46, .05, FRAME, 1, .015); b.box(W/2+.30, -L/2+.43, .22, .30, .02, .14, FRAME, .9); b.ball(W/2+.30, -L/2+.445, .29, .022, GOLD)
    books(b, W/2+.24, -L/2+.26, .47, ((RED, 8), ('4E7A6A', -10))); candle(b, W/2+.42, -L/2+.13, .47, .15)
BED = {'A': bed_A, 'B': bed_B, 'C': bed_C}
