// 제목 글자 그림(Assets/_Project/Art/UI/Title/UI_TitleLogo.png)을 시안(title_tpl.html)의 그림 코드로 뽑는다.
// 저장소 맨 위 폴더에서: node Docs/UI/만들기/title_logo_export.js. Chrome이 있어야 한다. 화면 크기(920x330)의 2배로 뽑는다.
const fs=require('fs'),path=require('path'),os=require('os'),{execFileSync:run}=require('child_process');
const out=path.resolve('Assets/_Project/Art/UI/Title'),tmp=fs.mkdtempSync(path.join(os.tmpdir(),'title'));
const chrome=['C:/Program Files/Google/Chrome/Application/chrome.exe','C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(fs.existsSync);
const lib=fs.readFileSync(path.join(__dirname,'ui_paper_tpl.html'),'utf8'),tpl=fs.readFileSync(path.join(__dirname,'title_tpl.html'),'utf8');
const cut=(s,a,b)=>s.slice(s.indexOf(a),s.indexOf(b));
fs.mkdirSync(out,{recursive:true});
fs.writeFileSync(tmp+'/logo.html',`<!DOCTYPE html><meta charset="utf-8"><style>@font-face{font-family:Jua;src:url(data:font/ttf;base64,${fs.readFileSync('Assets/_Project/Art/Fonts/Jua-Regular.ttf').toString('base64')})}body{margin:0;background:transparent}svg{display:block}svg text{font-family:Jua}</style><svg width="920" height="330"></svg><script>`+
 cut(lib,'const INK','function rope()')+cut(tpl,'const cx=','const btn=')+`document.fonts.load('100px Jua','SandWitch').then(()=>document.querySelector('svg').innerHTML=logo(456,264,184));</script>`);
run(chrome,['--headless=new','--disable-gpu','--hide-scrollbars','--force-device-scale-factor=2','--default-background-color=00000000','--virtual-time-budget=4000','--user-data-dir='+tmp+'/prof','--window-size=920,330','--screenshot='+out+'/UI_TitleLogo.png','file:///'+tmp.replace(/\\/g,'/')+'/logo.html'],{stdio:'ignore'});
console.log(out);
