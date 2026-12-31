# 물과 빵 모형을 지금 샌드위치 옆에 놓고 찍는다(게임과 같은 카메라 각도). 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/물과빵/waterbread_view.py -- 결과폴더
import sys, os; HERE_W = os.path.dirname(os.path.abspath(__file__)); PV = os.path.abspath(HERE_W+'/../손질/props_view.py')
OUT_W = os.path.abspath(sys.argv[sys.argv.index('--')+1]); sys.argv = ['x', '--', OUT_W, '물과빵']; __file__ = PV
T_ = open(PV, encoding='utf-8').read(); exec(compile(T_[:T_.index("if JOB[0] == '그릇'")], '손질 도구', 'exec'))
def put(f, pic, x, y, z, s=1., skip=()):
    for o in bring_in(f):
        if o.type != 'MESH': continue
        n = o.name.split('.')[0]
        if n in skip: bpy.data.objects.remove(o); continue
        o.data.materials.clear(); o.data.materials.append(toonmat(n+str(x), tex(pic), 0)); outline(o, .008/s); o.matrix_world = AT(x+(.07 if n == 'Bread' else 0), y, z+(.018 if n == 'Bread' else 0), s) @ o.matrix_world
ground('B48A5A'); game('Prop_Bar', 0, 0); H = 1.135
KEEP = ('BreadBottom', 'BreadTop', 'Lettuce', 'Tomato', 'Cheese')
for o in bring_in('Food/Sandwich_Baguette/Sandwich_Baguette.fbx'):
    n = o.name.split('.')[0]
    if o.type != 'MESH' or n not in KEEP: bpy.data.objects.remove(o) if o.type == 'MESH' else None; continue
    P = [o.matrix_world @ v.co for v in o.data.vertices]; print('RESULT', n, [round(max(p[i] for p in P)-min(p[i] for p in P), 3) for i in range(3)])
    o.data.materials.clear(); o.data.materials.append(toonmat(n, tex('Food/Sandwich_Baguette/Sandwich_Baguette_Toasted.png'), 0)); outline(o, .006)
    o.matrix_world = AT(.5, 0, H, 1.35) @ Matrix.Translation({'BreadTop': (0, 0, .075), 'Lettuce': (0, 0, .055), 'Tomato': (-.175, 0, .068), 'Cheese': (-.12, 0, .021)}.get(n, (0, 0, 0))) @ (Matrix.Rotation(math.pi, 4, 'X') if n == 'BreadTop' else Matrix())
D = 'Food/WaterBread/'
for x in (-.12, -.62): put(D+'Prop_WaterBread.fbx', D+'T_Food_WaterBread_Color.png', x, 0, H)
person('Witch', 1.3, 1.0, 0)
crop(1400, 800); near(0, 0, H, 1.3); shot(f'{OUTD}/가까이.png'); crop(1600, 900); near(0, 0, .8, 5); shot(f'{OUTD}/멀리.png')
