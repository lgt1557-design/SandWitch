# 조리대가 주문서인 화면의 배치 시안을 만든다. (저장소 맨 위에서 실행)
import base64,json,re
A='Assets/_Project/';b=lambda p:base64.b64encode(open(p,'rb').read()).decode()
K=A+'Audio/Skins/Wood/Wood_';F=A+'Audio/Feel/Feel_'
S={'key':K+'Key.wav','enter':K+'Confirm.wav','wrong':F+'Wrong.wav','undo':F+'Undo.wav','lost':F+'ComboBreak.wav','whoosh':F+'Fast.wav','shield':F+'Shield.wav'}
I='Ham Turkey Tuna Chicken American Cheddar EggMayo Mozzarella Bacon Pepperoni Salami RoastBeef'.split()
# 모양 표는 앞 시안의 것을 그대로 쓴다
shapes=re.search(r'^const SHAPES=.*$',open('Docs/UI/만들기/키보드주문서_tpl.html',encoding='utf-8').read(),re.M).group(0)
T=open('Docs/UI/만들기/조리대주문서_tpl.html',encoding='utf-8').read()
for k,v in {'FONT':b(A+'Art/Fonts/Jua-Regular.ttf'),'BG':b('Docs/UI/만들기/조리대주문서_배경.png'),'SHAPES':shapes,'SOUNDS':json.dumps({k:b(v) for k,v in S.items()}),'ICONS':json.dumps({n:b(A+f'Art/UI/Icons/Ingredients/Icon_{n}.png') for n in I})}.items():
    assert '%%'+k+'%%' in T,k
    T=T.replace('%%'+k+'%%',v)
open('Docs/UI/조리대주문서_시안.html','w',encoding='utf-8',newline='\n').write(T);print(len(T)//1024,'KB')
