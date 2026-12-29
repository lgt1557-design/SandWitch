# 가게 펜 선의 선 양과 색. A 차분하게가 확정(사용자, 2026-12-29), B와 C는 고르기에 쓴 후보
import numpy as np, ink_atlas as ink
def tone(k):
    def f(b,what,kind,r):
        g=b.mean(); step=r.choice([.94,1,1,1.05])
        if kind=='floor_wood': return ink.hexa(k['hall'])*step
        if kind=='floor_stone': return ink.hexa(k['stone'])*r.choice([.95,1,1,1.04])
        if kind.startswith('wall') and what=='stone': return ink.hexa(k['plaster']) if g>.45 else b
        if what=='wood': return (b if kind=='food' or g>.5 else b*.55+ink.hexa(k['wood'])*(g/.42)*.45)*r.choice([.96,1,1.04])
        return b
    return f
seam=lambda f: (lambda b: ink.INK if f=='ink' else b*np.array([.62,.57,.54]))
S={'A':dict(long=.22,short=.35,crack=.10,thick=.012,seam=seam('soft'),hall='AB8A62',stone='A9A596',plaster='BDB5A3',wood='98613A'),
   'B':dict(long=.55,short=.8,crack=.24,thick=.016,seam=seam('ink'),hall='AB8A62',stone='A9A596',plaster='BDB5A3',wood='98613A'),
   'C':dict(long=.22,short=.35,crack=.10,thick=.012,seam=seam('soft'),hall='7F5B3C',stone='858177',plaster='BDB5A3',wood='98613A')}
for v in S.values(): v['tone']=tone(v)
KIND={'Floor_Hall':'floor_wood','Floor_Kitchen':'floor_stone','Floor_Back':'floor_stone','Prop_BreadShelf':'food','Prop_Pantry':'food'}
