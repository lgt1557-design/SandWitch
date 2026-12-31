# 재료가 며칠째에 열리는지 지금과 새 안을 견주는 모의 계산. 실제 플레이가 아니라 어림이다. (Docs/레시피와_칸_제안.md)
# 실행(40초쯤): & "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" -X utf8 Docs/계산/레시피와_칸_모의계산.py
#
# 하루의 영업은 가게_값_모의계산.py의 것을 그대로 쓴다. 거기에 없던 넷을 더했다:
#   고치기의 평판 20%씩, 넓히기의 팁 20%p씩, 목수는 하루에 하나, 포장 손님(값과 평판이 절반).
# 재료는 늘 넉넉하다고 본다. 쓴 만큼의 값과 써는 시간만 뺀다.
import importlib.util, os, random, sys
from concurrent.futures import ProcessPoolExecutor
from functools import partial

spec = importlib.util.spec_from_file_location('shop_sim', os.path.join(os.path.dirname(os.path.abspath(__file__)), '가게_값_모의계산.py'))
M = importlib.util.module_from_spec(spec)
sys.modules['shop_sim'] = M
spec.loader.exec_module(M)

# ==== 1. 바꿔 볼 값 ==========================================================
NEW_ITEMS = {'Shrimp': (9, 'M', 'T'), 'Crab': (9, 'M', 'G'), 'SmokedSalmon': (12, 'M', 'B'),
             'Mushroom': (3, 'V', 'T'), 'Arugula': (3, 'V', 'G'), 'BBQ': (1.5, 'V', 'B')}
NEW_MENU = {
    'BBQBacon': dict(Bacon=3, Chicken=2, Cheddar=2, Onion=2, Pickle=2, Lettuce=1, Tomato=1, BBQ=2),
    'MushroomMelt': dict(Mozzarella=2, Cheddar=1, Mushroom=4, Onion=2, GreenPepper=2, Olive=1, Lettuce=1, Tomato=1, HoneyMustard=1),
    'ShrimpAvocado': dict(Shrimp=4, Mozzarella=1, Avocado=2, Lettuce=2, Tomato=2, Onion=2, Jalapeno=1, SweetChilli=1),
    'CrabSalad': dict(Crab=3, American=2, Lettuce=2, Cucumber=3, Tomato=1, Onion=1, Avocado=1, Mayo=2),
    'SalmonArugula': dict(SmokedSalmon=3, Mozzarella=1, Arugula=3, Cucumber=2, Onion=2, Olive=1, Avocado=1, HoneyMustard=1),
    'SeaFeast': dict(Shrimp=3, Crab=2, SmokedSalmon=2, Arugula=2, Avocado=1, Lettuce=1, Tomato=2, Olive=1, Jalapeno=1, SweetChilli=1, Mayo=1),
}
NEW_PRICE = dict(BBQBacon=140, MushroomMelt=130, ShrimpAvocado=150, CrabSalad=155, SalmonArugula=165, SeaFeast=190)
KO = dict(M.KO, BBQBacon='바비큐 베이컨', MushroomMelt='버섯 치즈', ShrimpAvocado='새우 아보카도', CrabSalad='게살', SalmonArugula='연어 루꼴라', SeaFeast='바다 모둠')
NOW = [(r, w) for r, w in M.VALUE['stages']]                      # 야채가 열리면 매운 이탈리안도 함께 열린다
NAMES = ['Tuna', '섞인 순서', 'Bacon', '추가 재료', 'Turkey', '그림', 'Chicken', '연타', 'Italian', 'Shift', 'Veggie', 'Spicy', '스페셜', 'RoastBeef',
         'BBQBacon', 'MushroomMelt', 'ShrimpAvocado', 'CrabSalad', 'SalmonArugula', 'SeaFeast']
PLANS = {                                                         # 앞 단계에서 다음 단계까지의 평판
    '지금': NOW,
    '새 재료만 (간격은 지금대로)': list(zip([100, 250, 500, 800, 1150, 1550, 1950, 2400, 2850, 3300, 3800, 4050, 4300, 4800, 5300, 5800, 6300, 6800, 7300, 7800], NAMES)),
    '이틀에 하나': list(zip([100, 250, 600, 1000, 1500, 2100, 2800, 3600, 4500, 5500, 6600, 7700, 8900, 10100, 11300, 12600, 13900, 15200, 16600, 18000], NAMES)),
    '하루에 하나': list(zip([100, 250, 550, 900, 1300, 1750, 2250, 2800, 3400, 4050, 4750, 5500, 6250, 7000, 7750, 8500, 9250, 10000, 10750, 11500], NAMES)),
    '더 느긋하게': list(zip([100, 250, 600, 1100, 1800, 2700, 3700, 4800, 6000, 7300, 8700, 10200, 11800, 13500, 15300, 17200, 19200, 21300, 23500, 26000], NAMES)),
}
CARPENTER = ['table3', 'floor', 'wall', 'wide1', 'table4', 'table5', 'wide2', 'table6']   # 하루에 하나, 차례대로
COST = dict(M.VALUE['goods'], floor=400, wall=600)
TAKEOUT_USE = .6            # 쉬는 시간 가운데 조리대에 서 있는 몫 (어림)
RUNS, DAYS = 8, 45


def setup():
    """일꾼마다 새 재료와 메뉴를 넣는다"""
    M.ITEMS.update(NEW_ITEMS)
    M.MENU.update(NEW_MENU)


def career(seed, hand, plan, staffed, extras=True, pair=1):
    """staffed: 뽑을 수 있게 되면 바로 뽑는다. extras=False면 앞선 계산에 없던 넷을 뺀다. pair: 한 탁자에 앉는 손님 수"""
    rng, stages = random.Random(seed), PLANS[plan]
    price = dict(M.VALUE['price'], **NEW_PRICE)
    menus, kinds, step, exp, purse = list(M.START), ['기본'], 0, 0.0, 0
    have, todo, staff, used, log, minute = set(), list(CARPENTER), 0, 900, [], {}
    for day in range(1, DAYS + 1):
        if 'jar' not in have and 'wide1' in have and (day - 1) % 7 in (0, 3) and purse >= COST['jar']:
            purse -= COST['jar']
            have.add('jar')
        wide = ('wide1' in have) + ('wide2' in have)
        point = M.STAFF_POINT[max(1, wide)]
        if staffed:
            while staff < wide * 2 and purse >= 100 * point * 4:   # 서빙, 조리, 서빙, 조리의 차례로
                purse -= 100 * point * 4
                staff += 1
        waiters, cooks = [point] * ((staff + 1) // 2), [point] * (staff // 2)
        tables = 2 + sum(f'table{n}' in have for n in (3, 4, 5, 6))
        tip = M.MAX_TIP + M.JAR_TIP * ('jar' in have) + (.2 * wide if extras else 0)
        prep = M.WAKE + used / 60 * M.SLICE
        seconds = max(60.0, M.DAY - prep - M.NIGHT - M.TRIP - (M.FIRST_DAY if day == 1 else 0))
        full = dict.fromkeys(M.ITEMS, 99999)
        r = M.trade(seconds, tables * pair, menus, kinds, full, price, hand, rng, tip, M.PATIENCE, waiters, cooks)
        used = sum(99999 - n for n in full.values())
        cost = sum(M.ITEMS[i][0] * (99999 - n) for i, n in full.items()) / 3
        got, gain = r['exp'], r['money']
        if extras:                                                  # 만들 주문이 없을 때 오는 포장 손님
            idle = seconds * (1 - r['busy']) * TAKEOUT_USE
            bags = idle / ((1 if staff else 5) + 1.5 + M.HANDS[hand])
            each = sum(price[m] for m in menus) / len(menus)
            got += bags * M.RIGHT * .5
            gain += bags * (each * .5 - sum(M.cost_of(M.MENU[m]) for m in menus) / len(menus))
            used += bags * 15
        rate = 1 + (.2 * (('floor' in have) + ('wall' in have)) if extras else 0)
        exp += got * 10 * rate
        purse += round(gain - cost - min(purse + gain, 100 * point * staff))
        opened, before = [], exp - got * 10 * rate
        while step < len(stages) and exp >= stages[step][0]:
            what = stages[step][1]
            (menus if what in M.MENU else kinds).append(what)
            opened.append(what)
            minute[what] = (day - 1) * M.DAY / 60 + (prep + max(0.0, min(1.0, (stages[step][0] - before) / (got * 10 * rate))) * seconds) / 60
            if plan == '지금' and what == 'Veggie':
                menus.append('Spicy')
            step += 1
        if todo and purse >= COST[todo[0]]:
            purse -= COST[todo[0]]
            have.add(todo.pop(0))
        log.append(dict(day=day, opened=opened, exp=exp, gain=got * 10 * rate, staff=staff, purse=purse, minute=minute))
    return log


def live(pool, *key):
    return list(pool.map(partial(career, hand=key[0], plan=key[1], staffed=key[2], extras=key[3] if len(key) > 3 else True, pair=key[4] if len(key) > 4 else 1), range(RUNS)))


def mid(v): return sorted(v)[len(v) // 2]
def day_of(runs, what): return mid([next((r['day'] for r in run if what in r['opened']), 99) for run in runs])


def minutes_of(runs, what): return mid([run[-1]['minute'].get(what, 9999) for run in runs])


# 사용자의 저장. 6일째 16시(평판이 생기기 전, 번 돈 9479)에서 8일째 23시 51분(평판 6446, 번 돈 30630)까지.
# 평판 4800은 옛 저장을 옮길 때 받은 것이라 이 사이에 쌓은 것은 1646이다.
REAL = dict(rep=6446 - 4800, money=30630 - 9479, parts=[330.0, 630.0, 535.0])


def real_days(seed, hand, staffed, mended):
    """저장과 같은 가게(탁자 6개, 항아리, 두 번 넓힘, 모두 열림)로 같은 시간을 산다"""
    rng, exp, money = random.Random(seed), 0.0, 0.0
    menus, price = [m for m in M.MENU if m not in NEW_MENU], M.VALUE['price']
    for n, part in enumerate(REAL['parts']):
        seconds = part - M.NIGHT - (0 if n == 0 else M.TRIP + 60)
        r = M.trade(seconds, 6, menus, list(M.KIND_WEIGHT), dict.fromkeys(M.ITEMS, 99999), price, hand, rng, M.MAX_TIP + M.JAR_TIP + .4, M.PATIENCE,
                    [4, 4] if staffed else [], [5, 4] if staffed else [])
        bags = seconds * (1 - r['busy']) * TAKEOUT_USE / ((1 if staffed else 5) + 1.5 + M.HANDS[hand])
        exp += (r['exp'] + bags * M.RIGHT * .5) * 10 * (1.4 if mended else 1)
        money += r['money'] + bags * sum(price[m] for m in menus) / len(menus) * .5
    return exp, money


def main():
    setup()
    print('## 메뉴: 키 수(고기/야채), 재료값, 값')
    for m in NEW_MENU:
        z = [sum(n for i, n in NEW_MENU[m].items() if M.ITEMS[i][1] == k) for k in 'MV']
        print(f"  {KO[m]}: {sum(z)} ({z[0]}/{z[1]}), {M.cost_of(NEW_MENU[m]):.0f}, {NEW_PRICE[m]}")
    with ProcessPoolExecutor(6, initializer=setup) as pool:
        print('## 앞선 계산과 맞춰 보기: 지금 숫자, 혼자, 더한 넷 없이 로스트비프가 열리는 날 (앞선 계산: 느린 14, 보통 12, 빠른 10)')
        print('  ' + ', '.join(f"{h} {day_of(live(pool, h, '지금', False, False), 'RoastBeef')}" for h in M.HANDS))
        print(f"## 사용자의 저장과 견주기: {sum(REAL['parts']) / 60:.0f}분에 평판 {REAL['rep']}, 번 돈 {REAL['money']}")
        for h in M.HANDS:
            for s, m in ((False, False), (False, True), (True, True)):
                v = list(pool.map(partial(real_days, hand=h, staffed=s, mended=m), range(RUNS)))
                print(f"  {h}, {'직원 넷' if s else '혼자'}, {'고침' if m else '안 고침'}: 평판 {sum(e for e, _ in v) / RUNS:.0f}, 번 돈 {sum(g for _, g in v) / RUNS:.0f}")
        for plan in PLANS:
            print(f'\n## {plan}: 열리는 날 (99 = {DAYS}일 안에 안 열림)')
            cols = [(h, s) for s in (False, True) for h in M.HANDS]
            runs = {c: live(pool, c[0], plan, c[1]) for c in cols}
            print('| 평판 | 열리는 것 | ' + ' | '.join(f"{h}, {'직원 넷' if s else '혼자'}" for h, s in cols) + ' |')
            for rep, what in PLANS[plan]:
                print(f'| {rep} | {KO.get(what, what)} | ' + ' | '.join(str(day_of(runs[c], what)) for c in cols) + ' |')
            print('  마지막이 열리는 때(분): ' + ', '.join(f"{h} {'직원' if s else '혼자'} {minutes_of(runs[h, s], PLANS[plan][-1][1]):.0f}" for h, s in cols))
            print('  빠른 손, 직원 넷의 분: ' + ', '.join(f"{KO.get(w, w)} {minutes_of(runs['빠른 손', True], w):.0f}" for _, w in PLANS[plan]))
            print('  보통 손, 직원 넷의 분: ' + ', '.join(f"{KO.get(w, w)} {minutes_of(runs['보통 손', True], w):.0f}" for _, w in PLANS[plan]))
            last = {c: day_of(runs[c], PLANS[plan][-1][1]) for c in cols}
            gap = lambda run, end: max((b - a for a, b in zip(D, D[1:])), default=0) if (D := [r['day'] for r in run if r['opened'] and r['day'] <= end]) else 0
            print('  가장 오래 아무것도 안 열린 날 사이: ' + ', '.join(f"{h} {'직원' if s else '혼자'} {mid([gap(x, last[h, s]) for x in runs[h, s]])}일" for h, s in cols))
            print('  하루 평판 (3, 8, 15, 25일째): ' + ' / '.join(f"{h} {'직원' if s else '혼자'} " + ', '.join(f"{sum(x[d - 1]['gain'] for x in runs[h, s]) / RUNS:.0f}" for d in (3, 8, 15, 25)) for h, s in cols))
            two = {h: live(pool, h, plan, True, True, 2) for h in M.HANDS}
            print('  한 탁자에 둘씩 앉고 직원 넷이면 마지막이 열리는 날: ' + ', '.join(f"{h} {day_of(two[h], PLANS[plan][-1][1])}" for h in M.HANDS))
            if plan == '지금':
                print('  직원 넷이 되는 날: ' + ', '.join(f"{h} {mid([next((r['day'] for r in x if r['staff'] == 4), 99) for x in runs[h, True]])}" for h in M.HANDS))


if __name__ == '__main__':
    main()
