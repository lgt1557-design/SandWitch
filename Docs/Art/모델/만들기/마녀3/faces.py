# 표정 그림: face_base.svg의 눈·눈썹·입만 바꿔 네 장을 만든다. 실행: python q/faces.py
import re
B=open('q/face_base.svg',encoding='utf8').read(); INK='#1C130E'
i=B.index('BG'); j=B.index('<ellipse cx="350"'); defs=B[:i]
blush=B[j:B.index('<use')]; nose=re.search(r'<path d="M936,935.*?/>',B)[0]; smile=re.search(r'<path d="M690,1192.*?/>',B)[0]
brow=re.search(r'<path d="M1176,198.*?/>',defs)[0]; iris=defs[defs.index('<g clip-path="url(#i)">'):defs.index('<path d="M1196,556')]; lid=re.search(r'<path d="M1296,828.*?/>',defs)[0]
glint='<ellipse cx="1362" cy="550" rx="55" ry="63" fill="#fff"/><ellipse cx="478" cy="550" rx="55" ry="63" fill="#fff"/>'
eye0=defs[defs.index('<g id="eye">')+12:defs.index('</g></defs>')]
def both(e): return f'<g id="e">{e}</g><use xlink:href="#e" transform="translate(1890,0) scale(-1,1)"/>'
def face(eye,mouth,extra='',bl=blush): return defs+bl+both(eye)+extra+nose+mouth+'</svg>'
worry=f'<path d="M1150,96 C1230,212 1420,282 1672,238 C1500,214 1310,166 1150,96Z" fill="#C9A964" stroke="#4A3620" stroke-width="9" stroke-linejoin="round"/>'
wave=f'<path d="M585,1338 C625,1252 700,1250 765,1290 C835,1332 860,1262 945,1262 C1030,1262 1055,1332 1125,1290 C1190,1250 1265,1252 1305,1338" fill="none" stroke="{INK}" stroke-width="24" stroke-linecap="round" stroke-linejoin="round"/>'
wave=f'<g transform="translate(945,1290) scale(.76) translate(-945,-1290)">{wave}</g>'
c='cx="1395" cy="640"'
rings=f'<circle {c} r="176" fill="{INK}"/><circle {c} r="164" fill="#B81F24"/><circle {c} r="120" fill="#fff"/><circle {c} r="80" fill="#B81F24"/><circle {c} r="34" fill="#fff"/>'
hungry=face(eye0.replace(brow,worry).replace(iris,rings).replace(lid,''),wave)
sad=eye0.replace(brow,worry)
drool='<path d="M1282,1322 C1240,1400 1226,1440 1240,1476 C1256,1512 1312,1512 1326,1474 C1338,1436 1312,1390 1282,1322Z" fill="#BFE6F7" stroke="#5AA9CF" stroke-width="9" stroke-linejoin="round"/>'
hungry2=face(sad,wave,glint)+''; hungry2=hungry2.replace('</svg>','<g transform="translate(-82,-8)">'+drool+'</g>'+'</svg>')
hungry=hungry.replace('</svg>','<g transform="translate(-82,-8)">'+drool+'</g></svg>')   # 확정: 동그라미 눈 + 침 (hungry2는 고르지 않은 안)
star='<path d="M1391,470 C1408,590 1432,622 1520,643 C1432,664 1408,700 1391,824 C1374,700 1350,664 1262,643 C1350,622 1374,590 1391,470Z" fill="#FFD644"/><path d="M1391,560 C1399,622 1411,634 1452,643 C1411,652 1399,666 1391,728 C1383,666 1371,652 1330,643 C1371,634 1383,622 1391,560Z" fill="#FFF3B0"/>'
si=f'<ellipse cx="1391" cy="643" rx="150" ry="198" fill="{INK}"/><ellipse cx="1391" cy="643" rx="138" ry="186" fill="#C1272C"/><path d="M1253,643 A138,186 0 0 1 1529,643 C1480,560 1302,560 1253,643Z" fill="#8C171C"/>'+star
up=f'<g transform="translate(0,-46)">{brow}</g>'
openm=f'<clipPath id="m"><path d="M655,1180 C840,1150 1050,1150 1235,1180 C1262,1186 1262,1210 1258,1240 C1236,1440 1100,1580 945,1580 C790,1580 654,1440 632,1240 C628,1210 628,1186 655,1180Z"/></clipPath><g clip-path="url(#m)"><rect x="600" y="1100" width="700" height="520" fill="#7E2A2A"/><ellipse cx="945" cy="1560" rx="265" ry="230" fill="#F08674"/><path d="M690,1120 H1200 V1205 C1110,1262 780,1262 690,1205Z" fill="#fff"/></g><path d="M655,1180 C840,1150 1050,1150 1235,1180 C1262,1186 1262,1210 1258,1240 C1236,1440 1100,1580 945,1580 C790,1580 654,1440 632,1240 C628,1210 628,1186 655,1180Z" fill="none" stroke="{INK}" stroke-width="20" stroke-linejoin="round"/>'
gl2='<ellipse cx="1330" cy="528" rx="34" ry="40" fill="#fff"/><ellipse cx="450" cy="528" rx="34" ry="40" fill="#fff"/>'
openm=f'<g transform="translate(945,1165) scale(.88) translate(-945,-1175)">{openm}</g>'
happy=face(eye0.replace(brow,up).replace(iris,si),openm,gl2)
shut=f'<path d="M1190,640 C1290,764 1530,776 1672,640 L1742,632 L1700,684 L1752,704 L1674,722 L1684,770 L1618,752 C1480,836 1270,806 1190,640Z" fill="{INK}" stroke="{INK}" stroke-width="8" stroke-linejoin="round"/><path d="M1240,540 C1330,590 1460,596 1550,556 C1460,578 1330,572 1240,540Z" fill="#DB8C66"/>'
o='<ellipse cx="945" cy="1300" rx="82" ry="98" fill="#7E2A2A"/><clipPath id="o"><ellipse cx="945" cy="1300" rx="82" ry="98"/></clipPath><ellipse clip-path="url(#o)" cx="945" cy="1372" rx="84" ry="80" fill="#F08674"/>'+f'<ellipse cx="945" cy="1300" rx="82" ry="98" fill="none" stroke="{INK}" stroke-width="18"/>'
sleep=face(shut+f'<g transform="translate(0,30)">{brow}</g>',o)
wake=face(eye0.replace(brow,f'<g transform="translate(0,-60)">{brow}</g>').replace(iris,rings.replace('r="176"','r="150"').replace('r="164"','r="139"').replace('r="120"','r="102"').replace('r="80"','r="68"').replace('r="34"','r="29"')).replace(lid,''),f'<g transform="translate(0,-10)">{o}</g>')   # 깨는 순간: 놀란 눈
for n,s in dict(wake=wake,hungry=hungry,hungry2=hungry2,happy=happy,sleep=sleep,normal=B.replace('BG\n','')).items():
    open(f'q/fx/{n}.svg','w',encoding='utf8').write(s)
    open(f'q/fx/{n}.html','w',encoding='utf8').write('<body style="margin:0;background:#FDE0CF">'+s)
