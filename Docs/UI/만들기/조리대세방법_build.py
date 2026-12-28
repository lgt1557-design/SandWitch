# 순서 있는 주문을 보여 주는 세 방법을 번갈아 쳐 보는 시안. 조리대주문서_시안.html을 바꿔 만든다. (저장소 맨 위에서, 조리대주문서_build.py 다음에 실행)
import base64,re
b=lambda p:base64.b64encode(open(p,'rb').read()).decode()
T=open('Docs/UI/조리대주문서_시안.html',encoding='utf-8').read()
def put(a,b):
    global T
    assert T.count(a)==1,(T.count(a),a[:70]); T=T.replace(a,b)
def swap(start,end,b):   # start부터 end 앞까지를 바꾼다
    global T
    assert T.count(start)==1,(T.count(start),start[:70]); i=T.index(start); j=T.index(end,i); T=T[:i]+b+T[j:]
CSS='''
/* 정한 모습: 통의 4분의 1 크기인 흰 키캡, 지금 칠 통은 노란 테두리만 */
.bin b,.now b,.bad b,.off b{-webkit-text-stroke:0;left:0;top:0;width:47px;height:46px;border-radius:8px;display:grid;place-items:center;font-size:34px;line-height:1;background:#fffdf4;color:#24140a;border:3px solid #24140a;border-bottom-width:6px}
.now b,.bad b{font-size:34px}.off b{background:#4b423a;color:#a99d8e;border-color:#17100b}.want b,.soon b,.first b,.hold b,.later b{background:#d9d2c0}.bad b{color:#d3190b}
.now .cut{filter:none;box-shadow:inset 0 0 0 6px #ffd933,0 0 0 2px #24140a}.first .cut{box-shadow:inset 0 0 0 4px #fffdf4,0 0 0 2px #24140a}
.pips{align-items:flex-end;gap:3px}.pips s.z{width:13px;height:13px;border-width:3px;margin-bottom:1px;opacity:.95}
#cpath{inset:0;z-index:3;pointer-events:none}#cpath svg,.map svg{position:absolute;left:0;top:0;overflow:visible;z-index:5}
.v-v2 .bin{z-index:auto}.v-v2 .pips,.v-v2 .bin b{z-index:4}.k .pips{z-index:6}   /* 선이 개수와 키를 가리지 않게 */
/* 3안: 마녀는 왼쪽, 위에는 키보드 그림이 든 종이 */
#old{left:0;top:0;width:1920px;height:612px;background-size:1920px 1080px;display:none;z-index:2}
.v-map #old{display:block}.v-map #groove,.v-map .hud,.v-map #menu,.v-map #clock{display:none}
#ticket{z-index:5;left:541px;top:14px;width:492px;border:solid transparent;border-width:44px 72px 70px 56px;border-image:url(data:image/png;base64,%%PAPER%%) 44 72 70 56 fill;color:#3d2814;display:none}.v-map #ticket{display:block}
.in{margin:-22px -42px -22px -32px;padding:4px 0}.in h3{font-weight:400;font-size:37px;line-height:1.2;margin:0 0 12px;padding-bottom:4px;border-bottom:3px solid #3d2814}
.map{position:relative}.k{position:absolute;width:78px;height:78px;border-radius:9px;border:3px solid #b9a273;background:#e6d3a6;color:#a8926a}
.k i{position:absolute;inset:8px 5px 4px 9px;background:center/contain no-repeat;filter:grayscale(1);opacity:.16}.k u{position:absolute;left:5px;top:0;text-decoration:none;font-size:24px;line-height:1.1;z-index:6;opacity:.6}
.k.on{border-color:#3d2814;background:#fff3cf;color:#3d2814;box-shadow:0 5px 0 #3d2814}.k.on i{filter:none;opacity:1}.k.on u{opacity:1;-webkit-text-stroke:6px #fff3cf;paint-order:stroke;font-size:29px}
.k.cur{border-color:#d97a00;background:#ffe08a;box-shadow:0 5px 0 #b85f00,0 0 0 5px #ffb52e}.k.cur u{-webkit-text-stroke-color:#ffe08a}.k.red{border-color:#c2281a;background:#ff9c8c}.k.red i{filter:none;opacity:1}.k.red u{opacity:1;color:#a3150a}
.k .pips{bottom:3px;gap:2px}.k .pips s{width:18px;height:18px;border-width:3px}.k .pips s.z{width:11px;height:11px}
#preview{z-index:6;display:none}#preview .m{position:relative;width:176px;height:104px;margin-top:2px}#preview .m i{position:absolute;width:34px;height:31px;border-radius:5px;background:#dcc896 center/27px no-repeat}#preview .m i.w{background-color:#fff;box-shadow:0 0 0 3px #3d2814}
#say{left:0;right:0;top:470px;text-align:center;font-size:62px;color:#fff;-webkit-text-stroke:10px #1b2614;paint-order:stroke;z-index:15;opacity:0}
tr.me td:first-child{color:#ffd35c}td.best{color:#a6e67a}
</style>'''.replace('%%PAPER%%',b('Assets/_Project/Art/UI/Paper/UI_PaperTorn.png'))
T=T.replace('</style>',CSS,1)
put('<title>조리대가 주문서: 화면 배치</title>','<title>순서 있는 주문: 세 방법 비교</title>')
swap('<h1>조리대가 주문서: 화면 배치</h1>','<div id="wrap">','''<h1>순서 있는 주문: 세 방법 비교</h1>
<p class="soft">1안, 2안, 3안이 <b>5개씩 번갈아</b> 나오고 아래 표에 기록이 쌓입니다. 세 번씩 돌면(45개, 3~4분) 비교할 만합니다. 노란 테두리의 키를 치고, 다 넣었으면 <b>Enter</b>. 틀리면 <b>Backspace</b>. 한글 상태여도 됩니다.</p>
''')
put('<div id="groove">','<div id="old"></div><div id="groove">')
put('<div id="stack"></div>','<div id="cpath"></div><div id="stack"></div><div id="ticket"></div><div class="paper" id="preview"></div><div id="say"></div>')
put('<div class="paper" style="left:28px','<div class="paper hud" style="left:28px');put('<div class="paper" style="right:28px','<div class="paper hud" style="right:28px')
swap('<section><h2>1. 빛나는 키</h2>','<p class="soft">숲 화면은','''<section><h2>보는 방법</h2><p id="about"></p><div class="seg" data-k="view"></div><h2>다음 주문 미리 보기</h2><p>키보드 주문서 시안에는 켜져 있었습니다. 켜면 세 방법에 똑같이 나옵니다.</p><div class="seg" data-k="peek"></div></section>
<section><h2>주문 종류</h2><p>"섞어서"는 5개마다 기본 1, 섞인 순서 2, 스페셜 1, 모양 1입니다. 기본과 스페셜은 순서가 자유라 1안과 2안의 모습이 같습니다.</p><div class="seg" data-k="type"></div><h2>동그라미 읽는 법</h2><p>큰 동그라미는 이번에 이어서 칠 수, 작은 동그라미는 나중에 다시 와서 칠 수입니다. 남은 동그라미가 없으면 끝입니다.</p></section></div>
''')
swap('const OPT={hint:','const $=s=>','''const OPT={view:[['swap','5개씩 번갈아'],['v1','1안'],['v2','2안'],['map','3안'],['v0','지금 게임']],peek:[['','끄기'],['on','켜기']],type:[['all','섞어서'],['mix','섞인 순서만'],['shape','모양만'],['free','순서 자유만']]};
const set={view:'swap',peek:'',type:'all',place:'board'},VIEW={v0:'지금 게임',v1:'1안. 전부 색과 개수',v2:'2안. 1안 + 순서 선',map:'3안. 키보드 그림 종이'};
const ABOUT={v0:'지금 키와 다음 키만 색이 있고, 나머지는 회색입니다.',v1:'칠 재료가 전부 색과 개수로 켜집니다. 지금은 노란 테두리, 다음은 흰 테두리.',v2:'1안에 순서를 잇는 선을 더했습니다.',map:'조리대는 그대로 두고, 위의 종이에 키보드 모양으로 보여 줍니다. 순서를 잇는 선도 있습니다.'};
// 번갈아 볼 때는 바퀴마다 시작하는 방법을 바꿔서, 뒤에 하는 쪽만 손이 풀려 유리해지지 않게 한다
const TURN=['v1','v2','map','v2','map','v1','map','v1','v2'],BLOCK=['basic','mix','special','mix','shape'];let done=0,fresh=true;
const view=()=>set.view==='swap'?TURN[Math.floor(done/5)%9]:set.view;
''')
put("b.blur();place();k==='place'?draw():next()}","b.blur();if(k==='peek'){draw();return}if(k==='view')done=0;upcoming=null;changed()}")
swap('function make(){const type=','const mode=()=>','''// 게임의 섞인 순서처럼: 네다섯 가지를 오가며, 한 번 간 재료를 나중에 다시 찾아간다
function route(){const ks=near(mixed(KEYS).slice(0,rnd(4,5))),q=[];for(const k of ks)q.push(...Array(rnd(1,2)).fill(k));const again=near(mixed(ks.slice(0,-1)).slice(0,rnd(2,3)));for(const k of again)if(q.at(-1)!==k)q.push(...Array(rnd(1,2)).fill(k));return q}
let upcoming=null;
function make(i){const type=set.type==='all'?BLOCK[i%5]:set.type==='free'?mixed(['basic','special'])[0]:set.type,ks=mixed(KEYS);let title=ITEM[ks[0]][0]+' 샌드위치',seq=null,amt={};
 if(type==='shape'){const[k,s]=shape();title=SHAPES[k][0]+' 샌드위치';seq=s.length<5?[...s,...[...s].reverse()]:s}
 else if(type==='special'){title='스페셜';const u=new Set;while(u.size<4)shape()[1].forEach(k=>u.add(k));u.forEach(k=>amt[k]=rnd(1,2))}
 else if(type==='mix')seq=route();else ks.slice(0,rnd(3,4)).forEach(k=>amt[k]=rnd(1,3));
 return{title,seq,amt:seq?count(seq):amt}}
''')
swap('const mode=()=>','function state(){','')
swap('function next(){order=make();','// 틀린 통:','''function next(){order=upcoming||make(done);upcoming=make(done+1);entries=[];first=0;flawed=false;wrongs=0;moves=[];last=null;shown=performance.now();$('#menu').textContent=order.title;draw();table()}
let moves=[],last=null,shown=0;   // 다른 재료로 옮겨 가는 데 걸린 시간, 바로 앞에 친 키, 주문이 나온 때
function changed(){fresh=true;const v=view();$('#stage').className='v-'+v;$('#about').textContent=ABOUT[v];place();next();const s=$('#say');s.textContent=VIEW[v]+(v==='map'?': 위의 종이를 보세요':': 조리대를 보세요');s.getAnimations().forEach(a=>a.cancel());if(running)anim(s,[{opacity:0},{opacity:1,offset:.1},{opacity:1,offset:.8},{opacity:0}],{duration:1700})}
''')
swap('function draw(){const s=state()','function place(){','''const pips=(on,all,later=0)=>`<span class="pips">${Array.from({length:all},(_,i)=>`<s class="${i<on?'f':''}"></s>`).join('')}${'<s class="z"></s>'.repeat(later)}</span>`;
function draw(){const s=state(),q=order.seq,v=view(),cur=q?.[s.m],soon=q?.slice(s.m).find(k=>k!==cur),wrong=count(s.bad.map(e=>e.k)),stop=s.bad.length>0,map=v==='map';
 let a=s.m,z=s.m,cells='';if(q){while(a>0&&q[a-1]===cur)a--;while(q[z]===cur&&z<q.length)z++}   // 지금 키가 이어지는 구간
 for(const k of KEYS){const b=bin(k),n=order.amt[k]||0,g=s.f[k]||0,on=q?k===cur:g<n,left=n-g;
  // 이번에 이어서 칠 수(큰 동그라미)와 나중에 다시 칠 수(작은 동그라미)
  let run=0;if(q&&k!==cur&&left){let i=q.indexOf(k,s.m);while(q[i]===k){run++;i++}}
  let dots='';if(wrong[k])dots=miss(wrong[k],q?0:g);else if(!q)dots=n?pips(g,n):'';else if(v==='v0')dots=k===cur&&z-a>1?pips(s.m-a,z-a):'';else if(k===cur)dots=pips(s.m-a,z-a,left-(z-s.m));else if(left)dots=pips(0,run,left-run);
  const rest=v==='v0'?(k===soon?'soon':'later'):v==='v1'&&k===soon&&!stop?'first':'want';
  b.className='bin '+(map?'plain':wrong[k]?'bad':on?(stop?'hold':'now'):!left?'off':rest);b.lastChild.innerHTML=map?'':dots;
  if(map){const[x,y]=MX(k);cells+=`<div class="k ${wrong[k]?'red':left?'on'+(q&&on&&!stop?' cur':''):''}" data-m="${k}" style="left:${x}px;top:${y}px"><i style="${pic(k)}"></i><u>${k}</u>${dots}</div>`}}
 $('#cpath').innerHTML=v==='v2'&&q?path(q,s.m,k=>[BX(k)[0]+56,BX(k)[1]+50],30):'';
 if(map)$('#ticket').innerHTML=`<div class="in"><h3>${order.title}</h3><div class="map" style="height:266px">${cells}${q?path(q,s.m,k=>[MX(k)[0]+42,MX(k)[1]+42],26):''}</div></div>`;
 $('#stack').innerHTML=entries.filter(e=>!e.bad).map((e,i)=>`<i style="left:${848+i*53%112}px;top:${628-i*4}px;${pic(e.k)}"></i>`).join('');
 const o=$('#oops');o.style.display=stop?'flex':'none';o.textContent='Backspace'+(s.bad.length>1?' ×'+s.bad.length:'');
 const p=$('#preview');p.style.display=set.peek?'block':'none';if(set.peek)p.innerHTML='다음<div class="m">'+KEYS.map(k=>`<i class="${upcoming.amt[k]?'w':''}" style="left:${MX(k)[0]*.42}px;top:${POS[k][1]*36}px;${upcoming.amt[k]?pic(k):''}"></i>`).join('')+'</div>'}
const MX=k=>[(POS[k][0]+[0,.25,.75][POS[k][1]])*88,POS[k][1]*90];
// 지금 키에서 이어지는 길. 멀수록 흐리게, 이미 그은 길을 되돌아가게 되면 거기서 멈춘다
function path(q,m,c,cut){const r=q.slice(m).filter((k,i,a)=>k!==a[i-1]),seen=new Set;let h='<svg width="1" height="1"><defs><marker id="ar" viewBox="0 0 10 10" refX="6" refY="5" markerWidth="3.4" markerHeight="3.4" orient="auto"><path d="M0 0L10 5L0 10z" fill="#d9480f"/></marker></defs>',all=[];
 for(let i=1;i<r.length;i++){const e=[r[i-1],r[i]].sort().join('');if(seen.has(e))break;seen.add(e);const[a,b]=c(r[i-1]),[x,y]=c(r[i]),l=Math.hypot(x-a,y-b),s=cut/l,t=x-a,v=y-b,d=`d="M${a+t*s} ${b+v*s}L${x-t*s} ${y-v*s}" stroke-linecap="round"`;
  all.unshift(`<g opacity="${Math.max(.45,1.15-i*.15)}"><path ${d} stroke="#fff3cf" stroke-width="12"/><path ${d} stroke="#d9480f" stroke-width="6" marker-end="url(#ar)"/></g>`)}
 return h+all.join('')+'</svg>'}
''')
swap('function place(){','const anim=','''function place(){const w=view()==='map',p=(s,l,t)=>{$(s).style.left=l+'px';$(s).style.top=t+'px'};p('#stamp',w?590:690,w?440:618);p('#verdict',w?730:1130,w?448:626);p('#menu',1500,640);p('#clock',910,20);p('#oops',w?1060:1130,w?330:560);p('#preview',w?1060:1190,w?90:230)}
''')
# 치는 순간: 옮겨 간 시간을 잰다. 틀렸거나 지운 바로 다음은 재지 않는다
put("function key(k){if(!first)first=performance.now();entries.push({k});state();const e=entries.at(-1);","function key(k){const now=performance.now();if(!first){first=now;read=now-shown}entries.push({k});state();const e=entries.at(-1);if(!e.bad&&last&&last.k!==k)moves.push(now-last.t);last=e.bad?null:{k,t:now};")
put("let moves=[],last=null","let read=0,moves=[],last=null")
put("else{play('key',.8,jit());lit(k,'#ffffff');","else{play('key',.8,jit());if(view()==='map'){const m=document.querySelector(`[data-m=${k}]`);if(m)anim(m,[{transform:'translateY(6px) scale(.92)'},{transform:'none'}],{duration:130})}lit(k,'#ffffff');")
swap(" if(entries.length>1){const a=stats[mode()]"," const f=$('#stack')",''' if(order.seq&&!fresh&&read<6000){const a=stats[view()]||={n:0,keys:0,wrong:0,short:0,read:[],moves:[],end:[]};a.n++;a.keys+=entries.length;a.wrong+=wrongs;if(s.m<order.seq.length)a.short++;a.read.push(read);a.moves.push(...moves);if(s.ok&&last)a.end.push(performance.now()-last.t)}fresh=false;
''')
put("full=Math.min(1,full+(s.ok?.1:.02));next();","full=Math.min(1,full+(s.ok?.1:.02));done++;if(set.view==='swap'&&done%5===0)changed();else next();")
swap('function table(){','let t0=','''const mid=a=>{const s=[...a].sort((x,y)=>x-y),n=s.length;return n?(s[(n-1)>>1]+s[n>>1])/2:NaN};
function table(){const vs=Object.keys(VIEW).filter(v=>stats[v]||(v!=='v0'&&set.view==='swap')||v===view()),rows=vs.map(v=>{const a=stats[v];return a?[a.n,mid(a.moves)/1000,a.short/a.n*100,mid(a.end)/1000,a.wrong/(a.keys)*100,mid(a.read)/1000]:null}),ok=rows.filter(r=>r&&r[0]>=5),best=i=>ok.length>1?Math.min(...ok.map(r=>r[i]).filter(x=>!isNaN(x))):NaN,f=(x,d,u)=>isNaN(x)?'-':x.toFixed(d)+u,c=(r,i,d,u)=>`<td class="${r[0]>=5&&r[i]===best(i)?'best':''}">${f(r[i],d,u)}</td>`;
 $('#table').innerHTML='<table><tr><th>순서가 있는 주문만</th><th>주문</th><th>다른 재료로 옮겨 가기</th><th>덜 넣고 Enter</th><th>다 치고 Enter까지</th><th>100타에 틀린 키</th><th>첫 키까지</th></tr>'+vs.map((v,i)=>{const r=rows[i];return`<tr class="${v===view()?'me':''}"><td>${VIEW[v]}</td>`+(r?`<td>${r[0]}개</td>${c(r,1,2,'초')}${c(r,2,0,'%')}${c(r,3,2,'초')}${c(r,4,1,'')}${c(r,5,2,'초')}`:'<td>0개</td><td>-</td><td>-</td><td>-</td><td>-</td><td>-</td>')+'</tr>'}).join('')+'</table>'}
''')
put("$('#cover').remove();running=true;next()}","$('#cover').remove();running=true;changed()}")
put("$('#skip').onclick=e=>{next();","$('#skip').onclick=e=>{upcoming=null;next();")
put("place();next();\n</script>","$('#old').style.backgroundImage='url(data:image/jpeg;base64,"+b('Docs/UI/만들기/치는재미_배경.jpg')+")';\nchanged();\n</script>")
# 지운 바로 다음 키는 재지 않는다
put("entries.splice(i,1)[0].k;","entries.splice(i,1)[0].k;last=null;")
open('Docs/UI/조리대세방법_시안.html','w',encoding='utf-8',newline='\n').write(T);print(len(T)//1024,'KB')
