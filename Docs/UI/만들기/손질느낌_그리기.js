// 게임 모델을 게임의 뒤쪽 카메라 값(기울기 55도, 화각 35도)으로 그린다. 좌표는 게임의 월드 좌표(m).
const $=q=>document.querySelector(q),RAD=Math.PI/180,SS=Math.sin(55*RAD),CC=Math.cos(55*RAD),TAN=Math.tan(17.5*RAD),CAM=[-14,16.23,-20.7];
const cv=$('#gl'),gl=cv.getContext('webgl',{antialias:true});
if(!gl)$('#stage').textContent='이 브라우저에서는 3D 그림을 볼 수 없어요. 크롬이나 엣지로 열어 주세요.';
// 화면을 확대해서 볼 때는 카메라를 옮기지 않고 그림만 키운다: zoom=[배율, 가운데x, 가운데y] (게임 화면 1920x1080의 자리)
const project=(p,zoom)=>{const a=p[0]-CAM[0],b=p[1]-CAM[1],d=p[2]-CAM[2],q=-b*SS+d*CC,x=960+a*540/TAN/q,y=540-(b*CC+d*SS)*540/TAN/q;return[960+(x-zoom[1])*zoom[0],540+(y-zoom[2])*zoom[0]]};
// 4x4 행렬(세로줄 차례)
const I4=()=>[1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1],mul=(a,b)=>{const r=new Array(16);for(let c=0;c<4;c++)for(let i=0;i<4;i++)r[c*4+i]=a[i]*b[c*4]+a[4+i]*b[c*4+1]+a[8+i]*b[c*4+2]+a[12+i]*b[c*4+3];return r};
const all=(...m)=>m.reduce(mul),shift=(x,y,z)=>[1,0,0,0,0,1,0,0,0,0,1,0,x,y,z,1],size=(x,y,z)=>[x,0,0,0,0,y,0,0,0,0,z,0,0,0,0,1];
const turnX=a=>{const c=Math.cos(a),s=Math.sin(a);return[1,0,0,0,0,c,s,0,0,-s,c,0,0,0,0,1]},turnY=a=>{const c=Math.cos(a),s=Math.sin(a);return[c,0,-s,0,0,1,0,0,s,0,c,0,0,0,0,1]},turnZ=a=>{const c=Math.cos(a),s=Math.sin(a);return[c,s,0,0,-s,c,0,0,0,0,1,0,0,0,0,1]};
const at=(m,p)=>[0,1,2].map(i=>m[i]*p[0]+m[4+i]*p[1]+m[8+i]*p[2]+m[12+i]),about=(p,m)=>all(shift(...p),m,shift(-p[0],-p[1],-p[2]));
// 방향 a가 방향 b가 되게 돌린다
const aim=(a,b)=>{const n=v=>{const l=Math.hypot(...v)||1;return v.map(x=>x/l)};a=n(a);b=n(b);const[x,y,z]=[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],c=a[0]*b[0]+a[1]*b[1]+a[2]*b[2],k=1/(1+Math.max(c,-.999));
 return[c+x*x*k,z+x*y*k,-y+x*z*k,0,-z+x*y*k,c+y*y*k,x+y*z*k,0,y+x*z*k,-x+y*z*k,c+z*z*k,0,0,0,0,1]};

const NB=BONES.length,program=gl.createProgram();
for(const[t,s]of[[gl.VERTEX_SHADER,`precision highp float;const float S=${SS},C=${CC},T=${TAN};uniform vec3 cam,zoom;uniform mat4 m[${NB}];uniform float line;attribute vec3 p,n,s;attribute vec2 u;attribute vec4 b,w;varying vec3 vn;varying vec2 vu;
void main(){mat4 k=m[int(b.x+.5)]*w.x+m[int(b.y+.5)]*w.y+m[int(b.z+.5)]*w.z+m[int(b.w+.5)]*w.w;k/=w.x+w.y+w.z+w.w;vec3 v=(k*vec4(p,1.)).xyz-cam;vn=mat3(k)*n;vu=u;float q=-v.y*S+v.z*C;gl_Position=vec4(v.x/(T*16./9.),(v.y*C+v.z*S)/T,(q*64.-480.)/56.,q);
gl_Position.xy=(gl_Position.xy-zoom.yz*q)*zoom.x;if(line>0.){vec3 a=mat3(k)*s;vec2 e=normalize(vec2(a.x,a.y*C+a.z*S)+1e-5);gl_Position.xy+=e*vec2(9./16.,1.)*line*2./1080.*q;gl_Position.z+=.002*q;}}`],
 [gl.FRAGMENT_SHADER,`precision highp float;uniform sampler2D t;uniform float line;uniform vec4 flatc;varying vec3 vn;varying vec2 vu;
void main(){if(line>0.){gl_FragColor=vec4(.11,.075,.055,1);return;}vec3 c=flatc.a>0.?flatc.rgb:texture2D(t,vu).rgb;c=pow(c,vec3(2.2));c*=mix(vec3(.62,.62,.66),vec3(1.4,1.28,1.1),smoothstep(.11,.19,dot(normalize(vn),SUN)));gl_FragColor=vec4(pow(min(c,1.),vec3(1./2.2)),1);}`
 .replace('SUN',()=>{const[w,x,y,z]=[.22957532,.11950935,.85678667,-.44601488];return`vec3(${[-(2*(x*z+w*y)),-(2*(y*z-w*x)),-(1-2*(x*x+y*y))].map(v=>v.toFixed(5))})`})]]){const h=gl.createShader(t);gl.shaderSource(h,s);gl.compileShader(h);if(!gl.getShaderParameter(h,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(h));gl.attachShader(program,h)}
gl.linkProgram(program);gl.useProgram(program);
const UN=Object.fromEntries('cam zoom m line flatc'.split(' ').map(n=>[n,gl.getUniformLocation(program,n)])),AT=Object.fromEntries('p n s u b w'.split(' ').map(n=>[n,gl.getAttribLocation(program,n)]));
const bytes=s=>Uint8Array.from(atob(s),c=>c.charCodeAt(0)),buf=(d,t=gl.ARRAY_BUFFER)=>{const b=gl.createBuffer();gl.bindBuffer(t,b);gl.bufferData(t,d,gl.STATIC_DRAW);return b},MESH={},TEX={};
const add=(name,g)=>(MESH[name]??=[]).push(g);
for(const g of PARTS){const f=(k,T,by)=>buf(Float32Array.from(new T(bytes(g[k]).buffer),v=>v/by));
 add(g.n,{t:g.t,p:f('p',Int16Array,2000),n:f('m',Int8Array,127),s:f('s',Int8Array,127),u:f('u',Uint16Array,65535),b:g.b&&buf(Float32Array.from(bytes(g.b))),w:g.b&&f('w',Uint8Array,255),i:buf(new Uint16Array(bytes(g.i).buffer),gl.ELEMENT_ARRAY_BUFFER),c:bytes(g.i).length/2})}
// 임시 도형: 네모와 둥근 통 (가운데가 0, 크기 1)
{const make=(name,faces)=>{const p=[],n=[],s=[],i=[];for(const[pts,ns]of faces){const o=p.length/3;pts.forEach((q,k)=>{p.push(...q);n.push(...(ns[k]||ns[0]));s.push(...q)});for(let k=2;k<pts.length;k++)i.push(o,o+k-1,o+k)}
  add(name,{p:buf(new Float32Array(p)),n:buf(new Float32Array(n)),s:buf(new Float32Array(s)),u:buf(new Float32Array(p.length/3*2)),i:buf(new Uint16Array(i),gl.ELEMENT_ARRAY_BUFFER),c:i.length})};
 const box=[];for(let a=0;a<3;a++)for(const s of[.5,-.5]){const v=(x,y)=>{const q=[0,0,0];q[a]=s;q[(a+1)%3]=x;q[(a+2)%3]=y;return q},n=[0,0,0];n[a]=s*2;const f=[v(-.5,-.5),v(.5,-.5),v(.5,.5),v(-.5,.5)];box.push([s>0?f:f.reverse(),[n]])}
 const can=[],ring=[...Array(14)].map((_,k)=>[Math.cos(k*Math.PI/7)/2,Math.sin(k*Math.PI/7)/2]);ring.forEach(([x,z],k)=>{const[X,Z]=ring[(k+1)%14];can.push([[[x,.5,z],[X,.5,Z],[X,-.5,Z],[x,-.5,z]],[[x*2,0,z*2],[X*2,0,Z*2],[X*2,0,Z*2],[x*2,0,z*2]]])});
 can.push([ring.map(([x,z])=>[x,.5,z]).reverse(),[[0,1,0]]],[ring.map(([x,z])=>[x,-.5,z]),[[0,-1,0]]]);make('Box',box);make('Can',can)}
const upload=src=>new Promise((ok,no)=>{const m=new Image;m.onerror=no;m.onload=()=>{const t=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,t);gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,true);gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,m);
 for(const[k,v]of[[gl.TEXTURE_MIN_FILTER,gl.LINEAR],[gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE],[gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE]])gl.texParameteri(gl.TEXTURE_2D,k,v);ok(t)};m.src=src});
const ready=Promise.all(Object.entries(TEXSRC).map(async([k,s])=>TEX[k]=await upload(s)));
// items: {m:이름, at:행렬 또는 bones:행렬들, c:[색], line:false면 선 없음}
function draw(items,zoom){gl.viewport(0,0,cv.width,cv.height);gl.clearColor(.36,.255,.165,1);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);gl.enable(gl.DEPTH_TEST);gl.frontFace(gl.CW);
 gl.uniform3fv(UN.cam,CAM);gl.uniform3f(UN.zoom,zoom[0],(zoom[1]-960)/960,(540-zoom[2])/540);
 for(const o of items){gl.uniformMatrix4fv(UN.m,false,o.bones?o.bones.flat():o.at);gl.uniform4fv(UN.flatc,o.c?[...o.c,1]:[0,0,0,0]);
  for(const g of MESH[o.m]){for(const[k,n]of[['p',3],['n',3],['s',3],['u',2],['b',4],['w',4]]){const a=AT[k];if(a<0)continue;if(!g[k]){gl.disableVertexAttribArray(a);k=='b'?gl.vertexAttrib4f(a,0,0,0,0):gl.vertexAttrib4f(a,1,0,0,0);continue}gl.bindBuffer(gl.ARRAY_BUFFER,g[k]);gl.enableVertexAttribArray(a);gl.vertexAttribPointer(a,n,gl.FLOAT,false,0,0)}
   gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,g.i);if(g.t)gl.bindTexture(gl.TEXTURE_2D,TEX[g.t]);
   gl.enable(gl.CULL_FACE);gl.cullFace(gl.BACK);gl.uniform1f(UN.line,0);gl.drawElements(gl.TRIANGLES,g.c,gl.UNSIGNED_SHORT,0);
   if(o.line!==false){gl.cullFace(gl.FRONT);gl.uniform1f(UN.line,1.3*Math.sqrt(zoom[0]));gl.drawElements(gl.TRIANGLES,g.c,gl.UNSIGNED_SHORT,0)}}}}
