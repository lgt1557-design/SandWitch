# 직원을 두면 주인공이 얼마나 심심해지는가: 노는 시간과 버는 돈을 견준다. 실제 플레이가 아니라 어림이다. (Docs/직원_계획.md 2장)
# 실행: & "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" -I -X utf8 Docs/계산/직원_한가함_모의계산.py
#
# 손님과 포장 손님의 규칙은 GuestQueue.cs, LunchRun.cs, LunchRules.asset(2026-12-30, b648401)을 따랐다.
# 주문의 종류와 값, 손의 빠르기, 직원의 점수는 가게_값_모의계산.py의 것을 그대로 불러 쓴다(값을 두 곳에 적지 않으려고).
#
# "노는 시간": 문을 연 동안, 만들 주문도 나를 샌드위치도 없어서 조리대에 서 있기만 한 시간.
import importlib.util
import os
import random
import sys
from concurrent.futures import ProcessPoolExecutor
from functools import partial
from pathlib import Path

sys.dont_write_bytecode = True      # __pycache__를 남기지 않는다
spec = importlib.util.spec_from_file_location('shop_value', Path(__file__).with_name('가게_값_모의계산.py'))
V = importlib.util.module_from_spec(spec)
spec.loader.exec_module(V)

OPEN = 440.0                       # 문을 연 초. 가게_값_모의계산의 10번과 같다
STEP = 0.1
TAKEOUT_AFTER, TAKEOUT_RATE = 5.0, 0.5   # LunchRules.asset
RUNS = 24
PRICE = V.VALUE['price']
WAGE = V.VALUE['wage']

# 가게의 크기: 탁자, 열린 메뉴와 주문 (그 크기로 넓힐 즈음의 것. 가게_값_제안 3장), 직원의 점수
START = dict(menus=['Ham', 'Egg'], kinds=['기본'])
MIDDLE = dict(menus=['Ham', 'Egg', 'Tuna', 'Bacon'], kinds=['기본', '섞인 순서', '추가 재료'])
FULL = dict(menus=list(V.MENU), kinds=list(V.KIND_WEIGHT))
SHOPS = {
    '좁은 가게 (탁자 2)': dict(seats=2, point=0, **START),
    '좁은 가게 (탁자 3)': dict(seats=3, point=0, **START),
    '가운데 가게 (탁자 5)': dict(seats=5, point=2, **MIDDLE),
    '큰 가게 (탁자 6)': dict(seats=6, point=4, **FULL),
}
STAFF = {'직원 없음': (0, 0), '서빙 하나': (1, 0), '조리 하나': (0, 1), '둘 다': (1, 1), '둘씩': (2, 2)}

# 규칙. mine: 포장 손님을 부르는 시계가 "내 손이 빈 시간"을 센다(직원이 만드는 주문은 세지 않는다). 포장 주문은 나만 만든다
#       ahead: 그 시계가 내가 만드는 동안에도 간다. 곧 "아무도 안 맡은 주문이 없는 시간"을 센다. 그래서 다음 포장 손님이 미리 와 있다
#       after: 그 시계의 초, yield_for: 새 주문을 조리 직원이 맡기 전에 나를 기다려 주는 초, arrive: 손님이 오는 간격
RULES = {
    '그대로': dict(),
    '가. 내 손이 5초 비면 포장': dict(mine=True),
    '나. 내 손이 1초 비면 포장 (추천)': dict(mine=True, after=1.0),
    '다. 다음 포장이 미리 온다': dict(mine=True, ahead=True, after=3.0, seated_first=True),
    '버림 1. 가 + 새 주문 4초 양보': dict(mine=True, yield_for=4.0),
    '버림 2. 앉는 손님의 간격 3초': dict(arrive=3.0),
}
PICK = RULES['나. 내 손이 1초 비면 포장 (추천)']


class Guest:
    __slots__ = 'came takeout pay seconds amounts right'.split()


def new_guest(t, takeout, bag, shop, hand, rng):
    if not bag:
        bag += [k for k in shop['kinds'] for _ in range(V.KIND_WEIGHT[k])]
        rng.shuffle(bag)
    items = sorted({i for m in shop['menus'] for i in V.MENU[m]})
    order = None
    while order is None:   # 아직 못 만드는 종류면 기본 주문으로
        kind = bag.pop() if bag else '기본'
        order = V.make_order(kind, shop['menus'], items, PRICE, rng)
    g = Guest()
    g.came, g.takeout, g.right = t, takeout, V.RIGHT
    g.amounts, pay = order
    g.pay = round(pay * TAKEOUT_RATE) if takeout else pay
    g.seconds = V.seconds_of(kind, g.amounts, hand) * rng.uniform(.85, 1.15)
    return g


def day(seed, hand, shop, waiters=(), cooks=(), mine=False, ahead=False, after=TAKEOUT_AFTER, yield_for=0.0, arrive=V.ARRIVE, help_serve=False, play=True, seated_first=False):
    """waiters, cooks: 직원의 점수들. help_serve: 서빙 직원이 있어도 만들 것이 없으면 나도 나른다. play=False: 나는 가게를 비웠다. seated_first: 포장은 앉은 손님의 주문이 없을 때만 만든다"""
    rng = random.Random(seed)
    seats, bag = shop['seats'], []
    t = until_next = quiet = 0.0
    waiting, ready, eating = [], [], []          # 아무도 안 맡은 주문, 다 만든 것, 먹기가 끝나는 때
    me = None                                    # (끝나는 때, 'make' 또는 'serve', 손님들)
    staff = [[None, 'waiter', p] for p in waiters] + [[None, 'cook', p] for p in cooks]
    out = dict(idle=0.0, longest=0.0, mine=0, theirs=0, takeout=0, lost=0, money=0.0, cost=0.0)
    gap = 0.0

    def pay_for(g, extra=0.0):
        paid = g.pay * g.right
        out['money'] += paid if g.takeout else paid * (1 + (V.MAX_TIP + extra) * max(0.0, 1 - (t - g.came) / V.PATIENCE))
        out['cost'] += V.cost_of(g.amounts)
        if not g.takeout:
            eating.append(t + V.EAT)

    while t < OPEN or waiting or ready or me or eating or any(s[0] for s in staff):
        t += STEP
        is_open = t < OPEN
        eating[:] = [e for e in eating if e > t]
        # 하던 일이 끝난다
        if me and t >= me[0]:
            for g in me[2]:
                if me[1] == 'serve' or g.takeout:
                    pay_for(g)
                else:
                    ready.append(g)
                if me[1] == 'make':
                    out['takeout' if g.takeout else 'mine'] += 1
            me = None
        for s in staff:
            if s[0] and t >= s[0][0]:
                g = s[0][1]
                if s[1] == 'waiter':
                    pay_for(g, V.WAITER_TIP[s[2] - 1])
                else:
                    out['theirs'] += 1
                    if g.takeout:
                        pay_for(g)
                    else:
                        ready.append(g)
                s[0] = None
        # 지친 손님이 떠난다. 직원이 만들기 시작한 손님은 떠나지 않는다
        for g in [g for g in waiting if t - g.came >= V.PATIENCE]:
            waiting.remove(g)
            out['lost'] += 1
        if me and me[1] == 'make' and t - me[2][0].came >= V.PATIENCE:
            me = None
            out['lost'] += 1
        # 손님이 온다
        cooking = [s[0][1] for s in staff if s[1] == 'cook' and s[0]]
        making = me[2] if me and me[1] == 'make' else []
        carrying = [s[0][1] for s in staff if s[1] == 'waiter' and s[0]] + (me[2] if me and me[1] == 'serve' else [])
        inside = sum(not g.takeout for g in waiting + cooking + making + ready + carrying) + len(eating)
        if is_open and inside < seats:
            until_next -= STEP
            if until_next <= 0:
                waiting.append(new_guest(t, False, bag, shop, hand, rng))
                until_next = arrive
        at_counter = play and not (me and me[1] == 'serve')
        busy = waiting or (making and not ahead) or (cooking and not mine)
        quiet = 0.0 if busy else quiet + STEP
        if is_open and at_counter and quiet >= after:
            waiting.append(new_guest(t, True, bag, shop, hand, rng))
            quiet = 0.0
        # 내가 먼저 맡고, 남은 것을 직원이 맡는다
        if me is None and play:
            serve_now = ready and (not waiters or help_serve) and (not waiting or len(ready) >= V.CARRY)
            if serve_now:
                carried = ready[:V.CARRY]
                del ready[:V.CARRY]
                me = (t + V.SERVE[0] + V.SERVE[1] * len(carried), 'serve', carried)
            elif waiting:
                g = next((g for g in waiting if not g.takeout), waiting[0]) if seated_first else waiting[0]
                waiting.remove(g)
                me = (t + g.seconds, 'make', [g])
        for s in staff:
            if s[0]:
                continue
            if s[1] == 'waiter' and ready:
                s[0] = (t + V.WAITER_SEC[s[2] - 1], ready.pop(0))
            elif s[1] == 'cook':
                can = [g for g in waiting if not (g.takeout and mine) and t - g.came >= yield_for]
                if can:
                    g = can[0]
                    waiting.remove(g)
                    wrong = sum(rng.random() > V.COOK_RIGHT[s[2] - 1] for _ in g.amounts)
                    g.right = max(0.0, 1 - wrong / sum(g.amounts.values()))
                    s[0] = (t + V.COOK_SEC[s[2] - 1], g)
        if is_open:
            gap = 0.0 if me else gap + STEP
            out['idle'] += 0.0 if me else STEP
            out['longest'] = max(out['longest'], gap)
    out['idle'] *= 100 / OPEN
    out['net'] = (out['money'] - out['cost'] - WAGE * (sum(waiters) + sum(cooks))) / 100
    return out


def job(args):
    hand, shop, waiters, cooks, rule = args
    days = [day(s, hand, shop, waiters, cooks, **rule) for s in range(RUNS)]
    return {k: sum(d[k] for d in days) / RUNS for k in days[0]}


def cell(r):
    return f"{r['idle']:3.0f}% ({r['longest']:4.1f}초) {r['net']:4.0f}실버, 놓침 {r['lost']:.0f}"


def hired(shop, staff):
    w, c = STAFF[staff]
    return (shop['point'],) * w, (shop['point'],) * c


def main():
    hands = list(V.HANDS)
    cases = [('좁은 가게 (탁자 2)', '직원 없음'), ('좁은 가게 (탁자 3)', '직원 없음')]
    cases += [('가운데 가게 (탁자 5)', s) for s in list(STAFF)[:4]] + [('큰 가게 (탁자 6)', s) for s in STAFF]
    with ProcessPoolExecutor(max(2, min(8, (os.cpu_count() or 4) - 1))) as pool:
        def table(title, rows):
            """rows: (이름, 가게, 서빙, 조리, 규칙)"""
            print(f'\n## {title}\n' + ' | '.join(['', *hands]))
            got = list(pool.map(job, [(h, *row[1:]) for row in rows for h in hands]))
            for i, row in enumerate(rows):
                print(row[0] + ' | ' + ' | '.join(cell(r) for r in got[i * 3:i * 3 + 3]))
            return got

        print('칸마다: 노는 시간 (가장 길게 이어서 논 초) 하루에 남는 돈(재료값과 일당을 뺀 실버), 놓친 손님')
        first = table('1. 지금 규칙 그대로 직원만 더하면', [(f'{s}, {w}', SHOPS[s], *hired(SHOPS[s], w), {}) for s, w in cases])
        print('\n   하루의 샌드위치: 내가 만든 것 + 포장 + 직원이 만든 것')
        for i, (s, w) in enumerate(cases):
            print(f'   {s}, {w} | ' + ' | '.join(f"{r['mine']:.0f} + {r['takeout']:.0f} + {r['theirs']:.0f}" for r in first[i * 3:i * 3 + 3]))
        for s, w in cases[3:]:
            table(f'2. 막는 규칙 견주기: {s}, {w}', [(name, SHOPS[s], *hired(SHOPS[s], w), rule) for name, rule in RULES.items()])
        big = SHOPS['큰 가게 (탁자 6)']
        table('3. 규칙 나의 초를 바꾸면', [(f'{s}, {w}, {a:.0f}초', SHOPS[s], *hired(SHOPS[s], w), dict(mine=True, after=a))
                                   for s, w in (cases[3], cases[5], cases[-1]) for a in (5., 3., 2., 1.)])
        table('4. 직원의 점수를 바꾸면: 큰 가게, 둘씩, 규칙 나', [(f'{p}점', big, (p, p), (p, p), PICK) for p in (2, 3, 4, 5)])
        table('5. 서빙 직원이 있어도 나도 나르면: 큰 가게', [(f'{w}, {name}', big, *hired(big, w), dict(rule, help_serve=True))
                                                   for w in ('서빙 하나', '둘 다', '둘씩') for name, rule in list(RULES.items())[:3:2]])
        table('6. 내가 가게를 비우면: 큰 가게 (돈만 본다)', [(w, big, *hired(big, w), dict(PICK, play=False)) for w in ('둘 다', '둘씩')])
        table('7. 직원이 없는 날에도 규칙 나를 쓰면', [(s, SHOPS[s], (), (), PICK) for s in SHOPS])


# 계산의 한계 (직원_계획.md 2장에도 적었다)
# - 손의 빠르기, 나르는 시간, 직원의 초는 어림이다. 플레이를 재어 맞춘 것이 아니다
# - 손님은 들어오자마자 주문한다(게임과 같다). 직원과 손님이 걷다가 서로 막히는 것은 넣지 않았다
# - 재료가 떨어지는 것, 영업 중에 써는 것과 사러 나가는 것은 뺐다. 포장이 늘면 재료도 더 쓰므로 실제로는 쓸 일이 더 있다
# - 24번의 평균이라 2실버, 1~2%쯤의 차이는 같은 것으로 본다

if __name__ == '__main__':
    main()
