# 해금 차례를 바꿔도 옛 저장에서 열려 있던 것이 하나도 닫히지 않는지 확인한다. (Docs/조리대와_메뉴_계획.md 4장)
# 옛 단계(커밋 4ed6116)와 지금 에셋을 평판마다 견준다. 저장소 맨 위에서: python -X utf8 Docs/UI/만들기/옛저장_확인.py
import re, subprocess
from pathlib import Path
RULES, OLD = 'Assets/_Project/Data/Lunch/LunchRules.asset', '4ed6116'
guid = lambda text: re.search(r'guid: (\w+)', text).group(1)
where = {guid(m.read_text(encoding='utf-8')): m.with_suffix('') for m in Path('Assets').rglob('*.asset.meta')}
def shown(path): return subprocess.run(['git', 'show', f'{OLD}:{path}'], capture_output=True, check=True).stdout.decode('utf-8')
def steps(read):
    text, out = read(RULES), []
    for part in re.split(r'\n  - id: ', text[text.index('\n  steps:'):])[1:]:
        menus = {}
        for g in re.findall(r'guid: (\w+)', part.split('\n    stage:')[0]):
            menu = read(where[g].as_posix())
            menus[re.search(r'displayName: (\S+)', menu).group(1)] = {where[i].stem for i in re.findall(r'ingredient: \{.*?guid: (\w+)', menu)}
        out.append((int(re.search(r'reputation: (\d+)', part).group(1)), menus, int(re.search(r'stage: (\d+)', part).group(1))))
    return out
old, new = steps(shown), steps(lambda p: Path(p).read_text(encoding='utf-8'))
def open_at(all_steps, reputation):
    menus, items, orders = set(), set(), set()
    for need, menu, stage in all_steps:
        if need <= reputation:
            menus |= set(menu); items |= set().union(*menu.values()) if menu else set()
            if not menu: orders.add(stage)
    return menus, items, orders
bad = 0
for reputation in sorted({s[0] for s in old} | {s[0] for s in new}):
    a, b = open_at(old, reputation), open_at(new, reputation)
    for what, was, now in zip(('메뉴', '재료', '주문'), a, b):
        if was - now: bad += 1; print(f'평판 {reputation}: 닫히는 {what}', was - now)
all_new = [m for s in new for m in s[1]]
seen, extra = set(), []
for need, menu, stage in new:
    fresh = set().union(*menu.values()) - seen if menu else set()
    if need and menu and len(fresh) != 1: bad += 1; print(f'평판 {need}: 새 재료가 하나가 아니다', fresh)
    seen |= fresh
    if not need and menu and len(seen) != 18: bad += 1; print('처음 재료가 18개가 아니다', len(seen))
print(f'옛 단계 {len(old)}개, 새 단계 {len(new)}개, 메뉴 {len(all_new)}개, 재료 {len(seen)}개. 틀림 {bad}개')
