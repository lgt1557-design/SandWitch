# 조리 직원 거북이가 바에서 만드는 동작의 후보 셋. 뼈대(거북이_뼈대.blend)는 그대로 쓰고 팔, 허리, 고개만 움직인다. 게임에는 고른 뒤에 넣는다
# 자세의 칸은 토끼거북이_앉기/poser.py와 같다: 팔은 (앞으로 든 각도, 바깥으로 벌린 각도). 아래가 0, 앞이 90, 위가 180
# 자리와 파묻힘 재기:  blender -b --factory-startup -P Docs/Art/모델/만들기/거북이/cook.py
import bpy, sys, os, math; CK = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(CK, '../토끼거북이_앉기')); sys.dont_write_bytecode = True
from poser import Body
wave = lambda t, c=1, p=0: math.sin(2*math.pi*(t*c+p)); ease = lambda t: (lambda t: t*t*(3-2*t))(min(1, max(0, t))); mix = lambda a, b, w: tuple(x+(y-x)*w for x, y in zip(a, b))
LEGS = dict(thigh=(2, 5), shin=(-2, 4))
def swing(t):      # A: 두 팔을 번갈아 크게 휘젓는다. 한 팔이 옆 위로 올라갈 때 다른 팔은 상판을 쓴다
    s = wave(t); up = lambda w: (mix((94, 8), (128, 62), w), mix((112, -22), (150, 58), w)); (al, fl), (ar, fr) = up(.5+.5*s), up(.5-.5*s)
    return dict(LEGS, hips=3, spine=5, sway=5*s, head=(-6+2*abs(s), 0, -6*s), armL=al, foreL=fl, armR=ar, foreR=fr, fold=6)
def stir(t):      # B: 두 팔을 함께 모아 크게 두 바퀴 섞고, 두 번 톡톡 놓는다
    q = min(1, t/.62); on = ease(t/.07)*(1-ease((t-.55)/.07)); c, s = wave(q, 2, .25)*on, wave(q, 2)*on; hit = lambda a: max(0, math.sin(math.pi*min(1, max(0, (t-a)/.18)))); u = hit(.62)+hit(.81)
    arm = lambda k: (103+7*s+34*u, 14+k*38*c+20*u); fore = lambda k: (116+9*s+34*u, -16+k*52*c+22*u)
    return dict(LEGS, hips=3, spine=5+3*s-5*u, sway=6*c, yaw=10*c, head=(-6-4*u, 0, 5*c), armL=arm(1), foreL=fore(1), armR=arm(-1), foreR=fore(-1), fold=6)
def gather(t):      # C: 두 팔을 양옆으로 활짝 벌렸다가 가운데로 휙 모아 얹는다
    o = ease(t/.42)*(1-ease((t-.52)/.22)); pat = max(0, math.sin(math.pi*min(1, max(0, (t-.76)/.2))))
    return dict(LEGS, hips=3-2*o, spine=6-7*o+3*pat, head=(-5-6*o+5*pat, 0, 0), arm=mix((98+12*pat, 6), (112, 72), o), fore=mix((114+10*pat, -24), (132, 74), o), fold=6)
def rest(t):      # 쉴 때: 두 손을 상판에 얹고 숨만 쉰다. 세 동작 모두 여기서 시작해도 튀지 않는다
    b = wave(t); return dict(LEGS, hips=3, spine=4+b, head=(-4+1.5*b, 0, 0), arm=(103+b, 16), fore=(116+b, -6), fold=6)
COOK = {'A': ('번갈아 휘젓기', 22, swing), 'B': ('섞고 톡톡', 50, stir), 'C': ('벌렸다 모으기', 32, gather)}      # 이름, 길이(1/30초), 자세
SCALE, FLOOR, TOP, EDGE, Z, STEP = 1.5, .05, 1.135, -16.321, -16.05, .25      # 추천 자리 Z와 발판의 높이 STEP. 게임의 크기와 발 높이, 상판의 높이와 뒤 모서리(Prop_CounterBar를 잰 값)
if __name__ == '__main__':
    import numpy as np; bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(os.path.join(CK, '../../거북이_뼈대.blend')) as (a, b): b.objects = ['Rig_Turtle', 'Char_Turtle']; b.actions = ['StandIdle']
    rig, m = b.objects; [bpy.context.scene.collection.objects.link(o) for o in b.objects]; body = Body(rig, m); part = np.array(body.names)[body.part]; hand = np.isin(part, ['LeftHand', 'RightHand']); arm = hand | np.isin(part, ['LeftForeArm', 'RightForeArm', 'LeftArm', 'RightArm'])
    act = next((a for a in bpy.data.actions if a.name == 'StandIdle'), None); rig.animation_data_create(); rig.animation_data.action = act; rig.animation_data.action_slot = act.slots[0]; low = []; deep = []
    for f in range(1, 50, 4):      # 지금의 쉬는 동작을 새 자리에서 틀면
        bpy.context.scene.frame_set(f); P = body.points()*SCALE; front, y = -P[:, 1], P[:, 2]+FLOOR+STEP; low.append(front[y < TOP].max()-(Z-EDGE)); deep.append(front[(y < TOP) & ~arm].max()-(Z-EDGE))
    print('RESULT 새 자리의 StandIdle: 바에 파묻히는 깊이(m, 양수면 파묻힘) 팔', round(float(max(low)), 3), '몸', round(float(max(deep)), 3)); rig.animation_data.action = None
    for lift in (0, STEP):      # 바닥에 설 때와 발판에 설 때
        for k, (n, count, f) in [*COOK.items(), ('쉬기', ('손 얹고 숨쉬기', 48, rest))]:
            stand, over, reach, gap = [], [], [], []
            for i in range(count):
                body.pose(f(i/count)); P = body.points()*SCALE; front, y = -P[:, 1], P[:, 2]+FLOOR+lift; stand.append(front[(y < TOP) & ~arm].max()); at = Z-EDGE; past = arm & (front > at)      # past: 추천 자리에서 바의 모서리를 넘은 팔
                for s in ('LeftHand', 'RightHand'): q = part == s; over.append(front[q].mean() > at and y[q].min() > TOP-.005); reach.append(front[q].max()-at)
                gap.append(y[past].min()-TOP if past.any() else 9)
            print('RESULT', f'발판 {lift}m', k, n, f'몸과 머리가 바에 닿지 않는 z {EDGE+max(stand):.3f}', f'z {Z}에서 손이 상판 위에 있는 시간 {100*sum(over)/len(over):.0f}%', f'손끝이 상판 안으로 {max(reach):.2f}m', f'상판을 넘은 팔의 가장 낮은 곳 {min(gap):+.3f}m')
