# 가게가 얼마나 한가한가: 먹는 시간과 포장 손님의 효과를 견준다. 실제 플레이가 아니라 어림이다.
# 실행: & "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" -I -X utf8 Docs/계산/한가함_모의계산.py
# 규칙은 GuestQueue.cs와 LunchRules.asset(2026-12-30)을 따른다. 나르는 초와 값은 가게_값_모의계산.py의 어림이다. 실수와 재료 떨어짐은 뺐다.
import random
from statistics import mean
ARRIVE, PATIENCE, OPEN, PAY, TIP = 5., 40., 300., 60, .5     # 문을 5분 연다. 값은 첫날 메뉴 둘의 평균(브론즈)
HANDS = {'느린 손': 9., '보통 손': 6., '빠른 손': 3.}
STEP = .1

def day(seats, eat, make, go_every=0, go_room=0, calm=0, seed=0):
    """go_every: 포장 손님이 오는 간격(초), go_room: 한 번에 기다릴 수 있는 포장 손님. 포장은 바에서 바로 건네고(1초) 팁이 없다
    calm: 이만큼(초) 만들 주문이 없었을 때만 포장 손님이 온다. 0이면 이 규칙을 쓰지 않는다"""
    r = random.Random(seed); t = 0.; nxt = 0.; gnxt = go_every * .5
    wait, ready, eating, going = [], [], [], 0; busy = 0.; idle = 0.; job = None; got = sold = lost = gone = 0; quiet = 0.
    while t < OPEN:
        t += STEP
        eating = [e for e in eating if e > t]
        for g in [g for g in wait if t - g[0] > PATIENCE]:
            wait.remove(g); lost += 1
        inside = sum(not g[1] for g in wait) + len(ready) + len(eating) + going
        if inside < seats:
            nxt -= STEP
            if nxt <= 0: wait.append((t, False)); nxt = ARRIVE
        if go_every and sum(g[1] for g in wait) + (job is not None and job[0] == 'make' and job[1][1]) < go_room:
            gnxt -= STEP
            if gnxt <= 0: wait.append((t, True)); gnxt = go_every * r.uniform(.8, 1.2)
        quiet = 0. if wait or (job and job[0] == 'make') else quiet + STEP
        if calm and quiet >= calm: wait.append((t, True)); quiet = 0.
        wait.sort()
        if job and t >= busy:
            kind, g = job; job = None
            if kind == 'make':
                if g[1]: got += PAY; sold += 1; gone += 1
                else: ready.append(g); going -= 1
            else:
                for x in g:
                    eating.append(t + eat); going -= 1; sold += 1; got += PAY * (1 + TIP * max(0, 1 - (t - x[0]) / PATIENCE))
        if job is None:
            if ready and (not wait or len(ready) >= 3):
                g = ready[:3]; del ready[:3]; going += len(g); job = ('serve', g); busy = t + 2.5 + len(g)
            elif wait:
                g = wait.pop(0); going += not g[1]; job = ('make', g); busy = t + make * r.uniform(.8, 1.2) + (1 if g[1] else 0)
            else: idle += STEP
    return idle / OPEN * 100, sold, lost, got / 100, gone

def show(title, **k):
    print('\n' + title); print('탁자 | ' + ' | '.join(f'{h}: 노는 시간, 판 수(포장), 놓침, 실버' for h in HANDS))
    for seats in (2, 3, 5, 6):
        out = []
        for m in HANDS.values():
            a = [mean(x) for x in zip(*(day(seats, make=m, seed=s, **k) for s in range(30)))]
            out.append(f'{a[0]:3.0f}% {a[1]:4.0f}({a[4]:2.0f}) {a[2]:3.0f} {a[3]:5.1f}')
        print(f'{seats}    | ' + ' | '.join(out))

if __name__ == '__main__':
    show('지금: 먹기 30초', eat=30)
    show('먹기 20초', eat=20)
    show('먹기 15초', eat=15)
    show('먹기 30초 + 포장 (15초마다, 한 명까지)', eat=30, go_every=15, go_room=1)
    show('먹기 30초 + 포장 (10초마다, 두 명까지)', eat=30, go_every=10, go_room=2)
    show('먹기 20초 + 포장 (15초마다, 한 명까지)', eat=20, go_every=15, go_room=1)
    show('먹기 20초 + 포장 (15초마다, 두 명까지)', eat=20, go_every=15, go_room=2)
    show('먹기 30초 + 할 일이 3초 없으면 포장', eat=30, calm=3)
    show('먹기 30초 + 할 일이 5초 없으면 포장', eat=30, calm=5)
    show('먹기 20초 + 할 일이 5초 없으면 포장', eat=20, calm=5)
