t=open('C:/SandWitch/SandWitch_Unity/Docs/UI/연못점수판_시안.html',encoding='utf8').read()
js=t[t.index('<script>')+8:t.index('let H=1')]
P={'Sign_Hare':(-75,-190,150,204,"post(3,0,-88,18,90)+face('h',0,-139,1.05)+plank(7,-62,-128,124,92,5)"),
'Sign_Turtle':(-75,-190,150,204,"post(4,0,-88,18,90)+face('t',0,-130,1.05)+plank(8,-62,-122,124,92,5)"),
'Sign_Page':(-56,-6,118,92,"(seed=11,sheet(-50,0,100,72))"),
'Sign_Pin':(-8,-8,16,16,"dot(0,0,5,INK)+dot(-1,-1,3,'#c9473a')"),
'Sign_Ripple':(-36,-8,72,34,"ring(0,18)")}
for n,(x,y,w,h,e) in P.items():
    open(n+'.html','w',encoding='utf8').write(f'<!DOCTYPE html><meta charset=utf-8><style>body{{margin:0;background:transparent}}svg{{display:block}}</style><svg id=o width={w*4} height={h*4} viewBox="{x} {y} {w} {h}"></svg><script>{js};o.innerHTML=({e}){".replaceAll('opacity=\".3\"','opacity=\"0\"')" if n[5:] in ('Hare','Turtle') else ''}</script>')
    print(n,w*4,h*4)
