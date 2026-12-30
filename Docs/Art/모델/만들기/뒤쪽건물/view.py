# 가게를 게임 카메라로 찍는다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 결과폴더 할일   (할일: 앞 | 뒤)
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); MV = os.path.abspath(os.path.join(HERE_, '../마을')); sys.path[:0] = [HERE_, MV]; sys.dont_write_bytecode = True
A_ = sys.argv[sys.argv.index('--')+1:]; OUTD = os.path.abspath(A_[0]); JOB = A_[1].split(':'); os.makedirs(OUTD, exist_ok=True)
sys.argv = ['x', '--', OUTD, 'B', 'A', '광장']; __file__ = os.path.join(MV, 'goods_view.py'); T0 = open(__file__, encoding='utf-8').read()
exec(compile(T0[:T0.index("for a in (('Env_VillageGround'")], '마을 도구', 'exec'))
def game(f, x, z, turn=0, skip=(), y=0):      # Env/Shop의 파일을 그대로 읽는다
    for o in bring_in(f'Env/Shop/{f}.fbx'):
        if o.name.split('.')[0] in skip: bpy.data.objects.remove(o); continue
        if o.type != 'MESH': continue
        n = o.data.materials[0].name.split('.')[0][2:]; o.data.materials[0] = toonmat(o.name, tex(f'Env/Shop/T_{n}_Color.png'), 0)
        if not o.name.startswith(('Floor', 'Entry_Floor', 'Entry_Rug')): outline(o, .0105)
        o.matrix_world = Matrix.Translation(U(x, y, z)) @ Matrix.Rotation(math.radians(-turn), 4, 'Z') @ o.matrix_world
def person(who, x, z, t=0):
    r, m = guest(who, act='Idle', frame=1, color=1, face='Happy', w=.0115); r.location = U(x, .02, z); r.rotation_euler = (0, 0, math.radians(t+180)); r.scale = r.scale*1.5
def shop():
    game('Env_Shop', -14, -18.3, skip=('Wall_Front', 'Signs', 'Wall_Mid', 'Pickup')); game('Prop_ShopEntry', -14, -18.3)
    game('Prop_Bar', -13.7, -16.31); game('Prop_BreadShelf', -21.37, -15, 90)
    for x in (-16.8, -13.8, -10.8): game('Prop_GuestTable', x, -20.6)
FRONT, BACK = (-14, 16.23, -30.66), (-14, 16.23, -20.7)
def look(at, name): cam(at, 55, 0, 35); shot(f'{OUTD}/{name}.png')
if JOB[0] in ('앞', '뒤'):
    shop()
    for f, x, z in (('Prop_MeatPrep', -20.5, -4.75), ('Prop_VegPrep', -18.4, -4.75), ('Prop_Bed', -8, -5.2)): game(f, x, z)
    person('Witch', -14, -9.5 if JOB[0] == '뒤' else -15.3); look(BACK if JOB[0] == '뒤' else FRONT, '건물_'+JOB[0])
print('RESULT 끝', ':'.join(JOB))
