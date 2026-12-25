import base64,os
H=os.path.dirname(os.path.abspath(__file__));b=lambda p:base64.b64encode(open(p,'rb').read()).decode()
V=b(os.path.join(H,'../../../Art/시안/토끼먹힘/2차_놀라는순간부터.mp4'))
K={'토끼':('토끼의 놀람',[0.05]),'빵':('빵이 닫힘',[2.80]),'소스':('소스 (마요, 이어서 칠리)',[3.98,4.36]),'꿀꺽':('꿀꺽',[6.55])}
F={'토끼':['최종/토끼놀람.wav'],'빵':['최종/빵닫힘.wav'],'소스':['최종/소스.wav'],'꿀꺽':['최종/꿀꺽.wav','후보/꿀꺽_잡음있음.wav']}
S='{'+','.join(f"'{k}':["+','.join("'"+b(os.path.join(H,'..',F[k][i]))+"'" for i in range(len(F[k])))+']' for k in K)+'}'
rows=''.join(f'<div class="r"><b>{t}</b><span data-k="{k}">'+''.join(f'<button data-i="{i}">{("듣기" if len(F[k])==1 else ["잡음 뺀 것","녹음 그대로"][i])}</button>' for i in range(len(F[k])))+'<button data-i="-1">없음</button></span></div>' for k,(t,_) in K.items())
T='{'+','.join(f"'{k}':{a}" for k,(_,a) in K.items())+'}'
open(os.path.join(H,'../듣기_먹힘_최종.html'),'w',encoding='utf8').write('''<!doctype html><html lang="ko"><meta charset="utf-8"><title>먹히는 장면 소리 최종</title>
<style>body{font:17px/1.5 "Malgun Gothic",sans-serif;max-width:860px;margin:12px auto;padding:0 16px;background:#f4ecd8;color:#3d2814}h1{margin:0 0 6px;font-size:24px}video{width:100%;border-radius:8px;background:#000;display:block}button{font:inherit;min-width:46px;padding:5px 12px;margin:3px;border:2px solid #3d2814;border-radius:8px;background:#fff3d6;color:inherit;cursor:pointer}button.on{background:#3d2814;color:#fff3d6}.r{display:flex;flex-wrap:wrap;align-items:center;margin-top:4px}.r b{width:230px}#go{font-weight:bold;padding:8px 18px;margin:8px 3px}p{margin:6px 0}</style>
<h1>먹히는 장면 소리 최종</h1><video id="v" muted playsinline preload="auto" src="data:video/mp4;base64,'''+V+'''"></video>
<button id="go">정한 소리로 장면 보기</button><button id="d">패배 장면 부분만</button>
'''+rows+'''<p id="n" hidden></p><p>단추를 누르면 그 소리만 들립니다.</p>
<script>const B='''+S+''',T='''+T+''',P={'토끼':0,'빵':0,'소스':0,'꿀꺽':0},v=document.getElementById('v');let A,D={},on=[];
async function init(){if(!A){A=new AudioContext();for(const k in B)D[k]=await Promise.all(B[k].map(s=>A.decodeAudioData(Uint8Array.from(atob(s),c=>c.charCodeAt(0)).buffer)))}await A.resume()}
function stop(){on.forEach(s=>{try{s.stop()}catch(e){}});on=[]}
function snd(k,i,w,r=1){const s=A.createBufferSource();s.buffer=D[k][i];s.playbackRate.value=r;s.connect(A.destination);s.start(w);on.push(s)}
async function play(from){await init();stop();v.pause();v.currentTime=from;await new Promise(r=>v.addEventListener('seeked',r,{once:true}));await v.play();const t0=A.currentTime-(v.currentTime-from);
for(const k in T)if(P[k]>=0)T[k].forEach((t,j)=>{if(t>=from)snd(k,P[k],Math.max(A.currentTime,t0+t-from),j?1.12:1)})}
function show(){document.querySelectorAll('span[data-k]').forEach(s=>s.querySelectorAll('button').forEach(b=>b.classList.toggle('on',+b.dataset.i===P[s.dataset.k])));document.getElementById('n').textContent=''+Object.keys(P).map(k=>k+' '+(P[k]<0?'없음':['','(잡음 뺀 것)','(녹음 그대로)'][k=='꿀꺽'?P[k]+1:0])).join(', ')}
document.querySelectorAll('span[data-k] button').forEach(b=>b.onclick=async()=>{const k=b.parentNode.dataset.k,i=+b.dataset.i;P[k]=i;show();await init();stop();v.pause();if(i>=0)snd(k,i,0)});
document.getElementById('go').onclick=()=>play(0);document.getElementById('d').onclick=()=>play(1.6);show()</script></html>''')
