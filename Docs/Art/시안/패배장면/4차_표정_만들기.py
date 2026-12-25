# 표정 그림: face_base.svg의 눈·눈썹·입만 바꿔 네 장을 만든다. 실행: python q/faces.py
import re
B=open('C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/마녀3/face_base.svg',encoding='utf8').read(); INK='#1C130E'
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
# 잘못 먹은 얼굴 (사용자 참고 그림: 얼굴 위쪽에 그늘이 지고, 반쯤 감은 눈으로 찌푸린 짜증): 1·4라운드에서 남긴 샌드위치를 떨어뜨릴 때
lidline='M1168,668 C1290,622 1480,604 1716,618'
half=f'<clipPath id="h"><path d="{lidline} L1760,900 L1150,900Z"/></clipPath>'
annoyed=(half+f'<g clip-path="url(#h)"><path d="M1204,560 C1250,440 1330,392 1435,392 C1570,392 1668,490 1668,630 C1668,740 1560,806 1400,808 C1280,806 1204,730 1204,560Z" fill="#fff"/><path d="M1150,520 H1760 V656 C1500,640 1300,654 1150,722Z" fill="#DAD0D2"/>'
 f'<g clip-path="url(#i)"><rect x="1200" y="430" width="400" height="430" fill="#8C171C"/><ellipse cx="1391" cy="785" rx="128" ry="120" fill="#B8292D"/></g><ellipse cx="1391" cy="643" rx="143" ry="172" fill="none" stroke="{INK}" stroke-width="13"/><ellipse cx="1388" cy="655" rx="40" ry="66" fill="{INK}"/></g>'
 f'<path d="M1160,682 C1280,602 1480,570 1700,584 L1786,574 L1738,618 L1780,644 L1700,642 C1500,624 1300,638 1160,682Z" fill="{INK}" stroke="{INK}" stroke-width="6" stroke-linejoin="round"/>'
 f'<path d="M1262,800 C1350,838 1480,836 1590,776" fill="none" stroke="{INK}" stroke-width="13" stroke-linecap="round"/><path d="M1236,560 C1340,500 1470,482 1610,502 C1470,502 1350,518 1236,560Z" fill="#DB8C66"/>'
 '<path d="M1110,420 C1190,320 1400,262 1690,300 C1520,304 1330,352 1192,446 C1152,462 1118,450 1110,420Z" fill="#C9A964" stroke="#4A3620" stroke-width="9" stroke-linejoin="round"/>')
crease=f'<path d="M884,318 C906,356 908,392 890,430 M1006,318 C984,356 982,392 1000,430" fill="none" stroke="{INK}" stroke-width="13" stroke-linecap="round"/>'
grim=f'<path d="M706,1398 C760,1290 860,1262 960,1256 C1060,1250 1140,1262 1200,1330 C1120,1318 1050,1330 960,1352 C870,1374 790,1384 706,1398Z" fill="#fff" stroke="{INK}" stroke-width="22" stroke-linejoin="round"/><path d="M850,1462 C900,1444 960,1438 1010,1446" fill="none" stroke="#B9714F" stroke-width="13" stroke-linecap="round"/>'
sweat='<path d="M1600,1010 C1560,1078 1550,1112 1562,1146 C1578,1180 1628,1180 1642,1144 C1652,1108 1630,1068 1600,1010Z" fill="#BFE6F7" stroke="#5AA9CF" stroke-width="9" stroke-linejoin="round"/>'
gloom='<path d="M-126,-210 H2016 V800 C1500,846 700,900 -126,1010Z" fill="#54406B" fill-opacity=".40"/>'
yuck=face(annoyed,grim,crease,bl='').replace('</svg>',gloom+sweat+'</svg>')
# 사악한 얼굴: 치켜뜬 눈, 작은 눈동자, 한쪽 송곳니가 보이는 웃음
el='M1168,690 C1290,610 1480,560 1716,560'
evileye=(f'<clipPath id="h"><path d="{el} L1760,900 L1150,900Z"/></clipPath><g clip-path="url(#h)"><path d="M1204,560 C1250,440 1330,392 1435,392 C1570,392 1668,490 1668,630 C1668,740 1560,806 1400,808 C1280,806 1204,730 1204,560Z" fill="#fff"/><path d="M1150,520 H1760 V610 C1500,606 1300,660 1150,740Z" fill="#DAD0D2"/>'
 f'<ellipse cx="1400" cy="668" rx="104" ry="124" fill="#C1272C"/><ellipse cx="1400" cy="740" rx="72" ry="52" fill="#FF6A4A"/><ellipse cx="1400" cy="668" rx="104" ry="124" fill="none" stroke="{INK}" stroke-width="13"/><ellipse cx="1400" cy="672" rx="19" ry="76" fill="{INK}"/></g>'
 f'<path d="M1156,706 C1276,590 1480,522 1700,520 L1796,494 L1752,552 L1800,574 L1704,584 C1500,582 1300,634 1156,706Z" fill="{INK}" stroke="{INK}" stroke-width="6" stroke-linejoin="round"/>'
 f'<path d="M1262,800 C1350,838 1480,836 1600,766" fill="none" stroke="{INK}" stroke-width="13" stroke-linecap="round"/><path d="M1236,540 C1340,470 1470,432 1620,436 C1470,452 1350,482 1236,540Z" fill="#DB8C66"/>'
 '<path d="M1096,456 C1190,330 1400,226 1700,190 C1530,232 1330,320 1190,470 C1152,494 1108,494 1096,456Z" fill="#C9A964" stroke="#4A3620" stroke-width="9" stroke-linejoin="round"/>')
G='M560,1130 C700,1240 1190,1240 1330,1130 C1310,1330 1140,1450 945,1450 C750,1450 580,1330 560,1130Z'
grin=(f'<clipPath id="g"><path d="{G}"/></clipPath><path d="{G}" fill="#5A1420"/><g clip-path="url(#g)"><ellipse cx="945" cy="1500" rx="250" ry="150" fill="#E0566A"/><path d="M1130,1150 L1240,1130 L1196,1318Z" fill="#fff" stroke="{INK}" stroke-width="12" stroke-linejoin="round"/></g><path d="{G}" fill="none" stroke="{INK}" stroke-width="22" stroke-linejoin="round"/><path d="M528,1140 Q548,1112 588,1112 M1362,1140 Q1342,1112 1302,1112" fill="none" stroke="{INK}" stroke-width="16" stroke-linecap="round"/>')
evil=face(evileye,grin,bl='').replace('</svg>',gloom.replace('.40','.26')+'</svg>')
# 받아먹는 얼굴: 눈을 감고 입을 세모로 크게 벌린다 (k = 벌린 정도)
def tri(k):
    w=460*k;h=760*k;t=1075;b=t+h;x=945
    P=f'M{x-w*.10},{t+h*.05} Q{x},{t-h*.06} {x+w*.10},{t+h*.05} L{x+w*.96},{b-h*.16} Q{x+w*1.06},{b} {x+w*.82},{b} L{x-w*.82},{b} Q{x-w*1.06},{b} {x-w*.96},{b-h*.16}Z'
    return f'<clipPath id="t"><path d="{P}"/></clipPath><path d="{P}" fill="#7A1626"/><g clip-path="url(#t)"><ellipse cx="{x}" cy="{t+h*.62}" rx="{w*.52}" ry="{h*.36}" fill="#12040A"/><ellipse cx="{x}" cy="{b+h*.10}" rx="{w*.66}" ry="{h*.27}" fill="#E8788A"/></g><path d="{P}" fill="none" stroke="{INK}" stroke-width="24" stroke-linejoin="round"/>'
closed=shut+f'<g transform="translate(0,-10)">{brow}</g>'
# 그늘진 얼굴로 씨익 웃는 표정 (사용자 참고 그림의 느낌): 눈 아래까지 살색 그늘, 곧게 치켜뜬 눈, 한쪽만 올라간 입
shade='<path d="M-126,-210 H2016 V842 C1560,874 1240,880 945,868 C650,880 330,874 -126,842Z" fill="#D69C8E"/><path d="M-126,-210 H2016 V330 C1500,400 390,400 -126,330Z" fill="#C4877C"/>'
ll='M1160,640 L1730,470'
eeye=(f'<clipPath id="h"><path d="{ll} L1790,900 L1130,900Z"/></clipPath><g clip-path="url(#h)"><path d="M1196,560 C1250,440 1330,392 1435,392 C1580,392 1684,480 1684,620 C1684,752 1570,826 1420,826 C1290,826 1196,740 1196,560Z" fill="#FFF7F2"/>'
 f'<path d="M1150,560 H1760 V556 L1160,722Z" fill="#CDB4B4"/>'
 f'<ellipse cx="1416" cy="652" rx="132" ry="140" fill="#B3202A"/><ellipse cx="1416" cy="690" rx="100" ry="92" fill="#E2483F"/><ellipse cx="1416" cy="660" rx="74" ry="80" fill="#7A121C"/><ellipse cx="1416" cy="656" rx="42" ry="52" fill="{INK}"/><path d="M1290,640 C1330,560 1500,520 1546,610 L1540,480 L1280,520Z" fill="#5A0E18" fill-opacity=".55"/><ellipse cx="1416" cy="652" rx="132" ry="140" fill="none" stroke="{INK}" stroke-width="14"/><ellipse cx="1370" cy="606" rx="22" ry="20" fill="#fff"/></g>'
 f'<path d="M1128,662 C1300,560 1520,474 1730,440 L1800,404 L1782,462 L1836,470 L1756,510 L1790,540 L1716,528 C1530,540 1330,598 1128,662Z" fill="{INK}" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/>'
 f'<path d="M1286,806 C1370,846 1500,842 1598,782" fill="none" stroke="{INK}" stroke-width="13" stroke-linecap="round"/>'
 '<path d="M1086,520 C1280,392 1500,300 1760,226 C1530,330 1310,430 1110,556 C1092,560 1078,540 1086,520Z" fill="#8A6A34" stroke="#4A3620" stroke-width="9" stroke-linejoin="round"/>')
S_='M640,1236 C800,1270 1060,1250 1262,1142 C1200,1290 1050,1360 890,1348 C770,1338 690,1296 640,1236Z'
smirk=f'<path d="{S_}" fill="#fff" stroke="{INK}" stroke-width="20" stroke-linejoin="round"/><path d="M716,1302 C860,1346 1040,1326 1186,1232 C1120,1316 1000,1356 890,1348 C820,1342 760,1326 716,1302Z" fill="#DDD3DA"/><path d="{S_}" fill="none" stroke="{INK}" stroke-width="20" stroke-linejoin="round"/><path d="M1234,1106 Q1278,1118 1292,1158 M618,1218 Q630,1232 652,1240 M860,1436 Q930,1450 990,1432" stroke="{INK}" stroke-width="15" fill="none" stroke-linecap="round"/>'
F=dict(smug=face(eeye,smirk,'',bl=shade))
for n,s in F.items(): open(f'f/{n}.html','w',encoding='utf8').write('<body style="margin:0;background:#FDE0CF">'+s)
