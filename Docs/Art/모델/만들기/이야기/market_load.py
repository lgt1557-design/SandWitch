# 게임에 넣은 시장(Assets/_Project/Art/Env/Market)을 재질까지 읽어 kit.py의 장면에 놓는다. kit.py 다음에 exec 한다: load('Env_Market.fbx')
MA = ROOT+'Assets/_Project/Art/Env/Market/'; import glob, re; gid2 = {re.search(r'guid: (\w+)', open(f, encoding='utf8').read())[1]: f[:-5] for f in glob.glob(MA+'*.png.meta')}; LOOK = {}
for f in glob.glob(MA+'Materials/*.mat'):
    s = open(f, encoding='utf8').read(); num = lambda k: float(re.search(k+r': ([\d.]+)', s)[1]); col = lambda k: tuple(float(q) for q in re.findall(r'[rgb]: ([\d.]+)', re.search(k+r': \{(.*?)\}', s)[1])); LOOK[os.path.basename(f)[:-4]] = (toon('M'+os.path.basename(f), gid2[re.search(r'm_Texture: \{fileID: 2800000, guid: (\w+)', s)[1]], litc=col('_LitColor'), shade=col('_ShadeColor'), edge=num('_ShadeEdge'), shadow=num('_ShadowStrength')), num('_OutlineWidth'))
def load(file, at=(0, 0, 0), cast=False):
    out = []
    for o in fbx(MA+file):
        if o.type != 'MESH': continue
        v, n, uv, mi = tris(o); g = np.cross(v[1::3]-v[::3], v[2::3]-v[::3]); bad = ((g*n[::3]).sum(1) < 0).sum(); assert not bad, (o.name, '뒤집힌 면', bad)
        for i, m in enumerate(o.data.materials): q = mi == i; k = m.name.split('.')[0]; q.any() and out.append(soup(f'V_{o.name}_{i}', v[q]+np.array(at), n[q], uv[q], LOOK[k][0], cast, LOOK[k][1]).name)
        clear_(o)
    return out
RIVAL_AT = (0, 5.1133, 0)      # 상대의 조리대 자리. 요리사는 (0, 5.55), 발 높이 0.1244, 1.5배
