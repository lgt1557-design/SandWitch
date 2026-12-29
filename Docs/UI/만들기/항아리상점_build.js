// 팁 항아리를 마을에서 사는 시안을 만든다. (저장소 맨 위에서: node Docs/UI/만들기/항아리상점_build.js)
// 받아 두지 않은 LFS 그림(포인터)은 git lfs smudge로 꺼내 읽는다.
const fs = require('fs'), { execFileSync } = require('child_process');
const D = 'Docs/UI/만들기/', A = 'Assets/_Project/Art/';
function read(path) {
  const data = fs.readFileSync(path);
  return data.subarray(0, 7).toString() === 'version' ? execFileSync('git', ['lfs', 'smudge'], { input: data, maxBuffer: 1e8 }) : data;
}
const b64 = path => read(path).toString('base64');
const png = path => 'data:image/png;base64,' + b64(A + 'UI/' + path), jpg = name => 'data:image/jpeg;base64,' + b64(D + `항아리상점_배경${name}.jpg`);
const values = {
  FONT: b64(A + 'Fonts/Jua-Regular.ttf'), JAR: png('Shop/UI_TipJarIcon.png'),
  GOLD: png('Coins/UI_CoinGold.png'), SILVER: png('Coins/UI_CoinSilver.png'), BRONZE: png('Coins/UI_CoinBronze.png'),
  BGA: jpg('A'), BGB: jpg('B'), BGC: jpg('C')
};
const page = fs.readFileSync(D + '항아리상점_tpl.html', 'utf8').replace(/%%([A-Z]+)%%/g, (_, key) => values[key]);
fs.writeFileSync('Docs/UI/항아리상점_시안.html', page);
console.log(Math.round(page.length / 1024) + ' KB');
