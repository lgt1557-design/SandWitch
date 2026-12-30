# 낮은 조리대 후보를 게임의 조리대 카메라(Lunch 씬 CounterCamera)와 같은 각도로 찍는다. 가게 칸 크기 480x1080의 두 배, 투명 배경.
# blender -b --factory-startup -P counter_low_view.py -- 결과폴더 지금|가|나|다 [칸 수]
import sys, os
ARG = sys.argv[sys.argv.index('--')+1:]; OUTDIR, KIND_ = os.path.abspath(ARG[0]), ARG[1]; N = int(ARG[2]) if len(ARG) > 2 else 4
HERE = os.path.dirname(os.path.abspath(__file__)); sys.argv = ['x', '--', OUTDIR, 'A']; __file__ = os.path.join(HERE, 'counter12_view.py')
LOW_HEAD, LOW_TAIL = open(__file__, encoding='utf-8').read().split("if K=='지금':")      # 불러온 쪽이 짧은 이름을 덮어쓰므로 겹치지 않는 이름을 쓴다
exec(compile(LOW_HEAD, '조리대12칸', 'exec'))      # 통, 뚜껑, 음식, 게임 재질을 읽는 부분
import counter_low as low
ROOT = Matrix(); b = ct.V()
if KIND_ == '지금': SL, _, W = ct.KINDS['A'](b, random.Random(3)); TOP = (0, .2, 1.145)      # Lunch 씬의 Board 자리
else: SL, TOP, W = low.make(b, random.Random(3), KIND_, N)
o, im = ct.bake(b, '조리대A' if KIND_ == '지금' else low.BAKE[KIND_], 2048 if N == 4 else 4096, {**ct.WOOD, 'crack': .1, 'thick': .0075}); o.data.materials.append(toonmat('틀', im, 0)); outline(o, LINE)
sc.render.resolution_x, sc.render.resolution_y = 960 if N == 4 else 1920, 2160
c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(37.6); a = math.radians(33); c.rotation_euler = Vector((0, math.cos(a), -math.sin(a))).to_track_quat('-Z', 'Y').to_euler(); c.location = (0, -3.069, 3.539)
K = KIND_ if N == 4 else f'{KIND_}_{N}칸'
tail = LOW_TAIL.split('BI=Matrix()')[1].replace("조리대_{K}", "낮은조리대_{K}")
exec(compile('BI=Matrix()' + tail, '조리대12칸', 'exec'))
bread = [o for o in sc.objects if o.type == 'MESH' and o.name.startswith('BreadBottom_White') and not o.hide_render]
for o in bread[:1]: v = [o.matrix_world @ p.co for p in o.data.vertices]; print('RESULT 빵 앞뒤 %.3f ~ %.3f, 폭 %.3f, 두께 %.3f' % (min(p.y for p in v), max(p.y for p in v), max(p.x for p in v)-min(p.x for p in v), max(p.z for p in v)-min(p.z for p in v)))
