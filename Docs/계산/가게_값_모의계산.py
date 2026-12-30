# 가게의 돈과 경험치를 한 번에 보는 모의 계산. 실제 플레이가 아니다. (Docs/가게_값_제안.md)
# 실행: & "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" -I -X utf8 Docs/계산/가게_값_모의계산.py
#
# 탁자 2개로 시작해 6개까지 늘리고, 메뉴와 새 주문은 경험치로 열고, 남는 돈은 모두 가게에 쓰는 며칠을 여러 번 살아 본다.
# 값은 모두 브론즈(100브론즈 = 1실버, 100실버 = 1골드). 바꿔 볼 값은 1번에 모여 있다.
import math
import random
from itertools import groupby
from concurrent.futures import ProcessPoolExecutor
from functools import partial

# ==== 1. 추천 값 (여기를 바꾸고 다시 돌린다) ================================
VALUE = dict(
    # 메뉴의 값
    price=dict(Egg=50, Ham=70, Tuna=75, Bacon=95, Turkey=105, Chicken=100, Italian=130, Veggie=120, RoastBeef=135, Spicy=145),
    size=60,                       # 덩어리 하나의 장 수. 덩어리 값은 장 수를 따라간다 (한 장의 값은 그대로)
    first=(30, 1),                 # 첫날 재료마다 가진 (썬 것, 덩어리)
    exp=10,                        # 샌드위치 하나의 경험치. 틀린 만큼 덜 받고, 물과 빵은 0
    # 단계: (모인 경험치, 열리는 메뉴 또는 새 주문)
    stages=[(100, 'Tuna'), (250, '섞인 순서'), (500, 'Bacon'), (800, '추가 재료'), (1150, 'Turkey'), (1550, '그림'), (1950, 'Chicken'),
            (2400, '연타'), (2850, 'Italian'), (3300, 'Shift'), (3800, 'Veggie'), (4300, '스페셜'), (4800, 'RoastBeef')],
    # 목수와 마르타가 파는 것
    goods=dict(table3=600, table4=1000, table5=1200, table6=2000, repair=800, wide1=2500, wide2=6000,
               cloth1=3000, cloth2=6000, stove1=3000, stove2=4500, knife=2000, picture=500, clock=1000, jar=5000),
    wage=100,                      # 직원의 일당: 두 능력의 평균 점수 하나에
    deposit=4,                     # 계약금: 일당의 몇 배
    # 어떤 차례로 사는가 (어림. 사람마다 다르다)
    order=['table3', 'repair', 'wide1', 'table4', 'table5', 'waiter1', 'picture', 'jar', 'wide2', 'table6', 'cook1', 'clock',
           'cloth1', 'knife', 'stove1', 'cloth2', 'stove2', 'waiter2', 'cook2'],
    late_shop=True,                # 목수가 밤에도 판다. False면 21시에 닫아서 다음 날 아침에 산다
)

# ==== 2. 지금 게임의 값 (LunchRules.asset, 재료와 메뉴 에셋, 2026-12-30에 읽음) ====
DAY = (27 - 6) * 60 / 2.0          # 06:00~27:00, 1초에 게임 속 2분 = 630초
ARRIVE, PATIENCE, EAT, MAX_TIP = 5.0, 40.0, 30.0, 0.5
SLICE, CARRY, BREAD = 4.0, 3, 10
JAR_TIP = 0.5
KIND_WEIGHT = {'기본': 2, '섞인 순서': 2, '추가 재료': 1, '스페셜': 1, '그림': 3, '연타': 2, 'Shift': 2}   # ordersByStage
OLD_PRICE = dict(Egg=50, Ham=70, Tuna=65, Bacon=85, Turkey=85, Chicken=70, Italian=85, Veggie=55, Spicy=85)

# 재료: (한 장의 값(브론즈), 구역, 키)
ITEMS = {
    'Ham': (6, 'M', 'Q'), 'Turkey': (9, 'M', 'W'), 'Tuna': (9, 'M', 'E'), 'American': (4.5, 'M', 'A'),
    'Cheddar': (7.5, 'M', 'S'), 'EggMayo': (6, 'M', 'D'), 'Bacon': (9, 'M', 'Z'), 'Pepperoni': (4.5, 'M', 'X'),
    'Salami': (4.5, 'M', 'C'), 'Chicken': (9, 'M', 'R'), 'Mozzarella': (6, 'M', 'F'), 'RoastBeef': (15, 'M', 'V'),
    'Lettuce': (1.5, 'V', 'Q'), 'Tomato': (3, 'V', 'W'), 'Onion': (1.5, 'V', 'E'), 'Cucumber': (1.5, 'V', 'A'),
    'Pickle': (1.5, 'V', 'S'), 'Mayo': (1.5, 'V', 'D'), 'GreenPepper': (1.5, 'V', 'Z'), 'HoneyMustard': (1.5, 'V', 'X'),
    'SweetChilli': (1.5, 'V', 'C'), 'Olive': (1.5, 'V', 'R'), 'Jalapeno': (1.5, 'V', 'F'), 'Avocado': (6, 'V', 'V'),
}
# 로스트비프는 가게에 아직 없는 메뉴라 레시피 제안서의 초안을 쓴다
MENU = {
    'Egg': dict(EggMayo=3, American=1, Lettuce=2, Pickle=1, Tomato=2, Mayo=2),
    'Ham': dict(Ham=4, American=2, Cucumber=2, Lettuce=2, Pickle=3, Tomato=1, Onion=2, Mayo=1),
    'Tuna': dict(Tuna=2, American=2, Onion=2, Cucumber=3, Lettuce=1, Pickle=2, Mayo=2),
    'Bacon': dict(Bacon=4, Cheddar=2, Tomato=3, Lettuce=2, Pickle=1, Onion=2, HoneyMustard=1, Mayo=1),
    'Turkey': dict(Turkey=4, American=2, Avocado=2, Tomato=2, Cucumber=1, Lettuce=3, GreenPepper=2, SweetChilli=1),
    'Chicken': dict(Chicken=3, Mozzarella=2, Jalapeno=2, Lettuce=3, Onion=1, Tomato=2, HoneyMustard=1),
    'Italian': dict(Ham=2, Pepperoni=3, Salami=3, American=2, GreenPepper=2, Pickle=3, Tomato=2, Onion=1, Lettuce=1, SweetChilli=2),
    'Veggie': dict(Mozzarella=2, Cucumber=2, GreenPepper=3, Olive=2, Avocado=1, Tomato=3, Lettuce=2, Onion=2, HoneyMustard=1),
    'RoastBeef': dict(RoastBeef=3, Cheddar=2, Lettuce=2, Onion=2, Tomato=1, Pickle=2, HoneyMustard=2),
    'Spicy': dict(Pepperoni=4, Salami=4, Mozzarella=2, Olive=2, Jalapeno=3, Onion=2, Tomato=1, GreenPepper=2, SweetChilli=2),
}
START = ['Ham', 'Egg']
PICTURES = ['QWERFVCXZAQ', 'QWERFDSAZXCV', 'ZAQWERFV', 'QAZXCVFR', 'ZXSDER', 'QWSDCV', 'SDEWQAZXCVFR', 'QAZXSWEDCVFR', 'ZAQWERFDS', 'ZAWEFVCXZ',
            'QWEDSAQ']   # 마지막은 레시피 제안서의 작은 그림

# ==== 3. 어림한 것 (재어 본 값이 아니다) ====================================
HANDS = {'느린 손': 9.0, '보통 손': 6.0, '빠른 손': 3.0}   # 16키짜리 샌드위치 하나의 초
READ, RIGHT = 1.2, 0.97            # 주문을 읽고 확정하는 초, 맞게 만든 비율
# 주문마다 키 하나에 드는 시간의 배수. 사용자 한 판의 기록(플레이테스트 2026-12-29_1: 초당 3.21, 2.91, 3.21, 3.28, 2.14키). 추가 재료와 스페셜은 2026-12-23_1
KIND_SLOW = {'기본': 1.0, '섞인 순서': 1.1, '추가 재료': 1.03, '스페셜': 1.07, '그림': 1.0, '연타': 0.98, 'Shift': 1.5}
SERVE = (2.5, 1.0)                 # 내가 한 번 나르는 초: 기본 + 하나마다
TRIP, BUY = 45.0, 0.4              # 마을에 다녀오는 초, 하나 사는 초
MARTHA = 30.0                      # 문을 열기 전에 마르타를 만나러 가는 초
WAKE, NIGHT, FIRST_DAY = 15.0, 75.0, 60.0   # 일어나 움직이는 초, 문을 닫고 마지막 손님이 나갈 때까지, 첫날 헤매는 초
MIX = {'EggMayo', 'Tuna', 'HoneyMustard'}   # 60장에 마요네즈 10과 섞는 것
MIX_SEC = {'느린 손': 6.0, '보통 손': 4.0, '빠른 손': 2.5}
# 직원의 점수(1~5)마다 (가게확장과_직원_제안 0장)
WAITER_SEC, WAITER_TIP = [8, 6.5, 5.5, 4.5, 3.5], [0, .05, .10, .15, .20]
COOK_SEC, COOK_RIGHT = [24, 21, 18, 16, 14], [.80, .85, .90, .94, .98]
STAFF_POINT = {1: 2, 2: 4}         # 한 번 넓힌 가게와 두 번 넓힌 가게에서 뽑는 직원의 점수
SEAT_LIMIT = [3, 5, 6]             # 넓힌 횟수마다 놓을 수 있는 탁자

RUNS, DAYS = 24, 30
KO = dict(Egg='에그마요', Ham='햄', Tuna='참치', Bacon='베이컨', Turkey='터키', Chicken='치킨', Italian='이탈리안', Veggie='야채', RoastBeef='로스트비프',
          Spicy='매운 이탈리안', table3='탁자 3', table4='탁자 4', table5='탁자 5', table6='탁자 6', repair='고치기', wide1='넓히기 1', wide2='넓히기 2',
          waiter1='서빙 직원', waiter2='서빙 직원 둘째', cook1='조리 직원', cook2='조리 직원 둘째', picture='벽 그림', clock='벽 시계', jar='팁 항아리',
          cloth1='천', cloth2='꽃무늬 천', stove1='난로', stove2='큰 난로', knife='좋은 칼')


# ==== 4. 주문 ================================================================
def menus_of(menus):
    """야채의 재료까지 열리면 매운 이탈리안도 만들 수 있다"""
    have = {i for m in menus for i in MENU[m]}
    return list(menus) + (['Spicy'] if 'Spicy' not in menus and set(MENU['Spicy']) <= have else [])


def make_order(kind, menus, items, price, rng):
    """주문 하나: (재료마다 장 수, 값). LunchOrders.cs, OrderShape.cs, RoundOrders.cs를 따랐다. 키를 고르게 하는 KeyPlan은 뺐다."""
    menu = rng.choice(menus)
    if kind in ('기본', '섞인 순서'):
        return dict(MENU[menu]), price[menu]
    zones = [[i for i in items if ITEMS[i][1] == z] for z in 'MV']
    amounts, pay = {}, price[menu]   # 그림, 연타, Shift는 아무 메뉴의 값을 받는다
    if kind == '추가 재료':
        amounts = dict(MENU[menu])
        for zone in zones:
            free = [i for i in zone if i not in amounts]
            for i in rng.sample(free, min(len(free), rng.randint(1, 2))):
                amounts[i] = rng.randint(1, 3)
                pay += ITEMS[i][0] * amounts[i]
        return amounts, round(pay)
    if min(map(len, zones)) < 4:
        return None
    for zone in zones:
        if kind == '그림':
            by_key = {ITEMS[i][2]: i for i in zone}
            can = [p for p in PICTURES if set(p) <= set(by_key)]
            if not can:
                return None
            for k in rng.choice(can):
                amounts[by_key[k]] = amounts.get(by_key[k], 0) + 1
        elif kind == '연타':
            for n, i in enumerate(rng.sample(zone, 3)):
                amounts[i] = rng.randint(1, 2) if n else rng.randint(6, 9)
        elif kind == 'Shift':
            for i in rng.sample(zone, 4):
                amounts[i] = rng.randint(1, 2)
        else:   # 스페셜
            kinds = rng.sample(zone, min(len(zone), rng.randint(4, 7)))
            for i in kinds:
                amounts[i] = 1
            for _ in range(max(0, rng.randint(6, 12) - len(kinds))):
                amounts[rng.choice(kinds)] += 1
    return amounts, round(sum(ITEMS[i][0] * n for i, n in amounts.items())) if kind == '스페셜' else pay


def seconds_of(kind, amounts, hand):
    return READ + sum(amounts.values()) * (HANDS[hand] - READ) / 16 * KIND_SLOW[kind]


def cost_of(amounts):
    return sum(ITEMS[i][0] * n for i, n in amounts.items()) / 3


# ==== 5. 하루의 영업 =========================================================
class Guest:
    __slots__ = 'came kind amounts pay right seconds'.split()

    def __init__(self, came, kind, amounts, pay, seconds):
        self.came, self.kind, self.amounts, self.pay, self.right, self.seconds = came, kind, amounts, pay, RIGHT, seconds


def trade(seconds, seats, menus, kinds, stock, price, hand, rng, tip=MAX_TIP, patience=PATIENCE, waiters=(), cooks=(), play=True, eat=EAT, cook_from=1):
    """문을 seconds초 연다. waiters, cooks: 직원의 점수들. play=False면 나는 아무것도 하지 않는다.
    cook_from: 기다리는 주문이 이만큼 있을 때만 조리 직원이 맡는다."""
    items = sorted({i for m in menus for i in MENU[m]})
    t = next_at = 0.0
    waiting, ready, eating, bag = [], [], [], []
    me, busy = None, 0.0                          # 내가 하는 일 (끝나는 때, 무엇, 손님들)
    staff = [[None, 'waiter', p] for p in waiters] + [[None, 'cook', p] for p in cooks]
    out = dict(served=0, lost=0, bread=0, money=0, exp=0.0, tips=0)

    def pay_for(guest, extra=0.0):
        eating.append(t + eat)
        if guest.kind is None:
            out['bread'] += 1
            out['money'] += BREAD
            return
        paid = round(guest.pay * guest.right)
        got = round(paid * (tip + extra) * max(0.0, 1 - (t - guest.came) / patience))
        out['served'] += 1
        out['money'] += paid + got
        out['tips'] += got
        out['exp'] += guest.right

    def leave(guest):
        out['lost'] += 1
        for i, n in guest.amounts.items():
            stock[i] += n

    while True:
        eating = [e for e in eating if e > t]
        inside = len(waiting) + len(ready) + len(eating) + (len(me[2]) if me else 0) + sum(1 for s in staff if s[0])
        if t < seconds and t >= next_at and inside < seats:   # 손님이 온다
            if not bag:
                bag = [k for k in kinds for _ in range(KIND_WEIGHT[k])]
                rng.shuffle(bag)
            first, guest = bag.pop(), None
            can = [m for m in menus if all(stock[i] >= n for i, n in MENU[m].items())]
            for kind in [first] + rng.sample([k for k in kinds if k != first], len(kinds) - 1):
                for _ in range(12):
                    pool = menus if kind in ('그림', '연타', 'Shift', '스페셜') else can
                    order = make_order(kind, pool, [i for i in items if stock[i] > 0], price, rng) if pool else None
                    if order is None:
                        break
                    if all(stock[i] >= n for i, n in order[0].items()):
                        guest = Guest(t, kind, *order, seconds_of(kind, order[0], hand))
                        break
                if guest:
                    break
            if guest:
                for i, n in guest.amounts.items():
                    stock[i] -= n
                waiting.append(guest)
            else:
                ready.append(Guest(t, None, None, BREAD, 0.0))
            next_at = t + ARRIVE
        for g in [g for g in waiting if t - g.came >= patience]:
            waiting.remove(g)
            leave(g)
        if me and me[1] == 'make' and t - me[2][0].came >= patience:
            leave(me[2][0])
            me = None
        if me and t >= me[0]:                      # 내가 하던 일이 끝났다
            if me[1] == 'make':
                ready.append(me[2][0])
            else:
                for g in me[2]:
                    pay_for(g)
            me = None
        for s in staff:                            # 직원이 하던 일이 끝났다
            if s[0] and t >= s[0][0]:
                if s[1] == 'cook':
                    ready.append(s[0][1])
                else:
                    pay_for(s[0][1], WAITER_TIP[s[2] - 1])
                s[0] = None
        if me is None and play:
            if ready and (not waiting or (len(ready) >= CARRY and not waiters)):
                me, ready = (t + SERVE[0] + SERVE[1] * len(ready[:CARRY]), 'serve', ready[:CARRY]), ready[CARRY:]
            elif waiting:
                g = waiting.pop(0)
                me = (t + g.seconds, 'make', [g])
        for s in staff:
            if s[0]:
                continue
            if s[1] == 'waiter' and ready:
                s[0] = (t + WAITER_SEC[s[2] - 1], ready.pop(0))
            elif s[1] == 'cook' and len(waiting) >= cook_from:
                g = waiting.pop(0)
                wrong = sum(rng.random() > COOK_RIGHT[s[2] - 1] for _ in g.amounts)   # 종류마다 틀리면 재료 하나가 다르다
                g.right = max(0.0, 1 - wrong / sum(g.amounts.values()))
                s[0] = (t + COOK_SEC[s[2] - 1], g)
        if t >= seconds and not (waiting or ready or me or eating or any(s[0] for s in staff)):
            return dict(out, busy=busy / seconds)
        # 다음 일이 생기는 때로 건너뛴다 (0.1초 단위)
        ends = eating + [g.came + patience for g in waiting] + [s[0][0] for s in staff if s[0]] + [seconds]
        ends += [me[0]] + ([me[2][0].came + patience] if me[1] == 'make' else []) if me else []
        ends += [next_at] if t < seconds else []
        then = min((e for e in ends if e > t), default=t + 0.1)
        then = max(round(t + 0.1, 1), math.ceil(round(then * 10, 6)) / 10)
        busy += max(0.0, min(then, seconds) - t) if me else 0
        t = then


# ==== 6. 며칠을 산다 =========================================================
def chunk_price(item, size):
    return round(ITEMS[item][0] * size / 3)


def need_per_guest(menus, kinds, price, rng):
    """손님 하나가 평균 몇 장씩 쓰는가"""
    items, need, n = sorted({i for m in menus for i in MENU[m]}), {}, 0
    for kind in kinds:
        for _ in range(40):
            order = make_order(kind, menus, items, price, rng)
            if order:
                n += KIND_WEIGHT[kind]
                for i, k in order[0].items():
                    need[i] = need.get(i, 0) + k * KIND_WEIGHT[kind]
    return {i: k / n for i, k in need.items()}


def career(seed, hand, days=DAYS, value=VALUE, seats=2, clumsy=1.0):
    """clumsy: 번 돈에 곱한다. 계산보다 덜 벌 때를 보려는 것"""
    v, rng = value, random.Random(seed)
    price, size, goods = v['price'], v['size'], v['goods']
    menus, kinds, step, exp = list(START), ['기본'], 0, 0.0
    stock, raw = dict.fromkeys(ITEMS, 0), dict.fromkeys(ITEMS, 0)   # 썬 것, 덩어리
    for m in menus:
        for i in MENU[m]:
            stock[i], raw[i] = v['first']
    have, todo, purse, guests, log = set(), list(v['order']), 0, 20, []

    def price_of(what):
        return goods[what] if what in goods else v['wage'] * STAFF_POINT[1 if what.endswith('1') else 2] * v['deposit']

    def shop(day):
        """차례대로 산다. 항아리는 마르타가 오는 날 아침에만 사므로 그 돈은 남겨 두고 다음 것을 본다."""
        nonlocal purse
        bought, keep = [], 0
        for what in list(todo):
            if what == 'jar':
                keep = goods['jar']
                continue
            if purse - keep < price_of(what):
                break
            purse -= price_of(what)
            todo.remove(what)
            bought.append(what)
        return bought

    for day in range(1, days + 1):
        got, extra_time = [], 0.0
        if not v['late_shop'] and day > 1:         # 어젯밤에 못 산 것을 아침에 산다. 오늘은 아직 없다
            got = shop(day)
        if todo and todo[0] == 'jar' and (day - 1) % 7 in (0, 3) and purse >= goods['jar']:   # 월요일과 목요일
            purse -= goods['jar']
            todo.remove('jar')
            got.append('jar')
            extra_time = MARTHA
        # 어제까지 산 것을 쓴다
        wide = ('wide1' in have) + ('wide2' in have)
        tables = min(v.get('limit', SEAT_LIMIT)[wide], seats + sum(f'table{n}' in have for n in (3, 4, 5, 6)))
        waiters = [STAFF_POINT[int(w[-1])] for w in ('waiter1', 'waiter2') if w in have]
        cooks = [STAFF_POINT[int(c[-1])] for c in ('cook1', 'cook2') if c in have]
        tip = MAX_TIP + JAR_TIP * ('jar' in have) + 0.1 * ('cloth1' in have) + 0.1 * ('cloth2' in have)
        patience = PATIENCE + 5 * ('stove1' in have) + 3 * ('stove2' in have)
        now, open_menus, open_kinds = tables, menus_of(menus), list(kinds)
        # 덩어리를 모두 썬다 (첫날은 아침에 썰 것 없이 열고 모자랄 때 써는 셈으로 같은 시간을 뺀다)
        chunks = sum(raw.values())
        prep = WAKE + chunks * (3.0 if 'knife' in have else SLICE) + sum(raw[i] for i in MIX) * MIX_SEC[hand]
        for i, n in raw.items():
            stock[i] += n * size
            raw[i] = 0
        seconds = max(60.0, DAY - prep - extra_time - NIGHT - TRIP - (FIRST_DAY if day == 1 else 0))
        r = trade(seconds, tables, open_menus, open_kinds, stock, price, hand, rng, tip, patience, waiters, cooks)
        r['money'], r['exp'] = round(r['money'] * clumsy), r['exp'] * clumsy
        wages = min(purse + r['money'], v['wage'] * (sum(waiters) + sum(cooks)))
        purse += r['money'] - wages
        exp += r['exp'] * v['exp']
        opened = []
        while step < len(v['stages']) and exp >= v['stages'][step][0]:
            what = v['stages'][step][1]
            (menus if what in MENU else kinds).append(what)
            opened.append(what)
            step += 1
        # 저녁에 마을에 간다: 내일 재료를 먼저 사고, 남은 돈으로 가게를 키운다
        guests = max(8, r['served'] + r['bread'])
        need = need_per_guest(menus_of(menus), kinds, price, rng)
        grow = 1.25 * (1.25 if tables < 6 else 1.0)
        spent, short = 0, 0
        wanted = {i: max(0, math.ceil((n * guests * grow - stock[i]) / size)) for i, n in need.items()}
        mayo = 10 * size / 60 * sum(wanted.get(i, 0) for i in MIX)
        wanted['Mayo'] = max(0, math.ceil((need['Mayo'] * guests * grow + mayo - stock['Mayo']) / size))
        for i in sorted(wanted, key=lambda i: stock[i]):
            for _ in range(wanted[i]):
                if purse < chunk_price(i, size):
                    short += 1
                    continue
                purse -= chunk_price(i, size)
                spent += chunk_price(i, size)
                raw[i] += 1
        for i in MIX:
            stock['Mayo'] = max(0, stock['Mayo'] - raw[i] * 10 * size // 60) if raw[i] else stock['Mayo']
        have |= set(got)                           # 아침에 산 것도 내일부터
        if v['late_shop']:
            bought = shop(day)
            have |= set(bought)
            got += bought
        log.append(dict(r, day=day, tables=now, got=got, opened=opened, spend=spent, short=short, wages=wages, purse=purse, exp_sum=exp,
                        chunks=chunks, prep=prep, open=seconds, left=len(todo), net=r['money'] - wages - spent))
    return log


# ==== 7. 보여 주기 ===========================================================
def silver(b, digits=0):
    return f'{b / 100:.{digits}f}'


def mean(rows, key):
    return sum(r[key] for r in rows) / len(rows)


def middle(values):
    return sorted(values)[len(values) // 2]


def when(runs, key, what):
    d = middle([next((r['day'] for r in run if what in r[key]), 99) for run in runs])
    return f'{d}' if d < 99 else f'{DAYS} 넘게'


def live(pool, value=VALUE, hands=HANDS, **more):
    return {h: list(pool.map(partial(career, hand=h, value=value, **more), range(RUNS), chunksize=4)) for h in hands}


def last_day(runs):
    d = middle([next((r['day'] for r in run if r['left'] == 0), 99) for run in runs])
    return f'{d}' if d < 99 else f'{DAYS} 넘게'


def longest(runs, empty, days=14):
    return middle([max((len(list(g)) for k, g in groupby(run[:days], key=empty) if k), default=0) for run in runs])


def changed(goods=None, **other):
    return dict(VALUE, goods=dict(VALUE['goods'], **(goods or {})), **other)


def one_day(seed, hand, seats, waiters=(), cooks=(), menus=('Ham', 'Egg'), kinds=('기본',), tip=MAX_TIP, patience=PATIENCE, seconds=450.0, play=True, price=None, eat=EAT, cook_from=1):
    rng = random.Random(seed)
    return trade(seconds, seats, list(menus), list(kinds), dict.fromkeys(ITEMS, 9999), price or VALUE['price'], hand, rng, tip, patience, waiters, cooks, play, eat, cook_from)


def days_of(pool, hand, seats, **kw):
    return list(pool.map(partial(one_day, hand=hand, seats=seats, **kw), range(40), chunksize=5))


def broke(value, seats):
    """돈 0, 재료 0에서: 물과 빵으로 하루에 버는 돈과, 에그마요 한 벌의 값"""
    r = [trade(450, seats, START, ['기본'], dict.fromkeys(ITEMS, 0), value['price'], '느린 손', random.Random(s)) for s in range(20)]
    return mean(r, 'money'), mean(r, 'bread'), sum(chunk_price(i, value['size']) for i in MENU['Egg'])


def main():
    all_menus, all_kinds = list(MENU), list(KIND_WEIGHT)
    with ProcessPoolExecutor(6) as pool:
        print('## 1. 옛 계산과 맞춰 보기: 문을 3분 열 때 (옛: 빠른 28명 27실버, 보통 21명 18실버, 느린 18명 14실버)')
        nine = [m for m in MENU if m != 'RoastBeef']
        for hand in reversed(HANDS):
            r = days_of(pool, hand, 6, menus=nine, seconds=180.0, price=OLD_PRICE)
            print(f"  {hand}: {mean(r, 'served'):.0f}명, {silver(mean(r, 'money'))}실버")

        old = live(pool, dict(VALUE, order=[], first=(60, 1), limit=[6, 6, 6], stages=[s for s in VALUE['stages'] if s[1] in MENU]), days=8, seats=6)
        print('  탁자 6개로 시작하고 새 주문이 없으면 여드레 동안 남는 돈 (옛: 느린 233, 보통 312, 빠른 438실버): '
              + ', '.join(f"{h} {silver(mean([dict(n=sum(r['net'] for r in run)) for run in runs], 'n'))}" for h, runs in old.items()))

        print('\n## 2. 메뉴 (키 수, 재료값, 옛 값 → 추천 값)')
        for m in MENU:
            print(f"  {KO[m]:8} {sum(MENU[m].values())}키, 재료값 {cost_of(MENU[m]):.0f}, {OLD_PRICE.get(m, '없음')} → {VALUE['price'][m]}")
        print('  새 주문의 평균 (메뉴와 재료가 다 열렸을 때): 키 수, 받는 값, 재료값, 보통 손이 만드는 초')
        rng = random.Random(1)
        for kind in all_kinds:
            o = [x for x in (make_order(kind, all_menus, list(ITEMS), VALUE['price'], rng) for _ in range(800)) if x]
            print(f"    {kind}: {sum(sum(a.values()) for a, _ in o) / len(o):.0f}키, {sum(p for _, p in o) / len(o):.0f}, {sum(cost_of(a) for a, _ in o) / len(o):.0f}, "
                  f"{sum(seconds_of(kind, a, '보통 손') for a, _ in o) / len(o):.1f}초")

        print('\n## 3. 덩어리의 값 (60장, 브론즈): ' + ', '.join(f'{i} {chunk_price(i, 60)}' for i in ITEMS))

        print('\n## 4. 탁자마다 하루에 버는 돈 (450초 열기, 재료값을 뺀 실버 / 내 손이 바쁜 비율)')
        for hand in HANDS:
            for name, menus, kinds in (('첫날의 메뉴 둘', ('Ham', 'Egg'), ('기본',)), ('다 열렸을 때', all_menus, all_kinds)):
                line = []
                for n in range(2, 7):
                    r = days_of(pool, hand, n, menus=menus, kinds=kinds)
                    cost = sum(cost_of(make_order(k, list(menus), sorted({i for m in menus for i in MENU[m]}), VALUE['price'], rng)[0]) * KIND_WEIGHT[k] for k in kinds for _ in range(200)) / 200 / sum(KIND_WEIGHT[k] for k in kinds)
                    line.append(f"{n}개 {silver(mean(r, 'money') - mean(r, 'served') * cost, 1)} ({mean(r, 'served'):.0f}명, 놓침 {mean(r, 'lost'):.0f}, {mean(r, 'busy'):.0%})")
                print(f"  {hand}, {name}: " + ' / '.join(line))

        print('\n## 5. 추천 값으로 며칠째에 무엇을 사고 여는가 (가운데 값. 산 것은 다음 날부터)')
        runs_of = live(pool)
        for hand, runs in runs_of.items():
            print(f'  [{hand}]')
            print('    산 날: ' + ', '.join(f"{KO[w]} {when(runs, 'got', w)}" for w in VALUE['order']))
            print('    열린 날: ' + ', '.join(f"{KO.get(w, w)} {when(runs, 'opened', w)}" for _, w in VALUE['stages']))
            none = longest(runs, lambda r: not r['got'] and not r['opened'])
            buy = longest(runs, lambda r: not r['got'] and r['left'])
            total = [dict(a=sum(r['net'] for r in run[:8]), b=sum(r['net'] for r in run[:14])) for run in runs]
            print(f"    재료값과 일당을 뺀 돈의 합: 여드레 {silver(mean(total, 'a'))}실버, 열나흘 {silver(mean(total, 'b'))}실버")
            print(f"    다 산 날 {last_day(runs)}. 14일까지 산 것도 열린 것도 없는 날이 길게 이어진 것 {none}일, 산 것이 없는 날이 길게 이어진 것 {buy}일")
            for n in (1, 2, 3, 4, 5, 6, 8, 10, 12, 15, 20):
                d = [run[n - 1] for run in runs]
                print(f"    {n:2}일째: 탁자 {mean(d, 'tables'):.1f}, 받음 {mean(d, 'served'):3.0f} 놓침 {mean(d, 'lost'):.0f} 빵 {mean(d, 'bread'):.0f}, 번 돈 {silver(mean(d, 'money')):>3}, "
                      f"재료 {silver(mean(d, 'spend'), 1):>4}, 일당 {silver(mean(d, 'wages'))}, 남음 {silver(mean(d, 'net')):>3}, 잔 돈 {silver(mean(d, 'purse')):>3}, "
                      f"경험치 합 {mean(d, 'exp_sum'):5.0f}, 문을 연 {mean(d, 'open'):.0f}초, 썬 것 {mean(d, 'chunks'):.0f}덩어리, 바쁨 {mean(d, 'busy'):.0%}, 못 산 재료 {mean(d, 'short'):.1f}")


        def line(name, runs_of, items=('table3', 'wide1', 'table4', 'table5', 'jar', 'wide2', 'table6', 'cook1')):
            for hand, runs in runs_of.items():
                day1 = [run[0] for run in runs]
                week = [dict(net=sum(r['net'] for r in run[:7]), chunks=sum(r['chunks'] for r in run[:7]) / 7, short=sum(r['short'] for r in run), bread=sum(r['bread'] for r in run[:7])) for run in runs]
                print(f"  {name}, {hand}: " + ', '.join(f"{KO[w]} {when(runs, 'got', w)}" for w in items) + f", 다 산 날 {last_day(runs)} | 첫날 남음 {silver(mean(day1, 'net'), 1)} "
                      f"이레 동안 남음 {silver(mean(week, 'net'))}, 하루 {mean(week, 'chunks'):.0f}덩어리, 빵 {mean(week, 'bread'):.0f}, 못 산 재료 {mean(week, 'short'):.1f}")

        print('\n## 6. 탁자 값만 바꿔 보기 (3, 4, 5, 6번째. 실버)')
        for name, t in (('싸게 4/8/10/15', (400, 800, 1000, 1500)), ('확장 제안서 8/10/10/12', (800, 1000, 1000, 1200)), ('비싸게 12/18/22/30', (1200, 1800, 2200, 3000))):
            line(name, live(pool, changed(dict(zip(('table3', 'table4', 'table5', 'table6'), t)))), ('table3', 'table4', 'table5', 'table6'))

        print('\n## 7. 계산보다 덜 벌 때 (번 돈과 경험치에 곱한다)')
        for clumsy in (0.8, 0.6, 0.4):
            line(f'{clumsy:.0%}', live(pool, clumsy=clumsy))

        print('\n## 8. 다른 고르기')
        line('추천', runs_of)
        line('목수가 21시에 닫음', live(pool, changed(late_shop=False)))
        line('덩어리 30장', live(pool, changed(size=30)))
        line('첫날 썬 것 30장만', live(pool, changed(first=(30, 0))))
        line('첫날 썬 것 60장 + 덩어리 1', live(pool, changed(first=(60, 1))))
        line('탁자 3개로 시작', live(pool, dict(VALUE, order=[w for w in VALUE['order'] if w != 'table3']), seats=3), ('wide1', 'table4', 'table5', 'jar', 'wide2', 'table6', 'cook1'))
        for jar in (3000, 8000, 15000):
            line(f'항아리 {jar // 100}실버', live(pool, changed(dict(jar=jar))))

        print('\n## 9. 첫날의 바쁜 정도 (메뉴 둘, 390초 열기): 받은 손님, 내 손이 바쁜 비율')
        for name, n, eat in (('탁자 2개', 2, 30.0), ('탁자 2개, 먹는 시간 20초', 2, 20.0), ('탁자 3개', 3, 30.0)):
            print(f'  {name}: ' + ', '.join(f"{h} {mean(d, 'served'):.0f}명 {mean(d, 'busy'):.0%}" for h in HANDS for d in [days_of(pool, h, n, seconds=390.0, eat=eat)]))

        print('\n## 10. 직원과 물건이 하루에 더 벌어 주는 돈 (다 열린 메뉴, 440초, 재료값을 뺀 실버. 일당은 빼지 않음)')
        spread = [make_order(k, all_menus, list(ITEMS), VALUE['price'], rng)[0] for k in all_kinds for _ in range(100 * KIND_WEIGHT[k])]
        unit = sum(map(cost_of, spread)) / len(spread)
        def earn(hand, seats, **kw):
            d = days_of(pool, hand, seats, menus=all_menus, kinds=all_kinds, seconds=440.0, **kw)
            return (mean(d, 'money') - unit * mean(d, 'served')) / 100
        for hand in HANDS:
            for n in (5, 6):
                base = earn(hand, n)
                print(f'  {hand}, 탁자 {n}개: 혼자 {base:.0f}. ' + ', '.join(f'{name} {earn(hand, n, **kw) - base:+.0f}' for name, kw in (
                    ('서빙 2점', dict(waiters=(2,))), ('서빙 4점', dict(waiters=(4,))), ('조리 2점', dict(cooks=(2,))), ('조리 4점', dict(cooks=(4,))),
                    ('서빙 2점 + 조리 2점', dict(waiters=(2,), cooks=(2,))), ('넷 (2점, 4점씩)', dict(waiters=(2, 4), cooks=(2, 4))),
                    ('넷, 주문이 둘 밀렸을 때만', dict(waiters=(2, 4), cooks=(2, 4), cook_from=2)),
                    ('항아리', dict(tip=1.0)), ('천', dict(tip=0.6)), ('천과 꽃무늬', dict(tip=0.7)), ('난로', dict(patience=45.0)), ('큰 난로', dict(patience=48.0)))))
        for n, w, c in ((5, (2,), (2,)), (6, (2, 4), (2, 4))):
            print(f'  가게를 비움, 탁자 {n}개, 서빙 {w} 조리 {c}: {earn("보통 손", n, waiters=w, cooks=c, play=False):.0f}')

        print('\n## 11. 빈털터리에서 일어나기 (돈 0, 재료 0, 물과 빵만 판다)')
        for n in (2, 3, 6):
            money, count, kit = broke(VALUE, n)
            print(f'  탁자 {n}개: 하루에 {count:.0f}명, {silver(money, 1)}실버. 에그마요 한 벌(덩어리 여섯) {silver(kit, 1)}실버')

        print('\n## 12. 모두 더하면: 물건 ' + silver(sum(VALUE['goods'].values())) + '실버, 그 가운데 목수 ' + silver(sum(p for w, p in VALUE['goods'].items() if w != 'jar'))
              + '실버. 직원 넷의 계약금 ' + silver(sum(VALUE['wage'] * STAFF_POINT[n] * VALUE['deposit'] * 2 for n in (1, 2))) + '실버')


if __name__ == '__main__':
    main()
