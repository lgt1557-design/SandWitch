# 키보드 모양 주문서 시안을 만든다. (저장소 맨 위에서 실행)
import base64,json
A='Assets/_Project/';b=lambda p:base64.b64encode(open(p,'rb').read()).decode()
K=A+'Audio/Skins/Wood/Wood_';F=A+'Audio/Feel/Feel_'
S={'key':K+'Key.wav','enter':K+'Confirm.wav','wrong':F+'Wrong.wav','undo':F+'Undo.wav','lost':F+'ComboBreak.wav','whoosh':F+'Fast.wav'}
S|={f'shield{i}':f'Docs/Sound/손맛/후보/shield{i}.wav' for i in range(1,6)}
I='Ham Turkey Tuna Chicken Swiss American Cheddar EggMayo Mozzarella Meatball Bacon Pepperoni Salami RoastBeef Provolone'.split()
T=open('Docs/UI/만들기/키보드주문서_tpl.html',encoding='utf-8').read()
for k,v in {'FONT':b(A+'Art/Fonts/Jua-Regular.ttf'),'PAPER':b(A+'Art/UI/Paper/UI_PaperTorn.png'),'BG':b('Docs/UI/만들기/치는재미_배경.jpg'),'SOUNDS':json.dumps({k:b(v) for k,v in S.items()}),'ICONS':json.dumps({n:b(A+f'Art/UI/Icons/Ingredients/Icon_{n}.png') for n in I})}.items():T=T.replace('%%'+k+'%%',v)
open('Docs/UI/키보드주문서_시안.html','w',encoding='utf-8',newline='\n').write(T);print(len(T)//1024,'KB')
