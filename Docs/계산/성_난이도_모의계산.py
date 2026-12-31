# 영주의 성 네 라운드의 이길 비율과 시간을 어림하는 모의 계산. 실제 플레이가 아니다. (Docs/성_난이도_제안.md)
# 실행(1분 안): & "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" -X utf8 Docs/계산/성_난이도_모의계산.py
#
# 규칙은 WitchHunger, TurtleRace, TicketBug, PlaytestRun을 옮겼다. 며칠째에 무엇이 열리고 얼마를 버는지는 해금속도_계산.py를 그대로 불러 쓴다.
import importlib.util, math, random, re, sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location('unlock', ROOT / 'Docs/UI/만들기/해금속도_계산.py')
shop = importlib.util.module_from_spec(spec)
spec.loader.exec_module(shop)
G = shop.G
PLAN = '다 하루에 하나'      # 게임에 들어간 해금 숫자 (마지막 16,700)

# ==== 1. 성의 수치 후보 (여기를 바꾸고 다시 돌린다) ==========================
FOREST = dict(digest=(.8, .95, .85, 1.0), bug=(0, 0, .6, .3), penalty=(0, 20, 20, 20), hare=.0375, full=1125, limit=90, sleep=30, wrong_only=False)
FIRST = FOREST | dict(digest=(.3, .3, .2, .3), bug=(0, 0, .3, 0), penalty=(0, 10, 10, 10), hare=.022, limit=120, wrong_only=True)
AFTER = FOREST | dict(digest=(.6, .6, .5, .7), hare=.034, wrong_only=True)
SETS = {'숲 그대로': FOREST, '첫 방문용': FIRST, '그 뒤용': AFTER}


def between(a, b):
    """두 묶음의 가운데"""
    mid = lambda x, y: tuple(map(mid, x, y)) if isinstance(x, tuple) else y if isinstance(x, bool) else (x + y) / 2
    return {k: mid(a[k], b[k]) for k in a}


HARD = FOREST | dict(wrong_only=True)
LADDER = {'0 첫 방문용': FIRST, '1 사이': between(FIRST, AFTER), '2 그 뒤용': AFTER, '3 사이': between(AFTER, HARD), '4 숲의 수치': HARD}   # 이길 때마다 한 칸씩 올리는 방법

# ==== 2. 어림한 것 (재어 본 값이 아니면 그렇게 적었다) =======================
HANDS = {'느림': 9.0, '보통': 6.0, '빠름': 3.0}      # 16키짜리 샌드위치 하나의 초. 가게 모의계산과 같다
MISS = {'느림': .04, '보통': .03, '빠름': .02}       # 키 하나를 틀릴 확률. 사용자 기록은 .026
READ = .2                                           # 샌드위치 하나의 초 가운데 주문을 읽고 확정하는 몫 (보통 손 6초 가운데 1.2초). 키 수와 상관없다
FIX = .85                                            # 틀린 것을 알아채고 지울 확률. 아니면 별 하나를 잃는다
LATE = .33                                           # 틀린 뒤 두 개를 더 치고 알아챌 확률. 마지막 것부터 지우는 규칙이면 셋을 지운다
SPREAD, FORM = .20, .08                              # 샌드위치마다, 라운드마다 빠르기의 흔들림. 앞의 것은 사용자 기록, 뒤의 것은 어림
ROUND_SLOW = (1.0, 1.0, 1.10, 1.15)                  # 뒤 라운드에서 느려지는 배수 (12/24와 12/28 기록)
STRANGE = 1.10                                       # 첫 방문이라 낯설어 느려지는 배수. 근거 없는 어림
CHASE = {'느림': 1.2, '보통': .8, '빠름': .5}        # 벌레를 내쫓는 초
HERB = {'느림': (.70, .85), '보통': (.80, .90), '빠름': (.85, .95)}   # 약초를 맞게 고를 확률 (첫 방문, 그 뒤)
KIND_SLOW = {0: 1.0, 2: 1.1, 3: 1.03, 4: 1.07}       # 주문 종류마다 키 하나의 시간. 가게 모의계산과 같다
RATE = {0: 1.0, 2: 1.4, 3: 1.1, 4: 1.0}              # 점수 배수 (PlaytestRules)
WEIGHT = {0: 2, 2: 3, 3: 1, 4: 4}                    # 숲의 주문 묶음에서 열린 종류만 남긴다
DAYS, RUNS, TRIES = (3, 10, 17), 8, 1500


# ==== 3. 주문 ================================================================
def order_of(kind, menus, items, rng):
    """맞게 넣어야 하는 키 수"""
    if kind != 4:
        return sum(shop.make_order(kind, menus, items, rng)[0].values())
    keys = 0
    for zone in 'MV':
        have = sum(G['items'][i][1] == zone for i in items)
        kinds = min(have, rng.randint(4, 7))
        keys += min(kinds * 2, max(kinds, rng.randint(6, 12)))   # KeyPlan: 한 재료는 둘까지
    return keys


class Cook:
    """샌드위치를 이어서 만드는 사람. next()는 (걸린 초, 점수, 지운 수)"""
    def __init__(self, rng, pace, miss, chase, kinds, menus, items, s, r):
        self.rng, self.pace, self.miss, self.chase, self.menus, self.items, self.s, self.r = rng, pace, miss, chase, menus, items, s, r
        self.pool, self.bag, self.made = [k for k in kinds for _ in range(WEIGHT[k])], [], 0

    def next(self):
        rng = self.rng
        if not self.bag:
            self.bag = self.pool[:]
            rng.shuffle(self.bag)
        kind = 0 if self.made < 2 else self.bag.pop()
        self.made += 1
        self.keys = keys = order_of(kind, self.menus, self.items, rng)
        extra = erased = lost = 0
        for _ in range(keys):
            if rng.random() < self.miss:
                if rng.random() < FIX:
                    n = 3 if not self.s['wrong_only'] and rng.random() < LATE else 1
                    erased += n
                    extra += 2 * n
                else:
                    lost += 1
        seconds = (READ * 16 + keys * (1 - READ) + extra) * self.pace * KIND_SLOW[kind] * math.exp(rng.gauss(0, SPREAD))
        seconds += sum(self.chase for _ in 'MV' if rng.random() < self.s['bug'][self.r])
        return seconds, round((keys - lost) * 10 * RATE[kind] * max(0, 4 - lost) / 4), erased


# ==== 4. 라운드 ==============================================================
def digest(points, full):
    f = points / full
    return 16 if f < .5 else 22 if f < .75 else 27


def feed_round(cook, s, r):
    """1~3라운드: 가득 채우면 이긴다. (이겼나, 초, 먹인 수, 까닭)"""
    full, t, points = s['full'], 0.0, s['full'] / 2
    while True:
        seconds, score, erased = cook.next()
        points -= erased * s['penalty'][r]
        left = seconds
        while left > 0:
            step = min(left, .25)
            points -= digest(points, full) * s['digest'][r] * step
            t, left = t + step, left - step
            if points <= 0:
                return False, t, cook.made - 1, '굶음'
            if t >= s['limit']:
                return False, t, cook.made - 1, '시간'
        points += score
        if points >= full:
            return True, t, cook.made, ''


def race_round(cook, s, r, wise):
    """4라운드: 마녀를 재우고 앞선 동물에게 먹인다. 거북이가 7바퀴를 먼저 돌면 이긴다"""
    full, t, points, nap, effect, rng = s['full'], 0.0, s['full'] / 2, 0.0, 1.0, cook.rng
    at, asleep, boost, speed, dt = [0.0, 0.0], [0.0, 0.0], [0.0, 0.0], (s['hare'], .0268), .25   # 0 토끼, 1 거북이
    while True:
        seconds, score, erased = cook.next()
        points -= 0 if nap > 0 else erased * s['penalty'][r]
        left = seconds
        while left > 0:
            t, left = t + dt, left - dt
            if nap > 0:
                nap = max(0.0, nap - dt)
                points = full * (.5 + .5 * nap / s['sleep'])
            else:
                points -= digest(points, full) * effect * s['digest'][r] * dt
                if points <= 0:
                    return False, t, cook.made - 1, '굶음'
            gap = at[1] - at[0]
            if gap > 1:
                asleep[0] = 0.0
            for n, help_ in ((0, min(1.2, max(0, gap * .6))), (1, min(.6, max(0, -gap * .3)))):
                if asleep[n] > 0:
                    asleep[n] -= dt
                else:
                    run = min(boost[n], .233 * dt)
                    boost[n] -= run
                    at[n] += speed[n] * (1 + help_) * dt + run
            if max(at) >= 7:
                return at[1] > at[0], t, cook.made - 1, '' if at[1] > at[0] else '토끼'
        right = rng.random() < wise
        if nap <= 0:
            points, effect = points + score, .3 if right else 1.5
            if points >= full:
                nap, points, effect = s['sleep'], full, 1.0
        else:
            n = 1 if at[1] > at[0] else 0
            if right == (n == 0):          # 진정제: 토끼면 맞고, 거북이면 틀리다
                asleep[n], boost[n] = asleep[n] + score / 10, 0.0
            else:
                asleep[n], boost[n] = 0.0, boost[n] + score / 100 * .35


def one_round(rng, hand, sec16, s, r, first, kinds, menus, items):
    pace = sec16 / 16 * ROUND_SLOW[r] * (STRANGE if first else 1) * math.exp(rng.gauss(0, FORM))
    cook = Cook(rng, pace, MISS[hand], CHASE[hand], kinds, menus, items, s, r)
    return race_round(cook, s, r, HERB[hand][0 if first else 1]) if r == 3 else feed_round(cook, s, r)


# ==== 5. 며칠째의 가게 =======================================================
def shop_at(hand, day):
    """그날 아침에 열린 것들과 앞날들의 번 돈 (직원을 뽑는 사람)"""
    out = []
    for seed in range(RUNS):
        log = shop.career(seed, hand, True, PLAN, days=day - 1)
        menus, kinds = [m for x in G['steps'] if x[1] == 0 for m in x[2]], [0]
        for row in log:
            for step, _ in row['opened']:
                _, _, new, kind = shop.LATER[step]
                menus, kinds = menus + new, kinds if new else kinds + [kind]
        items = sorted({i for m in menus for i in G['menu'][m]})
        out.append(dict(menus=menus, kinds=[k for k in kinds if k in WEIGHT], all=kinds, items=items, money=[row['money'] for row in log], net=[row['net'] for row in log]))
    return out


def summary(rows):
    wins = [x for x in rows if x[0]]
    why = {w: sum(x[3] == w for x in rows) / len(rows) for w in ('굶음', '시간', '토끼')}
    return len(wins) / len(rows), sum(x[1] for x in rows) / len(rows), sum(x[2] for x in rows) / len(rows), why


def job(args):
    """(손, 날)마다: 가게의 모습과, 수치 묶음마다 네 라운드"""
    hand, day = args
    shops, out = shop_at(hand, day), {}
    for name, s in SETS.items():
        rows = []
        for r in range(4):
            rng = random.Random(f'{hand}{day}{name}{r}')
            picks = [shops[n % RUNS] for n in range(TRIES)]
            rows.append(summary([one_round(rng, hand, HANDS[hand], s, r, name != '그 뒤용', p['kinds'], p['menus'], p['items']) for p in picks]))
        out[name] = rows
    ladder = {}
    for name, s in LADDER.items():
        rng = random.Random(f'{hand}{day}{name}')
        ladder[name] = [summary([one_round(rng, hand, HANDS[hand], s, r, False, p['kinds'], p['menus'], p['items']) for p in (shops[n % RUNS] for n in range(600))])[0] for r in range(4)]
    guess, HERB[hand] = HERB[hand], (.5, .5)     # 약초의 규칙을 몰라 아무거나 켜 두면
    rng = random.Random(f'{hand}{day}')
    blind = summary([one_round(rng, hand, HANDS[hand], FIRST, 3, True, p['kinds'], p['menus'], p['items']) for p in (shops[n % RUNS] for n in range(600))])[0]
    HERB[hand] = guess
    return args, shops, out, ladder, blind


def sweep(args):
    """몇 초짜리 손까지 되나: 10일째 보통 손의 가게로"""
    name, sec, shops = args
    hand = '느림' if sec >= 8 else '보통' if sec >= 5 else '빠름'
    rows = []
    for r in range(4):
        rng = random.Random(f'{name}{sec}{r}')
        rows.append(summary([one_round(rng, hand, sec, SETS[name], r, name != '그 뒤용', p['kinds'], p['menus'], p['items']) for p in (shops[n % RUNS] for n in range(600))]))
    return name, sec, rows


# 사용자의 숲 기록 (12/23~12/28, 이긴 판): 라운드, 게이지, 제한, 재어 둔 키 하나의 초, 걸린 초, 먹인 수. 12/28 앞은 게이지가 컸던 때다
REAL = [(0, 1500, 120, .344, 57.4, 10), (0, 1500, 120, .353, 62.7, 10), (0, 1500, 120, .385, 84.0, 12), (1, 1500, 120, .354, 87.4, 14), (1, 1500, 120, .354, 86.0, 14), (2, 1500, 120, .400, 108.8, 16),
        (0, 1125, 90, .318, 35.6, 6), (1, 1125, 90, .311, 47.9, 9), (2, 1125, 90, .335, 51.6, 8), (3, 1125, 90, .364, 129.8, 19)]


def forest():
    """숲 12칸의 메뉴와 재료"""
    text = shop.read(shop.DATA / 'Playtest/PlaytestRules.asset')
    level = re.split(r'\n  - displayName:', text)[2]
    where = {re.search(r'guid: (\w+)', shop.read(m)).group(1): m.with_suffix('') for m in (ROOT / 'Assets').rglob('*.asset.meta')}
    names = lambda part: [where[x] for x in re.findall(r'guid: (\w+)', level[level.index(part):].split(']')[0].split('\n    ' + dict(meatBins='vegetableBins', vegetableBins='newBins', menu='\0')[part[:-1]])[0])]
    for z, part in (('M', 'meatBins:'), ('V', 'vegetableBins:')):
        for p in names(part):
            G['items'].setdefault(p.stem, (0, z, ''))   # 가게에도 있는 재료의 값은 건드리지 않는다
    items = [p.stem for part in ('meatBins:', 'vegetableBins:') for p in names(part)]
    menus = names('menu:')
    for p in menus:
        G['menu'][p.stem] = {where[i].stem: int(n) for i, n in re.findall(r'ingredient: \{.*?guid: (\w+).*?\}\n    amount: (\d+)', shop.read(p))}
        G['price'].setdefault(p.stem, 0)
    return [p.stem for p in menus], items


def check(row):
    """그때 잰 빠르기를 넣으면 기록만큼 걸리나"""
    r, full, limit, sec, _, _ = row
    s, rng, (menus, items) = FOREST | dict(full=full, limit=limit), random.Random(r), forest()
    def cook(pace): return Cook(rng, pace, .026, 0, [0, 2, 3, 4], menus, items, s, r)
    probe, keys, spent = cook(1.0), 0, 0.0          # 잰 빠르기에는 읽고 지운 시간이 들어 있다. 어림한 키 하나의 초가 그것과 같아지게 맞춘다
    for _ in range(3000):
        spent += probe.next()[0]
        keys += probe.keys
    pace, out = sec / (spent / keys), []
    for _ in range(1000):
        out.append(race_round(cook(pace), s, r, .9) if r == 3 else feed_round(cook(pace), s, r))
    return summary(out), keys / 3000


def main():
    pct = lambda x: f'{x:.0%}'
    with ProcessPoolExecutor(6) as pool:
        print('## 0. 사용자의 실제 기록과 견주기 (모두 첫 도전에 이김)')
        for row, (got, size) in zip(REAL, pool.map(check, REAL)):
            print(f'  {row[0] + 1}라운드(게이지 {row[1]}): 기록 {row[4]:.0f}초 {row[5]}개, 어림 {got[1]:.0f}초 {got[2]:.0f}개, 이길 비율 {pct(got[0])}, 샌드위치 하나 {size:.1f}키')
        done = {a: rest for a, *rest in pool.map(job, [(h, d) for h in HANDS for d in DAYS])}
        print('\n## 1. 그날 아침의 가게')
        for (h, d), (shops, *_) in done.items():
            m = lambda f: sum(map(f, shops)) / RUNS
            has = {k: m(lambda x: k in x['all']) for k in (2, 3, 4, 5, 6, 7)}
            zones = [min(sum(G['items'][i][1] == z for i in x['items']) for x in shops) for z in 'MV']
            print(f"  {h} {d}일째: 메뉴 {m(lambda x: len(x['menus'])):.1f}, 재료 {m(lambda x: len(x['items'])):.1f}(적어도 고기 {zones[0]}, 야채 {zones[1]}), 열린 종류 " + ' '.join(f'{k}:{pct(v)}' for k, v in has.items())
                  + f" | 번 돈: 어제 {m(lambda x: x['money'][-1]):.0f}, 사흘 평균 {m(lambda x: sum(x['money'][-3:]) / len(x['money'][-3:])):.0f}, 사흘 중 최고 {m(lambda x: max(x['money'][-3:])):.0f} | 남은 돈: 어제 {m(lambda x: x['net'][-1]):.0f}, 사흘 평균 {m(lambda x: sum(x['net'][-3:]) / len(x['net'][-3:])):.0f}")
        for name in SETS:
            print(f'\n## 2. {name}: 라운드마다 이길 비율 (평균 초, 먹인 수)')
            print('| 손 | 날 | 1 | 2 | 3 | 4 | 네 번 잇달아 | 다 하면 | 먹인 수 |\n|---|---|---|---|---|---|---|---|---|')
            for (h, d), (_, out, *_) in done.items():
                R = out[name]
                print(f'| {h} | {d} | ' + ' | '.join(f'{pct(x[0])} ({x[1]:.0f}초)' for x in R) + f' | {pct(math.prod(x[0] for x in R))} | {sum(x[1] for x in R) / 60:.1f}분 | {sum(x[2] for x in R):.0f} |')
            print('  진 까닭(10일째): ' + '; '.join(f"{h} " + ', '.join(f'{r + 1}라 ' + '/'.join(f'{w} {pct(v)}' for w, v in done[h, 10][1][name][r][3].items() if v > .005) for r in range(4) if done[h, 10][1][name][r][0] < .995) for h in HANDS))
        print('\n## 첫 방문용 4라운드에서 약초를 아무거나 켜면: ' + ', '.join(f'{h} {d}일째 {pct(v[3])}' for (h, d), v in done.items()))
        print('\n## 이길 때마다 한 칸씩 어렵게: 네 라운드를 잇달아 이길 비율 (익숙해진 뒤)')
        for (h, d), v in done.items():
            print(f'  {h} {d}일째: ' + ', '.join(f'{name} {pct(math.prod(x))}' for name, x in v[2].items()))
        print('\n## 3. 손 빠르기마다 (16키의 초, 10일째 보통 손의 가게)')
        shops = done['보통', 10][0]
        for name, sec, R in pool.map(sweep, [(n, x, shops) for n in SETS for x in (4, 5, 6, 7, 8, 9, 10, 11, 12)]):
            print(f'  {name} {sec}초: ' + ' / '.join(pct(x[0]) for x in R) + f' → {pct(math.prod(x[0] for x in R))}')


if __name__ == '__main__':
    main()
