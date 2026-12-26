import bpy,base64,os
O=os.getcwd().replace('\\','/')+'/'; OUT='C:/SandWitch/SandWitch_Unity/Docs/Art/시안/목조건물/지붕_뒤쪽_하늘_시안.html'
s=bpy.context.scene.render.image_settings; s.file_format='JPEG'; s.quality=88; bpy.context.scene.view_settings.view_transform='Standard'
def pic(n,cap):
    i=bpy.data.images.load(O+n+'.png'); i.save_render(O+n+'.jpg'); b=base64.b64encode(open(O+n+'.jpg','rb').read()).decode()
    return f'<figure><img alt="{cap}" src="data:image/jpeg;base64,{b}"><figcaption>{cap}</figcaption></figure>'
def row(t,d,*p): return f'<section><h3>{t}</h3><p>{d}</p><div class="r n{len(p)}">'+''.join(pic(*x) for x in p)+'</div></section>'
h='''<!DOCTYPE html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>나무 방 시안: 지붕·뒤쪽·하늘</title><style>
body{font-family:"Malgun Gothic",sans-serif;background:#f6efe0;color:#3d2814;max-width:1500px;margin:auto;padding:24px;line-height:1.6}h1{margin:0}h2{margin:44px 0 0;border-bottom:3px solid #6f3a20}h3{margin:22px 0 0}p{margin:2px 0 8px}
.r{display:grid;gap:10px}.n1{grid-template-columns:minmax(0,740px)}.n2{grid-template-columns:repeat(2,minmax(0,1fr))}.n3{grid-template-columns:repeat(3,minmax(0,1fr))}figure{margin:0}img{width:100%;display:block;border-radius:6px}figcaption{font-size:14px}
@media(max-width:700px){.r{grid-template-columns:1fr!important}}</style><h1>나무 방 시안: 지붕 · 뒤쪽 · 하늘</h1>
<p>지금 게임의 방·숲·마녀를 Blender에 옮겨 게임과 같은 카메라 자리에서 그린 예상 그림이다. 조리대와 글자 UI, 햇살은 뺐다.</p>'''
h+='<h2>지금</h2>'+row('비어 보이는 곳','왼쪽은 벽 위의 빈 배경, 오른쪽은 단색 하늘과 위가 잘린 줄기.',('now_wake','눈뜨는 장면 (만드는 중인 카메라 값)'),('now_close_f','숲 클로즈업'))
h+='<h2>1. 지붕</h2>'
for k,t,d in (('r1','1안 평천장','낮고 아늑하다. 조각이 가장 적다. 올려다보면 조금 답답하다.'),('r2','2안 세모 지붕 (추천)','높고 넓어 가게처럼 보인다. 어느 쪽을 봐도 집 모양이 분명하다. 조각이 가장 많다.'),('r3','3안 한쪽으로 기운 지붕','서까래가 시원하게 뻗는다. 헛간 같고, 클로즈업 위쪽에 서까래 끝이 조금 보인다.')):
    h+=row(t,d,(f'c_{k}_wake','눈뜨는 장면'),(f'c_{k}_up','올려다보면 (참고용 각도)'),(f'c_{k}_back','플레이어 쪽을 보면 (참고용 각도)'))
h+=row('게임 화면은 그대로','지붕은 게임 화면 위쪽 밖이라 보이지 않고, 그림자도 끈다. 세모 지붕을 얹은 모습.',('now_game','지금'),('c_game_r2','세모 지붕을 얹은 뒤'))
h+='<h2>2. 뒤쪽 (플레이어가 선 쪽)</h2>'+row('벽 두 가지','지금 있는 카메라에서는 뒤쪽 벽이 보이지 않는다. 뒤돌아보는 장면을 만들 때 쓰인다.',('c_w1','1안 막힌 벽 (추천): 맞은편 벽과 같다. 나중에 가구를 놓기 쉽다'),('c_w2','2안 안쪽 통로: 부엌으로 이어지는 느낌. 문이 하나뿐인 방이라는 결정을 바꿔야 한다'))
h+='<h2>3. 하늘 (숲 클로즈업)</h2><p>세 안 모두 잘린 줄기 꼭대기에 지금 숲의 잎을 씌운다.</p>'
for k,t,d in (('A','A안 잎 지붕','하늘 없이 어두운 잎이 겹겹이. 깊은 숲의 분위기가 그대로 이어진다. 하늘 그림은 없다.'),('B','B안 파란 하늘과 구름 (추천)','펜 선 구름. 밝은 낮이라는 그림체 기준에 맞고 마녀의 모자가 또렷하다. 어두운 숲 안쪽과 밝기 차이가 크다.'),('C','C안 햇살빛 하늘','햇살과 같은 노란빛. 따뜻하지만 저녁처럼 보일 수 있고 마녀의 머리색과 비슷하다.')):
    h+=row(t,d,(f'sky_{k}_close','클로즈업'),(f'sky_{k}_mid','다가가는 중간'),(f'sky_{k}_game','게임 화면'))
open(OUT,'w',encoding='utf8').write(h+'</html>'); print('OK',os.path.getsize(OUT))
