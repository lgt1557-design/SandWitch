# BBQ 후보를 게임의 15칸 야채 조리대에 담아 게임 카메라 각도로 찍는다. counter_low_view.py를 그대로 쓰고 BBQ 통만 바꾼다
# blender -b --factory-startup -P game_view.py -- <결과 폴더> <bbq.blend가 있는 폴더> <old|A|B|C>
import sys, os
OUT_G, SRC_G, PICK = sys.argv[sys.argv.index('--')+1:]; MINE = os.path.dirname(os.path.abspath(__file__)); LOWV = os.path.join(MINE, '..', '조리대12칸', 'counter_low_view.py')
sys.argv = ['x', '--', OUT_G, '가', '5']; __file__ = LOWV; code = open(LOWV, encoding='utf-8').read(); OUT_G, SRC_G = os.path.abspath(OUT_G), os.path.abspath(SRC_G)
code = code.replace("K = KIND_ if N == 4", "swap()\nK = KIND_ if N == 4").replace('"조리대_{K}", "낮은조리대_{K}"', '"조리대_{K}", "게임각도_"+PICK')
def swap():      # 가게의 15칸 배치로 바꾸고, BBQ만 후보를 놓는다
    global food, VEG
    VEG = dict(zip('QWERTASDFGZXCVB', ('Lettuce', 'Tomato', 'Onion', 'Jalapeno', 'Mushroom', 'Pickle', 'Cucumber', 'GreenPepper', 'Olive', 'Arugula', 'Mayo', 'HoneyMustard', 'SweetChilli', 'Avocado', 'BBQ')))
    for o in bring_in('Food/Food_Fresh/Food_Fresh.fbx'):
        if o.type == 'MESH': FR[o.name] = o; o.hide_render = True
    fm = real('새야채', tex('Food/Food_Fresh/Food_Fresh.png'), (1, 1, 1), (1, 1, 1), .45); base = food
    def food(n, mat, line=.0025):
        if n in FR:
            s = FR[n]; o = s.copy(); o.hide_render = False; o.data = o.data.copy(); o.data.materials.clear(); o.data.materials.append(fm); sc.collection.objects.link(o); o.matrix_world = mat @ s.matrix_world.to_3x3().to_4x4(); outline(o, line)
        elif n == 'Bin_BBQ' and PICK != 'old':
            with bpy.data.libraries.load(SRC_G+'/bbq.blend') as (a, b): b.objects = list(a.objects)
            root = next(o for o in b.objects if o.name.startswith('Bin_food_BBQ_'+PICK)); keep = {root, *root.children_recursive}
            for o in keep: sc.collection.objects.link(o)
            root.matrix_world = mat
        else: base(n, mat, line)
FR = {}
code = code.replace("exec(compile('BI=Matrix()' + tail", "tail = tail.replace(\"for k in 'QWERASDFZXCV'\", \"for k in 'B'\").replace(\"pos['S']\", \"pos['B']\")\nexec(compile('BI=Matrix()' + tail")
exec(compile(code, 'counter_low_view.py', 'exec'))
