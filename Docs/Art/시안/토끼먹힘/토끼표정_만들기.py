# 토끼 표정 두 장: 당황(shock) → 공포(terror). 원래 얼굴의 코와 선 굵기에 맞춘다
BG='#d7d0c9'
I='#17110D'
def svg(b): return f'<body style="margin:0;background:{BG}"><svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024" stroke-linecap="round" stroke-linejoin="round">{b}</svg>'
nose=f'<path d="M460,756 Q490,744 520,756 Q518,784 490,798 Q462,784 460,756Z" fill="#C99184" stroke="{I}" stroke-width="7"/>'
def eye(x,rx,ry,p,dx=0,dy=0): return f'<ellipse cx="{x}" cy="640" rx="{rx}" ry="{ry}" fill="#fff" stroke="{I}" stroke-width="13"/><circle cx="{x+dx}" cy="{640+dy}" r="{p}" fill="#4A2F22"/><circle cx="{x+dx}" cy="{640+dy}" r="{p*.66}" fill="{I}"/><circle cx="{x+dx+p*.35}" cy="{640+dy-p*.4}" r="{p*.30}" fill="#fff"/>'
def sweat(x,y,s): return f'<path transform="translate({x},{y}) scale({s})" d="M0,-60 C-34,-6 -42,20 -32,42 C-18,64 18,64 32,42 C42,20 34,-6 0,-60Z" fill="#BFE6F7" stroke="#4E9CC4" stroke-width="8"/>'
shock=eye(262,108,128,46)+eye(762,108,128,46)+f'<path d="M150,452 Q236,398 334,424 M690,424 Q788,398 874,452" fill="none" stroke="{I}" stroke-width="20"/>'+nose+f'<ellipse cx="490" cy="862" rx="34" ry="40" fill="#5A1A22" stroke="{I}" stroke-width="11"/>'+sweat(902,520,.8)
gloom=''.join(f'<path d="M{x},120 V{y}" stroke="#3E4166" stroke-width="9" stroke-opacity=".75"/>' for x,y in((410,420),(450,470),(490,440),(530,480),(570,425)))
wob=f'M392,872 Q412,826 440,846 Q465,866 490,842 Q515,866 540,846 Q568,826 588,872 Q604,936 560,930 Q525,908 490,930 Q455,908 420,930 Q376,936 392,872Z'
terror=gloom+eye(262,124,146,20,16,4)+eye(762,124,146,20,-16,4)+f'<path d="M128,470 Q240,440 348,350 M676,350 Q784,440 896,470" fill="none" stroke="{I}" stroke-width="22"/><path d="M170,800 q30,16 60,6 M794,806 q30,10 60,-6" fill="none" stroke="{I}" stroke-width="8"/>'+nose+f'<path d="{wob}" fill="#5A1A22" stroke="{I}" stroke-width="12"/><path d="M462,850 L461,888 H489 L490,846 L491,888 H519 L518,850 Q505,860 490,844 Q475,860 462,850Z" fill="#fff" stroke="{I}" stroke-width="6"/>'+sweat(918,560,.95)+sweat(96,600,.8)+f'<path d="M150,742 q-14,40 4,62 q20,8 24,-16 q0,-26 -28,-46Z" fill="#BFE6F7" stroke="#4E9CC4" stroke-width="7"/>'
for n,b in dict(shock=shock,terror=terror).items(): open(f'h/{n}.html','w',encoding='utf8').write(svg(b))
