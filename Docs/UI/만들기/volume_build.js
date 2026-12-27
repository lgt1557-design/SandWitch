// 설정창의 소리 크기 시안(Docs/UI/소리크기_시안.html)을 만든다. 그림 코드는 ui_paper_tpl.html의 것을 함께 쓴다.
// 저장소 맨 위 폴더에서: node Docs/UI/만들기/volume_build.js <setbg.jpg(제목 화면의 설정창을 찍은 것), music.mp3, key.mp3가 있는 폴더>
const fs=require('fs'),path=require('path'),b=f=>fs.readFileSync(f).toString('base64');
const lib=fs.readFileSync(path.join(__dirname,'ui_paper_tpl.html'),'utf8'),dir=process.argv[2];
const map={FONT:b('Assets/_Project/Art/Fonts/Jua-Regular.ttf'),LIB:lib.slice(lib.indexOf('<script>')+8,lib.indexOf('function rope()')),BG:b(dir+'/setbg.jpg'),MUSIC:b(dir+'/music.mp3'),KEY:b(dir+'/key.mp3')};
fs.writeFileSync('Docs/UI/소리크기_시안.html',fs.readFileSync(path.join(__dirname,'volume_tpl.html'),'utf8').replace(/@@(\w+)@@/g,(_,k)=>map[k]));
