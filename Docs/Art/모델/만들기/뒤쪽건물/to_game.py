# 모델 하나를 Assets/_Project/Art/Env/Shop에 게임용 파일로 저장한다. 재질과 .meta는 바(Prop_Bar)의 것을 본뜨고, 다시 뽑아도 guid가 같다
import bpy, os, sys, uuid; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../바테이블')); from bar_export import export
SHOP = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../../../Assets/_Project/Art/Env/Shop'))
BAR_FBX, BAR_TEX, BAR_MAT = 'fa48200113864851b62a15dd2b44d01a', '32fe485ec7e64c2998aac3ec2341cc4d', '603d1d4845444ea99501296ac7f1b200'
gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'foodshop/'+n).hex
def meta(src, dst, *ab):
    s = open(f'{SHOP}/{src}', encoding='utf-8').read()
    for a, b in ab: assert a in s, a; s = s.replace(a, b)
    open(f'{SHOP}/{dst}', 'w', encoding='utf-8', newline='\n').write(s)
SLOT = '  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: %s\n    second: {fileID: 2100000, guid: %s, type: 2}\n'
def mat_guid(n):
    p = f'{SHOP}/Materials/{n}.mat.meta' if n.startswith('M_') else f'{SHOP}/../../Props/{n[5:]}/{n}.mat.meta'
    return next(l.split()[1] for l in open(p, encoding='utf-8') if l.startswith('guid:'))
def save(name, o, im=None, mat=None, more=()):      # im: 새로 칠한 그림. 없으면 이미 있는 재질 mat을 쓴다
    m, t = mat or f'M_Shop_{name}', f'T_Shop_{name}_Color'; o.name = o.data.name = 'Prop_'+name; o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m)); g = gid(m)      # 같은 이름이 있으면 '.001'이 붙어 Unity가 재질을 못 찾는다
    if im:
        im.filepath_raw = f'{SHOP}/{t}.png'; im.file_format = 'PNG'; im.save(); meta('T_Shop_Bar_Color.png.meta', t+'.png.meta', (BAR_TEX, gid(t)))
        meta('Materials/M_Shop_Bar.mat', f'Materials/{m}.mat', ('M_Shop_Bar', m), (BAR_TEX, gid(t))); meta('Materials/M_Shop_Bar.mat.meta', f'Materials/{m}.mat.meta', (BAR_MAT, g))
    else: g = mat_guid(m)
    slots = ''.join(SLOT % (n, mat_guid(n)) for n in sorted({q.data.materials[0].name for q in more}))      # more: 이미 있는 재질을 쓰는 다른 조각들
    export([o, *more], f'{SHOP}/Prop_{name}.fbx'); meta('Prop_Bar.fbx.meta', f'Prop_{name}.fbx.meta', ('  materials:\n', slots+'  materials:\n'), ('M_Shop_Bar', m), (BAR_MAT, g), (BAR_FBX, gid('Prop_'+name))); print('RESULT 저장', name, m, len(o.data.polygons))
