# 키 글자와 "지금 칠 통" 표시를 비교하는 시안. 조리대주문서_시안.html에 고르는 칸만 더한다. (저장소 맨 위에서, 조리대주문서_build.py 다음에 실행)
T=open('Docs/UI/조리대주문서_시안.html',encoding='utf-8').read()
def put(a,b):
    global T
    assert T.count(a)==1,(T.count(a),a[:60]); T=T.replace(a,b)
CSS='''
/* 키: 흰 키캡 */
.k-cap .bin b,.k-big .bin b{-webkit-text-stroke:0;left:3px;top:3px;width:36px;height:35px;border-radius:7px;display:grid;place-items:center;font-size:29px;line-height:1;background:#fffdf4;color:#24140a;border:3px solid #24140a;border-bottom-width:6px}
.k-cap .off b,.k-big .off b{background:#4b423a;color:#a99d8e;border-color:#17100b}
.k-cap .later b,.k-big .later b{background:#c9c9c6;color:#3c3c3c}
.k-cap .soon b,.k-big .soon b,.k-cap .hold b,.k-big .hold b{background:#cfc6b2;color:#3a2c1f}
.k-cap .bad b,.k-big .bad b{background:#fffdf4;color:#d3190b}
.k-big .now b,.k-big .bad b{width:48px;height:46px;font-size:38px}
.k-big .off b{background:none;border-color:transparent;font-size:24px;color:#8c7d6c}
/* 지금 칠 통: 노란 바탕 대신 */
.n-cap .now .cut,.n-line .now .cut,.n-lift .now .cut{box-shadow:none;filter:saturate(1.1) brightness(1.06)}
.n-line .now .cut{box-shadow:inset 0 0 0 5px #fffdf4,inset 0 0 0 7px #24140a}
.n-lift .now .cut{animation:lift .7s ease-in-out infinite alternate}.n-lift .now b{animation:lift .7s ease-in-out infinite alternate}
@keyframes lift{from{transform:none}to{transform:translateY(-6px)}}
.n-cap .soon .cut,.n-line .soon .cut,.n-lift .soon .cut{filter:brightness(.72)}
.n-cap .now b,.n-line .now b,.n-lift .now b{color:#24140a}.k-old.n-cap .now b,.k-old.n-line .now b,.k-old.n-lift .now b{color:#fff}
.cards{display:grid;grid-template-columns:repeat(2,1fr);gap:12px;margin:12px 0}@media(max-width:800px){.cards{grid-template-columns:1fr}}
.card{background:#f4e6c4;color:#3d2814;border:4px solid transparent;border-radius:6px;padding:10px 12px;text-align:left;font-size:15px;min-height:0}.card[aria-pressed=true]{border-color:#4a8a2c}.card strong{font-weight:400;font-size:20px;display:block}
.two{display:grid;grid-template-columns:1fr 1fr;gap:8px;margin-top:8px}.view{position:relative;aspect-ratio:476/330;overflow:hidden;background:#5b2c14;border-radius:4px}.view>div{position:absolute;left:0;top:0;transform-origin:0 0;width:1920px;height:1080px}
</style>'''
T=T.replace('</style>',CSS,1)
put('<title>조리대가 주문서: 화면 배치</title>','<title>조리대 키 표시 비교</title>')
put('<h1>조리대가 주문서: 화면 배치</h1>','<h1>키 글자와 "지금 칠 통" 표시</h1><p class="soft">왼쪽 그림은 순서가 있는 주문, 오른쪽은 순서가 자유인 주문입니다. 누르면 아래 화면이 그 모습으로 바뀌고 직접 칠 수 있습니다.</p><div class="cards" id="cards"></div>')
put('<section><h2>1. 빛나는 키</h2>','<section><h2>섞어 보기: 키 글자</h2><div class="seg" data-k="key"></div><h2>섞어 보기: 지금 칠 통</h2><div class="seg" data-k="now"></div></section><section><h2>1. 빛나는 키</h2>')
put("const OPT={","const OPT={key:[['old','지금: 흰 글자'],['cap','흰 키캡'],['big','칠 키만 큰 키캡']],now:[['old','지금: 노란 바탕'],['cap','통은 그대로, 키캡만'],['line','흰 테두리'],['lift','살짝 떠오름']],")
put("const set={","const set={key:'cap',now:'cap',")
put("b.blur();place();","b.blur();if(k==='key'||k==='now'){look();return}place();")
JS='''
const PRE=[['old','old','지금 게임','흰 글자, 노란 바탕'],['cap','cap','가. 흰 키캡, 통에는 빛 없음','칠 키는 흰 키캡, 다음 키는 어두운 키캡. 통 색은 재료 그대로'],['cap','line','나. 흰 키캡 + 흰 테두리','가에 얇은 흰 테두리를 더함'],['big','lift','다. 칠 키만 큰 키캡 + 떠오름','안 칠 키는 작은 글자. 칠 통이 천천히 오르내림']];
function sample(free){const el=$('#bins').cloneNode(true);el.removeAttribute('id');const m=free?{W:['now',2,1],E:['off'],S:['now',1,0],D:['now',3,1],C:['now',2,0]}:{W:['later'],E:['soon'],S:['now',2,1],F:['later'],X:['bad']};if(!free)delete m.X;
 for(const b of el.children){const s=m[b.dataset.b]||['off'];b.removeAttribute('data-b');b.className='bin '+s[0];b.lastChild.innerHTML=s[1]?`<span class="pips">${Array.from({length:s[1]},(_,i)=>`<s class="${i<s[2]?'f':''}"></s>`).join('')}</span>`:''}return el}
function look(){$('#stage').className=`k-${set.key} n-${set.now}`;document.querySelectorAll('.card').forEach((c,i)=>c.setAttribute('aria-pressed',PRE[i][0]===set.key&&PRE[i][1]===set.now));for(const k of['key','now'])[...document.querySelector(`[data-k=${k}]`).children].forEach((o,i)=>o.setAttribute('aria-pressed',OPT[k][i][0]===set[k]))}
for(const[k,n,t,d]of PRE){const c=document.createElement('button');c.className='card';c.innerHTML=`<strong>${t}</strong>${d}<div class="two"></div>`;for(const f of[0,1]){const v=document.createElement('div'),w=document.createElement('div');v.className='view';w.className=`k-${k} n-${n}`;w.append(sample(f));v.append(w);c.lastChild.append(v)}c.onclick=()=>{set.key=k;set.now=n;look();c.blur();$('#wrap').scrollIntoView({behavior:'smooth',block:'center'})};$('#cards').append(c)}
const fit2=()=>document.querySelectorAll('.view').forEach(v=>{const s=v.clientWidth/490;v.firstChild.style.transform=`scale(${s}) translate(-366px,-736px)`});addEventListener('resize',fit2);fit2();look();
place();next();
</script>'''
put("place();next();\n</script>",JS.lstrip('\n'))
open('Docs/UI/조리대키표시_시안.html','w',encoding='utf-8',newline='\n').write(T);print(len(T)//1024,'KB')
