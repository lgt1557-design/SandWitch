// 회색 배경을 지우고 1024 투명 PNG로 만든다. node cut.js 들어갈그림 나올그림 [toby: 주황 털을 갈색으로]
const TR=[0.86,0.94,1.25];
const {execFileSync:x}=require("child_process");const [,,inp,out,toby]=process.argv;const W=1024,H=1024,N=W*H;
const p=x("ffmpeg",["-v","error","-i",inp,"-vf","scale=1024:1024","-f","rawvideo","-pix_fmt","rgb24","-"],{maxBuffer:1e8});
const L=i=>(p[i*3]+p[i*3+1]+p[i*3+2])/3,C=i=>Math.max(p[i*3],p[i*3+1],p[i*3+2])-Math.min(p[i*3],p[i*3+1],p[i*3+2]);
// 배경 밝기를 2차식으로 맞춘다
const B=(i)=>{const X=(i%W)/W-.5,Y=((i/W)|0)/H-.5;return[1,X,Y,X*X,Y*Y,X*Y]};
function solve(A,b){const n=6;for(let i=0;i<n;i++){let m=i;for(let j=i;j<n;j++)if(Math.abs(A[j][i])>Math.abs(A[m][i]))m=j;[A[i],A[m]]=[A[m],A[i]];[b[i],b[m]]=[b[m],b[i]];for(let j=0;j<n;j++)if(j!=i){const f=A[j][i]/A[i][i];for(let k=i;k<n;k++)A[j][k]-=f*A[i][k];b[j]-=f*b[i]}}return b.map((v,i)=>v/A[i][i])}
let k=null;for(let r=0;r<4;r++){const A=[...Array(6)].map(()=>Array(6).fill(0)),b=Array(6).fill(0);for(let i=0;i<N;i+=7){const l=L(i);if(C(i)>16||l<110||l>220)continue;const f=B(i);if(k&&Math.abs(l-f.reduce((s,v,j)=>s+v*k[j],0))>18)continue;for(let a=0;a<6;a++){b[a]+=f[a]*l;for(let c=0;c<6;c++)A[a][c]+=f[a]*f[c]}}k=solve(A,b)}
const bg=new Float32Array(N),m=new Uint8Array(N);for(let i=0;i<N;i++){bg[i]=B(i).reduce((s,v,j)=>s+v*k[j],0);if(C(i)<=18&&Math.abs(L(i)-bg[i])<15)m[i]=1}
// 가장자리에 닿은 것과, 갇혔어도 넓은 것만 배경
const seen=new Uint8Array(N),back=new Uint8Array(N),info=[];for(let s=0;s<N;s++)if(m[s]&&!seen[s]){const q=[s];seen[s]=1;let e=false;for(let h=0;h<q.length;h++){const i=q[h],X=i%W;if(!X||X==W-1||i<W||i>=N-W)e=true;for(const j of[X?i-1:-1,X<W-1?i+1:-1,i-W,i+W])if(j>=0&&j<N&&m[j]&&!seen[j]){seen[j]=1;q.push(j)}}if(q.length>60||e){if(!e||q.length>60)info.push([e?"edge":"IN",q.length,s%W,(s/W)|0].join(" "));for(const i of q)back[i]=1}}
console.log(out,info.filter(v=>v[0]=="I").join(" | "));
const o=Buffer.alloc(N*4);for(let i=0;i<N;i++){const X=i%W,Y=(i/W)|0;let r=p[i*3],g=p[i*3+1],b=p[i*3+2],a=255;
 if(back[i])a=0;else{let near=false,d=i;for(let y=-3;y<=3;y++)for(let z=-3;z<=3;z++){const u=X+z,v=Y+y;if(u<0||v<0||u>=W||v>=H)continue;const j=v*W+u;if(back[j]){if(Math.max(Math.abs(y),Math.abs(z))<=2)near=true}else if(Math.max(Math.abs(y),Math.abs(z))<=2&&L(j)<L(d))d=j}
  if(near){const q=(bg[i]-L(i))/Math.max(30,bg[i]-L(d));if(q<.95&&C(i)<60){a=Math.max(0,Math.min(255,Math.round(q*255)));r=p[d*3];g=p[d*3+1];b=p[d*3+2]}}}
 if(toby&&a){const M=Math.max(r,g,b),mn=Math.min(r,g,b),s=M?(M-mn)/M:0;let h=M>mn&&M==r?60*(g-b)/(M-mn):-99;
  const ss=(a,b,v)=>{v=Math.max(0,Math.min(1,(v-a)/(b-a)));return v*v*(3-2*v)};const w=ss(17,21,h)*(1-ss(33,37,h))*ss(.5,.62,s)*ss(60,110,M);
  if(w){r*=1-w*(1-TR[0]);g*=1-w*(1-TR[1]);b*=1+w*(TR[2]-1)}}
 o[i*4]=r;o[i*4+1]=g;o[i*4+2]=Math.min(255,b);o[i*4+3]=a}
x("ffmpeg",["-v","error","-y","-f","rawvideo","-pix_fmt","rgba","-s","1024x1024","-i","-","-pred","mixed",out],{input:o});
