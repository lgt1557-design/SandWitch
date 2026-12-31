# 화난 얼굴(UI_FaceAngry), 핏줄(UI_AngryVein), 김(UI_AngryPuff)을 뽑는다. 저장소 맨 위에서 Blender의 파이썬으로 실행한다.
# 얼굴은 인내심 막대의 UI_FaceHungry.png를 크게 다시 그리고 눈썹을 더한 것이다. 시안 Docs/UI/화난얼굴_시안.html의 2번.
import numpy as np, OpenImageIO as o
SS=4; INK=(29,20,16); RED=(214,41,26); FACE=(240,138,124)
def sheet(size,span):   # 가운데가 0인 좌표. span: 그림 한 변의 길이
    n=size*SS; y,x=np.mgrid[0:n,0:n]; return (x+.5)/n*span-span/2,(y+.5)/n*span-span/2,np.zeros((n,n,4))
def seg(x,y,a,b):
    dx,dy=b[0]-a[0],b[1]-a[1]; t=np.clip(((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy),0,1); return np.hypot(x-a[0]-t*dx,y-a[1]-t*dy)
def paint(c,mask,rgb): c[mask]=(*rgb,255)
def curve(x,y,p,q,r):   # 이차 곡선까지의 거리
    pts=[tuple((1-t)**2*np.array(p)+2*t*(1-t)*np.array(q)+t*t*np.array(r)) for t in np.linspace(0,1,13)]
    return np.minimum.reduce([seg(x,y,a,b) for a,b in zip(pts,pts[1:])])
def save(c,size,path,ink):
    c=c.reshape(size,SS,size,SS,4); a=c[...,3:].mean((1,3)); rgb=(c[...,:3]*c[...,3:]/255).mean((1,3))/np.maximum(a/255,1e-6); rgb[a[...,0]==0]=ink
    b=o.ImageBuf(o.ImageSpec(size,size,4,o.UINT8)); b.set_pixels(o.ROI(),np.dstack([rgb,a]).round().astype(np.uint8)); b.specmod().attribute('oiio:UnassociatedAlpha',1)
    print(path,b.write('Assets/_Project/Art/UI/Paper/'+path),b.geterror())
x,y,c=sheet(320,80); r=np.hypot(x,y)
paint(c,r<36,INK); paint(c,r<30,FACE)
for side in (-1,1):
    paint(c,np.hypot(x-side*11,y+5)<4.2,INK)
    paint(c,seg(x,y,(side*21,-19),(side*6,-11))<3,INK)
paint(c,curve(x,y,(-13,16),(0,4),(13,16))<2.8,INK)
save(c,320,'UI_FaceAngry.png',INK)
x,y,c=sheet(128,34)
for sx in (-1,1):
    for sy in (-1,1): paint(c,curve(x,y,(sx*12,sy*5),(sx*4,sy*4),(sx*5,sy*12))<2.6,RED)
save(c,128,'UI_AngryVein.png',RED)
x,y,c=sheet(128,40); d=np.minimum(np.hypot(x+6,y-3)-10,np.hypot(x-8,y+4)-7)
paint(c,d<0,INK); paint(c,d<-2.2,(255,255,255))
save(c,128,'UI_AngryPuff.png',INK)
