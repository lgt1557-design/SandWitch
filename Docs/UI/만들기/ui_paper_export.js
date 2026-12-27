// 시안(ui_paper_tpl.html)의 그림 코드로 게임에 쓰는 UI 그림(Assets/_Project/Art/UI/Paper/UI_*.png)을 다시 뽑는다.
// 저장소 맨 위 폴더에서: node Docs/UI/만들기/ui_paper_export.js [내보낼 폴더]. Chrome과 ffmpeg가 있어야 한다. 화면 크기의 2배로 뽑고 Unity에서는 Pixels Per Unit 200.
// 크기나 테두리 두께를 바꾸면 Unity의 Sprite Border와 WitchView의 병 자리 값도 같이 맞춘다.
const fs=require('fs'),path=require('path'),os=require('os'),{execFileSync:run}=require('child_process');
const out=process.argv[2]||'Assets/_Project/Art/UI/Paper',tmp=fs.mkdtempSync(path.join(os.tmpdir(),'uipaper'));
const chrome=['C:/Program Files/Google/Chrome/Application/chrome.exe','C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(fs.existsSync);
const t=fs.readFileSync(path.join(__dirname,'ui_paper_tpl.html'),'utf8'),sc=t.slice(t.indexOf('<script>')+8,t.indexOf('let v=62'));
const D=[ // 이름, 너비, 높이, 그림
['PaperTorn',480,262,"paper(torn(5,5,462,242),0,6)"],['PaperWide',1200,580,"paper(torn(5,5,1182,560,14),0,10)"],['PaperTag',156,84,"paper(box(6,6,138,66,2),0,1)"],
['Button',320,112,"board(box(6,6,302,94,2),'#ffffff','#bdb5b0',5,[6,8])"],['Clip',32,46,"clip(13,3)"],
['Rope',264,16,"`<rect y='2' width='264' height='11' fill='#8a6335'/><rect y='8' width='264' height='5' fill='#64431f'/>`+Array.from({length:12},(_,i)=>pen([i*22+6,11],[i*22+15,4],2.2,{o:.8})).join('')+`<rect y='1' width='264' height='2.6' fill='${INK}'/><rect y='12' width='264' height='3' fill='${INK}'/>`"],
['Rule',430,8,"pen([3,4],[427,4],3.6,{c:'#fff',bow:0})"],['Key',44,44,"`<rect x='.5' y='.5' width='43' height='43' rx='6' fill='#fff'/>`"],
['Gear',40,40,"gear(20,20,17,TX)"],['FaceHappy',40,40,"faceI(20,20,16,1,'#8fd37f')"],['FaceHungry',40,40,"faceI(20,20,16,0,'#f08a7c')"],
['Chevron',32,24,"`<path d='M7 7l9 9l9 -9' fill='none' stroke='${INK}' stroke-width='9' stroke-linecap='round' stroke-linejoin='round'/><path d='M7 7l9 9l9 -9' fill='none' stroke='#fff' stroke-width='4.5' stroke-linecap='round' stroke-linejoin='round'/>`"],
['BottleBack',100,340,"`<g transform='translate(50 195)'>${bottleBack()}</g>`"],['BottleMask',100,340,"`<g transform='translate(50 195)'>${poly(BOTTLE,'#fff')}</g>`"],['BottleFront',100,340,"`<g transform='translate(50 195)'>${bottleFront()}</g>`"],
['Wave',120,16,"`<path d='M0 8q15 -7 30 0t30 0t30 0t30 0V16H0Z' fill='#fff'/>`"],['WaveFoam',120,16,"`<path d='M0 8q15 -7 30 0t30 0t30 0t30 0' fill='none' stroke='#fff' stroke-width='4'/>`"],
['Slot',320,48,"board(box(6,8,302,26,1),'#7a5230','#5a3a20',5,[3,5])"],['Knob',56,84,"board(box(6,6,44,66,2),'#c98a4c','#94602f',5,[5,7],pen([22,25],[22,51],3,{o:.6})+pen([33,25],[33,51],3,{o:.6}))"]];
let y=0;const pos=D.map(d=>{const q=y;y+=d[2]+4;return q});
fs.writeFileSync(tmp+'/sheet.html','<!DOCTYPE html><meta charset="utf-8"><style>body{margin:0;background:transparent}svg{position:absolute;left:0;overflow:hidden}</style><body><script>'+sc+
 'document.body.innerHTML=['+D.map((d,i)=>`(seed=${91+i*7},'<svg style="top:${pos[i]}px" width="${d[1]}" height="${d[2]}">'+(${d[3]})+'</svg>')`).join(',')+'].join("");</script>');
run(chrome,['--headless=new','--disable-gpu','--hide-scrollbars','--force-device-scale-factor=2','--default-background-color=00000000','--user-data-dir='+tmp+'/prof','--window-size=1210,'+y,'--screenshot='+tmp+'/sheet.png','file:///'+tmp.replace(/\\/g,'/')+'/sheet.html'],{stdio:'ignore'});
D.forEach((d,i)=>run('ffmpeg',['-nostdin','-v','error','-y','-i',tmp+'/sheet.png','-vf',`crop=${d[1]*2}:${d[2]*2}:0:${pos[i]*2}`,'-frames:v','1','-update','1','-pix_fmt','rgba',path.join(out,'UI_'+d[0]+'.png')]));
console.log(D.length+'개를 '+out+'에 뽑음');
