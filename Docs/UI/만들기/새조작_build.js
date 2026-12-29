// 새 조작(왼손 12키 + Shift·Space·1234, 오른손 방향키) 시안을 만든다. 저장소 맨 위에서: node Docs/UI/만들기/새조작_build.js
const fs=require('fs'),A='Assets/_Project/',b=p=>fs.readFileSync(p).toString('base64'),K=A+'Audio/Skins/Wood/Wood_',F=A+'Audio/Feel/Feel_',R=A+'Audio/Skins/Forest/Forest_';
const S={key:K+'Key',enter:K+'Confirm',wrong:F+'Wrong',undo:F+'Undo',lost:F+'ComboBreak',whoosh:F+'Fast',shield:F+'Shield',blow:R+'Blow',item:R+'LidPop'};
const I='Ham Turkey Tuna Chicken American Cheddar EggMayo Mozzarella Bacon Pepperoni Salami RoastBeef Lettuce Tomato Onion Olive Cucumber Pickle Mayo Jalapeno GreenPepper HoneyMustard SweetChilli Avocado'.split(' ');
const map=(e,f)=>JSON.stringify(Object.fromEntries(e.map(f)));
const V={FONT:b(A+'Art/Fonts/Jua-Regular.ttf'),PAPER:b(A+'Art/UI/Paper/UI_PaperTorn.png'),BG:b('Docs/UI/만들기/치는재미_배경.jpg'),BUG:b('Docs/UI/만들기/새조작_벌레.png'),SOUNDS:map(Object.entries(S),([k,v])=>[k,b(v+'.wav')]),ICONS:map(I,n=>[n,b(`${A}Art/UI/Icons/Ingredients/Icon_${n}.png`)])};
const out=fs.readFileSync('Docs/UI/만들기/새조작_tpl.html','utf8').replace(/%%(\w+)%%/g,(_,k)=>V[k]);
fs.writeFileSync('Docs/UI/새조작_시안.html',out);console.log(out.length>>10,'KB');
