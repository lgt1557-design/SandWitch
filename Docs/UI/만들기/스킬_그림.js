// 스킬 수첩의 그림 열 장(UI/Skill)을 뽑는다. 있는 그림을 겹치고, 칼과 부츠는 SVG로 그린다. (저장소 맨 위에서: node Docs/UI/만들기/스킬_그림.js)
// 받아 두지 않은 LFS 그림(포인터)은 git lfs smudge로 꺼내 읽는다. 크롬이나 엣지가 있어야 한다.
const fs = require('fs'), os = require('os'), path = require('path'), { execFileSync } = require('child_process');
const A = 'Assets/_Project/Art/UI/', OUT = A + 'Skill/';
const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(fs.existsSync);
function read(file) {
  const data = fs.readFileSync(file);
  return data.subarray(0, 7).toString() === 'version' ? execFileSync('git', ['lfs', 'smudge'], { input: data, maxBuffer: 1e8 }) : data;
}
// 모두 120칸 안에 그린다
const pic = (file, x, y, w) => `<img src="data:image/png;base64,${read(A + file).toString('base64')}" style="position:absolute;left:${x}px;top:${y}px;width:${w}px">`;
const svg = body => `<svg viewBox="0 0 120 120" width="120" height="120" style="position:absolute;left:0;top:0">${body}</svg>`;
const INK = 'stroke="#1c130e" stroke-width="5" stroke-linejoin="round" stroke-linecap="round"';
const sandwich = 'Icons/Icon_Sandwich_Temp.png', tomato = 'Icons/Ingredients/Icon_Tomato.png';
const skills = {
  Carry: pic(sandwich, 8, 44, 104) + pic(sandwich, 8, 22, 104) + pic(sandwich, 8, 0, 104),
  ExtraSlices: pic(tomato, 0, 2, 72) + pic(tomato, 20, 26, 72) + pic(tomato, 42, 50, 72)
    + svg('<path d="M90 12v36M72 30h36" stroke="#1c130e" stroke-width="18" stroke-linecap="round"/><path d="M90 12v36M72 30h36" stroke="#e0a02c" stroke-width="9" stroke-linecap="round"/>'),
  Tip: pic('Coins/UI_CoinBronze.png', 4, 42, 72) + pic('Coins/UI_CoinSilver.png', 42, 10, 74),
  Prep: svg(`<path d="M14 74 78 12c14 6 20 24 12 38L50 88Z" fill="#dfe4e6" ${INK}/><path d="M50 88 90 50c2-5 2-11 1-16L38 80Z" fill="#aeb9bd"/><path d="M50 88 90 50" fill="none" ${INK}/><path d="m22 66 24 26-20 18c-8 2-18-8-15-17Z" fill="#a65e34" ${INK}/><path d="M24 88l8 8M32 80l8 8" ${INK} stroke-width="3"/>`),
  Walk: svg(`<path d="M46 16h36l-2 40c12 8 28 8 30 24v14H42Z" fill="#b5653a" ${INK}/><path d="M42 82h68v14H42Z" fill="#5b3320" ${INK}/><path d="M45 28h36" ${INK}/><path d="M66 52l12-4M66 62l14-4" ${INK} stroke-width="3"/><path d="M8 42h24M6 60h24M10 78h20" ${INK} stroke-width="6"/>`),
  Patience: pic('Paper/UI_FaceHappy.png', 6, 6, 108),
  Shopping: svg(`<path d="M32 56C32 6 88 6 88 56" fill="none" stroke="#1c130e" stroke-width="15"/><path d="M32 56C32 6 88 6 88 56" fill="none" stroke="#dd9a4e" stroke-width="6"/>`) + pic(tomato, 14, 24, 52) + pic('Icons/Ingredients/Icon_Lettuce.png', 54, 24, 52)
    + svg(`<path d="M10 60h100l-12 50H22Z" fill="#c9823f" ${INK}/><path d="M16 78h88M20 94h80M44 62l4 46M76 62l-4 46" ${INK} stroke-width="3"/>`),
  Fame: svg(`<path d="M40 74l10 32h16l-8-32Z" fill="#a65e34" ${INK}/><path d="M12 46h28L84 18v76L40 76H12Z" fill="#eba93f" ${INK}/><path d="M40 46v30" ${INK}/><path d="M97 38l14-9M99 57h17M97 76l14 9" ${INK} stroke-width="6"/>`),
  Welcome: pic('Guests/UI_Guest_Regular.png', 24, 10, 94) + svg(`<path d="M4 44h18M2 64h20M6 84h16" ${INK} stroke-width="6"/>`),
  Takeout: pic('Shop/UI_TakeoutBag.png', 6, 6, 108)
};
fs.mkdirSync(OUT, { recursive: true });
const temp = fs.mkdtempSync(path.join(os.tmpdir(), 'skill-'));
for (const [name, body] of Object.entries(skills)) {
  const page = path.join(temp, name + '.html');
  fs.writeFileSync(page, `<meta charset="utf-8"><style>body{margin:0;overflow:hidden}</style><div style="position:relative;width:120px;height:120px">${body}</div>`);
  execFileSync(browser, ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=4', '--window-size=120,120', '--default-background-color=00000000',
    `--user-data-dir=${path.join(temp, 'user')}`, `--screenshot=${path.resolve(OUT, `UI_Skill${name}.png`)}`, 'file:///' + page.replace(/\\/g, '/')], { stdio: 'ignore' });
  console.log(name, fs.statSync(OUT + `UI_Skill${name}.png`).size);
}
