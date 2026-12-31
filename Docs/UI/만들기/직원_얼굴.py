# 채용창의 직원 얼굴(Assets/_Project/Art/UI/Staff/)을 색마다 만든다: 토끼 Staff_Hare_0~3.png, 거북이 Staff_Turtle_0~3.png.
# 모양은 채용창_시안.html의 face, 색은 만들기/직원색/colors.py의 '나'(2026-12-31 사용자가 고름)와 같다. 차례가 곧 저장되는 색 번호다.
# 저장소 맨 위에서: python Docs/UI/만들기/직원_얼굴.py 임시폴더
import pathlib, subprocess, sys
FUR = ['#5b5d6b', '#d59a62', '#b4c0cc', '#8a4b36']                                                        # 먹색, 황갈, 하늘회색, 밤색
SHELL = [('#d6cfc2', '#a8412f'), ('#d8c268', '#96613b'), ('#8cc4bb', '#2f5f95'), ('#c3b0c6', '#6b4a80')]   # (살, 등딱지) 벽돌, 밤색, 파랑, 자두
CHROME = r'C:\Program Files\Google\Chrome\Application\chrome.exe'
K = 'stroke="#21130b" stroke-width="9" stroke-linejoin="round" stroke-linecap="round"'
THIN = K.replace('"9"', '"6"')
eye = lambda x, y: f'<circle cx="{x}" cy="{y}" r="9" fill="#21130b"/><circle cx="{x+3}" cy="{y-3}" r="3" fill="#fff"/>'
hare = lambda fur: (f'<g {K}><path d="M68 84C40 50 44 6 62 6s32 36 28 72zM132 84c28-34 24-78 6-78s-32 36-28 72z" fill="{fur}"/>'
                    f'<ellipse cx="100" cy="122" rx="64" ry="53" fill="{fur}"/></g><path d="M66 66C54 44 56 22 63 22s15 20 14 42zM134 66c12-22 10-44 3-44s-15 20-14 42z" fill="#eaa79c"/>'
                    f'{eye(76,116)}{eye(124,116)}<path d="M92 130h16l-8 8z" fill="#e0705f"/><path d="M86 146q14 11 28 0" {THIN} fill="none"/>')
turtle = lambda skin, shell: (f'<g {K}><path d="M18 128C18 60 58 26 100 26s82 34 82 102c0 26-30 38-82 38s-82-12-82-38z" fill="{shell}"/><path d="M100 28v26M50 52l20 22M150 52l-20 22M20 116h26M180 116h-26" fill="none"/>'
                              f'<circle cx="100" cy="122" r="54" fill="{skin}"/></g>{eye(80,114)}{eye(120,114)}<path d="M84 140q16 13 32 0" {THIN} fill="none"/>')
work = pathlib.Path(sys.argv[1]).resolve()
out = pathlib.Path('Assets/_Project/Art/UI/Staff').resolve()
faces = {f'Staff_Hare_{i}': hare(fur) for i, fur in enumerate(FUR)} | {f'Staff_Turtle_{i}': turtle(*pair) for i, pair in enumerate(SHELL)}
for name, body in faces.items():
    page = work / f'{name}.html'
    page.write_text('<body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 180" width="600" height="540">' + body + '</svg>', encoding='utf-8')
    subprocess.run([CHROME, '--headless', '--disable-gpu', '--hide-scrollbars', '--default-background-color=00000000', '--window-size=600,540',
                    f'--user-data-dir={work / "chrome"}', f'--screenshot={out / f"{name}.png"}', page.as_uri()], check=True, capture_output=True)
