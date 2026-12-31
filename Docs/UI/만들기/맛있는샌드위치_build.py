# 맛있는샌드위치_그림.py가 뽑은 조각을 한 파일의 시안으로 묶는다. 실행: python 맛있는샌드위치_build.py <그림 폴더>
import base64, json, os, sys
D = sys.argv[1]; HERE = os.path.dirname(os.path.abspath(__file__)); info = json.load(open(os.path.join(D, 'info.json')))
P = {n: [*r, 'data:image/png;base64,'+base64.b64encode(open(os.path.join(D, n+'.png'), 'rb').read()).decode()] for n, r in info.items()}
t = open(os.path.join(HERE, '맛있는샌드위치_tpl.html'), encoding='utf-8').read()
open(os.path.join(HERE, '..', '맛있는샌드위치_시안.html'), 'w', encoding='utf-8').write(t.replace('/*PICS*/null', json.dumps(P)))
