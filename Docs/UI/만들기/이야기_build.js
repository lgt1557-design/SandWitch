// 이야기 시안을 한 파일로 묶는다 (저장소 맨 위에서): node Docs/UI/만들기/이야기_build.js 축제대결|강도단먹이기 그림.json
const fs=require('fs'),d='Docs/UI/만들기/',[,,n,j]=process.argv,r=f=>fs.readFileSync(f,'utf8');
const font=fs.readFileSync('Assets/_Project/Art/Fonts/Jua-Regular.ttf').toString('base64');let body=r(d+n+'_tpl.html');
const used=JSON.parse(r(j));
body=body.replace('/*CSS*/',()=>`@font-face{font-family:Jua;src:url(data:font/ttf;base64,${font})}\n`+r(d+'이야기_공통.css')).replace('/*JS*/',()=>'const ART='+JSON.stringify(used)+';\n'+r(d+'이야기_공통.js'));
fs.writeFileSync(`Docs/UI/${n}_시안.html`,body);console.log(n,(body.length/1e6).toFixed(1)+'MB',Object.keys(used).length+'장');
