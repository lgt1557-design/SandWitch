# 확정한 A 작은 바를 게임용 파일로 저장한다. 원점과 통의 자리가 지금 조리대(Prop_Counter_Meat)와 같아서 Body만 갈아 끼우면 된다. blender -b --factory-startup -P counter12_export.py
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME, ME + '/../바테이블']; sys.dont_write_bytecode = True
import bpy, uuid, random, counter12 as ct; from mathutils import Matrix; from bar_export import export
ART = os.path.abspath(ME + '/../../../../../Assets/_Project/Art'); OUT = ART + '/Props/Counter_12'; os.makedirs(OUT, exist_ok=True)
gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'counter12/' + n).hex
def text(p, t): open(p, 'w', encoding='utf-8', newline='\n').write(t)
def meta(src, dst, *ab):
    t = open(ART + '/Env/Shop/' + src, encoding='utf-8').read()
    for a, b in ab: assert a in t, a; t = t.replace(a, b)
    text(OUT + '/' + dst, t)
FBX, TEX, MAT = 'fa48200113864851b62a15dd2b44d01a', '32fe485ec7e64c2998aac3ec2341cc4d', '603d1d4845444ea99501296ac7f1b200'      # 본으로 삼는 바 테이블
SHIFT = -.80675                            # Q가 지금 조리대의 Q 자리에 오게
bpy.ops.wm.read_factory_settings(use_empty=True); b = ct.V(); ct.A(b, random.Random(3))
o, im = ct.bake(b, '조리대A', 2048, {**ct.WOOD, 'crack': .1, 'thick': .0075}); o.name = o.data.name = 'Body_12'; o.data.transform(Matrix.Translation((SHIFT, 0, 0))); o.data.materials.append(bpy.data.materials.new('M_Counter12'))
im.filepath_raw = OUT + '/T_Counter12_Color.png'; im.file_format = 'PNG'; im.save()
meta('T_Shop_Bar_Color.png.meta', 'T_Counter12_Color.png.meta', (TEX, gid('T'))); meta('Materials/M_Shop_Bar.mat', 'M_Counter12.mat', ('M_Shop_Bar', 'M_Counter12'), (TEX, gid('T'))); meta('Materials/M_Shop_Bar.mat.meta', 'M_Counter12.mat.meta', (MAT, gid('M')))
export([o], OUT + '/Prop_Counter12.fbx'); meta('Prop_Bar.fbx.meta', 'Prop_Counter12.fbx.meta', ('M_Shop_Bar', 'M_Counter12'), (MAT, gid('M')), (FBX, gid('F')))
text(OUT + '.meta', f'fileFormatVersion: 2\nguid: {gid("폴더")}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
