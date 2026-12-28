# 여섯 칸(P [ ] ; ' /)을 붙인 조리대 몸통을 만든다: 벌어진 틈의 나무판을 빼고 오른쪽 나무판을 그만큼 늘인다. (게임에서는 CounterInkBuilder의 Gap을 0으로 한 모양)
# 실행: blender --background --factory-startup --python <이 파일> -- <저장할 json>   (vines.py가 읽는다)
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from stage import *

GAP = 0.09


def closed():
    v, n, uv, subs = unity_mesh(INK + "Counter_Ink_Body.asset")
    v, faces = v.copy(), np.concatenate(subs)
    slots = np.concatenate([np.full(len(s), i) for i, s in enumerate(subs)])
    spot = np.unique(np.round(v * 5000).astype(int), axis=0, return_inverse=True)[1].ravel()
    root = np.arange(spot.max() + 1)
    while True:                                           # 이어진 면끼리 묶는다
        low = root[spot[faces]].min(1)
        new = root.copy()
        for k in range(3):
            np.minimum.at(new, spot[faces[:, k]], low)
        if (new == root).all():
            break
        root = new
    piece, drop, moved = root[spot], [], 0
    for p in np.unique(piece):
        at = piece == p
        lo, hi = v[at].min(0), v[at].max(0)
        if .15 < hi[1] - lo[1] < .2 and .06 < hi[0] - lo[0] < .1 and hi[0] < 0:
            drop.append(p)
        elif lo[0] < -3.3 and -1.7 < hi[0] < -.9 and .15 < hi[1] - lo[1] < .2:
            end = at & (v[:, 0] > (lo[0] + hi[0]) / 2)
            v[end, 0] += GAP
            moved += 1
    assert len(drop) == 3 and moved == 3, (len(drop), moved)
    keep = ~np.isin(piece[faces[:, 0]], drop)
    return v, n, uv, faces[keep], slots[keep]


if __name__ == "__main__":
    v, n, uv, faces, slots = closed()
    json.dump({"verts": [list(GAME @ Vector(map(float, p))) for p in v], "faces": faces.tolist()}, open(sys.argv[-1], "w"))
    print("CLOSED", len(v), len(faces))
