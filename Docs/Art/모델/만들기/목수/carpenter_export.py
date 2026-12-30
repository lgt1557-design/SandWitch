# 고른 후보를 게임용 파일(FBX, 그림, 재질, .meta)로 저장한다. Assets/_Project/Art 아래에 그대로 복사하면 되는 모양.
# blender -b --factory-startup -P carpenter_export.py -- 목공대 D (또는 알림판 B) [결과폴더(없으면 모델/목수/게임용)]
import sys, os; A_ = sys.argv[sys.argv.index('--')+1:]; HERE_ = os.path.dirname(os.path.abspath(__file__)); VE = os.path.join(HERE_, '..', '마을', 'village_export.py'); TO = os.path.abspath(A_[2] if len(A_) > 2 else HERE_ + '/../../목수/게임용') + '/Env/Village'; __file__ = VE
exec(compile(open(VE, encoding='utf-8').read().split('bpy.ops.wm.read_factory_settings')[0].replace("OUT = ART + '/Village'", 'OUT = TO'), 'export', 'exec')); sys.path.insert(0, HERE_)
import carpenter as cp; n = {'목공대': 'Workbench', '알림판': 'NoticeBoard'}[A_[0]]; bpy.ops.wm.read_factory_settings(use_empty=True)
b = vg.V(); cp.PROP[A_[0]]['ABCD'.index(A_[1])](b, random.Random(3)); save('Prop_' + n, [(n, b, 1024, vg.WOOD)])
