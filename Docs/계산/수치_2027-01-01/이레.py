# 첫 이레의 돈과 평판을 세는 모의 계산. 실제 플레이가 아니라 어림이다. (Docs/수치_제안_2027-01-01.md)
# 실행(1분 안): & "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" -X utf8 Docs/계산/수치_2027-01-01/이레.py
#
# 에셋 읽기와 주문 만들기는 Docs/UI/만들기/해금속도_계산.py의 것을 그대로 쓴다.
# 여기서 새로 센 것: 재료를 덩어리로 사고 써는 것, 영업 중에 떨어지는 것, 드는 개수, 스킬, 메뉴 팁, 쓰레기, 직원의 숙련도, 늦춘 걸음, 성에 가는 날.
import copy, importlib.util, random, re, sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
spec = importlib.util.spec_from_file_location('old', ROOT / 'Docs/UI/만들기/해금속도_계산.py')
old = importlib.util.module_from_spec(spec)
spec.loader.exec_module(old)
DATA, read, number, numbers, KO = old.DATA, old.read, old.number, old.numbers, old.KO

# ==== 어림한 것 (재어 본 값이 아니다) ========================================
HANDS = {'느림': 9.0, '보통': 6.0, '빠름': 3.0}   # 16키짜리 샌드위치 하나의 초 (읽는 시간까지). 사용자의 기록은 초당 2.0~2.8타라 '보통'에 가깝다
MISS = {'느림': .06, '보통': .03, '빠름': .03}     # 키 하나를 틀릴 확률
WALK_TABLE, WALK_LINE = 5.0, 3.1                   # 손님이 걷는 초. 전의 4와 2.5를 걸음 3.6m/초로
GRAB, ROUND, MORE = .6, 4.4, .8                    # 내가 나르기: 집는 초, 바를 돌아 탁자까지 다녀오는 초(21m, 4.8m/초), 하나 더 들 때마다
TO_BOARD, TRIP = 2.5, 35.0                         # 도마에 다녀오는 초, 마을에 다녀오는 초(사는 시간까지)
WAKE, FIRST_DAY, LAST = 15.0, 60.0, 75.0           # 아침에 움직이는 초, 첫날 헤매는 초, 문 닫고 마지막 손님이 나갈 때까지
MIX_SECONDS = {'느림': 6.0, '보통': 4.0, '빠름': 2.5}
EMPTY = 6                                          # 쓸 수 있는 장이 이만큼도 안 되면 썰거나 사러 간다
DT, DAY, RUNS, DAYS = .25, 630.0, 16, 7
SKILL_ORDER = ['carry', 'carry', 'tip', 'patience', 'fame', 'welcome', 'tip', 'extra_slices', 'fame', 'prep', 'welcome', 'takeout', 'shopping', 'walk', 'tip', 'patience'] + ['fame', 'welcome'] * 5
CARPENTER = ['table_3', 'repair_floor', 'repair_wall', 'widen_1', 'table_4', 'table_5', 'widen_2', 'table_6']   # 씬의 차례. 하루에 하나
MIX = {'EggMayo': ('Mayo', 10), 'Tuna': ('Mayo', 10), 'HoneyMustard': ('Mayo', 10)}
LEVEL_AT, CARRY_LIMITS = (0, 40, 120, 240, 400), (1, 2, 2, 3, 3)   # ShopStaffRules.cs의 기본값. 에셋에 아직 안 적혀 있다
COOK_FASTER, RAISE = .08, .1


ASSETS = copy.deepcopy(old.G)   # 에셋의 숫자. Shop이 old.G를 바꿔 끼우므로 처음 것을 따로 둔다


def load():
    g = copy.deepcopy(ASSETS)
    rules, skills = read(DATA / 'Lunch/LunchRules.asset'), read(DATA / 'Lunch/ShopSkillRules.asset')
    g.update(arriveSpread=number(rules, 'arriveSpread'), eatSpread=number(rules, 'eatSpread'), tipPerMenu=.02, maxMenuTip=.2, start=1)   # 메뉴 팁은 LunchRules.cs의 기본값
    for name in ('tipPerMenu', 'maxMenuTip'):
        if re.search(rf'^  {name}:', rules, re.M):
            g[name] = number(rules, name)
    g['skills'] = {part.split('\n')[0]: [float(x) for x in re.findall(r'^    - (\S+)$', part, re.M)] for part in re.split(r'\n  - id: ', skills)[1:]}
    g['at'] = {part.split('\n')[0]: float(m.group(1)) if (m := re.search(r'atStart: (\S+)', part)) else 0 for part in re.split(r'\n  - id: ', skills)[1:]}
    g['at']['carry'] = 1
    g['serveAt'] = 2       # 혼자일 때 바에 이만큼 쌓이면 기다리는 손님이 있어도 나른다 (어림)
    g['jar'] = 1           # 마르타의 항아리를 사나
    g['spare'] = 1         # 내일의 재료값을 남기고 사나. 0이면 있는 대로 쓴다
    g['slots'] = (1, 1, 2)   # ShopStaffRules.cs의 기본값. 가게 크기마다의 서빙 직원. 조리 직원은 작은 가게에만 없다(jobs)
    g['jobs'] = (('serve',), ('serve', 'cook'), ('serve', 'cook'))
    g['castle'] = 0        # 셋째 날 성에 가서 이기면 1
    g['aDay'] = 1          # 목수가 하루에 파는 수
    g['order'] = SKILL_ORDER
    g['shop'] = CARPENTER
    return g


class Guest:
    __slots__ = 'table state at amounts pay seconds right keys eat made'.split()


class Shop:
    """한 사람의 이레"""
    def __init__(s, seed, hand, G):
        s.rng, s.hand, s.G = random.Random(seed), hand, G
        old.G = G                                         # make_order가 읽는다
        s.rep, s.money, s.owned, s.todo, s.team, s.levels = 0, 0.0, [], list(G['shop']), [], dict.fromkeys(G['skills'], 0)
        s.chunks, s.slices, s.log, s.best = {}, {}, [], 0
        for i in s.items():
            s.chunks[i], s.slices[i] = G['firstChunks'], G['firstSlices']

    def menus(s): return [m for x in s.G['steps'] if x[1] <= s.rep for m in x[2]]
    def items(s):
        used = {i for m in s.menus() for i in s.G['menu'][m]}
        return sorted(used | {MIX[i][0] for i in used if i in MIX})
    def skill(s, k): return s.G['at'][k] if not s.levels[k] else s.G['skills'][k][s.levels[k] - 1]
    def price(s, i): return max(1, round(s.G['items'][i][0] * s.G['slicesPerChunk'] * s.G['chunkPriceRate'] * (1 - s.skill('shopping'))))
    def has(s, name): return sum(s.G['goods'][x][name] for x in s.owned)
    def raise_skills(s):
        """연 단계만큼 받은 포인트로, 적힌 차례대로 아직 안 올린 첫 것을 올린다"""
        points = sum(0 < x[1] <= s.rep for x in s.G['steps']) - sum(s.levels.values())
        seen = dict.fromkeys(s.levels, 0)
        for k in s.G['order']:
            seen[k] += 1
            if points > 0 and s.levels[k] < min(seen[k], len(s.G['skills'][k])):
                s.levels[k] += 1
                points -= 1

    # 살 것: 재료마다 want장이 되게. 싼 것이 아니라 어제 많이 쓴 것부터. 쓴 돈을 돌려준다
    def buy(s, want, keep=0):
        spent, short = 0, 0
        need = sorted(s.items(), key=lambda i: -want.get(i, 0) / (1 + s.total(i)))
        for i in need:
            while s.total(i) < want.get(i, 0):
                if s.money - s.price(i) < keep:
                    short += 1
                    break
                s.money -= s.price(i); spent += s.price(i); s.chunks[i] = s.chunks.get(i, 0) + 1
        return spent, short
    def per(s): return s.G['slicesPerChunk'] + s.skill('extra_slices')
    def total(s, i): return s.slices.get(i, 0) + s.chunks.get(i, 0) * s.per()
    def slice_one(s, i):
        """덩어리 하나를 썬다. 걸리는 초"""
        s.chunks[i] -= 1
        s.slices[i] = s.slices.get(i, 0) + int(s.per())
        if i in MIX:
            s.slices[MIX[i][0]] = max(0, s.slices.get(MIX[i][0], 0) - MIX[i][1])
        return (s.G['sliceSeconds'] + (MIX_SECONDS[s.hand] if i in MIX else 0)) * (1 - s.skill('prep'))

    def day(s, n):
        G, rng = s.G, s.rng
        row = dict(day=n, bought=[], short=0, cost=0, fee=0, goods=0, castle=0)
        rep0, steps0 = s.rep, sum(x[1] <= s.rep for x in G['steps'])
        used = s.log[-1]['used'] if s.log else {}
        t = WAKE
        # 아침: 사고, 뽑고, 썬다
        in_use = list(s.owned)
        want = {i: max(G['slicesPerChunk'] * .5, used.get(i, 0) * 1.25) for i in s.items()}
        if n > 1:
            t += TRIP
            row['cost'], row['short'] = s.buy(want)
            if (n - 1) % 7 in (0, 3) and G['jar'] and 'tip_jar' not in s.owned and s.money >= G['goods']['tip_jar']['price']:   # 마르타: 월, 목
                s.money -= G['goods']['tip_jar']['price']; row['goods'] += G['goods']['tip_jar']['price']
                s.owned.append('tip_jar'); row['bought'].append('tip_jar')
        else:
            t += FIRST_DAY
        if n == 3 and G['castle']:                       # 하루를 다 쓴다. 저녁에 돌아와 목수에게 들를 수 있다
            row['castle'] = round(1.5 * s.best) if G['castle'] == 1 else 500
            s.money += row['castle']
            row.update(money=0, tips=0, seated=0, takeout=0, lost=0, bread=0, idle=0, wait=0, wages=0, used=used, away=0, out=None, start=0, teamsize=0, menutip=0, mid=0)
        else:
            if n > 1:
                for i in sorted(s.items(), key=lambda i: i in MIX):   # 마요네즈부터
                    while s.chunks.get(i, 0) and s.slices.get(i, 0) < want[i]:
                        t += s.slice_one(i)
            else:
                t += s.slice_one('Ham') + s.slice_one('Lettuce')     # 첫날의 할 일: 고기 하나, 야채 하나
            row.update(s.trade(t, list(s.team), in_use, n))
            s.best = max(s.best, row['money'])
        # 저녁: 목수에게 하나. 내일의 재료값은 남긴다
        keep = sum(max(0, row['used'].get(i, 0) * 1.25 - s.total(i)) / s.per() * s.price(i) for i in s.items())
        for _ in range(G['aDay']):
            if s.todo and s.money - keep * G['spare'] >= G['goods'][s.todo[0]]['price']:
                cost = G['goods'][s.todo[0]]['price']
                s.money -= cost; row['goods'] += cost
                s.owned.append(s.todo.pop(0)); row['bought'].append(s.owned[-1])
        # 직원: 지금 가게의 크기에 자리가 있으면 뽑는다. 내일부터 일한다
        wide = int(sum(G['goods'][x]['wider'] for x in in_use))
        slots, point = G['slots'][wide], (2, 2, 3.5)[wide]
        for job in ('serve', 'cook') * slots:
            fee = int(point + .5) * G['staff']['feePerPoint']
            if sum(w['job'] == job for w in s.team) < slots and s.money - keep * G['spare'] >= fee and job in G['jobs'][wide]:
                s.money -= fee
                row['fee'] += fee
                row['bought'].append(job)
                s.team.append(dict(job=job, point=point, exp=0))
        row.update(rep=s.rep - rep0, total=s.rep, opened=[x[0] for x in G['steps'][steps0:] if x[1] <= s.rep], purse=s.money)
        s.log.append(row)

    # 영업: 작은 걸음(DT)으로 시간을 보낸다. GuestQueue, LunchOrders, LunchRun, StaffCook, StaffServer의 규칙을 옮겼다
    def trade(s, t, team, in_use, n):
        G, rng = s.G, s.rng
        good = lambda name: sum(G['goods'][x][name] for x in in_use)
        tables, shop_tip, shop_rep = int(G['firstTables'] + good('tables')), good('tip'), good('rep')
        kinds, bag = [x[3] for x in G['steps'] if x[1] <= s.rep and not x[2]] or [0], []
        for w in team:
            w['busy'], w['what'] = 0, None
        cooks, waiters = [w for w in team if w['job'] == 'cook'], [w for w in team if w['job'] == 'serve']
        out = dict(money=0, tips=0, seated=0, takeout=0, lost=0, bread=0, idle=0, wait=0, wages=0, used={}, away=0, out=None, start=t, teamsize=len(team), menutip=0, mid=0, cost2=0, lostout=0)
        held, here, litter, until, part, quiet = {}, [], 0, 0.0, 0.0, 0.0
        me, left, what, load, serving, hours, start = None, 0.0, None, [], False, 0, t
        end, after = DAY - LAST, G['staff']['takeoutAfter'] if team else G['takeoutAfter']
        free_of = lambda i: s.slices.get(i, 0) - held.get(i, 0)
        level = lambda w: sum(w['exp'] >= x for x in LEVEL_AT)
        ready_menus, steps, count = 0, 0, 0

        def order(table):
            nonlocal bag
            if not bag:
                bag = [k for k in kinds for _ in range(G['weight'][k])]
                rng.shuffle(bag)
            first = bag.pop()
            g = Guest()
            g.table, g.state, g.at, g.amounts, g.right, g.made = table, 'walk', t + (WALK_LINE if table < 0 else WALK_TABLE), None, 1.0, False
            menus, have = s.menus(), [i for i in s.items() if free_of(i) > 0]
            can = [m for m in menus if all(free_of(i) >= a for i, a in G['menu'][m].items())]
            rest = [k for k in kinds if k != first]
            rng.shuffle(rest)
            for kind in [first] + rest:
                made = None
                for _ in range(6):
                    made = old.make_order(kind, can if kind < 4 else menus, have, rng) if can or kind >= 4 else None
                    if made and all(free_of(i) >= a for i, a in made[0].items()): break
                    made = None
                if made:
                    g.amounts, g.pay = made[0], round(made[1] * (G['takeoutRate'] * (1 + s.skill('takeout')) if table < 0 else 1))
                    g.keys = sum(g.amounts.values())
                    g.seconds = old.READ + g.keys * (HANDS[s.hand] - old.READ) / 16 * old.KIND_SLOW[kind]
                    for i, a in g.amounts.items(): held[i] = held.get(i, 0) + a
                    return g
            out['out'] = out['out'] or t
            return g if table >= 0 else None

        def release(g, use):
            for i, a in g.amounts.items():
                held[i] -= a
                if use:
                    s.slices[i] -= a
                    out['used'][i] = out['used'].get(i, 0) + a

        def serve(g, extra=0.0):
            if g.amounts is None:
                out['bread'] += 1; got = G['breadPrice']
            else:
                paid, sits = round(g.pay * g.right), g.table >= 0
                menu_tip = min(G['maxMenuTip'], G['tipPerMenu'] * ready_menus)
                rate = max(0, G['maxTip'] + shop_tip + menu_tip + s.skill('tip') + extra - min(.1, .02 * litter))
                tip = round(paid * rate * max(0, 1 - (t - g.at) / (G['patienceSeconds'] + s.skill('patience')))) if sits else 0
                out['tips'] += tip; out['menutip'] += round(tip * menu_tip / rate) if rate else 0
                got = paid + tip
                s.rep += round(G['reputationPerSandwich'] * g.right * (1 if sits else G['takeoutRate']) * (1 + shop_rep + s.skill('fame')) + 1e-7)
                out['seated' if sits else 'takeout'] += 1
                s.raise_skills()
            out['money'] += got; s.money += got
            g.state, g.at = 'eat', t + (g.eat if g.table >= 0 else G['pickUpSeconds'])

        def finish(g, right):
            release(g, True)
            g.right = right
            if g.table < 0: serve(g)
            else: g.state = 'bar'

        busy_times, wage = G['busy'], lambda w: round(int(w['point'] + .5) * G['staff']['hourlyPerPoint'] * (1 + RAISE * (level(w) - 1)))
        while t < end or here:
            opened = t < end
            t += DT; count += 1
            if count % 20 == 1:
                ready_menus = sum(all(s.slices.get(i, 0) >= a for i, a in G['menu'][m].items()) for m in s.menus())
            if opened and team and int((t - start) * G['minutesPerSecond'] / 60) > hours:
                hours += 1
                for w in team:
                    paid = min(s.money, wage(w)); s.money -= paid; out['wages'] += paid
            # 손님
            patience = G['patienceSeconds'] + s.skill('patience')
            gone = []
            for g in here:
                if g.state == 'walk' and g.at <= t: g.state = 'wait' if g.amounts else 'bar'
                elif g.state in ('wait', 'mine') and t - g.at >= patience:
                    out['lost'] += 1; out['lostout'] += g.table < 0; release(g, False); gone.append(g)
                    if me is g: me = None
                elif g.state == 'eat' and g.at <= t and all(x.state == 'eat' and x.at <= t for x in here if x.table == g.table or x is g) | (g.table < 0): gone.append(g)
            for g in gone:
                if g.state == 'eat' and g.table >= 0 and litter < 8 and rng.random() < (.3 if any(a <= t < b for a, b in busy_times) else .6): litter += 1
            if gone: here = [g for g in here if g not in gone]
            at_counter, rate = what in (None, 'make'), 1 + s.skill('welcome')
            if opened:
                taken = {g.table for g in here}
                free = [x for x in range(tables) if x not in taken]
                if free:
                    until -= DT * rate
                    if until <= 0:
                        table, eat = rng.choice(free), rng.uniform(G['eatSeconds'] - G['eatSpread'], G['eatSeconds'] + G['eatSpread'])
                        for _ in range(2 if rng.random() < G['pairChance'] else 1):
                            g = order(table); g.eat = eat; here.append(g)
                        until = rng.uniform(G['arriveSeconds'] - G['arriveSpread'], G['arriveSeconds'] + G['arriveSpread'])
                is_busy = any(a <= t < b for a, b in busy_times)
                gap = (G['busyTakeoutSeconds'] if is_busy else G['takeoutSeconds']) * (1 if cooks else G['aloneTakeoutRate'])
                quiet = 0 if any(g.state in ('wait', 'mine') for g in here) else quiet + DT
                part += DT * rate / gap
                if part >= 1 or at_counter and quiet >= after:
                    part = quiet = 0
                    if sum(g.table < 0 for g in here) < 3:
                        g = order(-1)
                        if g: here.append(g)
            waiting = sorted((g for g in here if g.state == 'wait'), key=lambda g: g.at)
            bar = sorted((g for g in here if g.state == 'bar'), key=lambda g: g.at)
            # 나
            if what:
                left -= DT
                if what == 'make' and me is None: what = None      # 만들던 손님이 떠났다
                elif left <= 0:
                    if what == 'make':
                        finish(me, max(0, 1 - sum(rng.random() < MISS[s.hand] for _ in range(me.keys)) / me.keys)); me = None
                    elif what == 'serve':
                        for g in load: serve(g)
                        load = []
                    elif what == 'trip': pass
                    what = None
            if what is None:
                items = s.items()
                low = [i for i in items if free_of(i) < EMPTY]
                can_mix = lambda i: i not in MIX or free_of(MIX[i][0]) >= MIX[i][1]
                can_cut = [i for i in low if s.chunks.get(i, 0) and can_mix(i)]
                limit = int(s.skill('carry'))
                serving = bar and (serving or len(bar) >= (4 if waiters else G['serveAt']) or not waiting and not waiters)
                starving = len(low) >= 1 and not waiting
                if serving:
                    load, bar = bar[:limit], bar[limit:]
                    for g in load: g.state = 'carry'
                    what, left = 'serve', GRAB + ROUND / (1 + s.skill('walk')) + MORE * (len(load) - 1)
                elif opened and can_cut and (starving or any(free_of(i) <= 0 for i in can_cut)):
                    cut = [i for i in items if s.slices.get(i, 0) <= 20 and s.chunks.get(i, 0)]    # Space: 모자란 것을 함께
                    what, left = 'cut', TO_BOARD + sum(s.slice_one(i) for i in cut if can_mix(i)); out['away'] += left
                elif waiting:
                    me = waiting.pop(0); me.state = 'mine'; what, left = 'make', me.seconds
                elif opened and end - t > 100 and low and s.money >= min(s.price(i) for i in low) and not can_cut:
                    spent, short = s.buy({i: 50 if s.total(i) < 30 else 0 for i in items}); out['cost2'] += spent; out['mid'] += 1
                    what, left = 'trip', TRIP; out['away'] += TRIP
            if opened and what is None: out['idle'] += DT
            # 직원
            for w in team:
                w['busy'] -= DT
                if w['busy'] > 0: continue
                if w['what'] is not None:
                    if w['job'] == 'cook':
                        g = w['what'][0]
                        hit = G['staff']['hitRates'][int(w['point'] + .5) - 1]
                        finish(g, 1 - sum(rng.random() >= hit for _ in range(min(4, len(g.amounts)))) / g.keys); w['exp'] += 2
                    else:
                        for g in w['what']:
                            if g == 'litter': litter = max(0, litter - 1)
                            else: serve(g, G['staff']['tips'][int(w['point'] + .5) - 1])
                            w['exp'] += 1
                    w['what'] = None
                if w['job'] == 'serve':
                    bar = sorted((g for g in here if g.state == 'bar'), key=lambda g: g.at)
                    take = bar[:CARRY_LIMITS[level(w) - 1]]
                    if take:
                        for g in take: g.state = 'carry'
                        w['what'], w['busy'] = take, G['staff']['carrySeconds'][int(w['point'] + .5) - 1] + MORE * (len(take) - 1)
                    elif litter: w['what'], w['busy'] = ['litter'], 5.0
                else:
                    g = next((g for g in sorted((g for g in here if g.state == 'wait'), key=lambda g: g.at) if not (what in (None, 'make') and g.table < 0)), None)
                    if g:
                        g.state = 'cook'; w['what'], w['busy'] = [g], G['staff']['cookSeconds'][int(w['point'] + .5) - 1] / (1 + COOK_FASTER * (level(w) - 1))
            if t > DAY + 120: break
        out['idle'] /= max(1, end - start)
        return out


def live(seed, hand, change=None, days=DAYS):
    G = load()
    if change:
        change = dict(change)
        for k, v in change.pop('goods', {}).items(): G['goods'][k].update(v)
        for k, v in change.pop('staff', {}).items(): G['staff'][k] = v
        for k, v in change.pop('skills', {}).items(): G['skills'][k] = v
        reps = change.pop('steps', None)
        if reps: G['steps'] = [(a, reps.get(a, b), c, d) for a, b, c, d in G['steps']]
        G.update(change)
    s = Shop(seed, hand, G)
    for n in range(1, days + 1): s.day(n)
    return s.log


def mean(v): v = list(v); return sum(v) / len(v)


def table(pool, title, change=None, days=DAYS, hands=HANDS):
    jobs = {h: [pool.submit(live, n, h, change, days) for n in range(RUNS)] for h in hands}
    print(f'\n## {title}')
    result = {}
    for h in hands:
        runs = result[h] = [f.result() for f in jobs[h]]
        print(f'[{h}] 날 | 번 돈 (팁, 그중 메뉴 팁) | 재료 | 시급 | 계약금 | 물건 | 남은 돈 | 평판 (합) | 앉음 포장 놓침 빵 | 빈손 | 비운 초, 마을 | 떨어진 때 | 열린 것 | 산 것')
        for d in range(days):
            R = [x[d] for x in runs]; m = lambda k: mean(r.get(k, 0) or 0 for r in R)
            outs = sorted(r['out'] for r in R if r['out'])
            clock = lambda x: f'{int((360 + x * 2) // 60)}시({len(outs)}/{RUNS})'
            often = lambda k: ' '.join(f'{KO.get(x, x)}{"" if c == RUNS else f"({c})"}' for x, c in sorted(((x, sum(x in r[k] for r in R)) for x in {x for r in R for x in r[k]}), key=lambda p: -p[1]))
            print(f"  {d + 1} | {m('money') + m('castle'):6.0f} ({m('tips'):5.0f}, {m('menutip'):4.0f}) | {m('cost') + m('cost2'):5.0f} | {m('wages'):4.0f} | {m('fee'):4.0f} | {m('goods'):5.0f} | {m('purse'):6.0f} | {m('rep'):4.0f} ({m('total'):5.0f}) | {m('seated'):3.0f} {m('takeout'):3.0f} {m('lost'):4.1f}(포장 {m('lostout'):.1f}) {m('bread'):4.1f} | {m('idle'):4.0%} | {m('away'):4.0f}, {m('mid'):.1f} | {clock(outs[len(outs) // 2]) if outs else '-'} | {often('opened')} | {often('bought')} | 못 산 재료 {m('short'):.1f}")
    return result


# ==== 견줄 묶음. 이름을 골라 돌린다: 이레.py 게임 '바꾸기 전' (이름이 없으면 앞의 일곱) =====
STEPS = dict(spicy_tuna=450, extra=650, turkey_avocado=1100, picture=1600, chicken=2350, burst=3150, roast_beef=4000, thick=4800)
NUMBERS = dict(patienceSeconds=50, steps=STEPS, slots=(0, 1, 2))   # 2027-01-01에 게임에 넣었다
BEFORE = dict(patienceSeconds=40, slots=(0, 1, 2), steps=dict(spicy_tuna=600, extra=1100, turkey_avocado=1650, picture=2350, chicken=3200, burst=3850, roast_beef=4500, thick=5200))   # 넣기 전
PLANS = {
    '게임': {},   # 에셋에 적힌 그대로
    '바꾸기 전': BEFORE,
    '바꾸기 전, 셋째 날 성에 가서 이김': dict(BEFORE, castle=1),
    '추천': NUMBERS,
    '추천 + 작은 가게에도 서빙 직원 하나': dict(NUMBERS, slots=(1, 1, 2)),
    '추천 + 한가하면 3초 뒤 포장': dict(NUMBERS, takeoutAfter=3),
    '추천 + 목수가 하루에 둘': dict(NUMBERS, aDay=2),
}

MAIN = list(PLANS)
PLANS |= {
    '인내심 45': dict(NUMBERS, patienceSeconds=45),
    '인내심 60': dict(NUMBERS, patienceSeconds=60),
    '항아리 안 삼': dict(BEFORE, jar=0),
    '항아리 30실버': dict(BEFORE, goods={'tip_jar': {'price': 3000}}),
    '하나 쌓이면 나름': dict(NUMBERS, serveAt=1),
    '셋 쌓이면 나름': dict(NUMBERS, serveAt=3),
    '드는 개수 안 올림': dict(BEFORE, order=[x for x in SKILL_ORDER if x != 'carry']),
}
PLANS |= {f'스킬 {k}': dict(BEFORE, order=['carry', 'carry'] + [k] * 4 + [x for x in SKILL_ORDER if x != k]) for k in ('tip', 'extra_slices', 'prep', 'walk', 'patience', 'shopping', 'fame', 'welcome', 'takeout')}


def main():
    with ProcessPoolExecutor(6) as pool:
        for name in sys.argv[1:] or MAIN:
            table(pool, name, PLANS[name])


if __name__ == '__main__':
    main()
