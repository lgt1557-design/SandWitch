# 내보낸 Food_Sea.fbx를 다시 불러와 게임 카메라·게임 조리대에 놓고 지금 재료(Food_Basic.fbx)와 나란히 찍는다. 저장소 맨 위에서 실행한다.
# 실행: blender -b --factory-startup -P <이 파일> -- <Food_Sea가 있는 폴더> <저장할 그림>
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, '조리대게이지홈'))
from stage import *
DIR, SHOT = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--')+1:][:2]); BASIC = os.path.abspath('Assets/_Project/Art/Food/Food_Basic')
sc = reset(); woods = wood(); counter(woods)
def food(name, path):   # Toon Prop의 음식 값: 왼쪽 절반 = 밝은 색, 오른쪽 절반 = 그늘 색, _ShadeEdge 0.45, 드리운 그림자 0.5
    m = bpy.data.materials.new(name); m.use_nodes = True; m.use_backface_culling = True; t = m.node_tree; t.nodes.clear(); n, l = t.nodes.new, t.links.new; img = bpy.data.images.load(path)
    col = []
    for off in (0, .5):
        tex, uv, mp = n('ShaderNodeTexImage'), n('ShaderNodeUVMap'), n('ShaderNodeMapping'); tex.image = img; tex.interpolation = 'Closest'; mp.inputs['Location'].default_value = (off, 0, 0); l(uv.outputs[0], mp.inputs[0]); l(mp.outputs[0], tex.inputs[0]); col.append(tex.outputs[0])
    g, d, s = n('ShaderNodeNewGeometry'), n('ShaderNodeVectorMath'), n('ShaderNodeMath'); d.operation = 'DOT_PRODUCT'; d.inputs[1].default_value = SUN; l(g.outputs['Normal'], d.inputs[0]); s.operation = 'GREATER_THAN'; s.inputs[1].default_value = .45; l(d.outputs['Value'], s.inputs[0])
    x = n('ShaderNodeMix'); x.data_type = 'RGBA'; l(s.outputs[0], x.inputs[0]); l(col[1], x.inputs[6]); l(col[0], x.inputs[7]); e, o = n('ShaderNodeEmission'), n('ShaderNodeOutputMaterial'); l(x.outputs[2], e.inputs[0]); l(e.outputs[0], o.inputs[0]); return m
def load(path, mat):
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=path); bpy.context.view_layer.update(); out = {}
    for o in [o for o in bpy.data.objects if o not in before]:
        me = o.data.copy(); me.transform(o.matrix_world); me.materials.clear(); me.materials.append(mat); out[o.name.split('.')[0]] = me; bpy.data.objects.remove(o)
    return out
M = {**load(BASIC+'/Food_Basic.fbx', food('Basic', BASIC+'/Food_Basic.png')), **load(DIR+'/Food_Sea.fbx', food('Sea', DIR+'/Food_Sea.png'))}
turn = GAME.to_3x3(); R2 = math.sqrt(.5); tilt = lambda q: Vector((q[0], (q[1]-q[2])*R2, (q[1]+q[2])*R2)); BROWN = flat('Brown', (.0395, .0116, .006), True)
def show(name, mw, px=1.4):
    o = bpy.data.objects.new(name, M[name].copy()); sc.collection.objects.link(o); o.matrix_world = mw; bpy.context.view_layer.update(); k = outline(o, px); k.data.materials.clear(); k.data.materials.append(BROWN); o.visible_shadow = False
rows = ((1.224, .965, .082, ('SmokedSalmon', 'Crab', 'Shrimp', 'Ham')), (1.168, .801, .246, ('Bacon', 'Cheddar', 'Pepperoni', 'Salami')), (1.057, .637, .41, ('Turkey', 'Chicken', 'RoastBeef', 'American')))
for r, (x, y, z, names) in enumerate(rows):
    for i, n in enumerate(names):
        at = Vector((x-.2226*i, y, z)); mv, mn, muv, ms = unity_mesh(INK+f'Counter_Ink_Bin{(i+r) % 3}.asset')
        outline(put(f'Bin{r}{i}', [GAME @ (at+tilt(tuple(map(float, q)))) for q in mv], ms[0], [woods['Tray']], muv, [turn @ tilt(tuple(map(float, q))) for q in mn]))
        B = Matrix([[*(turn @ tilt((-1, 0, 0))), 0], [*(turn @ tilt((0, 0, -1))), 0], [*(turn @ tilt((0, 1, 0))), 0], [0, 0, 0, 1]]).transposed()   # Blender (x, y, z) = Unity (-x, z, -y)
        show('Bin_'+n, Matrix.Translation(GAME @ at) @ B)
for i, n in enumerate(('SmokedSalmon', 'Crab', 'Shrimp')):   # 펼친 빵에 두 몫 (SandwichModel과 같은 자리: 간격 0.188, 높이 0.002)
    c = EYE+ray(640+330*i, 665)*3.86; F = Matrix.Translation(c); show('BreadBottom_White', F @ Matrix.Translation((0, 0, .054)))
    T = F @ Matrix.Translation((0, .09, .054)) @ Matrix.Rotation(math.radians(17), 4, 'X') @ Matrix.Translation((0, .083, 0)); show('BreadTop_White', T)
    for k in (-.5, .5): show('One_'+n, T @ Matrix.Translation((k*.188, 0, .002)))
for me in M.values(): bpy.data.meshes.remove(me)
sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.85, .72, .5, 1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = 1; sc.render.film_transparent = False
sc.render.filepath = SHOT; bpy.ops.render.render(write_still=True); print('DONE')
