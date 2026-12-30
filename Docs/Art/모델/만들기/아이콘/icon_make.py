# 아이콘 그림과 비교 그림을 만든다. Chrome으로 찍는다. python icon_make.py 작업폴더 결과폴더 (작업폴더/icon 안에 witch_view.py로 찍은 w1.png(D), w2.png(E)가 있어야 한다)
import base64,subprocess,sys,re,os
SP,O=sys.argv[1:3]
b=lambda p:base64.b64encode(open(p,'rb').read()).decode()
INK='#1d1410'
src=open('Docs/UI/만들기/title_tpl.html',encoding='utf-8').read()
hat=re.search(r'const hat=k=>`(.*?)`;',src,re.S).group(1).replace('${INK}',INK)
H=lambda x,y,k:f'<g transform="translate({x} {y})">'+hat.replace('${k}',str(k))+'</g>'
def bg(c,d): return f'<rect x="20" y="20" width="984" height="984" rx="210" fill="{c}" stroke="{INK}" stroke-width="36"/><path d="M48 760V800a176 176 0 0 0 176 176H800a176 176 0 0 0 176-176V760a176 176 0 0 1-176 176H224a176 176 0 0 1-176-176Z" fill="{d}"/>'
def t(a,dy=0): return f'<text x="512" y="{850+dy}" font-size="760" text-anchor="middle" {a}>W</text>'
A=bg('#ffe2a0','#eebc62')+t(f'fill="{INK}" stroke="{INK}" stroke-width="120" stroke-linejoin="round"')+t('fill="#a8281f" stroke="#a8281f" stroke-width="34" stroke-linejoin="round"')+t('fill="#ff6a52"',-22)+H(500,400,3.5)
def W(n): return bg("#8fc46a","#6da34b")+f"<clipPath id=\"c\"><rect x=\"38\" y=\"38\" width=\"948\" height=\"948\" rx=\"192\"/></clipPath><image clip-path=\"url(#c)\" width=\"1024\" height=\"1024\" href=\"data:image/png;base64,{b(SP+chr(47)+chr(105)+chr(99)+chr(111)+chr(110)+chr(47)+n)}\"/>"
s=f'stroke="{INK}" stroke-width="30" stroke-linejoin="round" stroke-linecap="round"'
wave='M130 700'+''.join(f'q38 74 76 0' for _ in range(10))+'V640H130Z'
C=bg('#ffb35c','#e88f38')+f'''<path d="M150 720H874Q880 880 740 880H284Q144 880 150 720Z" fill="#d99a3c" {s}/>
<path d="{wave}" fill="#7cc242" {s}/><rect x="146" y="610" width="732" height="62" rx="31" fill="#e8483a" {s}/>
<path d="M140 560H884L800 625L716 560" fill="#ffd257" {s}/><path d="M140 560Q130 330 390 325H634Q894 330 884 560Q884 580 860 580H164Q140 580 140 560Z" fill="#e5a549" {s}/>
<path d="M205 500Q220 395 390 385" fill="none" stroke="#fff1cc" stroke-width="30" stroke-linecap="round"/>'''+H(530,365,3.1)
font=b('Assets/_Project/Art/Fonts/Jua-Regular.ttf')
def shot(svg,out,w,h=None,body=None):
    f=SP+'/icon/x.html'
    open(f,'w',encoding='utf-8').write(f'<!DOCTYPE html><meta charset=utf-8><style>@font-face{{font-family:Jua;src:url(data:font/ttf;base64,{font})}}body{{margin:0;font-family:Jua}}svg{{display:block}}svg text{{font-family:Jua}}</style>'+(body or f'<svg width={w} height={w} viewBox="0 0 1024 1024">{svg}</svg>'))
    subprocess.run(['C:/Program Files/Google/Chrome/Application/chrome.exe','--headless=new','--disable-gpu','--hide-scrollbars','--default-background-color=00000000','--allow-file-access-from-files','--virtual-time-budget=3000','--user-data-dir='+SP+'/icon/prof',f'--window-size={w},{h or w}','--screenshot='+out,'file:///'+f],stderr=subprocess.DEVNULL,stdout=subprocess.DEVNULL,timeout=40)
N=[('D_시작화면마녀_모자까지',W('w1.png')),('E_시작화면마녀_확정',W('w2.png'))]
for n,x in N: shot(x,f'{O}/{n}.png',1024)
im=lambda n,z:f'<img src="data:image/png;base64,{b(f"{O}/{n}.png")}" width={z} height={z} style="margin:10px">'
shot('',f'{O}/비교2.png',800,560,'<body style="background:#e9e9ee"><div style="display:flex">'+''.join(f'<div style="width:400px;text-align:center;font-size:30px">{n.replace("_",". ")}<br>{im(n,256)}<br>{im(n,64)}{im(n,48)}{im(n,32)}{im(n,16)}</div>' for n,_ in N)+'</div><div style="background:#202024;height:110px;display:flex;justify-content:space-around;align-items:center">'+''.join(im(n,48)+im(n,32) for n,_ in N)+'</div>')
