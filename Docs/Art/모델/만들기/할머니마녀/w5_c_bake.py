# 마녀를 숲 그림체로 다시 칠하기 3: 칠한 그림을 질감으로 되돌려 굽는다. 안 보이는 곳은 단색. 실행: python w5_c_bake.py <이 폴더> <body 또는 표정 이름>
import sys; sys.path.insert(0,sys.argv[1]); from lib import *
s=np.fromfile(D+'scr.raw',np.float32).reshape(2645,2064,4)[::-1]; o=np.load(D+'painted.npy'); mk=np.load(D+'mask.npy'); z=s[...,3]; H,W=z.shape
hx=lambda c: np.array([int(c[i:i+2],16) for i in(0,2,4)],np.float32)/255
def bake(raw,n,src,slot,out,flat):
    u=np.fromfile(D+raw,np.float32).reshape(n,n,4)[::-1]; g=(np.arange(n)+.5)/n; U,V=np.meshgrid(g,1-g); t=samp(src,U.ravel(),V.ravel()).reshape(n,n,3); inside=u[...,2]>0
    if flat: # 화면에 안 보이는 곳도 같은 단색으로
        l=t.mean(-1); w=t[...,0]-t[...,2]; nv=(l<.5); wh=~nv&(w<.105); dark=nv&(w>-.03)
        t[inside&nv&~dark]=hx('333F6E'); t[inside&wh]=hx('E9E3DD')
    else: # 얼굴 그림의 머리: 이목구비 바깥만 단색으로 (고개를 돌리면 보인다)
        l=t.mean(-1); w=t[...,0]-t[...,2]; c=abs(U-.5); d=1-V; t[(w<.105)&(l>.55)&((c>.26)|(d<.13)|((d>.6)&(c>.22)&(d<.74)))]=hx('E9E3DD')
    x=(u[...,0]*W).astype(int); y=((1-u[...,1])*H).astype(int); ok=inside&(x>=0)&(x<W)&(y>=0)&(y<H); X=np.clip(x,0,W-1); Y=np.clip(y,0,H-1)
    ok&=(s[Y,X,2]==slot)&mk[Y,X]&(abs(z[Y,X]-u[...,2])<.012)&(u[...,3]>.03); t[ok]=o[Y,X][ok]
    done=inside.copy()
    for _ in range(6):
        for ax,d in((0,1),(0,-1),(1,1),(1,-1)):
            q=np.roll(done,d,ax)&~done; t[q]=np.roll(t,d,ax)[q]; done|=q
    writepng(D+out,t); print(out,ok.sum()/max(1,inside.sum()))
body=lambda: bake('uv.raw',4096,np.load(D+'body.npy'),0,'T2_body.png',True)
def face(n):
    # 표정마다 눈·눈썹·입은 원래 그림, 머리와 가장자리만 새 칠 (mask가 그 자리만 담는다)
    bake('uvf.raw',2048,readpng(G+'T_Granny_Face_'+n+'.png'),1,'T2_face_'+n+'.png',False)
if sys.argv[2]=='body': body()
else: face(sys.argv[2])
