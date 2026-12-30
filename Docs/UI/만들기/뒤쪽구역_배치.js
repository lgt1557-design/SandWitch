// 배치와 화면. 고치려면 PLAN의 자리(x, z)를 바꾼다
const FRONT=[-14,16.23,-30.66],OLD=[-14,15,-30.2],BACK=[-14,16.23,-20.7],SPEED=9,HX=-14,HZ=-18.3;
const SHELL=[0,7.15,14.3].map(d=>({m:'Floor',x:HX,z:HZ+d,clip:[d?-23.3:-99,-4,-99,99],line:false})).concat([{m:'Posts',x:HX,z:HZ,clip:[-99,-20,-99,99]},{m:'ShopEntry',x:HX,z:HZ},
 {m:'Wall_Left',x:HX,z:HZ,clip:[-99,-9.3,-99,99]},{m:'Wall_Left',x:HX,z:HZ+5.3,clip:[-9.3,99,-99,99]},{m:'Wall_Right',x:HX,z:HZ,clip:[-99,-9.3,-99,99]},{m:'Wall_Right',x:HX,z:HZ+5.3,clip:[-9.3,99,-99,99]},{m:'Wall_Back',x:HX,z:HZ+5.3},
 {m:'Bar',x:-13.7,z:-16.31},{m:'BreadShelf',x:-21.37,z:-15,r:90},...[-19.9,-23.3].flatMap(z=>[-11.2,-14.2,-17.2].map(x=>({m:'GuestTable',x,z})))]);
// 칸막이는 건물 세션의 치수 그대로: 앞뒤 선 z -14, 두 구역 선 x -12, 드나드는 곳 셋
const WOOD=[.55,.33,.19],sill=(x0,x1,z0,z1,h=.35)=>({m:'Box',x:(x0+x1)/2,z:(z0+z1)/2,size:[x1-x0,h,z1-z0],c:WOOD}),post=(x,z)=>sill(x-.12,x+.12,z-.12,z+.12,.75);
SHELL.push(sill(-21.85,-17,-14.13,-13.87),sill(-14.3,-10.4,-14.13,-13.87),sill(-7.8,-6.15,-14.13,-13.87),sill(-12.13,-11.87,-11.35,-4.15),...[[-17.07,-14],[-14.23,-14],[-10.47,-14],[-7.73,-14],[-12,-11.28]].map(p=>post(...p)));
const CNT=[-13.7,-15.1],GAP=[-14.9,-14],DOORS=[[-19.7,-24.2],[-18.8,-17.8],[-18.8,-15.2],[-16.4,-14]];
const DECO=[{m:'FirewoodRack',x:-21.4,z:-9.6,r:90},{m:'ChopBlock',x:-20.6,z:-7.6},{m:'OvenTools',x:-21.2,z:-11.6,r:90},{m:'Pantry',x:-19.8,z:-5.8}];
const PLAN={
 A:{n:'A 뒷벽에 나란히',meat:{x:-16.6,z:-4.75},veg:{x:-14.4,z:-4.75},m:[-16.6,-6],v:[-14.4,-6],bed:{x:-7.8,z:-5.35},add:[{m:'PrepTable',x:-19.2,z:-9.3}],
  t:'두 손질대를 뒷벽에 붙입니다.',g:'보통 부엌의 모습이라 한눈에 알아본다. 가운데가 넓게 빈다.',w:'한 번 다녀오는 길이 가장 길다. 앞에 서면 위쪽의 버튼과 기다리는 손님 상자가 손질대의 윗부분을 가린다.'},
 B:{n:'B 가운데로 당겨서',rec:1,meat:{x:-17.7,z:-10.3},veg:{x:-15.5,z:-10.3},m:[-17.7,-11.55],v:[-15.5,-11.55],bed:{x:-7.8,z:-5.35},add:[{m:'PrepTable',x:-14.6,z:-5.1}],
  t:'들어가면 바로 앞에 손질대 두 개가 있습니다.',g:'조리대에서 가장 가깝게 다녀온다. 두 손질대의 앞모습이 화면 가운데에 보인다. 뒷벽 앞이 비어 나중에 넣을 화덕이나 새 물건의 자리가 남는다.',w:'손질대 뒤쪽은 쓸 일이 없어 창고처럼 된다.'},
 C:{n:'C 칸막이에 붙여서',meat:{x:-12.6,z:-9.9,r:-90},veg:{x:-12.6,z:-7.7,r:-90},m:[-13.85,-9.9],v:[-13.85,-7.7],bed:{x:-7.8,z:-5.35},add:[{m:'PrepTable',x:-17.6,z:-5.1}],
  t:'마녀의 방과 나누는 칸막이에 등을 대고 놓습니다. 주인공은 오른쪽을 보고 섭니다.',g:'조리 구역의 가운데가 가장 넓다. 재료 판에서 가장 멀어 아무것도 가리지 않는다.',w:'손질대가 옆모습이라 고기인지 야채인지 알아보기 어렵다. 키가 큰 틀이 마녀의 방 왼쪽을 조금 가린다.'}};
const S={plan:'B',view:'back',sec:.4},EXTRA=(p)=>[{...p.meat,m:'MeatPrep'},{...p.veg,m:'VegPrep'},{...p.bed,m:'Bed'},...DECO,...p.add];
const len=p=>p.slice(1).reduce((s,q,i)=>s+Math.hypot(q[0]-p[i][0],q[1]-p[i][1]),0);
const bedAt=p=>[p.bed.x-1.7,p.bed.z-.6],R={
 m:p=>[CNT,GAP,p.m],v:p=>[CNT,GAP,p.v],loop:p=>[CNT,GAP,p.m,p.v,GAP,CNT],door:p=>[...DOORS,p.m],
 bed:p=>[CNT,[-10.9,-14.9],[-10.2,-13.4],bedAt(p)]};
const GUESTS_AT=[[-17.2,-20.9,0],[-14.2,-20.9,1],[-11.2,-24.2,2]].map(([x,z,i])=>({x,z,i}));
const shot=(id,cam,w)=>{draw(cam,SHELL.concat(EXTRA(PLAN[S.plan])),[...GUESTS_AT,{who:'witch',x:w[0],z:w[1]}]);$(id).getContext('2d').drawImage(cv,0,0)};
const ICON={m:'Ham Turkey Tuna American Bacon Pepperoni Salami Chicken Cheddar EggMayo Mozzarella RoastBeef'.split(' '),v:'Lettuce Tomato Onion Cucumber GreenPepper HoneyMustard SweetChilli Olive Pickle Mayo Jalapeno Avocado'.split(' ')};
const desk=(side)=>`<div class="desk"><div class="note"><h4>${side=='v'?'야채 손질':'고기 손질'}</h4>재료 키를 눌러 ${side=='v'?'손질':'썰기'}</div>${[...'QWERASDFZXCV'].map((k,i)=>`<div class="k" style="left:${12+(i%4)*110+Math.floor(i/4)*18}px;top:${687+Math.floor(i/4)*126}px"><span class="ic i-${ICON[side][i]}"></span><span class="ky">${k}</span><span class="sl">30</span></div>`).join('')}</div>`;
const path=(c,p,col)=>{const q=p.map(([x,z])=>{const s=pj(c,x,0,z);return s.x.toFixed(0)+','+s.y.toFixed(0)}).join(' ');return`<polyline points="${q}" fill="none" stroke="#3d2814" stroke-width="14" stroke-linejoin="round" stroke-linecap="round"/><polyline points="${q}" fill="none" stroke="${col}" stroke-width="7" stroke-linejoin="round" stroke-linecap="round"/>`};
function hud(cam,side,isBack,lines){const p=PLAN[S.plan],o=side?534:39,tag=(q,t,up)=>{const s=pj(cam,q.x,up,q.z);return s.y>30&&s.y<1050?`<div class="lb" style="left:${s.x}px;top:${s.y}px;z-index:-1">${t}</div>`:''};
 let h=lines?`<svg viewBox="0 0 1920 1080" style="left:0;top:0;width:1920px;height:1080px">${path(cam,R.loop(p),'#ffd566')}${path(cam,R.bed(p),'#9fc4ff')}</svg>`:'';
 if(lines)h+=tag(p.meat,'고기',2.3)+tag(p.veg,'야채',2.3)+tag(p.bed,'침대',1.9);
 h+=`<div class="box" style="left:1534px;width:342px">11:20<span style="color:#b87a10;font-size:28px">35<span class="co"></span></span></div><div class="box open" style="left:${o}px;width:262px">마감하기</div>`;
 if(isBack)h+=`<div class="box" style="left:${o+290}px;width:300px;font-size:30px">기다리는 손님 3</div>`;
 if(side)h+=desk(side);
 if(S.view=='todo')h+='<div class="todo"><div><p><i></i>가게 걸어 보기</p><p><i></i>고기 썰기</p><p><i></i>야채 썰기</p><p><i></i>가게 문 열기</p></div></div>';
 $('#hud').innerHTML=h}
const VIEWS=[['front','앞 화면'],['back','뒤 화면'],['meat','고기 앞에 섬'],['veg','야채 앞에 섬'],['todo','첫날 쪽지가 있을 때']];
let run=0;
function still(){const p=PLAN[S.plan],v=S.view,c=v=='front'?FRONT:BACK,side=v=='meat'?'m':v=='veg'?'v':null,at=v=='front'?CNT:v=='meat'?p.m:v=='veg'?p.v:v=='todo'?bedAt(p):[-14.9,-12.8];shot('#big',c,at);hud(c,side,v!='front',!side&&v!='todo')}
function paint(){run++;still();const p=PLAN[S.plan];
 $('#say').innerHTML=`<h3>${p.n}${p.rec?'<span class="pick">추천</span>':''}</h3><p>${p.t}<br><b>좋은 점</b>: ${p.g}<br><b>아쉬운 점</b>: ${p.w}</p>`;
 for(const[id,k]of[['#b-plan','plan'],['#b-view','view'],['#b-sec','sec']])document.querySelectorAll(id+' button').forEach(b=>{const on=b.dataset.v==S[k];b.classList.toggle('on',on);b.setAttribute('aria-pressed',on)})}
// 게임의 AreaCamera와 같은 식: 움직이던 빠르기를 이어받아 멈춘다
function go(pts,stops){const me=++run,p=PLAN[S.plan];let i=0,at=[...pts[0]],hold=.3,side=null,here=0,z=FRONT[2],from=z,v0=0,sp=0,pass=9,last=0,time=0,done=false;
 const step=now=>{if(me!=run)return;const dt=Math.min(.05,last?(now-last)/1000:0);last=now;
  if(hold>0){hold-=dt;if(hold<=0){side=null;if(done){$('#clock').textContent=`걸은 시간 ${time.toFixed(1)}초 (멈춘 시간은 뺌)`;S.view=here?'back':'front';paint();return}}}
  else{let d=SPEED*dt;time+=dt;while(d>0&&i<pts.length-1){const q=pts[i+1],l=Math.hypot(q[0]-at[0],q[1]-at[1]);if(l>d){at=[at[0]+(q[0]-at[0])*d/l,at[1]+(q[1]-at[1])*d/l];d=0}else{at=[...q];d-=l;i++;if(stops[i]){side=stops[i];hold=.8;d=0}if(i==pts.length-1){done=true;hold=Math.max(hold,.9)}}}
   $('#clock').textContent=`걷는 중 ${time.toFixed(1)}초`}
  const n=here?(at[1]<-14.5?0:1):(at[1]>-14?1:0);if(n!=here){here=n;from=z;v0=sp;pass=0}
  if(pass<S.sec){pass=Math.min(pass+dt,S.sec);const t=pass/S.sec,l=1-t,to=here?BACK[2]:FRONT[2];z=to+(from-to)*(1+2*t)*l*l+v0*pass*l*l;sp=(from-to)*(-6*t*l/S.sec)+v0*l*(1-3*t)}
  const c=[-14,16.23,z];shot('#big',c,at);hud(c,side,here==1,false);requestAnimationFrame(step)};requestAnimationFrame(step)}
const mk=(id,k,l)=>{for(const[v,t]of l){const b=document.createElement('button');b.dataset.v=v;b.textContent=t;b.onclick=()=>{S[k]=v;paint()};$(id).append(b)}};
mk('#b-plan','plan',Object.keys(PLAN).map(k=>[k,PLAN[k].n+(PLAN[k].rec?' (추천)':'')]));mk('#b-view','view',VIEWS);mk('#b-sec','sec',[[.4,'0.4초 (추천)'],[.6,'0.6초'],[.9,'0.9초']]);
$('#walk').onclick=()=>go(R.loop(PLAN[S.plan]),{2:'m',3:'v'});$('#sleep').onclick=()=>go(R.bed(PLAN[S.plan]),{});
{const K=Object.keys(PLAN),row=(t,f)=>{const v=K.map(k=>f(PLAN[k])),mn=Math.min(...v);return`<tr><th>${t}</th>${v.map(d=>`<td${d<mn+.05?' style="background:#5a4a20"':''}>${d.toFixed(1)}m · ${(d/SPEED).toFixed(1)}초</td>`).join('')}</tr>`};
$('#cmp').innerHTML=`<table><tr><th></th>${K.map(k=>`<th>${PLAN[k].n}</th>`).join('')}</tr>${row('조리대 → 고기',p=>len(R.m(p)))}${row('조리대 → 야채',p=>len(R.v(p)))}${row('조리대 → 고기 → 야채 → 조리대',p=>len(R.loop(p)))}${row('마을에서 돌아와 고기까지',p=>len(R.door(p)))}</table><p>조리대에서 침대까지는 어느 안이든 ${len(R.bed(PLAN.A)).toFixed(1)}m, ${(len(R.bed(PLAN.A))/SPEED).toFixed(1)}초입니다. 하루에 한 번 가는 곳이라 방 안쪽에 두었습니다.</p>`}
const fit=()=>document.querySelectorAll('.f .s').forEach(s=>s.style.transform=`scale(${s.parentElement.clientWidth/1920})`);addEventListener('resize',fit);fit();
ready.then(()=>{shot('#now',FRONT,[-14.9,-14]);shot('#old',OLD,[-14.9,-14]);paint();window.OK=1});
