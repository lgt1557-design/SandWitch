import sys,base64,os,json
C,TPL,OUT=sys.argv[1:4];t=open(TPL,encoding='utf-8').read()
D={f[:-4]:'data:audio/wav;base64,'+base64.b64encode(open(f'{C}/{f}','rb').read()).decode() for f in sorted(os.listdir(C)) if f.endswith('.wav')}
open(OUT,'w',encoding='utf-8',newline='\n').write(t.replace('/*DATA*/',json.dumps(D,ensure_ascii=False)))
