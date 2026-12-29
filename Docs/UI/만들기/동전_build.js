// 동전 그림의 시안을 만든다. (저장소 맨 위에서: node Docs/UI/만들기/동전_build.js)
// 받아 두지 않은 LFS 그림(포인터)은 git lfs smudge로 꺼내 읽는다.
const fs = require('fs'), { execFileSync } = require('child_process');
const D = 'Docs/UI/만들기/', A = 'Assets/_Project/Art/';
function read(path) {
  const data = fs.readFileSync(path);
  return data.subarray(0, 7).toString() === 'version' ? execFileSync('git', ['lfs', 'smudge'], { input: data, maxBuffer: 1e8 }) : data;
}
const b64 = path => read(path).toString('base64');
const items = ['Ham', 'Turkey', 'Tuna', 'Chicken', 'American', 'Cheddar', 'EggMayo', 'Mozzarella', 'Bacon', 'Pepperoni', 'Salami', 'RoastBeef'];
const values = {
  FONT: b64(A + 'Fonts/Jua-Regular.ttf'), SHOP: b64(D + '쿼터뷰가게_배경1.jpg'), PAPER: b64(A + 'UI/Paper/UI_PaperWide.png'),
  ICONS: items.map(name => `${name}:"data:image/png;base64,${b64(A + `UI/Icons/Ingredients/Icon_${name}.png`)}"`).join(',')
};
const page = fs.readFileSync(D + '동전_tpl.html', 'utf8').replace(/%%([A-Z]+)%%/g, (_, key) => values[key]);
fs.writeFileSync('Docs/UI/동전_시안.html', page);
console.log(Math.round(page.length / 1024) + ' KB');
