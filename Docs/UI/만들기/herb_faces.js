// 약초 쪽지의 그림: 소스 두 장(게임의 Herb_Bin 프리팹을 Unity에서 위에서 찍은 herb_sauce_*.png에 테두리를 두름)과 얼굴 여섯 장.
// 얼굴은 마녀·토끼·거북이의 자는 얼굴과 잠깬 얼굴. 토끼와 거북이는 연못 팻말의 얼굴과 같은 그림체다.
// 실행: node herb_faces.js <결과 폴더>  (Chrome으로 그린다)
const fs = require('fs'), cp = require('child_process'), path = require('path');
const out = path.resolve(process.argv[2]), INK = '#20150f';
const el = (x, y, a, b, c, rot = 0, w = 3.5) => `<ellipse cx="${x}" cy="${y}" rx="${a}" ry="${b}" fill="${c}" stroke="${INK}" stroke-width="${w}" transform="rotate(${rot} ${x} ${y})"/>`;
const line = (d, w = 3, c = INK) => `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;
const shape = (d, c, w = 3.5) => `<path d="${d}" fill="${c}" stroke="${INK}" stroke-width="${w}" stroke-linejoin="round"/>`;
const dot = (x, y, r, c = INK) => `<circle cx="${x}" cy="${y}" r="${r}" fill="${c}"/>`;
// 눈: 자면 아래로 감긴 선, 깨면 크게 뜬 눈
const eyes = (gap, y, awake, color) => [-gap, gap].map(x => awake
  ? `<circle cx="${x}" cy="${y}" r="5.6" fill="#fff" stroke="${INK}" stroke-width="2.4"/>` + dot(x, y, 2.9, color) + dot(x + 1.1, y - 1.2, 1, '#fff')
  : line(`M${x - 5} ${y - 1}q5 5.500 10 0`, 3)).join('');
const mouth = (x, y, awake) => awake ? `<ellipse cx="${x}" cy="${y}" rx="2.8" ry="3.4" fill="#8a2f2f" stroke="${INK}" stroke-width="2"/>` : line(`M${x - 3} ${y}q3 2.500 6 0`, 2.2);
const heads = {
  Hare: a => el(-8, -24, 6, 16, '#f3e9dc', a ? -10 : -24) + el(9, -24, 6, 16, '#f3e9dc', a ? 14 : 52) + el(0, 0, 19, 16.5, '#f3e9dc')
    + eyes(8, -2, a, '#3a2415') + `<path d="M-2.500 4.500h5l-2.500 2.500z" fill="#d9786f"/>` + mouth(0, 10, a),
  Turtle: a => el(0, -6, 26, 22, '#47784c') + line('M-19 -19l6 6M0 -27v7M19 -19l-6 6M-25 -4h7M25 -4h-7', 2.6) + el(0, 3, 18, 15.5, '#8dba5e')
    + eyes(7.5, 1, a, INK) + mouth(0, 11, a),
  Witch: a => shape('M-22 -6C-30 6 -28 18 -24 22C-16 20 -14 18 -12 14H12C14 18 16 20 24 22C28 18 30 6 22 -6Z', '#e9c46a')
    + el(0, 3, 16.5, 15.5, '#fde0cf') + shape('M-17 1C-15 -6 -8 -8 -2 -8C-6 -4 -11 0 -17 1ZM17 1C15 -6 8 -8 -2 -8C5 -3 11 0 17 1Z', '#e9c46a', 2.6)
    + shape('M-15 -12C-10 -26 -4 -38 8 -43C8 -39 13 -37 18 -33C12 -34 10 -32 11 -28C13 -22 14 -17 15 -12Z', '#3a3537')
    + shape('M-32 -8C-20 -16 20 -16 32 -8C20 -4 -20 -4 -32 -8Z', '#3a3537') + shape('M-15 -13C-6 -15 6 -15 15 -13L13.500 -19C6 -21 -6 -21 -13.500 -19Z', '#c9302c', 2.6)
    + eyes(7, 4, a, '#b3202a') + mouth(0, 13, a),
};
const letter = (x, y, s) => { const d = `M${x} ${y}h${s}l${-s} ${s * 1.1}h${s}`; return line(d, 7, '#fff') + line(d, 3.6, '#4a3fae'); };
const sleep = letter(20, -30, 9) + letter(31, -43, 6.5);
const spark = ['M27 -24l8 -5', 'M24 -31l4 -9', 'M29 -15l9 0'].map(d => line(d, 7.5, '#fff') + line(d, 4, '#e8741a')).join('');
fs.mkdirSync(out, { recursive: true });
for (const [name, draw] of Object.entries(heads)) for (const awake of [false, true]) {
  const file = path.join(out, `Herb_${name}_${awake ? 'Awake' : 'Asleep'}`);
  fs.writeFileSync(file + '.html', `<!doctype html><meta charset=utf-8><style>body{margin:0}svg{display:block}</style><svg width=256 height=256 viewBox="-38 -50 80 80">${draw(awake)}${awake ? spark : sleep}</svg>`);
}
for (const herb of ['Sleepy', 'Zippy']) {
  const image = fs.readFileSync(path.join(__dirname, `herb_sauce_${herb}.png`)).toString('base64');
  fs.writeFileSync(path.join(out, `Herb_Sauce_${herb}.html`), `<!doctype html><meta charset=utf-8><style>body{margin:0}</style><svg width=256 height=256 viewBox="0 0 256 256"><rect x="6" y="6" width="244" height="244" rx="66" fill="#fff6dc"/><rect x="16" y="16" width="224" height="224" rx="58" fill="${INK}"/><image x="22" y="22" width="212" height="212" href="data:image/png;base64,${image}"/></svg>`);
}
const chrome = 'C:/Program Files/Google/Chrome/Application/chrome.exe';
for (const f of fs.readdirSync(out).filter(f => /^Herb_\w+\.html$/.test(f))) {
  const file = path.join(out, f);
  cp.execFileSync(chrome, ['--headless', '--disable-gpu', '--hide-scrollbars', '--default-background-color=00000000', '--force-device-scale-factor=1', '--window-size=256,256',
    '--user-data-dir=' + path.join(require('os').tmpdir(), 'herb-chrome'), '--screenshot=' + file.replace(/html$/, 'png'), 'file:///' + file.replace(/\\/g, '/')], { stdio: 'ignore' });
  fs.unlinkSync(file);
}
