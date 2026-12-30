# 채용창_tpl.html에 글꼴과 그림을 넣어 Docs/UI/채용창_시안.html을 만든다.
# 실행: & "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" -I -X utf8 Docs/UI/만들기/채용창_build.py
import base64
from pathlib import Path

here = Path(__file__).resolve().parent
root = here.parents[2]
art = root / 'Assets/_Project/Art'
page = (here / '채용창_tpl.html').read_text(encoding='utf-8')
for mark, file in {
    'FONT': art / 'Fonts/Jua-Regular.ttf',
    'COIN': art / 'UI/Coins/UI_CoinSilver.png',
    'PAPER': art / 'UI/Paper/UI_PaperWide.png',
    'BACK': root / 'Docs/Art/시안/목수/확정_마을.jpg',
}.items():
    assert f'@@{mark}@@' in page, mark
    page = page.replace(f'@@{mark}@@', base64.b64encode(file.read_bytes()).decode())
out = here.parent / '채용창_시안.html'
out.write_text(page, encoding='utf-8', newline='\n')
print(out.name, f'{out.stat().st_size / 1e6:.1f}MB')
