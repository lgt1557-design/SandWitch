import sys,base64,os,json
# 쓰는 법: python page.py <자른 소리 폴더> <page.html> <나갈 파일>
C,TPL,OUT=sys.argv[1:4];t=open(TPL,encoding='utf-8').read()
D={f[:-4]:'data:audio/wav;base64,'+base64.b64encode(open(f'{C}/{f}','rb').read()).decode() for f in sorted(os.listdir(C)) if f.endswith('.wav') and not f.startswith('꼬르륵')}
assert len(D)==15,len(D)
open(OUT,'w',encoding='utf-8',newline='\n').write(t.replace('/*DATA*/',json.dumps(D,ensure_ascii=False)))
