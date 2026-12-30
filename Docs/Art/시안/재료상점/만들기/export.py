# 확정한 것(상점 B, 손질대 C)을 게임용 파일로 저장한다. blender -b --factory-startup -P export.py -- MeatShop|VegShop|MeatPrep|VegPrep
# 상점은 Env/Village, 손질대는 Env/Shop. 재질과 .meta는 바(Prop_Bar)의 것을 본떠 만든다. 다시 뽑아도 guid가 같다
import sys, os, uuid; HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE+'/../../../../..'); sys.path[:0] = [HERE, ROOT+'/Docs/Art/모델/만들기/마을']; sys.dont_write_bytecode = True
import bpy, shops as sh, village as vg, goods as gd; from bar_export import export
ART = ROOT+'/Assets/_Project/Art/Env'; SRC = ART+'/Shop/'
WHAT = {'MeatShop': ('Village', sh.shop_B, ('고기', 4.2), {}), 'VegShop': ('Village', sh.shop_B, ('야채', 4.2), {'jar': True}), 'MeatPrep': ('Shop', sh.prep_C, ('고기',), {}), 'VegPrep': ('Shop', sh.prep_C, ('야채',), {})}
BAR_FBX, BAR_TEX, BAR_MAT = 'fa48200113864851b62a15dd2b44d01a', '32fe485ec7e64c2998aac3ec2341cc4d', '603d1d4845444ea99501296ac7f1b200'
ENTRY = "  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: M_Shop_Bar\n    second: {fileID: 2100000, guid: %s, type: 2}\n" % BAR_MAT
gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'foodshop/'+n).hex
def meta(src, dst, *ab):
    t = open(SRC+src, encoding='utf-8').read()
    for a, b in ab: assert a in t, a; t = t.replace(a, b)
    open(dst, 'w', encoding='utf-8', newline='\n').write(t)
name = sys.argv[-1]; area, fn, a, k = WHAT[name]; OUT = f'{ART}/{area}'
bpy.ops.wm.read_factory_settings(use_empty=True); L, mats = [], []
for part, b, size, style in zip(('', 'Cloth', 'Food'), sh.make(fn, *a, **k), (2048, 512, 2048) if area == 'Village' else (1024, 256, 1024), (vg.WOOD, vg.CLOTH, gd.FOOD)):
    if not b.v: continue
    n = name+part; m, t = f'M_{area}_{n}', f'T_{area}_{n}_Color'; o, im = vg.bake(b, n, size, style); o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new(m)); L.append(o); mats.append(m)
    im.filepath_raw = f'{OUT}/{t}.png'; im.file_format = 'PNG'; im.save()
    meta('T_Shop_Bar_Color.png.meta', f'{OUT}/{t}.png.meta', (BAR_TEX, gid(t)))
    meta('Materials/M_Shop_Bar.mat', f'{OUT}/Materials/{m}.mat', ('M_Shop_Bar', m), (BAR_TEX, gid(t))); meta('Materials/M_Shop_Bar.mat.meta', f'{OUT}/Materials/{m}.mat.meta', (BAR_MAT, gid(m)))
export(L, f'{OUT}/Prop_{name}.fbx'); meta('Prop_Bar.fbx.meta', f'{OUT}/Prop_{name}.fbx.meta', (ENTRY, ''.join(ENTRY.replace('M_Shop_Bar', m).replace(BAR_MAT, gid(m)) for m in mats)), (BAR_FBX, gid('Prop_'+name)))
print('RESULT 저장', name, mats)
