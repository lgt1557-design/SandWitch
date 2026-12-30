// 써는 동작과 소리. 바꿔 보려면 BEATS(박자: 초), poseOf(몸과 칼), soundOf(소리)를 고친다.
const SECONDS=4,DESKS={meat:{z:-9.9,n:'고기 손질대'},veg:{z:-7.7,n:'야채 손질대'}},STAND=-13.85,TABLE=-12.6;
const POURED=['HoneyMustard','SweetChilli','Mayo','EggMayo'];   // 썰지 않고 담는 것. 에그마요는 고기 자리에 있지만 담는다(2026-12-30 사용자)
const KO={Ham:'햄',Turkey:'칠면조',Tuna:'참치',American:'아메리칸 치즈',Bacon:'베이컨',Pepperoni:'페퍼로니',Salami:'살라미',Chicken:'닭고기',Cheddar:'체다 치즈',EggMayo:'에그마요',Mozzarella:'모차렐라',RoastBeef:'로스트비프',Lettuce:'양상추',Tomato:'토마토',Onion:'양파',Cucumber:'오이',GreenPepper:'피망',HoneyMustard:'허니머스터드',SweetChilli:'스위트칠리',Olive:'올리브',Pickle:'피클',Mayo:'마요네즈',Jalapeno:'할라피뇨',Avocado:'아보카도'};
const TINT={Ham:'e88d92',Turkey:'e9cfa8',Tuna:'c98a72',American:'f7b733',Bacon:'b5453a',Pepperoni:'c43c2c',Salami:'a83a3a',Chicken:'e8c08a',Cheddar:'f39a2b',EggMayo:'f5e08a',Mozzarella:'f6efdc',RoastBeef:'9a4a3a',Lettuce:'8fd04a',Tomato:'d8362a',Onion:'e9d6e6',Cucumber:'6fae45',GreenPepper:'3f9a3a',HoneyMustard:'e6a91f',SweetChilli:'d8421f',Olive:'6a7a2c',Pickle:'8a9a35',Mayo:'f8f0d2',Jalapeno:'4f9a30',Avocado:'9cc05a'};
const rgb=h=>[0,2,4].map(i=>parseInt(h.substr(i,2),16)/255);
// 한 마디(bar)의 길이와 칼이 닿는 때(hits). 마디를 되풀이해 4초를 채운다
const BEATS={meat:{bar:.8,hits:[.55]},veg:{bar:.8,hits:[.1,.22,.34,.46]},sauce:{bar:2,hits:[.45]}};
// 칼이 한 번 닿을 때의 소리 [파일, 높낮이, 크기]. 사용자가 고른 "칼 + 재료 소리"(2026-12-30). i: 마디 안에서 몇 번째 칼인지
const soundOf={meat:()=>[['Prep_Key',.72,.75],['Pack_Wrong',.75,.75]],veg:i=>[['Prep_Key',1.3,.36],...(i?[]:[['Forest_Bite_'+(1+Math.floor(Math.random()*3)),1.4,.34]])],sauce:()=>[['Eaten_Sauce',.92,.42]]};
const START={Forest_Bite_1:.018,Forest_Bite_2:.02,Forest_Bite_3:.021,Eaten_Sauce:.083,Prep_Key:.006,Pack_Wrong:.005};   // 파일의 앞머리에서 소리가 날 때까지(초)
const SHOWN={view:'near',desk:'meat'};
const isPoured=i=>POURED.includes(i),kindOf=(desk,item)=>isPoured(item)?'sauce':desk;
const hitsOf=b=>Array.from({length:Math.round(SECONDS/b.bar)},(_,k)=>b.hits.map((h,i)=>({t:k*b.bar+h,i}))).flat();
// 4초 동안 날 소리 전부: {t, clip, rate, vol}
function soundsOf(desk,item){const out=[],kind=kindOf(desk,item),put=(t,l,wobble)=>{for(const[clip,rate,vol]of l)out.push({t,clip,rate:rate*(1+(Math.random()*2-1)*wobble),vol})};
 for(const h of hitsOf(BEATS[kind]))put(h.t,soundOf[kind](h.i),desk=='meat'?.03:.06);
 if(kind=='sauce')put(.06,[['Forest_LidPop',1,.9]],0);
 put(SECONDS-.02,[['Shop_PutDown',1.25,.4]],0);return out}

// 몸
const NAME=BONES.map(b=>b[0]),IX=Object.fromEntries(NAME.map((n,i)=>[n,i])),ease=u=>{u=Math.min(1,Math.max(0,u));return u*u*(3-2*u)},mix=(a,b,k)=>a.map((v,i)=>v+(b[i]-v)*k);
const ARM=.26;   // 어깨에서 손까지(m). 멀리 뻗을 때는 1.4배까지 늘인다
function skeleton(root,turn,reach){const M=[];const get=i=>{if(M[i])return M[i];const[n,p,up]=BONES[i];let m=up<0?root:get(up);if(turn[n])m=mul(m,about(p,turn[n]));
  const side=n=='LeftArm'?'L':n=='RightArm'?'R':0;if(side){const to=reach[side],from=at(m,p),inv=[0,1,2].map(a=>{const d=to.map((v,k)=>v-from[k]);return m[a*4]*d[0]+m[a*4+1]*d[1]+m[a*4+2]*d[2]});m=mul(m,about(p,all(aim([side=='L'?-1:1,0,0],inv),size(Math.min(1.4,Math.max(1,Math.hypot(...inv)/ARM)),1,1))))}return M[i]=m};
 BONES.forEach((_,i)=>get(i));return M}
const hand=(M,s)=>{const n=s=='L'?'LeftHand':'RightHand',p=BONES[IX[n]][1];return at(M[IX[n]],[p[0]+(s=='L'?-.05:.05),p[1],p[2]])};
const wave=(b,t)=>{const h=hitsOf(b).map(x=>x.t);let a=h[0]-b.bar*(b.hits.length>1?.45:1),z=h[0];for(const x of h){if(x<=t)a=x;if(x>t){z=x;break}z=x+b.bar}return{u:Math.min(1,(t-a)/(z-a)),gap:z-a,since:t-a>=0&&t>=h[0]?t-a:9}};
const heavy=u=>u<.2?0:u<.8?ease((u-.2)/.6):1-((u-.8)/.2)**2,light=u=>Math.sin(Math.PI*u);
// 자리는 모두 "서 있던 자리"에서 잰다: x 오른손 쪽(화면 아래), y 위, z 손질대 쪽 (m)
const TOP={meat:.985,veg:.935},LINE=1.11,CUT=.04,FOOD=LINE,DISH=[.56,.885,LINE];   // 도마의 높이, 도마·재료·그릇의 가운데가 놓이는 줄, 칼이 닿는 x, 재료까지, 납작한 그릇
const STEP=[-.31,.45];                                                  // 써는 동안 왼쪽으로 비켜서 오른손 앞에 재료가 오게 하고, 조금 다가선다. 정면을 본다
const deskAt=desk=>all(shift(STAND,0,DESKS[desk].z),turnY(Math.PI/2)),X=CUT-STEP[0],Z=FOOD-STEP[1]-.25;   // X, Z: 써는 자세에서 칼 손잡이
const sweep=t=>{const u=((t%.8)-.5)/.26;return u>0&&u<1?Math.sin(Math.PI*u):0};   // 야채를 네 번 썰고 칼로 그릇 쪽에 민다
function poseOf(desk,item,t,on){const p={lean:0,squash:0,spine:0,head:0,R:[.34,.42,.2],L:[-.34,.42,.2],tools:[]};
 if(!item){p.squash=Math.sin(performance.now()/500)*.006;return p}
 const kind=kindOf(desk,item),b=BEATS[kind],w=wave(b,t),y=TOP[desk],hit=Math.exp(-w.since*(desk=='meat'?9:22));
 if(kind=='sauce'){const u=(t%b.bar)/b.bar,tip=ease((u-.06)/.16)-ease((u-.5)/.2),jar=[X+.04,y+.3+.08*tip,Z-.07];p.jar={at:jar,tip:tip*1.95,flow:u>.2&&u<.48};p.spine=.05*tip*on;p.R=mix(p.R,[jar[0]+.09,jar[1],jar[2]],on);p.L=mix(p.L,[jar[0]-.09,jar[1],jar[2]],on);return p}
 if(kind=='meat'){const h=heavy(w.u);p.lean=(.02-.1*h+.05*hit)*on;p.spine=(.02-.12*h+.08*hit)*on;p.squash=-.05*hit*on;
  p.R=mix(p.R,[X+.3*h,y+.08+.42*h,Z-.3*h],on);p.L=mix(p.L,[X-.32,y+.1,Z+.1],on);p.tools.push({tip:-.06-1*h})}
 else{const h=light(w.u)*Math.min(1,w.gap/.2),s=sweep(t);p.lean=.03*on;p.spine=(.04+.03*hit)*on;p.twist=.16*s*on;
  p.R=mix(p.R,[X+.2*s,y+.06+(s?.02:.13*h),Z],on);p.L=mix(p.L,[X-.3,y+.09,Z+.1],on);p.tools.push({small:1,tip:-.05-(s?.05:.35*h),yaw:.5*s})}
 return p}
const STEEL=[.78,.82,.84],WOOD=[.42,.22,.12],LIGHTWOOD=[.62,.38,.2],WHITE=[.95,.93,.86],SHADE=[.84,.8,.7];
// 썬 조각 하나: 떨어져 나와 그릇으로 옮겨 가 납작하게 쌓인다
function slices(desk,t,color,add){const meat=desk=='meat',hits=hitsOf(BEATS[desk]),d=meat?.2:.16,thick=meat?.045:.018,lay=turnZ(Math.PI/2);
 hits.forEach((h,k)=>{if(t<h.t)return;const go=meat?ease((t-h.t-.03)/.2):ease((t-(h.t-BEATS.veg.hits[h.i]+.53))/.2),wait=[CUT+.035+(meat?0:(BEATS.veg.hits.length-1-h.i)*.028),TOP[desk]+d/2,FOOD],a=k*2.4,far=meat?.05:.085,layer=meat?k*.042:Math.floor(k/5)*.022+(k%5)*.004;
  const end=[DISH[0]+Math.cos(a)*far,DISH[1]+.05+thick/2+layer,DISH[2]+Math.sin(a)*far],q=mix(wait,end,go);q[1]+=Math.sin(Math.PI*go)*.1;add('Can',q,[d,thick,d],color.map(v=>v*(k%2?1:.93)),all(turnZ(Math.PI/2*(1-go)),I4()))})
 const len=.42*(1-hits.filter(h=>h.t<=t).length/hits.length);if(len>.01)add('Can',[CUT-.012-len/2,TOP[desk]+d/2,FOOD],[d,len,d],color,lay)}
function figure(desk,item,t,on,done){const table=deskAt(desk),place=all(table,shift(STEP[0]*on,0,STEP[1]*on)),p=poseOf(desk,item,t,on),out=[];
 const root=all(place,turnX(p.lean),size(1-p.squash*.6,1+p.squash,1-p.squash*.6)),M=skeleton(root,{Spine:all(turnY(p.twist||0),turnX(p.spine)),Neck:turnX(p.head)},{R:at(place,p.R),L:at(place,p.L)});out.push({m:'Witch',bones:M});
 const thing=(m,q,s,c,r=I4())=>out.push({m,at:all(table,shift(...q),r,size(...s)),c});
 const facing=[...place.slice(0,12),0,0,0,1];
 for(const k of p.tools){const base=all(shift(...hand(M,'R')),facing,turnY(k.yaw||0),turnX(k.tip)),part=(o,s,c)=>out.push({m:'Box',c,at:all(base,shift(...o),size(...s))});
  k.small?(part([0,0,.02],[.045,.05,.17],WOOD),part([0,0,.25],[.018,.09,.32],STEEL)):(part([0,0,.02],[.055,.06,.2],WOOD),part([0,0,.29],[.025,.17,.36],STEEL))}
 thing('Can',[DISH[0],DISH[1]+.02,DISH[2]],[.44,.04,.44],WHITE);thing('Can',[DISH[0],DISH[1]+.038,DISH[2]],[.36,.012,.36],SHADE);
 if(!item)return out;const c=rgb(TINT[item]);
 if(isPoured(item)){const y=TOP[desk],to=[CUT+.04,FOOD];thing('Can',[to[0],y+.05,to[1]],[.3,.1,.3],WHITE);thing('Can',[to[0],y+.045+.06*done,to[1]],[.25,.02,.25],c);
  const j=p.jar,m=all(place,shift(...j.at),turnX(j.tip));for(const[o,s,k]of[[0,[.17,.22,.17],c],[.14,[.1,.07,.1],WHITE]])out.push({m:'Can',c:k,at:all(m,shift(0,o,0),size(...s))});
  if(j.flow){const q=at(all(shift(STEP[0],0,STEP[1]),shift(...j.at),turnX(j.tip)),[0,.18,0]);thing('Can',[q[0],(q[1]+y+.08)/2,q[2]],[.035,q[1]-y-.08,.035],c)}}
 else slices(desk,t,c,thing);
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
 const wait=(when-performance.now())/1000;job={...j,same,from:when+(sound?.outputLatency||0)*1000};playing=sound?schedule(sound,sound.out,soundsOf(j.desk,j.item),sound.currentTime+wait):[];job.when=when;paint()}
const stop=()=>{queue=[];job=null;hush()};

// 화면
const icon=i=>`<span class="ic i-${i}"></span>`;
const pad=()=>ITEMS[SHOWN.desk].map((it,i)=>`<button class="k${job&&job.item==it?' now':''}" data-item="${it}" aria-label="${KO[it]} ${isPoured(it)?'담기':'썰기'}" style="--c:${i%4};--r:${Math.floor(i/4)}">${icon(it)}<i>${'QWERASDFZXCV'[i]}</i></button>`).join('');
function strip(desk){const item=job&&job.desk==desk?job.item:ITEMS[desk][0],b=BEATS[kindOf(desk,item)];return`<div class="strip"><span>${isPoured(item)?'담기':desk=='meat'?'고기':'야채'}</span><div class="lane" data-desk="${desk}">${hitsOf(b).map(h=>`<b class="${desk}" style="left:${h.t/SECONDS*100}%"></b>`).join('')}<u></u></div></div>`}
function paint(){for(const[id,k]of[['#b-view','view'],['#b-desk','desk']])document.querySelectorAll(id+' button').forEach(b=>{const on=b.dataset.v==SHOWN[k];b.classList.toggle('on',on);b.setAttribute('aria-pressed',on)});
 $('#pad').innerHTML=pad();$('#side').innerHTML=`<h4>${SHOWN.desk=='meat'?'고기 손질':'야채 손질'}</h4><div>${job?KO[job.item]+(isPoured(job.item)?' 담는 중':' 써는 중')+(queue.length?`<br>다음 ${queue.length}개`:''):''}</div>`+pad();$('#side').hidden=SHOWN.view!='game';
 $('#beats').innerHTML=strip('meat')+strip('veg');}
function frame(now){const t=job?(now-job.from)/1000:0,item=job&&job.item,tt=Math.min(SECONDS,Math.max(0,t)),on=item?(job.same?1:ease(t/.18))*(queue[0]&&queue[0].desk==job.desk?1:ease((SECONDS-t)/.14)):0,done=tt/SECONDS;
 const zoom=SHOWN.view=='game'?[1,960,540]:(()=>{const c=project([-13.3,1,DESKS[SHOWN.desk].z],[1,960,540]);return[3.1,c[0],c[1]]})();
 draw(ROOM.concat(figure(SHOWN.desk,item,tt,on,done)),zoom);
 const g=$('#gauge');g.hidden=!item;if(item){const m=all(deskAt(SHOWN.desk),shift(STEP[0]*on,0,STEP[1]*on)),q=project([m[12],2.5,m[14]],zoom);g.style.left=q[0]+'px';g.style.top=Math.max(50,q[1])+'px';g.style.transform=`scale(${zoom[0]>1?2:1})`;g.firstChild.style.width=done*100+'%'}
 document.querySelectorAll('.lane').forEach(l=>{l.lastChild.style.left=(job&&job.desk==l.dataset.desk?done*100:0)+'%'});
 if(job&&now-job.when>=SECONDS*1000)next(job.when+SECONDS*1000);requestAnimationFrame(frame)}
const mk=(id,k,l)=>{for(const[v,t]of l){const b=document.createElement('button');b.dataset.v=v;b.textContent=t;b.onclick=()=>{stop();SHOWN[k]=v;paint();b.blur()};$(id).append(b)}};
mk('#b-view','view',[['near','가까이'],['game','게임 화면 크기']]);mk('#b-desk','desk',[['meat','고기'],['veg','야채와 소스']]);
const one=(desk,item)=>({desk,item}),low=()=>ITEMS[SHOWN.desk].slice(0,3).map(i=>one(SHOWN.desk,i));
document.addEventListener('click',e=>{const k=e.target.closest('[data-item]');if(k)start([one(SHOWN.desk,k.dataset.item)]);const p=e.target.closest('[data-play]');if(p){stop();const d=p.dataset.play;p.blur();start(d=='both'?[one('meat','Ham'),one('veg','Lettuce')]:d=='sauce'?[one('veg','Mayo')]:low())}});
document.addEventListener('keydown',e=>{if(e.repeat||e.ctrlKey||e.altKey||e.metaKey)return;const i=['KeyQ','KeyW','KeyE','KeyR','KeyA','KeyS','KeyD','KeyF','KeyZ','KeyX','KeyC','KeyV'].indexOf(e.code);
 if(i>=0)start([one(SHOWN.desk,ITEMS[SHOWN.desk][i])]);else if(e.code=='Space'&&!e.target.closest('button,input,summary')){e.preventDefault();start(low())}});
$('#vol').oninput=e=>{if(sound)sound.out.gain.value=+e.target.value};
const fit=()=>{const s=$('#stage').clientWidth/1920;$('#over').style.transform=`scale(${s})`};addEventListener('resize',fit);fit();paint();
ready.then(()=>requestAnimationFrame(frame));
