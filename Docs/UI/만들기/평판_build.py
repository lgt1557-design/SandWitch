# 평판 게이지, 단계 알림, 정산 한 줄의 시안을 만든다. 저장소 맨 위에서 Blender의 파이썬으로 실행한다.
# 평판_배경.jpg: Play 화면을 찍어 임시 평판 글자를 지운 것. 다시 만들 때는 찍은 그림의 경로를 뒤에 적는다.
import base64, re, sys
D='Docs/UI/만들기/'; U='Assets/_Project/Art/UI/'
if len(sys.argv)>1:
    import OpenImageIO as o
    a=o.ImageBuf(sys.argv[1]).get_pixels(o.UINT8)[:,:,:3].copy()
    a[56:108,1335:1530]=a[56:108,1135:1330]
    b=o.ImageBuf(o.ImageSpec(a.shape[1],a.shape[0],3,o.UINT8)); b.set_pixels(o.ROI(),a)
    b.specmod().attribute('Compression','jpeg:88'); b.write(D+'평판_배경.jpg')
def b64(p):
    d=open(p,'rb').read(); assert not d.startswith(b'version https://git-lfs'),p
    return base64.b64encode(d).decode()
V=dict(FONT=b64('Assets/_Project/Art/Fonts/Jua-Regular.ttf'),BG=b64(D+'평판_배경.jpg'),WIDE=b64(U+'Paper/UI_PaperWide.png'),TUNA=b64(U+'Icons/Ingredients/Icon_Tuna.png'),SILVER=b64(U+'Coins/UI_CoinSilver.png'),BRONZE=b64(U+'Coins/UI_CoinBronze.png'))
t=re.sub('%%([A-Z]+)%%',lambda m:V[m[1]],open(D+'평판_tpl.html',encoding='utf-8').read())
open('Docs/UI/평판_시안.html','w',encoding='utf-8',newline='\n').write(t); print(len(t)//1024,'KB')
