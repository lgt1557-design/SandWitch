// 써는 동작과 소리. 바꿔 보려면 MOVES(박자: 초), poseOf(몸과 칼), TONES(소리)를 고친다.
const SECONDS=4,DESKS={meat:{z:-9.9,n:'고기 손질대'},veg:{z:-7.7,n:'야채 손질대'}},STAND=-13.85,TABLE=-12.6;
const SAUCE=['HoneyMustard','SweetChilli','Mayo'];
const KO={Ham:'햄',Turkey:'칠면조',Tuna:'참치',American:'아메리칸 치즈',Bacon:'베이컨',Pepperoni:'페퍼로니',Salami:'살라미',Chicken:'닭고기',Cheddar:'체다 치즈',EggMayo:'에그마요',Mozzarella:'모차렐라',RoastBeef:'로스트비프',Lettuce:'양상추',Tomato:'토마토',Onion:'양파',Cucumber:'오이',GreenPepper:'피망',HoneyMustard:'허니머스터드',SweetChilli:'스위트칠리',Olive:'올리브',Pickle:'피클',Mayo:'마요네즈',Jalapeno:'할라피뇨',Avocado:'아보카도'};
const TINT={Ham:'e88d92',Turkey:'e9cfa8',Tuna:'c98a72',American:'f7b733',Bacon:'b5453a',Pepperoni:'c43c2c',Salami:'a83a3a',Chicken:'e8c08a',Cheddar:'f39a2b',EggMayo:'f5e08a',Mozzarella:'f6efdc',RoastBeef:'9a4a3a',Lettuce:'8fd04a',Tomato:'d8362a',Onion:'e9d6e6',Cucumber:'6fae45',GreenPepper:'3f9a3a',HoneyMustard:'e6a91f',SweetChilli:'d8421f',Olive:'6a7a2c',Pickle:'8a9a35',Mayo:'f8f0d2',Jalapeno:'4f9a30',Avocado:'9cc05a'};
const rgb=h=>[0,2,4].map(i=>parseInt(h.substr(i,2),16)/255);
// 한 마디(bar)의 길이와 칼이 닿는 때(hits). 마디를 되풀이해 4초를 채운다
const MOVES={
 A:{n:'A. 저절로 써는 마법 칼',meat:{bar:.8,hits:[.55]},veg:{bar:.8,hits:[.1,.22,.34,.46]}},
 B:{n:'B. 발판에 올라 손으로 썰기',stool:1,meat:{bar:.8,hits:[.55]},veg:{bar:.8,hits:[.1,.22,.34,.46]}},
 C:{n:'C. 온몸으로 뛰기, 두 손 칼',stool:1,meat:{bar:1,hits:[.66]},veg:{bar:1,hits:[.08,.2,.32,.44,.56,.68],two:1}}};
const POUR={bar:2,hits:[.45]};
const TONES={
 '가':{n:'가. 같은 칼, 높낮이만',meat:()=>[['Prep_Key',.7,.95]],veg:()=>[['Prep_Key',1.35,.42]]},
 '나':{n:'나. 칼 + 재료 소리',meat:()=>[['Prep_Key',.72,.75],['Pack_Wrong',.75,.75]],veg:(i)=>[['Prep_Key',1.3,.36],...(i?[]:[['Forest_Bite_'+(1+Math.floor(Math.random()*3)),1.4,.34]])]},
 '다':{n:'다. 나무 도마',meat:()=>[['Wood_Wrong',.72,1]],veg:()=>[['Wood_Key',1.5,.38]]}};
const START={Forest_Bite_1:.018,Forest_Bite_2:.02,Forest_Bite_3:.021,Eaten_Sauce:.083,Wood_Key:.01,Wood_Wrong:.01,Prep_Key:.006,Pack_Wrong:.005};   // 파일의 앞머리에서 소리가 날 때까지(초)
const SHOWN={move:'B',tone:'나',view:'near',stool:'on',desk:'meat'};
const isSauce=i=>SAUCE.includes(i),beatOf=(move,desk,item)=>isSauce(item)?POUR:MOVES[move][desk];
const hitsOf=b=>Array.from({length:Math.round(SECONDS/b.bar)},(_,k)=>b.hits.map((h,i)=>({t:k*b.bar+h,i}))).flat();
// 4초 동안 날 소리 전부: {t, clip, rate, vol}
function soundsOf(move,tone,desk,item){const out=[],put=(t,l,wobble)=>{for(const[clip,rate,vol]of l)out.push({t,clip,rate:rate*(1+(Math.random()*2-1)*wobble),vol})};
 for(const h of hitsOf(beatOf(move,desk,item)))put(h.t,isSauce(item)?[['Eaten_Sauce',.92,.42]]:TONES[tone][desk](h.i),desk=='meat'?.03:.06);
 if(isSauce(item)){put(.06,[['Forest_LidPop',1,.9]],0)}
 put(SECONDS-.02,[['Shop_PutDown',1.25,.4]],0);return out}

// 몸
const NAME=BONES.map(b=>b[0]),IX=Object.fromEntries(NAME.map((n,i)=>[n,i])),ease=u=>{u=Math.min(1,Math.max(0,u));return u*u*(3-2*u)},mix=(a,b,k)=>a.map((v,i)=>v+(b[i]-v)*k);
function skeleton(root,turn,reach){const M=[];const get=i=>{if(M[i])return M[i];const[n,p,up]=BONES[i];let m=up<0?root:get(up);if(turn[n])m=mul(m,about(p,turn[n]));
  const side=n=='LeftArm'?'L':n=='RightArm'?'R':0;if(side){const to=reach[side],from=at(m,p),inv=[0,1,2].map(a=>{const d=to.map((v,k)=>v-from[k]);return m[a*4]*d[0]+m[a*4+1]*d[1]+m[a*4+2]*d[2]});m=mul(m,about(p,aim([side=='L'?-1:1,0,0],inv)))}return M[i]=m};
 BONES.forEach((_,i)=>get(i));return M}
const hand=(M,s)=>{const n=s=='L'?'LeftHand':'RightHand',p=BONES[IX[n]][1];return at(M[IX[n]],[p[0]+(s=='L'?-.05:.05),p[1],p[2]])};
const wave=(b,t,only)=>{const h=hitsOf(b).filter(x=>only===undefined||x.i%2==only).map(x=>x.t);let a=h[0]-b.bar*(b.hits.length>1?.45:1),z=h[0];for(const x of h){if(x<=t)a=x;if(x>t){z=x;break}z=x+b.bar}return{u:Math.min(1,(t-a)/(z-a)),gap:z-a,since:t-a>=0&&t>=h[0]?t-a:9}};
const heavy=u=>u<.2?0:u<.8?ease((u-.2)/.6):1-((u-.8)/.2)**2,light=u=>Math.sin(Math.PI*u);
const TOP=.96,CUT=.1;   // 상판 높이, 칼이 닿는 x (m)
// 손으로 써는 안은 써는 동안 비켜 서서 몸을 카메라 쪽으로 튼다. 오른쪽만 보고 서면 넓은 모자가 손과 칼을 가린다.
const TURN={side:-.44,step:.5,yaw:42*RAD,food:.8},FAR=1.13;   // 비키는 만큼, 다가서는 만큼, 트는 각, 그 자리에서 재료까지. FAR는 서 있던 자리에서 재료까지
const byHand=()=>SHOWN.move!='A',frameOf=(desk,on)=>all(shift(STAND,0,DESKS[desk].z),turnY(Math.PI/2),byHand()?all(shift(TURN.side*on,0,TURN.step*on),turnY(TURN.yaw*on)):I4());
// 주인공 기준(앞이 z)의 자세 하나. on: 써는 정도 0~1 (들어가고 나올 때 부드럽게)
function poseOf(move,desk,item,t,on){const p={y:0,lean:0,squash:0,spine:0,head:0,R:[.34,.42,.2],L:[-.34,.42,.2],tools:[]},b=item&&beatOf(move,desk,item),mv=MOVES[move],Z=(byHand()?TURN.food:FAR)-.23;   // Z: 손잡이를 쥐는 거리
 if(!item){p.squash=Math.sin(performance.now()/500)*.006;return p}
 const w=wave(b,t),pour=isSauce(item),hit=Math.exp(-w.since*(desk=='meat'?9:22));
 if(move!='A'){p.y=(SHOWN.stool=='on'?.26:0)*on;p.head=.2*on}
 if(pour){const u=(t%b.bar)/b.bar,tip=ease((u-.06)/.16)-ease((u-.5)/.2),sway=Math.sin(u*Math.PI*2);p.lean=(.05+.08*tip)*on;
  const jar=[0,1.24+.1*tip,Z-.04+.04*tip];p.jar={at:jar,tip:tip*1.95,flow:u>.2&&u<.48};
  if(move!='A'){p.R=mix(p.R,[.1,jar[1],jar[2]],on);p.L=mix(p.L,[-.1,jar[1],jar[2]],on);p.spine=.05*tip}else{p.jar.at=[0,1.42+.12*tip+.02*sway,Z+.05]}return p}
 if(desk=='meat'){const h=heavy(w.u);
  if(move=='A'){p.lean=(.02-.07*h+.14*hit)*on;p.squash=-.05*hit*on;p.tools.push({at:[CUT,1.08+.62*h,Z-.05*h],tip:-.75*h})}
  else{const c=move=='C',jump=c?Math.sin(Math.PI*Math.min(1,Math.max(0,(w.u-.42)/.58))):0;p.y+=.42*jump*on;p.lean=(.02-.12*h+.05*hit)*on;p.spine=(.02-.14*h+.07*hit)*on;p.squash=(-(c?.1:.05)*hit+(c?.05:0)*jump)*on;p.legs=jump*.7;
   p.R=mix(p.R,[CUT+(c?.3:.5)*h,1.05+.5*h,Z+.02-.38*h],on);p.L=mix(p.L,c?[CUT-.05+.1*h,1.05+.5*h,Z-.25*h]:[-.2,1.12,Z+.12],on);p.tools.push({hand:'R',tip:-1.05*h})}
 }else{const h=light(w.u)*Math.min(1,w.gap/.2),rest=w.gap>.2?Math.sin(Math.PI*w.u):0;
  if(move=='A'){p.lean=(.05+.03*hit-.03*rest)*on;p.squash=-.012*hit*on;p.tools.push({small:1,at:[CUT,1.05+.12*h,Z+.02],tip:-.3*h})}
  else if(!mv.veg.two){p.lean=.1*on;p.spine=(.1+.03*hit-.04*rest)*on;p.R=mix(p.R,[CUT,1.04+.13*h,Z+.05],on);p.L=mix(p.L,[-.14-.05*rest,1.1,Z+.12],on);p.tools.push({small:1,hand:'R',tip:-.35*h})}
  else{const f=i=>{const v=wave(b,t,i);return light(v.u)*Math.min(1,v.gap/.24)};p.lean=.1*on;p.spine=(.1-.05*rest)*on;p.roll=(f(0)-f(1))*.07*on;p.R=mix(p.R,[.17,1.04+.22*f(0),Z+.05],on);p.L=mix(p.L,[-.17,1.04+.22*f(1),Z+.05],on);p.tools.push({small:1,hand:'R',tip:-.6*f(0)},{small:1,hand:'L',tip:-.6*f(1)})}}
 return p}
const STEEL=[.78,.82,.84],WOOD=[.42,.22,.12],LIGHTWOOD=[.62,.38,.2],WHITE=[.95,.93,.86];
function figure(desk,item,t,on,done){const place=frameOf(desk,on),table=frameOf(desk,1),FOOD=byHand()?TURN.food:FAR,p=poseOf(SHOWN.move,desk,item,t,on),out=[];
 const root=all(place,shift(0,p.y,0),turnX(p.lean),turnZ(p.roll||0),size(1-p.squash*.6,1+p.squash,1-p.squash*.6)),legs=turnX(-(p.legs||0)*.8),reach={R:at(place,p.R),L:at(place,p.L)};
 const M=skeleton(root,{Spine:turnX(p.spine),Neck:turnX(p.head),LeftUpLeg:legs,RightUpLeg:legs},reach);out.push({m:'Witch',bones:M});
 const thing=(m,at,s,c,r=I4())=>out.push({m,at:all(table,shift(...at),r,size(...s)),c});
 if(item&&MOVES[SHOWN.move].stool&&SHOWN.stool=='on')thing('Box',[0,.12,.04],[.72,.24,.62],LIGHTWOOD);
 const facing=[...place.slice(0,12),0,0,0,1];
 for(const k of p.tools){const base=k.hand?all(shift(...hand(M,k.hand)),facing):all(place,shift(...k.at)),r=turnX(k.tip),part=(o,s,c)=>out.push({m:'Box',c,at:all(base,r,shift(...o),size(...s))});
  k.small?(part([0,0,.02],[.045,.05,.17],WOOD),part([0,-.02,.24],[.018,.09,.3],STEEL)):(part([0,0,.02],[.055,.06,.2],WOOD),part([0,-.02,.27],[.025,.17,.32],STEEL))}
 if(item&&isSauce(item)){const c=rgb(TINT[item]);thing('Can',[0,TOP+.07,FOOD+.02],[.3,.14,.3],WHITE);thing('Can',[0,TOP+.06+.09*done,FOOD+.02],[.25,.02,.25],c);
  const j=p.jar,r=turnX(j.tip);for(const[y,s,k]of[[0,[.2,.24,.2],c],[.15,[.12,.07,.12],WHITE]])out.push({m:'Can',c:k,at:all(table,shift(...j.at),r,shift(0,y,0),size(...s))});
  if(j.flow){const m=at(all(shift(...j.at),r),[0,.19,0]);thing('Can',[0,(m[1]+TOP+.1)/2,m[2]],[.035,m[1]-TOP-.1,.035],c)}}
 else if(item){const c=rgb(TINT[item]),thick=desk=='meat',n=thick?hitsOf(MOVES[SHOWN.move].meat).length:14,cut=hitsOf(MOVES[SHOWN.move][desk]).filter(h=>h.t<=t).length/hitsOf(MOVES[SHOWN.move][desk]).length,len=.46*(1-cut),d=thick?.24:.17,lay=turnZ(Math.PI/2);
  if(len>.01)thing('Can',[CUT-.012-len/2,TOP+d/2,FOOD],[d,len,d],c,lay);
  for(let i=0;i<Math.floor(cut*n+.01);i++)thing('Can',[CUT+.06+i*(.36/n),TOP+d/2-.03,FOOD+(i%2)*.02],[d,thick?.045:.016,d],c,turnZ(Math.PI/2-.45))}
 return out}
const ROOM=[...[0,7.15,14.3].map(d=>({m:'Floor_Hall',at:shift(-14,0,-18.3+d),line:false})),{m:'Wall_Back',at:shift(-14,0,-13)},
 {m:'Box',at:all(shift(-12,.67,-7.77),size(.2,1.34,7.25)),c:[.86,.78,.63]},{m:'Box',at:all(shift(-12,1.37,-7.77),size(.3,.08,7.35)),c:LIGHTWOOD},   // 칸막이 1.4m (모양은 아직 임시)
 {m:'MeatPrep',at:all(shift(TABLE,0,-9.9),turnY(Math.PI/2))},{m:'VegPrep',at:all(shift(TABLE,0,-7.7),turnY(Math.PI/2))},{m:'PrepTable',at:shift(-17.6,0,-5.1)},{m:'Bed',at:shift(-7.8,0,-5.35)}];

// 소리
let sound,clips={},playing=[];
async function wake(){if(sound){if(sound.state!='running')await sound.resume();return}
 sound=new(window.AudioContext||window.webkitAudioContext)();sound.out=sound.createGain();sound.out.gain.value=+$('#vol').value;sound.out.connect(sound.destination);
 await Promise.all(Object.entries(WAV).map(async([k,s])=>clips[k]=await sound.decodeAudioData(bytes(s).buffer)));await sound.resume()}
function schedule(ctx,out,list,t0){return list.map(s=>{const a=ctx.createBufferSource(),g=ctx.createGain(),lead=(START[s.clip]||0)/s.rate,when=t0+s.t-lead;a.buffer=clips[s.clip];a.playbackRate.value=s.rate;g.gain.value=s.vol;a.connect(g).connect(out);a.start(Math.max(when,ctx.currentTime||0));return a})}
const hush=()=>{playing.forEach(a=>{try{a.stop()}catch{}});playing=[]};

// 누르기: 한 재료에 4초. 써는 동안 다른 키는 듣지 않는다(게임과 같음)
let job=null,queue=[],busy=false;
async function start(list){if(job||busy)return;busy=true;try{await wake()}catch(e){console.error(e)}busy=false;queue=[...list];next(performance.now()+40)}
function next(when){const j=queue.shift();if(!j){job=null;hush();paint();return}const same=job&&job.desk==j.desk;SHOWN.desk=j.desk;
 const wait=(when-performance.now())/1000;job={...j,same,from:when+(sound?.outputLatency||0)*1000};playing=sound?schedule(sound,sound.out,soundsOf(SHOWN.move,SHOWN.tone,j.desk,j.item),sound.currentTime+wait):[];job.when=when;paint()}
const stop=()=>{queue=[];job=null;hush()};

// 화면
const icon=i=>`<span class="ic i-${i}"></span>`;
const pad=()=>ITEMS[SHOWN.desk].map((it,i)=>`<button class="k${job&&job.item==it?' now':''}" data-item="${it}" aria-label="${KO[it]} ${isSauce(it)?'담기':'썰기'}" style="--c:${i%4};--r:${Math.floor(i/4)}">${icon(it)}<i>${'QWERASDFZXCV'[i]}</i></button>`).join('');
function strip(desk){const item=job&&job.desk==desk?job.item:ITEMS[desk][0],b=beatOf(SHOWN.move,desk,item);return`<div class="strip"><span>${desk=='meat'?'고기':isSauce(item)?'소스':'야채'}</span><div class="lane" data-desk="${desk}">${hitsOf(b).map(h=>`<b class="${desk}" style="left:${h.t/SECONDS*100}%"></b>`).join('')}<u></u></div></div>`}
function paint(){for(const[id,k]of[['#b-move','move'],['#b-tone','tone'],['#b-view','view'],['#b-desk','desk'],['#b-stool','stool']])document.querySelectorAll(id+' button').forEach(b=>{const on=b.dataset.v==SHOWN[k];b.classList.toggle('on',on);b.setAttribute('aria-pressed',on)});
 $('#pad').innerHTML=pad();$('#side').innerHTML=`<h4>${SHOWN.desk=='meat'?'고기 손질':'야채 손질'}</h4><div>${job?KO[job.item]+(isSauce(job.item)?' 담는 중':' 써는 중')+(queue.length?`<br>다음 ${queue.length}개`:''):''}</div>`+pad();$('#side').hidden=SHOWN.view!='game';
 $('#beats').innerHTML=strip('meat')+strip('veg');$('#pick').textContent=`동작 ${SHOWN.move}, 소리 ${SHOWN.tone}`;
 document.querySelectorAll('[data-move]').forEach(e=>e.hidden=e.dataset.move!=SHOWN.move)}
function frame(now){const t=job?(now-job.from)/1000:0,item=job&&job.item,tt=Math.min(SECONDS,Math.max(0,t)),on=item?(job.same?1:ease(t/.18))*(queue[0]&&queue[0].desk==job.desk?1:ease((SECONDS-t)/.14)):0,done=tt/SECONDS;
 const zoom=SHOWN.view=='game'?[1,960,540]:(()=>{const c=project([-13.3,1,DESKS[SHOWN.desk].z],[1,960,540]);return[3.1,c[0],c[1]]})();
 draw(ROOM.concat(figure(SHOWN.desk,item,tt,on,done)),zoom);
 const g=$('#gauge');g.hidden=!item;if(item){const m=frameOf(SHOWN.desk,on),q=project([m[12],2.55+(byHand()?.45:0),m[14]],zoom);g.style.left=q[0]+'px';g.style.top=Math.max(50,q[1])+'px';g.style.transform=`scale(${zoom[0]>1?2:1})`;g.firstChild.style.width=done*100+'%'}
 document.querySelectorAll('.lane').forEach(l=>{l.lastChild.style.left=(job&&job.desk==l.dataset.desk?done*100:0)+'%'});
 if(job&&now-job.when>=SECONDS*1000)next(job.when+SECONDS*1000);requestAnimationFrame(frame)}
const mk=(id,k,l)=>{for(const[v,t]of l){const b=document.createElement('button');b.dataset.v=v;b.textContent=t;b.onclick=()=>{stop();SHOWN[k]=v;paint();b.blur()};$(id).append(b)}};
mk('#b-move','move',Object.entries(MOVES).map(([k,m])=>[k,m.n]));mk('#b-tone','tone',Object.entries(TONES).map(([k,m])=>[k,m.n]));mk('#b-view','view',[['near','가까이'],['game','게임 화면 크기']]);mk('#b-desk','desk',[['meat','고기'],['veg','야채와 소스']]);mk('#b-stool','stool',[['on','있음'],['off','없음']]);
const one=(desk,item)=>({desk,item}),low=()=>ITEMS[SHOWN.desk].slice(0,3).map(i=>one(SHOWN.desk,i));
document.addEventListener('click',e=>{const k=e.target.closest('[data-item]');if(k)start([one(SHOWN.desk,k.dataset.item)]);const p=e.target.closest('[data-play]');if(p){stop();const d=p.dataset.play;p.blur();start(d=='both'?[one('meat','Ham'),one('veg','Lettuce')]:d=='sauce'?[one('veg','Mayo')]:low())}});
document.addEventListener('keydown',e=>{if(e.repeat||e.ctrlKey||e.altKey||e.metaKey)return;const i=['KeyQ','KeyW','KeyE','KeyR','KeyA','KeyS','KeyD','KeyF','KeyZ','KeyX','KeyC','KeyV'].indexOf(e.code);
 if(i>=0)start([one(SHOWN.desk,ITEMS[SHOWN.desk][i])]);else if(e.code=='Space'&&!e.target.closest('button,input,summary')){e.preventDefault();start(low())}});
$('#vol').oninput=e=>{if(sound)sound.out.gain.value=+e.target.value};
const fit=()=>{const s=$('#stage').clientWidth/1920;$('#over').style.transform=`scale(${s})`};addEventListener('resize',fit);fit();paint();
ready.then(()=>requestAnimationFrame(frame));
