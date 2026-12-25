# 동작에 쓰는 새 표정: 깜빡임(blink), 앙(bite), 오물오물(chew1, chew2), 신남(joy). faces.py의 조각을 그대로 쓴다. 실행: python q/faces_act.py (작업 폴더에서)
src=open('q/faces.py',encoding='utf8').read(); exec(src[:src.index("for n,s in dict(")])
low=f'<g transform="translate(0,34)">{brow}</g>'
# 웃으며 감은 눈 (∩ 모양): 가운데가 두껍고 끝이 가는 붓 선 + 바깥 속눈썹
arc=(f'<path d="M1196,716 C1256,548 1378,486 1470,500 C1584,518 1662,604 1694,716 L1752,706 L1716,756 L1762,784 L1690,780 C1640,640 1566,560 1462,552 C1366,546 1276,606 1212,728Z" fill="{INK}" stroke="{INK}" stroke-width="8" stroke-linejoin="round"/>'
     '<path d="M1262,452 C1340,400 1460,392 1560,436 C1460,418 1350,424 1262,452Z" fill="#DB8C66"/>')
def mouth(d,tongue,w=20,extra=''): return f'<clipPath id="mm"><path d="{d}"/></clipPath><g clip-path="url(#mm)"><rect x="500" y="1000" width="900" height="800" fill="#7E2A2A"/>{extra}{tongue}</g><path d="{d}" fill="none" stroke="{INK}" stroke-width="{w}" stroke-linejoin="round"/>'
aang='M945,1118 C1090,1112 1186,1180 1190,1300 C1194,1450 1080,1556 945,1556 C810,1556 696,1450 700,1300 C704,1180 800,1112 945,1118Z'
biteM=mouth(aang,'<ellipse cx="945" cy="1560" rx="200" ry="170" fill="#F08674"/>',22,'<path d="M740,1100 H1150 V1172 C1060,1204 830,1204 740,1172Z" fill="#fff"/>')
# 볼 가득: 볼에 둥근 선과 진한 홍조, 입은 작게 다물고 좌우로 움직인다
PG='<defs><radialGradient id="pf"><stop offset="0" stop-color="#FF8E80" stop-opacity=".62"/><stop offset=".6" stop-color="#FF9E8E" stop-opacity=".30"/><stop offset="1" stop-color="#FFB0A0" stop-opacity="0"/></radialGradient></defs>'
def puff(x,flip,k=1): return PG+f'<g transform="translate({x},1150) scale({-k if flip else k},{k})"><circle r="230" fill="url(#pf)"/><path d="M96,-150 C196,-92 214,40 146,128 C110,172 60,192 14,190" fill="none" stroke="#B9714F" stroke-width="17" stroke-linecap="round"/></g>'
def chew(dx,l,r):
    m=f'<path d="M{840+dx},1222 C{856+dx},1272 {920+dx},1276 {945+dx},1232 C{970+dx},1276 {1034+dx},1272 {1050+dx},1222" fill="none" stroke="{INK}" stroke-width="30" stroke-linecap="round" stroke-linejoin="round"/>'
    m=f'<g transform="translate({945+dx},1262) scale(1.45) translate({-945-dx},-1240)">{m}</g>'
    crumbs='<circle cx="%d" cy="1400" r="15" fill="#D79A4C"/><circle cx="%d" cy="1376" r="11" fill="#D79A4C"/>'%(870+dx,1040+dx)
    return puff(500,True,l)+puff(1390,False,r)+m+crumbs
blink=face(shut+low,smile)
bite=face(arc+up,biteM)
chew1=face(arc+brow,chew(-46,1.10,.88)); chew2=face(arc+brow,chew(46,.88,1.10))
joy=face(arc+up,openm)
for n,s in dict(blink=blink,bite=bite,chew1=chew1,chew2=chew2,joy=joy).items(): open(f'q/fx/{n}.svg','w',encoding='utf8').write(s)
