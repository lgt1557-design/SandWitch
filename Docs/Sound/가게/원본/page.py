# 듣기 페이지를 만든다. cut.py 다음에 같은 파이썬으로 돌린다.
import base64,json,os,wave
H=os.path.dirname(os.path.abspath(__file__));O=os.path.join(H,'..','후보')
# (종류, 제목, 언제 나는지, 추천 번호, [(이름, 이유)], 이어 듣기 단추 [(이름, 방식)])
S=[
('동전','돈을 받을 때','손님이 돈을 낼 때. 팁이 크면 여러 번 겹칩니다. 카드로 하나를 고른 뒤 아래 단추로 겹쳐 들어 보세요',1,[('동전 하나, 맑게','한 번 부딪히고 바로 잦아들어서 겹쳐도 뭉개질 일이 가장 적습니다'),('동전 하나, 낮게','셋 중 가장 낮고, 튕기는 소리가 뒤에 두 번 작게 따라옵니다'),('동전 여러 개','두 번 부딪히는 짤랑. 한 번만 날 때 푸짐하지만 겹치면 복잡할 수 있습니다')],[('팁 없음 (1번)','c1'),('팁 보통 (3번)','c3'),('팁 최대 (6번)','c6'),('손님 셋 연달아','cg')]),
('줄','영수증 한 줄','정산에서 줄이 찍힐 때마다, 0.14초 간격. 누르면 다섯 줄이 찍힙니다',1,[('짧고 낮게','0.09초로 가장 짧고 셋 중 가장 낮아 귀가 덜 피곤합니다'),('짧고 보통','1번보다 조금 높고, 소리가 고르게 이어집니다'),('바삭하게','가장 높고 날카로워서 찍히는 느낌이 또렷합니다')],[]),
('합계','합계의 금전등록기','오늘 번 돈이 다 차오르는 순간',1,[('철컥, 칭','앞에 철컥이 있고 종이 이어져 옛 금전등록기에 가장 가깝습니다'),('바로 칭','앞소리 없이 곧장 울리고 종이 길게 떨립니다'),('철컥, 낮은 칭','셋 중 가장 낮고 여운이 가장 깁니다')],[('정산 전체 (고른 줄 + 고른 합계)','re')]),
('사기','상점에서 살 때','물건 카드가 튀고 돈이 줄어들 때',1,[('동전 주머니를 내려놓음','묵직한 소리와 동전이 함께 나서 돈을 "낸다"는 느낌이고, 받는 소리와 헷갈리지 않습니다'),('작은 주머니','더 짧고 가볍습니다'),('짧은 칭','합계 3번의 종만 짧게. 경쾌하지만 정산 소리와 비슷합니다')],[]),
('모자람','돈이 모자랄 때','카드가 고개를 저을 때',1,[('툭툭, 낮게','두 번째가 더 낮아 고개를 젓는 움직임과 맞고, 가장 낮아 혼내는 느낌이 적습니다'),('똑똑, 단단하게','같은 박자에 나무를 두드리는 소리가 더 또렷합니다'),('툭 한 번','한 번만 나는 단순한 거절. 여러 번 눌러도 덜 복잡합니다')],[]),
('판','조리대 판이 나오고 들어갈 때','약 0.4초 미끄러진 뒤 나무가 "톡" 멈춥니다. 누르면 나왔다가 1초 뒤 들어갑니다',1,[('낮은 나무','나올 때와 들어갈 때의 높이가 비슷해 한 서랍처럼 들립니다'),('또렷한 나무','멈추는 "톡"이 가장 셉니다. 나올 때가 들어갈 때보다 높습니다'),('부드럽게','멈추는 소리가 뭉툭하고 덜 튑니다')],[]),
('내려놓기','샌드위치를 내려놓을 때','손님의 테이블에 접시를 놓을 때',1,[('접시의 여운','부딪힌 뒤 접시가 맑게 살짝 울려 "놓았다"가 분명합니다'),('달그락','놓은 뒤 접시가 한 번 작게 흔들립니다'),('톡','가장 짧고 여운이 거의 없습니다')],[]),
('문종','손님이 들어올 때','문이 열릴 때. 손님은 짧으면 1.5초마다 옵니다',2,[('딸랑딸랑딸랑','세 번 울려 가장 반갑지만, 자주 들으면 길 수 있습니다'),('딸랑','크게 한 번 울리고 잦아들어서 손님이 이어 와도 겹치지 않습니다'),('딸랑, 짤그랑','한 번 울린 뒤 작은 방울이 뒤따릅니다')],[('손님 셋 (1.5초마다)','dg')]),
]
W={f[:-4]:base64.b64encode(open(os.path.join(O,f),'rb').read()).decode() for f in sorted(os.listdir(O)) if f.endswith('.wav')}
m=open(os.path.join(H,'..','..','..','..','Assets','_Project','Audio','Music','Bossa','Bossa1_x100.ogg'),'rb').read()
M=base64.b64encode(m[:m.rfind(b'OggS',0,700000)]).decode()   # 음악은 앞부분만 (ogg는 쪽 경계에서 잘라도 재생된다)
def sec(n):
    w=wave.open(os.path.join(O,n+'.wav'));return f'{w.getnframes()/w.getframerate():.2f}초'
b=''
for k,t,when,rec,cs,ex in S:
    b+=f'<section><h2>{t}</h2><p>{when}</p><div class="g">'
    for i,(n,why) in enumerate(cs,1):
        d=sec(f'{k}_{i}') if k!='판' else sec(f'판열림_{i}')+' / '+sec(f'판닫힘_{i}')
        b+=f'<button class="c" aria-pressed="false" data-k="{k}" data-j="{i}"><b>{i}</b><span><strong>{n}</strong>{" <em>추천</em>" if i==rec else ""}<small>{why} ({d})</small></span></button>'
    b+='</div>'
    if k=='판':b+='<div id="rail"><div id="panel">조리대</div></div>'
    if ex:b+='<div class="bar">'+''.join(f'<button data-x="{x}">{n}</button>' for n,x in ex)+('<label><input type="checkbox" id="up" checked> 겹칠수록 조금씩 높게</label>' if k=='동전' else '')+'</div>'
    b+='</section>'
names={k:t for k,t,*_ in S};rec={k:r for k,_,_,r,*_ in S}
html='''<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>가게 소리 후보</title><style>
body{margin:0;background:#26381f;color:#3d2814;font:17px/1.5 "Malgun Gothic",sans-serif;display:flex;justify-content:center;padding:24px 16px}main{background:#f7ecd2;border:3px solid #1c130e;border-radius:10px;padding:22px 26px;width:100%;max-width:960px;box-sizing:border-box}h1{font-size:23px;margin:0 0 4px}h2{font-size:21px;margin:26px 0 0}p{margin:0 0 10px}
.bar{display:flex;flex-wrap:wrap;gap:10px 14px;align-items:center;margin-top:10px}.bar button{font:inherit;font-weight:bold;background:#fffaf0;color:inherit;border:2px solid #1c130e;border-radius:8px;padding:7px 16px;cursor:pointer}.bar #st{background:#cb3e3c;color:#fff}
.g{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(260px,100%),1fr));gap:10px}.c{display:flex;gap:12px;align-items:flex-start;text-align:left;font:inherit;color:inherit;background:#fffaf0;border:2px solid #1c130e;border-radius:8px;padding:9px 12px;cursor:pointer}.c b{background:#3d2814;color:#fff;border-radius:6px;padding:2px 11px}.c small{display:block;color:#6d5338}.c em{font-style:normal;font-size:14px;font-weight:bold;background:#2f6b3a;color:#fff;border-radius:5px;padding:1px 7px}.c.on{background:#ffd766;box-shadow:0 0 0 2px #1c130e}button:focus-visible{outline:3px solid #cb3e3c;outline-offset:2px}
#rail{height:44px;margin-top:10px;background:#e3d3ab;border:2px solid #1c130e;border-radius:8px;overflow:hidden}#panel{width:25%;height:100%;box-sizing:border-box;background:#8a5a2f;color:#fff;border-right:3px solid #1c130e;display:flex;align-items:center;justify-content:center;transform:translateX(-102%);transition:transform .4s cubic-bezier(.33,1,.68,1)}#panel.out{transform:none}
#foot{position:sticky;bottom:0;background:#f7ecd2;border-top:3px solid #1c130e;margin:26px -6px 0;padding:10px 6px}#pick{font-weight:bold;margin:0}footer{font-size:14px;color:#6d5338;margin-top:12px}</style>
<main><h1>가게 소리 여덟 가지</h1><p>카드를 누르면 들리고 골라집니다. 종류마다 하나씩 골라 주세요. 추천과 설명은 파형(길이, 크기, 높낮이)만 보고 적은 것이라, 듣기 좋은지는 직접 판단해 주세요.</p>
<div class="bar"><button id="st">멈추기 (Space)</button><label><input type="checkbox" id="m"> 게임 음악과 함께 듣기</label><span id="msg" role="status"></span></div>
'''+b+'''<div id="foot"><p id="pick"></p><div class="bar"><button id="r">추천대로 고르기</button><button id="cp">고른 것 복사</button></div></div><footer>Powered by VARCO Sound</footer></main>
<audio id="mu" loop preload="none" src="data:audio/ogg;base64,'''+M+'''"></audio>
<script>const W='''+json.dumps(W)+''',N='''+json.dumps(names,ensure_ascii=False)+''',REC='''+json.dumps(rec,ensure_ascii=False)+''';
const $=i=>document.getElementById(i),x=new AudioContext(),B={},P={};let live=[],timers=[];
const ready=Promise.all(Object.keys(W).map(async k=>B[k]=await x.decodeAudioData(Uint8Array.from(atob(W[k]),c=>c.charCodeAt(0)).buffer)));
const one=(n,at=0,rate=1,vol=1)=>{const q=x.createBufferSource(),g=x.createGain();q.buffer=B[n];q.playbackRate.value=rate;g.gain.value=vol;q.connect(g).connect(x.destination);q.start(x.currentTime+.03+at);live.push(q)};
const later=(f,s)=>timers.push(setTimeout(f,s*1000+30));
const stop=()=>{live.forEach(q=>{try{q.stop()}catch{}});timers.forEach(clearTimeout);live=[];timers=[];$('panel').classList.remove('out')};
const text=()=>Object.keys(N).map(k=>N[k]+' '+(P[k]?P[k]+'번':'-')).join(', ');
const show=()=>{document.querySelectorAll('.c').forEach(c=>{const on=P[c.dataset.k]===+c.dataset.j;c.classList.toggle('on',on);c.setAttribute('aria-pressed',on)});$('pick').textContent='고른 것: '+text()};
const GAP=.07,LINE=.14,LEAD={1:.25,2:0,3:.19};   // GAP: 동전이 겹치는 간격(제안), LINE: 게임의 줄 간격, LEAD: 종이 울리기 전 철컥의 길이
const id=k=>k+'_'+(P[k]||REC[k]);
const coins=(n,at=0)=>{for(let i=0;i<n;i++)one(id('동전'),at+i*GAP,$('up').checked?1+.035*i:1,.75)};
const play=k=>{if(k=='줄'){for(let i=0;i<5;i++)one(id(k),i*LINE)}else if(k=='판'){const j=P[k];one('판열림_'+j);later(()=>$('panel').classList.add('out'),0);one('판닫힘_'+j,1.6);later(()=>$('panel').classList.remove('out'),1.6)}else one(id(k))};
const X={c1:()=>coins(1),c3:()=>coins(3),c6:()=>coins(6),cg:()=>{coins(3);coins(6,.8);coins(2,1.6)},
re:()=>{for(let i=0;i<5;i++)one(id('줄'),i*LINE);const j=P['합계']||REC['합계'],t=4*LINE+.5;one('합계_'+j,t-LEAD[j]);one(id('줄'),t+.25+LINE)},
dg:()=>{for(let i=0;i<3;i++)one(id('문종'),i*1.5)}};
const run=async f=>{await x.resume();await ready;stop();f()};
document.querySelectorAll('.c').forEach(c=>c.onclick=()=>{P[c.dataset.k]=+c.dataset.j;show();run(()=>play(c.dataset.k))});
document.querySelectorAll('[data-x]').forEach(c=>c.onclick=()=>run(X[c.dataset.x]));
$('st').onclick=stop;addEventListener('keydown',e=>{if(e.code=='Space'){e.preventDefault();stop()}});addEventListener('keyup',e=>{if(e.code=='Space')e.preventDefault()});
$('r').onclick=()=>{Object.assign(P,REC);show()};
$('cp').onclick=async()=>{const t='가게 소리: '+text();try{await navigator.clipboard.writeText(t);$('cp').textContent='복사했습니다'}catch{prompt('복사해 주세요',t)}setTimeout(()=>$('cp').textContent='고른 것 복사',1500)};
$('m').onchange=()=>{const a=$('mu');a.volume=.25;if($('m').checked)a.play().catch(()=>{$('m').checked=false;$('msg').textContent='음악 파일을 열지 못했습니다'});else a.pause()};
show();</script></html>'''
open(os.path.join(H,'..','듣기_가게.html'),'w',encoding='utf8',newline='\n').write(html);print(len(html)//1024,'KB')
