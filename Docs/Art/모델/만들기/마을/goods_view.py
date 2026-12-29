# 진열대 물건 후보를 확정한 마을 모형(Env/Village의 게임용 파일) 안에 놓고 찍는다. blender -b --factory-startup -P goods_view.py -- 결과폴더 A|B|C
import sys,os; HERE_=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE_); sys.dont_write_bytecode=True
A_=sys.argv[sys.argv.index('--')+1:]; K=A_[1]; sys.argv=['x','--',A_[0],'B','A','광장']; __file__=os.path.join(HERE_,'village_view.py')
T_=open(__file__,encoding='utf-8').read(); exec(compile(T_[:T_.index("flat('풀밭'")]+T_[T_.index('def shopprop('):T_.index("if SIDE and")],'마을','exec'))
import goods as gd
DIRT_=tex('Env/Forest/T_Forest_Dirt.png')
def dirt(n,tint): i=bpy.data.images.new(n,*DIRT_.size); a=np.empty(len(DIRT_.pixels),np.float32); DIRT_.pixels.foreach_get(a); a=a.reshape(-1,4); a[:,:3]*=tint; i.pixels.foreach_set(a.ravel()); i.update(); return i
def place(f,x=0,z=0):
    for o in bring_in(f'Env/Village/{f}.fbx'):
        if o.type!='MESH': continue
        n=o.data.materials[0].name.split('.')[0].replace('M_Village_',''); im=dirt(n,(.50,.84,.56)) if n=='Grass' else dirt(n,(.74,.74,.74)) if n=='Dirt' else tex('Env/Shop/T_Shop_Signs_Color.png') if 'Signs' in n else tex(f'Env/Village/T_Village_{n}_Color.png'); o.data.materials[0]=toonmat(n,im,0)
        if n in('Grass','Dirt','Plaza'): o.data.materials[0].use_backface_culling=False
        else: outline(o,LINE)
        o.matrix_world=Matrix.Translation(U(x,0,z))@o.matrix_world
for a in (('Env_VillageGround',),('Prop_ShopFront',-4.2,5),('Prop_Well',.4,-.6),('Prop_Stall',5.6,4.2),('Prop_HouseL',-12.8,6),('Prop_HouseR',14,6),('Prop_Bench',-8.2,.6),('Prop_LampPost',-10.4,3.6),('Prop_LampPost',9.6,3.4),('Prop_Barrel',2,4.7),('Prop_Crate',9,4.7)): place(*a)
w,f=gd.make(K); put(w,'물건틀'+K,5.6,4.2,2048,vg.WOOD,line=.009); put(f,'물건'+K,5.6,4.2,2048,gd.FOOD,line=.008)

for who,x,z,t in (('Lady',4.4,1.9,-15),('Farmer',8.0,1.5,20)): r,m=guest(who,act='Idle',frame=1,color=1,face='Happy',w=.0115); r.location=U(x,.02,z); r.rotation_euler=(0,0,math.radians(t+180)); r.scale=r.scale*1.5      # 가게에서 정한 새 크기
ph=math.radians(58)
cam((0,27*math.sin(ph),1.3-27*math.cos(ph)),58,0); shot(f'{A_[0]}/물건_마을_{K}.png')
cam((5.5,5.3,-1.6),38,0,38); shot(f'{A_[0]}/물건_가까이_{K}.png')
print('RESULT 끝',K)
