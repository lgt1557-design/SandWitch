# 게임의 FBX(바이너리)를 읽는다. 뼈대가 있는 모델은 점마다 어느 뼈를 얼마나 따라가는지도 함께 꺼낸다.
# 좌표는 Unity와 같게(x 오른쪽, y 위, z 앞, 단위 m) 돌려준다. 손질느낌_build.py가 쓴다.
import struct, zlib
import numpy as np


def tree(path):
    d = open(path, 'rb').read()
    if d.startswith(b'version https://git-lfs'):
        raise SystemExit('LFS 포인터라 먼저 git lfs pull: ' + path)
    big = struct.unpack_from('<I', d, 23)[0] >= 7500
    one = dict(Y='h', C='b', I='i', F='f', D='d', L='q')

    def node(o):
        end, n, _ = struct.unpack_from('<QQQ' if big else '<III', d, o)
        o += 24 if big else 12
        k = d[o]
        name = d[o + 1:o + 1 + k].decode()
        o += 1 + k
        if not end:
            return None, o
        v = []
        for _ in range(n):
            t = chr(d[o])
            o += 1
            if t in one:
                v.append(struct.unpack_from('<' + one[t], d, o)[0])
                o += struct.calcsize(one[t])
            elif t in 'SR':
                m = struct.unpack_from('<I', d, o)[0]
                v.append(d[o + 4:o + 4 + m])
                o += 4 + m
            else:
                _, packed, m = struct.unpack_from('<III', d, o)
                raw = d[o + 12:o + 12 + m]
                o += 12 + m
                v.append(np.frombuffer(zlib.decompress(raw) if packed else raw, dict(f='<f4', d='<f8', l='<i8', i='<i4', b='u1')[t]))
        kids = []
        while o < end:
            c, o = node(o)
            if c:
                kids.append(c)
        return (name, v, kids), end

    o, out = 27, {}
    while True:
        n, o = node(o)
        if not n:
            return out
        out[n[0]] = n


def kid(n, name):
    return next((c for c in n[2] if c[0] == name), None)


def local(m):
    p = {b'Lcl Translation': (0, 0, 0), b'Lcl Rotation': (0, 0, 0), b'Lcl Scaling': (1, 1, 1)}
    for c in (kid(m, 'Properties70') or (0, 0, []))[2]:
        if c[1][0] in p:
            p[c[1][0]] = c[1][4:7]
    r = np.eye(3)
    for a, g in enumerate(np.radians(np.array(p[b'Lcl Rotation'], float))):
        i, j = [(1, 2), (2, 0), (0, 1)][a]
        q = np.eye(3)
        q[i, i] = q[j, j] = np.cos(g)
        q[j, i] = np.sin(g)
        q[i, j] = -np.sin(g)
        r = q @ r
    out = np.eye(4)
    out[:3, :3] = r * np.array(p[b'Lcl Scaling'], float)
    out[:3, 3] = p[b'Lcl Translation']
    return out


def read(path):
    """[{name, mat, p, n, u, bone, weight}], {뼈 이름: (자리, 부모)}. p·n·u는 삼각형의 꼭짓점 차례"""
    top = tree(path)
    obj = {n[1][0]: n for n in top['Objects'][2]}
    unit = next((c[1][4] for c in kid(top['GlobalSettings'], 'Properties70')[2] if c[1][0] == b'UnitScaleFactor'), 1) / 100
    up, down = {}, {}
    for c in top['Connections'][2]:
        if c[1][0] == b'OO':
            up.setdefault(c[1][1], []).append(c[1][2])
            down.setdefault(c[1][2], []).append(c[1][1])
    title = lambda i: obj[i][1][1].split(b'\0')[0].decode()
    parent = lambda i: next((u for u in up.get(i, []) if u in obj and obj[u][0] == 'Model'), None)

    def world(i):
        m = local(obj[i])
        while parent(i):
            i = parent(i)
            m = local(obj[i]) @ m
        return m
    flip = np.array([-unit, unit, unit])
    bones = {title(i): (world(i)[:3, 3] * flip, title(parent(i)) if parent(i) else None) for i, n in obj.items() if n[0] == 'Model' and n[1][2] == b'LimbNode'}
    names, parts = list(bones), []
    for gid, g in obj.items():
        if g[0] != 'Geometry':
            continue
        mid = parent(gid)
        mats = [title(i) for i in down[mid] if obj[i][0] == 'Material'] or [title(mid)]
        v = kid(g, 'Vertices')[1][0].reshape(-1, 3)
        M = world(mid)
        w = np.zeros((len(v), len(names)))
        for skin in (i for i in down.get(gid, []) if i in obj and obj[i][0] == 'Deformer'):
            for cl in down[skin]:
                ix = kid(obj[cl], 'Indexes')
                if ix:
                    w[ix[1][0], names.index(title(down[cl][0]))] = kid(obj[cl], 'Weights')[1][0]
        v = (v @ M[:3, :3].T + M[:3, 3]) * flip
        uv = kid(g, 'LayerElementUV')
        U = kid(uv, 'UV')[1][0].reshape(-1, 2) if uv else None
        UI = kid(uv, 'UVIndex')[1][0] if uv and kid(uv, 'UVIndex') else None
        lm = kid(g, 'LayerElementMaterial')
        L = kid(lm, 'Materials')[1][0] if lm else [0]
        tri, poly, face = {}, 0, []
        for i, x in enumerate(kid(g, 'PolygonVertexIndex')[1][0]):
            face.append((x if x >= 0 else -x - 1, i if UI is None else UI[i]))
            if x < 0:
                t = tri.setdefault(mats[L[poly] if len(L) > 1 else L[0]], [])
                for j in range(2, len(face)):
                    t += [face[0], face[j], face[j - 1]]
                face, poly = [], poly + 1
        for mat, t in tri.items():
            t = np.array(t)
            p = v[t[:, 0]]
            q = p.reshape(-1, 3, 3)
            n = np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0])
            n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
            ww = w[t[:, 0]]
            top4 = np.argsort(-ww, axis=1)[:, :4] if len(names) >= 4 else None
            parts.append(dict(name=title(mid), mat=mat, p=p, n=np.repeat(n, 3, 0), u=U[t[:, 1]] if U is not None else np.zeros((len(t), 2)),
                              bone=top4, weight=np.take_along_axis(ww, top4, 1) if top4 is not None else None))
    return parts, bones
