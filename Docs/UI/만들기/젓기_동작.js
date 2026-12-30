// 젓는 주걱, 자세, 소리. 바꿔 보려면 TOOLS, POSES, SOUNDS를 고친다. 골격과 그리기는 손질느낌 시안의 것이다.
const PALE=[.86,.82,.72],HONEY=[.62,.37,.18],EGG=[.96,.88,.54],GRAY=[.8,.84,.86];
// up: 끝을 소스 위로 드는 만큼. 숟가락과 주걱은 잠기면 안 보인다
const TOOLS={spoon:{n:'나무 숟가락',up:.06,parts:[['Spoon',HONEY]]},paddle:{n:'납작 주걱',up:.05,parts:[['Paddle',HONEY]]},whisk:{n:'거품기',up:0,parts:[['WhiskGrip',HONEY],['WhiskWire',GRAY]]}};
const SOUNDS={wet:{n:'촉촉',clip:'Wet',vol:.5},tap:{n:'나무 톡톡',clip:'Tap',vol:.7},whisk:{n:'가볍게 착착',clip:'Whisk',vol:1},none:{n:'소리 없음'}};
// a: 젓는 각도(라디안). 그릇의 가운데에서 잰 손(R, L), 주걱 끝(tip), 그릇이 옮겨 가는 만큼(bowl)과 기울기(tilt), 몸. x 오른손 쪽, y 위, z 손질대 쪽
const POSES={
 wrist:{n:'손목으로 살살',f:a=>{const c=Math.cos(a),s=Math.sin(a);return{R:[.07+c*.035,.27,-.07+s*.035],tip:[.02+c*.045,.07,.03+s*.045],L:[-.17,.1,-.02],bowl:[0,0,0],tilt:0,lean:.03,bend:.04,twist:.03*c,squash:0}}},
 body:{n:'온몸으로 크게',f:a=>{const c=Math.cos(a),s=Math.sin(a);return{R:[.05+c*.1,.27+.015*s,-.05+s*.1],tip:[.02+c*.06,.07,.02+s*.06],L:[-.17,.1,-.02],bowl:[0,0,0],tilt:0,lean:.04+.05*s,bend:.05+.07*s,twist:.2*c,squash:.022*Math.sin(2*a)}}},
 hug:{n:'그릇을 안고',f:a=>{const c=Math.cos(a),s=Math.sin(a);return{R:[.09+c*.06,.4,-.17+s*.05],tip:[c*.04,.21,-.11+s*.035],L:[-.14,.17,-.18],bowl:[-.02,.14+.008*s,-.12],tilt:-.38,lean:-.03,bend:.02+.02*s,twist:.09*c,squash:.012*Math.sin(2*a)}}}};
const BIG=1.5,LENGTH=.2;   // 주걱을 키우는 배율. 팔이 짧아 손이 그릇 가장자리까지만 닿으므로, 주걱은 손이 아니라 끝(원점에서 LENGTH 아래)을 그릇에 맞추고 손 쪽으로 눕힌다
const RING='WEDXZA',STROKE=Math.PI/3,IDLE=1.5;
const now={tool:'spoon',pose:'body',sound:'tap',view:'near'},st={go:false,p:0,n:0,ang:0,auto:0,wait:0,quiet:0,on:0};

function person(t,on){const table=deskAt('meat'),place=all(table,shift(STEP[0]*on,0,STEP[1]*on)),out=[],y=TOP.meat,k=POSES[now.pose].f(Math.PI-t),c=[CUT+.04-STEP[0],y,FOOD-STEP[1]],put=v=>c.map((q,i)=>q+v[i]);
 const R=mix([.34,.42,.2],put(k.R),on),L=mix([-.34,.42,.2],put(k.L),on),q=k.squash*on;
 const root=all(place,turnX(k.lean*on),size(1-q*.6,1+q,1-q*.6)),M=skeleton(root,{Spine:all(turnY(k.twist*on),turnX(k.bend*on))},{R:at(place,R),L:at(place,L)});out.push({m:'Witch',bones:M});
 if(on<.05)return out;
 const face=[...place.slice(0,12),0,0,0,1],bowl=all(place,shift(...put(k.bowl)),turnX(k.tilt));
 out.push({m:'RealBowl',at:bowl,c:PALE},{m:'RealFill',at:all(bowl,shift(0,.06,0),size(.96,1,.96)),c:EGG});
 const palm=hand(M,'R'),up=TOOLS[now.tool].up,tip=at(place,put([k.tip[0],k.tip[1]+up,k.tip[2]+up*.4])),down=tip.map((v,i)=>v-palm[i]),stick=all(shift(...tip),aim([0,-1,0],down),face,size(BIG,BIG,BIG),shift(0,LENGTH,0));
 for(const[m,color]of TOOLS[now.tool].parts)out.push({m,at:stick,c:color});
 return out}
const ROOM=[...[0,7.15,14.3].map(d=>({m:'Floor_Hall',at:shift(-14,0,-18.3+d),line:false})),{m:'Wall_Back',at:shift(-14,0,-13)},
 {m:'MeatPrep',at:all(shift(TABLE,0,-9.9),turnY(Math.PI/2))},{m:'VegPrep',at:all(shift(TABLE,0,-7.7),turnY(Math.PI/2))},{m:'PrepTable',at:shift(-17.6,0,-5.1)},{m:'Bed',at:shift(-7.8,0,-5.35)}];

let sound,loaded,clips={};
async function wake(){if(!sound){sound=new AudioContext();sound.out=sound.createGain();sound.out.gain.value=+$('#vol').value;sound.out.connect(sound.destination);
 loaded=Promise.all(Object.entries(WAV).map(async([k,s])=>clips[k]=await sound.decodeAudioData(bytes(s).buffer)))}await loaded;if(sound.state!='running')await sound.resume()}
function play(clip,vol,wobble){if(!sound||!clips[clip])return;const a=sound.createBufferSource(),g=sound.createGain();a.buffer=clips[clip];a.playbackRate.value=1+(Math.random()*2-1)*wobble;g.gain.value=vol;a.connect(g).connect(sound.out);a.start()}
let turn=0;const stirSound=soft=>{const s=SOUNDS[now.sound];if(s.clip)play(s.clip+turn++%3,s.vol*(soft?.45:1),.06);st.quiet=0};

const next=()=>RING[st.n%6];
function begin(auto){wake().catch(console.error);Object.assign(st,{go:true,p:0,n:0,ang:0,auto,wait:0,quiet:0});paint()}
function stroke(k){if(!st.go||k!=next())return;st.n++;st.p+=1/18;stirSound();paint()}
function step(d){st.on=Math.min(1,Math.max(0,st.on+(st.go?d:-d)/.18));if(!st.go){if(st.auto&&(st.wait+=d)>1)begin(st.auto);return}
 const goal=st.n*STROKE;if(st.ang<goal)st.ang=Math.min(goal,st.ang+d*Math.max(6,(goal-st.ang)*12));else{st.ang+=d*IDLE;st.extra=0}
 st.quiet+=d;if(st.quiet>2.1)stirSound(true);
 if(st.auto>0){st.wait+=d;if(st.wait>1/st.auto){st.wait=0;stroke(next())}}
 st.p+=d/6;if(st.p>=1){st.go=false;st.wait=0;play('Done',.4,0);paint()}}

const KEY='QWERASDFZXCV';
function paint(){for(const[id,k]of[['#b-tool','tool'],['#b-pose','pose'],['#b-sound','sound'],['#b-view','view']])document.querySelectorAll(id+' button').forEach(b=>{const on=b.dataset.v==now[k];b.classList.toggle('on',on);b.setAttribute('aria-pressed',on)});
 $('#pad').innerHTML=[...KEY].map((k,i)=>`<button class="k ${st.go?k==next()?'next':RING.includes(k)?'ring':'off':''}" data-key="${k}" aria-label="${k}" style="margin-left:${Math.floor(i/4)*10}px">${st.go?'':`<span class="ic i-${i}"></span>`}<i>${k}</i></button>`).join('')}
let was=performance.now(),spin=0,seen=0;
function frame(t){const d=Math.min(.05,(t-was)/1000);was=t;const before=st.ang;step(d);spin+=Math.max(0,st.ang-before);show();requestAnimationFrame(frame)}
function show(){const c=project([-13.05,1.05,-9.95],[1,960,540]),zoom=now.view=='game'?[1,960,540]:[4.4,c[0],c[1]],on=ease(st.on);
 draw(ROOM.concat(person(spin,on)),zoom);const g=$('#gauge');g.hidden=!st.go;if(st.go){const q=project([-13.4,2.5,-10.2],zoom);g.style.left=q[0]+'px';g.style.top=Math.max(50,q[1]-(zoom[0]>1?150:0))+'px';g.firstChild.style.width=Math.min(1,st.p)*100+'%'}}
const mk=(id,k,l)=>{for(const[v,t]of l){const b=document.createElement('button');b.dataset.v=v;b.textContent=t;b.onclick=()=>{now[k]=v;paint();if(k=='sound')wake().then(()=>stirSound());b.blur()};$(id).append(b)}};
for(const[id,k,o]of[['#b-tool','tool',TOOLS],['#b-pose','pose',POSES],['#b-sound','sound',SOUNDS]])mk(id,k,Object.entries(o).map(([v,x],i)=>[v,x.n]));
mk('#b-view','view',[['near','가까이'],['game','게임 화면 크기']]);
document.addEventListener('click',e=>{const k=e.target.closest('[data-key]');if(k)stroke(k.dataset.key);const g=e.target.closest('[data-go]');if(g){begin(+g.dataset.go);g.blur()}});
document.addEventListener('keydown',e=>{if(e.repeat||e.ctrlKey||e.altKey||e.metaKey)return;if(e.code=='Space'&&!e.target.closest('button,input')){e.preventDefault();begin(0)}else if(e.code.startsWith('Key'))stroke(e.code[3])});
$('#vol').oninput=e=>{if(sound)sound.out.gain.value=+e.target.value};
const fit=()=>{$('#over').style.transform=`scale(${$('#stage').clientWidth/1920})`};addEventListener('resize',fit);fit();paint();
ready.then(()=>requestAnimationFrame(frame));
