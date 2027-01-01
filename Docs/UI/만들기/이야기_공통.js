// 이야기 시안 두 장(축제, 강도단)이 함께 쓰는 것. ART는 빌드가 넣는 그림 묶음이다
const $=q=>document.querySelector(q),st=$('#st');
// 잘라 둔 그림을 원래 자리에. dx, dy는 옮기는 만큼
const pic=(n,dx=0,dy=0,k=1,extra='')=>{const a=ART[n];return a?`<img src="${a.src}" alt="" style="left:${a.x*k+dx}px;top:${a.y*k+dy}px;width:${a.w*k}px;${extra}">`:''};
const ui=(n,x,y,w,h,extra='')=>`<img src="${ART[n].src}" alt="" style="left:${x}px;top:${y}px;width:${w}px;${h?`height:${h}px;`:''}${extra}">`;
const txt=(t,x,y,size,o={})=>`<div class="num" style="left:${x}px;top:${y}px;font-size:${size}px;color:${o.c||'#3d2814'};${o.mid?'transform:translateX(-50%);':''}${o.right?'transform:translateX(-100%);':''}${o.css||''}">${t}</div>`;
const rope=()=>{let h='';for(let x=0;x<1920;x+=528)h+=ui('ui_Rope',x,4,528,18);return h};
const esc=()=>ui('ui_PaperTag',24,28,140,66)+ui('ui_Gear',40,50,36,36)+txt('Esc',94,52,32)+ui('ui_Clip',80,6,24,36);
const clock=s=>`${Math.floor(s/60)}:${String(Math.floor(s%60)).padStart(2,'0')}`;
// 주문서. 왼쪽 끝이 고정되고 오른쪽으로 넓어진다 (게임과 같다)
const ORDERS={좁게:{name:'야채 샌드위치',w:473,rows:[[['야채','토마토','W','Tomato',3],['야채','오이','S','Cucumber',2]]]},넓게:{name:'야채 모둠 샌드위치',w:822,rows:[[['야채','양상추','Q','Lettuce',2],['야채','토마토','W','Tomato',3]],[['야채','오이','S','Cucumber',3],['소스','마요네즈','Z','Mayo',2]]]}};
function ticket(kind,x=723,filled=kind==="넓게"?6:4){const o=ORDERS[kind];let h=ui('ui_PaperTorn',x,20,o.w,254)+ui('ui_Clip',x+221,6,26,38)+txt(o.name,x+22,50,34)+txt('#7',x+o.w-22,52,24,{right:1,c:'#9a7a4c'})+`<div style="left:${x+22}px;top:92px;width:${o.w-46}px;height:3px;background:#3d2814"></div>`,n=0;
  o.rows.forEach((col,i)=>col.forEach((r,j)=>{const X=x+22+i*400,Y=103+j*76;h+=txt(r[0],X,Y,17,{c:'#9a7a4c'})+txt(r[1],X,Y+28,29)+`<div style="left:${X+152}px;top:${Y+22}px;width:42px;height:42px;background:#3a2212;border-radius:6px;color:#fff;font-size:25px;text-align:center;line-height:42px">${r[2]}</div>`;
    for(let k=0;k<r[4];k++)h+=ui('ic_'+r[3],X+204+k*60,Y+18,50,48,n++<filled?'':'filter:grayscale(1) brightness(1.1);opacity:.36;')}));return h}
const KEYS='QWERTYASDFGHZXCVBN';
// 내 조리대: 게임의 조리대 카메라로 찍은 18칸. 너비 665, 통 하나 85px. 글자도 게임처럼 칸 왼쪽 위
const KP={Q:[.2294,.7],A:[.25,.7888],Z:[.295,.8799]};
function counter(dx=0){let h=pic('counter',480+dx,80);'QWERTY ASDFGH ZXCVBN'.split(' ').forEach((r,i)=>[...r].forEach((c,j)=>{const p=KP[r[0]],s=[.0941,.0953,.0965][i],x=480+dx+(p[0]+s*j)*960-40,y=80+p[1]*1080-38;h+=txt(c,x,y,20,{c:'#fff',css:'text-shadow:-2px 0 #1c130e,2px 0 #1c130e,0 -2px #1c130e,0 2px #1c130e;'})}));return h}
const S={};
function choices(box,key,list,def){S[key]=S[key]??def;const el=$(box);el.innerHTML+=`<span data-k="${key}"></span>`;const sp=el.lastElementChild;const paint=()=>{[...sp.querySelectorAll('button')].forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.v===String(S[key]))))};
  sp.innerHTML=list.map(v=>`<button data-v="${Array.isArray(v)?v[0]:v}">${Array.isArray(v)?v[1]:v}</button>`).join('');setTimeout(()=>{const q=$(`[data-k="${key}"]`);q.onclick=e=>{const b=e.target.closest('button');if(!b)return;S[key]=b.dataset.v;[...q.children].forEach(c=>c.setAttribute('aria-pressed',String(c===b)));draw()};[...q.children].forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.v===String(S[key]))))})}
// 주소 끝의 #안=2&t=40 처럼 상태를 정한다. shot=1이면 화면만 보인다 (그림으로 찍을 때)
new URLSearchParams(decodeURIComponent(location.hash.slice(1))).forEach((v,k)=>S[k]=v);if(S.shot)document.body.classList.add('shot');
const fit=()=>st.style.transform=`scale(${$('#view').clientWidth/1920})`;addEventListener('resize',fit);
function timeline(def,max){S.t=+(S.t??def);const r=$('#time'),b=$('#play');r.max=max;r.value=S.t;let on=false,last=0;r.oninput=()=>{S.t=+r.value;draw()};
  const go=n=>{if(!on)return;S.t+=Math.min(.1,(n-last)/1000);last=n;if(S.t>=max)S.t=0;r.value=S.t;draw();requestAnimationFrame(go)};b.onclick=()=>{on=!on;b.textContent=on?'멈추기':'움직여 보기';last=performance.now();if(on)requestAnimationFrame(go)};fit();draw()}
