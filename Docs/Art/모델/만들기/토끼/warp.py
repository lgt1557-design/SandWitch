# 토끼의 비율을 바꾸는 식. 모양(h1)과 뼈대(h3)가 똑같이 쓴다. 입력은 바닥이 z=0인 원본 자리
import numpy as np
# 높이별 배율: 높이, 옆(x), 앞뒤(y)
FAT = np.array([(0,1.2,1.12),(.06,1.2,1.2),(.12,1.22,1.45),(.23,1.27,1.5),(.31,1.38,1.5),(.37,1.3,1.42),(.44,1.1,1.25),(.50,1,1.1),(1.1,1,1.1)])
def step(a,b,v): t=np.clip((v-a)/(b-a),0,1); return t*t*(3-2*t)
def warp(P):
    x,y,z=np.asarray(P,'d').T.copy(); arm=step(.10,.16,abs(x))*step(.36,.374,z)*(1-step(.462,.48,z))
    g=np.linspace(-.2,1.3,1501); k=np.exp(-(np.arange(-90,91)/30)**2/2); k/=k.sum()   # 배율이 꺾이는 곳을 둥글게
    sx,sy=[np.interp(z,g,np.convolve(np.pad(np.interp(g,FAT[:,0],FAT[:,i]),90,'edge'),k,'valid')) for i in(1,2)]
    bump=np.exp(-((z-.25)/.085)**2)*np.exp(-(x/.10)**2)*np.clip((-.055-y)/.07,0,1)
    bx=x*sx; by=-.05+(y+.05)*sy-.022*bump
    ax=np.sign(x)*(.10+(abs(x)-.10)*.93); ay=-.05+(y+.05)*1.18; az=.415+(z-.415)*1.18
    nx=bx*(1-arm)+ax*arm; ny=by*(1-arm)+ay*arm; nz=z*(1-arm)+az*arm
    h=step(.47,.51,z)
    hy=np.where(y>-.05,-.05+(y+.05)*1.3,y); hz=.475+(z-.475)*1.1; hz=np.where(z>.77,hz+(z-.77)*.15,hz)
    hx=x*1.1; hy=-.05+(hy+.05)*1.1
    return np.stack([nx*(1-h)+hx*h, ny*(1-h)+hy*h, nz*(1-h)+hz*h],1)
