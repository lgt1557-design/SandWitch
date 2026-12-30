# 평판의 별(UI_Star.png)을 뽑는다. 저장소 맨 위에서 Blender의 파이썬으로 실행한다. 모양은 평판_tpl.html의 별과 같다.
import numpy as np, OpenImageIO as o
S=160; K=S/40; SS=4; N=S*SS
P=np.array([(20,3),(25.2,13.8),(37,15.4),(28.4,23.6),(30.5,35.4),(20,29.7),(9.5,35.4),(11.6,23.6),(3,15.4),(14.8,13.8)],float)
y,x=np.mgrid[0:N,0:N]; x=(x+.5)/N*40; y=(y+.5)/N*40
inside=np.zeros((N,N),bool); dist=np.full((N,N),99.)
for (ax,ay),(bx,by) in zip(P,np.roll(P,-1,0)):
    if ay!=by: inside^=((ay>y)!=(by>y))&(x<(bx-ax)*(y-ay)/(by-ay)+ax)
    dx,dy=bx-ax,by-ay; t=np.clip(((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy),0,1)
    dist=np.minimum(dist,np.hypot(x-ax-t*dx,y-ay-t*dy))
line=dist<1.7; a=(inside|line).astype(float); rgb=np.where(line[...,None],(61,40,20),(233,169,44)).astype(float)
down=lambda v:v.reshape(S,SS,S,SS,-1).mean((1,3))
A=down(a[...,None]); C=down(rgb*a[...,None])/np.maximum(A,1e-6); C[A[...,0]==0]=(61,40,20)
out=np.dstack([C,A*255]).round().astype(np.uint8)
b=o.ImageBuf(o.ImageSpec(S,S,4,o.UINT8)); b.set_pixels(o.ROI(),out); b.specmod().attribute('oiio:UnassociatedAlpha',1)
print(b.write('Assets/_Project/Art/UI/Icons/UI_Star.png'),b.geterror())
