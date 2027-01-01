# 불량배(Characters/Thug)를 가게 손님 옆에 같은 키로 세운다. blender -b --factory-startup -P thug_compare.py -- <그림 폴더> compare|boss
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.abspath(sys.argv[sys.argv.index('--')+1]).replace('\\', '/'); WHAT = sys.argv[-1]
exec(open(HERE_+'/kit.py', encoding='utf8').read()); exec(open(HERE_+'/people.py', encoding='utf8').read()); T_ = ART+'Characters/Thug/'; old = set(bpy.data.actions); ob = fbx(T_+'Char_Thug.fbx'); A = [a for a in bpy.data.actions if a not in old and a.name.endswith('|Idle')][0]; rig = next(o for o in ob if o.type == 'ARMATURE'); rig.animation_data_create(); rig.animation_data.action = A; rig.animation_data.action_slot = A.slots[0]; sc.frame_set(1); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
PROP = {'M_Prop_Iron': '8B9096', 'M_Prop_Leather': '6B4629', 'M_Prop_LeatherLight': '9A6B40', 'M_Prop_Wood': '8A5E38', 'M_Prop_WoodDark': '5E3E25', 'M_Prop_Blade': 'B9BEC4', 'M_Prop_Feather': 'E8E0CC', 'M_Prop_String': 'D8CDB4'}
def lit(name, tex=None, col='FFFFFF'):      # 밤 전투에서처럼 부드러운 명암
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .9; b.inputs['Specular IOR Level'].default_value = .1; b.inputs['Base Color'].default_value = (*lin(hx(col)), 1); b.inputs['Emission Color'].default_value = (*lin(hx(col)), 1); b.inputs['Emission Strength'].default_value = .5      # 사방에서 오는 빛 대신
    if tex: i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(tex); [t.links.new(i.outputs[0], b.inputs[q]) for q in ('Base Color', 'Emission Color')]
    return m
def thug(x, s, turn, pen, keep):
    out = []; t = math.radians(turn); c, q = math.cos(t), math.sin(t); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]])
    for o in ob:
        if o.type != 'MESH' or not any(k in o.name for k in keep): continue
        e = o.evaluated_get(dg); k = bpy.data.objects.new('tmp', bpy.data.meshes.new_from_object(e)); k.matrix_world = e.matrix_world; names = [m.name.split('.')[0] for m in o.data.materials]; v, n, uv, mi = tris(k); clear_(k)
        for i, nm in enumerate(names):
            g = mi == i
            if not g.any(): continue
            m = (toon(f'B{pen}{x}', T_+'T_Thug_Color.png', shade=SHADE, edge=.06, shadow=0) if pen else lit(f'B{pen}{x}', T_+'T_Thug_Color.png')) if nm == 'M_Thug' else (paint(PROP[nm], mix_((PROP[nm], '3A2A22'))) if pen else lit(nm+str(x), None, PROP[nm]))
            out.append(soup(f'B_{o.name}_{i}_{x}', v[g] @ Z.T*s+np.array((x, 0, 0)), n[g] @ Z.T, uv[g] if nm == 'M_Thug' else None, m, True, 1.3 if pen else 0).name)
    return out
bd = next(o for o in ob if o.name == 'Char_Thug_Body'); e = bd.evaluated_get(dg); H = max((e.matrix_world @ v.co).z for v in e.data.vertices); print('RESULT 불량배 키', round(H, 2)); K = 1.58/H
[setattr(o, 'hide_render', True) for o in ob]; wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1)
def shade(x): return quad('그늘', [(x+.42*math.cos(t), .22*math.sin(t), .004) for t in np.linspace(0, TAU, 40)[:-1]], '8D7E62')
V = lambda w, h: ((0, -16, 2.35), (0, 16, -1.52), 2*math.degrees(math.atan(h/16)), 0); keep = ('Body', 'Helmet', 'Wrap', 'Dagger'); base = [quad('바닥', [(-9, -3, 0), (9, -3, 0), (9, 6, 0), (-9, 6, 0)], 'A89878')]
if WHAT == 'compare':
    L = base+shopper('Farmer', -2.5, 0, 0, 1.5, 12)+shopper('OldMan', -1.25, 0, 0, 1.5, 12)+thug(0, K, 12, False, keep)+thug(1.25, K, 12, True, keep); stand(24); L += place_lord(make_thug(0, '욕심'), 't0', 1.55, (2.5, 0, .10), math.radians(12)); L += [shade(-2.5+1.25*i) for i in range(5)]; snap('compare', L, False, V(0, 1.10), (2400, 800))
else:
    stand(24); L = base+place_lord(make_thug(1, '욕심'), 'c1', 1.55, (-2.1, 0, .10), math.radians(12))+place_lord(make_boss('욕심'), 'c2', 1.75, (-.75, 0, .11), math.radians(12), 1.10)
    L += place_lord(make_thug(2, '욕심'), 'c3', 1.55, (.75, 0, .10), math.radians(12)); stand(32); L += place_lord(make_chief('욕심'), 'c4', 1.86, (2.12, 0, .12), math.radians(12), 1.28); L += [shade(x) for x in (-2.1, -.75, .75, 2.12)]; snap('boss', L, False, V(0, 1.22), (2000, 800))
