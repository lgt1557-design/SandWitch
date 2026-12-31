# 이어 붙인 조리대를 게임의 조리대 카메라와 같은 각도로 찍는다. blender -b --factory-startup -P counter_rows_view.py -- 결과폴더 한 줄의 칸 수(3~6)
import sys, os
ARG = sys.argv[sys.argv.index('--')+1:]; OUTDIR, N = os.path.abspath(ARG[0]), int(ARG[1])
HERE = os.path.dirname(os.path.abspath(__file__)); sys.argv = ['x', '--', OUTDIR, 'A']; __file__ = os.path.join(HERE, 'counter12_view.py')
LOW_HEAD, LOW_TAIL = open(__file__, encoding='utf-8').read().split("if K=='지금':")
exec(compile(LOW_HEAD, '조리대12칸', 'exec'))
import counter_low as low, counter_rows as rows
ROOT = Matrix(); o, im = rows.bake(); SL, TOP, W = low.make(ct.V(), random.Random(3), '가', N); cut = rows.pieces(o); bpy.data.objects.remove(o); TM = toonmat('틀', im, 0)
bm = bmesh.new()      # 게임처럼 조각을 한 메시로 합친다
for name, move in rows.parts(N): me = cut[name].copy(); me.transform(Matrix.Translation((move - rows.left(N), 0, 0))); bm.from_mesh(me)
me = bpy.data.meshes.new('Body'); bm.to_mesh(me); me.materials.append(TM); o = bpy.data.objects.new('Body', me); sc.collection.objects.link(o); outline(o, LINE)
sc.render.resolution_x, sc.render.resolution_y = 1920, 2160
c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(37.6); a = math.radians(33); c.rotation_euler = Vector((0, math.cos(a), -math.sin(a))).to_track_quat('-Z', 'Y').to_euler(); c.location = (0, -3.069, 3.539)
K = f'줄_{N*3}칸'; exec(compile('BI=Matrix()' + LOW_TAIL.split('BI=Matrix()')[1].replace("'QWERASDFZXCV'", 'J'), '조리대12칸', 'exec'))
