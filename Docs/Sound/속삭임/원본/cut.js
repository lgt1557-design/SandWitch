// 원본(VARCO Sound)에서 쓸 곳만 잘라 후보를 만들고 듣기 페이지를 만든다.  실행: node cut.js
const fs=require('fs'),p=require('path'),{execFileSync:x}=require('child_process'),R=44100,H=__dirname,O=p.join(H,'../후보'),ROOT=p.join(H,'../../../..');
// [이름, 설명, 조각들[원본, 시작, 길이, 놓을 때, 크기]]
const C=[
['일어서기','"더 먹고 싶지?" 토끼, 거북이 차례로 벌떡 일어날 때. 거북이는 조금 낮게 들립니다',[
 ['뿅','짧은 만화 점프',[['cartoon_hop_2',0,.42,0,1]]],
 ['띠용','용수철이 튕기고 떨림이 남음',[['cartoon_hop_5',0,.75,0,1]]],
 ['퉁','낮고 둥근 튕김',[['cartoon_hop_1',0,.6,0,1]]],
 ['타닥','나무 위에 작은 두 발이 닿음',[['animal_taps_1',.05,.3,0,1],['animal_taps_1',.54,.35,.13,1]]]]],
['속삭임','"(속닥 속닥)"이 나올 때 한 번',[
 ['소곤소곤','숨소리 섞인 말이 짧게 이어짐',[['whisper_secret_2',0,3.0,0,1]]],
 ['은밀하게','한 번에 길게 속삭임',[['whisper_secret_3',.08,2.6,0,1]]],
 ['속닥속닥','끊어 말하는 속삭임',[['whisper_secret_5',0,2.9,0,1]]],
 ['쓰읍 쓰읍','만화처럼 "psst" 세 번',[['cartoon_whisper_5',0,.72,0,1],['cartoon_whisper_5',2.62,.72,.68,1],['cartoon_whisper_5',5.45,.8,1.36,1]]]]],
['충격','대화창이 사라지고 둘이 이쪽을 홱 돌아볼 때',[
 ['헉!','둘이 짧게 놀라는 목소리',[['cute_gasp_4',0,.62,0,1]]],
 ['히이익','떨리는 비명이 이어짐',[['cute_gasp_5',.12,1.53,0,1]]],
 ['두둥','낮은 피아노와 현이 한 번 쿵',[['cartoon_sting_1',0,2.2,0,1]]],
 ['덜덜덜','낮게 떨리며 잦아듦',[['shock_effect_3',0,1.2,0,1]]],
 ['헉! + 두둥','목소리와 쿵을 함께',[['cartoon_sting_1',0,2.2,0,.75],['cute_gasp_4',0,.62,.04,1]]]]]];
const read=(n,s,d)=>{const b=x('ffmpeg',['-v','error','-i',p.join(H,n+'.wav'),'-ss',String(s),'-t',String(d),'-ac','1','-ar',String(R),'-f','f32le','-'],{maxBuffer:1e8});const a=new Float32Array(b.buffer.slice(b.byteOffset,b.byteOffset+b.length)),fi=.003*R|0,fo=Math.min(.35*d,.4)*R|0;let k=0;for(const v of a)k=Math.max(k,Math.abs(v));for(let i=0;i<a.length;i++){a[i]/=k;if(i<fi)a[i]*=i/fi;if(i>a.length-fo)a[i]*=((a.length-i)/fo)**1.5}return a};
fs.rmSync(O,{recursive:true,force:true});fs.mkdirSync(O,{recursive:true});const W={};
C.forEach(([g,,L],k)=>L.forEach(([n,,parts],j)=>{const ps=parts.map(([f,s,d,at,v])=>[read(f,s,d),at*R|0,v]);const a=new Float32Array(Math.max(...ps.map(([q,o])=>q.length+o)));ps.forEach(([q,o,v])=>q.forEach((y,i)=>a[i+o]+=y*v));
const e=.05*R|0;let top=0,pk=0;for(let q=0;q+e<=a.length;q+=400){let z=0;for(let i=q;i<q+e;i++)z+=a[i]**2;top=Math.max(top,Math.sqrt(z/e))}for(const v of a)pk=Math.max(pk,Math.abs(v));const G=Math.min([.17,.11,.22][k]/top,.9/pk);
const w=Buffer.alloc(44+a.length*2);w.write('RIFF',0);w.writeUInt32LE(36+a.length*2,4);w.write('WAVEfmt ',8);w.writeUInt32LE(16,16);w.writeUInt16LE(1,20);w.writeUInt16LE(1,22);w.writeUInt32LE(R,24);w.writeUInt32LE(R*2,28);w.writeUInt16LE(2,32);w.writeUInt16LE(16,34);w.write('data',36);w.writeUInt32LE(a.length*2,40);a.forEach((v,i)=>w.writeInt16LE(Math.round(v*G*32767),44+i*2));
fs.writeFileSync(p.join(O,`${g}_${j+1}.wav`),w);W[k+'_'+j]=w.toString('base64');console.log(g,j+1,n,(a.length/R).toFixed(2)+'s','rms',(top*G).toFixed(2),'peak',(pk*G).toFixed(2))}));
const music=x('ffmpeg',['-v','error','-ss','8','-t','24','-i',p.join(ROOT,'Assets/_Project/Audio/Music/Medieval/Feast1_x100.ogg'),'-ac','1','-b:a','80k','-f','mp3','-'],{maxBuffer:1e8}).toString('base64');
const img=i=>'data:image/jpeg;base64,'+fs.readFileSync(p.join(H,'../그림',i+'.jpg')).toString('base64');
fs.writeFileSync(p.join(H,'../듣기_속삭임.html'),`<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>토끼와 거북이 장면 소리 후보</title><style>
body{margin:0;background:#26381f;color:#3d2814;font:17px/1.5 "Malgun Gothic",sans-serif;display:flex;justify-content:center;padding:24px 16px}main{background:#f7ecd2;border:3px solid #1c130e;border-radius:10px;padding:22px 26px;width:100%;max-width:860px;box-sizing:border-box}h1{font-size:23px;margin:0 0 4px}h2{font-size:19px;margin:22px 0 0}p{margin:0 0 10px}
#s{display:block;width:100%;aspect-ratio:16/9;object-fit:cover;border:3px solid #1c130e;border-radius:8px;box-sizing:border-box}.bar{display:flex;flex-wrap:wrap;gap:10px 20px;align-items:center;margin-top:12px}#all{font:inherit;font-weight:bold;background:#cb3e3c;color:#fff;border:2px solid #1c130e;border-radius:8px;padding:9px 20px;cursor:pointer}
.g{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(240px,100%),1fr));gap:10px}.c{display:flex;gap:12px;align-items:center;text-align:left;font:inherit;color:inherit;background:#fffaf0;border:2px solid #1c130e;border-radius:8px;padding:9px 12px;cursor:pointer}.c b{background:#3d2814;color:#fff;border-radius:6px;padding:2px 11px}.c small{display:block;color:#6d5338}.c.on{background:#ffdf8e}button:focus-visible{outline:3px solid #cb3e3c}#pick{font-weight:bold}</style>
<main><h1>토끼와 거북이 장면 소리</h1><p>후보를 누르면 그 소리가 나고 골라집니다. 셋을 고른 뒤 장면을 이어서 들어 보세요.</p><img id="s" alt="게임 장면" src="${img(1)}">
<div class="bar"><button id="all">장면 이어서 듣기 (Space)</button><label><input type="checkbox" id="m"> 음악 함께 켜기</label><span id="pick"></span></div>
${C.map(([g,d,L],k)=>`<h2>${g}</h2><p>${d}</p><div class="g">${L.map(([n,t],j)=>`<button class="c" data-k="${k}" data-j="${j}"><b>${j+1}</b><span><strong>${n}</strong><small>${t}</small></span></button>`).join('')}</div>`).join('')}
<p style="margin:20px 0 0"><small>Powered by VARCO Sound</small></p></main><script>
const W=${JSON.stringify(W)},N=${JSON.stringify(C.map(c=>[c[0],c[2].map(l=>l[0])]))},I=[${[1,2,3].map(i=>JSON.stringify(img(i))).join(',')}],M="${music}",$=i=>document.getElementById(i),x=new AudioContext(),B={},P=[0,0,0];let live=[],tm=[],mus=null;
const dec=s=>x.decodeAudioData(Uint8Array.from(atob(s),c=>c.charCodeAt(0)).buffer);const ready=Promise.all(Object.keys(W).map(async k=>B[k]=await dec(W[k])));
const one=(k,at,rate)=>{const q=x.createBufferSource();q.buffer=B[k+'_'+P[k]];q.playbackRate.value=rate;q.connect(x.destination);q.start(x.currentTime+at);live.push(q)};
const fire=k=>{$('s').src=I[k];one(k,.02,1);if(k==0)one(0,.32,.8)};
const stop=()=>{live.forEach(q=>{try{q.stop()}catch{}});live=[];tm.forEach(clearTimeout);tm=[]};
const show=()=>{document.querySelectorAll('.c').forEach(c=>c.classList.toggle('on',P[c.dataset.k]==c.dataset.j));$('pick').textContent='고른 것: '+N.map(([g,l],k)=>g+' '+(P[k]+1)).join(', ')};
async function all(){await x.resume();await ready;stop();const w=B['1_'+P[1]].duration*1000;fire(0);tm=[setTimeout(()=>fire(1),1700),setTimeout(()=>fire(2),1700+w+350)]}
document.querySelectorAll('.c').forEach(c=>c.onclick=async()=>{P[c.dataset.k]=+c.dataset.j;show();await x.resume();await ready;stop();fire(+c.dataset.k);c.blur()});$('all').onclick=()=>{all();$('all').blur()};
addEventListener('keydown',e=>{if(e.code=='Space'&&!e.repeat){e.preventDefault();all()}});
$('m').onchange=async()=>{await x.resume();if(mus){mus.stop();mus=null}if($('m').checked){const b=await dec(M);if(!$('m').checked)return;mus=x.createBufferSource();const g=x.createGain();g.gain.value=.25;mus.buffer=b;mus.loop=true;mus.connect(g).connect(x.destination);mus.start()}};show();</script></html>`);
