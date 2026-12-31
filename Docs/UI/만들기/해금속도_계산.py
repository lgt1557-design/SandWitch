# 해금 평판을 지금 규칙으로 다시 맞춰 보는 모의 계산. 실제 플레이가 아니라 어림이다. (Docs/해금속도_제안.md)
# 실행(1분 안): & "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" -X utf8 Docs/UI/만들기/해금속도_계산.py
#
# 숫자는 데이터 에셋(LunchRules, ShopStaffRules, ShopItem, 메뉴, 재료)에서 바로 읽는다. 에셋을 바꾸고 다시 돌리면 된다.
# 손님은 GuestQueue, 직원은 StaffCook과 StaffServer, 하루는 ShopDay의 규칙을 따라 옮겼다. 에셋에 없는 사람의 손과 걸음은 2번의 어림이다.
import math, random, re, struct, sys
from concurrent.futures import ProcessPoolExecutor
from functools import partial
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
DATA = ROOT / 'Assets/_Project/Data'

# ==== 1. 후보 (여기를 바꾸고 다시 돌린다) ====================================
# 단계가 열리는 평판. 차례는 LunchRules의 steps와 같다. 사용자가 '다'를 골라 에셋에 넣었다(2026-12-31). '가'는 그전의 숫자다.
NOW = '가 지금 그대로'
PLANS = {
    NOW: [100, 250, 550, 900, 1300, 1750, 2250, 2800, 3400, 4050, 4750, 5500, 6250, 7000, 7750, 8500, 9250, 10000, 10750, 11500],
    '나 조금 늦추기': [100, 250, 550, 1000, 1500, 2050, 2700, 3450, 4250, 5100, 6000, 6900, 7800, 8750, 9700, 10650, 11600, 12550, 13500, 14450],
    '다 하루에 하나': [100, 250, 600, 1100, 1650, 2350, 3200, 4100, 4950, 5850, 6800, 7900, 9000, 10100, 11200, 12300, 13400, 14500, 15600, 16700],
}

# ==== 2. 어림한 것 (재어 본 값이 아니다) =====================================
HANDS = {'느림': 9.0, '보통': 6.0, '빠름': 3.0}   # 16키짜리 샌드위치 하나의 초
READ, MISS = 1.2, 0.03                             # 주문을 읽고 확정하는 초, 키 하나를 틀릴 확률
KIND_SLOW = {0: 1.0, 2: 1.1, 3: 1.03, 4: 1.07, 5: 1.0, 6: 0.98, 7: 1.5}   # 주문의 종류마다 키 하나에 드는 시간의 배수 (가게_값_모의계산.py)
WALK_TABLE, WALK_LINE = 4.0, 2.5                   # 손님이 문에서 자리까지, 바 앞까지 걷는 초
SERVE = (2.5, 1.0)                                 # 내가 한 번 나르는 초: 기본 + 하나마다
WAKE, FIRST_DAY, TRIP, NIGHT = 15.0, 60.0, 45.0, 75.0   # 아침에 움직이는 초, 첫날 헤매는 초, 마을에 다녀오는 초, 문 닫고 마지막 손님이 나갈 때까지
MIXED = {'EggMayo', 'Tuna', 'HoneyMustard'}        # 섞는 재료: 덩어리마다 시간이 더 든다
MIX_SECONDS = {'느림': 6.0, '보통': 4.0, '빠름': 2.5}
STAFF_POINT = {1: 2, 2: 4}                         # 한 번, 두 번 넓힌 가게에서 뽑는 직원의 두 점수
CARRY, HELP_AT = 3, 4                              # 한 번에 드는 수. 서빙 직원이 있어도 바에 이만큼 쌓이면 나도 나른다
WHOLE_DAY = 630.0
ENOUGH = 5                                         # 혼자 하는 사람은 하루에 이보다 많이 놓치면 탁자를 더 사지 않는다
RUNS, DAYS = 12, 40


# ==== 3. 에셋 읽기 ===========================================================
def read(path): return path.read_text(encoding='utf-8')
def number(text, name): return float(re.search(rf'^  {name}: (\S+)', text, re.M).group(1))
def numbers(text, name): return [float(n) for n in re.findall(r'- (\S+)', re.search(rf'^  {name}:\n((?:  - .*\n)+)', text, re.M).group(1))]


def load():
    where = {re.search(r'guid: (\w+)', read(m)).group(1): m.with_suffix('') for m in (ROOT / 'Assets').rglob('*.asset.meta')}
    rules, staff = read(DATA / 'Lunch/LunchRules.asset'), read(DATA / 'Lunch/ShopStaffRules.asset')
    unit = number(rules, 'priceUnit')
    names = 'maxTip firstTables pairChance arriveSeconds patienceSeconds eatSeconds takeoutSeconds busyTakeoutSeconds aloneTakeoutRate takeoutAfter takeoutRate pickUpSeconds sliceSeconds slicesPerChunk chunkPriceRate firstChunks firstSlices breadPrice reputationPerSandwich minutesPerSecond'
    g = {n: number(rules, n) for n in names.split()}
    g['busy'] = [((int(a) - 360) / g['minutesPerSecond'], (int(b) - 360) / g['minutesPerSecond'])
                 for a, b in re.findall(r'- \{x: (\d+), y: (\d+)\}', re.search(r'busyTimes:\n((?:  - .*\n)+)', rules).group(1))]
    hexed = bytes.fromhex(re.search(r'ordersByStage: (\w+)', rules).group(1))
    g['weight'] = dict(enumerate(struct.unpack(f'<{len(hexed) // 4}i', hexed)))
    g['pictures'] = re.findall(r'path: (\w+)', rules)
    # 가게의 판: 재료마다 구역과 키
    level = re.split(r'\n  - displayName:', read(DATA / 'Playtest/PlaytestRules.asset'))[1 + int(re.search(r'bins: (\d+)', rules).group(1))]
    g['items'], id_of = {}, {}
    for zone, part in (('M', 'meatBins'), ('V', 'vegetableBins')):
        block = re.search(rf'{part}:\n((?:    - .*\n)+)', level).group(1)
        for key, guid in zip('QWEASDZXCRFVTGB', re.findall(r'guid: (\w+)', block)):
            id_of[guid] = where[guid].stem
            g['items'][where[guid].stem] = (number(read(where[guid]), 'price') / unit, zone, key)
    # 단계와 메뉴
    g['menu'], g['price'], g['steps'] = {}, {}, []
    for part in re.split(r'\n  - id: ', rules[rules.index('\n  steps:'):])[1:]:
        menus = [where[x] for x in re.findall(r'guid: (\w+)', part)]
        for path in menus:
            text = read(path)
            g['menu'][path.stem] = {id_of[i]: int(n) for i, n in re.findall(r'ingredient: \{.*?guid: (\w+).*?\}\n    amount: (\d+)', text)}
            g['price'][path.stem] = number(text, 'price') / unit
        g['steps'].append((part.split('\n')[0], int(re.search(r'reputation: (\d+)', part).group(1)), [p.stem for p in menus], int(re.search(r'stage: (\d+)', part).group(1))))
    g['goods'] = {}
    for path in (DATA / 'Lunch').glob('Item_*.asset'):
        text = read(path)
        get = lambda n: number(text, n) if re.search(rf'^  {n}:', text, re.M) else 0
        g['goods'][re.search(r'^  id: (\w+)', text, re.M).group(1)] = dict(price=get('price'), tip=get('extraTip'), rep=get('extraReputation'), tables=get('tables'), wider=get('wider'))
    g['staff'] = {n: numbers(staff, n) for n in ('carrySeconds', 'tips', 'cookSeconds', 'hitRates')} | {n: number(staff, n) for n in ('hourlyPerPoint', 'feePerPoint', 'takeoutAfter')}
    return g


G = load()
CARPENTER = ['table_3', 'repair_floor', 'repair_wall', 'widen_1', 'table_4', 'table_5', 'widen_2', 'table_6']   # 씬의 목수가 파는 차례. 하루에 하나
LATER = [s for s in G['steps'] if s[1] > 0]
if [s[1] for s in LATER] not in PLANS.values():   # 에셋의 숫자를 새로 바꿨으면 그것도 함께 본다
    PLANS['에셋의 숫자'] = [s[1] for s in LATER]
KO = dict(zip([s[0] for s in LATER], '참치,섞인 순서*,베이컨,추가 재료*,터키,그림*,치킨,연타*,이탈리안,Shift*,야채,매운 이탈리안,스페셜*,로스트비프,바비큐 베이컨,버섯 치즈,새우 아보카도,게살,연어 루꼴라,바다 모둠'.split(',')))
NEW = dict(pairs=True, line=3, stream=True, walk=True)     # 지금 규칙
OLD = dict(pairs=False, line=1, stream=False, walk=False)  # 일행과 포장 줄이 들어오기 전


# ==== 4. 주문 ================================================================
def make_order(kind, menus, open_items, rng):
    """(재료마다 장 수, 값). 키를 고르게 하는 KeyPlan은 뺐다"""
    menu, items = rng.choice(menus), G['items']
    amounts, pay = dict(G['menu'][menu]), G['price'][menu]
    if kind in (0, 2):
        return amounts, pay
    zones = [[i for i in open_items if items[i][1] == z] for z in 'MV']
    if kind == 3:
        for zone in zones:
            free = [i for i in zone if i not in amounts]
            for i in rng.sample(free, min(len(free), rng.randint(1, 2))):
                amounts[i] = rng.randint(1, 3)
                pay += items[i][0] * amounts[i]
        return amounts, pay
    amounts = {}
    for zone in zones:
        if len(zone) < 4:
            return None
        if kind == 5:
            by_key = {items[i][2]: i for i in zone}
            can = [p for p in G['pictures'] if set(p) <= set(by_key)]
            if not can:
                return None
            for k in rng.choice(can):
                amounts[by_key[k]] = amounts.get(by_key[k], 0) + 1
        elif kind == 6:
            amounts.update({i: rng.randint(1, 2) if n else rng.randint(6, 9) for n, i in enumerate(rng.sample(zone, 3))})
        elif kind == 7:
            amounts.update({i: rng.randint(1, 2) for i in rng.sample(zone, 4)})
        else:
            kinds = rng.sample(zone, min(len(zone), rng.randint(4, 7)))
            amounts.update(dict.fromkeys(kinds, 1))
            for _ in range(rng.randint(6, 12) - len(kinds)):
                amounts[rng.choice(kinds)] += 1
    return amounts, sum(items[i][0] * n for i, n in amounts.items()) if kind == 4 else pay


class Guest:
    __slots__ = 'table state at amounts pay seconds right keys'.split()   # state: walk, wait, mine, cook, bar, carry, eat


# ==== 5. 하루의 영업 =========================================================
def trade(rng, hand, start, end, tables, menus, kinds, stock, purse, tip, bonus, waiters=(), cooks=(), rule=NEW):
    """start초부터 end초까지 문을 연다 (06:00부터 센 실제 초). 받은 평판, 돈, 손님과 내 손이 빈 시간을 돌려준다."""
    t, here, bag = start, [], []
    open_items = sorted({i for m in menus for i in G['menu'][m]})
    me, staff = None, [[None, 'serve', p] for p in waiters] + [[None, 'cook', p] for p in cooks]
    until, part, quiet = 0.0, 0.0, 0.0
    after = G['staff']['takeoutAfter'] if staff else G['takeoutAfter']
    out = dict(rep=0, money=0.0, seated=0, takeout=0, lost=0, bread=0, idle=0.0, spent=0.0, used=dict.fromkeys(G['items'], 0))

    def guest(table):
        nonlocal bag
        if not bag:
            bag = [k for k in kinds for _ in range(G['weight'][k])]
            rng.shuffle(bag)
        g, first = Guest(), bag.pop()
        g.table, g.state, g.at, g.amounts, g.right = table, 'walk', t + (0 if not rule['walk'] else WALK_LINE if table < 0 else WALK_TABLE), None, 1.0
        can = [m for m in menus if all(stock[i] >= n for i, n in G['menu'][m].items())]
        for kind in [first] + [k for k in kinds if k != first]:
            order = make_order(kind, can if kind < 4 else menus, [i for i in open_items if stock[i] > 0], rng) if can else None
            if order and all(stock[i] >= n for i, n in order[0].items()):
                g.amounts, g.pay = order[0], order[1] * (G['takeoutRate'] if table < 0 else 1)
                g.keys = sum(g.amounts.values())
                g.seconds = READ + g.keys * (HANDS[hand] - READ) / 16 * KIND_SLOW[kind]
                for i, n in g.amounts.items():
                    stock[i] -= n
                return g
        return g if table >= 0 else None

    def serve(g, extra=0.0):
        if g.amounts is None:
            out['bread'] += 1
            out['money'] += G['breadPrice']
        else:
            paid = round(g.pay * g.right)
            left = max(0.0, 1 - (t - g.at) / G['patienceSeconds'])
            out['money'] += paid + (round(paid * (tip + extra) * left) if g.table >= 0 else 0)
            out['rep'] += round(G['reputationPerSandwich'] * g.right * (G['takeoutRate'] if g.table < 0 else 1) * (1 + bonus) + 1e-7)
            out['seated' if g.table >= 0 else 'takeout'] += 1
            for i, n in g.amounts.items():
                out['used'][i] += n
        g.state, g.at = 'eat', t + (G['eatSeconds'] if g.table >= 0 else G['pickUpSeconds'])

    def finish(g, right):
        g.right = right
        if g.table < 0:
            serve(g)
        else:
            g.state = 'bar'   # g.at은 주문한 때 그대로다

    while True:
        # 끝난 일
        if me and me[0] <= t:
            if me[1] == 'make':
                wrong = sum(rng.random() < MISS for _ in range(me[2].keys))
                finish(me[2], 1 - wrong / me[2].keys)
            elif me[1] == 'serve':
                for g in me[2]:
                    serve(g)
            else:                                   # 마을에 다녀와 덩어리를 하나씩 더 썰었다
                for i in open_items:
                    stock[i] += int(G['slicesPerChunk'])
            me = None
        for s in staff:
            if s[0] and s[0][0] <= t:
                g, s[0] = s[0][1], None
                if s[1] == 'serve':
                    serve(g, G['staff']['tips'][s[2] - 1])
                else:
                    wrong = sum(rng.random() >= G['staff']['hitRates'][s[2] - 1] for _ in range(min(4, len(g.amounts))))   # 재료의 종류(고기, 치즈, 야채, 소스)마다
                    finish(g, 1 - wrong / g.keys)
        gone = []
        for g in here:
            if g.state == 'walk' and g.at <= t:
                g.state = 'wait' if g.amounts else 'bar'
            elif g.state == 'eat' and g.at <= t:
                gone.append(g)
            elif g.state in ('wait', 'mine') and t - g.at >= G['patienceSeconds']:
                gone.append(g)
                out['lost'] += 1
                for i, n in g.amounts.items():
                    stock[i] += n
                if g.state == 'mine':
                    me = None
        if gone:
            here = [g for g in here if g not in gone]
        # 새 손님
        opened, at_counter = t < end, me is None or me[1] == 'make'
        taken = {g.table for g in here}
        free = [n for n in range(tables) if n not in taken]
        line = sum(g.table < 0 for g in here)
        if opened and free and until <= 1e-9:
            table = rng.choice(free)
            here += [guest(table) for _ in range(2 if rule['pairs'] and rng.random() < G['pairChance'] else 1)]
            free.remove(table)
            until = G['arriveSeconds']
        if opened and (part >= 1 - 1e-9 or (at_counter and quiet >= after - 1e-9)):
            part = quiet = 0.0
            new = guest(-1) if line < rule['line'] else None
            if new:
                here.append(new)
        # 할 일을 맡는다. 같은 순간이면 내가 먼저다
        waiting = sorted((g for g in here if g.state == 'wait'), key=lambda g: g.at)
        bar = sorted((g for g in here if g.state == 'bar'), key=lambda g: g.at)
        if me is None:
            can = any(all(stock[i] >= n for i, n in G['menu'][m].items()) for m in menus)
            price = sum(G['items'][i][0] for i in open_items) * G['slicesPerChunk'] * G['chunkPriceRate']
            if bar and (len(bar) >= (HELP_AT if waiters else CARRY) or (not waiting and not waiters)):
                for g in bar[:CARRY]:
                    g.state = 'carry'
                me, bar = (t + SERVE[0] + SERVE[1] * len(bar[:CARRY]), 'serve', bar[:CARRY]), bar[CARRY:]
            elif waiting:
                g = waiting.pop(0)
                g.state, me = 'mine', (t + g.seconds, 'make', g)
            elif not can and opened and purse + out['money'] - out['spent'] >= price:
                out['spent'] += price
                me = (t + TRIP + len(open_items) * G['sliceSeconds'], 'away', None)
        at_counter = me is None or me[1] == 'make'
        for s in staff:
            if s[0] is None and s[1] == 'serve' and bar:
                g = bar.pop(0)
                g.state, s[0] = 'carry', (t + G['staff']['carrySeconds'][s[2] - 1], g)
            elif s[0] is None and s[1] == 'cook':
                g = next((g for g in waiting if not (at_counter and g.table < 0)), None)
                if g:
                    waiting.remove(g)
                    g.state, s[0] = 'cook', (t + G['staff']['cookSeconds'][s[2] - 1], g)
        if not opened and not here:
            return out
        # 다음 일이 생기는 때로 건너뛴다
        gap = G['takeoutSeconds'] * (1 if cooks else G['aloneTakeoutRate'])
        if any(a <= t < b for a, b in G['busy']):
            gap *= G['busyTakeoutSeconds'] / G['takeoutSeconds']
        blocked = any(g.state in ('wait', 'mine') for g in here)
        ends = [s[0][0] for s in staff if s[0]] + [g.at if g.state in ('walk', 'eat') else g.at + G['patienceSeconds'] for g in here if g.state in ('walk', 'eat', 'wait', 'mine')]
        ends += [me[0]] if me else []
        if opened:
            ends += [end] + [x for pair in G['busy'] for x in pair]
            ends += [t + until] if free else []
            ends += [t + (1 - part) * gap] if rule['stream'] else []
            ends += [t + after - quiet] if at_counter and not blocked else []
        step = max(1e-3, min(e for e in ends if e > t + 1e-9) - t)
        if opened:
            out['idle'] += 0 if me else step
            until -= step if free else 0
            part += step / gap if rule['stream'] else 0
        quiet = 0.0 if blocked else quiet + step
        t += step


# ==== 6. 며칠을 산다 =========================================================
def career(seed, hand, staffed, plan, days=DAYS, rule=NEW, early=0, stop=False):
    """staffed: 뽑을 수 있게 되면 바로 뽑는다. early: 문을 이만큼(초) 일찍 닫는다. stop: 다 열리면 그만한다. 새로 열린 메뉴와 주문은 다음 날부터 들어온다고 본다."""
    rng, steps = random.Random(seed), PLANS[plan]
    menus, kinds = [m for s in G['steps'] if s[1] == 0 for m in s[2]], [0]
    rep, purse, step, have, todo, team, used, log = 0, 0.0, 0, set(), list(CARPENTER), [], None, []
    for day in range(1, days + 1):
        bought = []
        if 'tip_jar' not in have and 'widen_1' in have and (day - 1) % 7 in (0, 3) and purse >= G['goods']['tip_jar']['price']:   # 마르타는 월요일과 목요일
            purse -= G['goods']['tip_jar']['price']
            bought.append('tip_jar')
        wide = int(sum(G['goods'][x]['wider'] for x in have))
        if staffed and wide:                                         # 서빙, 조리의 차례로. 더 넓히면 점수가 높은 사람으로 바꾼다
            for n in range(wide * 2):
                job, point = ('serve', 'cook')[n % 2], STAFF_POINT[wide]
                fee = point * G['staff']['feePerPoint']
                if (n >= len(team) or team[n][1] < point) and purse >= fee:
                    purse -= fee
                    team[n:n + 1] = [(job, point)]
                    bought.append(job)
        total = lambda name: sum(G['goods'][x][name] for x in have)
        chunks = sum(used.values()) / G['slicesPerChunk'] if used else 0          # 어제 쓴 만큼 아침에 썬다
        mixes = sum(used[i] for i in MIXED) / G['slicesPerChunk'] if used else 0
        start = WAKE + chunks * G['sliceSeconds'] + mixes * MIX_SECONDS[hand] + (FIRST_DAY if day == 1 else 0)
        end = WHOLE_DAY - NIGHT - TRIP - early
        first = G['firstSlices'] + G['firstChunks'] * G['slicesPerChunk']         # 첫날은 가진 것이 떨어지면 마을에 다녀온다
        stock = dict.fromkeys(G['items'], first if day == 1 else 10 ** 6)
        r = trade(rng, hand, start, end, int(G['firstTables'] + total('tables')), menus, kinds, stock, purse, G['maxTip'] + total('tip'), total('rep'),
                  [p for j, p in team if j == 'serve'], [p for j, p in team if j == 'cook'], rule)
        used = r['used']
        cost = sum(G['items'][i][0] * n for i, n in used.items()) * G['chunkPriceRate']
        wages = int((end - start) * G['minutesPerSecond'] / 60) * sum(p for _, p in team) * G['staff']['hourlyPerPoint']
        purse = max(0.0, purse + r['money'] - cost - wages)
        have |= set(bought) & set(G['goods'])
        opened, before = [], rep
        rep += r['rep']
        while step < len(steps) and rep >= steps[step]:
            _, _, new, kind = LATER[step]
            menus, kinds = menus + new, kinds if new else kinds + [kind]
            opened.append((step, (day - 1) * WHOLE_DAY + start + (steps[step] - before) / r['rep'] * (end - start)))
            step += 1
        full = not staffed and r['lost'] > ENOUGH and todo and todo[0].startswith('table')
        if todo and not full and purse >= G['goods'][todo[0]]['price']:           # 저녁에 목수에게 하나. 내일부터 쓴다
            purse -= G['goods'][todo[0]]['price']
            have.add(todo[0])
            bought.append(todo.pop(0))
        log.append(dict(day=day, rep=r['rep'], total=rep, money=r['money'], net=r['money'] - cost - wages, wages=wages, seated=r['seated'], takeout=r['takeout'], lost=r['lost'],
                        idle=r['idle'] / (end - start), opened=opened, bought=bought, purse=purse, team=len(team), start=start, left=len(todo)))
        if stop and step == len(steps):
            break
    return log


# 사용자의 저장: 6일째 16시(번 돈 9479)에서 8일째 23시 51분(번 돈 30630)까지 쌓은 평판 1646 (레시피와_칸_제안.md 3장). 옛 규칙과 옛 메뉴 10개로 견준다.
def real_days(seed, hand, staffed, mended):
    rng, out = random.Random(seed), [0, 0]
    menus = [m for s in G['steps'][:16] for m in s[2]]   # 로스트비프까지
    for begin, end in ((300, 555), (105, 555), (105, 460)):
        r = trade(rng, hand, begin, end, 6, menus, [k for k, n in G['weight'].items() if n], dict.fromkeys(G['items'], 10 ** 6), 0, 1.4, .4 if mended else 0,
                  [4, 4] if staffed else [], [4, 4] if staffed else [], OLD)
        out[0] += r['rep']
        out[1] += r['money']
    return out


# ==== 7. 보여 주기 ===========================================================
def mean(values): return sum(values) / len(values)
def mid(values): return sorted(values)[len(values) // 2]


COLUMNS = [(h, s) for s in (False, True) for h in HANDS]
NAME = {(h, s): f"{h}, {'직원 있음' if s else '혼자'}" for h, s in COLUMNS}


def main():
    with ProcessPoolExecutor(6) as pool:
        print('## 1. 옛 규칙으로 돌려 실제 저장과 견주기: 평판 1646, 번 돈 21151')
        for h in ('보통', '빠름'):
            for s, m in ((False, True), (True, True)):
                rows = list(pool.map(partial(real_days, hand=h, staffed=s, mended=m), range(RUNS)))
                print(f"  {NAME[h, s]}, 고친 가게: 평판 {mean([r[0] for r in rows]):.0f}, 번 돈 {mean([r[1] for r in rows]):.0f}")
        jobs = {(p, c): [pool.submit(career, n, c[0], c[1], p) for n in range(RUNS)] for p in PLANS for c in COLUMNS}
        old = {c: [pool.submit(career, n, c[0], c[1], NOW, 14, OLD) for n in range(RUNS)] for c in COLUMNS}
        less = {(p, c, e): [pool.submit(career, n, c[0], c[1], p, early=e, stop=True) for n in range(RUNS)] for p in PLANS for c in COLUMNS if c[1] for e in (45, 90)}
        less = {k: [f.result() for f in v] for k, v in less.items()}
        runs = {k: [f.result() for f in v] for k, v in jobs.items()}
        old = {k: [f.result() for f in v] for k, v in old.items()}

    print('\n## 2. 하루에 쌓이는 평판과 돈 (지금 숫자)')
    for c in COLUMNS:
        print(f'  [{NAME[c]}]')
        for d in (1, 2, 3, 5, 8, 12, 16, 20):
            rows = [run[d - 1] for run in runs[NOW, c]]
            m = lambda k: mean([r[k] for r in rows])
            was = f", 옛 규칙의 {m('rep') / mean([run[d - 1]['rep'] for run in old[c]]):.2f}배" if d <= 14 else ''
            print(f"    {d:2}일: 평판 {m('rep'):5.0f} (합 {m('total'):6.0f}{was}), 번 돈 {m('money'):6.0f}, 재료와 시급을 뺀 돈 {m('net'):6.0f}, 앉은 손님 {m('seated'):3.0f}, 포장 {m('takeout'):3.0f}, 놓침 {m('lost'):4.1f}, 빈손 {m('idle'):.0%}, 직원 {m('team'):.0f}, 문 여는 초 {m('start'):.0f}")
        done = mid([next((r['day'] for r in run if not r['left']), 99) for run in runs[NOW, c]])
        print(f"    목수의 물건을 다 산 날: {done if done < 99 else '다 사지 않음'}")

    for p, steps in PLANS.items():
        print(f'\n## 3. {p}: 단계가 열리는 날 (* 새 주문)')
        print('| 단계 | 평판 | ' + ' | '.join(NAME[c] for c in COLUMNS) + ' |')
        for n, rep in enumerate(steps):
            when = [mid([next((r['day'] for r in run for k, _ in r['opened'] if k == n), 99) for run in runs[p, c]]) for c in COLUMNS]
            print(f'| {KO[LATER[n][0]]} | {rep:,} | ' + ' | '.join(str(d) if d < 99 else f'{DAYS}+' for d in when) + ' |')
        end_of = lambda run: next((r['day'] for r in run if any(k == len(steps) - 1 for k, _ in r['opened'])), None)
        def show(title, of): print(f'| {title} | | ' + ' | '.join(str(of([x[:end_of(x) or DAYS] for x in runs[p, c]])) for c in COLUMNS) + ' |')
        ends = {c: mid([x[(end_of(x) or DAYS) - 1]['opened'][-1][1] / 60 if end_of(x) else 9999 for x in runs[p, c]]) for c in COLUMNS}
        print('| 다 열리는 때(실제 분) | | ' + ' | '.join(f'{ends[c]:.0f}' if ends[c] < 9999 else '-' for c in COLUMNS) + ' |')
        show('둘 이상 열린 날', lambda R: f"{mean([sum(len(r['opened']) > 1 for r in x) for x in R]):.1f}")
        show('아무것도 안 열린 날', lambda R: f"{mean([sum(not r['opened'] for r in x) for x in R]):.1f}")
        show('열린 것도 산 것도 없는 날', lambda R: f"{mean([sum(not r['opened'] and not r['bought'] for r in x) for x in R]):.1f}")
        show('안 열린 날이 가장 길게 이어진 것', lambda R: mid([max((b - a - 1 for a, b in zip(D, D[1:])), default=0) for x in R for D in [[0] + [r['day'] for r in x if r['opened']]]]))
        show('다 열린 날 남은 돈(실버)', lambda R: f"{mean([x[-1]['purse'] for x in R]) / 100:.0f}")
        print(f"  문을 한 시간 반(실제 45초), 세 시간(90초) 일찍 닫으면 다 열리는 날: " + ' / '.join(
            f"{NAME[c]} {', '.join(str(mid([end_of(x) or 99 for x in less[p, c, e]])) for e in (45, 90))}" for c in COLUMNS if c[1]))

    print('\n## 4. 혼자 할 때 탁자의 수와 하루 평판 (다 열리고 고친 가게)')
    menus, kinds = list(G['menu']), [k for k, n in G['weight'].items() if n]
    for h in HANDS:
        rows = [[trade(random.Random(n), h, 80, 510, t, menus, kinds, dict.fromkeys(G['items'], 10 ** 6), 0, .5, .4) for n in range(RUNS)] for t in range(2, 7)]
        print(f'  {h}: ' + ', '.join(f"{t}개 {mean([r['rep'] for r in R]):.0f}(놓침 {mean([r['lost'] for r in R]):.0f})" for t, R in enumerate(rows, 2)))


if __name__ == '__main__':
    main()
