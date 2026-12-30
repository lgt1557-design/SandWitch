# 고기와 야채의 손질 느낌 시안을 만든다. 저장소 맨 위에서:
#   "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" Docs/UI/만들기/손질느낌_build.py
# 게임의 모델·그림·소리를 읽어 페이지 하나에 넣는다. 게임은 고치지 않는다. 글은 _tpl.html, 그리기는 _그리기.js, 동작과 소리는 _동작.js.
import base64, json, os, re, sys
import numpy as np
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(__file__))
from 손질느낌_fbx import read

HERE, GAME = 'Docs/UI/만들기/손질느낌_', 'Assets/_Project/'
SHOP, GUEST, ICON, AUDIO = GAME + 'Art/Env/Shop/', GAME + 'Art/Characters/Guests/', GAME + 'Art/UI/Icons/Ingredients/Icon_', GAME + 'Audio/'
CHARACTER = 1.5   # 게임에서 캐릭터를 키운 배율


def raw(path):
    d = open(path, 'rb').read()
    if d.startswith(b'version https://git-lfs'):
        raise SystemExit('LFS 포인터라 먼저 git lfs pull: ' + path)
    return d


def b64(d):
    return base64.b64encode(d if isinstance(d, bytes) else d.tobytes()).decode()


parts, textures = [], {}


def pack(name, tex, q, smooth=False):
    """같은 점을 하나로 묶어 줄인다. smooth면 면이 부드럽게 이어진다(캐릭터)"""
    _, spot = np.unique(q['p'].round(4), axis=0, return_inverse=True)
    spot = spot.ravel()
    s = np.zeros((spot.max() + 1, 3))
    np.add.at(s, spot, q['n'])
    s = (s / np.maximum(np.linalg.norm(s, axis=1, keepdims=True), 1e-9))[spot]
    n = s if smooth else q['n']
    u = np.clip(q['u'], 0, 1)
    _, first, index = np.unique(np.concatenate([spot[:, None], (n * 100).round(), (u * 4096).round()], 1), axis=0, return_index=True, return_inverse=True)
    if len(first) > 65535:
        raise SystemExit(name + ': 점이 너무 많다')
    part = dict(n=name, t=tex, p=b64((q['p'][first] * 2000).round().astype('<i2')), m=b64((n[first] * 127).round().astype('i1')),
                s=b64((s[first] * 127).round().astype('i1')), u=b64((u[first] * 65535).round().astype('<u2')), i=b64(index.ravel().astype('<u2')))
    if q.get('weight') is not None:
        w = q['weight'][first] / q['weight'][first].sum(1, keepdims=True)
        part.update(b=b64(q['bone'][first].astype('u1')), w=b64((w * 255).round().astype('u1')))
    parts.append(part)


def cut(q, k):
    k = np.repeat(k, 3)
    return {a: v[k] if isinstance(v, np.ndarray) else v for a, v in q.items()}


def shop(file, only=None, change=None):
    for q in read(SHOP + file + '.fbx')[0]:
        if only and q['name'] != only:
            continue
        tex = q['mat'].replace('M_', 'T_', 1)
        textures[tex] = raw(SHOP + tex + '_Color.png')
        pack(only or file.replace('Prop_', ''), tex, change(q) if change else q)


# 도마를 옮기는 만큼(m). 두 손질대의 도마 가운데가 같은 곳(왼쪽 0.16, 앞쪽 끝에서 0.23)에 온다
BOARD = dict(Prop_MeatPrep=(.06, 0, -.14), Prop_VegPrep=(.14, 0, -.06))


def tidy(q, board):
    """손질대 위를 비운다. 도마에 놓인 칼과 재료는 빼고, 오른쪽의 치즈와 토마토 상자는 아래 선반(0.25m)으로 내리고, 도마를 옮긴다"""
    _, s = np.unique(q['p'].round(4), axis=0, return_inverse=True)
    s, up = s.ravel().reshape(-1, 3), list(range(s.max() + 1))

    def top(a):
        while up[a] != a:
            a = up[a]
        return a
    for t in s:   # 이어진 면끼리 한 덩어리로 묶는다
        for c in t[1:]:
            up[top(t[0])] = top(c)
    group, tri = np.array([top(a) for a in s[:, 0]]), q['p'].reshape(-1, 3, 3).copy()
    keep = np.ones(len(tri), bool)
    for g in np.unique(group):
        lo, hi = tri[group == g].min((0, 1)), tri[group == g].max((0, 1))
        if lo[1] < .87 or hi[1] > 1.21 or (lo[1] > 1.1 and hi[2] > .15):
            continue   # 탁자와, 위에 매단 것
        if lo[0] > .19:
            tri[group == g] += (0, -.63, 0)
        elif lo[1] > .925:
            keep[group == g] = False
        else:
            tri[group == g] += board
    return cut(dict(q, p=tri.reshape(-1, 3)), keep)


def floor(q):
    t = q['p'].reshape(-1, 3, 3)
    return cut(q, ~((t[:, :, 1] > .03) | (abs(t[:, :, 0]) > 8.01) | (t[:, :, 2] < -6.02) | (t[:, :, 2] > 2)).any(1))


shop('Env_Shop', 'Floor_Hall', floor)
shop('Env_Shop', 'Wall_Back')
for f in ('Prop_MeatPrep', 'Prop_VegPrep'):
    shop(f, change=lambda q: tidy(q, BOARD[f]))
for f in ('Prop_PrepTable', 'Prop_Bed'):
    shop(f)

body, bones = read(GUEST + 'Char_Guest_Witch.fbx')
for q in body:
    q['p'] = q['p'] * CHARACTER
    tex = 'WitchFace' if 'Face' in q['mat'] else 'WitchBody'
    pack('Witch', tex, q, smooth=True)
textures['WitchBody'] = raw(GUEST + 'T_Guest_Witch_Color_1.png')
textures['WitchFace'] = raw(GUEST + 'T_Guest_Witch_Face_Normal.png')
names = list(bones)
skeleton = [[n, (bones[n][0] * CHARACTER).round(4).tolist(), names.index(bones[n][1]) if bones[n][1] in names else -1] for n in names]

SOUNDS = ['Zones/Prep/Prep_Key', 'Zones/Pack/Pack_Wrong', 'Skins/Forest/Forest_Bite_1', 'Skins/Forest/Forest_Bite_2',
          'Skins/Forest/Forest_Bite_3', 'Eaten/Eaten_Sauce', 'Skins/Forest/Forest_LidPop', 'Shop/Shop_PutDown']
# 화면의 칸 차례(QWER ASDF ZXCV). 게임의 키 자리와 같다
MEAT = 'Ham Turkey Tuna Chicken American Cheddar EggMayo Mozzarella Bacon Pepperoni Salami RoastBeef'.split()
VEG = 'Lettuce Tomato Onion Olive Cucumber Pickle Mayo Jalapeno GreenPepper HoneyMustard SweetChilli Avocado'.split()

png = lambda d: 'data:image/png;base64,' + b64(d)
values = dict(
    FONT=b64(raw(GAME + 'Art/Fonts/Jua-Regular.ttf')),
    ICONS=''.join('.i-%s{background-image:url(%s)}' % (i, png(raw(ICON + i + '.png'))) for i in MEAT + VEG),
    DATA='const PARTS=%s,TEXSRC=%s,BONES=%s,WAV=%s,ITEMS=%s;' % (
        json.dumps(parts), json.dumps({k: png(v) for k, v in textures.items()}), json.dumps(skeleton),
        json.dumps({s.split('/')[-1]: b64(raw(AUDIO + s + '.wav')) for s in SOUNDS}), json.dumps(dict(meat=MEAT, veg=VEG))),
    CODE=raw(HERE + '그리기.js').decode() + raw(HERE + '동작.js').decode())
page = re.sub('%%([A-Z]+)%%', lambda m: values[m[1]], raw(HERE + 'tpl.html').decode())
open('Docs/UI/손질느낌_시안.html', 'w', encoding='utf-8', newline='\n').write(page)
print('%d KB, 조각 %d' % (len(page.encode()) / 1024, len(parts)))
