// 조리대와 주문서를 가운데에 두는 시안을 만든다. (저장소 맨 위에서: node Docs/UI/만들기/조리대가운데_build.js)
// 가게 배경은 작은가게벽과 낡은가게의 확정 그림, 손님과 조리대는 물과빵_배경.jpg(게임을 찍은 것)에서 오려 쓴다. 빈 상판(조리대가운데_상판.png)은 조리대12칸/확정_유니티_뒤집기.jpg에서 오렸다.
const fs = require('fs'), { execFileSync } = require('child_process');
const D = 'Docs/UI/만들기/', S = 'Docs/Art/시안/', U = 'Assets/_Project/Art/UI/';
const b64 = path => {
  const data = fs.readFileSync(path);   // 받아 두지 않은 LFS 그림(포인터)은 git lfs smudge로 꺼내 읽는다
  return (data.subarray(0, 7).toString() === 'version' ? execFileSync('git', ['lfs', 'smudge'], { input: data, maxBuffer: 1e8 }) : data).toString('base64');
};
const items = ['Ham', 'Turkey', 'Tuna', 'Chicken', 'American', 'Cheddar', 'EggMayo', 'Mozzarella', 'Bacon', 'Pepperoni', 'Salami', 'RoastBeef'];
const values = {
  FONT: b64('Assets/_Project/Art/Fonts/Jua-Regular.ttf'), MID: b64(S + '작은가게벽/작은벽_낮_2.jpg'), SMALL: b64(S + '낡은가게/깨끗한모습_낮.jpg'),
  TOP: b64(D + '조리대가운데_상판.png'), SHOT: b64(D + '물과빵_배경.jpg'), GUESTS: b64(D + '첫날안내_손님.png'), CLOUD: b64(U + 'Paper/UI_CloudBubble.png'), BAG: b64(U + 'Shop/UI_TakeoutBag.png'),
  TORN: b64(U + 'Paper/UI_PaperTorn.png'), FACE: b64(U + 'Paper/UI_FaceHappy.png'), ROPE: b64(U + 'Paper/UI_Rope.png'), CLIP: b64(U + 'Paper/UI_Clip.png'),
  ICONS: JSON.stringify(Object.fromEntries(items.map(name => [name, 'data:image/png;base64,' + b64(U + `Icons/Ingredients/Icon_${name}.png`)])))
};
const page = fs.readFileSync(D + '조리대가운데_tpl.html', 'utf8').replace(/%%([A-Z]+)%%/g, (_, name) => { if (!values[name]) throw new Error('없는 자리: ' + name); return values[name]; });
fs.writeFileSync('Docs/UI/조리대가운데_시안.html', page);
console.log(Math.round(page.length / 1024) + ' KB');
