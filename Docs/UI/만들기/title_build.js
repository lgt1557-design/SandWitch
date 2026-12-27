// 제목 화면 시안(Docs/UI/제목화면_시안.html)을 만든다. 그림 코드는 ui_paper_tpl.html의 것을 함께 쓴다.
// 저장소 맨 위 폴더에서: node Docs/UI/만들기/title_build.js <room.jpg, witch.jpg, forest.jpg가 있는 폴더>
const fs=require('fs'),path=require('path'),b=f=>fs.readFileSync(f).toString('base64');
const lib=fs.readFileSync(path.join(__dirname,'ui_paper_tpl.html'),'utf8'),dir=process.argv[2];
const map={FONT:b('Assets/_Project/Art/Fonts/Jua-Regular.ttf'),LIB:lib.slice(lib.indexOf('<script>')+8,lib.indexOf('function rope()')),ROOM:b(dir+'/room.jpg'),WITCH:b(dir+'/witch.jpg'),FOREST:b(dir+'/forest.jpg')};
fs.writeFileSync('Docs/UI/제목화면_시안.html',fs.readFileSync(path.join(__dirname,'title_tpl.html'),'utf8').replace(/@@(\w+)@@/g,(_,k)=>map[k]));
