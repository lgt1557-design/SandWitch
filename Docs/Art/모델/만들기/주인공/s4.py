import sys;sys.path.insert(0,'C:/Users/503-18/AppData/Local/Temp/claude/s/897579937567/scratchpad')
from lib import *
bpy.ops.wm.open_mainfile(filepath=S+'s3.blend');o=bpy.data.objects['Hero'];o.data.polygons.foreach_set('use_smooth',[True]*len(o.data.polygons))
L=Lap(o);P=co(o);x,y,z=P.T;ax=abs(x);R=getattr_(o,'rest');f=getattr_(o,'neck');part=getattr_(o,'part');brow=getattr_(o,'brow')
side=ss(1.45,1.465,z)*np.maximum(ss(-.115,-.095,y)*ss(.085,.098,ax),ss(1.585,1.597,z))
side=np.maximum(side,ss(1.43,1.45,z)*ss(.07,.085,y));side[brow>.2]=0
Q=L.smooth(P,1200,w=side);disp=np.linalg.norm(Q-P,axis=1)
ear=ss(.004,.008,disp)*(ax>.095)*(y<.1)*(y>-.035);ear=np.minimum(1,L.smooth(ear,12)*1.6)
E=ear>.3
for _ in range(11): E=E|((L.avg(E.astype(float))>0)&(ax>.09))
for _ in range(9): E=E&~(L.avg((~E).astype(float))>0)
ear=np.maximum(ear,E*1.)
w=side*(1-ear);w=L.smooth(w,25)
# 목 이음새: 턱은 빼고
jaw=ss(-.045,-.075,y)*ss(1.335,1.345,z)
wn=(1-ss(.035,.07,abs(f-.005)))*(1-jaw)*(ax<.16);wn=L.smooth(wn,25)*(z>1.2)
wb=ss(.15,.5,brow)*.25
we=(1-ss(.8,1.3,np.hypot((ax-.053)/.04,(z-1.517)/.013)))*(y<-.05)*.5
wt=ss(.785,.80,ax)*.25;wt=np.maximum(wt,ss(.735,.75,ax)*(y<-.047)*.95)
P=L.smooth(P,300,w=np.maximum(w,wn));P=L.smooth(P,25,w=np.maximum(np.maximum(wb,we),wt));P=L.smooth(P,3);P=L.smooth(P,70,w=ss(.740,.752,ax)*(y<-.045)*1.)
wb2=L.smooth(ss(.1,.4,brow),6)*(y<-.06)*(z>1.54);wb2=ss(.05,.4,wb2)*.6;P=L.smooth(P,80,w=wb2)
wl=(1-ss(.5,1,np.sqrt(((ax-.112)/.035)**2+((z-1.330)/.03)**2+((y-.035)/.05)**2)))
P=L.smooth(P,350,w=wl)
setattr_(o,'ear',ear)
setco(o,P);bpy.ops.wm.save_as_mainfile(filepath=S+'s4.blend')
shot=studio()
shot('g0.png',(0,0,1.5),(0,-1,0),.45);shot('g1.png',(0,0,1.5),(.7,-1,.1),.45);shot('g2.png',(0,0,1.5),(1,0,0),.5);shot('g3.png',(0,0,1.45),(-.6,1,.2),.6)
shot('g4.png',(0,-.1,1.5),(.5,-1,.05),.22);shot('g5.png',(.78,.04,1.26),(0,0,1),.2)
