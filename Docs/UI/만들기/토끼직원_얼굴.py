# 채용창의 토끼 얼굴 네 색(Assets/_Project/Art/UI/Staff/Staff_Hare_0~3.png)을 만든다. 모양과 색은 채용창_시안.html의 face와 FUR.
# 저장소 맨 위에서: python Docs/UI/만들기/토끼직원_얼굴.py 임시폴더
import pathlib, subprocess, sys
FUR = ['#f3e8dc', '#d59a62', '#b9aea2', '#8f6a50']
CHROME = r'C:\Program Files\Google\Chrome\Application\chrome.exe'
K = 'stroke="#21130b" stroke-width="9" stroke-linejoin="round" stroke-linecap="round"'
eye = lambda x, y: f'<circle cx="{x}" cy="{y}" r="9" fill="#21130b"/><circle cx="{x+3}" cy="{y-3}" r="3" fill="#fff"/>'
work = pathlib.Path(sys.argv[1]).resolve()
out = pathlib.Path('Assets/_Project/Art/UI/Staff').resolve()
for i, fur in enumerate(FUR):
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 180" width="600" height="540"><g {K}><path d="M68 84C40 50 44 6 62 6s32 36 28 72zM132 84c28-34 24-78 6-78s-32 36-28 72z" fill="{fur}"/>'
           f'<ellipse cx="100" cy="122" rx="64" ry="53" fill="{fur}"/></g><path d="M66 66C54 44 56 22 63 22s15 20 14 42zM134 66c12-22 10-44 3-44s-15 20-14 42z" fill="#eaa79c"/>'
           f'{eye(76,116)}{eye(124,116)}<path d="M92 130h16l-8 8z" fill="#e0705f"/><path d="M86 146q14 11 28 0" {K.replace("9", "6", 1)} fill="none"/></svg>')
    page = work / f'hare{i}.html'
    page.write_text('<body style="margin:0;background:transparent">' + svg, encoding='utf-8')
    subprocess.run([CHROME, '--headless', '--disable-gpu', '--hide-scrollbars', '--default-background-color=00000000', '--window-size=600,540',
                    f'--user-data-dir={work / "chrome"}', f'--screenshot={out / f"Staff_Hare_{i}.png"}', page.as_uri()], check=True, capture_output=True)
