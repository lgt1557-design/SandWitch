# 팁 항아리 후보를 확정한 마을의 진열대에 놓고, 게임의 마을 카메라(55도, 27m)로 찍는다. blender -b --factory-startup -P jar_view.py -- 결과폴더 A|B|C
import sys,os; HERE_=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE_); __file__=os.path.join(HERE_,'goods_view.py'); T0=open(__file__,encoding='utf-8').read(); exec(compile(T0[:T0.index('w,f=gd.make(K)')],'마을 차리기','exec'))
import jar as jr
X,Y,Z=3.75,.91,4.15      # 게임의 임시 항아리 자리. 높이만 판에 닿게 낮췄다(판 윗면 0.91)
put(jr.make(K),'항아리'+K,X,Z,1024,gd.FOOD,line=.009,y=Y)
for who,x,z,t in (('Lady',4.3,1.9,-15),): r,m=guest(who,act='Idle',frame=1,color=1,face='Happy',w=.0115); r.location=U(x,.02,z); r.rotation_euler=(0,0,math.radians(t+180)); r.scale=r.scale*1.5
ph=math.radians(55); cam((0,27*math.sin(ph),1.3-27*math.cos(ph)),55,0); shot(f'{A_[0]}/항아리_마을_{K}.png')
cam((X+.25,3.6,Z-3.4),38,0,30); shot(f'{A_[0]}/항아리_가까이_{K}.png'); print('RESULT 끝',K)
