# 가게의 벽등과 탁자의 촛불. 벽등은 건물(Env_Shop)의 Lamps에서 벽등 하나를 떼어 낮춘 것이다. 샹들리에는 쓰지 않는다
# 자리는 Unity 월드 좌표 (x, y, z). 벽등의 y는 등의 가운데 높이이고, 네 번째 값은 Unity의 y 회전이다
import sys, os, math; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME+'/../마을', ME+'/../잠자리']
Y = .97                                          # 등의 가운데 높이. 1.4m 벽의 맨 위 보 바로 밑에 든다. 전에는 1.72
SPOT = ((-18.583, Y, -14.125, 0), (-9.43, Y, -14.125, 0), (-21.875, Y, -18.115, -90), (-6.125, Y, -18.115, 90), (-21.875, Y, -10.185, -90), (-6.125, Y, -10.185, 90))      # 모두 벽의 기둥 위 (split.posts)
WALL = [s[:3] for s in SPOT]
CANDLES = [(x+.5, .86, z+.1) for z in (-19.9, -23.3) for x in (-17.2, -14.2, -11.2)]      # 탁자 여섯. 가운데는 샌드위치가 놓이는 자리라 오른쪽으로 비킨다
WALL_LIGHT, CANDLE_LIGHT, SKY = (4.2, .85), (2.6, .7), 1.5      # 밤빛의 반지름(m)과 세기, 밤하늘 색을 밝히는 배수 (모두 임시)
def candle_model(b, r): from bed import candle; candle(b, 0, 0, 0, .1)
def lamp_mesh(g):      # 벽등 하나: 벽에 닿는 면의 가운데가 원점, 앞이 +y
    bpy, Vector, Matrix = g['bpy'], g['Vector'], g['Matrix']; import bmesh
    o = next(o for o in g['bring_in']('Env/Shop/Env_Shop.fbx') if o.name.startswith('Lamps')); me = o.data.copy(); me.transform(o.matrix_world); bm = bmesh.new(); bm.from_mesh(me)
    for q in [q for q in bpy.data.objects if q.name.split('.')[0] in ('Lamps',) or q.name.split('.')[0].startswith(('Wall_', 'Floor_', 'Signs', 'Pickup')) and q not in g['KEEP']]: bpy.data.objects.remove(q)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not (3.05 < v.co.x < 3.35 and -4.25 < v.co.y < -3.8 and 1.5 < v.co.z < 1.95)], context='VERTS')
    lo = [min(v.co[i] for v in bm.verts) for i in range(3)]; hi = [max(v.co[i] for v in bm.verts) for i in range(3)]; m = bpy.data.meshes.new('벽등'); bm.to_mesh(m); bm.free()
    m.transform(Matrix.Translation((-(lo[0]+hi[0])/2, -lo[1], -(lo[2]+hi[2])/2))); return m, [round(b-a, 3) for a, b in zip(lo, hi)]
def place(g):
    g['KEEP'] = set(g['bpy'].data.objects); m, size = lamp_mesh(g); print('RESULT 벽등 크기', size); m.materials.clear(); m.materials.append(g['toonmat']('벽등', g['tex']('Env/Shop/T_Shop_Lamps_Color.png'), 0)); Matrix = g['Matrix']
    for x, y, z, t in SPOT:
        o = g['bpy'].data.objects.new('벽등', m); g['sc'].collection.objects.link(o); g['outline'](o, .0105); o.matrix_world = Matrix.Translation(g['U'](x, y, z)) @ Matrix.Rotation(math.radians(-t), 4, 'Z')
    for i, (x, y, z) in enumerate(CANDLES): g['put'](g['rm'].make(candle_model), f'촛불{i}', x, z, 256, g['vg'].WOOD, line=.008, y=.75)
if __name__ == '__main__':      # 게임용 파일로 저장: blender -b --factory-startup -P 이파일
    sys.path.insert(0, ME+'/../뒤쪽건물'); import bpy, to_game, village as vg, rooms as rm; from mathutils import Matrix, Vector
    bpy.ops.wm.read_factory_settings(use_empty=True)
    def bring_in(p): b = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=to_game.SHOP+'/'+os.path.basename(p)); return [o for o in bpy.data.objects if o not in b]
    m, _ = lamp_mesh(dict(bpy=bpy, Vector=Vector, Matrix=Matrix, bring_in=bring_in, KEEP=set())); o = bpy.data.objects.new('벽등', m); bpy.context.scene.collection.objects.link(o); to_game.save('WallLamp', o, mat='M_Shop_Lamps')
    to_game.save('TableCandle', *vg.bake(rm.make(candle_model), 'Prop_TableCandle', 256, vg.WOOD))
