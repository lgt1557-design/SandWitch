# 이웃의 일터 소품: 브루노의 모루, 릴리의 꽃수레, 마르타의 장사 짐. 가운데가 원점, 앞면이 +y. 도구는 마을/village
import sys, os, math; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '마을'))
from village import V, TAU, BOARD, FRAME, DARK, STONE, IRON, WATER, CREAM, ROPE, bucket, awning
STEEL, FIRE, EMBER, PINK, YEL, WHITE, LEAF, POT, PURPLE, MUST, TEAL, GOLD = '6F7780', 'FF8A2A', 'FFD25A', 'E0607C', 'F2C443', 'F6EFDF', '5E8C4A', 'B96B47', '6B4A86', 'D79A3A', '3B8F88', 'E8B84A'

def anvil(b, z, s=1.0, x=0, y=0):
    '''모루: 발, 잘록한 허리, 윗면, 한쪽 뿔'''
    b.box(x, y, z, .62*s, .40*s, .10*s, STEEL, .8, .03); b.box(x, y, z+.10*s, .34*s, .24*s, .16*s, STEEL, .72, .03)
    b.box(x+.04*s, y, z+.25*s, .74*s, .32*s, .19*s, STEEL, 1.0, .025); b.box(x+.04*s, y, z+.435*s, .72*s, .30*s, .015*s, STEEL, 1.35, 0)
    m = b.m.copy(); b.at(x-.33*s, y, z+.35*s, 0, -90); b.turn(0, 0, [(.13*s, 0), (.115*s, .14*s), (.07*s, .30*s), (.015*s, .40*s)], STEEL, 1.1, 10); b.m = m
def hammer(b, x, y, z, rz=0):
    b.at(x, y, z, 0, 0, rz); b.rod((0, 0, .055), (.46, 0, .055), .022, FRAME, 1.15); b.box(0, 0, 0, .12, .24, .12, IRON, 1.1, .02); b.at()
def stump(b, r, h, R=.40):
    b.turn(0, 0, [(R*1.12, 0), (R*1.0, .10), (R*.97, h)], FRAME, .78, 14); b.disc(R*.97, h+.004, BOARD, .95, 14); b.disc(R*.62, h+.010, BOARD, .82, 14); b.disc(R*.5, h+.016, BOARD, .98, 14)
    b.turn(0, 0, [(R*1.0+.012, h-.13), (R*.99+.012, h-.07)], IRON, 1, 14)
def anvil_A(b, r):      # 그루터기 위의 모루와 물통
    stump(b, r, .46); anvil(b, .46, 1.15); hammer(b, .02, .02, .975, 28); bucket(b, .78, .22, 0, 1.25)
    b.at(.78, .22, 0); b.disc(.185, .352, WATER, 1, 12); b.at(); b.rod((-.62, .05, .02), (-.40, -.05, .62), .02, STEEL, 1.1); b.rod((-.70, -.08, .02), (-.44, -.1, .56), .02, IRON, 1.2)
def anvil_B(b, r):      # 모루와 돌 화덕: 불이 보여서 멀리서도 대장간
    b.at(-.62); stump(b, r, .42, .36); b.at(); anvil(b, .42, 1.05, -.62, 0); hammer(b, -.62, 0, .89, 28)
    for j in range(3):
        for i in range(3):
            for y in (-.36, .36): b.box(.62+(i-1)*.35+(.04 if j % 2 else -.02), y, j*.23, .33, .24, .215, STONE, r.choice([.88, .95, 1, 1.06]), .03)
        for x in (.22, 1.02): b.box(x, 0, j*.23, .24, .46, .215, STONE, r.choice([.88, .95, 1, 1.06]), .03)
    b.box(.62, 0, .3, .58, .5, .2, DARK, .45, 0)
    for i in range(16): b.ball(.62+r.uniform(-.24, .24), r.uniform(-.2, .2), .52+r.uniform(0, .05), r.uniform(.05, .085), r.choice([FIRE, EMBER, FIRE, '4A3A36']))
    b.box(.62, -.40, .69, 1.1, .2, .62, STONE, .85, .04); b.box(.62, -.40, 1.29, 1.2, .3, .1, STONE, 1.05, .03); b.rod((.95, .3, .72), (.62, .02, .60), .022, STEEL, 1.2)

def bloom(b, r, x, y, z, R, c, n=6):
    '''꽃 한 다발: 잎 덩어리 위에 둥근 꽃송이'''
    b.ball(x, y, z, R, LEAF, r.choice([.9, 1, 1.08]), .8)
    for i in range(n):
        t = TAU*i/n + r.uniform(-.2, .2); q = R*(.68 if i else 0); b.ball(x+q*math.cos(t), y+q*math.sin(t), z+R*(.62 if i else .9), R*.38, c, r.choice([.94, 1, 1.05]))
def pot(b, r, x, y, z, R, c, tin=False):
    b.at(x, y, z); b.turn(0, 0, [(R*.62, 0), (R*.86, R*1.0), (R*.98, R*1.02), (R*.98, R*1.24)], '8FA3A8' if tin else POT, 1, 12); b.at(); bloom(b, r, x, y, z+R*1.55, R*1.12, c)
def wheel(b, x, y, R):
    b.at(x, y, R, 90); b.stone(R, R*.78, -.04, .04, 0, TAU-1e-4, FRAME, .85, .01, 18); b.turn(0, 0, [(R*.2, -.07), (R*.2, .07)], DARK, 1.1, 10); b.at()
    for i in range(4): t = math.pi*i/4+.3; q = Vector_((math.cos(t), 0, math.sin(t)))*R*.84; o = Vector_((x, y, R)); b.rod(o-q, o+q, .026, FRAME, 1.05, 6)
from mathutils import Vector as Vector_
COL = [PINK, YEL, WHITE, 'C9473A', '8E6BB5']
def cart_A(b, r):      # 꽃수레: 바퀴 둘, 손잡이, 화분 두 줄
    b.box(0, 0, .50, 2.0, .92, .07, BOARD)
    for s in (-1, 1): b.box(0, s*.46, .52, 2.06, .05, .2, LEAF, 1.05 if s > 0 else .95); b.box(s*1.02, 0, .52, .05, .92, .2, LEAF, .95); wheel(b, -.25, s*.56, .40); b.rod((1.0, s*.33, .60), (1.55, s*.33, .78), .036, FRAME)
    b.rod((1.52, -.4, .77), (1.52, .4, .77), .034, FRAME, .95); b.box(.82, .3, 0, .08, .08, .5, FRAME, .82); b.box(.82, -.3, 0, .08, .08, .5, FRAME, .82)
    for j in range(2):
        for i in range(4): pot(b, r, -.74+i*.49, .22-.45*j, .57+.14*j, .2, COL[(i+j*2) % 5], (i+j) % 3 == 1)
def cart_B(b, r):      # 줄무늬 지붕을 얹은 꽃수레
    cart_A(b, r)
    for s in (-1, 1): b.box(s*.98, -.42, .52, .08, .08, 1.40, FRAME, .85); b.box(s*.98, .2, .52, .08, .08, 1.18, FRAME, .85)
    awning(b, b, 2.2, .30, 1.70, -.62, 2.02, 7, CREAM, LEAF)

def roll(b, a, c, R, k, band):
    b.rod(a, c, R, k, 1, 12); a, c = Vector_(a), Vector_(c); d = (c-a).normalized()
    for t in (.2, .8): p = a+(c-a)*t; b.rod(p-d*.035, p+d*.035, R+.012, band, 1, 12)
    for p, e in ((a, -d), (c, d)): b.rod(p, p+e*.012, R*.55, CREAM, .9, 10)
def chest(b, x, y, z, w=.62, d=.42, h=.32, c=FRAME):
    b.box(x, y, z, w, d, h, c, .95, .02); b.box(x, y, z+h, w+.03, d+.03, .09, c, 1.12, .03)
    for s in (-1, 1): b.box(x+s*w*.32, y, z-.004, .06, d+.045, h+.10, GOLD, .85, .01)
    b.box(x, y+d/2+.01, z+h-.05, .11, .04, .13, GOLD, 1.1)
def vase(b, x, y, z, s, c):
    b.at(x, y, z); b.turn(0, 0, [(.07*s, 0), (.15*s, .12*s), (.13*s, .26*s), (.055*s, .36*s), (.085*s, .43*s)], c, 1, 12); b.turn(0, 0, [(.153*s, .10*s), (.150*s, .16*s)], GOLD, 1, 12); b.at()
def glass(b, x, y, z, s=1.0):
    '''마르타가 말하는 모래시계'''
    b.at(x, y, z); [b.turn(0, 0, [(.12*s, q*s), (.12*s, (q+.03)*s)], GOLD, 1, 10) for q in (0, .37)]; b.turn(0, 0, [(.085*s, .03*s), (.08*s, .13*s), (.018*s, .2*s)], 'E9C98A', 1, 10); b.turn(0, 0, [(.018*s, .2*s), (.08*s, .27*s), (.085*s, .37*s)], 'CFE3E0', 1, 10)
    for t in range(3): a = TAU*t/3+.5; b.rod((.1*s*math.cos(a), .1*s*math.sin(a), .02*s), (.1*s*math.cos(a), .1*s*math.sin(a), .38*s), .012*s, GOLD, .9, 5)
    b.at()
def rug(b, w, d, c, c2):
    b.box(0, 0, 0, w, d, .022, c, 1, 0); b.box(0, 0, .004, w-.16, d-.16, .022, c2, 1, 0); b.box(0, 0, .008, w-.26, d-.26, .022, c, 1.06, 0)
    for i in range(3): b.at((i-1)*w*.28, 0, .012, 0, 0, 45); b.box(0, 0, 0, .24, .24, .022, c2, 1.1, 0); b.at()
    for s in (-1, 1):
        for i in range(round(d/.09)): b.box(s*(w/2+.035), -d/2+.05+i*.09, 0, .08, .03, .015, CREAM, 1, 0)
def pack_A(b, r):      # 쌓아 둔 짐: 궤짝, 말아 둔 양탄자, 보따리
    chest(b, -.12, -.12, 0, .86, .56, .36); roll(b, (-.58, -.22, .57), (.42, -.22, .57), .125, PURPLE, GOLD); roll(b, (-.52, .04, .56), (.36, .04, .56), .11, TEAL, GOLD); roll(b, (-.50, -.1, .77), (.34, -.1, .77), .11, MUST, PURPLE)
    b.ball(.62, .02, .24, .27, MUST, 1, .9); b.turn(.62, .02, [(.07, .45), (.055, .51), (.12, .60)], MUST, .85, 10); b.turn(.62, .02, [(.075, .47), (.075, .51)], PURPLE, 1, 10); vase(b, -.36, .42, 0, 1.0, TEAL); glass(b, .06, .42, 0, .95)
def pack_B(b, r):      # 펼친 자리: 양탄자 위에 물건을 늘어놓는다
    rug(b, 1.9, 1.15, PURPLE, MUST); chest(b, -.52, -.22, .03, .62, .42, .30); roll(b, (.18, -.36, .15), (.88, -.36, .15), .12, TEAL, GOLD); roll(b, (.2, -.36, .35), (.86, -.36, .35), .095, MUST, PURPLE)
    vase(b, -.70, .30, .03, 1.0, TEAL); vase(b, -.38, .34, .03, .8, 'C9473A'); glass(b, 0, .26, .03, 1.15); vase(b, .36, .30, .03, 1.1, '4E6FA8'); b.at(.70, .26, .03); b.turn(0, 0, [(.08, 0), (.17, .07), (.185, .10)], GOLD, 1, 14); b.at(); [b.ball(.70+.07*math.cos(i*2.1), .26+.07*math.sin(i*2.1), .14, .055, ('C9473A', TEAL, PURPLE)[i]) for i in range(3)]
PROP = {'모루': (anvil_A, anvil_B), '꽃수레': (cart_A, cart_B), '장사짐': (pack_A, pack_B)}
