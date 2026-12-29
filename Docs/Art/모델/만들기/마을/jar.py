# 진열대에 놓고 파는 팁 항아리 후보. 기준은 UI_TipJarIcon(갈색 뚜껑, 옅은 하늘색 유리, 노란 동전, 크림색 이름표). 바닥이 z=0, 앞이 +y, 지름 0.46m, 높이 0.58m쯤
import math, random
from mathutils import Matrix, Vector
from village import V, TAU
from goods import FOOD, GLASS, GOLD, LID, PAPER, xt, ic
EDGE, INK = ic('E8A93A'), '2A1A12'      # INK: 게임의 외곽선은 얕은 턱에 나오지 않아, 조금 큰 어두운 판을 뒤에 대어 펜 선을 낸다
def coin(b, o, M, k, q=.066, h=.022, mark=False):      # M의 x축이 동전의 앞을 보는 방향. 안쪽 원은 이름표에만 (겹동그라미가 많으면 도넛처럼 보인다)
    b.m = o @ M; xt(b, [(q, -h), (q, 0)], GOLD, k, 14); xt(b, [(q+.007, -h), (q+.007, -.005)], INK, 1, 14); mark and xt(b, [(q*.58, -h), (q*.58, .004)], EDGE, 1, 10); b.m = o
RZ, T = (lambda a: Matrix.Rotation(a, 4, 'Z')), Matrix.Translation
def side(b, o, r, R, rows, n, skip=.62):      # 유리에 붙은 동전. 이름표 자리(앞)는 비운다
    for j, z in enumerate(rows):
        for i in range(n):
            a = TAU*(i+j*.5)/n; d = abs((a-math.pi/2+math.pi) % TAU-math.pi)
            if d > skip or z > .27: coin(b, o, RZ(a) @ T((R+.012-.009*((i+j) % 2), 0, z)), r.choice([.93, 1, 1.05]), .074)
def label(b, o, y, z=.1, s=1.): b.m = o; b.box(0, y-.012, z, .2*s, .04, .16*s, PAPER, 1, .008); b.box(0, y-.017, z-.007, .2*s+.014, .04, .16*s+.014, INK, 1, .008); coin(b, o, RZ(math.pi/2) @ T((y+.018, 0, z+.08*s)), .96, .055*s, mark=True)
def lid(b, o, M, R, h=.085): b.m = o @ M; b.turn(0, 0, [(R-.02, 0), (R, .015), (R, h-.015), (R-.02, h)], LID, 1, 22); b.turn(0, 0, [(R-.004, -.007), (R-.004, .003)], INK, 1, 22); b.m = o
def heap(b, o, r):      # 위에서 보이는 동전 더미: 바깥 고리, 안쪽 셋, 맨 위 하나. 거의 눕혀야 동전으로 읽힌다
    flat = lambda x, y, z, a, k: coin(b, o, T((x, y, z)) @ RZ(a) @ Matrix.Rotation(-math.pi/2+.16, 4, 'Y'), k, .07, .024)
    for n, q, z, s in ((6, .105, .452, 0), (3, .055, .482, .5), (1, 0, .512, 0)): [flat(q*math.cos(TAU*i/n+s), q*math.sin(TAU*i/n+s), z+.007*(i % 2), TAU*i/n+s, r.choice([.94, 1, 1.05])) for i in range(n)]
def jar_A(b, r):      # 아이콘 그대로: 뚜껑을 닫은 항아리
    o = b.m.copy(); R = .22; b.turn(0, 0, [(R-.035, 0), (R, .04), (R, .33)], GOLD, .92, 24); b.turn(0, 0, [(R, .331), (R, .36), (R-.03, .415), (.15, .47)], GLASS, 1, 24); side(b, o, r, R, (.085, .185, .285), 12); label(b, o, R+.012); lid(b, o, T((0, 0, .465)), .175, .1)
def jar_B(b, r):      # 넓은 어깨: 뚜껑을 작게 하고 동전을 어깨까지 채워 위에서도 노란 동전이 고리처럼 보인다
    o = b.m.copy(); R = .235; b.turn(0, 0, [(R-.035, 0), (R, .04), (R, .32), (R-.02, .36), (.12, .425)], GOLD, .92, 24); b.turn(0, 0, [(.125, .415), (.112, .5)], GLASS, 1, 22); side(b, o, r, R, (.085, .185, .29), 12)
    for i in range(9): coin(b, o, RZ(TAU*(i+.25)/9) @ T((.178, 0, .402)) @ Matrix.Rotation(-math.radians(62), 4, 'Y'), r.choice([.96, 1, 1.05]), .06)
    label(b, o, R+.012); lid(b, o, T((0, 0, .49)), .13, .085)
def jar_C(b, r):      # 뚜껑을 열어 옆에 기대 둔 항아리: 동전이 수북하다
    o = b.m.copy(); R = .22; b.turn(0, 0, [(R-.035, 0), (R, .04), (R, .33)], GOLD, .92, 24); b.turn(0, 0, [(R, .331), (R, .37), (R-.022, .41), (R-.022, .45), (R-.05, .45), (R-.05, .4)], GLASS, 1, 24); side(b, o, r, R, (.085, .185, .285), 12); label(b, o, R+.012)
    b.turn(0, 0, [(R-.055, .38), (R-.055, .435)], GOLD, .92, 20); heap(b, o, r); lid(b, o, T((-.29, .13, .165)) @ RZ(math.radians(205)) @ Matrix.Rotation(math.radians(72), 4, 'Y') @ T((0, 0, -.04)), .175, .075)
JARS = {'A': jar_A, 'B': jar_B, 'C': jar_C}
def make(k): b = V(); JARS[k](b, random.Random(4)); b.m = Matrix(); return b
