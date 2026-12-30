# 레시피와 돈의 모의 계산. 실제 플레이가 아니다. (Docs/레시피와_돈_제안.md 5장)
# 실행: "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" -I -X utf8 Docs/계산/레시피와_돈_모의계산.py
#
# 손님·인내심·먹는 시간·팁의 규칙은 LunchRules.asset과 GuestQueue.cs(2026-12-30)를 따랐다.
# 어림한 것: 치는 빠르기, 서빙 한 번의 시간, 마을에 다녀오는 시간, 틀리는 비율, 어떤 순서로 해금하는가.
import math
import random
from concurrent.futures import ProcessPoolExecutor

# ---- 지금 게임의 값 -------------------------------------------------------
SEATS, ARRIVE, PATIENCE, EAT, MAX_TIP = 6, 5.0, 40.0, 30.0, 0.5
DAY = (27 - 6) * 60 / 2.0          # 06:00~27:00, 1초에 2분 = 630초
SLICE = 4.0                        # 덩어리 하나를 써는 시간
CARRY = 3                          # 한 번에 드는 샌드위치
BREAD = 10                         # 물과 빵

# 재료: (한 장의 매장가(원), 구역, 키)
ITEMS = {
    'Ham': (600, 'M', 'Q'), 'Turkey': (900, 'M', 'W'), 'Tuna': (900, 'M', 'E'), 'American': (450, 'M', 'A'),
    'Cheddar': (750, 'M', 'S'), 'EggMayo': (600, 'M', 'D'), 'Bacon': (900, 'M', 'Z'), 'Pepperoni': (450, 'M', 'X'),
    'Salami': (450, 'M', 'C'), 'Chicken': (900, 'M', 'R'), 'Mozzarella': (600, 'M', 'F'), 'RoastBeef': (1500, 'M', 'V'),
    'Lettuce': (150, 'V', 'Q'), 'Tomato': (300, 'V', 'W'), 'Onion': (150, 'V', 'E'), 'Cucumber': (150, 'V', 'A'),
    'Pickle': (150, 'V', 'S'), 'Mayo': (150, 'V', 'D'), 'GreenPepper': (150, 'V', 'Z'), 'HoneyMustard': (150, 'V', 'X'),
    'SweetChilli': (150, 'V', 'C'), 'Olive': (150, 'V', 'R'), 'Jalapeno': (150, 'V', 'F'), 'Avocado': (600, 'V', 'V'),
}
# 메뉴: 재료와 지금 값(브론즈). 로스트비프는 지금 메뉴가 없어서 [제안]
MENU = {
    'Egg': (dict(EggMayo=3, American=1, Lettuce=2, Pickle=1, Tomato=2, Mayo=2), 50),
    'Ham': (dict(Ham=4, American=2, Cucumber=2, Lettuce=2, Pickle=3, Tomato=1, Onion=2, Mayo=1), 70),
    'Tuna': (dict(Tuna=2, American=2, Onion=2, Cucumber=3, Lettuce=1, Pickle=2, Mayo=2), 65),
    'Bacon': (dict(Bacon=4, Cheddar=2, Tomato=3, Lettuce=2, Pickle=1, Onion=2, HoneyMustard=1, Mayo=1), 85),
    'Turkey': (dict(Turkey=4, American=2, Avocado=2, Tomato=2, Cucumber=1, Lettuce=3, GreenPepper=2, SweetChilli=1), 85),
    'Chicken': (dict(Chicken=3, Mozzarella=2, Jalapeno=2, Lettuce=3, Onion=1, Tomato=2, HoneyMustard=1), 70),
    'Italian': (dict(Ham=2, Pepperoni=3, Salami=3, American=2, GreenPepper=2, Pickle=3, Tomato=2, Onion=1, Lettuce=1, SweetChilli=2), 85),
    'Veggie': (dict(Mozzarella=2, Cucumber=2, GreenPepper=3, Olive=2, Avocado=1, Tomato=3, Lettuce=2, Onion=2, HoneyMustard=1), 55),
    'RoastBeef': (dict(RoastBeef=3, Cheddar=2, Lettuce=2, Onion=2, Tomato=1, Pickle=2, HoneyMustard=2), None),
    'Spicy': (dict(Pepperoni=4, Salami=4, Mozzarella=2, Olive=2, Jalapeno=3, Onion=2, Tomato=1, GreenPepper=2, SweetChilli=2), 85),
}
KO = dict(Egg='에그마요', Ham='햄', Tuna='참치', Bacon='베이컨', Turkey='터키', Chicken='치킨', Italian='이탈리안',
          Veggie='야채', RoastBeef='로스트비프', Spicy='매운 이탈리안')
PICTURES = dict(액자='QWERFVCXZAQ', 뱀='QWERFDSAZXCV', 문='ZAQWERFV', 컵='QAZXCVFR', 계단1='ZXSDER', 계단2='QWSDCV',
                달팽이='SDEWQAZXCVFR', 지그재그='QAZXSWEDCVFR', 깃발='ZAQWERFDS', 집='ZAWEFVCXZ')

# ---- 제안 ----------------------------------------------------------------
NEW_PRICE = dict(Egg=50, Ham=70, Tuna=75, Bacon=95, Turkey=105, Chicken=100, Italian=130, Veggie=120, RoastBeef=135, Spicy=145)
START = ['Ham', 'Egg']
UNLOCK = dict(Tuna=1000, Bacon=2000, Turkey=3000, Chicken=4000, Italian=5500, Veggie=7000, RoastBeef=9000)   # 해금값(브론즈)
# 가게 단계(사용자가 정함: 메뉴와 주문이 단계에 따라 차례로 열린다). (모인 경험치, 열리는 메뉴 또는 새 주문)
STAGES = [(200, 'Tuna'), (450, '섞인 순서'), (750, 'Bacon'), (1100, '추가 재료'), (1500, 'Turkey'), (1950, '그림'), (2400, 'Chicken'), (2850, '연타'),
          (3350, 'Italian'), (3850, 'Shift'), (4350, 'Veggie'), (4850, '스페셜'), (5400, 'RoastBeef')]
EXP = 10                           # 샌드위치 하나. 틀린 만큼 덜 받는다. 물과 빵은 0
FIRST = 120                        # 첫날 재료마다 가진 장 수 (썬 것 60 + 덩어리 하나. 지금은 30 + 30)
RUNS = 24                          # 무작위라서 여러 번 살아 보고 평균을 낸다
NEW_YIELD = 60                     # 덩어리 하나에서 나오는 장 수 (지금은 30)
MIX = {'EggMayo': 'Mayo', 'Tuna': 'Mayo', 'HoneyMustard': 'Mayo'}
MIX_USE = 10                       # 60장을 섞는 데 드는 마요네즈 (게임데이터 2.9의 30장에 5회와 같은 비율)
MIX_SEC = {'느린 손': 6.0, '보통 손': 4.0, '빠른 손': 2.5}

HANDS = {'느린 손': 9.0, '보통 손': 6.0, '빠른 손': 3.0}   # 16키짜리 샌드위치 하나에 드는 시간(초)
READ = 1.2                         # 주문을 읽고 뒤집고 확정하는 시간
RIGHT = 0.97                       # 맞게 만든 비율


def keys_of(menu):
    return sum(MENU[menu][0].values())


def make_seconds(menu, hand, flat=False):
    return HANDS[hand] if flat else READ + keys_of(menu) * (HANDS[hand] - READ) / 16


def cost_of(menu):
    return sum(ITEMS[i][0] * n for i, n in MENU[menu][0].items()) / 3 / 100


def trade(seconds, menus, prices, hand, stock, rng, flat=False):
    """문을 seconds초 연다. stock(재료별 장 수)은 줄어든다. 받은 사람 수, 놓친 수, 물과 빵 수, 번 돈을 돌려준다."""
    t, next_at = 0.0, 0.0
    waiting, ready, eating = [], [], []
    served = lost = bread = money = came = 0
    work = None                    # (끝나는 때, 손님)
    serve_until = None
    batch = []
    while True:
        eating = [e for e in eating if e > t]
        # 손님이 온다
        if t < seconds and t >= next_at and len(waiting) + len(ready) + len(batch) + len(eating) + (1 if work else 0) < SEATS:
            can = [m for m in menus if all(stock[i] >= n for i, n in MENU[m][0].items())]
            came += 1
            if can:
                m = rng.choice(can)
                for i, n in MENU[m][0].items():
                    stock[i] -= n
                waiting.append([t, m])
            else:
                ready.append([t, None])
            next_at = t + ARRIVE
        # 지친 손님
        for g in [g for g in waiting if t - g[0] >= PATIENCE]:
            waiting.remove(g)
            lost += 1
            for i, n in MENU[g[1]][0].items():
                stock[i] += n
        if work and t - work[1][0] >= PATIENCE:
            for i, n in MENU[work[1][1]][0].items():
                stock[i] += n
            work, lost = None, lost + 1
        # 하던 일이 끝났다
        if work and t >= work[0]:
            ready.append(work[1])
            work = None
        if serve_until is not None and t >= serve_until:
            for came_at, m in batch:
                if m is None:
                    money += BREAD
                    bread += 1
                else:
                    pay = prices[m] * RIGHT
                    left = max(0.0, 1 - (t - came_at) / PATIENCE)
                    money += round(pay) + round(pay * MAX_TIP * left)
                    served += 1
                eating.append(t + EAT)
            batch, serve_until = [], None
        # 다음 일
        if work is None and serve_until is None:
            if len(ready) >= CARRY or (ready and not waiting):
                batch, ready = ready[:CARRY], ready[CARRY:]
                serve_until = t + 2.5 + len(batch) * 1.0
            elif waiting:
                g = waiting.pop(0)
                work = (t + make_seconds(g[1], hand, flat), g)
        if t >= seconds and not (waiting or ready or batch or work or eating):
            return dict(served=served, lost=lost, bread=bread, money=money, came=came, seconds=t)
        t = round(t + 0.1, 1)


def average(runs, key):
    return sum(r[key] for r in runs) / len(runs)


def items_of(menus):
    return sorted({i for m in menus for i in MENU[m][0]})


def bonus(menus):
    """재료가 다 열려 저절로 만들 수 있게 된 메뉴까지"""
    have = set(items_of(menus))
    return [m for m in MENU if m in menus or (m == 'Spicy' and set(MENU[m][0]) <= have)]


def chunk_price(item, size):
    return round(ITEMS[item][0] * size / 3 / 100)


def plan(menus, guests, stock, size):
    """내일 쓸 만큼 덩어리를 산다: 메뉴가 고르게 나온다고 보고 1.25배"""
    need = dict.fromkeys(ITEMS, 0.0)
    for m in menus:
        for i, n in MENU[m][0].items():
            need[i] += n * guests / len(menus)
    buy = {i: max(0, math.ceil((need[i] * 1.25 - stock[i]) / size)) for i in items_of(menus)}
    mayo = sum(MIX_USE * size / 60 * buy.get(i, 0) for i in MIX)
    if stock['Mayo'] + buy['Mayo'] * size < need['Mayo'] * 1.25 + mayo:
        buy['Mayo'] += 1
    return buy


def career(hand, share, days, seed, size=NEW_YIELD, prices=NEW_PRICE, start=START, unlock=UNLOCK, first=FIRST, stages=None, by='exp'):
    """며칠을 산다. share: 재료값을 빼고 남은 돈 가운데 해금에 쓰는 몫 (나머지는 가게 확장, 가구, 항아리)"""
    rng = random.Random(seed)
    menus = list(start)
    stock = dict.fromkeys(ITEMS, 0)
    for i in items_of(menus):
        stock[i] = first
    purse, saved, total, exp, step, log = 0.0, 0.0, 0, 0.0, 0, []
    guests, ordered = 40, sorted(unlock, key=unlock.get)
    for day in range(1, days + 1):
        opened = []
        # 아침: 모아 둔 돈으로 해금하고, 재료를 사고, 썬다
        while ordered and saved >= unlock[ordered[0]]:
            m = ordered.pop(0)
            saved -= unlock[m]
            menus.append(m)
            opened.append(m)
        while stages and step < len(stages) and (exp if by == 'exp' else total) >= stages[step][0]:
            if stages[step][1] in MENU:
                menus.append(stages[step][1])
            step += 1
        active = bonus(menus)
        buy = plan(active, guests, stock, size) if day > 1 else dict.fromkeys(items_of(active), 0)
        spend = 0
        for i in sorted(buy, key=lambda i: stock[i]):
            for _ in range(buy[i]):
                price = chunk_price(i, size)
                if purse + saved < spend + price:
                    continue
                spend += price
                stock[i] += size
                if i in MIX:
                    stock['Mayo'] = max(0, stock['Mayo'] - MIX_USE * size // 60)
        paid = min(purse, spend)
        purse -= paid
        saved -= spend - paid
        chunks = sum(buy.values())
        prep = 15 + (45 + chunks * 0.4 if chunks else 0) + chunks * SLICE + sum(buy.get(i, 0) for i in MIX) * MIX_SEC[hand]
        seconds = max(60.0, DAY - prep - 75)     # 75초: 마지막 손님이 먹고 나가는 시간, 정산 뒤 잠자리까지
        r = trade(seconds, active, prices, hand, stock, rng)
        guests = max(12, r['served'] + r['bread'])   # 물과 빵을 먹은 손님 것까지 내일은 준비한다
        total += r['money']
        before, exp = exp, exp + r['served'] * EXP * RIGHT
        # 내일 재료값을 먼저 떼고 남은 것을 나눈다
        reserve = guests * sum(cost_of(m) for m in active) / len(active)
        extra = max(0.0, purse + r['money'] - reserve)
        purse = min(purse + r['money'], reserve)
        saved += extra * share
        log.append(dict(day=day, opened=opened, menus=len(active), items=len(items_of(menus)), money=r['money'], spend=spend, served=r['served'],
                        lost=r['lost'], bread=r['bread'], prep=prep, chunks=chunks, total=total, opened_total=len(menus), exp=exp, exp_today=exp - before))
    return log


def careers(args):
    return career(*args)


def order_day(run, earned, menus=0):
    """번 돈의 합이 earned를 넘고 메뉴를 menus개 연 다음 날"""
    return next((d['day'] + 1 for d in run if d['total'] >= earned and d['opened_total'] >= menus), 99)


def silver(b):
    return f'{b / 100:.0f}실버'


def main():
    print('## 1. 맞춰 보기: 문을 3분 열 때 (가게_초안 8장의 모의 계산: 26명 28실버 / 20명 19실버 / 18명 15실버)')
    nine = [m for m in MENU if m != 'RoastBeef']
    now = {m: MENU[m][1] for m in nine}
    for hand in reversed(HANDS):
        runs = [trade(180, nine, now, hand, dict.fromkeys(ITEMS, 9999), random.Random(s), True) for s in range(60)]
        print(f"  {hand}: 온 손님 {average(runs, 'came'):.0f}, 받음 {average(runs, 'served'):.0f}, {silver(average(runs, 'money'))}")

    print('\n## 2. 메뉴마다: 키 수, 재료값, 지금 값과 제안하는 값, 보통 손이 1분에 남기는 돈(팁 빼고, 만드는 시간만)')
    for m in MENU:
        old, new, sec = MENU[m][1], NEW_PRICE[m], make_seconds(m, '보통 손')
        rate = lambda p: f'{(p - cost_of(m)) / sec * 60:.0f}' if p else '-'
        print(f'  {KO[m]:8} {keys_of(m):3}키 재료값 {cost_of(m):4.0f}  지금 {old or "-":>3} ({cost_of(m) / old * 100 if old else 0:3.0f}%) → 제안 {new:3} ({cost_of(m) / new * 100:3.0f}%)  1분에 {rate(old):>4} → {rate(new):>4}')

    print('\n## 3. 해금할 때마다 열리는 재료 수와, 그릴 수 있는 그림')
    menus = list(START)
    for m in [None] + sorted(UNLOCK, key=UNLOCK.get):
        before = set(items_of(menus))
        if m:
            menus.append(m)
        items = items_of(menus)
        keys = {z: {ITEMS[i][2] for i in items if ITEMS[i][1] == z} for z in 'MV'}
        drawn = {z: [p for p, path in PICTURES.items() if set(path) <= keys[z]] for z in 'MV'}
        small = all(set('QWEDSA') <= keys[z] for z in 'MV')
        print(f"  {KO[m] if m else '처음':8} 새로 {', '.join(sorted(set(items) - before)) if m else '-'}")
        print(f"           재료 {len(items)} (고기 {len(keys['M'])}, 야채 {len(keys['V'])}), 메뉴 {len(bonus(menus))}, 고기 그림 {drawn['M']}, 야채 그림 {drawn['V']}, 새 그림 QWEDSA {small}")

    print('\n## 4. 써는 시간: 보통 손이 메뉴 여섯 개로 하루를 할 때')
    six = ['Ham', 'Egg', 'Tuna', 'Bacon', 'Turkey', 'Chicken']
    for size in (30, 60):
        buy = plan(six, 55, dict.fromkeys(ITEMS, 0), size)
        print(f"  덩어리 하나에 {size}장: 손님 55명이면 {sum(buy.values())}덩어리, 써는 데 {sum(buy.values()) * SLICE:.0f}초 (하루 {DAY:.0f}초의 {sum(buy.values()) * SLICE / DAY * 100:.0f}%)")

    now['RoastBeef'] = 0
    jobs = {(share, hand): [(hand, share, 16, s) for s in range(RUNS)] for share in (1.0, 0.5) for hand in HANDS}
    jobs.update({('지금', hand): [(hand, 1.0, 12, s, 30, now, nine, {}, 60) for s in range(RUNS)] for hand in HANDS})
    with ProcessPoolExecutor(6) as pool:   # 서로 상관없는 계산이라 나눠서 한꺼번에 한다
        lives = {key: pool.map(careers, args, chunksize=4) for key, args in jobs.items()}
        lives = {key: list(runs) for key, runs in lives.items()}
    middle = lambda values: (lambda v: '16일 넘게' if v >= 17 else f'{v}일')(sorted(values)[len(values) // 2])

    print(f'\n## 5. 하루에 버는 돈과 며칠째에 무엇이 열리는가 ({RUNS}번 평균)')
    for (share, hand), runs in lives.items():
        if share == '지금':
            continue
        print(f"  [{hand}] 남는 돈의 {share:.0%}를 해금에: "
              + ', '.join(f"{KO[m]} {middle([next((d['day'] for d in run if m in d['opened']), 99) for run in runs])}" for m in UNLOCK))
        print('     새 주문, 지금 금액(1골드 20실버마다): ' + ', '.join(middle([order_day(run, 12000 * n) for run in runs]) for n in range(1, 7)))
        print('     새 주문, 제안(60실버마다 + 메뉴 수 2,3,5,3,4,6): ' + ', '.join(middle([order_day(run, 6000 * n, k) for run in runs]) for n, k in enumerate((2, 3, 5, 3, 4, 6), 1)))
        for n in (1, 2, 3, 5, 8, 12):
            day = [run[n - 1] for run in runs]
            print(f"     {n:2}일째: 받음 {average(day, 'served'):3.0f} 놓침 {average(day, 'lost'):2.0f} 빵 {average(day, 'bread'):2.0f}, 번 돈 {silver(average(day, 'money')):>7}, 재료값 {silver(average(day, 'spend')):>6}, "
                  f"메뉴 {average(day, 'menus'):.1f}, 재료 {average(day, 'items'):.0f}, 준비 {average(day, 'prep'):3.0f}초({average(day, 'chunks'):.0f}덩어리), 번 돈의 합 {average(day, 'total') / 10000:.2f}골드")

    print('\n## 6. 견주기: 재료가 처음부터 다 있는 지금 방식 (지금 값, 덩어리 30장)')
    for (kind, hand), runs in lives.items():
        if kind == '지금':
            print(f"  [{hand}] " + ', '.join(f"{n}일 {silver(average([r[n - 1] for r in runs], 'money'))}(합 {average([r[n - 1] for r in runs], 'total') / 10000:.1f}골드, 준비 {average([r[n - 1] for r in runs], 'prep'):.0f}초)" for n in (1, 2, 3, 5, 8, 12)))

    print('\n## 7. 가게 단계: 메뉴는 사지 않고 단계가 연다. 번 돈은 재료값을 빼고 모두 남는다')
    days = 24
    money = {}
    with ProcessPoolExecutor(6) as pool:
        def live(by, stages):
            return {h: list(pool.map(careers, [(h, 1.0, days, s, NEW_YIELD, NEW_PRICE, START, {}, FIRST, stages, by) for s in range(RUNS)], chunksize=4)) for h in HANDS}
        lives = live('exp', STAGES)
        # 견주기: 같은 단계를 번 돈의 합으로 열면. 보통 손의 날짜가 같도록 금액을 맞춘다
        normal = lives['보통 손']
        rate = [average([run[min(days, d) - 1] for run in normal], 'total') for d in range(1, days + 1)]
        points = [average([run[min(days, d) - 1] for run in normal], 'exp') for d in range(1, days + 1)]
        def to_money(e):
            xs, ys = [0] + points, [0] + rate
            k = next(k for k in range(1, len(xs)) if xs[k] >= e)
            return ys[k - 1] + (ys[k] - ys[k - 1]) * (e - xs[k - 1]) / (xs[k] - xs[k - 1])
        lives2 = live('money', [(to_money(e), what) for e, what in STAGES])
    mid = lambda v: sorted(v)[len(v) // 2]
    for name, group, key, marks in (('경험치', lives, 'exp', [e for e, _ in STAGES]), ('번 돈의 합', lives2, 'total', [to_money(e) for e, _ in STAGES])):
        for h, runs in group.items():
            print(f'  [{name}] {h}: ' + ', '.join(f"{KO.get(w, w)} {mid([next((d['day'] for d in run if d[key] >= mark), 99) for run in runs])}" for (_, w), mark in zip(STAGES, marks)))
    for h, runs in lives.items():
        for n in (1, 2, 3, 5, 8, 12):
            day = [run[n - 1] for run in runs]
            print(f"  {h} {n:2}일째: 받음 {average(day, 'served'):.0f}, 빵 {average(day, 'bread'):.0f}, 경험치 {average(day, 'exp_today'):.0f}, 번 돈 {silver(average(day, 'money'))}, 재료값 {silver(average(day, 'spend'))}")
        print(f"  {h}: 재료값을 빼고 모인 돈 " + ', '.join(f"{n}일 {silver(average([dict(v=sum(d['money'] - d['spend'] for d in run[:n])) for run in runs], 'v'))}" for n in (3, 5, 8, 10, 12)))


if __name__ == '__main__':
    main()
