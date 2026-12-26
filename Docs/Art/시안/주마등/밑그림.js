// 주마등 밑그림 시안. 아트 가이드 1.1절의 색과 펜 선 규칙으로 SVG를 그려 한 페이지로 묶는다.
// 쓰는 법: node 밑그림.js <대화 장면 게임 화면.png>
const fs = require('fs'), path = require('path');
const INK = '#1C130E';
let seed = 7; const rnd = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const ol = (w = 2.4) => `stroke="${INK}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
// 가운데가 굵고 끝이 가는 펜 선 + 한쪽 그늘
function ink(x1, y1, x2, y2, w = 1.3, shade) {
  const L = Math.hypot(x2 - x1, y2 - y1), nx = -(y2 - y1) / L, ny = (x2 - x1) / L, mx = (x1 + x2) / 2, my = (y1 + y2) / 2;
  const p = (a, b) => `M${x1},${y1}Q${mx + nx * a},${my + ny * a} ${x2},${y2}Q${mx + nx * b},${my + ny * b} ${x1},${y1}Z`;
  return (shade ? `<path d="${p(w * 5, 0)}" fill="${shade}"/>` : '') + `<path d="${p(w * 2, -w)}" fill="${INK}"/>`;
}
const rect = (x, y, w, h, f, s = 2.4, r = 0) => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${f}" ${s ? ol(s) : ''}/>`;
const path_ = (d, f, s = 2.4) => `<path d="${d}" fill="${f}" ${s ? ol(s) : ''}/>`;
const ell = (x, y, a, b, f, s = 2.4) => `<ellipse cx="${x}" cy="${y}" rx="${a}" ry="${b}" fill="${f}" ${s ? ol(s) : ''}/>`;
function planks(x, y, w, h, n, c = '#D8A557', d = '#BE8B42') {
  let o = rect(x, y, w, h, c, 0); const ph = h / n;
  for (let i = 0; i < n; i++) {
    const py = y + i * ph; if (i % 2) o += `<rect x="${x}" y="${py}" width="${w}" height="${ph}" fill="#D19D50"/>`;
    o += `<path d="M${x},${py}H${x + w}" ${ol(1.1)}/>`;
    for (let sx = x + (i % 2 ? 60 : 130); sx < x + w; sx += 140) o += `<path d="M${sx},${py}v${ph}" ${ol(1.1)}/>`;
    for (let k = 0; k < w / 150; k++) { const a = x + rnd() * (w - 70), b = py + ph * (0.3 + rnd() * 0.5); o += ink(a, b, a + 25 + rnd() * 45, b + 1, 0.8, d); }
  }
  return o;
}
const post = (x, y, w, h) => rect(x, y, w, h, '#6F3A20') + (h > w ? ink(x + w * .35, y + 12, x + w * .4, y + h * .6, 1, '#532613') : ink(x + 20, y + h * .5, x + w * .5, y + h * .5, 1, '#532613'));
const table = (y, c = '#98613A', d = '#774627') => rect(-5, y, 490, 280 - y, c) + `<rect x="0" y="${y}" width="480" height="12" fill="#A66E43"/>` + `<path d="M0,${y + 12}H480" ${ol(1.3)}/>` + ink(30, y + 30, 150, y + 31, 1.3, d) + ink(250, y + 46, 420, y + 45, 1.5, d) + ink(90, y + 62, 200, y + 63, 1.1, d);
// 바게트 샌드위치
function sandwich(x, y, s = 1) {
  return `<g transform="translate(${x},${y}) scale(${s})">` + path_('M-62,8Q-66,24 -46,26H46Q66,24 62,8Z', '#E0A24E') +
    path_('M-64,6q8,-7 16,0t16,0t16,0t16,0t16,0t16,0t16,0t16,0l-3,8q-8,6 -14,0t-16,1t-16,0t-16,0t-16,0t-16,0t-16,0t-14,-1z', '#6FAA3E', 1.8) +
    path_('M-58,1h116l-6,8h-104z', '#D8483C', 1.8) + path_('M-60,-3h34l6,9h-30zM-12,-3h34l4,9h-32zM30,-3h30l-6,9h-20z', '#F2C641', 1.6) +
    path_('M-64,0Q-66,-28 -30,-31H30Q66,-28 64,0Q0,-5 -64,0Z', '#E7AE5A') + path_('M-34,-10l16,-13 5,2 -14,13zM-4,-9l14,-15 6,2 -13,13zM26,-9l12,-13 6,2 -11,12z', '#F7DDA2', 1.2) + '</g>';
}
const plate = (x, y, a = 82) => ell(x, y, a, a * .2, '#F4EFE0') + ell(x, y - 1, a * .74, a * .13, '#D3CBC0', 1);
const sky = (x, y, w, h) => `<svg x="${x}" y="${y}" width="${w}" height="${h}" viewBox="0 0 100 100" preserveAspectRatio="xMidYMid slice"><rect width="100" height="100" fill="#8FD0EE"/>` + path_('M20,46q2,-14 16,-11q6,-12 18,-5q12,-4 13,8q10,2 6,10z', '#FFFDF5', 1.6) + path_('M-5,104q20,-36 46,-19q24,-22 64,8v20h-110z', '#5E9B3A', 1.6) + '</svg>' + `<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="none" ${ol()}/>`;
const window_ = (x, y, w, h, night) => rect(x - 9, y - 9, w + 18, h + 18, '#6F3A20') + (night ? rect(x, y, w, h, '#27355E') + ell(x + w * .7, y + h * .3, 12, 12, '#FFF0B8', 1.6) + ell(x + w * .25, y + h * .3, 1.6, 1.6, '#fff', 0) + ell(x + w * .4, y + h * .6, 1.6, 1.6, '#fff', 0) : sky(x, y, w, h)) + rect(x + w / 2 - 3, y, 6, h, '#6F3A20', 1.6) + rect(x, y + h / 2 - 3, w, 6, '#6F3A20', 1.6);
const smile = (x, y) => `<path d="M${x - 24},${y - 3}q7,-9 14,0M${x + 10},${y - 3}q7,-9 14,0" fill="none" ${ol(2.8)}/>` + path_(`M${x - 9},${y + 15}q9,14 18,0z`, '#8E2530', 1.8) + ell(x - 25, y + 9, 6, 3.4, '#F7B4A6', 0) + ell(x + 25, y + 9, 6, 3.4, '#F7B4A6', 0);
function parent(x, y, mom) {
  const hair = mom ? '#8A5230' : '#4A3226', cloth = mom ? '#E08A6A' : '#5F8A9E', d = mom ? '#B9604A' : '#43697C';
  return (mom ? path_(`M${x - 44},${y}q-14,60 8,74h72q22,-14 8,-74z`, hair) : '') + path_(`M${x - 68},${y + 112}q0,-56 48,-62h40q48,6 48,62z`, cloth) + ink(x - 42, y + 78, x - 46, y + 110, 1.2, d) + ink(x + 42, y + 78, x + 45, y + 110, 1.2, d) +
    path_(`M${x - 12},${y + 34}v18q12,12 24,0v-18z`, '#F2BFA4') + path_(`M${x - 38},${y - 8}q0,-42 38,-42t38,42q0,36 -38,52q-38,-16 -38,-52z`, '#FDE0CF') +
    (mom ? path_(`M${x - 44},${y + 6}q-8,-64 44,-64t44,64q-8,-26 -30,-38q-20,24 -58,38z`, hair) : path_(`M${x - 41},${y - 4}q-8,-54 41,-54t41,54l-9,-16q-16,2 -26,-10q-14,14 -38,8z`, hair)) + smile(x, y);
}
const hand = (x, y, flip, tape) => `<g transform="translate(${x},${y}) scale(${flip ? -1 : 1},1)">` + path_('M-30,90q-6,-40 4,-58q4,-22 20,-24q8,-10 16,-4q10,-4 14,6q9,1 9,12q6,18 -8,34l-2,34z', '#FDE0CF') + `<path d="M0,8q2,12 0,20M16,8q3,10 0,18M26,16q2,8 -2,16" fill="none" ${ol(1.8)}/>` + (tape ? path_('M6,12l12,-3 2,8 -12,3z', '#F4EFE0', 1.5) + path_('M-22,44l14,-5 3,9 -14,5z', '#F4EFE0', 1.5) : '') + '</g>';
const door = (x, y, w, h) => rect(x - 11, y - 11, w + 22, h + 11, '#6F3A20') + rect(x, y, w, h, '#9A5426') + [1, 2, 3].map(i => `<path d="M${x + w * i / 4},${y}v${h}" ${ol(1.3)}/>`).join('') + ink(x + 14, y + h * .35, x + 15, y + h * .75, 1, '#7C3F1A') + ink(x + w * .6, y + h * .5, x + w * .61, y + h * .92, 1, '#7C3F1A') + rect(x, y + 20, w * .6, 7, '#33302F', 1.4, 3) + ell(x + w - 13, y + h * .52, 7, 7, 'none', 3);
const sign = (x, y, s = 1) => `<g transform="translate(${x},${y}) scale(${s})"><path d="M-46,-46v20M46,-46v20" ${ol(3)}/>` + rect(-72, -28, 144, 62, '#D2AE72', 2.6, 9) + ink(-58, 24, -10, 25, 1, '#B58E55') + sandwich(0, 4, .82) + '</g>';
const rays = `<g fill="#FFF3C4" opacity=".34"><path d="M300,-10L120,290H200L352,-10Z"/><path d="M390,-10L280,290H330L420,-10Z"/></g>`;
const kid = (x, y, s, up) => `<g transform="translate(${x},${y}) scale(${s})">` + path_('M-18,58v34h14v-28h8v28h14v-34z', '#4C5A78') + (up ? path_('M-24,10l-24,-46 11,-6 24,38zM24,10l24,-46 -11,-6 -24,38z', '#F4EFE0') : '') + path_('M-26,62q-4,-46 10,-56h32q14,10 10,56z', '#F4EFE0') + `<path d="M-20,20L20,48M20,20L-20,48" ${ol(5)}/><path d="M-20,20L20,48M20,20L-20,48" stroke="#E9C24A" stroke-width="3"/>` + ell(0, -20, 29, 28, '#4A3226') + path_('M-31,-20q2,-34 31,-34t31,34q-30,12 -62,0z', '#D8483C') + path_('M-5,-14l-12,14 9,3 8,-12 8,12 9,-3 -12,-14z', '#D8483C', 1.8) + '</g>';
const coins = (x, y, n) => Array.from({ length: n }, (_, i) => ell(x, y - i * 6, 13, 5, '#E8B53C', 1.6)).join('');
const jar = (x, y) => path_(`M${x - 26},${y - 58}h52v10q8,6 8,16v32h-68v-32q0,-10 8,-16z`, '#CFE3E2') + path_(`M${x - 31},${y - 26}q31,-12 62,0v23h-62z`, '#E8B53C', 1.6) + [[-16, -14], [4, -18], [18, -11], [-4, -8]].map(p => ell(x + p[0], y + p[1], 9, 4, '#F5D06A', 1.2)).join('') + rect(x - 28, y - 65, 56, 9, '#98613A', 2, 3) + path_(`M${x - 22},${y - 42}h6v26h-6z`, '#FFFFFF', 0);

const A = [
  planks(0, 0, 480, 200, 8) + window_(196, 28, 88, 84) + post(0, 0, 22, 200) + post(458, 0, 22, 200) + parent(110, 88, true) + parent(370, 84, false) + table(182) + plate(240, 214, 96) + sandwich(240, 200, 1.15) + hand(118, 214, false) + hand(362, 214, true),
  planks(0, 0, 480, 170, 7, '#A98A6E', '#8A6C52') + window_(330, 24, 96, 86, true) + `<rect width="480" height="270" fill="#1E2350" opacity=".18"/>` + ell(92, 96, 78, 74, '#FFE9A8', 0).replace('/>', ' opacity=".45"/>') + rect(84, 104, 18, 56, '#F4EFE0') + path_('M93,102q-13,-14 0,-32q13,18 0,32z', '#F0912E', 2) + table(158) + rect(128, 172, 226, 50, '#D2AE72', 2.4, 8) + ink(150, 212, 240, 213, 1, '#B58E55') + sandwich(236, 192, 1.02) + sandwich(414, 170, .55) + sandwich(424, 194, .6) + sandwich(56, 190, .55) + path_('M300,170l64,-54 9,8 -50,60z', '#DDE3E6') + hand(170, 196, false, true) + hand(372, 172, true, true),
  planks(0, 0, 480, 270, 10) + door(174, 78, 132, 196) + rays + sign(240, 44, .95) + rect(20, 196, 70, 60, '#7A4A2C') + path_('M18,198q4,-40 22,-30q12,-26 24,-4q24,-6 26,34z', '#6FAA3E') + [[34, 178], [56, 164], [74, 182]].map(p => ell(p[0], p[1], 7, 7, '#F2A7B8', 1.6)).join('') + `<g transform="translate(300,176) rotate(-38)">` + ell(0, -26, 15, 15, '#E8B53C') + ell(0, -26, 6, 6, '#9A5426', 1.8) + path_('M-4,-11h8v46h-8z', '#E8B53C') + path_('M4,20h12v6h-6v5h6v5h-12z', '#E8B53C', 1.8) + '</g>' + hand(338, 192, true, false)
];
const B = [
  planks(0, 0, 480, 210, 8) + rays + rect(140, 24, 200, 142, '#6F3A20', 3, 4) + rect(154, 38, 172, 114, '#F6EBCF', 1.8) + `<svg x="154" y="38" width="172" height="114" viewBox="0 0 480 318">` + planks(0, 0, 480, 240, 8, '#EBC78C', '#D0A565') + parent(140, 130, true) + parent(340, 126, false) + table(238) + sandwich(240, 240, 1.3) + '</svg>' + rect(-5, 206, 490, 20, '#98613A') + ink(40, 215, 190, 216, 1, '#774627') + rect(0, 226, 480, 44, '#BE8B42', 0) + `<path d="M0,226H480" ${ol()}/>` + rect(44, 170, 44, 36, '#F4EFE0', 2.4, 5) + `<path d="M88,178q16,2 0,18" fill="none" ${ol(4)}/>` + path_('M392,206v-30h40v30z', '#D8483C') + path_('M412,176q-20,-34 -6,-50q12,18 6,50q8,-30 26,-34q0,24 -26,34z', '#6FAA3E'),
  planks(0, 0, 480, 210, 8, '#C99C5C', '#A97F42') + rect(196, 20, 88, 10, '#6F3A20', 2.4, 4) + path_('M212,30q28,34 56,0l8,46q18,6 24,20l8,96q-68,18 -136,0l8,-96q6,-14 24,-20z', '#E9C24A') + ink(222, 70, 216, 150, 1.4, '#C79C2C') + ink(262, 80, 270, 168, 1.4, '#C79C2C') + rect(204, 118, 72, 42, '#F0CF62', 2.4, 5) + path_('M250,170l22,-4 3,20 -22,3z', '#D98B4A', 1.8) + `<path d="M248,172l4,-6M256,170l4,-6M264,168l4,-6" ${ol(1.6)}/>` + path_('M196,96l16,-4 3,15 -15,4z', '#B9604A', 1.8) + rect(352, 34, 88, 104, '#F4EFE0', 2.4, 3) + rect(352, 34, 88, 20, '#D8483C') + [0, 1, 2, 3].map(r => [0, 1, 2, 3].map(c => `<path d="M${362 + c * 20},${64 + r * 18}l10,9m0,-9l-10,9" ${ol(1.8)}/>`).join('')).join('') + rect(-5, 206, 490, 20, '#98613A') + rect(0, 226, 480, 44, '#A97F42', 0) + jar(82, 206) + coins(140, 200, 5) + coins(404, 200, 3) + coins(374, 201, 2),
  rect(0, 0, 480, 270, '#8FD0EE', 0) + path_('M20,60q4,-26 32,-20q12,-22 34,-9q24,-8 26,16q18,4 12,18z', '#FFFDF5', 1.8) + path_('M380,44q4,-20 26,-15q10,-14 28,-5q18,-4 20,20z', '#FFFDF5', 1.8) + path_('M-5,190q40,-60 100,-30v60h-100zM385,170q50,-50 105,0v60h-105z', '#5E9B3A') + rect(0, 214, 480, 60, '#D9B271') + rect(96, 70, 288, 150, '#D8A557') + `<svg x="96" y="70" width="288" height="150" viewBox="0 0 288 150">` + planks(0, 0, 288, 150, 7) + '</svg>' + `<rect x="96" y="70" width="288" height="150" fill="none" ${ol()}/>` + path_('M74,74L118,20H362L406,74Z', '#8E3B2E') + ink(130, 50, 220, 51, 1.3, '#6B2A22') + ink(250, 38, 330, 39, 1.2, '#6B2A22') + door(208, 124, 66, 96) + window_(122, 124, 56, 54) + window_(302, 124, 56, 54) + [0, 1, 2, 3, 4, 5, 6, 7].map(i => path_(`M${104 + i * 34},92h34v14q-17,14 -34,0z`, i % 2 ? '#F4EFE0' : '#D8483C', 1.8)).join('') + sign(240, 62, .82) + [[118, 214], [350, 214]].map(p => rect(p[0], p[1] - 14, 26, 20, '#7A4A2C', 2) + path_(`M${p[0] - 4},${p[1] - 14}q4,-24 16,-18q14,-6 18,18z`, '#6FAA3E', 2) + ell(p[0] + 8, p[1] - 24, 4.5, 4.5, '#F2A7B8', 1.3) + ell(p[0] + 20, p[1] - 21, 4.5, 4.5, '#E9C24A', 1.3)).join('')
];
const C = [
  planks(0, 0, 480, 190, 8) + window_(186, 22, 108, 80) + post(0, 0, 22, 190) + post(458, 0, 22, 190) + parent(104, 78, true) + parent(376, 74, false) + table(170) + plate(240, 196, 100) + sandwich(240, 180, 1.25) + kid(240, 214, 1.05, true),
  planks(0, 0, 480, 214, 8, '#C99C5C', '#A97F42') + window_(34, 30, 84, 74, true) + rect(-5, 210, 490, 70, '#C9924E') + ink(40, 240, 190, 241, 1.3, '#AF7A3C') + ink(270, 254, 430, 253, 1.3, '#AF7A3C') + [0, 1, 2, 3, 4, 5].map(i => sandwich(238 + (i % 2 ? 9 : -7), 126 - i * 25, .84)).join('') + kid(240, 170, 1, true) + sandwich(400, 196, .6) + sandwich(84, 198, .6),
  B[2] + kid(240, 196, .72, true) + [[60, 120, '#E9C24A'], [150, 40, '#F2A7B8'], [330, 26, '#E9C24A'], [430, 110, '#D8483C'], [52, 186, '#F2A7B8'], [420, 190, '#6FAA3E'], [200, 24, '#D8483C']].map(p => path_(`M${p[0]},${p[1]}l9,4 -5,9 -9,-4z`, p[2], 1.4)).join('')
];
const svg = (s, extra = '') => `<svg viewBox="0 0 480 270" ${extra}>${s}</svg>`;
const jua = fs.readFileSync(path.join(__dirname, '../../../UI/마녀대화창_시안.html'), 'utf8').match(/@font-face\{[^}]*\}/)[0];
const shot = 'data:image/jpeg;base64,' + fs.readFileSync(process.argv[2]).toString('base64');
const beats = ['"평범하고 행복한 가정에 태어나"', '"열심히 일하고"', '"드디어 내 가게를 차렸는데"'];
const sets = [
  ['A', '내 눈으로 본 추억', A, ['식탁 건너편의 부모님이 웃고, 내 손이 샌드위치로 간다', '밤늦게 샌드위치를 만드는, 반창고 붙은 내 손', '내 가게의 문 앞에서 열쇠를 든 내 손'], '추천', '게임과 똑같이 주인공의 눈으로 봐서 "주인공은 안 나온다"는 규칙이 지켜진다. 가족의 얼굴이 보여 마음이 가장 잘 전해진다.', '손과 부모님 얼굴의 그림체를 마녀와 맞춰야 해서 다시 뽑는 일이 생기기 쉽다.'],
  ['B', '물건에 남은 추억', B, ['벽에 걸린 가족 사진과 찻잔', '기운 앞치마, 동전이 든 병, 빼곡히 지운 달력', '햇살 아래의 내 가게'], '', '사람이 거의 없어 그림체가 어긋날 걱정이 가장 적고 빨리 끝난다.', '차분해서 스쳐 지나가면 무슨 뜻인지 덜 읽힌다.'],
  ['C', '뒷모습의 꼬마 주인공', C, ['식탁에서 두 팔을 번쩍 든 꼬마', '샌드위치를 산더미처럼 들고 가는 뒷모습', '내 가게 앞에서 만세'], '', '가장 웃기고 한눈에 읽힌다. 대사의 우스운 분위기와 맞다.', '주인공이 뒷모습으로 나온다. "주인공은 화면에 안 나온다"를 바꿔야 한다.']
];
const shows = [
  ['1', '화면 가득 넘기기', `<div class="mem full">${svg(A[0])}</div>`, '추천', '가장 크게 보이고 만들기 쉽다. 가장자리를 하얗게 흐려 기억처럼 보이게 한다. 대화창이 아래 3분의 1을 가리므로, 진짜 그림은 중요한 것을 위쪽에 두고 뽑는다.'],
  ['2', '사진이 떨어져 쌓이기', `<div class="dimm"></div>` + [A[0], A[1], A[2]].map((s, i) => `<div class="mem photo p${i}">${svg(s)}</div>`).join(''), '', '세 장이 함께 남아 이야기가 이어져 보인다. 그림 하나하나는 작다.'],
  ['3', '필름처럼 옆으로 흐르기', `<div class="dimm"></div><div class="film">${[A[0], A[1], A[2]].map(s => svg(s)).join('')}</div>`, '', '"스쳐 간다"는 느낌이 가장 강하다. 읽을 틈이 짧다.']
];
fs.writeFileSync(path.join(__dirname, '주마등_밑그림_시안.html'), `<!DOCTYPE html><html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>주마등 밑그림 시안</title><style>${jua}
*{box-sizing:border-box}body{margin:0;background:#F6EBCF;color:#3D2814;font:18px/1.55 Jua,sans-serif;padding:32px 24px 60px}main{max-width:1320px;margin:auto}h1{font-size:34px;margin:0 0 4px;font-weight:400}h2{font-size:25px;margin:44px 0 8px;font-weight:400}p{margin:4px 0}
.row{display:grid;grid-template-columns:repeat(3,1fr);gap:16px;margin:10px 0}figure{margin:0}svg{display:block;width:100%}figure>svg{border:3px solid ${INK};border-radius:6px;background:#D8A557}figcaption{font-size:16px;margin-top:6px}figcaption b{display:block;font-weight:400;color:#8E2530}
.tag{background:#3F7A32;color:#fff;border-radius:6px;padding:1px 10px;font-size:16px;margin-left:8px}.good:before{content:"좋은 점 ";color:#3F7A32}.bad:before{content:"걸리는 점 ";color:#B9402F}
.game{position:relative;aspect-ratio:16/9;overflow:hidden;border:3px solid ${INK};border-radius:6px;background:url(${shot}) center/cover}.mem{position:absolute;overflow:hidden}.full{inset:0}.full:after{content:"";position:absolute;inset:0;box-shadow:inset 0 0 50px 22px #FFF8E6}.dimm{position:absolute;inset:0;background:#1C130E99}
.photo{width:46%;background:#FFFDF5;padding:2% 2% 5%;border:2px solid ${INK}}.p0{left:4%;top:7%;transform:rotate(-8deg)}.p1{left:50%;top:4%;transform:rotate(6deg)}.p2{left:27%;top:17%;transform:rotate(-2deg)}
.film{position:absolute;left:-22%;top:9%;width:144%;display:flex;gap:1.2%;padding:2.4% 1%;background:#1C130E;transform:rotate(-2deg)}.film svg{border:1px solid #F4EFE0}
.say{position:absolute;left:6%;right:6%;bottom:4%;height:29%;background:#CCDBED;border:2px solid ${INK};border-radius:4px;padding:2.5% 4%;font-style:italic;font-size:clamp(9px,1.12vw,15px);line-height:1.4}.say i{position:absolute;right:5%;top:-19%;background:#F6EBCF;border:2px solid ${INK};padding:0 10px;font-style:normal}
@media(max-width:800px){.row{grid-template-columns:1fr}.say{font-size:13px}}</style></head><body><main>
<h1>주마등 밑그림</h1><p>1라운드 뒤, "(평범하고 행복한 가정에 태어나 열심히 일하고 드디어 내 가게를 차렸는데, 나에게 어째서 이런 일이...)"에서 스쳐 가는 그림 세 장.</p><p>장면과 구도만 고르는 밑그림입니다. 진짜 그림은 고른 뒤에 게임 그림체로 새로 뽑습니다. "어째서 이런 일이..."에서는 그림이 걷히고 지금의 마녀 얼굴로 돌아옵니다.</p>
${sets.map(([k, n, imgs, caps, rec, good, bad]) => `<h2>${k}. ${n}${rec ? `<span class="tag">${rec}</span>` : ''}</h2><div class="row">${imgs.map((s, i) => `<figure>${svg(s)}<figcaption><b>${beats[i]}</b>${caps[i]}</figcaption></figure>`).join('')}</div><p class="good">${good}</p><p class="bad">${bad}</p>`).join('')}
<h2>보여 주는 방법 (게임 화면에 얹은 예상 모습)</h2><p>어느 장면을 골라도 셋 다 쓸 수 있습니다. 아래는 A로 만든 예입니다.</p><div class="row">${shows.map(([k, n, html, rec, t]) => `<figure><div class="game">${html}<div class="say"><i>주인공</i>(평범하고 행복한 가정에 태어나 열심히 일하고 드디어 내 가게를 차렸는데, 나에게 어째서 이런 일이...)</div></div><figcaption><b>${k}. ${n}${rec ? `<span class="tag">${rec}</span>` : ''}</b>${t}</figcaption></figure>`).join('')}</div>
</main></body></html>`);
