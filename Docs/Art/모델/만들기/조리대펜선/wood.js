// 조리대의 펜 선 나무 질감 (아트 가이드 1.1절). 가로가 결 방향이고 네 방향으로 이어진다. 선은 숲(forest.py)의 ink()와 같은 모양.
// 쓰는 법: node wood.js <저장할 폴더>. 그다음 Unity 메뉴 Sandwich/조리대 펜 선 입히기
const fs=require('fs'),z=require('zlib');const W=2048,H=1024;
function rng(s){return()=>{s|=0;s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296}}
const hex=h=>[0,2,4].map(i=>parseInt(h.substr(i,2),16));
function png(f,a){const c=(t,d)=>{const b=Buffer.alloc(12+d.length);b.writeUInt32BE(d.length,0);b.write(t,4);d.copy(b,8);b.writeUInt32BE(z.crc32(b.subarray(4,8+d.length)),8+d.length);return b};
 const h=Buffer.alloc(13);h.writeUInt32BE(W,0);h.writeUInt32BE(H,4);h[8]=8;h[9]=2;const r=Buffer.alloc((W*3+1)*H);for(let y=0;y<H;y++)a.copy(r,y*(W*3+1)+1,y*W*3,(y+1)*W*3);
 fs.writeFileSync(f,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),c('IHDR',h),c('IDAT',z.deflateSync(r)),c('IEND',Buffer.alloc(0))]))}
function ink(a,st,col,wide,shift){for(const [v0,u0,len,th,bend,ph] of st){const n=Math.floor(len*W);for(let i=0;i<n;i++){const t=i/n,x=(Math.floor(u0*W)+i)%W,at=(v0+shift+bend*Math.sin(t*4.2+ph))*H,hw=th*wide*Math.pow(Math.sin(Math.PI*t),.7)*H;
 for(let y=Math.floor(at-hw-1);y<=at+hw+1;y++){const k=Math.min(1,Math.max(0,hw-Math.abs(y+.5-at)+.5));if(k<=0)continue;const o=(((y%H)+H)%H*W+x)*3;for(let c=0;c<3;c++)a[o+c]=Math.round(a[o+c]*(1-k)+col[c]*k)}}}}
function wood(f,base,shade,nl,ns,seed,thick){const a=Buffer.alloc(W*H*3),b=hex(base);for(let i=0;i<W*H;i++){a[i*3]=b[0];a[i*3+1]=b[1];a[i*3+2]=b[2]}
 const r=rng(seed),u=(p,q)=>p+(q-p)*r();const L=[],S=[];
 for(let k=0;k<nl;k++)L.push([(k+u(-.3,.3))/nl,r(),u(.3,.65),u(.0065,.0105)*thick,u(.006,.018),u(0,6)]);
 for(let k=0;k<ns;k++)S.push([r(),r(),u(.06,.16),u(.0045,.007)*thick,u(.003,.008),u(0,6)]);
 ink(a,L,hex(shade),2.6,.016*thick);ink(a,L.concat(S),hex('1C130E'),1,0);png(f,a)}
const T={Board:['D2AE72','B58E55'],Frame:['98613A','774627'],Lid:['A66E43','85532E'],Tray:['6E4126','552E18']};
// 사용자가 고른 B "차분하게" (2026-12-24): 긴 선 3, 짧은 선 5
let s=61;for(const n in T)wood(`${process.argv[2]}/T_CounterInk_${n}.png`,...T[n],3,5,s++,.9);
