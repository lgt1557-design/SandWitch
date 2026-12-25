// 게임의 조리대 몸통(Counter_Ink_Body.asset)을 Blender가 읽을 수 있는 json으로 바꾼다. 넝쿨을 조리대 표면에 붙일 때 쓴다.
// 저장소 맨 위 폴더에서: node Docs/Art/모델/만들기/숲조리대/counter_mesh.js <저장할 json>
// 자리: 게임 카메라의 바닥 자리가 원점, x = 화면 오른쪽, y = 카메라 앞, z = 높이 (숲/ForestBuilder의 At과 같다)
const fs=require('fs');
const t=fs.readFileSync('Assets/_Project/Art/Props/Counter_Ink/Counter_Ink_Body.asset','utf8');
const vd=t.slice(t.indexOf('m_VertexData:')),count=+vd.match(/m_VertexCount: (\d+)/)[1];
const buf=Buffer.from(vd.match(/_typelessdata: ([0-9a-f]+)/)[1],'hex'),ib=Buffer.from(t.match(/m_IndexBuffer: ([0-9a-f]+)/)[1],'hex'),stride=buf.length/count;
const EYE=[-19.9,0,-12.75],POS=[-19.9,0.018504448,-16.558945],a=2*Math.asin(0.12186935),c=Math.cos(a),s=Math.sin(a);   // 씬의 Counter_Meat, Counter_Vegetable 자리
const verts=[];
for(let i=0;i<count;i++){const [x,y,z]=[0,4,8].map(o=>buf.readFloatLE(i*stride+o)),X=x+POS[0],Y=y*c-z*s+POS[1],Z=y*s+z*c+POS[2];verts.push([-(X-EYE[0]),-(Z-EYE[2]),Y])}
const faces=[];for(let i=0;i<ib.length/2;i+=3)faces.push([0,1,2].map(k=>ib.readUInt16LE((i+k)*2)));
fs.writeFileSync(process.argv[2],JSON.stringify({verts,faces}));
console.log('점',count,'면',faces.length,'한 점의 바이트',stride);
