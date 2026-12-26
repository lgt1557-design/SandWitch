import bpy,sys,numpy as np
a=sys.argv[sys.argv.index('--')+1:]; out,cols=a[0],int(a[1]); I=[]
for f in a[2:]:
    i=bpy.data.images.load(f); w,h=i.size; p=np.empty(w*h*4,np.float32); i.pixels.foreach_get(p); I.append(p.reshape(h,w,4)[::-1])
h,w=I[0].shape[:2]; r=-(-len(I)//cols); S=np.ones((r*(h+8),cols*(w+8),4),np.float32)
for k,p in enumerate(I): y,x=k//cols*(h+8),k%cols*(w+8); S[y:y+h,x:x+w]=p[:h,:w]
o=bpy.data.images.new('o',S.shape[1],S.shape[0]); o.pixels.foreach_set(S[::-1].ravel()); o.filepath_raw=out; o.file_format='PNG'; o.save()
