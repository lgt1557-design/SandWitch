# 확정한 우물(B)과 진열대(A)를 게임용 파일로 저장한다. 진열대 위의 물건은 임시라 넣지 않는다. blender -b --factory-startup -P village_export.py
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ME); sys.dont_write_bytecode = True
import bpy, uuid, random, village as vg; from bar_export import export
ART = os.path.abspath(ME + '/../../../../../Assets/_Project/Art/Env'); OUT = ART + '/Village'; os.makedirs(OUT + '/Materials', exist_ok=True)
gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'village/' + n).hex      # 다시 뽑아도 같은 guid
def text(p, t): open(p, 'w', encoding='utf-8', newline='\n').write(t)
def meta(src, dst, *ab):
    t = open(ART + '/Shop/' + src, encoding='utf-8').read()
    for a, b in ab: assert a in t, a; t = t.replace(a, b)
    text(OUT + '/' + dst, t)
BAR_FBX, BAR_TEX, BAR_MAT = 'fa48200113864851b62a15dd2b44d01a', '32fe485ec7e64c2998aac3ec2341cc4d', '603d1d4845444ea99501296ac7f1b200'
ENTRY = "  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: M_Shop_Bar\n    second: {fileID: 2100000, guid: %s, type: 2}\n" % BAR_MAT
def save(fbx, parts):      # parts = [(이름, 모형, 그림 크기, 칠하는 법)]
    L = []
    for n, b, size, style in parts:
        o, im = vg.bake(b, n, size, style); m = 'M_Village_' + n; o.data.materials.append(bpy.data.materials.new(m)); L.append(o)
        im.filepath_raw = f'{OUT}/T_Village_{n}_Color.png'; im.file_format = 'PNG'; im.save()
        meta('T_Shop_Bar_Color.png.meta', f'T_Village_{n}_Color.png.meta', (BAR_TEX, gid('T' + n)))
        meta('Materials/M_Shop_Bar.mat', f'Materials/{m}.mat', ('M_Shop_Bar', m), (BAR_TEX, gid('T' + n))); meta('Materials/M_Shop_Bar.mat.meta', f'Materials/{m}.mat.meta', (BAR_MAT, gid(m)))
    export(L, f'{OUT}/{fbx}.fbx'); meta('Prop_Bar.fbx.meta', fbx + '.fbx.meta', (ENTRY, ''.join(ENTRY.replace('M_Shop_Bar', 'M_Village_' + p[0]).replace(BAR_MAT, gid('M_Village_' + p[0])) for p in parts)), (BAR_FBX, gid(fbx)))
bpy.ops.wm.read_factory_settings(use_empty=True)
for p, n in ((OUT, 'Village'), (OUT + '/Materials', 'Materials')): text(p + '.meta', f'fileFormatVersion: 2\nguid: {gid("폴더" + n)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
w = vg.V(); vg.well_B(w, random.Random(4)); save('Prop_Well', [('Well', w, 2048, vg.WOOD)])
s, a = vg.V(), vg.V(); vg.stall_A(s, a, random.Random(6), False); save('Prop_Stall', [('Stall', s, 2048, vg.WOOD), ('Awning', a, 1024, vg.CLOTH)])
