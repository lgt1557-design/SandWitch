# 물과 빵 모형을 지금 샌드위치 옆에 놓고 찍는다(게임과 같은 카메라 각도). 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/물과빵/waterbread_view.py -- 결과폴더
import sys, os; HERE_W = os.path.dirname(os.path.abspath(__file__)); PV = os.path.abspath(HERE_W+'/../손질/props_view.py')
OUT_W = os.path.abspath(sys.argv[sys.argv.index('--')+1]); sys.argv = ['x', '--', OUT_W, '물과빵']; __file__ = PV
T_ = open(PV, encoding='utf-8').read(); exec(compile(T_[:T_.index("if JOB[0] == '그릇'")], '손질 도구', 'exec'))
ground('B48A5A'); game('Prop_Bar', 0, 0); H = 1.135
PIC = tex('Food/Sandwich_Baguette/Sandwich_Baguette_Toasted.png'); FLIP = Matrix.Rotation(math.pi, 4, 'X')
def baguette(M, parts, line):      # parts: 조각의 이름과 놓는 자리. 위쪽 빵은 뒤집어 덮는다
    for o in bring_in('Food/Sandwich_Baguette/Sandwich_Baguette.fbx'):
        n = o.name.split('.')[0]
        if n not in parts:
            if o.type == 'MESH': bpy.data.objects.remove(o)
            continue
        o.data.materials.clear(); o.data.materials.append(toonmat(n, PIC, 0)); outline(o, line); o.matrix_world = M @ Matrix.Translation(parts[n]) @ (FLIP if n == 'BreadTop' else Matrix()) @ o.matrix_world      # 파일이 가진 방향을 지우면 빵이 옆으로 선다
for o in bring_in('Food/SandwichTray/Prop_SandwichTray.fbx'):
    if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(toonmat('샌드위치 쟁반', tex('Food/SandwichTray/T_Food_SandwichTray_Color.png'), 0)); outline(o, .008); o.matrix_world = AT(.62, 0, H) @ o.matrix_world
baguette(AT(.62, 0, H+.022, 1.12), {'BreadBottom': (0, 0, 0), 'BreadTop': (0, 0, .075), 'Lettuce': (0, 0, .055), 'Tomato': (-.175, 0, .068), 'Cheese': (-.12, 0, .021)}, .006)
SMALL, SPOT, CLOSED = .58, (.115, 0, .022), .05      # WaterBreadSetup의 값과 같다(Unity의 x는 여기의 -x)
for x in (-.2, -.9):
    for o in bring_in('Food/WaterBread/Prop_WaterBread.fbx'):
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(toonmat('쟁반'+str(x), tex('Food/WaterBread/T_Food_WaterBread_Color.png'), 0)); outline(o, .008); o.matrix_world = AT(x, 0, H) @ o.matrix_world
    baguette(AT(x+SPOT[0], SPOT[1], H+SPOT[2], SMALL), {'BreadBottom': (0, 0, 0), 'BreadTop': (0, 0, CLOSED)}, .011)
person('Witch', 1.3, 1.0, 0)
crop(1400, 800); near(0, 0, H, 1.3); shot(f'{OUTD}/가까이.png'); crop(1600, 900); near(0, 0, .8, 5); shot(f'{OUTD}/멀리.png')
