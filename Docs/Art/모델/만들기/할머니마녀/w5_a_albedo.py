# 마녀를 숲 그림체로 다시 칠하기 1: 대응표로 게임에서 본 그림을 만든다. 순서: w5_map → w5_a → w5_b → w5_c (body, Normal, Hungry, Happy, Angry, Eating). 실행: python w5_a_albedo.py <이 폴더>
import sys; sys.path.insert(0,sys.argv[1]); from lib import *
s=np.fromfile(D+'scr.raw',np.float32).reshape(2645,2064,4)[::-1]; u=np.fromfile(D+'uv.raw',np.float32).reshape(4096,4096,4)[::-1]
print('scr covered',(s[...,2]>=0).mean(),'uv covered',(u[...,2]>0).mean())
b=readpng(G+'T_Granny_Color.png'); f=readpng(G+'T_Granny_Face_Normal.png'); np.save(D+'body.npy',b); np.save(D+'face.npy',f); print(b.shape,f.shape)
a=np.full(s.shape[:2]+(3,),.8,np.float32); m=s[...,2]==0; a[m]=samp(b,s[m][:,0],s[m][:,1]); m=s[...,2]==1; a[m]=samp(f,s[m][:,0],s[m][:,1]); np.save(D+'albedo.npy',a); writepng(D+'albedo.png',a)
