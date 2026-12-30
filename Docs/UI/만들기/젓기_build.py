# 젓기의 주걱, 자세, 소리 시안을 만든다. 저장소 맨 위에서:
#   "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" Docs/UI/만들기/젓기_build.py
# 모델과 그리기는 손질느낌 시안의 것을 빌려 쓴다. 게임은 고치지 않는다. 글은 _tpl.html, 자세와 소리는 _동작.js.
import os
BASE = 'Docs/UI/만들기/'
__file__ = BASE + '손질느낌_build.py'
exec(open(__file__, encoding='utf-8').read().split('SOUNDS =')[0])   # 가게, 손질대, 주인공, pack()

for q in read(SHOP + 'Prop_PrepTools.fbx')[0]:
    if q['name'] in ('Bowl', 'Fill'):
        pack('Real' + q['name'], None, q)


# --- 주걱: 손잡이를 쥐는 곳이 원점이고 아래(-y)로 뻗는다 (m) ---
def mesh(name, *grids):
    """격자(줄, 둘레, 3)를 이어 겉면을 만든다"""
    tri = []
    for g in grids:
        a, b = g[:-1], g[1:]
        c, d = np.roll(a, -1, 1), np.roll(b, -1, 1)
        t = np.concatenate([np.stack([a, b, c], 2).reshape(-1, 3, 3), np.stack([c, b, d], 2).reshape(-1, 3, 3)])
        middle = np.repeat((a.mean(1) + b.mean(1)) / 2, g.shape[1], 0)
        out = np.einsum('ij,ij->', np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), t.mean(1) - np.concatenate([middle, middle]))
        tri.append((t if out > 0 else t[:, ::-1]).reshape(-1, 3))   # 겉이 밖을 본다
    p = np.concatenate(tri)
    t = p.reshape(-1, 3, 3)
    t = t[np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1) > 1e-9]
    n = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
    n /= np.linalg.norm(n, axis=1, keepdims=True)
    pack(name, None, dict(p=t.reshape(-1, 3), n=np.repeat(n, 3, 0), u=np.zeros((len(t) * 3, 2))), smooth=True)


def stick(rows, n=12):
    """(y, 폭 반지름, 두께 반지름)을 위에서 아래로 쌓은 막대"""
    a = np.arange(n) * 2 * np.pi / n
    return np.array([[(w * np.cos(t), y, d * np.sin(t)) for t in a] for y, w, d in rows])


def tube(line, r, n=6):
    """점을 잇는 철사"""
    line, out = np.array(line), []
    for i, p in enumerate(line):
        way = line[min(i + 1, len(line) - 1)] - line[max(i - 1, 0)]
        way /= np.linalg.norm(way)
        x = np.cross(way, [.3, .2, .93]); x /= np.linalg.norm(x); y = np.cross(way, x)
        out.append([p + r * (np.cos(t) * x + np.sin(t) * y) for t in np.arange(n) * -2 * np.pi / n])
    return np.array(out)


HANDLE = [(.1, 0, 0), (.098, .013, .013), (.085, .018, .018), (.06, .015, .015), (-.02, .013, .013)]
oval = [(-.165 - .06 * np.cos(t), .046 * np.sin(t), .022 * np.sin(t)) for t in np.linspace(np.pi * .88, 0, 8)]
mesh('Spoon', stick(HANDLE + [(-.1, .012, .012)] + [(y, max(w, 0), d) for y, w, d in oval]))
mesh('Paddle', stick(HANDLE + [(-.09, .014, .012), (-.115, .036, .012), (-.135, .046, .012), (-.2, .05, .01), (-.217, .042, .009), (-.225, .025, .006), (-.226, 0, 0)]))
mesh('WhiskGrip', stick([(.1, 0, 0), (.098, .015, .015), (.085, .021, .021), (.03, .017, .017), (-.05, .02, .02), (-.062, .016, .016), (-.063, 0, 0)]))
loops = []
for k in range(4):
    a = k * np.pi / 4
    loops.append(tube([(np.cos(a) * w, y, np.sin(a) * w) for w, y in
                       [(.052 * np.sin(t) * (1 - .25 * np.cos(t)), -.143 + .083 * np.cos(t)) for t in np.linspace(.12, 2 * np.pi - .12, 17)]], .0045))
mesh('WhiskWire', *loops)


clips = {'S%d%d' % (k, i): raw('Docs/Sound/젓기/Stir_%d_%d.wav' % (k, i + 1)) for k in range(6, 11) for i in range(3)}   # 젓기_소리.py가 자른 것
clips['Done'] = raw(AUDIO + 'Shop/Shop_PutDown.wav')

png = lambda d: 'data:image/png;base64,' + b64(d)
ICONS = 'Ham Turkey Tuna Chicken American Cheddar EggMayo Mozzarella Bacon Pepperoni Salami RoastBeef'.split()
drawing, moves = (raw(BASE + '손질느낌_' + f).decode() for f in ('그리기.js', '동작.js'))
values = dict(
    FONT=b64(raw(GAME + 'Art/Fonts/Jua-Regular.ttf')),
    ICONS=''.join('.i-%d{background-image:url(%s)}' % (i, png(raw(ICON + n + '.png'))) for i, n in enumerate(ICONS)),
    DATA='const PARTS=%s,TEXSRC=%s,BONES=%s,WAV=%s;' % (json.dumps(parts), json.dumps({k: png(v) for k, v in textures.items()}), json.dumps(skeleton),
                                                    json.dumps({k: b64(v) for k, v in clips.items()})),
    CODE=drawing + moves.split('// 썬 조각 하나')[0] + raw(BASE + '젓기_동작.js').decode())
page = re.sub('%%([A-Z]+)%%', lambda m: values[m[1]], raw(BASE + '젓기_tpl.html').decode())
open('Docs/UI/젓기_시안.html', 'w', encoding='utf-8', newline='\n').write(page)
print('%d KB, 조각 %d' % (len(page.encode()) / 1024, len(parts)))
