# 거북이의 비율을 바꾸는 식. 모양(t1)과 뼈대(t3)가 똑같이 쓴다. 입력은 바닥이 z=0인 원본 자리
import numpy as np
def step(a,b,v): t=np.clip((v-a)/(b-a),0,1); return t*t*(3-2*t)
def warp(P):
    x,y,z=np.asarray(P,'d').T.copy(); a=abs(x); s=np.sign(x)
    shell=step(.015,.045,y)*step(.15,.19,z)*(1-step(.64,.66,z))*(1-step(.26,.28,a))      # 옛 등딱지는 새것 안으로 숨도록 줄인다
    arm=step(.13,.25,a)*step(.522,.535,z)*(1-step(.645,.655,z))*(1-shell)
    leg=(1-step(.17,.27,z))*(1-shell); head=step(.645,.675,z)
    # 몸통: 배를 앞으로 내밀고 옆으로 조금 넓게
    f=np.where(y<-.02,-.02+(y+.02)*1.22,y)-.022*np.exp(-((z-.36)/.13)**2)*np.exp(-(x/.14)**2)*step(.03,.08,-y)
    T=np.stack([x*1.09,f,z],1)
    k=1.12+.2*step(.03,.09,z); L=np.stack([s*(.128+(a-.128)*k),-.045+(y+.045)*k,z],1)
    k=1.5-.22*step(.30,.40,a); A=np.stack([x*.97,-.045+(y+.045)*k,.583+(z-.583)*k],1)
    k=np.where(y>-.05,1.42,1.1); H=np.stack([x*1.1,-.05+(y+.05)*k,.655+(z-.655)*1.08],1)
    O=np.stack([x*.86,.03+(y-.03)*.9,.415+(z-.415)*.86],1); m=lambda p,q,w: p*(1-w[:,None])+q*w[:,None]
    return m(m(m(m(T,L,leg),A,arm),H,head),O,shell)
