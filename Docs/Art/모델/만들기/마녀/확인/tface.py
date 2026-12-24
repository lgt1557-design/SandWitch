src=open('comp5.py',encoding='utf-8').read(); exec(src[:src.index('rows=[')])
c=rd(D+'확정_금발붉은띠.png',1536,1152); t=rd(D+'새마녀_T자세_1.png',1024,1024); sk=np.array([253,224,207.])
def part(x0,y0,x1,y1,flip=False):
    p=c[y0:y1,x0:x1]; a=np.clip((np.abs(p-sk).max(2)-14)/22,0,1)[...,None]; q=np.dstack([p*a,a*255]); return q[:,::-1] if flip else q
S=.52; cx,cy=460,440; tx,ty=505,228                    # 그림의 눈 사이 → 빈 얼굴의 눈 자리
def put(q,x0,y0):
    h,w=round(q.shape[0]*S),round(q.shape[1]*S)
    r=np.frombuffer(ff(q,'rgba',['-vf',f'scale={w}:{h}:flags=area','-f','rawvideo','-pix_fmt','rgba','-']),np.uint8).reshape(h,w,4).astype(np.float32)
    X,Y=round(tx+(x0-cx)*S),round(ty+(y0-cy)*S); d=t[Y:Y+h,X:X+w]; d[:]=d*(1-r[...,3:]/255)+r[...,:3]
put(part(352,396,428,476),352,396); put(part(498,396,586,476),498,396); put(part(425,512,510,540),425,512)
put(part(498,360,580,386),498,360); put(part(498,360,580,386,True),2*cx-580,360)
ff(t,'rgb24',['tface.png'])
