// 뽑은 그림을 대화창과 함께 게임 화면 크기로 얹어 본다. node 게임화면_비교.js <대화 장면 게임 화면.jpg>
const fs = require('fs'), path = require('path');
const jua = fs.readFileSync(path.join(__dirname, '../../../UI/마녀대화창_시안.html'), 'utf8').match(/@font-face\{[^}]*\}/)[0];
const img = f => `data:image/${/png$/.test(f) ? 'png' : 'jpeg'};base64,` + fs.readFileSync(f).toString('base64');
const say = '<div class="say"><i>주인공</i>(평범하고 행복한 가정에 태어나 열심히 일하고 드디어 내 가게를 차렸는데, 나에게 어째서 이런 일이...)</div>';
const cell = (f, t) => { const p = path.join(__dirname, f); return `<figure><div class="game">${fs.existsSync(p) ? `<img src="${img(p)}"><div class="edge"></div>${say}` : '<p class="none">VARCO에서 실패해 아직 없음</p>'}</div><figcaption>${t}</figcaption></figure>`; };
fs.writeFileSync(path.join(__dirname, '주마등_게임화면_비교.html'), `<!DOCTYPE html><html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>주마등 그림: 게임 화면 비교</title><style>${jua}
*{box-sizing:border-box}body{margin:0;background:#F6EBCF;color:#3D2814;font:18px/1.5 Jua,sans-serif;padding:28px 24px}main{max-width:1320px;margin:auto}h1{font-size:32px;font-weight:400;margin:0 0 14px}.row{display:grid;grid-template-columns:1fr 1fr;gap:18px}figure{margin:0}figcaption{margin-top:6px}
.game{position:relative;aspect-ratio:16/9;overflow:hidden;border:3px solid #1C130E;border-radius:6px;background:#E6D3A6}.game img{width:100%;height:100%;object-fit:cover;display:block}.edge{position:absolute;inset:0;box-shadow:inset 0 0 60px 18px #FFF8E6cc}.none{text-align:center;margin-top:24%}
.say{position:absolute;left:6%;right:6%;bottom:4%;height:29%;background:#CCDBED;border:2px solid #1C130E;border-radius:4px;padding:2.6% 4%;font-style:italic;font-size:clamp(11px,1.6vw,21px);line-height:1.4}.say i{position:absolute;right:5%;top:-15%;background:#F6EBCF;border:2px solid #1C130E;padding:0 14px;font-style:normal}
@media(max-width:800px){.row{grid-template-columns:1fr}}</style></head><body><main><h1>주마등 그림을 게임 화면에 얹은 예상 모습</h1><div class="row">
${cell('A1_가족_원본.png', '1. 평범하고 행복한 가정에 태어나')}${cell('A2_일_원본.png', '2. 열심히 일하고')}${cell('A3_가게_원본.png', '3. 드디어 내 가게를 차렸는데')}
<figure><div class="game"><img src="${img(process.argv[2])}"></div><figcaption>비교: 지금 게임의 대화 장면 (실제 화면)</figcaption></figure></div></main></body></html>`);
